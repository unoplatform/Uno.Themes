using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Uno.Themes.MaterialTokens;

/// <summary>
/// The pinned upstream token sources (<c>upstream.lock.json</c>): a repository, a commit, a folder and
/// the SHA-256 of every file read from it, so a sync is reproducible and a changed file is caught.
/// </summary>
internal sealed class UpstreamLock
{
	public required List<UpstreamSource> Sources { get; init; }

	public static UpstreamLock Parse(string json)
		=> JsonSerializer.Deserialize<UpstreamLock>(json, TokenMap.JsonOptions) ?? throw new FormatException("upstream.lock.json is empty.");

	public string Serialize()
		=> JsonSerializer.Serialize(this, new JsonSerializerOptions(TokenMap.JsonOptions) { WriteIndented = true, IndentCharacter = '\t', IndentSize = 1 }).ReplaceLineEndings("\n") + "\n";
}

internal sealed class UpstreamSource
{
	/// <summary><c>compose</c> or <c>flutter</c>.</summary>
	public required string Id { get; init; }

	/// <summary>GitHub <c>owner/name</c>.</summary>
	public required string Repository { get; init; }

	public required string Commit { get; set; }

	/// <summary>The folder holding the token files.</summary>
	public required string Path { get; init; }

	/// <summary>The token file extension (<c>.kt</c>, <c>.dart</c>).</summary>
	public required string Extension { get; init; }

	/// <summary>The SPDX license of the files, for attribution.</summary>
	public required string License { get; init; }

	/// <summary>File name → lower-case hex SHA-256. Empty until the first sync at <see cref="Commit"/>.</summary>
	public SortedDictionary<string, string> Files { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>Downloads the pinned upstream files into a local cache and checks them against the lock.</summary>
internal sealed class UpstreamCache(string cacheRoot, HttpClient http, TextWriter log)
{
	public static HttpClient CreateClient()
	{
		var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
		http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("uno-themes-material-tokens", "1.0"));
		if ((Environment.GetEnvironmentVariable("GITHUB_TOKEN") ?? Environment.GetEnvironmentVariable("GH_TOKEN")) is { Length: > 0 } token)
		{
			http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
		}

		return http;
	}

	/// <summary>
	/// Makes every file of <paramref name="source"/> available locally and returns their paths. A source
	/// without file hashes (a new or bumped pin) is listed from GitHub and its hashes recorded.
	/// </summary>
	/// <exception cref="InvalidDataException">A downloaded file does not match its locked hash.</exception>
	public async Task<IReadOnlyList<string>> SyncAsync(UpstreamSource source, CancellationToken ct)
	{
		var directory = System.IO.Path.Join(cacheRoot, source.Id, source.Commit);
		Directory.CreateDirectory(directory);

		if (source.Files.Count == 0)
		{
			foreach (var name in await ListAsync(source, ct))
			{
				source.Files[name] = "";
			}
		}

		var paths = new List<string>();
		foreach (var (name, expected) in source.Files.ToList())
		{
			var path = System.IO.Path.Join(directory, name);
			if (!File.Exists(path) || (expected.Length > 0 && Hash(await File.ReadAllBytesAsync(path, ct)) != expected))
			{
				var url = $"https://raw.githubusercontent.com/{source.Repository}/{source.Commit}/{source.Path}/{name}";
				await File.WriteAllBytesAsync(path, await http.GetByteArrayAsync(url, ct), ct);
			}

			var actual = Hash(await File.ReadAllBytesAsync(path, ct));
			if (expected.Length == 0)
			{
				source.Files[name] = actual;
			}
			else if (actual != expected)
			{
				throw new InvalidDataException($"{source.Repository}@{source.Commit} {source.Path}/{name} has SHA-256 {actual}, but upstream.lock.json pins {expected}.");
			}

			paths.Add(path);
		}

		log.WriteLine($"{source.Id}: {paths.Count} files at {source.Repository}@{source.Commit[..7]}");
		return paths;
	}

	private async Task<IReadOnlyList<string>> ListAsync(UpstreamSource source, CancellationToken ct)
	{
		var url = $"https://api.github.com/repos/{source.Repository}/contents/{source.Path}?ref={source.Commit}";
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
		using var response = await http.SendAsync(request, ct);
		response.EnsureSuccessStatusCode();

		var entries = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!.AsArray();
		return entries
			.Where(e => e!["type"]!.GetValue<string>() == "file")
			.Select(e => e!["name"]!.GetValue<string>())
			.Where(n => n.EndsWith(source.Extension, StringComparison.Ordinal))
			.Order(StringComparer.Ordinal)
			.ToList();
	}

	private static string Hash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));
}
