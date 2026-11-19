namespace DreamGenClone.Domain.RolePlay;

/// <summary>
/// The seed each attempt of one coverage cell renders with.
///
/// <para>
/// A plan allocates ONE seed per cell, and the cell's attempts are variants of that seed rather than unrelated
/// draws: attempt 1, 2 and 3 of cell 41000 render at 41,000,001, 41,000,002 and 41,000,003. The plan seed is
/// therefore still the identity of the cell, a re-run of the same three attempts produces the same three
/// candidates, and a frame the operator liked can be shot again exactly.
/// </para>
///
/// <para>
/// The multiplier is what keeps distinct cells apart: cell seeds are distinct integers, and
/// <c>seed × 1000 + ordinal</c> is injective for every ordinal below 1000, so no two cells and no two attempts of
/// one cell can ever share a seed. That range is 999 attempts per cell — far more than a training set will ever
/// shoot — and the guard refuses to silently fold attempt 1000 back onto attempt 0. The ordinal is supplied by the
/// caller from the attempts the cell still holds, so rejecting a candidate and shooting again continues the band;
/// deleting the attempt rows is the one action that forgets an ordinal.
/// </para>
/// </summary>
public static class LoraCellSeeds
{
    /// <summary>How many candidate attempts a cell is queued for in one batch run.</summary>
    public const int AttemptsPerCell = 3;

    /// <summary>The highest attempt number the <see cref="SeedStride"/>-based derivation can represent.</summary>
    public const int MaximumAttemptsPerCell = SeedStride - 1;

    /// <summary>The width of one cell's seed band.</summary>
    private const int SeedStride = 1000;

    /// <summary>
    /// The seed for one attempt of a cell. <paramref name="attemptOrdinal"/> is 1-based and continues across
    /// re-shoots, so rejecting attempt 3 and shooting again produces attempt 4 rather than replaying attempt 3.
    /// </summary>
    public static long For(int cellSeed, int attemptOrdinal)
    {
        if (cellSeed <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cellSeed),
                cellSeed,
                "A coverage cell's plan seed must be positive; the plan generation guarantees it.");
        }

        if (attemptOrdinal <= 0 || attemptOrdinal > MaximumAttemptsPerCell)
        {
            throw new ArgumentOutOfRangeException(
                nameof(attemptOrdinal),
                attemptOrdinal,
                $"A cell's attempt number must be between 1 and {MaximumAttemptsPerCell}; beyond that its seed would "
                + "collide with the next cell's band.");
        }

        return ((long)cellSeed * SeedStride) + attemptOrdinal;
    }
}
