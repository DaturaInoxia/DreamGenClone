using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-618 Phase 3a (2026-12-30): the writer's motive line — the authored reason description plus its strength phrase, for
/// the bound agents only, no digits.
/// </summary>
public sealed class ReasonMoodTests
{
    private const string Becky = "becky";
    private const string Ken = "ken";

    private static readonly ReasonDefinitionEntry Permission = new(
        "reason.permission",
        new ReasonDefinition("wife", "true", "false", [], "0"));

    private static readonly IReadOnlyDictionary<string, string> Descriptions =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["reason.permission"] = "She feels permitted: he cleared the room and wants this without saying it.",
        };

    private static DramaState StateWith(ReasonTrack track)
    {
        var state = DramaFixtures.State();
        return state with
        {
            Reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal)
            {
                [track.AgentId + "|" + track.ReasonId] = track,
            },
        };
    }

    [Fact]
    public void Note_StatesAnActiveMotiveWithItsBand_AndIsAbsentWhenInactiveOrZero()
    {
        var quiet = ReasonMood.Note(
            StateWith(new ReasonTrack(Becky, "reason.permission", 10m, true)), Becky, [Permission], Descriptions);
        Assert.Equal(
            "She feels permitted: he cleared the room and wants this without saying it. (a quiet pull)",
            quiet);

        var real = ReasonMood.Note(
            StateWith(new ReasonTrack(Becky, "reason.permission", 40m, true)), Becky, [Permission], Descriptions);
        Assert.EndsWith("(a real pull)", real, StringComparison.Ordinal);

        var driving = ReasonMood.Note(
            StateWith(new ReasonTrack(Becky, "reason.permission", 80m, true)), Becky, [Permission], Descriptions);
        Assert.EndsWith("(a driving need)", driving, StringComparison.Ordinal);

        Assert.Null(ReasonMood.Note(
            StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true)), Becky, [Permission], Descriptions));
        Assert.Null(ReasonMood.Note(
            StateWith(new ReasonTrack(Becky, "reason.permission", 40m, false)), Becky, [Permission], Descriptions));
    }

    [Fact]
    public void Notes_NamesOnlyTheBoundAgents()
    {
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 40m, true));

        var notes = ReasonMood.Notes(state, [Permission], Descriptions, [Becky, "dean"]);

        var note = Assert.Single(notes);
        Assert.Equal(Becky, note.Key);
        Assert.StartsWith(
            state.Agents[Becky].DisplayName + ": She feels permitted",
            note.Value,
            StringComparison.Ordinal);
        Assert.Empty(ReasonMood.Notes(state, [Permission], Descriptions, [Ken]));
    }

    [Fact]
    public void Band_UsesTheSharedThirtyFourSixtySevenBoundaries()
    {
        Assert.Equal(ReasonMood.QuietBand, ReasonMood.Band(33.99m));
        Assert.Equal(ReasonMood.RealBand, ReasonMood.Band(34m));
        Assert.Equal(ReasonMood.RealBand, ReasonMood.Band(66.99m));
        Assert.Equal(ReasonMood.DrivingBand, ReasonMood.Band(67m));
    }
}
