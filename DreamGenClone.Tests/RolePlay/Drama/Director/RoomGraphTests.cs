using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-239/D-527: the room graph's pure readings. These pin the cover-zone and sightline behavior, including the shared
/// audience reader's conservative all-vantage selection, and the writer-facing room description.
/// </summary>
public sealed class RoomGraphTests
{
    [Fact]
    public void ReadFacade_PicksTheMostOccludedZone_FromTheHusbandsOwnVantage()
    {
        var reading = RoomGraph.ReadFacade(Place(), "husband", "penetrative");

        Assert.NotNull(reading);
        // The couch line is blocked, the card-table line is only partial: the blocked spot is the better facade.
        Assert.Equal("game-room.couch", reading!.ZoneId);
        Assert.Equal("game-room.card-chair", reading.VantageId);
        Assert.Equal("blocked", reading.State);
    }

    [Fact]
    public void ReadFacade_TreatsAClearRoomAsNoFacadeSpot()
    {
        var clear = Place() with
        {
            Sightlines =
            [
                new Sightline("s1", "game-room.card-chair", "game-room.card-table", [], "clear", "the lap", "clear line"),
                new Sightline("s2", "game-room.card-chair", "game-room.couch", [], "clear", "the lap", "clear line"),
            ],
        };

        Assert.Null(RoomGraph.ReadFacade(clear, "husband", "penetrative"));
    }

    [Fact]
    public void ReadFacade_IsSilentWithoutAHusbandVantage_OrAnActFamily()
    {
        var noHusband = Place() with
        {
            Vantages =
            [
                new Vantage("game-room.card-chair", "the chair", "chair", "seated", ["guests"], "the table", "east"),
            ],
        };

        Assert.Null(RoomGraph.ReadFacade(noHusband, "husband", "penetrative"));
        Assert.Null(RoomGraph.ReadFacade(Place(), "husband", actFamily: null));
        Assert.Null(RoomGraph.ReadFacade(Place() with { CoverZones = null }, "husband", "penetrative"));
    }

    /// <summary>
    /// D-460 (2026-12-18): the audience is the husband AND any visible other people. A room whose guests have a clear
    /// line to the only cover cannot hide the act from the room; the husband's blocked line is not enough.
    /// </summary>
    [Fact]
    public void ReadFacadeForAudience_ReturnsNull_WhenAnyAudienceRoleHasAClearLine()
    {
        Assert.Null(RoomGraph.ReadFacadeForAudience(Place(), ["husband", "guests"], "warm-up", 2));
        Assert.NotNull(RoomGraph.ReadFacade(Place(), "husband", "warm-up"));
    }

    /// <summary>D-527: one shared zone is evaluated against every authored vantage in the visible audience.</summary>
    [Fact]
    public void ReadFacadeForAudience_ReturnsTheWorstVisibleRoleReading()
    {
        var place = Place() with
        {
            Sightlines =
            [
                new Sightline("s1", "game-room.card-chair", "game-room.card-table", ["game-room.card-table"], "partial", "the table hides the lap", "seated eye"),
                new Sightline("s2", "game-room.card-chair", "game-room.couch", ["game-room.couch"], "blocked", "nothing below the couch back", "the couch back faces him"),
                new Sightline("s3", "game-room.pool-side", "game-room.couch", ["game-room.couch"], "partial", "heads above the couch back; the lap hidden", "side-on"),
            ],
        };

        var reading = RoomGraph.ReadFacadeForAudience(place, ["husband", "guests"], "warm-up", 2);

        Assert.NotNull(reading);
        Assert.Equal("game-room.pool-side", reading!.VantageId);
        Assert.Equal("partial", reading.State);
    }

    /// <summary>D-460: a kiss is face-level; a lap-level cover does not hide it.</summary>
    [Fact]
    public void ReadFacade_FaceLevelKiss_IsNotHiddenByALapCover()
    {
        Assert.Null(RoomGraph.ReadFacade(Place(), "husband", "warm-up-face"));
        Assert.NotNull(RoomGraph.ReadFacade(Place(), "husband", "warm-up"));
    }

    /// <summary>D-460: the shared family reader maps kiss/neck to the face-level family and the rest to their own.</summary>
    [Fact]
    public void FacadeFamily_ReadsTheRungAndTheFinishFamily()
    {
        var kiss = DramaFixtures.MakeStorylet(
            "act.kiss",
            tags: ["ladder"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var neck = DramaFixtures.MakeStorylet(
            "act.neck",
            tags: ["ladder"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1d'}, channel: 'Private')"]);
        var hold = DramaFixtures.MakeStorylet(
            "act.hold",
            tags: ["ladder"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1e'}, channel: 'Private')"]);
        var touch = DramaFixtures.MakeStorylet(
            "act.touch.clothed",
            tags: ["ladder"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f'}, channel: 'Private')"]);
        var manual = DramaFixtures.MakeStorylet(
            "act.manual.her",
            tags: ["ladder"],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a'}, channel: 'Private')"]);

        Assert.Equal(RoomGraph.FaceLevelWarmUpFamily, RoomGraph.FacadeFamily(kiss.Payload));
        Assert.Equal(RoomGraph.FaceLevelWarmUpFamily, RoomGraph.FacadeFamily(neck.Payload));
        Assert.Equal(RoomGraph.FaceLevelWarmUpFamily, RoomGraph.FacadeFamily(hold.Payload));
        Assert.Equal(RoomGraph.WarmUpFamily, RoomGraph.FacadeFamily(touch.Payload));
        Assert.Equal("manual", RoomGraph.FacadeFamily(manual.Payload));
    }

    [Fact]
    public void Describe_NamesTheCoverTheVantageAndTheSightlines()
    {
        var text = RoomGraph.Describe(Place());

        Assert.Contains("Cover:", text, StringComparison.Ordinal);
        Assert.Contains("the card table", text, StringComparison.Ordinal);
        Assert.Contains("the chair at the card table", text, StringComparison.Ordinal);
        Assert.Contains("to", text, StringComparison.Ordinal);
        Assert.Contains("partial", text, StringComparison.Ordinal);
        Assert.Contains("faces and hands above the table", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_UsesTheVantageLabelWhenASightlineTargetsAVantage()
    {
        var place = Place() with
        {
            Sightlines =
            [
                new Sightline(
                    "game-room.card-chair->pool-side",
                    "game-room.card-chair",
                    "game-room.pool-side",
                    [],
                    "clear",
                    "the whole room",
                    "The pool side is side-on."),
            ],
        };

        var text = RoomGraph.Describe(place);

        Assert.Contains("the chair at the card table to at the pool table: clear", text, StringComparison.Ordinal);
        Assert.DoesNotContain("game-room.pool-side", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_FailsWithPlaceSightlineAndEndpoint_WhenSourceVantageIsInvalid()
    {
        var place = Place() with
        {
            Sightlines =
            [
                Place().Sightlines![0] with { From = "game-room.missing-vantage" },
            ],
        };

        var error = Assert.Throws<DramaConfigurationException>(() => RoomGraph.Describe(place));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Place='game-room'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Sightline='game-room.card-chair->card-table'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Endpoint='from' ('game-room.missing-vantage')", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_FailsWithPlaceSightlineAndEndpoint_WhenDestinationIsInvalid()
    {
        var place = Place() with
        {
            Sightlines =
            [
                Place().Sightlines![0] with { To = "game-room.missing-zone" },
            ],
        };

        var error = Assert.Throws<DramaConfigurationException>(() => RoomGraph.Describe(place));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Place='game-room'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Sightline='game-room.card-chair->card-table'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Endpoint='to' ('game-room.missing-zone')", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_IsSilentForAPlaceThatAuthorsNoGraph()
    {
        Assert.Equal(string.Empty, RoomGraph.Describe(Place() with
        {
            CoverZones = null,
            Vantages = null,
            Sightlines = null,
        }));
    }

    [Fact]
    public void VantagesOf_ReturnsOnlyTheRolesVantages_AndBetweenResolvesByEndpoints()
    {
        var husband = RoomGraph.VantagesOf(Place(), "husband");
        Assert.Single(husband);
        Assert.Equal("game-room.card-chair", husband[0].Id);

        var line = RoomGraph.Between(Place(), "game-room.card-chair", "game-room.card-table");
        Assert.NotNull(line);
        Assert.Equal("partial", line!.State);
        Assert.Null(RoomGraph.Between(Place(), "game-room.card-table", "game-room.card-chair"));
    }

    [Fact]
    public void FullBodyActs_BentOverAndMutualOral_MapToFullBodyFamily_AndFailLivingRoomCouchCover()
    {
        // D-535: the one-sided oral acts (5a/5b) join the full-body family, not the lap/lower-body cover family.
        var livingRoom = LoadPartyLocation("living-room");
        var bentOver = LoadPackStorylet("act.penetrative.bent-over");
        var mutualOral = LoadPackStorylet("act.oral.mutual");

        var bentOverFamily = RoomGraph.FacadeFamily(bentOver);
        var mutualOralFamily = RoomGraph.FacadeFamily(mutualOral);

        Assert.Equal(RoomGraph.FullBodyActFamily, bentOverFamily);
        Assert.Equal(RoomGraph.FullBodyActFamily, mutualOralFamily);

        // A 34-inch sofa back cannot hide standing bent-over sex (7a) or mutual 69 oral (6a) from the living room.
        Assert.Null(RoomGraph.ReadFacadeForAudience(livingRoom, ["husband", "guests"], bentOverFamily, 2));
        Assert.Null(RoomGraph.ReadFacadeForAudience(livingRoom, ["husband", "guests"], mutualOralFamily, 2));

        // Other standing/prone/full-body penetrative acts also require whole-body cover.
        foreach (var entryId in new[]
        {
            "act.penetrative.behind",
            "act.penetrative.standing",
            "act.penetrative.wall",
            "act.penetrative.missionary",
            "act.penetrative.prone",
            "act.penetrative.legs-up",
            "act.penetrative.ride",
            "act.penetrative.spoon",
            "act.penetrative.pounding",
        })
        {
            Assert.Equal(RoomGraph.FullBodyActFamily, RoomGraph.FacadeFamily(LoadPackStorylet(entryId)));
        }

        // D-535 (session 9f3b8f38): one-sided oral is a mouth/head act; a chest-high sofa back leaves the heads above it.
        foreach (var entryId in new[] { "act.oral.him", "act.oral.her" })
        {
            Assert.Equal(RoomGraph.FullBodyActFamily, RoomGraph.FacadeFamily(LoadPackStorylet(entryId)));
            Assert.Null(RoomGraph.ReadFacadeForAudience(
                livingRoom, ["husband", "guests"], RoomGraph.FullBodyActFamily, 2));
        }
    }

    [Fact]
    public void SeatedLapPenetrative_MapsToPenetrative_AndRemainsCoverLegalBehindLivingRoomCouch()
    {
        var livingRoom = LoadPartyLocation("living-room");
        var lap = LoadPackStorylet("act.penetrative.lap");

        var lapFamily = RoomGraph.FacadeFamily(lap);
        Assert.Equal("penetrative", lapFamily);

        var reading = RoomGraph.ReadFacadeForAudience(livingRoom, ["husband", "guests"], lapFamily, 2);
        Assert.NotNull(reading);
        Assert.Equal("living-room.couch-back-hearth", reading!.ZoneId);

        // A bare lap/lower-body cover without seated-act or whole-body does not hide penetrative sex.
        var lapOnlyRoom = Place() with
        {
            CoverZones =
            [
                Place().CoverZones![0] with { Covers = ["lap", "lower-body"] },
                Place().CoverZones![1] with { Covers = ["lap", "lower-body"] },
            ],
        };
        Assert.Null(RoomGraph.ReadFacade(lapOnlyRoom, "husband", lapFamily));
    }

    [Fact]
    public void WholeBodyCoverZone_HiddenFromAllAudienceVantages_AdmitsFullBodyActFamily()
    {
        var alcoveRoom = new LocationDefinition(
            "lounge",
            "Lounge",
            "lounge",
            25m,
            ["hallway"],
            "A dim lounge with a recessed booth behind a full-height partition.",
            Surfaces: ["seat", "floor", "wall"],
            UndressLimit: "partial",
            Facilities: [],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "some",
            OwnerRole: "shared",
            CoverZones:
            [
                new CoverZone(
                    "lounge.booth",
                    "the recessed booth",
                    "wall",
                    "full",
                    "opaque",
                    "fixed",
                    ["whole-body"],
                    "behind the full-height partition",
                    MaxCoveredParticipants: 2),
            ],
            Vantages:
            [
                new Vantage("lounge.hearth", "at the hearth", "chair", "seated", ["husband"], "the bar", "west wall"),
                new Vantage("lounge.bar", "at the bar", "standing", "standing", ["guests"], "the hearth", "east wall"),
            ],
            Sightlines:
            [
                new Sightline("s1", "lounge.hearth", "lounge.booth", ["lounge.booth"], "blocked", "nothing behind the partition", "partition between"),
                new Sightline("s2", "lounge.bar", "lounge.booth", ["lounge.booth"], "partial", "only the partition edge", "partition cuts the corner"),
            ]);

        var reading = RoomGraph.ReadFacadeForAudience(alcoveRoom, ["husband", "guests"], RoomGraph.FullBodyActFamily, 2);
        Assert.NotNull(reading);
        Assert.Equal("lounge.booth", reading!.ZoneId);
        Assert.Equal("lounge.bar", reading.VantageId);
        Assert.Equal("partial", reading.State);

        // Seated/lap-only zones do not admit FullBodyActFamily.
        Assert.Null(RoomGraph.ReadFacade(Place(), "husband", RoomGraph.FullBodyActFamily));
    }

    private static readonly JsonSerializerOptions PackJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static Storylet LoadPackStorylet(string entryId)
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            CatalogKinds.Storylet,
            entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static LocationDefinition LoadPartyLocation(string dramaId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "room-graph", "party.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var room in document.RootElement.GetProperty("rooms").EnumerateArray())
        {
            if (!string.Equals(room.GetProperty("dramaId").GetString(), dramaId, StringComparison.Ordinal))
            {
                continue;
            }

            return new LocationDefinition(
                dramaId,
                room.GetProperty("label").GetString()!,
                null,
                20m,
                [],
                room.GetProperty("description").GetString()!,
                Surfaces: ["floor", "seat", "table"],
                UndressLimit: "partial",
                Facilities: [],
                Sound: "carries",
                WalkIn: true,
                Opportunity: "some",
                OwnerRole: "shared",
                CoverZones: JsonSerializer.Deserialize<List<CoverZone>>(
                    room.GetProperty("cover").GetRawText(), PackJsonOptions),
                Vantages: JsonSerializer.Deserialize<List<Vantage>>(
                    room.GetProperty("vantages").GetRawText(), PackJsonOptions),
                Sightlines: JsonSerializer.Deserialize<List<Sightline>>(
                    room.GetProperty("sightlines").GetRawText(), PackJsonOptions));
        }

        throw new InvalidOperationException($"Room '{dramaId}' was not found in party.json.");
    }

    private static LocationDefinition Place() => new(
        "game-room",
        "Game room",
        "game-room",
        25m,
        ["hallway"],
        "A converted back room with a pool table, a card table and a low couch.",
        Surfaces: ["table", "seat", "floor", "wall"],
        UndressLimit: "partial",
        Facilities: [],
        Sound: "carries",
        WalkIn: true,
        Opportunity: "some",
        OwnerRole: "shared",
        CoverZones:
        [
            new CoverZone(
                "game-room.card-table",
                "the card table",
                "table",
                "waist",
                "opaque",
                "fixed",
                ["lap", "lower-body", "seated-act"],
                "by the window",
                MaxCoveredParticipants: 2),
            new CoverZone(
                "game-room.couch",
                "the low couch",
                "sofa",
                "chest",
                "opaque",
                "fixed",
                ["lap", "lower-body", "seated-act"],
                "against the south wall",
                MaxCoveredParticipants: 2),
        ],
        Vantages:
        [
            new Vantage(
                "game-room.card-chair",
                "the chair at the card table",
                "chair",
                "seated",
                ["husband"],
                "the table",
                "the east wall"),
            new Vantage(
                "game-room.pool-side",
                "at the pool table",
                "standing",
                "standing",
                ["other", "guests"],
                "the room",
                "the north rail"),
        ],
        Sightlines:
        [
            new Sightline(
                "game-room.card-chair->card-table",
                "game-room.card-chair",
                "game-room.card-table",
                ["game-room.card-table"],
                "partial",
                "faces and hands above the table; the lap hidden",
                "Seated eye about four feet."),
            new Sightline(
                "game-room.card-chair->couch",
                "game-room.card-chair",
                "game-room.couch",
                ["game-room.couch"],
                "blocked",
                "nothing below the couch back",
                "The couch back faces him."),
            new Sightline(
                "game-room.pool-side->couch",
                "game-room.pool-side",
                "game-room.couch",
                [],
                "clear",
                "them on the couch from the side",
                "The pool side is side-on."),
        ]);
}
