using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

public sealed class CelTypeCheckerTests
{
    private static readonly CelContext Storylet = new(CelContextKind.Storylet, Bind("x", "y"));
    private static readonly CelContext Recognizer = new(CelContextKind.ArcRecognizer, Bind("x", "y"));
    private static readonly CelContext Reason = new(CelContextKind.Reason, Bind("self"));
    private static readonly CelContext Effects = new(CelContextKind.FactTypeEffects, Bind("x", "y"));

    private static HashSet<string> Bind(params string[] names) => new(names, StringComparer.Ordinal);

    private static void Check(string source, CelContext context)
        => CelTypeChecker.Check(CelParser.Parse(source), context);

    private static DramaConfigurationException Throws(string source, CelContext context)
        => Assert.Throws<DramaConfigurationException>(() => Check(source, context));

    [Theory]
    [InlineData("agent(x).need.foo")]
    [InlineData("agent(x).foo.intimacy")]
    [InlineData("dyad(x, y).nope")]
    [InlineData("world.clock.phase")]
    [InlineData("session.nope")]
    [InlineData("location(x).nope")]
    public void UnknownPath_ThrowsV001(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-001", ex.Message);
    }

    [Fact]
    public void UnknownRoot_ThrowsV001()
    {
        var ex = Throws("nonsense.thing", Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-001", ex.Message);
        Assert.Contains("nonsense", ex.Message);
    }

    [Fact]
    public void UnknownFunction_ThrowsV001()
    {
        var ex = Throws("frobnicate(1)", Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-001", ex.Message);
        Assert.Contains("frobnicate", ex.Message);
    }

    [Theory]
    [InlineData("agent(x).need.intimacy + 'hello'")]
    [InlineData("agent(x).need.intimacy - true")]
    [InlineData("agent(x).need.intimacy * 'a'")]
    [InlineData("agent(x).need.intimacy / 'a'")]
    public void Arithmetic_RequiresNumber_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("agent(x).need.intimacy < 'hi'")]
    [InlineData("agent(x).need.intimacy > false")]
    [InlineData("agent(x).need.intimacy <= 'a'")]
    [InlineData("agent(x).need.intimacy >= true")]
    public void Comparison_RequiresNumber_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("1 and 2")]
    [InlineData("true or 5")]
    [InlineData("'a' and true")]
    public void AndOr_RequireBool_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("not 5")]
    [InlineData("not 'x'")]
    public void Not_RequiresBool_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("agent(x).need.intimacy == true")]
    [InlineData("agent(x).need.intimacy == 'a'")]
    [InlineData("true == 1")]
    public void Equality_RequiresSameType_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Fact]
    public void Clamp_RequiresNumber_ThrowsV002()
    {
        var ex = Throws("clamp(1, 2, 'hi')", Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("recent.tension > 5", nameof(Reason))]
    [InlineData("recent.tension > 5", nameof(Recognizer))]
    [InlineData("recent.tag('t')", nameof(Reason))]
    public void Recent_OutsideInterest_ThrowsV003(string source, string contextName)
    {
        var ex = Throws(source, ContextByName(contextName));
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-003", ex.Message);
    }

    [Theory]
    [InlineData("recent.tension > 5")]
    [InlineData("recent.tag('t')")]
    public void Recent_InsideStoryletInterest_IsAllowed(string source)
        => Check(source, Storylet);

    [Fact]
    public void Arc_OutsideRecognizer_ThrowsV003()
    {
        var ex = Throws("arc(x).milestone('m').achieved", Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-003", ex.Message);
    }

    [Fact]
    public void Arc_InsideRecognizer_IsAllowed()
        => Check("arc(x).milestone('m').achieved", Recognizer);

    [Fact]
    public void Since_WithoutNone_ThrowsV009()
    {
        var ex = Throws("since(fact('kissed', {a: x}))", Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-009", ex.Message);
    }

    [Fact]
    public void Since_WithNone_IsAllowed()
        => Check("since(fact('kissed', {a: x}), none: 5)", Storylet);

    [Theory]
    [InlineData("set(world.clock.minute, 5)")]
    [InlineData("set(session.tendencyInfluence, 5)")]
    [InlineData("add(world.clock.minute, 5)")]
    public void WriteToReadOnlyPath_ThrowsV010(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-010", ex.Message);
    }

    [Theory]
    [InlineData("set(agent(x).need.intimacy, 5)")]
    [InlineData("add(agent(x).need.intimacy, 5)")]
    [InlineData("add(dyad(x, y).trust, 5)")]
    [InlineData("set(couple(x, y).intimacy.frequency, 5)")]
    [InlineData("set(location(x).privacy, 5)")]
    public void WriteToWritablePath_IsAllowed(string source)
        => Check(source, Storylet);

    [Fact]
    public void ValidPredicate_IsAllowed()
        => Check("agent(x).need.intimacy > 50 and dyad(x, y).trust < 100", Storylet);

    [Fact]
    public void Enum_EqualityWithString_IsAllowed()
        => Check("couple(x, y).intimacy.type == 'routine'", Storylet);

    [Theory]
    [InlineData("1 + 2", CelType.Number)]
    [InlineData("agent(x).need.intimacy > 50", CelType.Bool)]
    [InlineData("hidden(x)", CelType.Bool)]
    [InlineData("no_visible_outsiders(x, y)", CelType.Bool)]
    [InlineData("encounter_participants_count(x)", CelType.Number)]
    [InlineData("in_encounter(y)", CelType.Bool)]
    [InlineData("participant_finished(y)", CelType.Bool)]
    [InlineData("'hello'", CelType.String)]
    [InlineData("[1, 2, 3]", CelType.List)]
    [InlineData("{ a: 1 }", CelType.Object)]
    [InlineData("couple(x, y).intimacy.type", CelType.Enum)]
    [InlineData("dyad(x, y).trust", CelType.Number)]
    public void InferType_ReturnsExpected(string source, CelType expected)
        => Assert.Equal(expected, CelTypeChecker.InferType(CelParser.Parse(source), Storylet));

    [Fact]
    public void D527EncounterFunctions_TypeCheckCleanly_WithRoleBindingsAndStringIds()
    {
        var context = new CelContext(CelContextKind.Storylet, Bind("wife", "other"));

        Assert.Equal(CelType.Bool, CelTypeChecker.InferType(CelParser.Parse("no_visible_outsiders(wife, other)"), context));
        Assert.Equal(CelType.Number, CelTypeChecker.InferType(CelParser.Parse("encounter_participants_count(wife)"), context));
        Assert.Equal(CelType.Bool, CelTypeChecker.InferType(CelParser.Parse("in_encounter(other)"), context));
        Assert.Equal(CelType.Bool, CelTypeChecker.InferType(CelParser.Parse("participant_finished(other)"), context));

        Check(
            "no_visible_outsiders(wife, other) and in_encounter(other) and encounter_participants_count(wife) >= 3 and not participant_finished('dean')",
            context);
        Check("no_visible_outsiders(wife, spouse(wife))", context);
    }

    [Theory]
    [InlineData("no_visible_outsiders()")]
    [InlineData("no_visible_outsiders(x)")]
    [InlineData("no_visible_outsiders(x, y, 'extra')")]
    [InlineData("encounter_participants_count()")]
    [InlineData("encounter_participants_count(x, y)")]
    [InlineData("in_encounter()")]
    [InlineData("in_encounter(x, y)")]
    [InlineData("participant_finished()")]
    [InlineData("participant_finished(x, y)")]
    public void D527EncounterFunctions_RejectWrongArity_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    [Theory]
    [InlineData("no_visible_outsiders(1, y)")]
    [InlineData("no_visible_outsiders(x, true)")]
    [InlineData("no_visible_outsiders(['a'], y)")]
    [InlineData("no_visible_outsiders({ a: 1 }, y)")]
    [InlineData("encounter_participants_count(42)")]
    [InlineData("encounter_participants_count(true)")]
    [InlineData("encounter_participants_count(['a'])")]
    [InlineData("in_encounter(1)")]
    [InlineData("in_encounter(false)")]
    [InlineData("in_encounter({ a: 1 })")]
    [InlineData("participant_finished(1 + 2)")]
    [InlineData("participant_finished(true)")]
    [InlineData("participant_finished(['dean'])")]
    public void D527EncounterFunctions_RejectWrongArgumentTypes_ThrowsV002(string source)
    {
        var ex = Throws(source, Storylet);
        Assert.Equal("DRAMA-CEL-002", ex.Code);
        Assert.Contains("V-002", ex.Message);
    }

    private static CelContext ContextByName(string name)
        => name switch
        {
            nameof(Reason) => Reason,
            nameof(Recognizer) => Recognizer,
            _ => Storylet,
        };
}
