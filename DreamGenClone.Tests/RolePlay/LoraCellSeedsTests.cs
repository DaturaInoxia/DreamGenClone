using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The seed band a cell's attempts live in. The point of the derivation is that three attempts of one cell are
/// deliberate variants of the cell's own plan seed, and that no two cells can ever land on the same seed.
/// </summary>
public sealed class LoraCellSeedsTests
{
    [Fact]
    public void ThreeAttemptsOfOneCell_AreDistinctAndDerivedFromItsPlanSeed()
    {
        var seeds = Enumerable.Range(1, LoraCellSeeds.AttemptsPerCell)
            .Select(attempt => LoraCellSeeds.For(41000, attempt))
            .ToList();

        Assert.Equal(LoraCellSeeds.AttemptsPerCell, seeds.Distinct().Count());
        Assert.Equal(41_000_001, seeds[0]);
        Assert.Equal(41_000_003, seeds[^1]);
    }

    /// <summary>Every cell of a real 43-cell plan has its own band; the batches cannot collide.</summary>
    [Fact]
    public void EveryAttemptOfEveryCellInAPlan_HasItsOwnSeed()
    {
        var seeds = Enumerable.Range(41_000, 43)
            .SelectMany(cellSeed => Enumerable.Range(1, LoraCellSeeds.AttemptsPerCell)
                .Select(attempt => LoraCellSeeds.For(cellSeed, attempt)))
            .ToList();

        Assert.Equal(43 * LoraCellSeeds.AttemptsPerCell, seeds.Count);
        Assert.Equal(seeds.Count, seeds.Distinct().Count());
    }

    [Fact]
    public void AttemptOrdinals_ContinueAcrossReshoots_WithoutReplayingASeed()
    {
        Assert.NotEqual(LoraCellSeeds.For(41000, 3), LoraCellSeeds.For(41000, 4));
    }

    [Fact]
    public void RejectsInputsThatWouldFoldTwoCellsOntoOneSeed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoraCellSeeds.For(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => LoraCellSeeds.For(41000, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LoraCellSeeds.For(41000, LoraCellSeeds.MaximumAttemptsPerCell + 1));
    }
}
