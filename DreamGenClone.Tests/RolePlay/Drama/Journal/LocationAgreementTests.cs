using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// B3 (2026-11-28, session 4b579265): the plan's place and the cast's committed place disagreed, and nothing said so. Beat 6 read
/// with Ken "elsewhere" although beats 3-5 had put him in the game room, so the next beat was planned from a map the engine no
/// longer had.
/// </summary>
public sealed class LocationAgreementTests
{
    private static readonly IReadOnlyDictionary<string, string?> Locations =
        new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            ["becky"] = "living-room",
            ["ken"] = "game-room",
            ["dean"] = "garden",
        };

    [Fact]
    public void WhenMostOfTheCastIsElsewhere_TheDisagreementIsNamed()
    {
        var elsewhere = LocationAgreement.Disagree(
            ["becky", "ken", "dean"],
            "living-room",
            Locations,
            []);

        Assert.Equal(2, elsewhere.Count);
        Assert.Contains("ken", elsewhere);
        Assert.Contains("dean", elsewhere);
    }

    [Fact]
    public void WhenTheCastIsWhereTheBeatIs_ThereIsNothingToSay()
    {
        Assert.Empty(LocationAgreement.Disagree(["becky"], "living-room", Locations, []));
    }

    [Fact]
    public void WhenTheBeatBringsThem_ThatIsNotADisagreement()
    {
        // An arrival explains the difference: the state will agree once it commits.
        Assert.Empty(LocationAgreement.Disagree(["becky", "ken", "dean"], "living-room", Locations, ["ken", "dean"]));
    }

    [Fact]
    public void AnAgentWithNoCommittedPlace_IsNotADisagreement()
    {
        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal) { ["becky"] = null };

        Assert.Empty(LocationAgreement.Disagree(["becky"], "living-room", locations, []));
    }

    [Fact]
    public void TheEvidenceNamesThePlaceTheAgentsAndWhereTheyAre()
    {
        var evidence = LocationAgreement.Evidence(
            ["ken", "dean"],
            "living-room",
            Locations,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = "Ken", ["dean"] = "Dean" });

        Assert.Contains(LocationAgreement.Code, evidence, StringComparison.Ordinal);
        Assert.Contains("Ken in 'game-room'", evidence, StringComparison.Ordinal);
        Assert.Contains("Dean in 'garden'", evidence, StringComparison.Ordinal);
    }
}
