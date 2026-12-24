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
        var den = AffairPlacement.Score(
            Place(map, "den"),
            AffairContext.None with { Placement = DramaFixtures.PlacementPolicy() },
            map);

        Assert.Equal(64, den.Score);
        Assert.Contains(den.Reasons, reason => reason.Contains("score 64", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingPlacementSettings_FailsDramaCfg002()
    {
        var map = Map();

        var error = Assert.Throws<DramaConfigurationException>(
            () => AffairPlacement.Score(Place(map, "den"), AffairContext.None, map));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("placement", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AuthoredPlacementMultipliers_ScaleQuietAndNormalHouseRisk()
    {
        var map = Map();
        var custom = new PlacementSettings(QuietHouseMultiplier: 0.5m, NormalHouseMultiplier: 1.5m);
        var quiet = new AffairContext(
            Window: OpportunityBand.Long,
            Traffic: TrafficBand.None,
            Placement: custom);
        var normal = new AffairContext(
            Window: OpportunityBand.Brief,
            Traffic: TrafficBand.Low,
            Placement: custom);

        var quietScore = AffairPlacement.Score(Place(map, "den"), quiet, map);
        var normalScore = AffairPlacement.Score(Place(map, "den"), normal, map);

        Assert.True(quietScore.Score > normalScore.Score);
        Assert.Contains(quietScore.Reasons, reason => reason.Contains("quiet 0.5", StringComparison.Ordinal));
        Assert.Contains(normalScore.Reasons, reason => reason.Contains("quiet 1.5", StringComparison.Ordinal));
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

    [Fact]
    public void Ambient_PresentAgentMissingDimension_FailsWithConfigurationDiagnostic()
    {
        var wife = DramaFixtures.Agent("becky", "wife");
        var dimensions = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal);
        dimensions.Remove("affect.thrill");
        wife = wife with { Dims = dimensions };

        var exception = Assert.Throws<DramaConfigurationException>(
            () => AffairPlacement.Ambient([wife], window: null, traffic: null));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("becky", exception.Message, StringComparison.Ordinal);
        Assert.Contains("affect.thrill", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ambient_PresentAgentAuthoredZeroDimension_PreservesZero()
    {
        var wife = DramaFixtures.Agent("becky", "wife");
        var dimensions = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
        {
            ["affect.arousal"] = 0m,
        };
        wife = wife with { Dims = dimensions };

        var context = AffairPlacement.Ambient([wife], window: null, traffic: null);

        Assert.Equal(0m, context.WifeArousal);
    }

    [Fact]
    public void Ambient_AbsentOptionalOtherRole_PreservesAbsentRoleRepresentation()
    {
        var wife = DramaFixtures.Agent("becky", "wife");

        var context = AffairPlacement.Ambient([wife], window: null, traffic: null);

        Assert.Null(context.OtherPursuit);
        Assert.Null(context.OtherAssertiveness);
        Assert.Equal(70m / 3m, context.RiskTolerance);
    }

    [Fact]
    public void Ambient_RealShapedPresentAgent_DoesNotRequireUnseededDominance()
    {
        var wife = DramaFixtures.Agent("becky", "wife");

        Assert.False(wife.Dims.ContainsKey("disposition.dominance"));

        var context = AffairPlacement.Ambient([wife], window: null, traffic: null);

        Assert.Equal(wife.Dims["affect.thrill"], context.WifeThrill);
    }

    [Fact]
    public void RiskTolerance_PresentOtherWithTwoZeros_UsesThePairAverage()
    {
        var context = new AffairContext(
            WifeExhibitionism: 0m,
            WifeThrill: 0m,
            WifeBoundaryFirmness: 30m,
            OtherPursuit: 0m,
            OtherAssertiveness: 0m);

        Assert.Equal(70m / 3m / 2m, context.RiskTolerance);
    }

    [Fact]
    public void RiskTolerance_PartialOtherDimensions_FailsWithConfigurationDiagnostic()
    {
        var context = new AffairContext(OtherPursuit: 0m);

        var exception = Assert.Throws<DramaConfigurationException>(() => _ = context.RiskTolerance);

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("both OtherPursuit and OtherAssertiveness", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void RiskTolerance_OutOfRangeWifeDimension_FailsWithConfigurationDiagnostic(decimal value)
    {
        var context = new AffairContext(
            WifeExhibitionism: value,
            OtherPursuit: 0m,
            OtherAssertiveness: 0m);

        var exception = Assert.Throws<DramaConfigurationException>(() => _ = context.RiskTolerance);

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(nameof(AffairContext.WifeExhibitionism), exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void RiskTolerance_OutOfRangeOtherDimension_FailsWithConfigurationDiagnostic(decimal value)
    {
        var context = new AffairContext(
            OtherPursuit: value,
            OtherAssertiveness: 0m);

        var exception = Assert.Throws<DramaConfigurationException>(() => _ = context.RiskTolerance);

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains(nameof(AffairContext.OtherPursuit), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RiskTolerance_ValidBoundaryDimensions_AreAcceptedWithoutClamping()
    {
        var context = new AffairContext(
            WifeExhibitionism: 0m,
            WifeThrill: 100m,
            WifeBoundaryFirmness: 0m,
            OtherPursuit: 0m,
            OtherAssertiveness: 100m);

        Assert.Equal((200m / 3m + 50m) / 2m, context.RiskTolerance);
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
        OtherAssertiveness: 20m,
        Placement: DramaFixtures.PlacementPolicy());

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
