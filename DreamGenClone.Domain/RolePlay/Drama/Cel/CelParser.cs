namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// B-170 DATA-MODEL section 5.2: recursive-descent CEL parser. Precedence (loosest to tightest): ternary,
/// <c>or</c>, <c>and</c>, <c>not</c>, comparison, additive, multiplicative, unary minus, postfix/member, primary.
/// Parse failures throw <see cref="DramaConfigurationException"/> with <c>DRAMA-CEL-001</c> and a line/column.
/// </summary>
public sealed class CelParser
{
    private readonly IReadOnlyList<CelToken> _tokens;
    private int _position;

    public CelParser(IReadOnlyList<CelToken> tokens)
    {
        _tokens = tokens;
    }

    public static CelExpression Parse(string source)
        => new CelParser(CelLexer.Tokenize(source)).Parse();

    public CelExpression Parse()
    {
        var expression = ParseConditional();
        Expect(CelTokenKind.End, "unexpected trailing input");
        return expression;
    }

    private CelExpression ParseExpression() => ParseConditional();

    private CelExpression ParseConditional()
    {
        var condition = ParseOr();
        if (Match(CelTokenKind.Question))
        {
            var whenTrue = ParseExpression();
            Expect(CelTokenKind.Colon, "expected ':' in conditional");
            var whenFalse = ParseExpression();
            return new CelConditional(condition, whenTrue, whenFalse);
        }

        return condition;
    }

    private CelExpression ParseOr()
    {
        var left = ParseAnd();
        while (Match(CelTokenKind.Or))
        {
            left = new CelBinary(left, "or", ParseAnd());
        }

        return left;
    }

    private CelExpression ParseAnd()
    {
        var left = ParseNot();
        while (Match(CelTokenKind.And))
        {
            left = new CelBinary(left, "and", ParseNot());
        }

        return left;
    }

    private CelExpression ParseNot()
    {
        if (Match(CelTokenKind.Not))
        {
            return new CelUnary("not", ParseNot());
        }

        return ParseComparison();
    }

    private CelExpression ParseComparison()
    {
        var left = ParseSum();
        foreach (var kind in new[]
        {
            CelTokenKind.Eq, CelTokenKind.Ne, CelTokenKind.Lt, CelTokenKind.Le, CelTokenKind.Gt, CelTokenKind.Ge, CelTokenKind.In,
        })
        {
            if (Match(kind))
            {
                return new CelBinary(left, Previous().Text, ParseSum());
            }
        }

        return left;
    }

    private CelExpression ParseSum()
    {
        var left = ParseProduct();
        while (Peek().Kind is CelTokenKind.Plus or CelTokenKind.Minus)
        {
            var op = Advance();
            left = new CelBinary(left, op.Text, ParseProduct());
        }

        return left;
    }

    private CelExpression ParseProduct()
    {
        var left = ParseUnary();
        while (Peek().Kind is CelTokenKind.Star or CelTokenKind.Slash)
        {
            var op = Advance();
            left = new CelBinary(left, op.Text, ParseUnary());
        }

        return left;
    }

    private CelExpression ParseUnary()
    {
        if (Match(CelTokenKind.Minus))
        {
            return new CelUnary("-", ParseUnary());
        }

        return ParsePostfix();
    }

    private CelExpression ParsePostfix()
    {
        var expression = ParsePrimary();
        while (true)
        {
            if (Match(CelTokenKind.Dot))
            {
                var name = Expect(CelTokenKind.Identifier, "expected a member name after '.'");
                if (Match(CelTokenKind.LParen))
                {
                    var arguments = ParseArguments();
                    expression = new CelCall(new CelMember(expression, name.Text), arguments);
                }
                else
                {
                    expression = new CelMember(expression, name.Text);
                }

                continue;
            }

            return expression;
        }
    }

    private CelExpression ParsePrimary()
    {
        if (Match(CelTokenKind.Number))
        {
            return new CelNumber(Previous().Number!.Value);
        }

        if (Match(CelTokenKind.String))
        {
            return new CelString(Previous().Text);
        }

        if (Match(CelTokenKind.True))
        {
            return new CelBool(true);
        }

        if (Match(CelTokenKind.False))
        {
            return new CelBool(false);
        }

        if (Match(CelTokenKind.LBracket))
        {
            var items = new List<CelExpression>();
            if (!Match(CelTokenKind.RBracket))
            {
                items.Add(ParseExpression());
                while (Match(CelTokenKind.Comma))
                {
                    items.Add(ParseExpression());
                }

                Expect(CelTokenKind.RBracket, "expected ']'");
            }

            return new CelList(items);
        }

        if (Match(CelTokenKind.LBrace))
        {
            var fields = new List<CelObjectField>();
            if (!Match(CelTokenKind.RBrace))
            {
                fields.Add(ParseObjectField());
                while (Match(CelTokenKind.Comma))
                {
                    fields.Add(ParseObjectField());
                }

                Expect(CelTokenKind.RBrace, "expected '}'");
            }

            return new CelObject(fields);
        }

        if (Match(CelTokenKind.Identifier))
        {
            var name = Previous();
            if (Match(CelTokenKind.LParen))
            {
                return new CelCall(new CelIdentifier(name.Text), ParseArguments());
            }

            return new CelIdentifier(name.Text);
        }

        if (Match(CelTokenKind.LParen))
        {
            var inner = ParseExpression();
            Expect(CelTokenKind.RParen, "expected ')'");
            return inner;
        }

        throw Error("expected an expression");
    }

    private CelObjectField ParseObjectField()
    {
        var name = Expect(CelTokenKind.Identifier, "expected a field name");
        Expect(CelTokenKind.Colon, "expected ':' after field name");
        return new CelObjectField(name.Text, ParseExpression());
    }

    private IReadOnlyList<CelArgument> ParseArguments()
    {
        var arguments = new List<CelArgument>();
        if (!Match(CelTokenKind.RParen))
        {
            arguments.Add(ParseArgument());
            while (Match(CelTokenKind.Comma))
            {
                arguments.Add(ParseArgument());
            }

            Expect(CelTokenKind.RParen, "expected ')'");
        }

        return arguments;
    }

    private CelArgument ParseArgument()
    {
        if (Peek().Kind == CelTokenKind.Identifier && Peek(1).Kind == CelTokenKind.Colon)
        {
            var name = Advance();
            Advance(); // colon
            return new CelArgument(name.Text, ParseExpression());
        }

        return new CelArgument(null, ParseExpression());
    }

    private bool Match(CelTokenKind kind)
    {
        if (Peek().Kind != kind)
        {
            return false;
        }

        _position++;
        return true;
    }

    private CelToken Expect(CelTokenKind kind, string message)
    {
        if (Peek().Kind != kind)
        {
            throw Error(message);
        }

        return Advance();
    }

    private CelToken Advance() => _tokens[_position++];

    private CelToken Peek(int offset = 0)
        => _position + offset < _tokens.Count ? _tokens[_position + offset] : _tokens[^1];

    private CelToken Previous() => _tokens[_position - 1];

    private DramaConfigurationException Error(string message)
    {
        var token = Peek();
        return new DramaConfigurationException(
            "DRAMA-CEL-001",
            $"{message} at line {token.Line}, column {token.Column}.");
    }
}
