using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class EncounterBudgetAccountantTests
{
    public static TheoryData<object, int> ValidStepCostCases => new()
    {
        { 1m, 1 },
        { 2m, 2 },
        { 3.0m, 3 },
        { 2, 2 },
    };

    public static TheoryData<object?, string> InvalidStepCostCases => new()
    {
        { null, "(null)" },
        { 0m, "0" },
        { -2m, "-2" },
        { 1.5m, "1.5" },
        { 0.5m, "0.5" },
        { (decimal)int.MaxValue + 1m, ((decimal)int.MaxValue + 1m).ToString(System.Globalization.CultureInfo.InvariantCulture) },
        { 0, "0" },
        { -1, "-1" },
        { "2", "2" },
        { 2.0d, "2" },
        { true, "True" },
    };

    [Fact]
    public void CostOf_NullStorylet_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => EncounterBudgetAccountant.CostOf((Storylet)null!));
        Assert.Throws<ArgumentNullException>(() => EncounterBudgetAccountant.CostOf((StoryletEntry)null!));
    }

    [Fact]
    public void CostOf_LegacyStoryletWithoutParticipantSpec_ReturnsOne()
    {
        var entry = DramaFixtures.MakeStorylet("act.legacy.kiss");

        Assert.Null(entry.Payload.ParticipantSpec);
        Assert.Equal(1, EncounterBudgetAccountant.CostOf(entry.Payload));
        Assert.Equal(1, EncounterBudgetAccountant.CostOf(entry));
    }

    [Fact]
    public void CostOf_ParticipantSpecWithValidPositiveBudgetCost_ReturnsAuthoredCost()
    {
        var entry = WeightedStorylet("act.group.shared", budgetCost: 2);

        Assert.Equal(2, EncounterBudgetAccountant.CostOf(entry.Payload));
        Assert.Equal(2, EncounterBudgetAccountant.CostOf(entry));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void CostOf_ParticipantSpecWithMissingOrNonPositiveBudgetCost_ThrowsCfg002NamingStoryletId(int? budgetCost)
    {
        var entry = WeightedStorylet("act.group.invalid", budgetCost);

        var entryError = Assert.Throws<DramaConfigurationException>(() => EncounterBudgetAccountant.CostOf(entry));
        Assert.Equal("DRAMA-CFG-002", entryError.Code);
        Assert.Contains("act.group.invalid", entryError.Message, StringComparison.Ordinal);

        var payloadWithIdError = Assert.Throws<DramaConfigurationException>(
            () => EncounterBudgetAccountant.CostOf(entry.Payload, "act.group.invalid"));
        Assert.Equal("DRAMA-CFG-002", payloadWithIdError.Code);
        Assert.Contains("act.group.invalid", payloadWithIdError.Message, StringComparison.Ordinal);

        var payloadError = Assert.Throws<DramaConfigurationException>(
            () => EncounterBudgetAccountant.CostOf(entry.Payload));
        Assert.Equal("DRAMA-CFG-002", payloadError.Code);
    }

    [Fact]
    public void StepCost_AbsentBudgetCostArg_ReturnsOne()
    {
        var fact = IntimacyStep("hist-act", step: 5, scene: 1, EncounterId.ForOpening(5, 1));

        Assert.Equal(1, EncounterBudgetAccountant.StepCost(fact));
    }

    [Theory]
    [MemberData(nameof(ValidStepCostCases))]
    public void StepCost_ValidPositiveWholeNumber_ReturnsCost(object rawCost, int expected)
    {
        var fact = IntimacyStep("act-valid", step: 5, scene: 1, EncounterId.ForOpening(5, 1), rawCost);

        Assert.Equal(expected, EncounterBudgetAccountant.StepCost(fact));
    }

    [Theory]
    [MemberData(nameof(InvalidStepCostCases))]
    public void StepCost_InvalidBudgetCost_ThrowsCfg003NamingFactIdAndRawValue(object? rawCost, string expectedText)
    {
        var fact = IntimacyStep("act-bad-cost", step: 5, scene: 1, EncounterId.ForOpening(5, 1), rawCost, includeNullCost: true);

        var error = Assert.Throws<DramaConfigurationException>(() => EncounterBudgetAccountant.StepCost(fact));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("act-bad-cost", error.Message, StringComparison.Ordinal);
        Assert.Contains(expectedText, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ActsLanded_SumsWeightedCostsAcrossFrameRevisions_AndIgnoresNonActAndFalseFacts()
    {
        var firstId = EncounterId.ForOpening(5, 1);
        var secondId = EncounterId.ForOpening(10, 2);
        var facts = new List<Fact>
        {
            FrameFact("frame-r0", firstId, scene: 1, revision: 0, actBudget: 3, step: 5),
            IntimacyStep("act-step5", step: 5, scene: 1, firstId, 1m),
            MakeFact("world-step6", "world-event", step: 6, ("scene", 1m), (EncounterFrame.Args.Encounter, firstId.Value)),
            MakeFact("join-step7", ActiveEncounterRegistry.JoinedFactType, step: 7,
                ("agent", "other2"), ("by", "wife"), ("path", "invitation"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, firstId.Value)),
            FrameFact("frame-r1", firstId, scene: 1, revision: 1, actBudget: 4, step: 7),
            IntimacyStep("act-step8", step: 8, scene: 1, firstId, 2m),
            IntimacyStep("act-retracted", step: 9, scene: 1, firstId, 3m) with { Truth = false },
            FrameFact("frame-second", secondId, scene: 2, revision: 0, actBudget: 5, step: 10),
            IntimacyStep("act-second", step: 10, scene: 2, secondId, 4m),
        };

        Assert.Equal(3, EncounterBudgetAccountant.ActsLanded(facts, firstId));
        Assert.Equal(3, EncounterBudgetAccountant.ActsLanded(facts, sceneNumber: 1));
        Assert.Equal(4, EncounterBudgetAccountant.ActsLanded(facts, secondId));
        Assert.Equal(4, EncounterBudgetAccountant.ActsLanded(facts, sceneNumber: 2));
        Assert.Equal(0, EncounterBudgetAccountant.ActsLanded(facts, sceneNumber: 0));
    }

    [Fact]
    public void ActsLanded_TwoFactsOnSameStepWithSameCost_CountOnceWithoutParticipantMultiplication()
    {
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            IntimacyStep("act-man1", step: 6, scene: 1, id, 2m, partner: "other"),
            IntimacyStep("act-man2", step: 6, scene: 1, id, 2m, partner: "other2"),
        };

        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(facts, id));
        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(facts, sceneNumber: 1));
    }

    [Fact]
    public void ActsLanded_ConflictingCostsOnSameStep_ThrowsCfg003()
    {
        var id = EncounterId.ForOpening(5, 1);
        var facts = new List<Fact>
        {
            IntimacyStep("act-cost-1", step: 6, scene: 1, id, 1m, partner: "other"),
            IntimacyStep("act-cost-2", step: 6, scene: 1, id, 2m, partner: "other2"),
        };

        var byIdError = Assert.Throws<DramaConfigurationException>(
            () => EncounterBudgetAccountant.ActsLanded(facts, id));
        Assert.Equal("DRAMA-CFG-003", byIdError.Code);
        Assert.Contains("act-cost-2", byIdError.Message, StringComparison.Ordinal);

        var bySceneError = Assert.Throws<DramaConfigurationException>(
            () => EncounterBudgetAccountant.ActsLanded(facts, sceneNumber: 1));
        Assert.Equal("DRAMA-CFG-003", bySceneError.Code);
        Assert.Contains("act-cost-2", bySceneError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RemainingAndIsExhausted_HandleExpansionAndShrinkage()
    {
        // Expansion 3 -> 4 with 3 landed acts restores 1 unit of remaining budget.
        Assert.Equal(0, EncounterBudgetAccountant.Remaining(actBudget: 3, actsLanded: 3));
        Assert.True(EncounterBudgetAccountant.IsExhausted(actBudget: 3, actsLanded: 3));
        Assert.Equal(1, EncounterBudgetAccountant.Remaining(actBudget: 4, actsLanded: 3));
        Assert.False(EncounterBudgetAccountant.IsExhausted(actBudget: 4, actsLanded: 3));

        // Shrinkage 4 -> 2 with 3 landed acts clamps remaining to 0 and immediately marks exhausted.
        Assert.Equal(0, EncounterBudgetAccountant.Remaining(actBudget: 2, actsLanded: 3));
        Assert.True(EncounterBudgetAccountant.IsExhausted(actBudget: 2, actsLanded: 3));

        // Zero budget (e.g. RouteOrBlock) is immediately exhausted.
        Assert.Equal(0, EncounterBudgetAccountant.Remaining(actBudget: 0, actsLanded: 0));
        Assert.True(EncounterBudgetAccountant.IsExhausted(actBudget: 0, actsLanded: 0));
    }

    [Fact]
    public void SceneBoundaryApply_StampsStoryletBudgetCost_AndMatchesRegistryAndPairState()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["wife"] = "room",
            ["other"] = "room",
        };
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "wife",
            [DramaRoles.Other] = "other",
        };
        var id = EncounterId.ForOpening(5, 1);
        var openingFrame = Frame(id, scene: 1, revision: 0, actBudget: 4);
        var heavyStorylet = WeightedStorylet("act.heavy.two", budgetCost: 2);
        var normalStorylet = WeightedStorylet("act.normal.one", budgetCost: 1);
        var factSeq = 0;

        var step5 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: [],
            StepFacts: [MakeFact("open-act", SceneBoundary.RouteOpenerFactType, 5, ("a", "wife"), ("b", "other"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 300,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            PendingFrame: openingFrame,
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: heavyStorylet));

        // D-589: step 5 is the ROUTE beat that opens the encounter; it carries no act budget cost. The heavy act lands
        // on the next beat, inside the encounter.
        var stampedStep5 = Assert.Single(step5.StepFacts);
        Assert.Equal(SceneBoundary.RouteOpenerFactType, stampedStep5.FactTypeId);
        Assert.False(stampedStep5.Args.ContainsKey(EncounterBudgetAccountant.BudgetCostArg));

        var afterStep5 = step5.StepFacts.Concat(step5.NewFacts).ToList();
        var step6 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: afterStep5,
            StepFacts: [MakeFact("next-act", SceneBoundary.IntimacyStepFactType, 6, ("a", "wife"), ("b", "other"), ("code", "2a"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 310,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: normalStorylet));

        var stampedStep6 = Assert.Single(step6.StepFacts);
        // The heavy storylet's cost is 2 and the normal one's is 1; step 6 carries the normal act.
        Assert.Equal(1m, stampedStep6.Args[EncounterBudgetAccountant.BudgetCostArg]);

        var committed = afterStep5.Concat(step6.StepFacts).Concat(step6.NewFacts).ToList();
        var pairState = SceneBoundary.PairState(committed, "wife", "other", headStepIndex: 6);
        var active = Assert.Single(ActiveEncounterRegistry.Build(
            committed,
            agents,
            headStepIndex: 6,
            maxOtherMen: 2,
            new Dictionary<string, EncounterHusbandRole>(StringComparer.Ordinal)
            {
                [id.Value] = EncounterHusbandRole.Absent,
            }));

        // D-589: the route beat is not an act, so the acts landed are the two intimacy-steps (steps 6 and 7's is the
        // invalid one, not committed). Step 5 opened the encounter; step 6 landed the heavy act.
        Assert.Equal(1, EncounterBudgetAccountant.ActsLanded(committed, id));
        Assert.Equal(1, pairState.ActBeatsInScene);
        Assert.Equal(1, active.ActsLanded);

        var brokenStorylet = WeightedStorylet("act.broken.cost", budgetCost: 0);
        var invalidError = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: committed,
            StepFacts: [MakeFact("bad-act", SceneBoundary.IntimacyStepFactType, 7, ("a", "wife"), ("b", "other"), ("code", "3a"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 7,
            ClockMinute: 320,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: brokenStorylet)));

        Assert.Equal("DRAMA-CFG-002", invalidError.Code);
        Assert.Contains("act.broken.cost", invalidError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ActsLanded_IgnoresProseProvenanceIntimacySteps_SameStepAndNonActBeats()
    {
        var id = EncounterId.ForOpening(5, 1);
        var openFact = MakeFact("open-5", SceneBoundary.OpenFactType, 5,
            ("a", "wife"), ("b", "other"), ("scene", 1m));
        var legacyEngineStep5 = MakeFact("legacy-engine-5", SceneBoundary.IntimacyStepFactType, 5,
            ("a", "wife"), ("b", "other"), ("code", "1c"), ("scene", 1m),
            (EncounterBudgetAccountant.BudgetCostArg, 2m));
        var legacyProseStep5 = MakeFact("legacy-prose-5", SceneBoundary.IntimacyStepFactType, 5,
            ("a", "wife"), ("b", "other"), ("code", "1d"), ("scene", 1m)) with { Provenance = FactProvenance.Prose };
        var legacyProseNonActStep6 = MakeFact("legacy-prose-6", SceneBoundary.IntimacyStepFactType, 6,
            ("a", "wife"), ("b", "other"), ("code", "2a"), ("scene", 1m)) with { Provenance = FactProvenance.Prose };

        var v2Facts = new List<Fact>
        {
            IntimacyStep("engine-5", step: 5, scene: 1, id, 2m),
            IntimacyStep("prose-5", step: 5, scene: 1, id) with { Provenance = FactProvenance.Prose },
            IntimacyStep("prose-6", step: 6, scene: 1, id) with { Provenance = FactProvenance.Prose },
        };

        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(v2Facts, id));
        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(v2Facts, sceneNumber: 1));
        Assert.Equal(2, SceneBoundary.LegacyPairState(
            [openFact, legacyEngineStep5, legacyProseStep5, legacyProseNonActStep6],
            "wife", "other", headStepIndex: 6).ActBeatsInScene);

        var proseOnlyFacts = new List<Fact>
        {
            IntimacyStep("prose-only", step: 7, scene: 1, id) with { Provenance = FactProvenance.Prose },
        };
        Assert.Equal(0, EncounterBudgetAccountant.ActsLanded(proseOnlyFacts, id));
        Assert.Equal(0, EncounterBudgetAccountant.ActsLanded(proseOnlyFacts, sceneNumber: 1));
        Assert.Equal(0, SceneBoundary.LegacyPairState(
            [openFact, legacyProseNonActStep6],
            "wife", "other", headStepIndex: 6).ActBeatsInScene);
    }

    [Fact]
    public void SceneBoundaryApply_LeavesLegacyStoryletBudgetCostUnstamped_AndStampsParticipantSpecCost()
    {
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room"),
            ["other"] = DramaFixtures.Agent("other", DramaRoles.Other, location: "room"),
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["wife"] = "room",
            ["other"] = "room",
        };
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "wife",
            [DramaRoles.Other] = "other",
        };
        var id = EncounterId.ForOpening(5, 1);
        var openingFrame = Frame(id, scene: 1, revision: 0, actBudget: 4);
        var legacyStorylet = DramaFixtures.MakeStorylet("act.legacy.unstamped");
        var weightedStorylet = WeightedStorylet("act.weighted.two", budgetCost: 2);
        var factSeq = 0;

        Assert.Null(legacyStorylet.Payload.ParticipantSpec);

        var step5 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: [],
            // D-589: the route beat opens the encounter; the act lands inside it.
            StepFacts: [MakeFact("legacy-open", SceneBoundary.RouteOpenerFactType, 5, ("a", "wife"), ("b", "other"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 300,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            PendingFrame: openingFrame,
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: legacyStorylet));

        // D-589: step 5 is the ROUTE beat that opens the encounter - not an act, so it carries no budget cost and
        // lands no act. The legacy act lands on the next beat inside the encounter.
        var stampedLegacy = Assert.Single(step5.StepFacts);
        Assert.Equal(SceneBoundary.RouteOpenerFactType, stampedLegacy.FactTypeId);
        Assert.False(stampedLegacy.Args.ContainsKey(EncounterBudgetAccountant.BudgetCostArg));

        var afterStep5 = step5.StepFacts.Concat(step5.NewFacts).ToList();
        Assert.Equal(0, EncounterBudgetAccountant.ActsLanded(afterStep5, id));

        var step6 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: afterStep5,
            StepFacts: [MakeFact("weighted-act", SceneBoundary.IntimacyStepFactType, 6, ("a", "wife"), ("b", "other"), ("code", "3a"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 310,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: weightedStorylet));

        var stampedWeighted = Assert.Single(step6.StepFacts);
        Assert.Equal(2m, stampedWeighted.Args[EncounterBudgetAccountant.BudgetCostArg]);
        Assert.Equal(2, EncounterBudgetAccountant.StepCost(stampedWeighted));

        var committed = afterStep5.Concat(step6.StepFacts).Concat(step6.NewFacts).ToList();
        // D-589: the acts landed are the legacy one and the weighted one; the route beat is not an act.
        Assert.Equal(2, EncounterBudgetAccountant.ActsLanded(committed, id));
    }

    [Fact]
    public void DramaStepPlannerSceneBudget_BudgetCostTwoStoryletExhaustsBudgetTwoAfterOneBeat()
    {
        var wife = DramaFixtures.Agent("wife", DramaRoles.Wife, location: "room");
        var other = DramaFixtures.Agent("other", DramaRoles.Other, location: "room");
        var agents = new Dictionary<string, AgentRuntime>(StringComparer.Ordinal)
        {
            ["wife"] = wife,
            ["other"] = other,
        };
        var locations = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["wife"] = "room",
            ["other"] = "room",
        };
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "wife",
            [DramaRoles.Other] = "other",
        };
        var id = EncounterId.ForOpening(5, 1);
        var openingFrame = Frame(id, scene: 1, revision: 0, actBudget: 2);
        var heavyStorylet = WeightedStorylet("act.heavy.two", budgetCost: 2);
        var factSeq = 0;

        var step5 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: [],
            // D-589: the route beat opens the encounter; the heavy act lands inside it.
            StepFacts: [MakeFact("heavy-open", SceneBoundary.RouteOpenerFactType, 5, ("a", "wife"), ("b", "other"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 5,
            ClockMinute: 300,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            PendingFrame: openingFrame,
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: heavyStorylet));

        // D-589: step 5 is the route beat that opens the encounter; the heavy act lands on the next beat inside it.
        var step6 = SceneBoundary.Apply(new SceneBoundaryRequest(
            StateFacts: step5.StepFacts.Concat(step5.NewFacts).ToList(),
            StepFacts: [MakeFact("heavy-act", SceneBoundary.IntimacyStepFactType, 6, ("a", "wife"), ("b", "other"), ("code", "1c"))],
            Locations: locations,
            Moves: [],
            RoleBindings: bindings,
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 6,
            ClockMinute: 310,
            NextFactId: () => $"b-{++factSeq}",
            SceneLocationId: "room",
            EncounterId: id,
            AgentRuntimes: agents,
            MaxOtherMen: 2,
            Storylet: heavyStorylet));

        var committed = step5.StepFacts.Concat(step5.NewFacts).Concat(step6.StepFacts).Concat(step6.NewFacts).ToList();
        var state = DramaFixtures.State(agents: [wife, other], facts: committed, stepIndex: 6);
        var room = new LocationDefinition(
            "room", "Room", "room", 85m, [], "A quiet room.",
            Surfaces: ["bed"], UndressLimit: "full", Facilities: [], Sound: "muffled", WalkIn: false, Opportunity: "some");
        var setup = DramaFixtures.Setup() with { Locations = [room], MaxOtherMen = 2 };
        var situations = ActSituationTable.From(
            DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal));
        var scene = SceneSelectionContext.For(state.Facts, [wife, other], stepIndex: 7, DramaFixtures.PostEncounterPolicy());

        var budgeted = DramaStepPlanner.SceneBudget(scene, state, setup, situations);

        Assert.NotNull(budgeted);
        Assert.Equal(2, budgeted!.ActBudget);
        Assert.Equal(2, budgeted.ActsLanded);
        Assert.True(budgeted.FinishPending);
    }

    private static StoryletEntry WeightedStorylet(string id, int? budgetCost)
    {
        var baseEntry = DramaFixtures.MakeStorylet(id);
        var spec = new StoryletParticipantSpec(
            new StoryletOtherMenSpec(
                ParticipantBindingMode.Exact,
                Min: 1,
                Max: 1,
                ParticipantPoolScope.CurrentEncounterOnly,
                SymmetricSlots: false,
                RequiresJoinConsent: false),
            ParticipantHusbandRole.Optional,
            AllowInSharedEncounter: true,
            BudgetCost: budgetCost);
        return baseEntry with { Payload = baseEntry.Payload with { ParticipantSpec = spec } };
    }

    private static Fact IntimacyStep(
        string id,
        int step,
        int scene,
        EncounterId encounterId,
        object? budgetCost = null,
        bool includeNullCost = false,
        string partner = "other")
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = "wife",
            ["b"] = partner,
            ["code"] = "1c",
            [EncounterFrame.Args.Scene] = (decimal)scene,
            [EncounterFrame.Args.Encounter] = encounterId.Value,
        };
        if (budgetCost is not null || includeNullCost)
        {
            args[EncounterBudgetAccountant.BudgetCostArg] = budgetCost!;
        }

        return new Fact(id, SceneBoundary.IntimacyStepFactType, args, "Engine", FactChannels.Private, true, step * 60, step, false, null, null);
    }

    private static EncounterFrame Frame(EncounterId encounterId, int scene, int revision, int actBudget)
        => new(
            EncounterNumber: scene,
            SceneNumber: scene,
            SituationKind: ActSituationKind.Private,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.private.some.one",
            ActBudget: actBudget,
            FinishAllowed: true,
            BudgetReason: "fixture",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.RouteIfNeeded,
            RouteRequired: false,
            MayRouteToPrivate: true,
            PrivacyFloor: 67m,
            OpenSceneLocationId: "room",
            CurrentLocationId: "room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            EncounterId: encounterId,
            MaterialChangeSeq: revision,
            Axes: new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "room|wife;other",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: true,
            Disposition: EncounterDisposition.Active);

    private static Fact FrameFact(string id, EncounterId encounterId, int scene, int revision, int actBudget, int step)
        => EncounterFrame.ToFact(id, Frame(encounterId, scene, revision, actBudget), scene, "Engine", step * 60, step);

    private static Fact MakeFact(string id, string type, int step, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values.Add(key, value);
        }

        return new Fact(id, type, values, "Engine", FactChannels.Private, true, step * 60, step, false, null, null);
    }
}
