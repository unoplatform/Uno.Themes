using System.Text.RegularExpressions;

namespace Uno.Themes.MaterialTokens;

/// <summary>One <c>static const</c> / <c>val</c> declaration read from an upstream token file.</summary>
/// <param name="Container">The Dart class or Kotlin object declaring it (e.g. <c>TokenButtonSmall</c>, <c>ButtonSmallTokens</c>).</param>
/// <param name="Member">The member name (e.g. <c>containerHeight</c>, <c>ContainerHeight</c>).</param>
/// <param name="MdName">The <c>md.*</c> token name from the Dart doc comment, when the source states it.</param>
/// <param name="Expr">The parsed value expression, or <c>null</c> when it could not be parsed.</param>
/// <param name="Error">Why the expression could not be parsed.</param>
/// <param name="Outdated">Whether upstream marks the value as knowingly outdated (Compose <c>TODO(b/588071802)</c>).</param>
internal sealed record Declaration(string Container, string Member, string? MdName, Expr? Expr, string? Error, bool Outdated = false);

/// <summary>The declarations of one upstream token file.</summary>
internal sealed record TokenFile(string FileName, string? Version, IReadOnlyList<string> Containers, IReadOnlyList<Declaration> Declarations);

/// <summary>Reads the generated Flutter <c>material_ui</c> token data files (<c>tool/gen_defaults/data/*.dart</c>).</summary>
internal static partial class DartTokenParser
{
	public static TokenFile Parse(string fileName, string text)
	{
		var version = VersionRegex().Match(text) is { Success: true } v ? v.Groups[1].Value : null;
		var containers = new List<string>();
		var declarations = new List<Declaration>();

		foreach (Match container in ContainerRegex().Matches(text))
		{
			var kind = container.Groups[1].Value;
			var name = container.Groups[2].Value;
			var body = Body(text, container.Index + container.Length - 1);
			containers.Add(name);

			if (kind == "enum")
			{
				foreach (Match entry in EnumEntryRegex().Matches(body))
				{
					declarations.Add(new Declaration(name, entry.Groups[2].Value, entry.Groups[1].Value, new PathExpr([name, entry.Groups[2].Value]), null));
				}

				continue;
			}

			foreach (Match member in StaticConstRegex().Matches(body))
			{
				var md = member.Groups[1].Success ? member.Groups[1].Value : null;
				var memberName = member.Groups[2].Value;
				try
				{
					var (expr, end) = ExprParser.Parse(body, member.Index + member.Length);
					var rest = body.AsSpan(end).TrimStart();
					if (rest.IsEmpty || rest[0] != ';')
					{
						throw new FormatException($"Expected ';' after the value of {name}.{memberName}.");
					}

					declarations.Add(new Declaration(name, memberName, md, expr, null));
				}
				catch (FormatException ex)
				{
					declarations.Add(new Declaration(name, memberName, md, null, ex.Message));
				}
			}
		}

		return new TokenFile(fileName, version, containers, declarations);
	}

	/// <summary>Returns the text between the brace at <paramref name="openBrace"/> and its match.</summary>
	internal static string Body(string text, int openBrace)
	{
		var depth = 0;
		for (var i = openBrace; i < text.Length; i++)
		{
			switch (text[i])
			{
				case '{':
					depth++;
					break;
				case '}':
					if (--depth == 0)
					{
						return text[(openBrace + 1)..i];
					}

					break;
				case '/' when i + 1 < text.Length && text[i + 1] == '/':
					while (i < text.Length && text[i] != '\n')
					{
						i++;
					}

					break;
				case '\'' or '"':
					var quote = text[i];
					while (++i < text.Length && text[i] != quote)
					{
					}

					break;
			}
		}

		throw new FormatException($"Unbalanced braces after position {openBrace}.");
	}

	[GeneratedRegex(@"^//\s*Version:\s*(\S+)", RegexOptions.Multiline)]
	private static partial Regex VersionRegex();

	[GeneratedRegex(@"^(class|enum)\s+(\w+)\s*\{", RegexOptions.Multiline)]
	private static partial Regex ContainerRegex();

	// The md name is the first /// line; further /// lines may follow it before the declaration.
	[GeneratedRegex(@"(?:///\s*(md\.[\w.\-]+)[ \t]*\r?\n(?:[ \t]*///[^\n]*\n)*\s*)?static\s+const\s+[\w<>?]+\s+(\w+)\s*=")]
	private static partial Regex StaticConstRegex();

	[GeneratedRegex(@"///\s*(md\.[\w.\-]+)\s*\n\s*(\w+)\s*[,;]")]
	private static partial Regex EnumEntryRegex();
}

/// <summary>Reads the generated Compose Material3 token objects (<c>material3/tokens/*.kt</c>).</summary>
internal static partial class KotlinTokenParser
{
	/// <summary>The marker Compose puts on a token value it knowingly keeps outdated.</summary>
	public const string OutdatedMarker = "TODO(b/588071802)";

	public static TokenFile Parse(string fileName, string text)
	{
		var version = VersionRegex().Match(text) is { Success: true } v ? v.Groups[1].Value : null;
		var containers = new List<string>();
		var declarations = new List<Declaration>();

		foreach (Match container in ObjectRegex().Matches(text))
		{
			var name = container.Groups[1].Value;
			var body = DartTokenParser.Body(text, container.Index + container.Length - 1);
			containers.Add(name);

			var previousEnd = 0;
			foreach (Match member in ValRegex().Matches(body))
			{
				if (member.Index < previousEnd)
				{
					continue;
				}

				var memberName = member.Groups[1].Value;
				var outdated = body.AsSpan(previousEnd, member.Index - previousEnd).Contains(OutdatedMarker, StringComparison.Ordinal);
				try
				{
					var (expr, end) = ExprParser.Parse(body, member.Index + member.Length);
					ExpectEndOfStatement(body, end, name, memberName);
					declarations.Add(new Declaration(name, memberName, null, expr, null, outdated));
					previousEnd = end;
				}
				catch (FormatException ex)
				{
					declarations.Add(new Declaration(name, memberName, null, null, ex.Message, outdated));
					previousEnd = member.Index + member.Length;
				}
			}
		}

		return new TokenFile(fileName, version, containers, declarations);
	}

	// A Kotlin statement ends at a line break: anything else after the value (an operator, an exponent)
	// is a form the expression parser does not know and must not be dropped silently.
	private static void ExpectEndOfStatement(string body, int end, string container, string member)
	{
		var position = end;
		while (position < body.Length && body[position] is ' ' or '\t')
		{
			position++;
		}

		var rest = body.AsSpan(position);
		if (!(rest.IsEmpty || rest[0] is '\r' or '\n' or '}' || rest.StartsWith("//", StringComparison.Ordinal)))
		{
			var line = rest.ToString().Split('\n')[0].TrimEnd();
			throw new FormatException($"Unexpected '{line}' after the value of {container}.{member}.");
		}
	}

	[GeneratedRegex(@"^//\s*VERSION:\s*(\S+)", RegexOptions.Multiline)]
	private static partial Regex VersionRegex();

	// Only objects hold tokens; the value classes (ColorToken, …) and TypographyTokens (a TextStyle
	// builder over TypeScaleTokens) are classes and are skipped.
	[GeneratedRegex(@"^(?:internal\s+)?object\s+(\w+)\s*\{", RegexOptions.Multiline)]
	private static partial Regex ObjectRegex();

	[GeneratedRegex(@"\b(?:inline\s+val|const\s+val|val)\s+(\w+)\s*(?::\s*[\w.<>?]+\s*)?(?:(?:inline\s+)?get\(\)\s*)?=")]
	private static partial Regex ValRegex();
}
