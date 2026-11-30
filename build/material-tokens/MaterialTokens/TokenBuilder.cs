using System.Globalization;
using System.Text.RegularExpressions;

namespace Uno.Themes.MaterialTokens;

/// <summary>
/// Builds the normalized <see cref="TokenDatabase"/> from the Flutter and Compose token files.
/// </summary>
/// <remarks>
/// Flutter states every token's <c>md.*</c> name, so it supplies the names and the structure. Each
/// Compose object is aligned to the Flutter class covering the same token set (word order ignored:
/// <c>FilledButtonTokens</c> ↔ <c>TokenButtonFilled</c>) and its members to that class's members by
/// name. When both sources state a token and disagree, the source whose file carries the newer token
/// version wins, unless Compose marks its value as knowingly outdated (plan decision D9). Values only
/// Compose has are kept as <c>compose:Object.Member</c>.
/// </remarks>
internal sealed partial class TokenBuilder
{
	private const string ColorRoleEnum = "TokenColorRole";

	// Compose objects whose token set has a different name in Flutter.
	private static readonly Dictionary<string, string> ObjectAliases = new(StringComparer.Ordinal)
	{
		["StateLayerTokens"] = "TokenState",
		["StandardMotionTokens"] = "TokenMotion",
		["BaselineButtonTokens"] = "TokenButton",
		["FilledTonalButtonTokens"] = "TokenButtonTonal",
		["FilledTonalIconButtonTokens"] = "TokenIconButtonTonal",
		["StandardMenuTokens"] = "TokenMenusStandard",
		["VibrantMenuTokens"] = "TokenMenusVibrant",
	};

	// Context names for Flutter classes whose md names are shared with another class, where the
	// class-name rule would leave them unnamed.
	private static readonly Dictionary<string, string> ContextOverrides = new(StringComparer.Ordinal)
	{
		["TokenMotion"] = "standard",
	};

	private static readonly Dictionary<string, double> FontWeights = new(StringComparer.Ordinal)
	{
		["Thin"] = 100,
		["ExtraLight"] = 200,
		["Light"] = 300,
		["Normal"] = 400,
		["Medium"] = 500,
		["SemiBold"] = 600,
		["Bold"] = 700,
		["ExtraBold"] = 800,
		["Black"] = 900,
	};

	private readonly Dictionary<(string Container, string Member), Declaration> _flutter = new();
	private readonly Dictionary<(string Container, string Member), Declaration> _compose = new();
	private readonly Dictionary<(string Container, string Member), Declaration> _composeIgnoreCase = new(new IgnoreCaseKeyComparer());
	private readonly Dictionary<(string Container, string Member), Declaration> _flutterIgnoreCase = new(new IgnoreCaseKeyComparer());
	private readonly Dictionary<string, string?> _flutterVersions = new(StringComparer.Ordinal);
	private readonly Dictionary<string, string?> _composeVersions = new(StringComparer.Ordinal);
	private readonly Dictionary<Declaration, string> _flutterKeys = new(ReferenceEqualityComparer.Instance);
	private readonly Dictionary<string, List<string>> _composeObjectsByClass = new(StringComparer.Ordinal);
	private readonly Dictionary<string, string> _classByComposeObject = new(StringComparer.Ordinal);
	private readonly Dictionary<Declaration, (TokenValue? Value, string? Ref, string? Error)> _flutterValues = new(ReferenceEqualityComparer.Instance);
	private readonly Dictionary<Declaration, (TokenValue? Value, string? Ref, string? Error)> _composeValues = new(ReferenceEqualityComparer.Instance);
	private readonly Dictionary<Declaration, Declaration> _counterparts = new(ReferenceEqualityComparer.Instance);
	private readonly Dictionary<Declaration, string> _flutterKeyByCompose = new(ReferenceEqualityComparer.Instance);
	private readonly HashSet<Declaration> _inProgress = new(ReferenceEqualityComparer.Instance);
	private readonly List<string> _issues = [];

	private TokenBuilder()
	{
	}

	public static TokenDatabase Build(IReadOnlyList<TokenFile> flutterFiles, IReadOnlyList<TokenFile> composeFiles, IReadOnlyList<SourceInfo> sources)
	{
		var builder = new TokenBuilder();
		builder.Index(flutterFiles, builder._flutter, builder._flutterVersions, "flutter");
		builder.Index(composeFiles, builder._compose, builder._composeVersions, "compose");
		foreach (var (key, declaration) in builder._compose)
		{
			builder._composeIgnoreCase.TryAdd(key, declaration);
		}

		foreach (var (key, declaration) in builder._flutter)
		{
			builder._flutterIgnoreCase.TryAdd(key, declaration);
		}

		builder.AssignFlutterKeys();
		builder.AlignComposeObjects();
		builder.AlignMembers();
		return builder.Merge(sources);
	}

	private void Index(IReadOnlyList<TokenFile> files, Dictionary<(string, string), Declaration> declarations, Dictionary<string, string?> versions, string source)
	{
		foreach (var file in files)
		{
			foreach (var container in file.Containers)
			{
				versions[container] = file.Version;
			}

			foreach (var declaration in file.Declarations)
			{
				if (declaration.Error is not null)
				{
					_issues.Add($"{source} {file.FileName} {declaration.Container}.{declaration.Member}: {declaration.Error}");
					continue;
				}

				if (!declarations.TryAdd((declaration.Container, declaration.Member), declaration))
				{
					_issues.Add($"{source} {file.FileName} {declaration.Container}.{declaration.Member}: declared twice");
				}
			}
		}
	}

	/// <summary>Names each Flutter token; an md name several classes share gets an <c>@context</c> from its class name.</summary>
	private void AssignFlutterKeys()
	{
		// A token without its md name cannot be named, so it would otherwise vanish without a trace.
		foreach (var unnamed in _flutter.Values.Where(d => d.MdName is null && d.Container != ColorRoleEnum))
		{
			_issues.Add($"flutter {unnamed.Container}.{unnamed.Member}: no /// md.* name");
		}

		foreach (var group in _flutter.Values.Where(d => d.MdName is not null && d.Container != ColorRoleEnum).GroupBy(d => d.MdName!))
		{
			var classes = group.Select(d => d.Container).Distinct().ToList();
			if (classes.Count == 1)
			{
				foreach (var declaration in group)
				{
					_flutterKeys[declaration] = declaration.MdName!;
				}

				continue;
			}

			var words = classes.ToDictionary(c => c, c => Words(c["Token".Length..]));
			var common = words.Values.Aggregate((a, b) => a.Zip(b).TakeWhile(p => p.First == p.Second).Select(p => p.First).ToList());
			foreach (var declaration in group)
			{
				var rest = words[declaration.Container].Skip(common.Count).ToList();
				var context = ContextOverrides.TryGetValue(declaration.Container, out var overridden)
					? overridden
					: rest.Count > 0 ? string.Join('-', rest) : "base";
				_flutterKeys[declaration] = $"{declaration.MdName}@{context}";
			}
		}
	}

	private void AlignComposeObjects()
	{
		var flutterClasses = _flutter.Keys.Select(k => k.Container).Distinct().ToList();
		foreach (var composeObject in _compose.Keys.Select(k => k.Container).Distinct())
		{
			var match = ObjectAliases.TryGetValue(composeObject, out var alias)
				? alias
				: flutterClasses.FirstOrDefault(c => SameSet(c["Token".Length..], composeObject.EndsWith("Tokens", StringComparison.Ordinal) ? composeObject[..^"Tokens".Length] : composeObject));
			if (match is null)
			{
				continue;
			}

			_classByComposeObject[composeObject] = match;
			if (!_composeObjectsByClass.TryGetValue(match, out var objects))
			{
				_composeObjectsByClass[match] = objects = [];
			}

			objects.Add(composeObject);
		}
	}

	private TokenDatabase Merge(IReadOnlyList<SourceInfo> sources)
	{
		var tokens = new SortedDictionary<string, Token>(StringComparer.Ordinal);
		var consumed = new HashSet<Declaration>(ReferenceEqualityComparer.Instance);

		foreach (var (declaration, key) in _flutterKeys)
		{
			var flutter = InterpretFlutter(declaration);
			if (flutter.Value is null)
			{
				_issues.Add($"flutter {declaration.Container}.{declaration.Member}: {flutter.Error}");
				continue;
			}

			var token = new Token { Name = key, Value = flutter.Value, Ref = flutter.Ref, From = "flutter" };
			var counterpart = FindComposeCounterpart(declaration);
			if (counterpart is { } compose)
			{
				consumed.UnionWith(compose.Declarations);
				if (compose.Value is not null)
				{
					token.ComposeOutdated = compose.Outdated;

					// The ref travels with the value it describes, so a losing value's ref is not kept.
					if (TokenValue.Same(flutter.Value, compose.Value))
					{
						token.From = "both";
						token.Ref = flutter.Ref ?? compose.Ref;
					}
					else if (!compose.Outdated && IsNewer(compose.Version, _flutterVersions.GetValueOrDefault(declaration.Container)))
					{
						token.Value = compose.Value;
						token.Ref = compose.Ref;
						token.Other = flutter.Value;
						token.From = "compose";
					}
					else
					{
						token.Other = compose.Value;
					}
				}
			}

			tokens[key] = token;
		}

		foreach (var declaration in _compose.Values)
		{
			if (consumed.Contains(declaration) || _flutterKeyByCompose.ContainsKey(declaration) || IsKeyDeclaration(declaration) || declaration.Container == "TypeScaleTokens")
			{
				continue;
			}

			var compose = InterpretCompose(declaration);
			if (compose.Value is null)
			{
				if (compose.Error is not null)
				{
					_issues.Add($"compose {declaration.Container}.{declaration.Member}: {compose.Error}");
				}

				continue;
			}

			var name = $"compose:{declaration.Container}.{declaration.Member}";
			tokens[name] = new Token { Name = name, Value = compose.Value, Ref = compose.Ref, From = "compose", ComposeOutdated = declaration.Outdated };
		}

		_issues.Sort(StringComparer.Ordinal);
		return new TokenDatabase { Sources = sources, Tokens = tokens, Issues = _issues.Distinct().ToList() };
	}

	private (TokenValue? Value, string? Ref, bool Outdated, string? Version, IReadOnlyList<Declaration> Declarations)? FindComposeCounterpart(Declaration flutter)
	{
		if (flutter.MdName!.StartsWith("md.sys.typescale.", StringComparison.Ordinal))
		{
			var styleName = TypescaleComposeName(flutter.MdName);
			var parts = new[] { "Size", "LineHeight", "Tracking", "Weight" }
				.Select(suffix => _compose.GetValueOrDefault(("TypeScaleTokens", styleName + suffix)))
				.ToList();
			if (parts.Any(p => p is null))
			{
				return null;
			}

			var composite = ComposeTypescale(styleName);
			return (composite.Value, null, parts.Any(p => p!.Outdated), _composeVersions.GetValueOrDefault("TypeScaleTokens"), parts!);
		}

		if (!_counterparts.TryGetValue(flutter, out var declaration))
		{
			return null;
		}

		var value = InterpretCompose(declaration);
		if (value.Error is not null)
		{
			_issues.Add($"compose {declaration.Container}.{declaration.Member}: {value.Error}");
		}

		return (value.Value, value.Ref, declaration.Outdated, _composeVersions.GetValueOrDefault(declaration.Container), [declaration]);
	}

	/// <summary>
	/// Pairs each Flutter token with the member of an aligned Compose object that states the same token.
	/// Exact names are paired first; looser candidates only fill what is left, so they cannot take a member
	/// another token names exactly.
	/// </summary>
	private void AlignMembers()
	{
		foreach (var loose in new[] { false, true })
		{
			foreach (var (flutter, key) in _flutterKeys)
			{
				if (_counterparts.ContainsKey(flutter) || !_composeObjectsByClass.TryGetValue(flutter.Container, out var objects))
				{
					continue;
				}

				var match = objects
					.SelectMany(o => MemberCandidates(flutter.Container, flutter.Member, loose).Select(m => (Object: o, Member: m)))
					.Select(c => _composeIgnoreCase.GetValueOrDefault(c))
					.FirstOrDefault(d => d is not null && !_flutterKeyByCompose.ContainsKey(d));
				if (match is not null)
				{
					_counterparts[flutter] = match;
					_flutterKeyByCompose[match] = key;
				}
			}
		}
	}

	/// <summary>The Compose spellings of a Flutter member.</summary>
	/// <remarks>
	/// Exact: the same name; the state-layer opacities, which Flutter spells out (<c>hoverStateLayerOpacity</c>
	/// ↔ <c>HoverOpacity</c>); the easings, which Compose suffixes (<c>EasingLegacyCubicBezier</c>).
	/// Loose: the name without leading words that repeat the token set, which Compose drops
	/// (<c>TokenList.listItemBetweenSpace</c> ↔ <c>ListTokens.ItemBetweenSpace</c>).
	/// </remarks>
	internal static IEnumerable<string> MemberCandidates(string flutterClass, string flutterMember, bool loose)
	{
		if (!loose)
		{
			yield return flutterMember;
			if (flutterMember.EndsWith("StateLayerOpacity", StringComparison.Ordinal))
			{
				yield return flutterMember[..^"StateLayerOpacity".Length] + "Opacity";
			}

			if (flutterMember.StartsWith("easing", StringComparison.Ordinal))
			{
				yield return flutterMember + "CubicBezier";
			}

			yield break;
		}

		var setWords = Words(flutterClass.StartsWith("Token", StringComparison.Ordinal) ? flutterClass["Token".Length..] : flutterClass).ToHashSet(StringComparer.Ordinal);
		var words = Words(flutterMember);
		for (var skip = 1; skip < words.Count && setWords.Contains(words[skip - 1]); skip++)
		{
			yield return string.Concat(words.Skip(skip).Select(Capitalize));
		}
	}

	private (TokenValue? Value, string? Ref, string? Error) InterpretFlutter(Declaration declaration)
	{
		if (_flutterValues.TryGetValue(declaration, out var cached))
		{
			return cached;
		}

		if (!_inProgress.Add(declaration))
		{
			return (null, null, "circular reference");
		}

		try
		{
			var result = declaration.Container == ColorRoleEnum
				? (TokenValue.ColorRole(ColorRoleName(declaration)), null, null)
				: Evaluate(declaration.Expr!, ResolveFlutterPath, FlutterCall);
			_flutterValues[declaration] = result;
			return result;
		}
		finally
		{
			_inProgress.Remove(declaration);
		}
	}

	private (TokenValue? Value, string? Ref, string? Error) ResolveFlutterPath(PathExpr path)
	{
		if (path.Parts is [var container, var member])
		{
			if (container == ColorRoleEnum && _flutter.TryGetValue((container, member), out var role))
			{
				return (TokenValue.ColorRole(ColorRoleName(role)), role.MdName, null);
			}

			if (_flutter.TryGetValue((container, member), out var target))
			{
				var value = InterpretFlutter(target);
				return (value.Value, _flutterKeys.GetValueOrDefault(target) ?? target.MdName, value.Error);
			}
		}

		return (null, null, $"unknown reference {path}");
	}

	private (TokenValue? Value, string? Ref, string? Error)? FlutterCall(CallExpr call, Func<Expr, double> number, Func<Expr, string> text)
	{
		switch (call.Target.ToString())
		{
			case "ShapeStruct":
				return (TokenValue.Shape(
					text(call.Named("family")!) == "SHAPE_FAMILY_CIRCULAR" ? "circular" : "rounded",
					number(call.Named("topLeft")!),
					number(call.Named("topRight")!),
					number(call.Named("bottomRight")!),
					number(call.Named("bottomLeft")!)), null, null);
			case "TypescaleStruct":
				return (TokenValue.Typescale(
					text(call.Named("fontFamily")!),
					number(call.Named("fontSize")!),
					number(call.Named("fontWeight")!),
					number(call.Named("lineHeight")!),
					number(call.Named("letterSpacing")!)), null, null);
			case "Duration":
				return (TokenValue.Duration(number(call.Named("milliseconds")!)), null, null);
			case "CubicStruct":
				return (TokenValue.Cubic(number(call.Named("a")!), number(call.Named("b")!), number(call.Named("c")!), number(call.Named("d")!)), null, null);
			default:
				return null;
		}
	}

	private (TokenValue? Value, string? Ref, string? Error) InterpretCompose(Declaration declaration)
	{
		if (_composeValues.TryGetValue(declaration, out var cached))
		{
			return cached;
		}

		if (!_inProgress.Add(declaration))
		{
			return (null, null, "circular reference");
		}

		try
		{
			var result = Evaluate(declaration.Expr!, path => ResolveComposePath(path, declaration.Container), ComposeCall);
			_composeValues[declaration] = result;
			return result;
		}
		finally
		{
			_inProgress.Remove(declaration);
		}
	}

	private (TokenValue? Value, string? Ref, string? Error) ResolveComposePath(PathExpr path, string container)
	{
		switch (path.Parts)
		{
			case ["CircleShape"]:
				return (TokenValue.Shape("circular", 0, 0, 0, 0), null, null);
			case ["RectangleShape"]:
				return (TokenValue.Shape("rounded", 0, 0, 0, 0), null, null);
			// An unqualified name is a member of the same object (ColorLightTokens: SurfaceTint = Primary).
			case [var sibling] when _compose.ContainsKey((container, sibling)):
				return ResolveComposePath(new PathExpr([container, sibling]), container);
			case ["ColorSchemeKeyTokens", var role]:
				return (TokenValue.ColorRole(Kebab(role)), "md.sys.color." + Kebab(role), null);
			case ["ShapeKeyTokens", var shape]:
				return ResolveComposePath(new PathExpr(["ShapeTokens", shape]), container);
			case ["TypographyKeyTokens", var style]:
				return (ComposeTypescale(style).Value, TypescaleMdName(style), null);
			case ["MotionSchemeKeyTokens", var scheme]:
				return (TokenValue.MotionScheme(Kebab(scheme)), null, null);
			case ["FontWeight", var weight] when FontWeights.TryGetValue(weight, out var numeric):
				return (TokenValue.Number(numeric), null, null);
			// A platform family (FontFamily.SansSerif), not a typeface name: no value to compare or use.
			case ["FontFamily", _]:
				return (null, null, null);
			case [var owner, var member] when _compose.TryGetValue((owner, member), out var target):
				var value = InterpretCompose(target);
				return (value.Value, ComposeKey(target), value.Error);
			default:
				return (null, null, $"unknown reference {path}");
		}
	}

	private (TokenValue? Value, string? Ref, string? Error)? ComposeCall(CallExpr call, Func<Expr, double> number, Func<Expr, string> text)
	{
		var arguments = call.Arguments.Select(a => a.Value).ToList();
		switch (call.Target.ToString())
		{
			case "RoundedCornerShape" when arguments.Count == 1:
				var radius = number(arguments[0]);
				return (TokenValue.Shape("rounded", radius, radius, radius, radius), null, null);
			case "RoundedCornerShape" when arguments.Count == 4:
				// topStart, topEnd, bottomEnd, bottomStart: the XAML order in a left-to-right layout.
				return (TokenValue.Shape("rounded", number(arguments[0]), number(arguments[1]), number(arguments[2]), number(arguments[3])), null, null);
			case "CornerSize" when arguments.Count == 1:
				return (TokenValue.Number(number(arguments[0])), null, null);
			case "CubicBezierEasing" when arguments.Count == 4:
				return (TokenValue.Cubic(number(arguments[0]), number(arguments[1]), number(arguments[2]), number(arguments[3])), null, null);
			case "Color" when arguments.Count == 1:
				return (TokenValue.Color((ulong)number(arguments[0])), null, null);
			case "FontWeight" when arguments.Count == 1:
				return (TokenValue.Number(number(arguments[0])), null, null);
			default:
				return null;
		}
	}

	/// <summary>Builds a Compose type style from its TypeScaleTokens parts (Compose has no composite token).</summary>
	private (TokenValue? Value, string? Error) ComposeTypescale(string styleName)
	{
		double Part(string suffix)
		{
			var declaration = _compose.GetValueOrDefault(("TypeScaleTokens", styleName + suffix))
				?? throw new KeyNotFoundException($"TypeScaleTokens.{styleName}{suffix} is missing.");
			var value = InterpretCompose(declaration);
			return value.Value?.AsNumber() ?? throw new FormatException($"TypeScaleTokens.{styleName}{suffix}: {value.Error}");
		}

		try
		{
			return (TokenValue.Typescale(null, Part("Size"), Part("Weight"), Part("LineHeight"), Part("Tracking")), null);
		}
		catch (Exception ex) when (ex is KeyNotFoundException or FormatException or InvalidOperationException)
		{
			return (null, ex.Message);
		}
	}

	/// <summary>Evaluates a parsed expression with source-specific name resolution and constructor calls.</summary>
	private static (TokenValue? Value, string? Ref, string? Error) Evaluate(
		Expr expr,
		Func<PathExpr, (TokenValue? Value, string? Ref, string? Error)> resolve,
		Func<CallExpr, Func<Expr, double>, Func<Expr, string>, (TokenValue? Value, string? Ref, string? Error)?> call)
	{
		double Number(Expr e) => Evaluate(e, resolve, call) is { Value: { } v } ? v.AsNumber() : throw new FormatException($"'{e}' is not a number");
		string Text(Expr e) => Evaluate(e, resolve, call) is { Value: { Type: "string" } v } ? v.Value.GetValue<string>() : throw new FormatException($"'{e}' is not a string");

		try
		{
			switch (expr)
			{
				case NumberExpr number:
					return (TokenValue.Number(number.Value), null, null);
				case StringExpr { Value: var s } when HexColorRegex().IsMatch(s):
					return (TokenValue.Color(ulong.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture)), null, null);
				case StringExpr text:
					return (TokenValue.Text(text.Value), null, null);
				case PathExpr path:
					return resolve(path);
				case CallExpr c when call(c, Number, Text) is { } result:
					return result;
				case CallExpr c when IsKeyConstructor(c.Target.ToString()):
					return (null, null, null);
				default:
					return (null, null, $"unsupported expression {expr}");
			}
		}
		catch (Exception ex) when (ex is FormatException or InvalidOperationException)
		{
			return (null, null, ex.Message);
		}
	}

	private static bool IsKeyConstructor(string name) => name is "ColorToken" or "ShapeToken" or "TypographyToken" or "MotionSchemeToken";

	// The *Key objects enumerate ids (val Primary = ColorToken(9)); they are references, not tokens.
	private bool IsKeyDeclaration(Declaration declaration)
		=> declaration.Expr is CallExpr call && IsKeyConstructor(call.Target.ToString());

	private string ComposeKey(Declaration declaration)
		=> _flutterKeyByCompose.TryGetValue(declaration, out var key) ? key : $"compose:{declaration.Container}.{declaration.Member}";

	private static string ColorRoleName(Declaration role)
		=> role.MdName is { } md && md.StartsWith("md.sys.color.", StringComparison.Ordinal) ? md["md.sys.color.".Length..] : Kebab(role.Member);

	/// <summary><c>md.sys.typescale.emphasized.body-large</c> → <c>BodyLargeEmphasized</c>.</summary>
	internal static string TypescaleComposeName(string mdName)
	{
		var name = mdName["md.sys.typescale.".Length..];
		var emphasized = name.StartsWith("emphasized.", StringComparison.Ordinal);
		var style = string.Concat((emphasized ? name["emphasized.".Length..] : name).Split('-').Select(Capitalize));
		return emphasized ? style + "Emphasized" : style;
	}

	/// <summary><c>BodyLargeEmphasized</c> → <c>md.sys.typescale.emphasized.body-large</c>.</summary>
	internal static string TypescaleMdName(string composeName)
		=> composeName.EndsWith("Emphasized", StringComparison.Ordinal)
			? "md.sys.typescale.emphasized." + Kebab(composeName[..^"Emphasized".Length])
			: "md.sys.typescale." + Kebab(composeName);

	/// <summary>Whether two class names name the same token set, ignoring word order and case.</summary>
	internal static bool SameSet(string a, string b)
		=> string.Equals(a, b, StringComparison.OrdinalIgnoreCase)
			|| string.Join(' ', Words(a).Order(StringComparer.Ordinal)) == string.Join(' ', Words(b).Order(StringComparer.Ordinal));

	/// <summary>Splits a Pascal- or camel-case name into lower-case words, keeping a one-letter word with the next (<c>XSmall</c> → <c>xsmall</c>).</summary>
	internal static List<string> Words(string name)
	{
		var raw = WordBoundaryRegex().Split(name).Where(w => w.Length > 0).Select(w => w.ToLowerInvariant()).ToList();
		var words = new List<string>();
		for (var i = 0; i < raw.Count; i++)
		{
			words.Add(raw[i].Length == 1 && i + 1 < raw.Count ? raw[i] + raw[++i] : raw[i]);
		}

		return words;
	}

	internal static string Kebab(string name) => string.Join('-', Words(name));

	private static string Capitalize(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..];

	/// <summary>Whether token version <paramref name="a"/> is newer than <paramref name="b"/> (<c>41.1.19</c> &gt; <c>38.2.83</c> &gt; <c>v0_210</c>).</summary>
	internal static bool IsNewer(string? a, string? b) => ParseVersion(a).CompareTo(ParseVersion(b)) > 0;

	private static Version ParseVersion(string? version)
	{
		if (version is null)
		{
			return new Version(0, 0);
		}

		if (version.StartsWith("v0_", StringComparison.Ordinal) && int.TryParse(version[3..], NumberStyles.None, CultureInfo.InvariantCulture, out var legacy))
		{
			return new Version(0, legacy);
		}

		return Version.TryParse(version, out var parsed) ? parsed : new Version(0, 0);
	}

	private sealed class IgnoreCaseKeyComparer : IEqualityComparer<(string Container, string Member)>
	{
		public bool Equals((string Container, string Member) x, (string Container, string Member) y)
			=> string.Equals(x.Container, y.Container, StringComparison.Ordinal) && string.Equals(x.Member, y.Member, StringComparison.OrdinalIgnoreCase);

		public int GetHashCode((string Container, string Member) obj)
			=> HashCode.Combine(StringComparer.Ordinal.GetHashCode(obj.Container), StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Member));
	}

	[GeneratedRegex("^0x[0-9A-Fa-f]{8}$")]
	private static partial Regex HexColorRegex();

	[GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
	private static partial Regex WordBoundaryRegex();
}
