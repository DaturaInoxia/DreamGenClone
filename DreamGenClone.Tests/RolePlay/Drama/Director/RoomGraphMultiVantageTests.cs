using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0A (D-527): a shared facade needs one physical zone that hides the same contact from every visible role.
/// The operator's conservative all-vantage rule is the target: a role cannot be choosily placed at its harmless
/// vantage, and an unproven sightline cannot be treated as cover.
/// </summary>
public sealed class RoomGraphMultiVantageTests
{
    private const string WarmUp = "warm-up";

    [Fact]
    public void SplitZones_DoNotCombineIntoCover() =>
        Assert.Null(RoomGraph.ReadFacadeForAudience(SplitZoneRoom(), ["husband", "guests"], WarmUp, 2));

    [Fact]
    public void ASharedZone_AuthoredAfterSplitZones_Wins()
    {
        var reading = RoomGraph.ReadFacadeForAudience(SharedZoneRoom(), ["husband", "guests"], WarmUp, 2);

        Assert.NotNull(reading);
        Assert.Equal("shared", reading!.ZoneId);
    }

    [Fact]
    public void OneClearVantage_DisqualifiesTheZone()
    {
        var shared = SharedZoneRoom();
        var room = shared with
        {
            Sightlines = shared.Sightlines!
                .Select(line => line.Id == "husband-lounge-shared"
                    ? line with { State = "clear", Reveals = "the whole couch" }
                    : line)
                .ToList(),
        };

        Assert.Null(RoomGraph.ReadFacadeForAudience(room, ["husband", "guests"], WarmUp, 2));
    }

    [Fact]
    public void MissingSightlineForASecondVantage_IsNotAssumedCovered()
    {
        var shared = SharedZoneRoom();
        var room = shared with
        {
            Sightlines = shared.Sightlines!
                .Where(line => line.Id != "husband-lounge-shared")
                .ToList(),
        };

        Assert.Null(RoomGraph.ReadFacadeForAudience(room, ["husband", "guests"], WarmUp, 2));
    }

    [Fact]
    public void MissingRoleVantage_IsNotAssumedCovered() =>
        Assert.Null(RoomGraph.ReadFacadeForAudience(
            SharedZoneRoom(),
            ["husband", "unmapped-outsider"],
            WarmUp,
            2));

    /// <summary>
    /// DQ-9b requires capacity to be authored and honored for the entire covered participant set.
    /// </summary>
    [Fact]
    public void RequiredCoverCapacity_IsExplicitConfiguration() =>
        Assert.NotNull(typeof(CoverZone).GetProperty("MaxCoveredParticipants"));

    [Fact]
    public void AZoneMustHaveCapacityForEveryCoveredParticipant()
    {
        var tooSmall = SharedZoneRoom(sharedCapacity: 2);
        var enough = SharedZoneRoom(sharedCapacity: 3);

        Assert.Null(RoomGraph.ReadFacadeForAudience(tooSmall, ["husband", "guests"], WarmUp, 3));
        Assert.Equal(
            "shared",
            RoomGraph.ReadFacadeForAudience(enough, ["husband", "guests"], WarmUp, 3)?.ZoneId);
    }

    private static LocationDefinition SharedZoneRoom(int sharedCapacity = 3)
    {
        var split = SplitZoneRoom();
        return split with
        {
            CoverZones =
            [
                ..split.CoverZones!,
                new CoverZone(
                    "shared",
                    "the long booth",
                    "booth",
                    "chest",
                    "opaque",
                    "fixed",
                    ["lap", "lower-body"],
                    "south wall",
                    MaxCoveredParticipants: sharedCapacity),
            ],
            Vantages =
            [
                ..split.Vantages!,
                new Vantage("husband-lounge", "the second husband chair", "chair", "seated", ["husband"], "the booth", "west"),
            ],
            Sightlines =
            [
                ..split.Sightlines!,
                new Sightline("husband-chair-shared", "husband-chair", "shared", ["shared"], "blocked", "nothing below the booth back", "occluded"),
                new Sightline("guests-dining-shared", "guests-dining", "shared", ["shared"], "blocked", "nothing below the booth back", "occluded"),
                new Sightline("husband-lounge-shared", "husband-lounge", "shared", ["shared"], "blocked", "nothing below the booth back", "occluded"),
            ],
        };
    }

    private static LocationDefinition SplitZoneRoom() => new(
        "room",
        "Room",
        null,
        50m,
        [],
        "A room with two partial covers.",
        Surfaces: ["floor"],
        UndressLimit: "full",
        Facilities: [],
        Sound: "quiet",
        WalkIn: false,
        Opportunity: "private",
        OwnerRole: "shared",
        CoverZones:
        [
            new CoverZone(
                "husband-only",
                "husband cover",
                "sofa",
                "waist",
                "opaque",
                "fixed",
                ["lap", "lower-body"],
                "east",
                MaxCoveredParticipants: 2),
            new CoverZone(
                "guests-only",
                "guest cover",
                "bar",
                "waist",
                "opaque",
                "fixed",
                ["lap", "lower-body"],
                "west",
                MaxCoveredParticipants: 2),
        ],
        Vantages:
        [
            new Vantage("husband-chair", "husband chair", "chair", "seated", ["husband"], "east", "east wall"),
            new Vantage("guests-dining", "guests dining", "chair", "seated", ["guests"], "west", "west wall"),
        ],
        Sightlines:
        [
            new Sightline("husband-chair-husband-only", "husband-chair", "husband-only", ["husband-only"], "blocked", "hidden", "occluded"),
            new Sightline("husband-chair-guests-only", "husband-chair", "guests-only", [], "clear", "visible", "clear"),
            new Sightline("guests-dining-husband-only", "guests-dining", "husband-only", [], "clear", "visible", "clear"),
            new Sightline("guests-dining-guests-only", "guests-dining", "guests-only", ["guests-only"], "blocked", "hidden", "occluded"),
        ]);
}
