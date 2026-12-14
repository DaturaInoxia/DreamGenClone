using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-271 (2026-12-09): THE MODIFIERS AND THE MODE. A modifier is a live flag (never a slot, never forced); the consent
/// frame is decided by the husband's disposition; the wife-reawakening is a per-session end-game switch armed by explicit,
/// testable conditions.
/// </summary>
public sealed class SituationModifierTests
{
    [Fact]
    public void TheExhibitionismFlag_IsHerDispositionOrHerThrill()
    {
        Assert.False(SituationModifiers.Exhibitionism(exhibitionism: 39m, thrill: 44m));
        Assert.True(SituationModifiers.Exhibitionism(exhibitionism: 40m, thrill: 0m));
        Assert.True(SituationModifiers.Exhibitionism(exhibitionism: 0m, thrill: 45m));
    }

    [Fact]
    public void TheConsentFrame_IsTheDominantPole_AndNeitherPoleBelowTheFloor()
    {
        // Stag: compersion high and dominant.
        Assert.Equal(ConsentFrame.Stag, SituationModifiers.Consent(compersion: 60m, humiliation: 20m));

        // Cuckold: humiliation at the floor and dominant.
        Assert.Equal(ConsentFrame.Cuckold, SituationModifiers.Consent(compersion: 10m, humiliation: 30m));

        // The tie goes to the cuckold (humiliation >= compersion), the operator's own boundary.
        Assert.Equal(ConsentFrame.Cuckold, SituationModifiers.Consent(compersion: 30m, humiliation: 30m));

        // Neither pole: the husband's inattention is not consent.
        Assert.Equal(ConsentFrame.None, SituationModifiers.Consent(compersion: 39m, humiliation: 24m));
        Assert.Equal(ConsentFrame.None, SituationModifiers.Consent(compersion: 0m, humiliation: 0m));
    }

    [Fact]
    public void TheConsentFamilies_AreTheFramesOwn_AndTheFailureNamesTheFrame()
    {
        // The pass excludes the other frame's families by name, so a stag night cannot play the humiliation set and a
        // cuckold night cannot play the permission set.
        Assert.Equal("consent:stag", StoryletSelector.ConsentFailure(ConsentFrame.Stag));
        Assert.Equal("consent:cuckold", StoryletSelector.ConsentFailure(ConsentFrame.Cuckold));
        Assert.Equal("consent:none", StoryletSelector.ConsentFailure(ConsentFrame.None));
    }

    [Fact]
    public void TheReawakening_ArmsOnlyAfterACrossing_AndWithTheConditionsMet()
    {
        // Nothing has happened yet: wanting it is not the mode.
        Assert.False(SituationModes.WifeReawakening(arousal: 90m, thrill: 90m, standards: 10m, landedRungs: 0));

        // One crossing and the conditions: armed.
        Assert.True(SituationModes.WifeReawakening(arousal: 60m, thrill: 55m, standards: 40m, landedRungs: 1));

        // Each condition is a real gate.
        Assert.False(SituationModes.WifeReawakening(arousal: 59m, thrill: 90m, standards: 10m, landedRungs: 1));
        Assert.False(SituationModes.WifeReawakening(arousal: 90m, thrill: 54m, standards: 10m, landedRungs: 1));
        Assert.False(SituationModes.WifeReawakening(arousal: 90m, thrill: 90m, standards: 41m, landedRungs: 1));
    }
}
