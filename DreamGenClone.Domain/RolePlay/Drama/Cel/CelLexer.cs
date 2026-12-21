using System.Text;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

public enum CelTokenKind
{
    Number,
    String,
    Identifier,
    Or,
    And,
    Not,
    In,
    True,
    False,
    Eq,
    Ne,
    Lt,
    Le,
    Gt,
    Ge,
    Plus,
    Minus,
    Star,
    Slash,
    Question,
    Colon,
    Comma,
    Dot,
    LParen,
    RParen,
    LBracket,
    RBracket,
    LBrace,
    RBrace,
    End,
}

public sealed record CelToken(CelTokenKind Kind, string Text, decimal? Number, int Line, int Column);

/// <summary>B-170 DATA-MODEL section 5.2: the CEL lexer. Numbers are decimal literals; strings use single quotes.</summary>
public static class CelLexer
{
    public static IReadOnlyList<CelToken> Tokenize(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var tokens = new List<CelToken>();
        var i = 0;
        var line = 1;
        var column = 1;

        void Advance(int count = 1)
        {
            for (var k = 0; k < count; k++)
            {
                if (i < source.Length && source[i] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }

                i++;
            }
        }

        while (i < source.Length)
        {
            var c = source[i];

            if (char.IsWhiteSpace(c))
            {
                Advance();
                continue;
            }

            if (char.IsDigit(c))
            {
                var start = i;
                var startLine = line;
                var startColumn = column;
                while (i < source.Length && char.IsDigit(source[i]))
                {
                    Advance();
                }

                if (i < source.Length && source[i] == '.')
                {
                    Advance();
                    while (i < source.Length && char.IsDigit(source[i]))
                    {
                        Advance();
                    }
                }

                var text = source[start..i];
                var value = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                tokens.Add(new CelToken(CelTokenKind.Number, text, value, startLine, startColumn));
                continue;
            }

            if (c == '\'')
            {
                var startLine = line;
                var startColumn = column;
                Advance();
                var sb = new StringBuilder();
                while (i < source.Length && source[i] != '\'')
                {
                    sb.Append(source[i]);
                    Advance();
                }

                if (i >= source.Length)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-001",
                        $"Unterminated string at line {startLine}, column {startColumn}.");
                }

                Advance(); // closing quote
                tokens.Add(new CelToken(CelTokenKind.String, sb.ToString(), null, startLine, startColumn));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                var startLine = line;
                var startColumn = column;
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_'))
                {
                    Advance();
                }

                var text = source[start..i];
                tokens.Add(text switch
                {
                    "or" => new CelToken(CelTokenKind.Or, text, null, startLine, startColumn),
                    "and" => new CelToken(CelTokenKind.And, text, null, startLine, startColumn),
                    "not" => new CelToken(CelTokenKind.Not, text, null, startLine, startColumn),
                    "in" => new CelToken(CelTokenKind.In, text, null, startLine, startColumn),
                    "true" => new CelToken(CelTokenKind.True, text, null, startLine, startColumn),
                    "false" => new CelToken(CelTokenKind.False, text, null, startLine, startColumn),
                    _ => new CelToken(CelTokenKind.Identifier, text, null, startLine, startColumn),
                });
                continue;
            }

            var startLine2 = line;
            var startColumn2 = column;
            switch (c)
            {
                case '=' when i + 1 < source.Length && source[i + 1] == '=':
                    tokens.Add(new CelToken(CelTokenKind.Eq, "==", null, startLine2, startColumn2));
                    Advance(2);
                    break;
                case '!' when i + 1 < source.Length && source[i + 1] == '=':
                    tokens.Add(new CelToken(CelTokenKind.Ne, "!=", null, startLine2, startColumn2));
                    Advance(2);
                    break;
                case '<' when i + 1 < source.Length && source[i + 1] == '=':
                    tokens.Add(new CelToken(CelTokenKind.Le, "<=", null, startLine2, startColumn2));
                    Advance(2);
                    break;
                case '>' when i + 1 < source.Length && source[i + 1] == '=':
                    tokens.Add(new CelToken(CelTokenKind.Ge, ">=", null, startLine2, startColumn2));
                    Advance(2);
                    break;
                case '<':
                    tokens.Add(new CelToken(CelTokenKind.Lt, "<", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '>':
                    tokens.Add(new CelToken(CelTokenKind.Gt, ">", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '+':
                    tokens.Add(new CelToken(CelTokenKind.Plus, "+", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '-':
                    tokens.Add(new CelToken(CelTokenKind.Minus, "-", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '*':
                    tokens.Add(new CelToken(CelTokenKind.Star, "*", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '/':
                    tokens.Add(new CelToken(CelTokenKind.Slash, "/", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '?':
                    tokens.Add(new CelToken(CelTokenKind.Question, "?", null, startLine2, startColumn2));
                    Advance();
                    break;
                case ':':
                    tokens.Add(new CelToken(CelTokenKind.Colon, ":", null, startLine2, startColumn2));
                    Advance();
                    break;
                case ',':
                    tokens.Add(new CelToken(CelTokenKind.Comma, ",", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '.':
                    tokens.Add(new CelToken(CelTokenKind.Dot, ".", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '(':
                    tokens.Add(new CelToken(CelTokenKind.LParen, "(", null, startLine2, startColumn2));
                    Advance();
                    break;
                case ')':
                    tokens.Add(new CelToken(CelTokenKind.RParen, ")", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '[':
                    tokens.Add(new CelToken(CelTokenKind.LBracket, "[", null, startLine2, startColumn2));
                    Advance();
                    break;
                case ']':
                    tokens.Add(new CelToken(CelTokenKind.RBracket, "]", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '{':
                    tokens.Add(new CelToken(CelTokenKind.LBrace, "{", null, startLine2, startColumn2));
                    Advance();
                    break;
                case '}':
                    tokens.Add(new CelToken(CelTokenKind.RBrace, "}", null, startLine2, startColumn2));
                    Advance();
                    break;
                default:
                    throw new DramaConfigurationException(
                        "DRAMA-CEL-001",
                        $"Unexpected character '{c}' at line {startLine2}, column {startColumn2}.");
            }
        }

        tokens.Add(new CelToken(CelTokenKind.End, string.Empty, null, line, column));
        return tokens;
    }
}
