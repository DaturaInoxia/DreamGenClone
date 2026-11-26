using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// THE PER-NIGHT TALLY COUNTS EVERY CODE THE TABLE DECLARES (2026-11-27). The tally used to seed a hand-written list of
/// four codes while the classifier iterated the code table; when the table grew, the first real night that produced a new
/// code crashed the run report with a KeyNotFoundException — the deviation had committed fine, the REPORT died.
/// </summary>
public sealed class DeviationsTallyTests
{
    [Fact]
    public void EveryCommittedCode_IsSeededAndCounted()
    {
        var tally = ProseDeviations.Tally(
            ProseDeviationCodes.Committed.Select(code => code + " something happened").ToList(),
            out var total);

        Assert.Equal(ProseDeviationCodes.Committed.Count, total);
        foreach (var code in ProseDeviationCodes.Committed)
        {
            Assert.True(tally.ContainsKey(code), code + " is not seeded in the tally");
            Assert.Equal(1, tally[code]);
        }

        Assert.Equal(0, tally["other"]);
    }

    /// <summary>
    /// D-026 (2026-11-28): an evidence string with no DRAMA code is bucketed under its OWN leading label, not under
    /// "other". A real night journaled 176 deviations and the summary read "other: 176", which tells an operator nothing.
    /// </summary>
    [Fact]
    public void ALabelledEvidenceString_IsBucketedByItsOwnLabel()
    {
        var tally = ProseDeviations.Tally(
            [
                "proseAddition: the prose originated a fact",
                "proseAddition: another one",
                "castIsolated: Ken alone in the living room",
                "unconfirmedWithheld: nothing to confirm",
            ],
            out var total);

        Assert.Equal(4, total);
        Assert.Equal(2, tally["proseAddition"]);
        Assert.Equal(1, tally["castIsolated"]);
        Assert.Equal(1, tally["unconfirmedWithheld"]);
        Assert.Equal(0, tally["other"]);
    }

    [Fact]
    public void AnEvidenceStringWithNoLabelAtAll_FallsIntoOther()
    {
        // A sentence with no colon at all, and one whose "label" spans words — neither is a label the producers write.
        var tally = ProseDeviations.Tally(
            ["just a sentence with no label", "two words before the colon: nope"],
            out var total);

        Assert.Equal(2, total);
        Assert.Equal(2, tally["other"]);
    }

    [Fact]
    public void ANamedCodeIsStillBucketedByTheCode()
    {
        var tally = ProseDeviations.Tally(
            [ProseDeviationCodes.MustNot + " mustNotDeviatedCommitted: the prose carried the clause"],
            out _);

        Assert.Equal(1, tally[ProseDeviationCodes.MustNot]);
    }
}
