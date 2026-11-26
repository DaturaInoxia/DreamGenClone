using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// The one precedence rule for a dimension declared by more than one of an agent's selected presets (B-193 section 2,
/// operator decision 2026-11-21). The real-pack shapes are the wife presets (disposition.exhibitionism / compersion) and
/// the sexual-self presets that declare the same paths.
/// </summary>
public sealed class GenesisPresetRangesTests
{
    [Fact]
    public void SexualSelf_BeatsPersonality_OnASharedPath()
    {
        var merged = GenesisPresetRanges.Merge(
        [
            ("wife.reserved", PresetLayer.Personality, [Range("disposition.exhibitionism", 0m, 10m)]),
            ("sexself.exhibitionist", PresetLayer.SexualSelf, [Range("disposition.exhibitionism", 70m, 90m)]),
        ]);

        var effective = merged["disposition.exhibitionism"];
        Assert.Equal("sexself.exhibitionist", effective.PresetId);
        Assert.Equal(PresetLayer.SexualSelf, effective.Layer);
        Assert.Equal(70m, effective.Range.Min);
        Assert.Equal(90m, effective.Range.Max);
    }

    [Fact]
    public void Circumstance_BeatsSexualSelfAndPersonality()
    {
        var merged = GenesisPresetRanges.Merge(
        [
            ("wife.reserved", PresetLayer.Personality, [Range("disposition.exhibitionism", 0m, 10m)]),
            ("sexself.exhibitionist", PresetLayer.SexualSelf, [Range("disposition.exhibitionism", 70m, 90m)]),
            ("circ.bold", PresetLayer.Circumstance, [Range("disposition.exhibitionism", 40m, 50m)]),
        ]);

        Assert.Equal("circ.bold", merged["disposition.exhibitionism"].PresetId);
    }

    [Fact]
    public void SelectionOrder_DoesNotChangeTheWinner()
    {
        (string, PresetLayer, IReadOnlyList<DimensionRange>) personality =
            ("wife.reserved", PresetLayer.Personality, [Range("disposition.compersion", 15m, 35m), Range("disposition.warmth", 35m, 55m)]);
        (string, PresetLayer, IReadOnlyList<DimensionRange>) sexual =
            ("sexself.cuckold", PresetLayer.SexualSelf, [Range("disposition.compersion", 70m, 90m)]);

        var forward = GenesisPresetRanges.Merge([personality, sexual]);
        var reverse = GenesisPresetRanges.Merge([sexual, personality]);

        Assert.Equal(forward["disposition.compersion"], reverse["disposition.compersion"]);
        Assert.Equal("sexself.cuckold", forward["disposition.compersion"].PresetId);

        // A path only the personality declares is not lost by the merge.
        Assert.Equal("wife.reserved", forward["disposition.warmth"].PresetId);
        Assert.Equal("wife.reserved", reverse["disposition.warmth"].PresetId);
    }

    [Fact]
    public void DuplicateInsideOneLayer_IsStillGen007()
    {
        var exception = Assert.Throws<DramaConfigurationException>(() => GenesisPresetRanges.Merge(
        [
            ("wife.a", PresetLayer.Personality, [Range("disposition.warmth", 0m, 10m)]),
            ("wife.b", PresetLayer.Personality, [Range("disposition.warmth", 20m, 30m)]),
        ]));

        Assert.Equal("GEN-007", exception.Code);
        Assert.Contains("disposition.warmth", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Personality layer", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'wife.a'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'wife.b'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMarriagePreset_DoesNotDeclareAgentDimensions()
    {
        var exception = Assert.Throws<DramaConfigurationException>(() => GenesisPresetRanges.Merge(
        [
            ("marriage.warm", PresetLayer.Marriage, [Range("disposition.warmth", 0m, 10m)]),
        ]));

        Assert.Equal("GEN-007", exception.Code);
        Assert.Contains("Marriage", exception.Message, StringComparison.Ordinal);
    }

    private static DimensionRange Range(string path, decimal min, decimal max) => new(path, min, max);
}
