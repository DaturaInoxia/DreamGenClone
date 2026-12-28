using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-379 S3 (2026-12-15): STATE-AWARE EXPOSURE. The exposed acts (the undress act and the window-gated ladder) are judged
/// on their own authored exposure requirement against the live place's undress cap (lifted by visible occupancy/cover), the
/// open encounter frame's privacy floor, and the committed wardrobe state. A bare <c>slipped-away</c> fact is never a
/// window; a hidden watcher is not visible occupancy; post-undress contracts never ask for a removed garment.
/// </summary>
public sealed class ExposureStateTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static readonly IReadOnlyList<LocationDefinition> Locations =
    [
        new("living-room", "Living room", null, 20m, ["garden"], "The public room.",
            UndressLimit: "none", Facilities: [], WalkIn: true, Surfaces: ["floor", "seat", "wall"]),
        new("garden", "Garden", null, 80m, ["living-room"], "The secluded garden.",
            UndressLimit: "full", Facilities: ["lock"], WalkIn: false, Surfaces: ["bench", "floor", "tree", "wall"]),
        new("open-garden", "Screened garden", null, 90m, ["living-room"], "A garden screened from the party, letting only partial undress.",
            UndressLimit: "partial", Facilities: ["lock"], WalkIn: false, Surfaces: ["bench", "floor", "tree", "wall"]),
        new("kitchen", "Kitchen", null, 15m, ["living-room"], "The kitchen.",
            UndressLimit: "none", Facilities: [], WalkIn: true, Surfaces: ["counter", "floor", "wall"]),
        new("open-suite", "Open suite", null, 80m, ["garden"], "A full-undress room with an unlocked door.",
            UndressLimit: "full", Facilities: [], WalkIn: true, Surfaces: ["bed", "floor", "seat", "wall"]),
    ];

    [Fact]
    public void Undress_PublicOpenPlace_IsIneligible_EvenWithSlippedAway()
    {
        // The public living room: privacy 20, no undress, a visible husband in the room, and a bare slip-away fact.
        var publicFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")),
        };
        var publicAgents = new List<AgentRuntime>
        {
            WarmWife("living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var living = SelectActs(["act.undress"], Locations, publicAgents, publicFacts, frame: null);
        var livingUndress = living.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.False(livingUndress.Eligible, string.Join(",", livingUndress.Failed));

        // Even a high-privacy but OPEN garden (undress limit partial — no full nudity) cannot host the full undress: the
        // old window's privacy line passes, but the place's own exposure cap rejects it by name, slip fact or not.
        var openAgents = new List<AgentRuntime>
        {
            WarmWife("open-garden"),
            DramaFixtures.Agent(Other, "other", location: "open-garden"),
            DramaFixtures.Agent(Husband, "husband", location: "open-garden"),
        };
        var open = SelectActs(["act.undress"], Locations, openAgents, publicFacts, frame: null);
        var openUndress = open.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.False(openUndress.Eligible, string.Join(",", openUndress.Failed));
        Assert.Contains(ExposurePolicy.FullUndressFailure, openUndress.Failed);
    }

    [Fact]
    public void Undress_WithCompletedPrivateRoute_IsEligible()
    {
        // A Brief frame opened in the public living room, then its private route completed in the garden. The successor
        // frame still records the route; the live pair are in the private destination.
        var opened = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "living-room",
            currentLocationId: "living-room");
        var frame = opened.Routed("garden", routeCompletedAtStep: 9);
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.undress"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: frame);
        var undress = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.True(undress.Eligible, string.Join(",", undress.Failed));
    }

    [Fact]
    public void Undress_PrivatePlaceWithoutRoute_IsEligible()
    {
        // A Private frame whose route has not run: the current place already satisfies the frame's privacy floor and the
        // place's full-undress cap, so no route is needed to make the undress legal.
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "garden",
            currentLocationId: "garden");
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.undress"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: frame);

        Assert.Null(frame.RouteCompletedAtStep);
        var undress = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.True(undress.Eligible, string.Join(",", undress.Failed));
    }

    [Fact]
    public void PostUndress_BareSkin_HasNoRemovedClothingClause()
    {
        var bareSkin = LoadStorylet("act.bare-skin").Payload;
        var her = Wardrobe(Wife, ("dress", GarmentWearState.Removed), ("bra", GarmentWearState.Removed));
        var him = Wardrobe(Other, ("shirt", GarmentWearState.Removed), ("trousers", GarmentWearState.Removed));

        var clause = ContractBuilder.PhysicalClause(bareSkin, bareSkin.Mechanics, her, him);

        Assert.DoesNotContain("top", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("shirt", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pushed up", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("anything off", clause, StringComparison.OrdinalIgnoreCase);
        // The skin contact itself is still the act (it names no garment).
        Assert.Contains("skin to skin from the waist up", clause, StringComparison.Ordinal);

        // Still partly dressed: only the worn garment's clause survives.
        var partly = ContractBuilder.PhysicalClause(
            bareSkin,
            bareSkin.Mechanics,
            her,
            Wardrobe(Other, ("shirt", GarmentWearState.Worn), ("trousers", GarmentWearState.Removed)));
        Assert.DoesNotContain("her top pushed up", partly, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("his shirt open", partly, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UndressMechanics_ReflectCurrentExposureState_NotStoryletDefaults()
    {
        var undress = LoadStorylet("act.undress").Payload;
        var her = Wardrobe(Wife, ("dress", GarmentWearState.Removed), ("underwear", GarmentWearState.Removed));
        var him = Wardrobe(Other, ("shirt", GarmentWearState.Removed), ("belt", GarmentWearState.Removed),
            ("trousers", GarmentWearState.Removed), ("boxers", GarmentWearState.Removed));

        var clause = ContractBuilder.PhysicalClause(undress, undress.Mechanics, her, him);
        Assert.DoesNotContain("buttons", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("belt", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("clothes", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("zip", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("undress her", clause, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("one garment", clause, StringComparison.OrdinalIgnoreCase);

        // The staging is state-aware too: both already undressed declares no further transition; a dressed pair declares
        // every still-worn article on BOTH of them (the exposure is "undressed").
        var stagingBare = ActStaging.Select(undress, ["bench", "floor", "wall"], "full", null, him, her);
        Assert.NotNull(stagingBare);
        Assert.Equal("undressed", stagingBare!.Exposure);
        Assert.Empty(stagingBare.Garments!);

        var dressedHer = Wardrobe(Wife, ("dress", GarmentWearState.Worn), ("underwear", GarmentWearState.Worn));
        var dressedHim = Wardrobe(Other, ("shirt", GarmentWearState.Worn), ("trousers", GarmentWearState.Worn));
        var stagingDressed = ActStaging.Select(undress, ["bench", "floor", "wall"], "full", null, dressedHim, dressedHer);
        Assert.NotNull(stagingDressed);
        Assert.Contains(stagingDressed!.Garments!, a => a.FactType == "garment-removed" && a.Article == "dress");
        Assert.Contains(stagingDressed.Garments!, a => a.FactType == "garment-removed" && a.Article == "shirt");
    }

    [Fact]
    public void Public_RouteOrCoverTransitions_DoNotProduceANakedLadder()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife("living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };

        // A slip-away fact alone is not a window for the exposed ladder.
        var slipOnly = new List<Fact>
        {
            DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")),
        };
        var slipped = SelectActs(["act.undress", "act.manual.him"], Locations, agents, slipOnly, frame: null);
        foreach (var id in new[] { "act.undress", "act.manual.him" })
        {
            var report = slipped.Report.Candidates.Single(candidate => candidate.StoryletId == id);
            Assert.False(report.Eligible, $"{id} must not be eligible from a bare slip fact: {string.Join(",", report.Failed)}");
        }

        // A partial cover in a public place lifts only to bare contact; it can never make the full undress (a naked
        // ladder) legal where the place's own limit is none.
        var coveredFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")),
            DramaFixtures.MakeFact("cover", "cover", 55, ("a", Wife), ("b", Other), ("kind", "table")),
        };
        var covered = SelectActs(["act.undress"], Locations, agents, coveredFacts, frame: null);
        var coveredUndress = covered.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.False(coveredUndress.Eligible, string.Join(",", coveredUndress.Failed));
        Assert.Contains(ExposurePolicy.FullUndressFailure, coveredUndress.Failed);
    }

    [Fact]
    public void WorldBeats_PreserveFrame_WhileExposureFollowsLivePlaceAndWardrobeState()
    {
        // The frame says the encounter opened in the private garden (full undress allowed), but the live pair are in the
        // public living room with a visible husband and a slip-away fact. Exposure follows the LIVE place, not the
        // frame's stored location, while the frame's budget/finish/start-rung fields are untouched.
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "garden",
            currentLocationId: "garden");
        var agents = new List<AgentRuntime>
        {
            WarmWife("living-room"),
            WarmOther("living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")),
        };
        // D-590: an open encounter must never be left with no act available, so the pair carry a live contact act beside
        // the refused one. The assertion below stays about `act.undress` and the frame, not about the dead end.
        var outcome = SelectActs(["act.undress", "act.kiss"], Locations, agents, facts, frame: frame);
        var undress = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.False(undress.Eligible, string.Join(",", undress.Failed));

        // The frame is unchanged (the world beat did not re-resolve it), and the wardrobe state still governs the
        // contract's clothing clauses (post-undress bare-skin carries none).
        Assert.Equal("garden", frame.OpenSceneLocationId);
        Assert.Equal(2, frame.ActBudget);
        Assert.True(frame.FinishAllowed);
        Assert.Equal(StartRungMode.State, frame.StartRungMode);
        var bareSkin = LoadStorylet("act.bare-skin").Payload;
        var postUndress = ContractBuilder.PhysicalClause(
            bareSkin,
            bareSkin.Mechanics,
            Wardrobe(Wife, ("dress", GarmentWearState.Removed)),
            Wardrobe(Other, ("shirt", GarmentWearState.Removed)));
        Assert.DoesNotContain("her top pushed up", postUndress, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("his shirt open", postUndress, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Every2aAnd2dStoryletRow_HasTheCanonicalWindowArm_AndNoBareSlippedAwayGate()
    {
        var ids = new[]
        {
            "act.bare-skin", "act.bare-skin.hesitant", "act.bare-skin.hungry", "act.bare-skin.performative",
            "act.breast", "act.breast.hesitant", "act.breast.hungry", "act.breast.performative",
        };

        foreach (var id in ids)
        {
            var storylet = LoadStorylet(id).Payload;
            Assert.Contains("visible_alone(wife, other)", storylet.Preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("slipped-away", storylet.Preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void PublicLivingRoom_WithVisiblePeople_MakesBareSkinAndBreastIneligible()
    {
        // D-379 correction (session 1e56d413 steps 14-15): act.bare-skin (2a) and act.breast (2d) now carry the canonical
        // window arm. The public living room has undressLimit none, privacy 20 and a visible husband/guests, so the live
        // place/occupancy must refuse both; the legal clothed acts are not banned.
        var agents = new List<AgentRuntime>
        {
            WarmWife("living-room"),
            DramaFixtures.Agent(Other, "other", location: "living-room"),
            DramaFixtures.Agent(Husband, "husband", location: "living-room"),
        };
        var outcome = SelectActs(["act.bare-skin", "act.breast"], Locations, agents, facts: [], frame: null);

        var bareSkin = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        var breast = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.breast");
        Assert.False(bareSkin.Eligible, string.Join(",", bareSkin.Failed));
        Assert.False(breast.Eligible, string.Join(",", breast.Failed));
    }

    [Fact]
    public void PrivatePlace_AdmitsBareSkinAndBreast_AndTheVisibleAloneLiftAdmitsFullUndress()
    {
        // A full private place admits all three: 2a/2d require the bare-contact cap (2), undress requires full (3).
        var privateAgents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var privateActs = SelectActs(
            ["act.bare-skin", "act.breast", "act.undress"],
            Locations,
            privateAgents,
            facts: [HusbandKnownInKitchen()],
            frame: null);
        Assert.True(privateActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible);
        Assert.True(privateActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.breast").Eligible);
        Assert.True(privateActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress").Eligible);

        // A partial place with the pair alone keeps the existing visible-alone lift (D-379): the live cap lifts to full.
        // A visible third party is the hard ceiling instead (tested separately), never a silent partial-cap weakening.
        var partialAgents = new List<AgentRuntime>
        {
            WarmWife("open-garden"),
            DramaFixtures.Agent(Other, "other", location: "open-garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var partialActs = SelectActs(
            ["act.bare-skin", "act.breast", "act.undress"],
            Locations,
            partialAgents,
            facts: [HusbandKnownInKitchen()],
            frame: null);
        Assert.True(partialActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible);
        Assert.True(partialActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.breast").Eligible);
        var undress = partialActs.Report.Candidates.Single(candidate => candidate.StoryletId == "act.undress");
        Assert.True(undress.Eligible, string.Join(",", undress.Failed));
    }

    [Fact]
    public void ConcealedWatcher_DoesNotBreakTheBareSkinAndBreastWindow()
    {
        // D-317: the concealed husband is present at the place but is not visible occupancy. The pair's visible-alone
        // window is intact, so the live cap lifts and 2a/2d stay eligible. The place is a locked private room: the
        // Slice 2 unlocked-walk-in hard ceiling is separate and does not weaken this watcher proof.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("hidden", "concealed", 100, ("agent", Husband), ("cover", "dark")),
        };
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "garden"),
        };
        var outcome = SelectActs(["act.bare-skin", "act.breast"], Locations, agents, facts, frame: null);

        Assert.True(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible,
            string.Join(",", outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Failed));
        Assert.True(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.breast").Eligible,
            string.Join(",", outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.breast").Failed));
    }

    [Fact]
    public void WalkInUnlocked_HardCeilingRefusesBareEvenInAFullRoom()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife("open-suite"),
            DramaFixtures.Agent(Other, "other", location: "open-suite"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: null);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.False(bare.Eligible, string.Join(",", bare.Failed));
        Assert.Contains(ExposurePolicy.HardCeilingFailure, bare.Failed);
    }

    [Fact]
    public void HighTraffic_BecomesANoOp_WhenTheAuthoredCapIsThree()
    {
        // D-402 (operator 2026-12-16): high traffic in the party environment is not a global hard ceiling. The authored
        // highTrafficCap is 3 (no ceiling) and nearbyPeopleCap is 3; the garden can host a bare act when the place/actor
        // caps fit. The old hardcoded 0 is gone.
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: null,
            setup: DramaFixtures.Setup(),
            clockMinute: 60);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.True(bare.Eligible, string.Join(",", bare.Failed));
    }

    [Fact]
    public void HighTraffic_StillRefuses_WhenTheAuthoredCapIsZero()
    {
        // The gate must read the authored HardCeilings, not a code constant: the same high-traffic context refuses
        // when the configured cap is 0.
        var risk = DramaFixtures.ExposureRisk();
        risk = risk with { HardCeilings = risk.HardCeilings with { HighTrafficCap = 0, NearbyPeopleCap = 0 } };
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: null,
            setup: DramaFixtures.Setup(),
            clockMinute: 60,
            risk: risk);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.False(bare.Eligible, string.Join(",", bare.Failed));
        Assert.Contains(ExposurePolicy.HardCeilingFailure, bare.Failed);
    }

    [Theory]
    [InlineData(60, false)]
    [InlineData(110, true)]
    public void ExposurePolicy_UsesTheScenarioEnvironmentAtTheCommittedClock(int clockMinute, bool eligible)
    {
        var risk = DramaFixtures.ExposureRisk();
        risk = risk with { HardCeilings = risk.HardCeilings with { HighTrafficCap = 0 } };
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var outcome = SelectActs(
            ["act.bare-skin"], Locations, agents, [HusbandKnownInKitchen()], frame: null,
            setup: DramaFixtures.ExposureSetup(), clockMinute: clockMinute, risk: risk);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.Equal(eligible, bare.Eligible);
        if (!eligible)
            Assert.Contains(ExposurePolicy.HardCeilingFailure, bare.Failed);
    }

    [Fact]
    public void ExposurePolicy_MissingScenarioEnvironment_FailsExplicitly()
    {
        var state = DramaFixtures.State(
            agents:
            [
                WarmWife("garden"),
                DramaFixtures.Agent(Other, "other", location: "garden"),
                DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
            ],
            facts: [HusbandKnownInKitchen()], clockMinute: 60, stepIndex: 6);
        var setup = DramaFixtures.ExposureSetup() with { Environments = [] };

        var error = Assert.Throws<DramaConfigurationException>(() => ExposurePolicy.Evaluate(
            DramaFixtures.View(state), setup, Locations.Single(location => location.Id == "garden"),
            "garden", LoadStorylet("act.bare-skin"), DramaFixtures.ExposureRisk(),
            Wife, Other, Husband, new HashSet<string>([Wife, Other], StringComparer.Ordinal), openKnowledge: false));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("environment", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CoveredContact_UnderAPairCover_WithAVisibleGuest_IsNotHardCapped()
    {
        // D-385 requirement 10 / D-402: publicContact=covered with an actual pair cover (the D-242 facade model) is
        // not public-contact exposure. The visible guest and the high-traffic party do not hard-cap it; the place and
        // actor caps still decide. Without the pair cover the public ceiling remains (the visible-bystander test).
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent("host", "host", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("cover", "cover", 55, ("a", Wife), ("b", Other), ("kind", "table")),
            HusbandKnownInKitchen(),
        };
        var outcome = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts,
            frame: null,
            setup: DramaFixtures.Setup(),
            clockMinute: 60);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.True(bare.Eligible, string.Join(",", bare.Failed));
    }

    [Fact]
    public void VisibleBystander_HardCeilingRefusesBareInAFullRoom()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "garden"),
        };
        var outcome = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [],
            frame: null);

        var bare = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.False(bare.Eligible, string.Join(",", bare.Failed));
        Assert.Contains(ExposurePolicy.HardCeilingFailure, bare.Failed);
    }

    [Fact]
    public void HighTrafficAndQuiet_BothAdmitBare_WhenTheAuthoredCapIsThree()
    {
        // With the corrected authored cap, the environment's high traffic is a risk input, not a hard 0 ceiling; the
        // garden's place/actor gate decides. A quiet hour and a high-traffic hour can both admit the bare act here.
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var eight = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: null,
            clockMinute: 60);
        var three = SelectActs(
            ["act.bare-skin"],
            Locations,
            agents,
            facts: [HusbandKnownInKitchen()],
            frame: null,
            clockMinute: 180);

        Assert.True(eight.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible);
        Assert.True(three.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible);
    }

    // ── the fixtures ────────────────────────────────────────────────────────────────────────────────────────────────

    private static SelectionOutcome SelectActs(
        IReadOnlyList<string> actIds,
        IReadOnlyList<LocationDefinition> locations,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<Fact> facts,
        EncounterFrame? frame,
        ScenarioSetup? setup = null,
        int clockMinute = 110,
        ExposureRiskSettings? risk = null)
    {
        var candidates = actIds.Select(LoadStorylet).ToList();
        var committedFacts = facts.ToList();
        // D-554: the pre-first-encounter pacing precondition on the ladder acts is satisfied in these exposure fixtures
        // (a landed flirt and a landed desire-spoken beat); these tests exercise the exposure window, not the pacing.
        committedFacts.Add(DramaFixtures.MakeFact("pacing-courted", "courted", 3, ("a", Other), ("b", Wife)));
        committedFacts.Add(DramaFixtures.MakeFact("pacing-desire", "desire-spoken", 3, ("a", Wife), ("b", Other)));
        if (frame is not null)
        {
            var encounterId = frame.EncounterId ?? EncounterId.ForOpening(5, 1);
            var axes = frame.SituationKind == ActSituationKind.Private
                ? new EncounterAxes(EncounterSetting.Private, EncounterExposure.None, EncounterHusbandRole.KnownWatcher,
                    EncounterTime.Some, EncounterOrigin.Planned, EncounterOtherManBand.One)
                : new EncounterAxes(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.Absent,
                    EncounterTime.Brief, EncounterOrigin.Planned, EncounterOtherManBand.One);
            frame = frame with
            {
                EncounterId = encounterId,
                MaterialChangeSeq = 0,
                Axes = axes,
                Disposition = EncounterDisposition.Active,
            };
            committedFacts.Add(DramaFixtures.MakeFact(
                "open-exposure-test",
                "scene-open",
                5,
                ("encounter", encounterId.Value),
                ("scene", 1m),
                ("participants", Wife + ";" + Other)));
        }

        var state = DramaFixtures.State(agents: agents.ToList(), facts: committedFacts, clockMinute: clockMinute, stepIndex: 6);
        var privacy = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var location in locations)
        {
            privacy[location.Id] = location.Privacy;
        }

        var view = DramaFixtures.View(state, locationPrivacy: privacy);
        var scene = frame is null
            ? null
            : new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = 1,
                LadderDepth = 0,
                ActKind = frame.SituationKind.ToString().ToLowerInvariant(),
                ActBudget = frame.ActBudget,
                ActFinishAllowed = frame.FinishAllowed,
                ActsLanded = 0,
                Frame = frame,
                StartRung = frame.StartRungMode,
            };
        var scenario = setup ?? DramaFixtures.ExposureSetup();
        if (frame is not null && scenario.MaxOtherMen is null)
        {
            scenario = scenario with { MaxOtherMen = 2 };
        }

        return StoryletSelector.TrySelect(new SelectionRequest(
            candidates,
            agents,
            IntentionCalculator.Compute(agents, candidates, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            6,
            42UL,
            0,
            0,
            locations,
            Scene: scene,
            Setup: scenario,
            ExposureRisk: risk ?? DramaFixtures.ExposureRisk(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }

    /// <summary>
    /// D-463 (2026-12-18, session 707bef99 step 6): the garden bench is under the authored wisteria pergola. With no
    /// chosen cover fact, the room graph is the pair's real cover; the path still sees the bench, so the state says
    /// Partly and never overclaims Hidden.
    /// </summary>
    [Fact]
    public void GardenBench_ReadsThePergolaRoomCover_WhenThePairHaveNoChosenCover()
    {
        var garden = Locations.Single(location => location.Id == "garden") with
        {
            CoverZones =
            [
                new CoverZone(
                    "garden.pergola",
                    "the wisteria pergola",
                    "pergola",
                    "full",
                    "translucent",
                    "fixed",
                    ["whole-body", "faces"],
                    "over the stone bench",
                    "The wisteria hangs to head height; from the house door the bench is a dark shape."),
            ],
            Vantages =
            [
                new Vantage("garden.bench", "the stone bench under the pergola", "bench", "seated", ["wife", "other"], "the fountain", "the west end"),
                new Vantage("garden.house-door", "the garden door", "door", "standing", [], "the garden and the bench", "the east end"),
                new Vantage("garden.path", "the flagstone path", "standing", "standing", ["guests"], "the bench and the pergola", "the middle"),
            ],
            Sightlines =
            [
                new Sightline("garden.house-door->bench", "garden.house-door", "garden.bench", ["garden.pergola"], "partial", "the bench as a shape; the heads a dark mass", "the vines hang between"),
                new Sightline("garden.path->bench", "garden.path", "garden.bench", [], "clear", "the whole of anyone on the bench", "the open mouth"),
            ],
        };
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var state = DramaFixtures.State(agents: agents, facts: [], clockMinute: 110, stepIndex: 6);
        var view = DramaFixtures.View(state);

        var read = ExposureContextReader.Read(
            view,
            DramaFixtures.ExposureSetup(),
            garden,
            "garden",
            Wife,
            Other,
            new HashSet<string>([Wife, Other], StringComparer.Ordinal));

        Assert.True(read.RoomCover);
        Assert.Equal("pergola", read.CoverKind);
        Assert.False(read.PairConcealed);
        Assert.Equal(CoverLift.Partial, FrameBands.LiftOf(read.CoverKind));
        Assert.Equal(ConcealmentBand.Partly, FrameBands.BandOf(FrameBands.LiftOf(read.CoverKind)));
    }

    [Fact]
    public void MissingPlaceAffordance_FailsDramaConfig002()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var state = DramaFixtures.State(agents: agents, facts: [HusbandKnownInKitchen()], clockMinute: 110, stepIndex: 6);
        var view = DramaFixtures.View(state);
        var place = Locations.Single(location => location.Id == "garden") with { WalkIn = null };

        var error = Assert.Throws<DramaConfigurationException>(() =>
            ExposureContextReader.Read(
                view,
                DramaFixtures.ExposureSetup(),
                place,
                "garden",
                Wife,
                Other,
                new HashSet<string>([Wife, Other], StringComparer.Ordinal)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    [Fact]
    public void MissingExposureRisk_FailsDramaConfig002()
    {
        var agents = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "kitchen"),
        };
        var state = DramaFixtures.State(agents: agents, facts: [HusbandKnownInKitchen()], clockMinute: 110, stepIndex: 6);
        var view = DramaFixtures.View(state);
        var place = Locations.Single(location => location.Id == "garden");

        var error = Assert.Throws<DramaConfigurationException>(() =>
            ExposurePolicy.Evaluate(
                view,
                DramaFixtures.ExposureSetup(),
                place,
                "garden",
                LoadStorylet("act.undress"),
                null!,
                Wife,
                Other,
                Husband,
                new HashSet<string>([Wife, Other], StringComparer.Ordinal),
                openKnowledge: false));

        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    [Fact]
    public void ExposureInnerCircle_ExcludesEncounterMembersButRetainsVisibleOutsiders()
    {
        var garden = Locations.Single(location => location.Id == "garden");
        var innerCircle = new HashSet<string>([Wife, Other, Husband], StringComparer.Ordinal);
        var members = new List<AgentRuntime>
        {
            WarmWife("garden"),
            DramaFixtures.Agent(Other, "other", location: "garden"),
            DramaFixtures.Agent(Husband, "husband", location: "garden"),
        };
        var memberView = DramaFixtures.View(DramaFixtures.State(agents: members, facts: []));

        var withoutOutsider = ExposureContextReader.Read(
            memberView,
            DramaFixtures.ExposureSetup(),
            garden,
            "garden",
            Wife,
            Other,
            innerCircle);
        Assert.False(withoutOutsider.VisibleBystander);

        members.Add(DramaFixtures.Agent("sam", "other2", location: "garden"));
        var outsiderView = DramaFixtures.View(DramaFixtures.State(agents: members, facts: []));
        var withOutsider = ExposureContextReader.Read(
            outsiderView,
            DramaFixtures.ExposureSetup(),
            garden,
            "garden",
            Wife,
            Other,
            innerCircle);
        Assert.True(withOutsider.VisibleBystander);
    }

    private static Fact HusbandKnownInKitchen()
        => DramaFixtures.MakeFact("seen", "seen", 3, ("observer", Wife), ("target", Husband), ("loc", "kitchen"));

    private static AgentRuntime WarmWife(string location)
    {
        var wife = DramaFixtures.Agent(Wife, "wife", arousal: 80m, location: location);
        wife.Dims["disposition.exhibitionism"] = 80m;
        wife.Dims["sex.libido"] = 80m;
        wife.Dims["affect.thrill"] = 70m;
        wife.Dims["disposition.receptivity"] = 70m;
        wife.Dims["disposition.boundaryFirmness"] = 30m;
        wife.Dims["need.climax"] = 50m;
        return wife;
    }

    /// <summary>
    /// D-590: the other man of an encounter whose beat must stay playable. A plain default-dims other man yields a
    /// <c>compromise</c> verdict at the contact band, which withholds the act and leaves the open encounter with no act
    /// available - the dead-end guard then fires on a fixture that was never about the dead end.
    /// </summary>
    private static AgentRuntime WarmOther(string location)
    {
        var other = DramaFixtures.Agent(Other, "other", arousal: 80m, location: location);
        other.Dims["sex.libido"] = 80m;
        other.Dims["affect.confidence"] = 80m;
        other.Dims["disposition.assertiveness"] = 70m;
        return other;
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static CharacterWardrobe Wardrobe(string agent, params (string Article, GarmentWearState State)[] articles)
        => new(
            agent,
            articles.Select(article => new WornGarment(
                agent,
                article.Article,
                article.Article,
                AssetId: null,
                article.State,
                Detail: null,
                SinceStep: 0,
                EvidenceSpan: null)).ToList());
}
