using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

public sealed class CelParserTests
{
    private static CelExpression Parse(string source) => CelParser.Parse(source);

    [Fact]
    public void Number()
        => Assert.Equal(new CelNumber(1.5m), Parse("1.5"));

    [Fact]
    public void String()
        => Assert.Equal(new CelString("hello"), Parse("'hello'"));

    [Fact]
    public void BoolLiterals()
    {
        Assert.Equal(new CelBool(true), Parse("true"));
        Assert.Equal(new CelBool(false), Parse("false"));
    }

    [Fact]
    public void Identifier()
        => Assert.Equal(new CelIdentifier("need"), Parse("need"));

    [Fact]
    public void MemberPath()
        => Assert.Equal(
            new CelMember(new CelMember(new CelIdentifier("agent"), "need"), "intimacy"),
            Parse("agent.need.intimacy"));

    [Fact]
    public void Call_PositionalAndNamedArgs()
    {
        var parsed = Assert.IsType<CelCall>(Parse("since(fact, none: 5)"));
        Assert.Equal(new CelIdentifier("since"), parsed.Target);
        Assert.Equal(2, parsed.Arguments.Count);
        Assert.Null(parsed.Arguments[0].Name);
        Assert.Equal(new CelIdentifier("fact"), parsed.Arguments[0].Value);
        Assert.Equal("none", parsed.Arguments[1].Name);
        Assert.Equal(new CelNumber(5m), parsed.Arguments[1].Value);
    }

    [Fact]
    public void Call_OnMemberPath()
    {
        // agent(x).need.intimacy = member(intimacy, member(need, call(agent, [x])))
        var parsed = Assert.IsType<CelMember>(Parse("agent(x).need.intimacy"));
        Assert.Equal("intimacy", parsed.Name);
        var need = Assert.IsType<CelMember>(parsed.Target);
        Assert.Equal("need", need.Name);
        var call = Assert.IsType<CelCall>(need.Target);
        Assert.Equal(new CelIdentifier("agent"), call.Target);
    }

    [Fact]
    public void UnaryNotAndMinus()
    {
        Assert.Equal(new CelUnary("not", new CelIdentifier("a")), Parse("not a"));
        Assert.Equal(new CelUnary("-", new CelNumber(3m)), Parse("-3"));
    }

    [Fact]
    public void BinaryOperators()
    {
        Assert.Equal(
            new CelBinary(new CelIdentifier("a"), "+", new CelIdentifier("b")),
            Parse("a + b"));
        Assert.Equal(
            new CelBinary(new CelIdentifier("a"), "in", new CelIdentifier("b")),
            Parse("a in b"));
    }

    [Fact]
    public void Precedence_MultipliesBeforeAdds()
    {
        var parsed = Assert.IsType<CelBinary>(Parse("a + b * c"));
        Assert.Equal("+", parsed.Operator);
        var right = Assert.IsType<CelBinary>(parsed.Right);
        Assert.Equal("*", right.Operator);
    }

    [Fact]
    public void Precedence_AndBeforeOr()
    {
        var parsed = Assert.IsType<CelBinary>(Parse("a or b and c"));
        Assert.Equal("or", parsed.Operator);
        var right = Assert.IsType<CelBinary>(parsed.Right);
        Assert.Equal("and", right.Operator);
    }

    [Fact]
    public void Precedence_NotBeforeAnd()
    {
        var parsed = Assert.IsType<CelBinary>(Parse("not a and b"));
        Assert.Equal("and", parsed.Operator);
        Assert.IsType<CelUnary>(parsed.Left);
    }

    [Fact]
    public void Conditional()
    {
        var parsed = Assert.IsType<CelConditional>(Parse("a ? b : c"));
        Assert.Equal(new CelIdentifier("a"), parsed.Condition);
        Assert.Equal(new CelIdentifier("b"), parsed.WhenTrue);
        Assert.Equal(new CelIdentifier("c"), parsed.WhenFalse);
    }

    [Fact]
    public void List()
    {
        var parsed = Assert.IsType<CelList>(Parse("[1, 2, 3]"));
        Assert.Equal(3, parsed.Items.Count);
    }

    [Fact]
    public void Object()
    {
        var parsed = Assert.IsType<CelObject>(Parse("{ a: 1, b: 'x' }"));
        Assert.Equal(2, parsed.Fields.Count);
        Assert.Equal("a", parsed.Fields[0].Name);
    }

    [Fact]
    public void Parenthesized()
        => Assert.Equal(new CelNumber(7m), Parse("(7)"));

    [Fact]
    public void ParseError_ReportsLineAndColumn()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Parse("1 +"));
        Assert.Equal("DRAMA-CEL-001", ex.Code);
        Assert.Contains("line 1", ex.Message);
    }

    [Fact]
    public void UnterminatedString_Throws()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Parse("'abc"));
        Assert.Equal("DRAMA-CEL-001", ex.Code);
    }
}
