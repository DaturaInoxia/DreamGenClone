using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-47 / EDITORS-S2 section 2: the plain-language renderer's table. Every row pins the exact sentence for a
/// shape an operator actually types, and the unavailable rows pin the named value the editor shows instead of silently
/// passing CEL source through.
/// </summary>
public sealed class CelPlainLanguageTests
{
    private static readonly CelPlainLanguage Renderer = new();

    [Theory]
    // Path roots (DATA-MODEL 5.3) and the comparison operators.
    [InlineData("agent(wife).need.attention > 60", "The wife's attention need is above 60.")]
    [InlineData("agent(becky).need.attention > 60", "Becky's attention need is above 60.")]
    [InlineData("agent(wife).need.attention >= 60", "The wife's attention need is at least 60.")]
    [InlineData("agent(wife).need.attention < 60", "The wife's attention need is below 60.")]
    [InlineData("agent(wife).need.attention <= 60", "The wife's attention need is at most 60.")]
    [InlineData("agent(wife).affect.arousal == 10", "The wife's arousal level is 10.")]
    [InlineData("agent(wife).affect.guilt != 0", "The wife's guilt level is not 0.")]
    [InlineData("agent(wife).disposition.impulseControl > 20", "The wife's impulse control disposition is above 20.")]
    [InlineData("agent(wife).drive.pursuit > 20", "The wife's pursuit drive is above 20.")]
    [InlineData("agent(self).need.attention > 20", "Their own attention need is above 20.")]
    [InlineData("dyad(wife, other).trust > 40", "The wife's trust toward the other is above 40.")]
    [InlineData("couple(wife, other).intimacy.frequency > 40", "How often the wife and the other are intimate is above 40.")]
    [InlineData("reason(wife, 'reason.neglect').progress > 50", "The wife's progress on the 'reason.neglect' reason is above 50.")]
    [InlineData("reason(wife, 'reason.neglect').active", "Whether the 'reason.neglect' reason is active for the wife.")]
    [InlineData("belief(husband, 'told', {a: husband, b: wife}).confidence > 50", "The husband's confidence in the 'told' fact (a = the husband, b = the wife) is above 50.")]
    [InlineData("location(wife).privacy > 50", "The privacy of the wife's location is above 50.")]
    [InlineData("world.clock.hour >= 20", "The hour of the session clock is at least 20.")]
    [InlineData("world.clock.day == 0", "The session day is 0.")]
    [InlineData("session.crossingPropensityScale > 0", "The session's crossing propensity scale is above 0.")]
    [InlineData("recent.tension > 0.4", "The tension in the recent beats is above 0.4.")]
    [InlineData("recent.tag('flirtation')", "Whether a recent beat carried the 'flirtation' tag.")]
    [InlineData("arc(wife).milestone('engaged').achieved", "Whether the wife has reached the 'engaged' milestone.")]
    [InlineData("cast.role('wife')", "The character cast in the 'wife' role.")]
    // Boolean and arithmetic composition.
    [InlineData("agent(wife).need.attention > 60 and agent(wife).disposition.conscience < 40", "The wife's attention need is above 60, and the wife's conscience disposition is below 40.")]
    [InlineData("agent(wife).need.attention > 60 or agent(wife).need.intimacy > 60", "The wife's attention need is above 60 or the wife's intimacy need is above 60.")]
    [InlineData("not together(wife, other)", "It is not the case that the wife is in the same place as the other.")]
    [InlineData("agent(wife).affect.arousal + 5 > 20", "The wife's arousal level plus 5 is above 20.")]
    [InlineData("agent(wife).drive.pursuit / 100 > 0.5", "The wife's pursuit drive divided by 100 is above 0.5.")]
    [InlineData("agent(wife).need.attention > 60 ? 10 : 2", "If the wife's attention need is above 60, then 10; otherwise 2.")]
    [InlineData("agent(wife).need.attention in [1, 2]", "The wife's attention need is one of a list of 1 and 2.")]
    // Function calls (DATA-MODEL 5.4).
    [InlineData("exists(fact('told', {a: husband, b: wife}))", "A committed fact matches the 'told' fact (a = the husband, b = the wife).")]
    [InlineData("count(fact('told')) > 0", "The number of committed facts matching the 'told' fact is above 0.")]
    [InlineData("since(fact('told'), none: 999) > 60", "The clock minutes since the most recent match of the 'told' fact, or 999 when there has been none is above 60.")]
    [InlineData("min(3, agent(wife).need.attention) > 3", "The smaller of 3 and the wife's attention need is above 3.")]
    [InlineData("max(3, 4, 5) > 3", "The larger of 3, 4 and 5 is above 3.")]
    [InlineData("clamp(agent(wife).need.attention, 0, 100) > 3", "The wife's attention need limited to between 0 and 100 is above 3.")]
    [InlineData("abs(agent(wife).affect.guilt - 10) > 3", "The absolute value of the wife's guilt level minus 10 is above 3.")]
    [InlineData("together(wife, other)", "The wife is in the same place as the other.")]
    [InlineData("alone(wife, other)", "The wife is alone with the other.")]
    [InlineData("sees(husband, wife)", "The husband can see the wife.")]
    [InlineData("present(wife)", "The wife is present.")]
    [InlineData("spouse(wife) == 'ken'", "The wife's spouse is 'ken'.")]
    [InlineData("married(wife)", "The wife is married.")]
    [InlineData("has(['a', 'b'], 'a')", "A list of 'a' and 'b' contains 'a'.")]
    [InlineData("overlap(['a'], ['b']) > 0", "The number of shared tags between a list of 'a' and a list of 'b' is above 0.")]
    // Effects (DATA-MODEL 5.5).
    [InlineData("set(agent(wife).need.attention, 80)", "Set the wife's attention need to 80.")]
    [InlineData("add(agent(wife).affect.arousal, 5)", "Add 5 to the wife's arousal level.")]
    [InlineData("fact('intimacy-step', {a: wife, b: other}, channel: 'Public')", "Record the 'intimacy-step' fact (a = the wife, b = the other), channel 'Public'.")]
    [InlineData("believe(husband, fact('told', {a: husband, b: wife}), value: true, confidence: 70, level: 2, pretence: 'None')", "Record that the husband believes the 'told' fact (a = the husband, b = the wife), believes it true, confidence 70, level 2.")]
    [InlineData("milestone('arc.affair', 'engaged')", "Record the 'engaged' milestone of the 'arc.affair' arc.")]
    [InlineData("cooldown('tag:flirtation', minutes: 30)", "Suppress 'tag:flirtation' for 30 clock minutes.")]
    [InlineData("cooldown('tag:flirtation', steps: 2)", "Suppress 'tag:flirtation' for 2 steps.")]
    [InlineData("move(wife, 'kitchen')", "Move the wife to 'kitchen'.")]
    public void Render_ProducesThePlainLanguageSentence(string source, string expected)
    {
        var result = Renderer.Render(source);

        Assert.True(result.IsAvailable, $"'{source}' rendered as unavailable: {result.Text}");
        Assert.Null(result.Reason);
        Assert.Equal(expected, result.Text);
    }

    [Fact]
    public void Render_EveryPathRootOfTheDataModelIsCovered()
    {
        var roots = new (string Source, string Fragment)[]
        {
            ("agent(wife).need.attention > 1", "the wife's attention need"),
            ("dyad(wife, other).trust > 1", "toward the other"),
            ("couple(wife, other).intimacy.type == 'married'", "marriage between the wife and the other"),
            ("reason(wife, 'reason.neglect').progress > 1", "reason"),
            ("belief(husband, 'told', {a: wife}).confidence > 1", "confidence in"),
            ("location(wife).privacy > 1", "privacy of"),
            ("world.clock.minute > 1", "clock minute"),
            ("session.tendencyInfluence > 1", "tendency influence"),
            ("recent.tension > 1", "recent beats"),
            ("arc(wife).milestone('engaged').achieved", "milestone"),
            ("cast.role('wife')", "cast in"),
        };

        foreach (var (source, fragment) in roots)
        {
            var result = Renderer.Render(source);
            Assert.True(result.IsAvailable, $"'{source}' rendered as unavailable: {result.Text}");
            Assert.Contains(fragment, result.Text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("sum(1, 2)", "the function 'sum'")]
    [InlineData("agent(wife)", "the function 'agent'")]
    [InlineData("foo.bar > 1", "no plain-language rendering")]
    public void Render_NamesTheShapeItCannotRender(string source, string expectedFragment)
    {
        var result = Renderer.Render(source);

        Assert.False(result.IsAvailable);
        Assert.NotNull(result.Reason);
        Assert.StartsWith(CelPlainLanguage.UnavailablePrefix + ":", result.Text, StringComparison.Ordinal);
        Assert.Contains(expectedFragment, result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(source, result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_UnparsableSource_IsAnUnavailableValueWithTheParserDiagnostic()
    {
        var result = Renderer.Render("agent(wife).need.attention >");

        Assert.False(result.IsAvailable);
        Assert.Contains("does not parse", result.Text, StringComparison.Ordinal);
        Assert.Contains("DRAMA-CEL-001", result.Text, StringComparison.Ordinal);
        Assert.Contains("line 1", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_EmptySource_IsAnUnavailableValue()
    {
        var result = Renderer.Render("   ");

        Assert.False(result.IsAvailable);
        Assert.Contains("empty", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_NeverReturnsTheCelSourceItself()
    {
        var source = "agent(wife).need.attention > 60";
        var result = Renderer.Render(source);

        Assert.NotEqual(source, result.Text.TrimEnd('.'));
        Assert.Equal("The wife's attention need is above 60.", result.Text);
    }

    [Fact]
    public void Available_And_Unavailable_AreNamedValues()
    {
        var available = CelPlainLanguageResult.Available("The wife's attention need is above 60.");
        var unavailable = CelPlainLanguageResult.Unavailable("the shape has no phrase");

        Assert.True(available.IsAvailable);
        Assert.Null(available.Reason);
        Assert.Equal("The wife's attention need is above 60.", available.Text);

        Assert.False(unavailable.IsAvailable);
        Assert.Equal("the shape has no phrase", unavailable.Reason);
        Assert.Equal("Plain language unavailable: the shape has no phrase.", unavailable.Text);
    }
}
