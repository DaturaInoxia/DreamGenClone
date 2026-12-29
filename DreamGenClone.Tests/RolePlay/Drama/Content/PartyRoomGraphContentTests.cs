using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-239/D-527: the authored Party room graph is content. This reads <c>party.json</c>, validates its graph structure
/// with the authored capacity, and separately proves that deliberately stripping capacity is invalid.
/// </summary>
public sealed class PartyRoomGraphContentTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    public void EveryPartyRoomGraph_ValidatesWithExplicitTestCapacity()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var rooms = document.RootElement.GetProperty("rooms");

        // D-527 Phase 0A/6A: assert the invariants, not stale hard-coded counts from the old 12-room pack. The current
        // source has 13 rooms (including guest-room-two); totals are 43 cover / 50 vantages / 72 sightlines (including
        // the two Phase 6A physical sightlines living-room.couch-window->couch-back-hearth and game-room.card-chair->bar).
        Assert.Equal(13, rooms.GetArrayLength());

        var cover = 0;
        var vantages = 0;
        var sightlines = 0;
        foreach (var room in rooms.EnumerateArray())
        {
            var dramaId = room.GetProperty("dramaId").GetString()!;
            var label = room.GetProperty("label").GetString()!;
            var coverZones = JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), Options)!;
            Assert.All(coverZones, zone => Assert.Equal(3, zone.MaxCoveredParticipants));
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

        // D-601: 13 rooms, 44 cover zones (added living-room.drinks-sideboard with discoverRisk on every zone),
        // 50 vantages, 76 sightlines. Update deliberately when room content changes.
        Assert.Equal(44, cover);
        Assert.Equal(50, vantages);
        Assert.Equal(76, sightlines);
    }

    [Fact]
    public void PartyCoverWithoutAuthoredCapacity_IsInvalidConfiguration()
    {
        var living = Probes(withTestCapacity: false).Single(place => place.Id == "living-room");

        Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.ValidateRoomGraph(
                living.Id,
                living,
                (field, reason) => new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"{living.Id}: {field} {reason}")));
    }

    /// <summary>
    /// D-463 (2026-12-18, session 707bef99 step 6): the garden bench is a real pair cover — the wisteria pergola over it
    /// — but the path still sees the bench, so the room reading is Partly, not Hidden. This is the authored room graph
    /// the exposure/brief read instead of leaving the page's wisteria unsupported.
    /// </summary>
    [Fact]
    public void TheGardenBench_ReadsThePergolaAsThePairCover_AtThePathBand()
    {
        var garden = Assert.Single(Probes(), place => place.Id == "garden");
        var cover = RoomGraph.ReadPairCover(garden);

        Assert.NotNull(cover);
        Assert.Equal("garden.bench", cover!.VantageId);
        Assert.Equal("garden.pergola", cover.ZoneId);
        Assert.Equal("pergola", cover.ZoneKind);
        Assert.Equal(ConcealmentBand.Partly, cover.Band);
        Assert.Equal("clear", cover.State);
    }

    /// <summary>
    /// D-521 / D-601: the living-room standing drinks sideboard is the preferred low-risk cover zone; the reading
    /// carries its authored cover kind, while the high-risk couch-back floor-hide is ruled out under the ceiling.
    /// </summary>
    [Fact]
    public void TheLivingRoomPreferredCover_CarriesItsSideboardCoverKind_AndRulesOutFloorHideUnderCeiling()
    {
        var living = Assert.Single(Probes(), place => place.Id == "living-room");
        var reading = RoomGraph.ReadFacadeForAudience(living, ["husband"], "warm-up", 2, maxDiscoverRisk: 60m);

        Assert.NotNull(reading);
        Assert.Equal("living-room.drinks-sideboard", reading!.ZoneId);
        Assert.Equal("sideboard", reading.ZoneKind);

        Assert.Null(RoomGraph.ReadFacadeForAudience(
            living, ["husband", "guests"], "warm-up", 2, maxDiscoverRisk: 60m, pinnedZoneId: "living-room.couch-back-hearth"));
    }

    [Fact]
    public void TheLivingRoomCouchWindowWithoutASightline_IsNotProvenGuestCover()
    {
        var living = Assert.Single(Probes(), place => place.Id == "living-room");
        var stripped = living with
        {
            Sightlines = living.Sightlines!
                .Where(line => line.Id != "living-room.couch-window->couch-back-hearth"
                    && line.Id != "living-room.couch-window->drinks-sideboard")
                .ToList(),
        };

        Assert.Null(RoomGraph.ReadFacadeForAudience(stripped, ["husband", "guests"], "warm-up", 2));
    }

    [Fact]
    public void TheThreePublicPartyRooms_ProveSharedCover_ForHusbandAndGuests()
    {
        var probes = Probes().ToDictionary(place => place.Id, StringComparer.Ordinal);
        var expected = new (string RoomId, string ZoneId)[]
        {
            ("living-room", "living-room.drinks-sideboard"),
            ("kitchen", "kitchen.counter"),
            ("game-room", "game-room.bar"),
        };

        foreach (var (roomId, zoneId) in expected)
        {
            var place = probes[roomId];
            var pairCover = RoomGraph.ReadFacadeForAudience(place, ["husband", "guests"], RoomGraph.WarmUpFamily, 2, maxDiscoverRisk: 60m);
            var trioCover = RoomGraph.ReadFacadeForAudience(place, ["husband", "guests"], RoomGraph.WarmUpFamily, 3, maxDiscoverRisk: 60m);

            Assert.NotNull(pairCover);
            Assert.Equal(zoneId, pairCover!.ZoneId);
            Assert.Equal("partial", pairCover.State);

            Assert.NotNull(trioCover);
            Assert.Equal(zoneId, trioCover!.ZoneId);
            Assert.Equal("partial", trioCover.State);
        }
    }

    [Fact]
    public void TheGameRoomClearCardChairVantage_DisqualifiesTheCouch()
    {
        var gameRoom = Assert.Single(Probes(), place => place.Id == "game-room");

        var reading = RoomGraph.ReadFacadeForAudience(gameRoom, ["husband"], "warm-up", 2);

        Assert.NotNull(reading);
        Assert.NotEqual("game-room.couch", reading!.ZoneId);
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

    private static IReadOnlyList<LocationDefinition> Probes(bool withTestCapacity = true)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var probes = new List<LocationDefinition>();
        foreach (var room in document.RootElement.GetProperty("rooms").EnumerateArray())
        {
            var dramaId = room.GetProperty("dramaId").GetString()!;
            var label = room.GetProperty("label").GetString()!;
            var coverZones = JsonSerializer.Deserialize<List<CoverZone>>(room.GetProperty("cover").GetRawText(), Options);
            if (!withTestCapacity && coverZones is not null)
            {
                coverZones = coverZones
                    .Select(zone => zone with { MaxCoveredParticipants = null })
                    .ToList();
            }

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
                CoverZones: coverZones,
                Vantages: JsonSerializer.Deserialize<List<Vantage>>(room.GetProperty("vantages").GetRawText(), Options),
                Sightlines: JsonSerializer.Deserialize<List<Sightline>>(room.GetProperty("sightlines").GetRawText(), Options)));
        }

        return probes;
    }

    /// <summary>
    /// D-460 (2026-12-18): the living room's chimney alcove can hide a kiss from the husband, but the guests at the
    /// dining end see into the alcove; the room cannot hide a face-level kiss from the whole party. The lap-level
    /// clothed grope behind the couch back is still hidden from the husband and (to the waist) from the guests.
    /// </summary>
    [Fact]
    public void TheLivingRoom_DoesNotHideAFaceLevelKiss_FromTheParty()
    {
        var livingRoom = Probes().Single(probe => probe.Id == "living-room");

        Assert.NotNull(RoomGraph.ReadFacade(livingRoom, "husband", RoomGraph.FaceLevelWarmUpFamily));
        Assert.Null(RoomGraph.ReadFacadeForAudience(
            livingRoom,
            ["husband", "guests"],
            RoomGraph.FaceLevelWarmUpFamily,
            2));
        var warmUp = RoomGraph.ReadFacadeForAudience(livingRoom, ["husband", "guests"], RoomGraph.WarmUpFamily, 2, maxDiscoverRisk: 60m);
        Assert.NotNull(warmUp);
        Assert.Equal("living-room.drinks-sideboard", warmUp!.ZoneId);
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
