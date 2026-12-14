using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-239 (2026-12-08): the authored Party room graph is content, and content that ships must validate. This reads
/// <c>content/drama/room-graph/party.json</c> and runs every room through the same <c>ValidateRoomGraph</c> the pack and
/// the projection use, so a future edit that breaks a vocabulary, an endpoint or a half graph fails here instead of at
/// session creation. It also pins the shape the design records: 12 location assets and the game room's couch.
/// </summary>
public sealed class PartyRoomGraphContentTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    public void EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var rooms = document.RootElement.GetProperty("rooms");

        Assert.Equal(12, rooms.GetArrayLength());

        var cover = 0;
        var vantages = 0;
        var sightlines = 0;
        foreach (var room in rooms.EnumerateArray())
        {
            var dramaId = room.GetProperty("dramaId").GetString()!;
            var label = room.GetProperty("label").GetString()!;
            var coverZones = JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), Options)!;
            var vantagesList = JsonSerializer.Deserialize<List<Vantage>>(room.GetProperty("vantages").GetRawText(), Options)!;
            var sightlineList = JsonSerializer.Deserialize<List<Sightline>>(room.GetProperty("sightlines").GetRawText(), Options)!;

            var probe = new LocationDefinition(
                dramaId,
                label,
                null,
                0m,
                [],
                label,
                Surfaces: ["floor"],
                UndressLimit: "none",
                Facilities: [],
                Sound: "quiet",
                WalkIn: true,
                Opportunity: "brief",
                OwnerRole: "shared",
                CoverZones: coverZones,
                Vantages: vantagesList,
                Sightlines: sightlineList);
            PayloadSchemaValidator.ValidateRoomGraph(
                dramaId,
                probe,
                (field, reason) => new DramaConfigurationException("DRAMA-CFG-002", $"{dramaId}: {field} {reason}"));

            cover += coverZones.Count;
            vantages += vantagesList.Count;
            sightlines += sightlineList.Count;
        }

        // The totals the design pack and D-239 state; an edit that adds/removes a room changes these deliberately.
        Assert.Equal(43, cover);
        Assert.Equal(47, vantages);
        Assert.Equal(64, sightlines);
    }

    /// <summary>
    /// D-239: exactly the three public party rooms offer a facade spot — a cover zone whose sightline from a vantage the
    /// husband occupies is partial/blocked for a contact act. The hallway is deliberately none; every private room is
    /// none. This is the data answer the engine's <c>ReadFacade</c> uses.
    /// </summary>
    [Fact]
    public void TheFacadeRooms_AreLivingRoomKitchenAndGameRoom()
    {
        var found = new List<string>();
        foreach (var probe in Probes())
        {
            if (RoomGraph.ReadFacade(probe, "husband", "warm-up") is not null)
            {
                found.Add(probe.Id);
            }
        }

        Assert.Equal(
            new[] { "game-room", "kitchen", "living-room" },
            found.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    private static IReadOnlyList<LocationDefinition> Probes()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var probes = new List<LocationDefinition>();
        foreach (var room in document.RootElement.GetProperty("rooms").EnumerateArray())
        {
            var dramaId = room.GetProperty("dramaId").GetString()!;
            var label = room.GetProperty("label").GetString()!;
            probes.Add(new LocationDefinition(
                dramaId,
                label,
                null,
                0m,
                [],
                label,
                Surfaces: ["floor"],
                UndressLimit: "none",
                Facilities: [],
                Sound: "quiet",
                WalkIn: true,
                Opportunity: "brief",
                OwnerRole: "shared",
                CoverZones: JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), Options),
                Vantages: JsonSerializer.Deserialize<List<Vantage>>(room.GetProperty("vantages").GetRawText(), Options),
                Sightlines: JsonSerializer.Deserialize<List<Sightline>>(room.GetProperty("sightlines").GetRawText(), Options)));
        }

        return probes;
    }

    [Fact]
    public void TheGameRoom_CarriesTheLowCouchTheFacadeSpotNeeds()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var game = document.RootElement.GetProperty("rooms").EnumerateArray()
            .Single(room => room.GetProperty("dramaId").GetString() == "game-room");

        Assert.Contains("low couch", game.GetProperty("description").GetString()!, StringComparison.Ordinal);
        Assert.Contains(
            game.GetProperty("cover").EnumerateArray(),
            zone => zone.GetProperty("id").GetString() == "game-room.couch");
        Assert.Contains(
            game.GetProperty("sightlines").EnumerateArray(),
            line => line.GetProperty("id").GetString() == "game-room.pool-side->couch"
                && line.GetProperty("state").GetString() == "partial");
    }
}
