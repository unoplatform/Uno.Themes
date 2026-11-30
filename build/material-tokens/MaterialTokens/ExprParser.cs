using System.Globalization;
using System.Text;

namespace Uno.Themes.MaterialTokens;

/// <summary>A parsed token expression, before it is interpreted against a token source.</summary>
internal abstract record Expr;

/// <summary>A numeric literal, with the Kotlin unit suffix (<c>dp</c>, <c>sp</c>) when there is one.</summary>
internal sealed record NumberExpr(double Value, string? Unit = null) : Expr;

internal sealed record StringExpr(string Value) : Expr;

/// <summary>A dotted name such as <c>ColorSchemeKeyTokens.Primary</c> or <c>CircleShape</c>.</summary>
internal sealed record PathExpr(IReadOnlyList<string> Parts) : Expr
{
	public override string ToString() => string.Join('.', Parts);
}

internal sealed record CallExpr(PathExpr Target, IReadOnlyList<Argument> Arguments) : Expr
{
	public Expr? Named(string name) => Arguments.FirstOrDefault(a => a.Name == name)?.Value;
}

internal sealed record Argument(string? Name, Expr Value);

/// <summary>
/// Parses the small expression grammar the generated Compose (Kotlin) and Flutter (Dart) token
/// files use: numbers with optional suffixes, strings, dotted names and calls with positional or
/// named arguments. Anything else is reported as a <see cref="FormatException"/> so an unknown form
/// is never silently skipped.
/// </summary>
internal sealed class ExprParser
{
	private readonly string _text;
	private int _position;

	private ExprParser(string text, int position)
	{
		_text = text;
		_position = position;
	}

	/// <summary>Parses one expression starting at <paramref name="position"/>.</summary>
	/// <returns>The expression and the position right after it.</returns>
	public static (Expr Expr, int End) Parse(string text, int position)
	{
		var parser = new ExprParser(text, position);
		var expr = parser.ParseExpression();
		return (expr, parser._position);
	}

	/// <summary>Parses a whole string as one expression.</summary>
	public static Expr Parse(string text)
	{
		var (expr, end) = Parse(text, 0);
		var parser = new ExprParser(text, end);
		parser.SkipWhitespace();
		if (parser._position != text.Length)
		{
			throw new FormatException($"Unexpected '{text[parser._position..]}' after expression in '{text}'.");
		}

		return expr;
	}

	private Expr ParseExpression()
	{
		SkipWhitespace();
		var expr = ParsePrimary();

		while (true)
		{
			var save = _position;
			SkipInlineWhitespace();
			if (Peek() == '.' && _position + 1 < _text.Length && IsIdentifierStart(_text[_position + 1]))
			{
				_position++;
				var member = ReadIdentifier();
				expr = expr switch
				{
					NumberExpr number when number.Unit is null && member is "dp" or "sp" => number with { Unit = member },
					PathExpr path => new PathExpr([.. path.Parts, member]),
					_ => throw Error($"Member access '.{member}' is not supported here"),
				};
			}
			else if (Peek() == '(' && expr is PathExpr target)
			{
				_position++;
				expr = new CallExpr(target, ParseArguments());
			}
			else
			{
				_position = save;
				return expr;
			}
		}
	}

	private Expr ParsePrimary()
	{
		var c = Peek();
		if (c is '\'' or '"')
		{
			return new StringExpr(ReadString());
		}

		if (char.IsDigit(c) || (c == '-' && _position + 1 < _text.Length && char.IsDigit(_text[_position + 1])))
		{
			return ReadNumber();
		}

		if (IsIdentifierStart(c))
		{
			return new PathExpr([ReadIdentifier()]);
		}

		throw Error("Expected a number, a string or a name");
	}

	private List<Argument> ParseArguments()
	{
		var arguments = new List<Argument>();
		while (true)
		{
			SkipWhitespace();
			if (Peek() == ')')
			{
				_position++;
				return arguments;
			}

			string? name = null;
			var save = _position;
			if (IsIdentifierStart(Peek()))
			{
				var identifier = ReadIdentifier();
				SkipWhitespace();
				if (Peek() is ':' or '=')
				{
					_position++;
					name = identifier;
				}
				else
				{
					_position = save;
				}
			}

			arguments.Add(new Argument(name, ParseExpression()));
			SkipWhitespace();
			if (Peek() == ',')
			{
				_position++;
			}
			else if (Peek() != ')')
			{
				throw Error("Expected ',' or ')'");
			}
		}
	}

	private NumberExpr ReadNumber()
	{
		var start = _position;
		if (Peek() == '-')
		{
			_position++;
		}

		if (Peek() == '0' && _position + 1 < _text.Length && _text[_position + 1] is 'x' or 'X')
		{
			_position += 2;
			var hexStart = _position;
			while (_position < _text.Length && Uri.IsHexDigit(_text[_position]))
			{
				_position++;
			}

			return new NumberExpr(ulong.Parse(_text[hexStart.._position], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
		}

		while (_position < _text.Length && char.IsDigit(_text[_position]))
		{
			_position++;
		}

		// A '.' followed by a digit is a fraction; followed by a letter it is a member access (16.sp).
		if (Peek() == '.' && _position + 1 < _text.Length && char.IsDigit(_text[_position + 1]))
		{
			_position++;
			while (_position < _text.Length && char.IsDigit(_text[_position]))
			{
				_position++;
			}
		}

		var value = double.Parse(_text[start.._position], NumberStyles.Float, CultureInfo.InvariantCulture);

		// Kotlin Float suffix.
		if (Peek() is 'f' or 'F')
		{
			_position++;
		}

		return new NumberExpr(value);
	}

	private string ReadString()
	{
		var quote = _text[_position++];
		var builder = new StringBuilder();
		while (_position < _text.Length && _text[_position] != quote)
		{
			if (_text[_position] == '\\' && _position + 1 < _text.Length)
			{
				_position++;
			}

			builder.Append(_text[_position++]);
		}

		if (_position >= _text.Length)
		{
			throw Error("Unterminated string");
		}

		_position++;
		return builder.ToString();
	}

	private string ReadIdentifier()
	{
		var start = _position;
		while (_position < _text.Length && (char.IsLetterOrDigit(_text[_position]) || _text[_position] == '_'))
		{
			_position++;
		}

		return _text[start.._position];
	}

	private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';

	private char Peek() => _position < _text.Length ? _text[_position] : '\0';

	private void SkipWhitespace()
	{
		while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
		{
			_position++;
		}
	}

	// Kotlin statements end at a line break, so a postfix operator must sit on the same line.
	private void SkipInlineWhitespace()
	{
		while (_position < _text.Length && _text[_position] is ' ' or '\t')
		{
			_position++;
		}
	}

	private FormatException Error(string message)
	{
		var end = Math.Min(_text.Length, _position + 40);
		return new FormatException($"{message} at '{_text[_position..end]}'.");
	}
}
