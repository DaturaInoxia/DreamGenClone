using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-239 (2026-12-08): the room graph's pure readings. These pin the three things the readers rely on: a facade reading
/// picks the most occluded cover zone from the role's own vantage (never a guessed seat), a clear room is NOT a facade
/// spot, and the writer-facing description names the cover and the lines. The data is authored per place; these tests use
/// a small game-room-shaped fixture, not the content file, so they stay fast and independent of the pack.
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
        Assert.Null(RoomGraph.ReadFacadeForAudience(Place(), ["husband", "guests"], "warm-up"));
        Assert.NotNull(RoomGraph.ReadFacade(Place(), "husband", "warm-up"));
    }

    /// <summary>D-460: the audience reading is the least occluded role's line, not the husband's best line.</summary>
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

        var reading = RoomGraph.ReadFacadeForAudience(place, ["husband", "guests"], "warm-up");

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
                "by the window"),
            new CoverZone(
                "game-room.couch",
                "the low couch",
                "sofa",
                "chest",
                "opaque",
                "fixed",
                ["lap", "lower-body", "seated-act"],
                "against the south wall"),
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
