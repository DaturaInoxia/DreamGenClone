using System.Text.Json;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-263 (2026-12-08): the encounter risk is authored content for both shipped scenarios. The private relocation reads
/// it to rank places; a missing or out-of-range value would silently rank a place as harmless, so this test reads the two
/// data files and pins the values the design records. D-383 (2026-12-15): the bunkies are one concept (all four rows 80,
/// the operator's "treat all bunkies the same"), the den carries the owner-shared tuning (35) and its lower-floor label,
/// and guest-room-two (the other man's room across the hall) joins the file so the risk ids match the room-graph ids.
/// </summary>
public sealed class EncounterRiskContentTests
{
    [Fact]
    public void ThePartyRisk_IsAuthoredForEveryRoom_AndTheExpectedOrderHolds()
    {
        var risks = Read("party.json");
        Assert.Equal(13, risks.Count);

        var graph = ReadGraphIds();
        Assert.Equal(
            graph.OrderBy(id => id, StringComparer.Ordinal),
            risks.Keys.OrderBy(id => id, StringComparer.Ordinal));

        Assert.Equal(80, risks["bunkies"]);
        Assert.Equal(80, risks["bunkie-one"]);
        Assert.Equal(80, risks["bunkie-two"]);
        Assert.Equal(80, risks["bunkie-three"]);
        Assert.Equal(35, risks["den"]);
        Assert.Equal(95, risks["guest-room"]);
        Assert.Equal(90, risks["guest-room-two"]);
        Assert.Equal(40, risks["garden"]);
        Assert.Equal(35, risks["hot-tub"]);

        // The operator's rule: the spare room's risk is at least the bunkie's, his room across the hall is nearly as
        // hard to explain, and the den is the most explainable of the private rooms.
        Assert.True(risks["guest-room"] >= risks["bunkie-one"]);
        Assert.True(risks["guest-room-two"] >= risks["bunkie-one"]);
        Assert.True(risks["den"] < risks["garden"]);
        Assert.All(risks.Values, risk => Assert.InRange(risk, 0, 100));
    }

    [Fact]
    public void TheCampgroundRisk_IsAuthoredForEveryRoom_AndTheExpectedOrderHolds()
    {
        var risks = Read("campground.json");
        Assert.Equal(21, risks.Count);

        Assert.Equal(95, risks["trailer-home"]);
        Assert.Equal(20, risks["trailer-other"]);
        Assert.Equal(85, risks["hiking-shelter"]);
        Assert.Equal(80, risks["shed"]);
        Assert.Equal(75, risks["showers"]);
        Assert.All(risks.Values, risk => Assert.InRange(risk, 0, 100));
    }

    private static SortedDictionary<string, int> Read(string file)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "location-risk", file);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var risks = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var room in document.RootElement.GetProperty("rooms").EnumerateArray())
        {
            risks[room.GetProperty("dramaId").GetString()!] = room.GetProperty("encounterRisk").GetInt32();
        }

        return risks;
    }

    private static IReadOnlyList<string> ReadGraphIds()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("rooms").EnumerateArray()
            .Select(room => room.GetProperty("dramaId").GetString()!)
            .ToList();
    }
}
