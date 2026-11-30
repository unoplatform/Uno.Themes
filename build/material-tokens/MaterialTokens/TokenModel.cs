using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Uno.Themes.MaterialTokens;

/// <summary>
/// A typed token value. <see cref="Type"/> is one of <c>number</c>, <c>duration</c> (milliseconds),
/// <c>string</c>, <c>color</c> (<c>#AARRGGBB</c>), <c>color-role</c> (an <c>md.sys.color</c> role such as
/// <c>on-primary</c>), <c>shape</c>, <c>cubic</c>, <c>typescale</c> and <c>motion-scheme</c>.
/// </summary>
internal sealed record TokenValue(string Type, JsonNode Value)
{
	public string Canonical => Type + ":" + Value.ToJsonString();

	public static TokenValue Number(double value) => new("number", Num(value));

	public static TokenValue Duration(double milliseconds) => new("duration", Num(milliseconds));

	public static TokenValue Text(string value) => new("string", JsonValue.Create(value));

	public static TokenValue Color(ulong argb) => new("color", JsonValue.Create("#" + argb.ToString("X8", CultureInfo.InvariantCulture)));

	public static TokenValue ColorRole(string role) => new("color-role", JsonValue.Create(role));

	public static TokenValue MotionScheme(string scheme) => new("motion-scheme", JsonValue.Create(scheme));

	/// <summary>A shape; <paramref name="family"/> is <c>rounded</c> or <c>circular</c>, corners are top-left, top-right, bottom-right, bottom-left (the XAML <c>CornerRadius</c> order).</summary>
	public static TokenValue Shape(string family, double topLeft, double topRight, double bottomRight, double bottomLeft)
		=> new("shape", new JsonObject
		{
			["family"] = family,
			["corners"] = new JsonArray(Num(topLeft), Num(topRight), Num(bottomRight), Num(bottomLeft)),
		});

	public static TokenValue Cubic(double x1, double y1, double x2, double y2)
		=> new("cubic", new JsonArray(Num(x1), Num(y1), Num(x2), Num(y2)));

	/// <summary>A type style; <paramref name="font"/> is <c>null</c> when the source leaves it to the platform.</summary>
	public static TokenValue Typescale(string? font, double size, double weight, double lineHeight, double tracking)
		=> new("typescale", new JsonObject
		{
			["font"] = font,
			["size"] = Num(size),
			["weight"] = Num(weight),
			["lineHeight"] = Num(lineHeight),
			["tracking"] = Num(tracking),
		});

	public double AsNumber() => Type is "number" or "duration"
		? Value.GetValue<double>()
		: throw new InvalidOperationException($"A {Type} token is not a number.");

	public double[] AsArray(string? property = null) => (property is null ? Value : Value[property])!.AsArray().Select(n => n!.GetValue<double>()).ToArray();

	/// <summary>
	/// Whether two values describe the same thing. A duration and a number compare by magnitude (Compose
	/// keeps durations as bare numbers), and a type style ignores its font, which Compose leaves to the platform.
	/// </summary>
	public static bool Same(TokenValue a, TokenValue b)
	{
		if (a.Type is "number" or "duration" && b.Type is "number" or "duration")
		{
			return a.AsNumber() == b.AsNumber();
		}

		if (a.Type == "typescale" && b.Type == "typescale")
		{
			return WithoutFont(a) == WithoutFont(b);
		}

		return a.Canonical == b.Canonical;

		static string WithoutFont(TokenValue value)
		{
			var copy = (JsonObject)value.Value.DeepClone();
			copy.Remove("font");
			return copy.ToJsonString();
		}
	}

	// Round away the binary noise of float literals such as 0.1f without losing real precision.
	private static JsonValue Num(double value) => JsonValue.Create(Math.Round(value, 6));

	public JsonObject ToJson() => new() { ["type"] = Type, ["value"] = Value.DeepClone() };

	public static TokenValue FromJson(JsonObject json, string typeKey = "type", string valueKey = "value")
		=> new(json[typeKey]!.GetValue<string>(), json[valueKey]!.DeepClone());
}

/// <summary>A token of the normalized database.</summary>
internal sealed class Token
{
	/// <summary>The <c>md.*</c> name, suffixed with <c>@context</c> when the name exists in several contexts (e.g. <c>@dark</c>, <c>@expressive</c>), or <c>compose:Object.Member</c> for a value only Compose has.</summary>
	public required string Name { get; init; }

	public required TokenValue Value { get; set; }

	/// <summary>The token this value references, when a source states it (e.g. <c>md.sys.shape.corner.full</c>).</summary>
	public string? Ref { get; set; }

	/// <summary>Where <see cref="Value"/> comes from: <c>both</c> (the sources agree), <c>flutter</c> or <c>compose</c>.</summary>
	public required string From { get; set; }

	/// <summary>The value the other source states, when the sources disagree.</summary>
	public TokenValue? Other { get; set; }

	/// <summary>Whether Compose marks its value as knowingly outdated.</summary>
	public bool ComposeOutdated { get; set; }

	public JsonObject ToJson()
	{
		var json = Value.ToJson();
		if (Ref is not null)
		{
			json["ref"] = Ref;
		}

		json["from"] = From;
		if (Other is not null)
		{
			json["otherType"] = Other.Type;
			json["otherValue"] = Other.Value.DeepClone();
		}

		if (ComposeOutdated)
		{
			json["composeOutdated"] = true;
		}

		return json;
	}

	public static Token FromJson(string name, JsonObject json) => new()
	{
		Name = name,
		Value = TokenValue.FromJson(json),
		Ref = json["ref"]?.GetValue<string>(),
		From = json["from"]!.GetValue<string>(),
		Other = json["otherType"] is null ? null : TokenValue.FromJson(json, "otherType", "otherValue"),
		ComposeOutdated = json["composeOutdated"]?.GetValue<bool>() ?? false,
	};
}

/// <summary>The upstream a set of tokens was read from.</summary>
internal sealed record SourceInfo(string Id, string Repository, string Commit, string? Version, string License);

/// <summary>
/// The normalized token database written to <c>tokens.json</c>: every token of both upstream sources
/// under one name, with its value, provenance and any disagreement, plus what could not be read.
/// </summary>
internal sealed class TokenDatabase
{
	public required IReadOnlyList<SourceInfo> Sources { get; init; }

	public required SortedDictionary<string, Token> Tokens { get; init; }

	/// <summary>Declarations that could not be read or interpreted, so an unknown form is visible in review.</summary>
	public required IReadOnlyList<string> Issues { get; init; }

	public Token Get(string name) => Tokens.TryGetValue(name, out var token)
		? token
		: throw new KeyNotFoundException($"Token '{name}' is not in tokens.json.");

	/// <summary>Writes one token per line, so a token bump diffs line by line.</summary>
	public string Serialize()
	{
		var options = new JsonSerializerOptions { WriteIndented = false };
		var writer = new StringWriter(CultureInfo.InvariantCulture) { NewLine = "\n" };
		writer.WriteLine("{");
		writer.WriteLine("\t\"sources\": [");
		for (var i = 0; i < Sources.Count; i++)
		{
			var s = Sources[i];
			var source = new JsonObject { ["id"] = s.Id, ["repository"] = s.Repository, ["commit"] = s.Commit, ["version"] = s.Version, ["license"] = s.License };
			writer.WriteLine("\t\t" + source.ToJsonString(options) + (i < Sources.Count - 1 ? "," : ""));
		}

		writer.WriteLine("\t],");
		writer.WriteLine("\t\"issues\": [");
		for (var i = 0; i < Issues.Count; i++)
		{
			writer.WriteLine("\t\t" + JsonValue.Create(Issues[i]).ToJsonString(options) + (i < Issues.Count - 1 ? "," : ""));
		}

		writer.WriteLine("\t],");
		writer.WriteLine("\t\"tokens\": {");
		var index = 0;
		foreach (var (name, token) in Tokens)
		{
			var comma = ++index < Tokens.Count ? "," : "";
			writer.WriteLine("\t\t" + JsonValue.Create(name).ToJsonString(options) + ": " + token.ToJson().ToJsonString(options) + comma);
		}

		writer.WriteLine("\t}");
		writer.WriteLine("}");
		return writer.ToString();
	}

	public static TokenDatabase Deserialize(string json)
	{
		var root = JsonNode.Parse(json)!.AsObject();
		var tokens = new SortedDictionary<string, Token>(StringComparer.Ordinal);
		foreach (var (name, value) in root["tokens"]!.AsObject())
		{
			tokens[name] = Token.FromJson(name, value!.AsObject());
		}

		return new TokenDatabase
		{
			Sources = root["sources"]!.AsArray().Select(s => new SourceInfo(
				s!["id"]!.GetValue<string>(),
				s["repository"]!.GetValue<string>(),
				s["commit"]!.GetValue<string>(),
				s["version"]?.GetValue<string>(),
				s["license"]!.GetValue<string>())).ToList(),
			Issues = root["issues"]!.AsArray().Select(i => i!.GetValue<string>()).ToList(),
			Tokens = tokens,
		};
	}
}
