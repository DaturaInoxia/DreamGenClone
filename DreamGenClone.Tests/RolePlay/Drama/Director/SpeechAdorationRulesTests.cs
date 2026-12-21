using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-512 (2026-12-20): the role-relative adoration ladder. The wife has None/Praise/Adore/Compare/Claim; the other man
/// and the husband have None/Praise/Adore; a band above the role's ceiling fails by name and is never silently lowered.
/// </summary>
public sealed class SpeechAdorationRulesTests
{
    [Theory]
    [InlineData("wife", SpeechAdoration.Claim)]
    [InlineData("other", SpeechAdoration.Adore)]
    [InlineData("other2", SpeechAdoration.Adore)]
    [InlineData("husband", SpeechAdoration.Adore)]
    [InlineData("guest", SpeechAdoration.None)]
    [InlineData("", SpeechAdoration.None)]
    public void TheCeiling_IsRoleRelative(string role, SpeechAdoration expected)
    {
        Assert.Equal(expected, SpeechAdorationRules.CeilingForRole(role));
    }

    [Fact]
    public void TheLadderNames_AreRoleRelative()
    {
        Assert.Contains("cock-adoration", SpeechAdorationRules.LadderName("wife"), StringComparison.Ordinal);
        Assert.Contains("pussy-adoration", SpeechAdorationRules.LadderName("other"), StringComparison.Ordinal);
        Assert.Contains("pussy-adoration", SpeechAdorationRules.LadderName("husband"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWife_MayUseTheWholeFiveBandLadder()
    {
        SpeechAdorationRules.Validate("wife", SpeechAdoration.Compare, "Becky");
        SpeechAdorationRules.Validate("wife", SpeechAdoration.Claim, "Becky");
    }

    [Fact]
    public void TheOtherMan_MayAdoreAndPraiseButNotCompareOrClaim()
    {
        SpeechAdorationRules.Validate("other", SpeechAdoration.Praise, "Dean");
        SpeechAdorationRules.Validate("other", SpeechAdoration.Adore, "Dean");

        var error = Assert.Throws<DramaConfigurationException>(
            () => SpeechAdorationRules.Validate("other", SpeechAdoration.Compare, "Dean"));
        Assert.Contains("pussy-adoration", error.Message, StringComparison.Ordinal);
        Assert.Contains("stops at", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHusband_MayUseThePussyLadder()
    {
        SpeechAdorationRules.Validate("husband", SpeechAdoration.Adore, "Ken");

        var error = Assert.Throws<DramaConfigurationException>(
            () => SpeechAdorationRules.Validate("husband", SpeechAdoration.Claim, "Ken"));
        Assert.Contains("pussy-adoration", error.Message, StringComparison.Ordinal);
    }
}
