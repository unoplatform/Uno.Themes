using System.Text;

namespace Uno.Themes.MaterialTokens;

/// <summary>
/// Material token pipeline for Uno.Themes (specs/15-material-v3, plan phase 1).
/// </summary>
/// <remarks>
/// <code>
/// dotnet run --project build/material-tokens/MaterialTokens -- &lt;command&gt;
///
///   build               sync the pinned upstream files, rebuild tokens.json, then generate
///   generate            write the XAML of token-map.json from tokens.json (offline)
///   check               exit 1 when a generated XAML file is stale (offline; what CI runs)
///   check --upstream    also re-read the pinned upstream files and exit 1 when tokens.json is stale
///   bump &lt;id&gt; &lt;commit&gt;  pin a source (compose, flutter) to another commit, rebuild, print the token diff
/// </code>
/// </remarks>
internal static class Program
{
	public static async Task<int> Main(string[] args)
	{
		try
		{
			var paths = ToolPaths.Find(Environment.CurrentDirectory);
			return args switch
			{
				["build"] => await BuildAsync(paths, UpstreamLock.Parse(await File.ReadAllTextAsync(paths.Lock))),
				["generate"] => Generate(paths, check: false),
				["check"] => Generate(paths, check: true),
				["check", "--upstream"] => await CheckUpstreamAsync(paths),
				["bump", var id, var commit] => await BumpAsync(paths, id, commit),
				_ => Usage(),
			};
		}
		catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or HttpRequestException or FileNotFoundException or FormatException or System.Text.Json.JsonException)
		{
			Console.Error.WriteLine(ex.Message);
			return 1;
		}
	}

	private static int Usage()
	{
		Console.Error.WriteLine("Usage: MaterialTokens build | generate | check [--upstream] | bump <compose|flutter> <commit>");
		return 2;
	}

	private static async Task<TokenDatabase> ReadUpstreamAsync(ToolPaths paths, UpstreamLock upstream)
	{
		using var http = UpstreamCache.CreateClient();
		var cache = new UpstreamCache(paths.Cache, http, Console.Out);
		var files = new Dictionary<string, List<TokenFile>>(StringComparer.Ordinal);

		foreach (var source in upstream.Sources)
		{
			var parsed = new List<TokenFile>();
			foreach (var path in await cache.SyncAsync(source, CancellationToken.None))
			{
				var text = await File.ReadAllTextAsync(path);
				var name = Path.GetFileName(path);
				parsed.Add(source.Id switch
				{
					"compose" => KotlinTokenParser.Parse(name, text),
					"flutter" => DartTokenParser.Parse(name, text),
					_ => throw new InvalidOperationException($"Unknown upstream source '{source.Id}'."),
				});
			}

			files[source.Id] = parsed;
		}

		var sources = upstream.Sources
			.Select(s => new SourceInfo(s.Id, s.Repository, s.Commit, MainVersion(files[s.Id]), s.License))
			.ToList();
		return TokenBuilder.Build(files["flutter"], files["compose"], sources);
	}

	// The token version most files of a source carry (a few Compose files lag behind).
	private static string? MainVersion(IEnumerable<TokenFile> files)
		=> files.Where(f => f.Version is not null).GroupBy(f => f.Version).MaxBy(g => g.Count())?.Key;

	// The lock and tokens.json are written only once the upstream files were read, so a failed sync
	// (a mistyped commit, a network error, a hash mismatch) leaves both as they were.
	private static async Task<int> BuildAsync(ToolPaths paths, UpstreamLock upstream)
	{
		var tokens = await ReadUpstreamAsync(paths, upstream);

		TextFiles.Write(paths.Lock, upstream.Serialize());
		TextFiles.Write(paths.Tokens, tokens.Serialize());
		Console.WriteLine($"tokens.json: {tokens.Tokens.Count} tokens ({Summary(tokens)}), {tokens.Issues.Count} issues");

		return Generate(paths, check: false);
	}

	private static string Summary(TokenDatabase tokens)
		=> string.Join(", ", tokens.Tokens.Values.GroupBy(t => t.From).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}"));

	private static int Generate(ToolPaths paths, bool check)
	{
		var tokens = TokenDatabase.Deserialize(File.ReadAllText(paths.Tokens));
		var map = TokenMap.Parse(File.ReadAllText(paths.Map));
		var stale = new List<string>();

		foreach (var (relative, content) in XamlEmitter.Render(map, tokens))
		{
			var path = Path.Join(paths.Repo, relative);
			if (File.Exists(path) && TextFiles.Same(File.ReadAllText(path), content))
			{
				continue;
			}

			if (check)
			{
				stale.Add(relative);
			}
			else
			{
				TextFiles.Write(path, content);
				Console.WriteLine($"wrote {relative}");
			}
		}

		if (stale.Count > 0)
		{
			Console.Error.WriteLine("Generated XAML is out of date; run `dotnet run --project build/material-tokens/MaterialTokens -- generate`:");
			stale.ForEach(s => Console.Error.WriteLine("  " + s));
			return 1;
		}

		if (check)
		{
			Console.WriteLine("Generated Material token XAML is up to date.");
		}

		return 0;
	}

	private static async Task<int> CheckUpstreamAsync(ToolPaths paths)
	{
		var upstream = UpstreamLock.Parse(await File.ReadAllTextAsync(paths.Lock));
		var expected = (await ReadUpstreamAsync(paths, upstream)).Serialize();
		if (!TextFiles.Same(expected, await File.ReadAllTextAsync(paths.Tokens)))
		{
			Console.Error.WriteLine("tokens.json does not match the pinned upstream files; run `... -- build`.");
			return 1;
		}

		Console.WriteLine("tokens.json matches the pinned upstream files.");
		return Generate(paths, check: true);
	}

	private static async Task<int> BumpAsync(ToolPaths paths, string id, string commit)
	{
		var upstream = UpstreamLock.Parse(await File.ReadAllTextAsync(paths.Lock));
		var source = upstream.Sources.SingleOrDefault(s => s.Id == id)
			?? throw new InvalidOperationException($"No upstream source '{id}' in upstream.lock.json.");
		var before = File.Exists(paths.Tokens) ? TokenDatabase.Deserialize(await File.ReadAllTextAsync(paths.Tokens)) : null;

		source.Commit = commit;
		source.Files = new(StringComparer.Ordinal);

		var result = await BuildAsync(paths, upstream);
		if (before is not null)
		{
			var after = TokenDatabase.Deserialize(await File.ReadAllTextAsync(paths.Tokens));
			Console.WriteLine(TokenDiff.Describe(before, after));
		}

		return result;
	}
}

/// <summary>
/// Text output that survives git's line-ending conversion: the tool generates LF, writes a file with the
/// line endings it already has (a checkout under <c>core.autocrlf</c> has CRLF; a Linux CI checkout has LF)
/// and compares regardless of them.
/// </summary>
internal static class TextFiles
{
	public static bool Same(string a, string b) => a.ReplaceLineEndings("\n") == b.ReplaceLineEndings("\n");

	public static void Write(string path, string content)
	{
		var newLine = File.Exists(path)
			? (File.ReadAllText(path).Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n")
			: Environment.NewLine;
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content.ReplaceLineEndings(newLine), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}
}

/// <summary>The files the tool reads and writes.</summary>
internal sealed record ToolPaths(string Repo, string Root)
{
	public string Lock => Path.Join(Root, "upstream.lock.json");

	public string Tokens => Path.Join(Root, "tokens.json");

	public string Map => Path.Join(Root, "token-map.json");

	public string Cache => Path.Join(Root, ".cache");

	/// <summary>Finds the repository from <paramref name="start"/> or any of its parents.</summary>
	public static ToolPaths Find(string start)
	{
		for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
		{
			var root = Path.Join(directory.FullName, "build", "material-tokens");
			if (File.Exists(Path.Join(root, "upstream.lock.json")))
			{
				return new ToolPaths(directory.FullName, root);
			}
		}

		throw new FileNotFoundException($"build/material-tokens/upstream.lock.json not found above {start}.");
	}
}

/// <summary>Summarizes what a token bump changed.</summary>
internal static class TokenDiff
{
	public static string Describe(TokenDatabase before, TokenDatabase after)
	{
		var added = after.Tokens.Keys.Except(before.Tokens.Keys).ToList();
		var removed = before.Tokens.Keys.Except(after.Tokens.Keys).ToList();
		var changed = after.Tokens
			.Where(p => before.Tokens.TryGetValue(p.Key, out var old) && old.Value.Canonical != p.Value.Value.Canonical)
			.Select(p => $"{p.Key}: {before.Tokens[p.Key].Value.Canonical} → {p.Value.Value.Canonical}")
			.ToList();

		var builder = new StringBuilder();
		builder.AppendLine($"Token diff: {added.Count} added, {removed.Count} removed, {changed.Count} changed values.");
		foreach (var line in changed.Take(50))
		{
			builder.AppendLine("  ~ " + line);
		}

		if (changed.Count > 50)
		{
			builder.AppendLine($"  … {changed.Count - 50} more");
		}

		return builder.ToString();
	}
}
