using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-527 Phase 3: single pre-pick <see cref="EncounterLegalityEvaluator"/> coverage — (a) exposure legality and
/// <c>content:route</c> projection across 2-man and 3-man inner circles plus shared-zone cover, (b) phase intent
/// matching across <see cref="EncounterPhase"/> values, and (c) fail-fast on missing <see cref="ExposureRiskSettings"/>
/// and <see cref="PlacementSettings"/>.
/// </summary>
public sealed class EncounterLegalityEvaluatorTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Sam = "sam";
    private const string Husband = "ken";
    private const string LivingRoom = "living-room";
    private const string Garden = "garden";
    private const string Kitchen = "kitchen";

    [Fact]
    public void EvaluateExposureAndRoute_TwoManInnerCircle_BlocksPublicBareActAndPromotesContentRoute()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Kitchen),
        };
        var act = BareAct("act.bare-skin");
        var route = RouteProducer("brief.slip-away", StoryletRelocations.PrivateIfNeeded);
        var state = StateWith(agents, [HusbandKnownInKitchen()]);
        var request = BuildRequest([act, route], agents, state, DramaFixtures.ExposureRisk(), DramaFixtures.PlacementPolicy());

        var outcome = EncounterLegalityEvaluator.EvaluateExposureAndRoute(
            [
                new ExposureLegalityCandidate(act, PairBindings(Dean), LivingRoom, Eligible: true, Salience: 50m),
                new ExposureLegalityCandidate(route, PairBindings(Dean), Garden, Eligible: true, Salience: 20m),
            ],
            request);

        Assert.True(outcome.ExposureFailures.ContainsKey(0));
        Assert.StartsWith("exposure:", outcome.ExposureFailures[0], StringComparison.Ordinal);
        Assert.Contains(1, outcome.RoutePromotions);
    }

    [Fact]
    public void EvaluateExposureAndRoute_ThreeManInnerCircle_ProjectsAllParticipantsWithoutFalseBystanderBlock()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            WarmMan(Sam, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Kitchen),
        };
        var groupAct = TwoManBareAct("group.takes-two");
        var route = RouteProducer("world.commit.a-private-room", StoryletRelocations.PrivateRoom);
        var encounterId = EncounterId.ForOpening(5, 1);
        var frame = OpenPrivateFrame(encounterId, LivingRoom, EncounterOtherManBand.Multiple);
        var facts = new[]
        {
            HusbandKnownInKitchen(),
            DramaFixtures.MakeFact(
                "open-3p",
                "scene-open",
                5,
                ("encounter", encounterId.Value),
                ("scene", 1m),
                ("participants", $"{Wife};{Dean};{Sam}")),
        };
        var state = StateWith(agents, facts);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            Phase = EncounterPhase.Act,
            ActKind = "brief",
            Frame = frame,
        };
        var request = BuildRequest(
            [groupAct, route],
            agents,
            state,
            DramaFixtures.ExposureRisk(),
            DramaFixtures.PlacementPolicy(),
            scene: scene);
        var groupBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
        };

        var innerCircle = EncounterLegalityEvaluator.InnerCircleAgentIds(request, groupAct, groupBindings);
        Assert.Equal(3, innerCircle.Count);
        Assert.Contains(Wife, innerCircle);
        Assert.Contains(Dean, innerCircle);
        Assert.Contains(Sam, innerCircle);

        var outcome = EncounterLegalityEvaluator.EvaluateExposureAndRoute(
            [
                new ExposureLegalityCandidate(groupAct, groupBindings, LivingRoom, Eligible: true, Salience: 50m),
                new ExposureLegalityCandidate(route, groupBindings, Garden, Eligible: true, Salience: 20m),
            ],
            request);

        Assert.True(outcome.ExposureFailures.ContainsKey(0));
        Assert.Contains(1, outcome.RoutePromotions);
    }

    [Fact]
    public void InnerCircleAgentIds_DisplayFamilyEncounterAct_ClosedScene_UsesTheBoundPair()
    {
        // D-582: act.show.him.* writes both intimacy-step and displayed, so KindOf reads it as Display and
        // ActParticipantsFor returns nothing. With a closed scene the inner circle used to be empty and the
        // exposure reader failed DRAMA-CFG-003; the bound pair must be the inner circle instead.
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Kitchen),
        };
        var act = DisplayAct("act.show.him");
        var state = StateWith(agents, [HusbandKnownInKitchen()]);
        var request = BuildRequest([act], agents, state, DramaFixtures.ExposureRisk(), DramaFixtures.PlacementPolicy());

        var innerCircle = EncounterLegalityEvaluator.InnerCircleAgentIds(request, act, PairBindings(Dean));
        Assert.Equal(2, innerCircle.Count);
        Assert.Contains(Wife, innerCircle);
        Assert.Contains(Dean, innerCircle);

        // The exposure gate now evaluates against the bound pair instead of crashing: the living room's
        // undress limit is none, so the bare act is blocked by name, not by a configuration failure.
        var outcome = EncounterLegalityEvaluator.EvaluateExposureAndRoute(
            [new ExposureLegalityCandidate(act, PairBindings(Dean), LivingRoom, Eligible: true, Salience: 50m)],
            request);
        Assert.True(outcome.ExposureFailures.ContainsKey(0));
        Assert.StartsWith("exposure:", outcome.ExposureFailures[0], StringComparison.Ordinal);
    }

    [Fact]
    public void EvaluateSharedCover_RespectsInnerCircleParticipantCapacity()
    {
        var sharedZoneRoom = new LocationDefinition(
            LivingRoom,
            "Living room",
            null,
            20m,
            [Garden],
            "A sofa with limited capacity.",
            UndressLimit: "none",
            WalkIn: true,
            OwnerRole: "shared",
            EncounterRisk: 5m,
            Vantages:
            [
                new Vantage("v-husband", "Armchair", "chair", "seated", [DramaRoles.Husband], "facing the sofa", "by the hearth"),
            ],
            CoverZones:
            [
                new CoverZone(
                    "z-sofa",
                    "Sofa",
                    "sofa",
                    "waist",
                    "solid",
                    "fixed",
                    ["lap", "lower-body", "seated-act"],
                    "against the far wall",
                    MaxCoveredParticipants: 2,
                    DiscoverRisk: 30m),
            ],
            Sightlines:
            [
                new Sightline("s-h-sofa", "v-husband", "z-sofa", ["z-sofa"], "blocked", "shoulders only"),
            ]);
        var locations = new[] { sharedZoneRoom, GardenLocation() };
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            WarmMan(Sam, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: LivingRoom),
        };
        var oneManLap = DramaFixtures.MakeStorylet(
            "act.touch.clothed",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role(DramaRoles.Wife), DramaFixtures.Role(DramaRoles.Other, order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f'}, channel: 'Public')"]);
        var twoManLap = DramaFixtures.MakeStorylet(
            "group.lap.two-men",
            tags: ["ladder", "agenda:pursue"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
                DramaFixtures.Role("other2", order: 2),
            ],
            effects: ["fact('intimacy-step', {a: wife, b: other, c: other2, code: '1f'}, channel: 'Public')"]);
        twoManLap = twoManLap with
        {
            Payload = twoManLap.Payload with
            {
                GroupParticipants = [DramaRoles.Wife, DramaRoles.Other, "other2"],
            },
        };
        var state = StateWith(agents, []);
        var scene = new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
        {
            ActKind = "facade",
            Phase = EncounterPhase.Act,
        };
        var request = BuildRequest(
            [oneManLap, twoManLap],
            agents,
            state,
            DramaFixtures.ExposureRisk(),
            DramaFixtures.PlacementPolicy(),
            locations: locations,
            scene: scene);

        // With 3 participants in the inner circle, MaxCoveredParticipants = 2 cannot hide all 3.
        var threeWayBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
        };
        var outcome = EncounterLegalityEvaluator.EvaluateSharedCover(
            [
                new ExposureLegalityCandidate(twoManLap, threeWayBindings, LivingRoom, Eligible: true, Salience: 50m),
            ],
            request,
            "facade:no-cover",
            "contact:no-cover");

        Assert.Equal("facade:no-cover", outcome.CoverFailures[0]);
    }

    [Theory]
    [InlineData(EncounterPhase.None, "act.kiss", true)]
    [InlineData(EncounterPhase.Act, "act.kiss", true)]
    [InlineData(EncounterPhase.Act, "wife.socialize", false)]
    [InlineData(EncounterPhase.Finished, "finish.resolve", true)]
    [InlineData(EncounterPhase.Finished, "act.kiss", false)]
    [InlineData(EncounterPhase.Resolved, "finish.return", true)]
    [InlineData(EncounterPhase.Resolved, "act.kiss", false)]
    [InlineData(EncounterPhase.Deferred, "husband.check-in", true)]
    [InlineData(EncounterPhase.Deferred, "om.pursue", false)]
    [InlineData(EncounterPhase.Rebuffed, "husband.check-in", true)]
    [InlineData(EncounterPhase.Rebuffed, "om.pursue", false)]
    [InlineData(EncounterPhase.PostEncounter, "wife.composes", true)]
    [InlineData(EncounterPhase.PostEncounter, "om.pursue", false)]
    public void EvaluateIntentMatch_MatchesPhasePolicyAcrossEncounterPhases(
        EncounterPhase phase,
        string storyletId,
        bool expectedServes)
    {
        var candidate = CandidateForPhase(storyletId);
        var state = new EncounterState(
            phase,
            ActAvailable: true,
            new EncounterIntent("encounter", DramaRoles.Other, "finish", "concealed", 1m, []));

        var verdict = EncounterLegalityEvaluator.EvaluateIntentMatch(candidate, state);

        Assert.True(verdict.Allowed);
        Assert.Null(verdict.FailedCondition);
        Assert.Null(verdict.Unmet);
        Assert.Equal(expectedServes, verdict.IntentMatch);
        Assert.Equal(expectedServes, EncounterPhasePolicy.Serves(candidate, state));
        if (expectedServes)
        {
            Assert.Null(verdict.MatchNote);
        }
        else
        {
            Assert.Contains(phase.ToString(), verdict.MatchNote, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EvaluateCandidate_MissingExposureRiskSettings_FailsDramaCfg002()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Kitchen),
        };
        var act = BareAct("act.bare-skin");
        var state = StateWith(agents, [HusbandKnownInKitchen()]);
        var request = BuildRequest([act], agents, state, exposureRisk: null, placement: DramaFixtures.PlacementPolicy());

        var error = Assert.Throws<DramaConfigurationException>(
            () => EncounterLegalityEvaluator.EvaluateCandidate(request, act, PairBindings(Dean), LivingRoom));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("exposureRisk", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EvaluateExposureAndRoute_MissingPlacementSettingsOnPrivateRoute_FailsDramaCfg002()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife(LivingRoom),
            WarmMan(Dean, LivingRoom),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Kitchen),
        };
        var act = BareAct("act.bare-skin");
        var route = RouteProducer("brief.slip-away", StoryletRelocations.PrivateIfNeeded);
        var state = StateWith(agents, [HusbandKnownInKitchen()]);
        var request = BuildRequest([act, route], agents, state, DramaFixtures.ExposureRisk(), placement: null);

        var error = Assert.Throws<DramaConfigurationException>(
            () => EncounterLegalityEvaluator.EvaluateExposureAndRoute(
                [
                    new ExposureLegalityCandidate(act, PairBindings(Dean), LivingRoom, Eligible: true, Salience: 50m),
                    new ExposureLegalityCandidate(route, PairBindings(Dean), Garden, Eligible: true, Salience: 20m),
                ],
                request));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("placement", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static SelectionRequest BuildRequest(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime> agents,
        DramaState state,
        ExposureRiskSettings? exposureRisk,
        PlacementSettings? placement,
        IReadOnlyList<LocationDefinition>? locations = null,
        SceneSelectionContext? scene = null)
    {
        var places = locations ?? DefaultLocations();
        var view = DramaFixtures.View(state);
        var affair = placement is null
            ? null
            : AffairPlacement.Ambient(agents, null, null, placement: placement);
        return new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 6,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: places,
            Scene: scene,
            Affair: affair,
            Setup: DramaFixtures.ExposureSetup() with { Locations = places, MaxOtherMen = 2 },
            ExposureRisk: exposureRisk,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
    }

    private static IReadOnlyList<LocationDefinition> DefaultLocations() =>
    [
        new LocationDefinition(
            LivingRoom,
            "Living room",
            null,
            20m,
            [Garden, Kitchen],
            "The party room.",
            UndressLimit: "none",
            Facilities: [],
            WalkIn: true,
            OwnerRole: "shared",
            EncounterRisk: 5m),
        GardenLocation(),
        new LocationDefinition(
            Kitchen,
            "Kitchen",
            null,
            15m,
            [LivingRoom],
            "The kitchen.",
            UndressLimit: "none",
            Facilities: [],
            WalkIn: true,
            OwnerRole: "shared",
            EncounterRisk: 5m),
    ];

    private static LocationDefinition GardenLocation() => new(
        Garden,
        "Garden",
        null,
        85m,
        [LivingRoom],
        "The private garden.",
        UndressLimit: "full",
        Facilities: ["lock"],
        WalkIn: false,
        OwnerRole: "none",
        EncounterRisk: 20m);

    private static StoryletEntry BareAct(string id)
    {
        var entry = DramaFixtures.MakeStorylet(
            id,
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role(DramaRoles.Wife), DramaFixtures.Role(DramaRoles.Other, order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a'}, channel: 'Private')"]);
        return entry with
        {
            Payload = entry.Payload with
            {
                ExposureTier = ExposureTier.Bare,
                PublicContact = PublicContact.Open,
            },
        };
    }

    /// <summary>A display-family encounter act: writes intimacy-step AND displayed, so KindOf reads Display.</summary>
    private static StoryletEntry DisplayAct(string id)
    {
        var entry = DramaFixtures.MakeStorylet(
            id,
            tags: ["agenda:pursue", "display-answer"],
            roles: [DramaFixtures.Role(DramaRoles.Wife), DramaFixtures.Role(DramaRoles.Other, order: 1)],
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '2c', scene: world.scene.number}, channel: 'Private')",
                "fact('displayed', {a: other, b: wife, what: 'cock', deniability: 'unmistakable', aim: 'direct'}, channel: 'Private')",
            ]);
        return entry with
        {
            Payload = entry.Payload with
            {
                ExposureTier = ExposureTier.Bare,
                PublicContact = PublicContact.Open,
            },
        };
    }

    private static StoryletEntry TwoManBareAct(string id)
    {
        var entry = DramaFixtures.MakeStorylet(
            id,
            tags: ["ladder", "agenda:pursue"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
                DramaFixtures.Role("other2", order: 2),
            ],
            effects: ["fact('intimacy-step', {a: wife, b: other, c: other2, code: '2a'}, channel: 'Private')"]);
        return entry with
        {
            Payload = entry.Payload with
            {
                ExposureTier = ExposureTier.Bare,
                PublicContact = PublicContact.Open,
                GroupParticipants = [DramaRoles.Wife, DramaRoles.Other, "other2"],
            },
        };
    }

    private static StoryletEntry RouteProducer(string id, string relocation)
        => DramaFixtures.MakeStorylet(
            id,
            tags: [EncounterLegalityEvaluator.RouteTag, StoryletSelector.RelocationTag, "agenda:conceal"],
            roles: [DramaFixtures.Role(DramaRoles.Wife), DramaFixtures.Role(DramaRoles.Other, order: 1)],
            relocation: relocation);

    private static EncounterFrame OpenPrivateFrame(
        EncounterId encounterId,
        string locationId,
        EncounterOtherManBand band)
        => EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: locationId,
            currentLocationId: locationId) with
        {
            EncounterId = encounterId,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Absent,
                EncounterTime.Brief,
                EncounterOrigin.Planned,
                band),
            Disposition = EncounterDisposition.Active,
        };

    private static AgentCandidate CandidateForPhase(string id)
    {
        string[] tags = id switch
        {
            "act.kiss" => ["ladder", "agenda:pursue"],
            "wife.socialize" => ["agenda:socialize"],
            "finish.resolve" => ["content:finish-resolve"],
            "finish.return" => ["content:finish-return"],
            "husband.check-in" => ["agenda:couple-time"],
            "om.pursue" => ["agenda:pursue"],
            "wife.composes" => ["content:return-settle", "agenda:conceal"],
            _ => [],
        };
        var entry = DramaFixtures.MakeStorylet(id, tags: tags);
        return new AgentCandidate(entry, new SortedDictionary<string, string>(StringComparer.Ordinal), 50m, 50m, 100m);
    }

    private static SortedDictionary<string, string> PairBindings(string otherId) => new(StringComparer.Ordinal)
    {
        [DramaRoles.Wife] = Wife,
        [DramaRoles.Other] = otherId,
    };

    private static DramaState StateWith(IReadOnlyList<AgentRuntime> agents, IReadOnlyList<Fact> facts)
        => DramaFixtures.State(
            agents: agents,
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 100m),
                DramaFixtures.Dyad(Wife, Sam, attraction: 100m),
            ],
            facts: facts,
            clockMinute: 110,
            stepIndex: 6);

    private static AgentRuntime WarmWife(string location)
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 85m, location: location);
        wife.Dims["sex.libido"] = 85m;
        wife.Dims["affect.thrill"] = 80m;
        wife.Dims["disposition.exhibitionism"] = 85m;
        wife.Dims["disposition.receptivity"] = 80m;
        wife.Dims["disposition.boundaryFirmness"] = 20m;
        wife.Dims["need.climax"] = 80m;
        return wife;
    }

    private static AgentRuntime WarmMan(string id, string location)
    {
        var man = DramaFixtures.Agent(id, DramaRoles.Other, location: location);
        man.Dims["drive.pursuit"] = 85m;
        man.Dims["disposition.assertiveness"] = 80m;
        man.Dims["disposition.discretion"] = 20m;
        man.Dims["need.attention"] = 80m;
        return man;
    }

    private static Fact HusbandKnownInKitchen()
        => DramaFixtures.MakeFact("seen-husband", "seen", 95, ("observer", Wife), ("target", Husband), ("loc", Kitchen));
}
