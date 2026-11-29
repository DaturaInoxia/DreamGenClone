using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-123 (2026-11-28): the per-character body projection the BODIES IN THIS SCENE block prints. The operator's source order is
/// explicit - the profile's own string first, the numeric band label only when the profile is empty, and NOTHING when both are
/// absent - and the block never prints a number.
/// </summary>
public sealed class CharacterBodyProjectionTests
{
    [Fact]
    public void TheProfileString_WinsOverTheBand()
    {
        var words = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["sex.endowmentLength"] = "Long",
        };
        var bands = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["sex.endowmentLength"] = 10m,
        };

        var line = CharacterBodyProjection.Line(words, bands);

        Assert.Equal("endowment length Long", line);
    }

    [Fact]
    public void AnEmptyProfile_FallsBackToTheBandLabel_AndPrintsNoNumber()
    {
        var bands = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["sex.endowmentLength"] = 10m,
        };

        var line = CharacterBodyProjection.Line(new Dictionary<string, string?>(StringComparer.Ordinal), bands);

        Assert.NotNull(line);
        Assert.DoesNotContain("10", line, StringComparison.Ordinal);
        Assert.StartsWith("endowment length ", line, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingAuthored_AndNoBand_PrintsNothing()
    {
        Assert.Null(CharacterBodyProjection.Line(new Dictionary<string, string?>(StringComparer.Ordinal), null));
    }

    [Fact]
    public void EveryDimensionHasAWord_AndTheLineCommaSeparatesThem()
    {
        var words = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["sex.stamina"] = "Restless",
            ["sex.sensitivity"] = "Very responsive",
        };

        var line = CharacterBodyProjection.Line(words, null);

        Assert.Equal("stamina Restless, sensitivity Very responsive", line);
    }
}
