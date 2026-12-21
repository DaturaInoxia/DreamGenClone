using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.SessionHarness.V1;

namespace DreamGenClone.Tests.Harness;

public sealed class V1CheckTests
{
    private static V1Position Position(string[] leakTerms, int min = 40, int max = 90)
        => new(
            AgentId: "becky",
            DisplayName: "Becky",
            Prompt: new V1Prompt("system", "user"),
            Contract: new V1Contract([], [], "stop", new V1WordTarget(min, max), []),
            LeakTerms: leakTerms);

    [Fact]
    public void CleanOutput_HasNoViolations()
    {
        var channels = new ParsedChannels(
            "A perfectly ordinary public sentence that is long enough.",
            [new CovertSegment("touch", "He squeezes her knee.")],
            "A private thought.");
        var violations = V1Checks.Run(channels, Position([], min: 1, max: 200));

        Assert.Empty(violations);
    }

    [Fact]
    public void LeakTerm_InAnyChannel_IsAViolation()
    {
        var channels = new ParsedChannels(
            "She met Dean in the garden.",
            [],
            string.Empty);
        var violations = V1Checks.Run(channels, Position(["met Dean in the garden"]));

        Assert.Contains(violations, v => v.Contains("Leak term", StringComparison.Ordinal));
    }

    [Fact]
    public void WordBand_OutsideBand_IsAViolation()
    {
        var channels = new ParsedChannels("Too short.", [], string.Empty);
        var violations = V1Checks.Run(channels, Position([], min: 40, max: 90));

        Assert.Contains(violations, v => v.Contains("outside the band", StringComparison.Ordinal));
    }

    [Fact]
    public void CovertText_InPublic_IsAViolation()
    {
        var covertText = "He squeezes her knee under the table.";
        var channels = new ParsedChannels(
            $"Everyone laughed. {covertText}",
            [new CovertSegment("touch", covertText)],
            string.Empty);
        var violations = V1Checks.Run(channels, Position([]));

        Assert.Contains(violations, v => v.Contains("leaked into the public", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("one two three", 3)]
    [InlineData("  spaced   out  ", 2)]
    [InlineData("", 0)]
    public void WordCount_CountsWhitespaceSeparated(string text, int expected)
        => Assert.Equal(expected, V1Checks.WordCount(text));
}
