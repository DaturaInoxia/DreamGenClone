using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-525 (2026-12-21): the other man's restored husband-reference ladder (None/Mention/Compare/Claim). Only the
/// other-man pool may use it; the wife keeps her husband reference inside her cock-adoration Compare/Claim, and the
/// husband, background cast and unknown roles have None only. A band above the role's ceiling fails by name.
/// </summary>
public sealed class SpeechHusbandReferenceRulesTests
{
    [Theory]
    [InlineData("other", SpeechHusbandReference.Claim)]
    [InlineData("other2", SpeechHusbandReference.Claim)]
    [InlineData("wife", SpeechHusbandReference.None)]
    [InlineData("husband", SpeechHusbandReference.None)]
    [InlineData("guest", SpeechHusbandReference.None)]
    [InlineData("", SpeechHusbandReference.None)]
    [InlineData(null, SpeechHusbandReference.None)]
    public void TheCeiling_IsRoleRelative(string? role, SpeechHusbandReference expected)
    {
        Assert.Equal(expected, SpeechHusbandReferenceRules.CeilingForRole(role));
    }

    [Fact]
    public void TheLadderNames_AreRoleRelative()
    {
        Assert.Contains("husband-reference (None, Mention, Compare, Claim)", SpeechHusbandReferenceRules.LadderName("other"), StringComparison.Ordinal);
        Assert.Contains("husband-reference (None only)", SpeechHusbandReferenceRules.LadderName("wife"), StringComparison.Ordinal);
        Assert.Contains("husband-reference (None only)", SpeechHusbandReferenceRules.LadderName("husband"), StringComparison.Ordinal);
        Assert.Contains("husband-reference (None only)", SpeechHusbandReferenceRules.LadderName("guest"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherMan_MayUseTheWholeFourBandLadder()
    {
        SpeechHusbandReferenceRules.Validate("other", SpeechHusbandReference.Mention, "Dean");
        SpeechHusbandReferenceRules.Validate("other", SpeechHusbandReference.Compare, "Dean");
        SpeechHusbandReferenceRules.Validate("other", SpeechHusbandReference.Claim, "Dean");
        SpeechHusbandReferenceRules.Validate("other2", SpeechHusbandReference.Claim, "Sam");
    }

    [Fact]
    public void TheWife_HusbandAndBackgroundCast_HaveNoHusbandReferenceLadder()
    {
        SpeechHusbandReferenceRules.Validate("wife", SpeechHusbandReference.None, "Becky");
        SpeechHusbandReferenceRules.Validate("husband", SpeechHusbandReference.None, "Ken");
        SpeechHusbandReferenceRules.Validate("guest", SpeechHusbandReference.None, "Host");

        foreach (var role in new[] { "wife", "husband", "guest" })
        {
            var error = Assert.Throws<DramaConfigurationException>(
                () => SpeechHusbandReferenceRules.Validate(role, SpeechHusbandReference.Mention, "Speaker"));
            Assert.Equal("DRAMA-CFG-002", error.Code);
            Assert.Contains("husband-reference (None only)", error.Message, StringComparison.Ordinal);
            Assert.Contains("no band is silently lowered", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AnUndefinedBand_FailsByName()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => SpeechHusbandReferenceRules.Validate("other", (SpeechHusbandReference)99, "Dean"));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("not a husband-reference band", error.Message, StringComparison.Ordinal);
    }
}
