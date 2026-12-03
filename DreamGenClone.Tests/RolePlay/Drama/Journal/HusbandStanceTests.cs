using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-124 / D-090 (C3, 2026-12-01): the husband's stance is ONE night-scoped state with a monotonic knowledge ladder —
/// he cannot un-notice. The measured defect (session `b8141d12` beats 3/11/12: `refuses`, then `unaware` nine beats later
/// with no transition beat) is exactly what <see cref="HusbandStance.Regresses"/> refuses, and the commit boundary applies
/// it to prose-extracted claims (the extraction is a model).
/// </summary>
public sealed class HusbandStanceTests
{
    [Theory]
    // Forward moves and same-value writes are kept.
    [InlineData("unaware", "suspects", false)]
    [InlineData("suspects", "knows-and-ignores", false)]
    [InlineData("knows-and-ignores", "confronts", false)]
    [InlineData("unaware", "watches", false)]
    [InlineData("watches", "refuses", false)]
    [InlineData("refuses", "watches", false)]
    [InlineData("suspects", "suspects", false)]
    // Backwards moves are refused. The first is the measured one.
    [InlineData("refuses", "unaware", true)]
    [InlineData("suspects", "unaware", true)]
    [InlineData("knows-and-ignores", "unaware", true)]
    [InlineData("confronts", "unaware", true)]
    [InlineData("knows-and-ignores", "suspects", true)]
    [InlineData("confronts", "knows-and-ignores", true)]
    public void Regresses_FollowsTheKnowledgeLadder(string current, string proposed, bool expected)
        => Assert.Equal(expected, HusbandStance.Regresses(current, proposed));

    /// <summary>The knowledge ladder's rungs, and the participation stances that sit off it.</summary>
    [Fact]
    public void KnowledgeLevel_IsTheLadder_AndParticipationIsOffIt()
    {
        Assert.Equal(0, HusbandStance.KnowledgeLevel("unaware"));
        Assert.Equal(1, HusbandStance.KnowledgeLevel("suspects"));
        Assert.Equal(2, HusbandStance.KnowledgeLevel("knows-and-ignores"));
        Assert.Equal(3, HusbandStance.KnowledgeLevel("confronts"));
        Assert.Null(HusbandStance.KnowledgeLevel("watches"));
        Assert.Null(HusbandStance.KnowledgeLevel("refuses"));
        Assert.Null(HusbandStance.KnowledgeLevel("permits"));
    }

    /// <summary>The newest fact wins (the night-scoped single value), and no fact means unknowing, not an unknown.</summary>
    [Fact]
    public void Current_IsTheNewestStance_AndUnawareWhenNoneIsRecorded()
    {
        Assert.Equal(HusbandStance.Unaware, HusbandStance.Current([]));

        var facts = new[]
        {
            DramaFixtures.MakeFact("s1", HusbandStance.FactType, 1200, ("a", "ken"), ("b", "becky"), ("stance", "suspects")),
            DramaFixtures.MakeFact("s2", HusbandStance.FactType, 1200, ("a", "ken"), ("b", "becky"), ("stance", "watches")),
            DramaFixtures.MakeFact("t1", "noticed", 1200, ("a", "ken"), ("b", "becky")),
        };

        Assert.Equal("watches", HusbandStance.Current(facts));
    }

    /// <summary>The prompt line is named, in the D-137 style, and never the wife's voice.</summary>
    [Fact]
    public void Note_NamesTheManAndTheStance()
        => Assert.Equal("Ken's stance right now: unaware.", HusbandStance.Note("Ken", "unaware"));
}
