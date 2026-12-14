using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// D-263 (2026-12-08): the private relocation ranks a place by PRIVACY MINUS THE COST OF BEING CAUGHT. The old owner
/// bonus (+18 his room, +10 neutral) was a proxy for that one fact; it is gone, and the encounter risk says it directly,
/// per place, scaled by the pair's tolerance and the husband/environment context. These tests pin the outcome the
/// operator asked for: a calm pair takes the den, not the bunkie; a pair who want the risk can still take the bunkie; the
/// spare room (the guest room) is the hardest to explain; and the husband's presence raises the cost.
/// </summary>
public sealed class AffairPlacementTests
{
    [Fact]
    public void TheCalmPair_TakesTheDenOverTheBunkie()
    {
        var map = Map();

        var den = AffairPlacement.Score(Place(map, "den"), Calm(), map);
        var bunkie = AffairPlacement.Score(Place(map, "bunkie-one"), Calm(), map);

        Assert.True(den.Score > bunkie.Score, $"den {den.Score} should beat bunkie {bunkie.Score}");
        Assert.Equal("den", AffairPlacement.Choose(map, "hallway", Calm(), "test")!.LocationId);
        Assert.Contains(den.Reasons, reason => reason.StartsWith("risk 20", StringComparison.Ordinal));
    }

    [Fact]
    public void TheRiskyPair_CanStillTakeTheBunkie()
    {
        var map = Map();

        // The same places, the same husband: only the pair's tolerance changes. At 100 the risk costs nothing.
        var risky = Calm() with
        {
            WifeExhibitionism = 100m,
            WifeThrill = 100m,
            WifeBoundaryFirmness = 0m,
            OtherPursuit = 100m,
            OtherAssertiveness = 100m,
        };
        Assert.Equal(100m, risky.RiskTolerance);
        Assert.True(
            AffairPlacement.Score(Place(map, "bunkie-one"), risky, map).Score
            > AffairPlacement.Score(Place(map, "den"), risky, map).Score);

        var choice = AffairPlacement.Choose(map, "hallway", risky, "test");
        Assert.NotNull(choice);
        Assert.StartsWith("bunkie", choice!.LocationId, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGuestRoom_IsTheHardestToExplain()
    {
        var map = Map();

        var guest = AffairPlacement.Score(Place(map, "guest-room"), Calm(), map);
        var bunkie = AffairPlacement.Score(Place(map, "bunkie-one"), Calm(), map);
        var den = AffairPlacement.Score(Place(map, "den"), Calm(), map);

        // The spare room's risk (95) is at least the bunkie's (85) and far above his own room's (20).
        Assert.True(guest.Score < bunkie.Score, $"guest {guest.Score} should be below bunkie {bunkie.Score}");
        Assert.True(guest.Score < den.Score);
        Assert.NotEqual("guest-room", AffairPlacement.Choose(map, "hallway", Calm(), "test")!.LocationId);
    }

    [Fact]
    public void TheHusbandNearby_RaisesTheCost()
    {
        var map = Map();
        var away = Calm() with { HasHusband = false };
        var nearby = Calm() with { HusbandLocationId = "hallway" };

        var awayScore = AffairPlacement.Score(Place(map, "den"), away, map).Score;
        var nearbyScore = AffairPlacement.Score(Place(map, "den"), nearby, map).Score;

        Assert.True(nearbyScore < awayScore, $"nearby {nearbyScore} should be below away {awayScore}");
    }

    [Fact]
    public void TheScore_IsPrivacyMinusTheContextualRisk()
    {
        // No husband, no traffic/discretion, no tolerance: the only factors left are privacy and the risk. The den is
        // 80 - (20 x 0.8) = 64, not the old 80 + 18 = 98.
        var map = Map();
        var den = AffairPlacement.Score(Place(map, "den"), AffairContext.None, map);

        Assert.Equal(64, den.Score);
        Assert.Contains(den.Reasons, reason => reason.Contains("score 64", StringComparison.Ordinal));
    }

    [Fact]
    public void RiskTolerance_AveragesTheTwoHalves_AndFallsBackToTheWifeWhenNoOtherManIsCast()
    {
        var both = new AffairContext(
            WifeExhibitionism: 100m,
            WifeThrill: 100m,
            WifeBoundaryFirmness: 0m,
            OtherPursuit: 100m,
            OtherAssertiveness: 100m);
        Assert.Equal(100m, both.RiskTolerance);

        var none = new AffairContext();
        Assert.Equal(0m, none.RiskTolerance);

        var wifeOnly = new AffairContext(
            WifeExhibitionism: 100m,
            WifeThrill: 100m,
            WifeBoundaryFirmness: 0m);
        Assert.Equal(100m, wifeOnly.RiskTolerance);
    }

    [Fact]
    public void AHusbandsRoom_IsNotAPrivateDestination()
    {
        var map = Map();
        var husbandInBunkie = Calm() with { HusbandLocationId = "bunkie-one" };

        var choice = AffairPlacement.Choose(map, "hallway", husbandInBunkie, "test");
        Assert.NotNull(choice);
        Assert.NotEqual("bunkie-one", choice!.LocationId);

        // He is one of the beat's roles, not an unwelcome witness: his room is a legal candidate again (the destination
        // is still ranked by risk, so the den can win).
        var participant = husbandInBunkie with { HusbandIsParticipant = true };
        Assert.NotNull(AffairPlacement.Choose(map, "hallway", participant, "test"));
    }

    [Fact]
    public void TheLadderBeat_ResolvesToTheDenForACalmPair()
    {
        var map = Map();
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: "hallway"),
            DramaFixtures.Agent("dean", "other", location: "hallway"),
            DramaFixtures.Agent("ken", "husband", location: "hallway"),
        };
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var calm = ScenePlacement.TryResolve(
            Ladder(),
            bindings,
            agents,
            map,
            "ladder.1d",
            affair: AffairPlacement.ForBeat(Calm(), bindings));
        Assert.Equal("den", calm);

        var risky = Calm() with
        {
            WifeExhibitionism = 100m,
            WifeThrill = 100m,
            WifeBoundaryFirmness = 0m,
            OtherPursuit = 100m,
            OtherAssertiveness = 100m,
        };
        var riskyPlace = ScenePlacement.TryResolve(
            Ladder(),
            bindings,
            agents,
            map,
            "ladder.1d",
            affair: AffairPlacement.ForBeat(risky, bindings));
        Assert.StartsWith("bunkie", riskyPlace!, StringComparison.Ordinal);
    }

    // â”€â”€ helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static AffairContext Calm() => new(
        HasHusband: true,
        HusbandLocationId: "hallway",
        Window: OpportunityBand.Long,
        Traffic: TrafficBand.Low,
        Discretion: DiscretionLevel.Critical,
        WifeExhibitionism: 10m,
        WifeThrill: 10m,
        WifeBoundaryFirmness: 80m,
        OtherPursuit: 20m,
        OtherAssertiveness: 20m);

    private static LocationMap Map() => LocationMap.From(Places());

    private static LocationDefinition Place(LocationMap map, string id)
        => Places().Single(place => string.Equals(place.Id, id, StringComparison.Ordinal));

    private static IReadOnlyList<LocationDefinition> Places()
    {
        string[] every =
        [
            "living-room", "kitchen", "game-room", "garden", "hot-tub", "bunkies",
            "bunkie-one", "bunkie-two", "bunkie-three", "den", "guest-room",
        ];
        return
        [
            new LocationDefinition("hallway", "Hallway", null, 10m, every, "The hall.", OwnerRole: "shared",
                EncounterRisk: 10m, RiskNote: "people pass through"),
            new LocationDefinition("living-room", "Living room", null, 20m, ["hallway"], "The party.", OwnerRole: "shared",
                EncounterRisk: 5m),
            new LocationDefinition("kitchen", "Kitchen", null, 15m, ["hallway"], "The kitchen.", OwnerRole: "shared",
                EncounterRisk: 5m),
            new LocationDefinition("game-room", "Game room", null, 25m, ["hallway"], "The games.", OwnerRole: "shared",
                EncounterRisk: 10m),
            new LocationDefinition("garden", "Garden", null, 90m, ["hallway", "hot-tub", "bunkies"], "The garden.", OwnerRole: "shared",
                EncounterRisk: 40m),
            new LocationDefinition("hot-tub", "Hot tub", null, 85m, ["garden"], "The tub.", OwnerRole: "shared",
                EncounterRisk: 35m),
            new LocationDefinition("bunkies", "Bunkies", null, 85m, ["garden", "hallway", "bunkie-one", "bunkie-two", "bunkie-three"], "The cabins.",
                OwnerRole: "none", EncounterRisk: 90m),
            new LocationDefinition("bunkie-one", "Bunkie one", null, 90m, ["bunkies"], "A cabin.", OwnerRole: "none",
                EncounterRisk: 85m),
            new LocationDefinition("bunkie-two", "Bunkie two", null, 90m, ["bunkies"], "A cabin.", OwnerRole: "none",
                EncounterRisk: 80m),
            new LocationDefinition("bunkie-three", "Bunkie three", null, 90m, ["bunkies"], "A cabin.", OwnerRole: "none",
                EncounterRisk: 75m),
            new LocationDefinition("den", "The den", null, 80m, ["hallway"], "His room.", OwnerRole: "other",
                EncounterRisk: 20m, RiskNote: "his own room; she could be talking to him"),
            new LocationDefinition("guest-room", "Guest room", null, 75m, ["hallway"], "The spare room.", OwnerRole: "husband-wife",
                EncounterRisk: 95m, RiskNote: "another man in their room"),
        ];
    }

    private static Storylet Ladder()
        => new(
            Initiator: new StoryletInitiator("wife", null),
            Intention: new StoryletIntention("agent(wife).need.intimacy > 0", "agent(wife).need.intimacy"),
            Roles:
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("other", "true", true, 1),
            ],
            Preconditions: "present(wife) and present(other)",
            Interest: "10",
            Tags: ["ladder"],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract([], [], "stop", [], null),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 40),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(2, 4),
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true);
}
