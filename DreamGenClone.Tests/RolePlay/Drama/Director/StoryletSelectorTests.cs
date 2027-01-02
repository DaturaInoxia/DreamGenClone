using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class StoryletSelectorTests
{
    [Fact]
    public void LadderGate_DoesNotScanCandidatePool()
    {
        var selected = DramaFixtures.MakeStorylet(
            "wife.act",
            tags: ["ladder", "agenda:socialize"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a'})"]);
        var packEntry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", "group.takes-two.md")));
        var group = new StoryletEntry(packEntry.EntryId, 1,
            (Storylet)PayloadSchemaValidator.Validate(packEntry.Kind, packEntry.EntryId, packEntry.PayloadJson));
        var candidates = new TrackedCandidates([selected, group]);
        var request = Request([selected]) with
        {
            Candidates = candidates,
            Scene = new SceneSelectionContext(true, true, false),
        };

        // The public selector evaluates every candidate; invoke the gate to isolate the selected candidate's evaluation.
        var gate = typeof(StoryletSelector).GetMethod(
            "LadderGate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Null(gate.Invoke(null, [selected, request]));
        Assert.Equal(0, candidates.ReadOperations);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, "ladder:closed-by-finish")]
    public void LadderGate_GroupCandidate_DoesNotReadUnusedCode(bool finished, string? expected)
    {
        var packEntry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", "group.takes-two.md")));
        var group = new StoryletEntry(packEntry.EntryId, 1,
            (Storylet)PayloadSchemaValidator.Validate(packEntry.Kind, packEntry.EntryId, packEntry.PayloadJson));
        var facts = finished
            ? new[] { DramaFixtures.MakeFact("finish", "finish", 0, ("scene", "0"), ("a", "dean"), ("b", "becky")) }
            : [];
        var request = Request([group]) with
        {
            State = DramaFixtures.View(DramaFixtures.State(facts: facts)),
            Scene = new SceneSelectionContext(true, true, false),
        };
        var gate = typeof(StoryletSelector).GetMethod(
            "LadderGate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

        Assert.Equal(expected, gate.Invoke(null, [group, request]));
    }

    [Fact]
    public void AllActiveMenMustFinish_AfterDeanFinishes_SamFinishRemainsEligibleWhileDeanIsDeniedClosedByFinish()
    {
        var encId = EncounterId.ForOpening(1, 1);
        var finishHim = DramaFixtures.MakeStorylet(
            "finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).affect.arousal >= 0",
            intentionStrength: "50",
            preconditions: "true",
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var finishMoves = new[]
        {
            new FinishMove(FinishVocabulary.HisListId, "In Mouth", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "In her mouth."),
        };

        var cast = new[]
        {
            MakeFinishAgent("becky", DramaRoles.Wife),
            MakeFinishAgent("dean", DramaRoles.Other),
            MakeFinishAgent("sam", DramaRoles.Other),
            DramaFixtures.Agent("ken", DramaRoles.Husband, location: DramaFixtures.LivingRoom),
        };

        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: DramaFixtures.Garden,
            currentLocationId: DramaFixtures.Garden) with
        {
            EncounterId = encId,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Long,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.Multiple),
            Disposition = EncounterDisposition.Active,
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            FinishAllowed = true,
            ActBudget = 6,
        };

        var factsAfterDean = new[]
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                ("a", "becky"), ("b", "dean"), ("c", "sam"), ("participants", "becky;dean;sam"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("act-dean", ActContinuity.InProgressFactType, 105,
                ("a", "becky"), ("b", "dean"), ("code", "5a"), ("what", "oral"), ("started", 1m),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("act-sam", ActContinuity.InProgressFactType, 110,
                ("a", "becky"), ("b", "sam"), ("code", "5a"), ("what", "oral"), ("started", 2m),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 2 },
            DramaFixtures.MakeFact("fin-dean", SceneBoundary.FinishFactType, 115,
                ("a", "dean"), ("b", "becky"), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 3 },
        };

        var state = DramaFixtures.State(agents: cast, facts: factsAfterDean, clockMinute: 120, stepIndex: 4);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            EncounterId = encId,
            Frame = frame,
            OtherAgentId = "dean",
            ActKind = "private",
            ActBudget = 6,
            ActFinishAllowed = true,
        };

        var baseRequest = new SelectionRequest(
            [finishHim],
            cast,
            IntentionCalculator.Compute(cast, [finishHim], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 4,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishMoves: finishMoves,
            FinishPolicy: DramaFixtures.FinishPolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy());

        // Dean already finished -> his finish.him is denied with ladder:closed-by-finish (surfacing DRAMA-SEL-002 under D-590)!
        var deanError = Assert.Throws<DramaConfigurationException>(
            () => StoryletSelector.TrySelect(baseRequest with { PickedInitiatorAgentId = "dean" }));
        Assert.Equal("DRAMA-SEL-002", deanError.Code);
        Assert.Contains("ladder:closed-by-finish", deanError.Message, StringComparison.Ordinal);

        // Sam has NOT finished -> his finish.him remains eligible and selectable!
        var samOutcome = StoryletSelector.TrySelect(baseRequest with { PickedInitiatorAgentId = "sam" });
        Assert.NotNull(samOutcome.Result);
        Assert.Equal("sam", samOutcome.Result!.Bindings["other"]);
        Assert.True(Assert.Single(samOutcome.Report.Candidates).Eligible);

        // Unpinned selection across both men picks Sam's finish.him cleanly!
        var unpinned = StoryletSelector.TrySelect(baseRequest);
        Assert.NotNull(unpinned.Result);
        Assert.Equal("sam", unpinned.Result!.Bindings["other"]);

        // Once Sam ALSO finishes, all non-departed participating men have finished -> closed-by-finish for everyone!
        var factsBothFinished = factsAfterDean.Append(
            DramaFixtures.MakeFact("fin-sam", SceneBoundary.FinishFactType, 125,
                ("a", "sam"), ("b", "becky"), ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 4 }).ToList();
        var bothState = DramaFixtures.State(agents: cast, facts: factsBothFinished, clockMinute: 130, stepIndex: 5);
        var bothView = DramaFixtures.View(bothState);
        var bothRequest = baseRequest with
        {
            State = bothView,
            Intentions = IntentionCalculator.Compute(cast, [finishHim], bothView),
            StepIndex = 5,
            PickedInitiatorAgentId = "sam",
        };
        var bothError = Assert.Throws<DramaConfigurationException>(() => StoryletSelector.TrySelect(bothRequest));
        Assert.Equal("DRAMA-SEL-002", bothError.Code);
        Assert.Contains("ladder:closed-by-finish", bothError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FinishRenderer_ReadsSpecificFinisherOpenAct_NotManOnesSceneOpenActCode()
    {
        var encId = EncounterId.ForOpening(1, 1);
        var finishHim = DramaFixtures.MakeStorylet(
            "finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).affect.arousal >= 0",
            intentionStrength: "50",
            preconditions: "true",
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var cast = new[]
        {
            MakeFinishAgent("becky", DramaRoles.Wife),
            MakeFinishAgent("dean", DramaRoles.Other),
            MakeFinishAgent("sam", DramaRoles.Other),
            DramaFixtures.Agent("ken", DramaRoles.Husband, location: DramaFixtures.LivingRoom),
        };

        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: DramaFixtures.Garden,
            currentLocationId: DramaFixtures.Garden) with
        {
            EncounterId = encId,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Long,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.Multiple),
            Disposition = EncounterDisposition.Active,
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            FinishAllowed = true,
            ActBudget = 6,
        };

        // Case A: Dean has an open oral act (5a) and Scene.OpenActCode = "5a" (for OtherAgentId = "dean"),
        // while Sam has NO open act yet. Sam must NOT be falsely validated against Dean's 5a!
        var oralMoves = new[]
        {
            new FinishMove(FinishVocabulary.HisListId, "In Mouth", ["oral"], "oral", 2, false, "Asks", null, null, Intense: false, Description: "In her mouth."),
        };
        var deanOnlyFacts = new[]
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                ("a", "becky"), ("b", "dean"), ("c", "sam"), ("participants", "becky;dean;sam"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("act-dean", ActContinuity.InProgressFactType, 105,
                ("a", "becky"), ("b", "dean"), ("code", "5a"), ("what", "oral"), ("started", 1m),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 1 },
        };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            EncounterId = encId,
            Frame = frame,
            OtherAgentId = "dean",
            OpenActCode = "5a",
            ActKind = "private",
            ActBudget = 6,
            ActFinishAllowed = true,
        };

        var stateA = DramaFixtures.State(agents: cast, facts: deanOnlyFacts, clockMinute: 115, stepIndex: 2);
        var viewA = DramaFixtures.View(stateA);
        var reqA = new SelectionRequest(
            [finishHim], cast, IntentionCalculator.Compute(cast, [finishHim], viewA), viewA,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal), [], [], DramaFixtures.Settings(),
            1m, new IntensityWindow(1, 5), DramaFixtures.ScenarioId, null, 2, 42UL, 0, 0, DramaFixtures.Locations(),
            Scene: scene, AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishMoves: oralMoves, FinishPolicy: DramaFixtures.FinishPolicy());

        Assert.True(Assert.Single(StoryletSelector.TrySelect(reqA with { PickedStoryletId = "finish.him", PickedInitiatorAgentId = "dean" }).Report.Candidates).Eligible);
        var samNoAct = Assert.Single(StoryletSelector.TrySelect(reqA with { PickedStoryletId = "finish.him", PickedInitiatorAgentId = "sam" }).Report.Candidates);
        Assert.False(samNoAct.Eligible);
        Assert.Contains("finish:no-permitted-move", samNoAct.Failed);

        // Case B: Dean has oral (5a) and Sam has manual (3a), while FinishMoves has ONLY a manual move.
        // Sam's finish.him MUST read Sam's manual (3a) -> Eligible, while Dean's reads Dean's oral (5a) -> Denied!
        var manualOnlyMoves = new[]
        {
            new FinishMove(FinishVocabulary.HisListId, "On Chest", ["manual"], "nothing", 1, false, "Asks", null, null, Intense: false, Description: "Across her chest."),
        };
        var bothActsFacts = deanOnlyFacts.Append(
            DramaFixtures.MakeFact("act-sam", ActContinuity.InProgressFactType, 110,
                ("a", "becky"), ("b", "sam"), ("code", "3a"), ("what", "manual"), ("started", 2m),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 2 }).ToList();
        var stateB = DramaFixtures.State(agents: cast, facts: bothActsFacts, clockMinute: 120, stepIndex: 3);
        var viewB = DramaFixtures.View(stateB);
        var reqB = reqA with
        {
            State = viewB,
            Intentions = IntentionCalculator.Compute(cast, [finishHim], viewB),
            StepIndex = 3,
            FinishMoves = manualOnlyMoves,
        };

        var deanManualCheck = Assert.Single(StoryletSelector.TrySelect(reqB with { PickedStoryletId = "finish.him", PickedInitiatorAgentId = "dean" }).Report.Candidates);
        Assert.False(deanManualCheck.Eligible);
        Assert.Contains("finish:no-permitted-move", deanManualCheck.Failed);

        var samManualCheck = StoryletSelector.TrySelect(reqB with { PickedStoryletId = "finish.him", PickedInitiatorAgentId = "sam" });
        Assert.NotNull(samManualCheck.Result);
        Assert.Equal("sam", samManualCheck.Result!.Bindings["other"]);
        Assert.True(Assert.Single(samManualCheck.Report.Candidates).Eligible);
    }

    [Fact]
    public void SceneSelectionContextFor_MultiManGuidOrder_SelectsManWithUnresolvedFinishAndReservesResolve()
    {
        const string becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
        const string dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        const string sam = "20655e1e-88ce-4932-a99e-65c5b4957412";
        Assert.True(string.CompareOrdinal(sam, dean) < 0);

        var cast = new[]
        {
            DramaFixtures.Agent(becky, DramaRoles.Wife, arousal: 75m, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(dean, DramaRoles.Other, arousal: 25.5m, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(ken, DramaRoles.Husband, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(sam, DramaRoles.Other, arousal: 31.65m, location: DramaFixtures.LivingRoom),
        };
        var encId = EncounterId.ForOpening(11, 1);
        var factsAt13 = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 110,
                ("a", becky), ("b", dean), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 11 },
            DramaFixtures.MakeFact("act-1", SceneBoundary.IntimacyStepFactType, 120,
                ("a", becky), ("b", dean), ("code", "5a"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 12 },
            DramaFixtures.MakeFact("fin-dean", SceneBoundary.FinishFactType, 130,
                ("a", dean), ("b", becky), ("place", "In Mouth Swallow"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
            DramaFixtures.MakeFact("close-1", SceneBoundary.CloseFactType, 130,
                ("a", becky), ("b", dean), ("reason", "satiety"), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
        };

        var scene14 = SceneSelectionContext.For(factsAt13, cast, stepIndex: 14, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene14);
        Assert.False(scene14!.IsOpen);
        Assert.True(scene14.FinishUnresolved);
        Assert.False(scene14.FinishReturnPending);
        Assert.Equal(dean, scene14.OtherAgentId);
        Assert.Equal("In Mouth Swallow", scene14.FinishPlace);
        Assert.Equal(EncounterPhase.Finished, scene14.Phase);

        var resolve = DramaFixtures.MakeStorylet(
            "finishresolve.mouth.swallow",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal >= 0",
            intentionStrength: "1 + agent(wife).affect.arousal",
            preconditions: "(beats_since(fact('finish', {place: 'In Mouth Swallow'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1",
            interest: "92",
            tags: ["finish-resolve", StoryletSelector.FinishResolveTag, "agenda:aftermath"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            band: new IntensityBand(1, 4));
        var slipAside = DramaFixtures.MakeStorylet(
            "publicfacade.slip-aside",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).need.attention >= 0",
            intentionStrength: "1 + agent(wife).need.attention",
            preconditions: "present(wife) and present(other) and present(husband) and together(wife, other)",
            interest: "50",
            tags: ["agenda:conceal", "theme:public-facade"],
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("husband", renders: false, order: 2),
            ],
            band: new IntensityBand(2, 3));

        var storylets = new[] { resolve, slipAside };
        var state14 = DramaFixtures.State(agents: cast, facts: factsAt13, clockMinute: 135, stepIndex: 13);
        var view14 = DramaFixtures.View(state14);
        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            cast,
            IntentionCalculator.Compute(cast, storylets, view14),
            view14,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 14,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene14,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy()));

        Assert.NotNull(outcome.Result);
        Assert.Equal("finishresolve.mouth.swallow", outcome.Result!.Storylet.Id);
        var slipRows = outcome.Report.Candidates
            .Where(candidate => candidate.StoryletId == "publicfacade.slip-aside")
            .ToList();
        Assert.NotEmpty(slipRows);
        Assert.All(slipRows, row =>
        {
            Assert.False(row.Eligible);
            Assert.Contains(StoryletSelector.FinishResolveFailure, row.Failed);
        });

        var factsAt14 = new List<Fact>(factsAt13)
        {
            DramaFixtures.MakeFact("res-dean", "finish-resolved", 140,
                ("a", becky), ("b", dean), ("how", "swallow")) with { StepIndex = 14 },
        };
        var scene15 = SceneSelectionContext.For(factsAt14, cast, stepIndex: 15, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene15);
        Assert.False(scene15!.FinishUnresolved);
        Assert.True(scene15.FinishReturnPending);
        Assert.Equal(dean, scene15.OtherAgentId);
        Assert.Equal(EncounterPhase.Resolved, scene15.Phase);
    }

    [Fact]
    public void OpeningGate_PerManRefractory_BlocksFinishedManWhileOtherManStaysEligible()
    {
        const string becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
        const string dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        const string sam = "20655e1e-88ce-4932-a99e-65c5b4957412";
        Assert.True(string.CompareOrdinal(sam, dean) < 0);

        var wife = MakeWillingAgent(becky, DramaRoles.Wife, arousal: 75m);
        var deanAgent = MakeWillingAgent(dean, DramaRoles.Other, arousal: 60m, recovery: 50m);
        var samAgent = MakeWillingAgent(sam, DramaRoles.Other, arousal: 60m, recovery: 50m);
        var husband = DramaFixtures.Agent(ken, DramaRoles.Husband, location: DramaFixtures.Kitchen);
        var cast = new[] { wife, deanAgent, husband, samAgent };
        var dyads = new[]
        {
            DramaFixtures.Dyad(becky, dean, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(dean, becky, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(becky, sam, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(sam, becky, trust: 70m, attraction: 80m),
        };
        var couples = new[] { DramaFixtures.Couple(becky, ken) };

        var encId = EncounterId.ForOpening(11, 1);
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 110,
                ("a", becky), ("b", dean), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 11 },
            DramaFixtures.MakeFact("act-1", SceneBoundary.IntimacyStepFactType, 120,
                ("a", becky), ("b", dean), ("code", "5a"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 12 },
            DramaFixtures.MakeFact("fin-dean", SceneBoundary.FinishFactType, 130,
                ("a", dean), ("b", becky), ("place", "In Mouth Swallow"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
            DramaFixtures.MakeFact("close-1", SceneBoundary.CloseFactType, 130,
                ("a", becky), ("b", dean), ("reason", "satiety"), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
            DramaFixtures.MakeFact("res-dean", "finish-resolved", 140,
                ("a", becky), ("b", dean), ("how", "swallow")) with { StepIndex = 14 },
            DramaFixtures.MakeFact("ret-becky", "aftermath", 150,
                ("a", becky), ("kind", "return")) with { StepIndex = 15 },
            DramaFixtures.MakeFact("realized", "got-away", 160,
                ("a", becky), ("what", "got away")) with { StepIndex = 16 },
        };

        // At step 17 (head = 16, 3 beats since Dean's step-13 finish < 5.5 refractory for sex.recovery = 50),
        // Sam sorts GUID-first so scene.OtherAgentId == Sam and scene.FinishedOtherId == null;
        // OpeningGate must still block Dean by his own finish while Sam stays eligible.
        var scene = SceneSelectionContext.For(facts, cast, stepIndex: 17, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene);
        Assert.Equal(EncounterPhase.None, scene!.Phase);
        Assert.Equal(sam, scene.OtherAgentId);
        Assert.Null(scene.FinishedOtherId);

        var otherAct = DramaFixtures.MakeStorylet(
            "act.kiss.other",
            initiatorRole: "other",
            intentionPredicate: "agent(other).drive.pursuit > 0",
            intentionStrength: "agent(other).drive.pursuit",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var wifeAct = DramaFixtures.MakeStorylet(
            "act.kiss",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);

        var state = DramaFixtures.State(agents: cast, dyads: dyads, couples: couples, facts: facts, clockMinute: 165, stepIndex: 16);
        var view = DramaFixtures.View(state);

        SelectionRequest BuildRequest(StoryletEntry entry) => new(
            [entry],
            cast,
            IntentionCalculator.Compute(cast, [entry], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 17,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene with { ActKind = "private" },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy());

        var otherReq = BuildRequest(otherAct);
        var deanOther = StoryletSelector.TrySelect(otherReq with { PickedInitiatorAgentId = dean });
        Assert.Null(deanOther.Result);
        var deanOtherRow = Assert.Single(deanOther.Report.Candidates);
        Assert.False(deanOtherRow.Eligible);
        Assert.Contains(deanOtherRow.Failed, failure => failure.StartsWith("ladder:aftermath", StringComparison.Ordinal));

        var samOther = StoryletSelector.TrySelect(otherReq with { PickedInitiatorAgentId = sam });
        Assert.NotNull(samOther.Result);
        Assert.Equal(sam, samOther.Result!.Bindings["other"]);
        Assert.True(Assert.Single(samOther.Report.Candidates).Eligible);

        var unpinnedOther = StoryletSelector.TrySelect(otherReq);
        Assert.NotNull(unpinnedOther.Result);
        Assert.Equal(sam, unpinnedOther.Result!.Bindings["other"]);

        var wifeReq = BuildRequest(wifeAct);
        var deanWife = StoryletSelector.TrySelect(wifeReq with { PickedPartnerAgentId = dean });
        Assert.Null(deanWife.Result);
        var deanWifeRow = Assert.Single(deanWife.Report.Candidates);
        Assert.False(deanWifeRow.Eligible);
        Assert.Contains(deanWifeRow.Failed, failure => failure.StartsWith("ladder:aftermath", StringComparison.Ordinal));

        var samWife = StoryletSelector.TrySelect(wifeReq with { PickedPartnerAgentId = sam });
        Assert.NotNull(samWife.Result);
        Assert.Equal(sam, samWife.Result!.Bindings["other"]);
        Assert.True(Assert.Single(samWife.Report.Candidates).Eligible);

        var unpinnedWife = StoryletSelector.TrySelect(wifeReq);
        Assert.NotNull(unpinnedWife.Result);
        Assert.Equal(sam, unpinnedWife.Result!.Bindings["other"]);
    }

    [Fact]
    public void FinishResolveReservation_CastSecondManFinished_BindsFinishedManNotCastFirst()
    {
        // Regression for review Finding #1 (Critical): when cast-second Sam finishes while cast-first Dean is
        // co-located, finishresolve.* must bind Sam (not Dean), and in an AllActiveMenMustFinish 2-man encounter,
        // unresolved finishes take priority over return-pending and ReturnedAfter clears stale finishes.
        const string becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
        const string dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        const string sam = "20655e1e-88ce-4932-a99e-65c5b4957412";

        var wife = MakeWillingAgent(becky, DramaRoles.Wife, arousal: 75m);
        var deanAgent = MakeWillingAgent(dean, DramaRoles.Other, arousal: 60m);
        var samAgent = MakeWillingAgent(sam, DramaRoles.Other, arousal: 60m);
        var husband = DramaFixtures.Agent(ken, DramaRoles.Husband, location: DramaFixtures.Kitchen);
        // Cast order: Dean FIRST, Sam SECOND.
        var cast = new[] { wife, deanAgent, husband, samAgent };
        var dyads = new[]
        {
            DramaFixtures.Dyad(becky, dean, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(dean, becky, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(becky, sam, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(sam, becky, trust: 70m, attraction: 80m),
        };
        var couples = new[] { DramaFixtures.Couple(becky, ken) };

        var encId = EncounterId.ForOpening(10, 1);
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                ("a", becky), ("b", dean), ("participants", $"{becky};{dean};{sam}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 10 },
            DramaFixtures.MakeFact("fin-dean", SceneBoundary.FinishFactType, 105,
                ("a", dean), ("b", becky), ("place", "In Mouth Swallow"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 10 },
            DramaFixtures.MakeFact("fin-sam", SceneBoundary.FinishFactType, 110,
                ("a", sam), ("b", becky), ("place", "In Mouth Swallow"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 11 },
            DramaFixtures.MakeFact("close-1", SceneBoundary.CloseFactType, 110,
                ("a", becky), ("b", dean), ("reason", "satiety"), ("participants", $"{becky};{dean};{sam}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 11 },
        };

        // Step 12: newest unresolved finish is Sam (step 11). Reservation must bind Sam, NOT cast-first Dean.
        var scene12 = SceneSelectionContext.For(facts, cast, stepIndex: 12, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene12);
        Assert.Equal(sam, scene12!.OtherAgentId);
        Assert.True(scene12.FinishUnresolved);

        var resolve = DramaFixtures.MakeStorylet(
            "finishresolve.mouth.swallow",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: [StoryletSelector.FinishResolveTag, "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);
        var state12 = DramaFixtures.State(agents: cast, dyads: dyads, couples: couples, facts: facts, clockMinute: 115, stepIndex: 11);
        var view12 = DramaFixtures.View(state12);
        var req12 = new SelectionRequest(
            [resolve],
            cast,
            IntentionCalculator.Compute(cast, [resolve], view12),
            view12,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 12,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene12,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy());

        var selected12 = StoryletSelector.Select(req12);
        Assert.Equal("finishresolve.mouth.swallow", selected12.Storylet.Id);
        Assert.Equal(sam, selected12.Bindings["other"]);

        // Step 13: Sam is now resolved (return-pending), while Dean (step 10) is STILL unresolved.
        // Unresolved Dean MUST outrank return-pending Sam before finishresolve.return fires.
        facts.Add(DramaFixtures.MakeFact("res-sam", "finish-resolved", 120,
            ("a", becky), ("b", sam), ("how", "swallow")) with { StepIndex = 12 });
        var scene13 = SceneSelectionContext.For(facts, cast, stepIndex: 13, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene13);
        Assert.Equal(dean, scene13!.OtherAgentId);
        Assert.True(scene13.FinishUnresolved);

        // Once aftermath(kind: return) commits, neither finish remains stuck in Finished.
        facts.Add(DramaFixtures.MakeFact("ret-becky", "aftermath", 130,
            ("a", becky), ("kind", "return")) with { StepIndex = 13 });
        var scene14 = SceneSelectionContext.For(facts, cast, stepIndex: 14, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene14);
        Assert.False(scene14!.FinishUnresolved);
        Assert.False(scene14.FinishReturnPending);
    }

    [Fact]
    public void OpeningGate_MultiManUnconstrained_AllowsFreshSecondManAndBlocksRefractoryOther2()
    {
        // Regression for review Finding #2 & #5:
        // 1) When only cast-second Sam (or other2) has intention while cast-first Dean is in refractory, pre-binding
        //    OpeningGate must NOT reject Sam using Dean's refractory.
        // 2) On a group opening binding (other = Sam, other2 = Dean), refractory MUST block Dean in other2.
        const string becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
        const string dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
        const string sam = "20655e1e-88ce-4932-a99e-65c5b4957412";

        var wife = MakeWillingAgent(becky, DramaRoles.Wife, arousal: 75m);
        // Dean's arousal dropped below 10 after ReleaseFinisher; Sam is still aroused.
        var deanAgent = MakeWillingAgent(dean, DramaRoles.Other, arousal: 5m, recovery: 50m);
        var samAgent = MakeWillingAgent(sam, DramaRoles.Other, arousal: 60m, recovery: 50m);
        var husband = DramaFixtures.Agent(ken, DramaRoles.Husband, location: DramaFixtures.Kitchen);
        var cast = new[] { wife, deanAgent, husband, samAgent };
        var dyads = new[]
        {
            DramaFixtures.Dyad(becky, dean, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(dean, becky, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(becky, sam, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(sam, becky, trust: 70m, attraction: 80m),
        };
        var couples = new[] { DramaFixtures.Couple(becky, ken) };

        var encId = EncounterId.ForOpening(11, 1);
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 110,
                ("a", becky), ("b", dean), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 11 },
            DramaFixtures.MakeFact("fin-dean", SceneBoundary.FinishFactType, 130,
                ("a", dean), ("b", becky), ("place", "In Mouth Swallow"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
            DramaFixtures.MakeFact("close-1", SceneBoundary.CloseFactType, 130,
                ("a", becky), ("b", dean), ("reason", "satiety"), ("participants", $"{becky};{dean}"),
                ("scene", 1m), (EncounterFrame.Args.Encounter, encId.Value)) with { StepIndex = 13 },
            DramaFixtures.MakeFact("res-dean", "finish-resolved", 140,
                ("a", becky), ("b", dean), ("how", "swallow")) with { StepIndex = 14 },
            DramaFixtures.MakeFact("ret-becky", "aftermath", 150,
                ("a", becky), ("kind", "return")) with { StepIndex = 15 },
            DramaFixtures.MakeFact("realized", "got-away", 160,
                ("a", becky), ("what", "got away")) with { StepIndex = 16 },
        };

        var scene = SceneSelectionContext.For(facts, cast, stepIndex: 17, DramaFixtures.PostEncounterPolicy())!;
        var state = DramaFixtures.State(agents: cast, dyads: dyads, couples: couples, facts: facts, clockMinute: 165, stepIndex: 16);
        var view = DramaFixtures.View(state);

        // 1) Other-initiated act where ONLY Sam meets intention (arousal >= 10), Dean does not:
        var soloSamAct = DramaFixtures.MakeStorylet(
            "act.bare-skin.test",
            initiatorRole: "other",
            intentionPredicate: "agent(other).affect.arousal >= 10",
            intentionStrength: "agent(other).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Private')"]);

        var soloReq = new SelectionRequest(
            [soloSamAct],
            cast,
            IntentionCalculator.Compute(cast, [soloSamAct], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 17,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene with { ActKind = "private" },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy());

        var soloOutcome = StoryletSelector.TrySelect(soloReq);
        Assert.NotNull(soloOutcome.Result);
        Assert.Equal(sam, soloOutcome.Result!.Bindings["other"]);

        // 2) Wife-initiated single-other act must expand across role "other2" (Sam) and allow Sam while blocking Dean:
        var wifeAct = DramaFixtures.MakeStorylet(
            "act.kiss.wife.test",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"]);
        var wifeReq = soloReq with
        {
            Candidates = [wifeAct],
            Intentions = IntentionCalculator.Compute(cast, [wifeAct], view),
        };
        var wifeOutcome = StoryletSelector.TrySelect(wifeReq);
        Assert.NotNull(wifeOutcome.Result);
        Assert.Equal(sam, wifeOutcome.Result!.Bindings["other"]);

        // 3) Group opening binding both Sam (other) and refractory Dean (other2) MUST be rejected by Dean's refractory:
        var groupAct = DramaFixtures.MakeStorylet(
            "group.takes-two.test",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and present(other2)",
            tags: ["ladder", "group", "agenda:intimacy"],
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1),
                DramaFixtures.Role("other2", order: 2),
            ],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a'}, channel: 'Private')"]);
        var groupReq = soloReq with
        {
            Candidates = [groupAct],
            Intentions = IntentionCalculator.Compute(cast, [groupAct], view),
        };
        var groupOutcome = StoryletSelector.TrySelect(groupReq);
        Assert.Null(groupOutcome.Result);
        Assert.Contains(
            Assert.Single(groupOutcome.Report.Candidates).Failed,
            failure => failure.StartsWith("ladder:aftermath", StringComparison.Ordinal));
    }

    [Fact]
    public void Report_ForWifeInitiatedBeat_KeepsTheIneligibleSuitor()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.courted.only.test",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other) and exists(fact('courted', {a: other, b: wife}))",
            tags: ["agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);

        var outcome = StoryletSelector.TrySelect(BuildTwoManCourtedRequest(act, includeSam: true));

        var rows = outcome.Report.Candidates.Where(row => row.StoryletId == act.Id).ToList();
        Assert.Equal(2, rows.Count);
        Assert.True(Assert.Single(rows, row => row.Bindings[DramaRoles.Other] == "dean").Eligible);
        var samRow = Assert.Single(rows, row => row.Bindings[DramaRoles.Other] == "sam");
        Assert.False(samRow.Eligible);
        Assert.Contains("fact:courted", samRow.FailedClauses);
    }

    [Fact]
    public void Report_ForOtherInitiatedBeat_KeepsTheIneligibleSuitor()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.courted.other.only.test",
            initiatorRole: "other",
            intentionPredicate: "agent(other).affect.arousal > 0",
            intentionStrength: "agent(other).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other) and exists(fact('courted', {a: other, b: wife}))",
            tags: ["agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);

        var outcome = StoryletSelector.TrySelect(BuildTwoManCourtedRequest(act, includeSam: true));

        var rows = outcome.Report.Candidates.Where(row => row.StoryletId == act.Id).ToList();
        Assert.Equal(2, rows.Count);
        Assert.True(Assert.Single(rows, row => row.Bindings[DramaRoles.Other] == "dean").Eligible);
        var samRow = Assert.Single(rows, row => row.Bindings[DramaRoles.Other] == "sam");
        Assert.False(samRow.Eligible);
        Assert.Contains("fact:courted", samRow.FailedClauses);
    }

    [Fact]
    public void Report_ForSingleOtherMan_KeepsOneBinding()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.courted.single.test",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).affect.arousal > 0",
            intentionStrength: "agent(wife).affect.arousal",
            preconditions: "present(wife) and present(other) and together(wife, other) and exists(fact('courted', {a: other, b: wife}))",
            tags: ["agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);

        var outcome = StoryletSelector.TrySelect(BuildTwoManCourtedRequest(act, includeSam: false));

        var row = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == act.Id);
        Assert.Equal("dean", row.Bindings[DramaRoles.Other]);
        Assert.True(row.Eligible);
    }

    private static SelectionRequest BuildTwoManCourtedRequest(StoryletEntry act, bool includeSam)
    {
        const string becky = "becky";
        const string ken = "ken";
        const string dean = "dean";
        const string sam = "sam";

        var cast = new List<AgentRuntime>
        {
            MakeWillingAgent(becky, DramaRoles.Wife, arousal: 75m),
            MakeWillingAgent(dean, DramaRoles.Other, arousal: 60m),
            DramaFixtures.Agent(ken, DramaRoles.Husband, location: DramaFixtures.Kitchen),
        };
        if (includeSam)
        {
            cast.Add(MakeWillingAgent(sam, DramaRoles.Other, arousal: 60m));
        }

        var dyads = new List<DyadRuntime>
        {
            DramaFixtures.Dyad(becky, dean, trust: 70m, attraction: 80m),
            DramaFixtures.Dyad(dean, becky, trust: 70m, attraction: 80m),
        };
        if (includeSam)
        {
            dyads.Add(DramaFixtures.Dyad(becky, sam, trust: 70m, attraction: 80m));
            dyads.Add(DramaFixtures.Dyad(sam, becky, trust: 70m, attraction: 80m));
        }

        var couples = new[] { DramaFixtures.Couple(becky, ken) };
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("courted-dean", "courted", 110, ("a", dean), ("b", becky), ("what", "a look"))
                with { StepIndex = 4 },
        };
        var state = DramaFixtures.State(
            agents: cast, dyads: dyads, couples: couples, facts: facts, clockMinute: 115, stepIndex: 4);
        var view = DramaFixtures.View(state);

        return new SelectionRequest(
            [act],
            cast,
            IntentionCalculator.Compute(cast, [act], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 5,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy());
    }

    private static AgentRuntime MakeWillingAgent(string id, string role, decimal arousal, decimal recovery = 50m)
    {
        var baseAgent = DramaFixtures.Agent(id, role, arousal: arousal, location: DramaFixtures.Garden);
        var dims = new SortedDictionary<string, decimal>(baseAgent.Dims, StringComparer.Ordinal)
        {
            ["affect.arousal"] = arousal,
            ["affect.guilt"] = 0m,
            ["sex.libido"] = 80m,
            ["sex.recovery"] = recovery,
            ["disposition.conscience"] = 10m,
            ["disposition.boundaryFirmness"] = 10m,
            ["disposition.receptivity"] = 80m,
            ["disposition.riskTolerance"] = 70m,
            ["drive.pursuit"] = 85m,
            ["need.attention"] = 60m,
        };
        return baseAgent with { Dims = dims };
    }

    private static AgentRuntime MakeFinishAgent(string id, string role)
    {
        var baseAgent = DramaFixtures.Agent(id, role, arousal: 85m, location: DramaFixtures.Garden);
        var dims = new SortedDictionary<string, decimal>(baseAgent.Dims, StringComparer.Ordinal)
        {
            ["affect.arousal"] = 85m,
            ["affect.thrill"] = 70m,
            ["disposition.selfRegard"] = 60m,
            ["disposition.assertiveness"] = role == DramaRoles.Other ? 80m : 40m,
            ["sex.ejaculationIntensity"] = 70m,
        };
        return baseAgent with { Dims = dims };
    }

    private sealed class TrackedCandidates(IReadOnlyList<StoryletEntry> entries) : IReadOnlyList<StoryletEntry>
    {
        public int ReadOperations { get; private set; }
        public int Count => entries.Count;
        public StoryletEntry this[int index]
        {
            get
            {
                ReadOperations++;
                return entries[index];
            }
        }

        public IEnumerator<StoryletEntry> GetEnumerator()
        {
            ReadOperations++;
            return entries.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData(" \t", false)]
    [InlineData(null, false)]
    [InlineData("", true)]
    public void TrySelect_RejectsBlankRequiredCastRole(string? role, bool pinned)
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var request = Request([storylet]) with
        {
            RequiredCastRoles = ["wife", role!],
            PickedStoryletId = pinned ? storylet.Id : null,
        };

        var error = Assert.Throws<DramaConfigurationException>(() => StoryletSelector.TrySelect(request));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("RequiredCastRoles", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TrySelect_AcceptsAbsentOrEmptyRequiredCastRoles(bool empty)
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var request = Request([storylet]) with { RequiredCastRoles = empty ? [] : null };

        Assert.NotNull(StoryletSelector.TrySelect(request).Result);
    }

    [Fact]
    public void ThemeReservation_DoesNotExcludeRequiredRole_ButExcludesUnrelatedAndWorldInitiators()
    {
        var reserved = DramaFixtures.MakeStorylet(
            "wife.theme-act",
            tags: ["theme:wife-reawakening", "agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var required = DramaFixtures.MakeStorylet(
            "wife.required",
            preconditions: "false",
            tags: ["ladder", "agenda:socialize"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number})"]);
        var unrelated = DramaFixtures.MakeStorylet(
            "other.unrelated",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            preconditions: "false",
            tags: ["ladder", "agenda:socialize"],
            roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number})"]);
        var world = DramaFixtures.MakeStorylet(
            "world.unrelated",
            initiatorRole: null,
            world: true,
            preconditions: "false",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number})"]);
        var request = Request([reserved, required, unrelated, world], stepIndex: 2) with
        {
            Themes = ThemeState.None with
            {
                Live = [new LiveTheme("wife-reawakening", ThemeSlot.Dominant, "ambient", 1, "ignited", 1)],
            },
            RequiredCastRoles = ["wife"],
        };

        var outcome = StoryletSelector.TrySelect(request);

        Assert.True(outcome.Result is not null,
            string.Join("; ", outcome.Report.Candidates.Select(row => $"{row.StoryletId}: {string.Join(", ", row.Failed)}")));
        var requiredRow = outcome.Report.Candidates.Single(row => row.StoryletId == "wife.required");
        Assert.DoesNotContain(ThemeArc.ReservedFailure("wife-reawakening"), requiredRow.Failed);
        foreach (var id in new[] { "other.unrelated", "world.unrelated" })
        {
            var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == id);
            Assert.False(row.Eligible);
            Assert.Contains(ThemeArc.ReservedFailure("wife-reawakening"), row.Failed);
        }
    }

    [Fact]
    public void LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane()
    {
        var overture = DramaFixtures.MakeStorylet(
            "om.wrong-viewer",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            tags: ["agenda:pursue", "content:flirt"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("other2", order: 2)],
            effects: ["fact('advance-started', {a: other2, b: wife}, channel: 'Private')"]);
        var correctOverture = DramaFixtures.MakeStorylet(
            "om.correct-viewer",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            tags: ["agenda:pursue", "content:flirt"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('advance-started', {a: other, b: wife}, channel: 'Private')"]);
        var cast = new[]
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("sam", "other"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact("d1", "displayed", 2, ("a", "becky"), ("b", "dean"), ("what", "kneel")),
            DramaFixtures.MakeFact("d2", "display-answered", 2, ("a", "becky"), ("b", "dean"), ("what", "kneel"), ("how", "taken")),
        };
        var storylets = new[] { overture, correctOverture };
        var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 3);
        var view = DramaFixtures.View(state);
        var request = new SelectionRequest(
            storylets, cast, IntentionCalculator.Compute(cast, storylets, view), view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [], [], DramaFixtures.Settings(), 1m, new IntensityWindow(1, 5), DramaFixtures.ScenarioId,
            null, 3, 42UL, 0, 0, DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(false, true, false) { Phase = EncounterPhase.None, ActKind = "private" },
            Threads: new SceneThreadState(
                new LiveSceneThread(SceneThread.Watch, 1, "ken", "becky", "dean", StartedAtStep: 2, BeatsInThread: 1),
                null),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());

        var result = StoryletSelector.TrySelect(request);
        var row = result.Report.Candidates.Single(candidate =>
            candidate.StoryletId == "om.wrong-viewer" && candidate.Bindings["other"] == "dean");
        Assert.False(row.Eligible, $"failed=[{string.Join(", ", row.Failed)}], thread={JsonSerializer.Serialize(result.Result?.Thread)}");
        Assert.Contains(SceneThread.MismatchFailurePrefix + SceneThread.Watch, row.Failed);
        Assert.True(result.Report.Candidates.Single(candidate =>
            candidate.StoryletId == "om.correct-viewer" && candidate.Bindings["other"] == "dean").Eligible);
    }

    /// <summary>
    /// Session <c>c165b7da</c> step 9 (2026-12-07): a PINNED beat with no scene location must fail by name, never with
    /// the empty-string place the old <c>?? string.Empty</c> wrote. The verifier's <c>AgentPresence.ForState</c> then threw
    /// an unhandled <see cref="ArgumentException"/> and killed the UI circuit instead of journaling a step failure.
    /// </summary>
    [Fact]
    public void TrySelect_APinnedStoryletWithNoSceneLocation_FailsByName()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.off-stage", roles: [DramaFixtures.Role("wife")]);
        var cast = new[] { DramaFixtures.Agent("becky", "wife", location: null) };

        var ex = Assert.Throws<DramaConfigurationException>(() =>
            StoryletSelector.TrySelect(Request([storylet], cast, picked: "wife.off-stage")));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("wife.off-stage", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Select_ReportsEveryCandidate_WithThePredicatesItFailed()
    {
        var eligible = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var blocked = DramaFixtures.MakeStorylet("wife.blocked", preconditions: "false", roles: [DramaFixtures.Role("wife")]);

        var result = Select([eligible, blocked]);

        Assert.Equal("wife.socialize", result.Storylet.Id);
        Assert.Equal(2, result.Report.Candidates.Count);
        Assert.Equal("wife.socialize", result.Report.Drawn);

        var blockedRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.blocked");
        Assert.False(blockedRow.Eligible);
        Assert.Contains("preconditions", blockedRow.Failed);

        var eligibleRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(eligibleRow.Eligible);
        Assert.Empty(eligibleRow.Failed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Select_NoOtherManSlots_PreservesCoupleAndWorldStorylets(bool world)
    {
        var storylet = world
            ? DramaFixtures.MakeStorylet(
                "world.moment",
                initiatorRole: null,
                world: true,
                roles: [DramaFixtures.Role("wife")])
            : DramaFixtures.MakeStorylet(
                "couple.moment",
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)]);

        var result = TrySelect([storylet]);

        Assert.NotNull(result.Result);
        Assert.True(Assert.Single(result.Report.Candidates).Eligible);
        Assert.DoesNotContain("other", result.Result!.Bindings.Keys);
    }

    [Fact]
    public void Select_NoHusband_DoesNotRequireConsentFrameDimensions()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.moment", roles: [DramaFixtures.Role("wife")]);
        var agents = new[] { DramaFixtures.Agent("becky", "wife") };

        var result = Select([storylet], agents: agents);

        Assert.Equal("wife.moment", result.Storylet.Id);
        Assert.Equal("becky", result.Bindings["wife"]);
        Assert.True(Assert.Single(result.Report.Candidates).Eligible);
    }

    [Theory]
    [InlineData("disposition.compersion")]
    [InlineData("disposition.humiliation")]
    public void Select_PresentHusbandMissingConsentFrameDimension_FailsByName(string dimension)
    {
        var storylet = DramaFixtures.MakeStorylet("wife.moment", roles: [DramaFixtures.Role("wife")]);
        var husband = DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator);
        var dims = new SortedDictionary<string, decimal>(husband.Dims, StringComparer.Ordinal);
        dims.Remove(dimension);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife"),
            husband with { Dims = dims },
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], agents: agents));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("ken", ex.Message, StringComparison.Ordinal);
        Assert.Contains(dimension, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Select_SalienceIsTheProductOfItsTerms()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            intentionStrength: "agent(wife).need.attention",
            interest: "10",
            band: new IntensityBand(1, 2),
            roles: [DramaFixtures.Role("wife")]);

        var row = Assert.Single(Select([storylet]).Report.Candidates);

        Assert.Equal(50m, row.IntentionStrength);
        Assert.Equal(10m, row.Interest);
        Assert.Equal(1m, row.EnvelopeFit);
        Assert.Equal(1m, row.TendencyBias);
        Assert.Equal(500m, row.Salience);
    }

    /// <summary>The W7 Option A rung interest: 8 at need 50, +0.5 per need point above it.</summary>
    private const string RungInterest = "8 + (agent(wife).need.intimacy - 50) / 2";

    [Theory]
    [InlineData(50, 8)]
    [InlineData(55, 10.5)]
    [InlineData(65, 15.5)]
    [InlineData(80, 23)]
    public void Select_InterestExpressionIsEvaluatedPerCandidateUnderItsBindings(int intimacy, decimal expected)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1a",
            interest: RungInterest,
            tags: ["agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var result = Select([storylet], agents: AgentsWithIntimacy(intimacy));

        var row = Assert.Single(result.Report.Candidates);
        Assert.True(row.Eligible);
        Assert.Equal(expected, row.Interest);
        // The journal carries the EVALUATED number, not the expression source text.
        var json = JsonSerializer.Serialize(result.Report, DramaJson.Options);
        Assert.Contains($"\"interest\":{expected.ToString(System.Globalization.CultureInfo.InvariantCulture)}", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Select_InterestExpressionBelowZeroIsClampedToZero()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.1a",
            interest: RungInterest,
            tags: ["agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        // 8 + (0 - 50) / 2 = -17: the clamp keeps the expression total instead of failing the whole selection.
        var outcome = TrySelect([storylet], AgentsWithIntimacy(0));

        var row = Assert.Single(outcome.Report.Candidates);
        Assert.True(row.Eligible);
        Assert.Equal(0m, row.Interest);
        Assert.Equal(0m, row.Salience);
        Assert.Null(outcome.Result);
    }

    [Theory]
    [InlineData("false", "intention")]
    [InlineData("agent(wife).need.attention > 0 and false", "intention")]
    public void Select_AnIntentionThatDoesNotHoldMakesTheStoryletIneligible(string predicate, string failed)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            intentionPredicate: predicate,
            roles: [DramaFixtures.Role("wife")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains(failed, ex.Message);
        Assert.Contains("wife.socialize", ex.Message);
    }

    [Fact]
    public void Select_PreconditionsThatDoNotHoldMakeTheStoryletIneligible()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", preconditions: "false", roles: [DramaFixtures.Role("wife")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("preconditions", ex.Message);
    }

    [Fact]
    public void Select_HardBoundaryRulesFilterTheCandidate()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.explicit",
            tags: ["agenda:socialize", "content:explicit"],
            roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary("boundary.no-explicit", BoundaryKind.Tag, tags: ["content:explicit"]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-explicit", ex.Message);
    }

    [Fact]
    public void Select_PredicateBoundaryRulesFilterTheCandidate()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary(
            "boundary.no-attention",
            BoundaryKind.Predicate,
            predicate: "agent(wife).need.attention > 10");

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-attention", ex.Message);
    }

    [Fact]
    public void Select_LexiconBoundaryRulesFilterAStoryletWhoseContractUsesTheTerm()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            roles: [DramaFixtures.Role("wife")],
            contract: new StoryletContract(["a kiss"], [], "stop", []));
        var boundary = DramaFixtures.Boundary("boundary.no-kiss", BoundaryKind.Lexicon, lexicon: ["kiss"]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-kiss", ex.Message);
    }

    [Fact]
    public void Select_AnAppliedBoundaryThatDoesNotBlockIsReportedOnTheSelection()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary("boundary.no-explicit", BoundaryKind.Tag, tags: ["content:explicit"]);

        var result = Select([storylet], boundaries: [boundary]);

        Assert.Equal(new[] { "boundary.no-explicit" }, result.BoundaryRuleIds);
    }

    [Fact]
    public void Select_AgentHardLimitsFilterByTag()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.blood",
            tags: ["agenda:socialize", "blood"],
            roles: [DramaFixtures.Role("wife")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", limits: [new Limit("blood", true)]),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], agents: agents));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("hard-limit:blood", ex.Message);
    }

    [Fact]
    public void Select_AnActiveCooldownSuppressesTheStorylet()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
        {
            ["storylet:wife.socialize"] = new Cooldown(400, null),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], cooldowns: cooldowns));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("cooldown:storylet:wife.socialize", ex.Message);
    }

    [Fact]
    public void Select_AnExpiredCooldownDoesNotSuppress()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
        {
            ["storylet:wife.socialize"] = new Cooldown(200, null),
        };

        var result = Select([storylet], cooldowns: cooldowns);

        Assert.Equal("wife.socialize", result.Storylet.Id);
    }

    [Fact]
    public void Select_BindingHonoursRoleEligibility()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            roles: [DramaFixtures.Role("wife", eligibility: "agent(wife).need.attention > 40")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", attention: 50m),
            DramaFixtures.Agent("lisa", "wife", attention: 10m),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var result = Select([storylet], agents: agents);

        Assert.Equal("becky", result.Bindings["wife"]);
        Assert.DoesNotContain(result.Draws, draw => draw.StreamName == StoryletSelector.TiebreakStream);
    }

    [Fact]
    public void Select_BindingTiesAreBrokenOnTheTiebreakStream()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", attention: 50m),
            DramaFixtures.Agent("lisa", "wife", attention: 40m),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var result = Select([storylet], agents: agents);

        Assert.Contains(result.Draws, draw => draw.StreamName == StoryletSelector.TiebreakStream);
    }

    [Fact]
    public void Select_WeightedDrawFavoursTheHigherSalience()
    {
        var low = DramaFixtures.MakeStorylet("wife.low", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var high = DramaFixtures.MakeStorylet("wife.high", interest: "20", roles: [DramaFixtures.Role("wife")]);

        var lowCount = 0;
        var highCount = 0;
        for (ulong seed = 0; seed < 100; seed++)
        {
            var result = Select([low, high], seed: seed);
            if (result.Storylet.Id == "wife.low")
            {
                lowCount++;
            }
            else
            {
                highCount++;
            }
        }

        Assert.True(highCount > lowCount, $"the higher-salience storylet must be drawn more often ({highCount} vs {lowCount})");
    }

    [Fact]
    public void Select_EqualSalience_UsesTheSeededWeightedDrawAndReplays()
    {
        var a = DramaFixtures.MakeStorylet("wife.a", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var b = DramaFixtures.MakeStorylet("wife.b", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var c = DramaFixtures.MakeStorylet("wife.c", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var storylets = new[] { a, b, c };

        var first = Select(storylets, seed: 42);
        Assert.Equal("wife.c", first.Storylet.Id);
        var draw = Assert.Single(first.Draws);
        Assert.Equal(StoryletSelector.SelectStream, draw.StreamName);
        Assert.Equal("select", draw.Purpose);

        // Same seed and same step draw index: the selection and its journaled draw replay exactly.
        var replay = Select(storylets, seed: 42);
        Assert.Equal(first.Storylet.Id, replay.Storylet.Id);
        Assert.Equal(first.Draws, replay.Draws);
    }

    [Fact]
    public void Select_EqualSalience_DifferentSeedsDivergeAcrossSteps()
    {
        var a = DramaFixtures.MakeStorylet("wife.a", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var b = DramaFixtures.MakeStorylet("wife.b", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var c = DramaFixtures.MakeStorylet("wife.c", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var storylets = new[] { a, b, c };

        var winners = new HashSet<string>(StringComparer.Ordinal);
        for (ulong seed = 1; seed <= 5; seed++)
        {
            for (var step = 0; step <= 10; step++)
            {
                winners.Add(Select(storylets, seed: seed, selectDrawIndex: step).Storylet.Id);
            }
        }

        Assert.True(winners.Count > 1, "identical-salience steps must not always pick the same candidate");
    }

    [Fact]
    public void Select_UsesTheDirectorSelectStream()
    {
        var a = DramaFixtures.MakeStorylet("wife.a", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var b = DramaFixtures.MakeStorylet("wife.b", interest: "10", roles: [DramaFixtures.Role("wife")]);

        var result = Select([a, b]);

        var draw = Assert.Single(result.Draws);
        Assert.Equal(StoryletSelector.SelectStream, draw.StreamName);
        Assert.Equal(0L, draw.Index);
        Assert.InRange(draw.Value, 0m, 0.9999999999999999999999999999m);
    }

    [Fact]
    public void Select_TendencyBiasMatchesTagsAndLeavesNonMatchingAtOne()
    {
        var matched = DramaFixtures.MakeStorylet(
            "theme.a.spark",
            tags: ["theme:a", "content:theme", "agenda:test"],
            roles: [DramaFixtures.Role("wife")]);
        var neutral = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var bundle = new TendencyBundleEntry(
            "tendency.a",
            new TendencyBundle([new TagWeight("theme:a", 0.5m)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.a", 1m)],
            tendencyInfluence: 0.5m);

        var rows = Select([matched, neutral], tendencies: [bundle], settings: settings).Report.Candidates;

        Assert.Equal(1.5m, rows.Single(row => row.StoryletId == "theme.a.spark").TendencyBias);
        Assert.Equal(1m, rows.Single(row => row.StoryletId == "wife.socialize").TendencyBias);
    }

    [Fact]
    public void Select_NoTendencies_LeavesEveryBiasAtOne()
    {
        var row = Assert.Single(Select([DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")])]).Report.Candidates);

        Assert.Equal(1m, row.TendencyBias);
    }

    [Fact]
    public void Select_TendencyBiasIsCappedByTheSessionInfluence()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 2)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 0.5m);

        var row = Assert.Single(Select([storylet], tendencies: [tendency], settings: settings).Report.Candidates);

        Assert.Equal(1.5m, row.TendencyBias);
        Assert.Equal(750m, row.Salience);
    }

    [Fact]
    public void Select_TendencyInfluenceCapBoundsTheSessionSetting()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 2)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 0.9m);

        var row = Assert.Single(Select([storylet], tendencies: [tendency], settings: settings, tendencyInfluenceCap: 0.3m).Report.Candidates);

        Assert.Equal(1.3m, row.TendencyBias);
    }

    [Fact]
    public void Select_TendencyNeverMakesAnIneligibleStoryletEligible()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.blocked",
            preconditions: "false",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 5)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 1m);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Select([storylet], tendencies: [tendency], settings: settings));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void Select_APickedStoryletIsChosenWithoutADraw()
    {
        var picked = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var other = DramaFixtures.MakeStorylet("wife.other", interest: "99", roles: [DramaFixtures.Role("wife")]);

        var result = Select([picked, other], picked: "wife.socialize");

        Assert.Equal("wife.socialize", result.Storylet.Id);
        Assert.Empty(result.Draws);
    }

    [Fact]
    public void Select_NoCandidatesFailsWithSEL001()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Select([]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void RequireResult_EmptyOutcome_ReportsItsOriginalCandidates()
    {
        var blocked = DramaFixtures.MakeStorylet(
            "wife.original-blocked", preconditions: "false", roles: [DramaFixtures.Role("wife")]);
        var outcome = TrySelect([blocked]);

        Assert.Null(outcome.Result);
        var error = Assert.Throws<DramaConfigurationException>(() => StoryletSelector.RequireResult(outcome));

        Assert.Equal("DRAMA-SEL-001", error.Code);
        Assert.Contains("'wife.original-blocked' failed [preconditions]", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RequireResult_SelectedOutcome_ReturnsTheSameResult()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.moment", roles: [DramaFixtures.Role("wife")]);
        var outcome = TrySelect([storylet]);

        Assert.NotNull(outcome.Result);
        Assert.Same(outcome.Result, StoryletSelector.RequireResult(outcome));
    }

    [Fact]
    public void Select_IsDeterministicForTheSameSeed()
    {
        var storylets = new[]
        {
            DramaFixtures.MakeStorylet("wife.a", interest: "10", roles: [DramaFixtures.Role("wife")]),
            DramaFixtures.MakeStorylet("wife.b", interest: "20", roles: [DramaFixtures.Role("wife")]),
            DramaFixtures.MakeStorylet("wife.c", interest: "30", roles: [DramaFixtures.Role("wife")]),
        };

        var first = Select(storylets, seed: 7);
        var second = Select(storylets, seed: 7);

        Assert.Equal(first.Storylet.Id, second.Storylet.Id);
        Assert.Equal(first.Draws, second.Draws);
        Assert.Equal(first.Report.Candidates.Select(row => row.Salience), second.Report.Candidates.Select(row => row.Salience));
    }

    [Fact]
    public void ClosedPair_AfterAnEncounter_ReservesTheEligibleRouteAndDisplacesRivals()
    {
        var route = DramaFixtures.MakeStorylet(
            "brief.slip-away.hungry",
            tags: ["content:route", "agenda:conceal", "content:relocation"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "999");

                var outcome = ClosedPairSelect([route, ordinary]);

        Assert.Contains(
            outcome.Report.Candidates,
            candidate => candidate.StoryletId == "brief.slip-away.hungry");
        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.RouteReservedFailure, StringComparer.Ordinal));
    }

    [Fact]
    public void ClosedPair_BeforeAnyEncounter_DoesNotReserveTheRoute()
    {
        var route = DramaFixtures.MakeStorylet(
            "brief.slip-away.hungry",
            tags: ["content:route", "agenda:conceal", "content:relocation"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "999");

        var outcome = ClosedPairSelect([route, ordinary], hasPriorEncounter: false);

        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.RouteReservedFailure, StringComparer.Ordinal));
    }

    [Fact]
    public void ClosedPair_WhenRouteIsIneligible_DoesNotPromoteIt()
    {
        var route = DramaFixtures.MakeStorylet(
            "brief.slip-away.hungry",
            tags: ["content:route", "agenda:conceal", "content:relocation"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "false",
            interest: "10");
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "10");

        var outcome = ClosedPairSelect([route, ordinary]);

        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.RouteReservedFailure, StringComparer.Ordinal));
        Assert.Contains(
            outcome.Report.Candidates,
            candidate => candidate.StoryletId == "brief.slip-away.hungry" && !candidate.Eligible);
    }

    [Fact]
        public void ClosedPair_WhenCoverIsEligible_D588OwnsTheBeat_AndTheClosedPairReservationDoesNotStealIt()
    {
        var cover = DramaFixtures.MakeStorylet(
            "cover.pair.take",
            tags: ["content:route", "agenda:conceal", "content:concealment"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "10");

        var outcome = ClosedPairSelect([cover, ordinary]);
        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.CoverStarterFailure, StringComparer.Ordinal));
        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.RouteReservedFailure, StringComparer.Ordinal));
    }

    [Fact]
        public void OpenEncounter_AnotherSuitorsRouteIsNotEligible()
        {
            var openAct = DramaFixtures.MakeStorylet(
                "act.gaze",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "10",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number})"],
                contract: new StoryletContract([], [], "stop at the act", []));
            var otherRoute = DramaFixtures.MakeStorylet(
                "brief.slip-away.escaping",
                tags: ["content:route", "agenda:conceal", "content:relocation"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", "agent(other).affect.arousal >= 50", order: 1)],
                preconditions: "true",
                interest: "999",
                effects: ["fact('slipped-away', {a: wife, b: other, how: 'unnoticed'}, channel: 'Public')"]);
            var agents = new List<AgentRuntime>
        {
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other", arousal: 0m),
                DramaFixtures.Agent("sam", "other2", arousal: 100m),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
            };
            var state = DramaFixtures.State(agents: agents);
            var view = DramaFixtures.View(state);
            var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                OtherAgentId = "dean",
                ActKind = "private",
                ActBudget = 0,
                ActsLanded = 1,
                OpenActCode = null,
            };

            var outcome = StoryletSelector.TrySelect(
                Request([openAct, otherRoute], agents) with { Scene = scene });

            Assert.True(
                outcome.Report.Candidates.Any(candidate =>
                    candidate.StoryletId == "brief.slip-away.escaping"
                    && !candidate.Eligible
                    && candidate.Failed.Contains("route:not-the-open-pair", StringComparer.Ordinal)),
                string.Join("\n", outcome.Report.Candidates.Select(candidate =>
                    $"{candidate.StoryletId}: eligible={candidate.Eligible} bindings=[{string.Join(",", candidate.Bindings.Select(pair => $"{pair.Key}={pair.Value}"))}] failed=[{string.Join(",", candidate.Failed)}]")));
        }

        [Fact]
        public void ClosedPair_WhenTwoOtherMenArePresent_ReservesOnlyTheScenePairsRoute()
        {
            var sceneRoute = DramaFixtures.MakeStorylet(
                "brief.slip-away",
                tags: ["content:route", "agenda:conceal", "content:relocation"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "10");
            var otherRoute = DramaFixtures.MakeStorylet(
                "brief.slip-away.escaping",
                tags: ["content:route", "agenda:conceal", "content:relocation"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other2", order: 1)],
                preconditions: "true",
                interest: "999");
            var ordinary = DramaFixtures.MakeStorylet(
                "wife.socialize",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "10");
            var agents = new List<AgentRuntime>
            {
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("sam", "other2"),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
            };

            var outcome = ClosedPairSelect(
                [sceneRoute, otherRoute, ordinary],
                agents: agents,
                otherAgentId: "dean");

            Assert.True(
                            outcome.Report.Candidates.Any(candidate =>
                                candidate.StoryletId == "brief.slip-away"
                                && candidate.Bindings.TryGetValue("other", out var otherId)
                                && string.Equals(otherId, "dean", StringComparison.Ordinal)),
                            string.Join("\n", outcome.Report.Candidates.Select(candidate =>
                                $"{candidate.StoryletId}: eligible={candidate.Eligible} bindings=[{string.Join(",", candidate.Bindings.Select(pair => $"{pair.Key}={pair.Value}"))}] failed=[{string.Join(",", candidate.Failed)}]")));
            Assert.Contains(
                outcome.Report.Candidates,
                candidate => candidate.StoryletId == "brief.slip-away.escaping");
        }

        private static SelectionOutcome ClosedPairSelect(
        IReadOnlyList<StoryletEntry> storylets,
            bool hasPriorEncounter = true,
            IReadOnlyList<AgentRuntime>? agents = null,
            string? otherAgentId = null)
    {
            agents ??= DramaFixtures.DefaultAgents();
        var warmAgents = agents.Select(agent =>
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = 80m,
                    ["sex.libido"] = 80m,
                    ["disposition.receptivity"] = 70m,
                };
                return agent with { Dims = dims };
            }
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                {
                    ["affect.arousal"] = 80m,
                    ["need.sexual"] = 80m,
                    ["sex.libido"] = 80m,
                };
                return agent with { Dims = dims };
            }
            return agent;
        }).ToList();
        agents = warmAgents;
        var routeFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("closed-before-route", SceneBoundary.CloseFactType, 1,
                ("a", "becky"), ("b", "dean"), ("scene", 1m)),
            DramaFixtures.MakeFact("pre-advance", "advance-started", 2,
                ("a", "dean"), ("b", "becky")),
        };
        for (var beat = 0; beat < 7; beat++)
        {
            routeFacts.Add(new Fact(
                $"party-beat-{beat}",
                "scene-beat",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["code"] = "world.join-the-party",
                },
                "Engine",
                "Public",
                true,
                3 + beat,
                20 + beat,
                false,
                null,
                null));
        }
        var candidates = storylets.ToList();
        var state = DramaFixtures.State(
            agents: agents,
            dyads:
            [
                DramaFixtures.Dyad("becky", "dean", attraction: 80m),
            ],
            facts: routeFacts);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
        {
            Encounter = hasPriorEncounter ? new EncounterIdentity(1, false, 1) : EncounterIdentity.None,
                OtherAgentId = otherAgentId,
        };

        return StoryletSelector.TrySelect(Request(candidates, agents) with { Scene = scene });
    }

    private static IReadOnlyList<AgentRuntime> AgentsWithIntimacy(decimal intimacy)
    {
        var wife = DramaFixtures.Agent("becky", "wife");
        var dims = new SortedDictionary<string, decimal>(wife.Dims, StringComparer.Ordinal)
        {
            ["need.intimacy"] = intimacy,
        };

        return
        [
            wife with { Dims = dims },
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        ];
    }

    private static SelectionResult Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null,
        IReadOnlyList<TendencyBundleEntry>? tendencies = null,
        SessionSettings? settings = null,
        IntensityWindow? window = null,
        string? picked = null,
        IReadOnlyDictionary<string, Cooldown>? cooldowns = null,
        decimal tendencyInfluenceCap = 1m,
        ulong seed = 42UL,
        int clockMinute = 300,
        int stepIndex = 1,
        int selectDrawIndex = 0)
        => StoryletSelector.Select(Request(
            storylets,
            agents,
            boundaries,
            tendencies,
            settings,
            window,
            picked,
            cooldowns,
            tendencyInfluenceCap,
            seed,
            clockMinute,
            stepIndex,
            selectDrawIndex));

    private static SelectionOutcome TrySelect(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime>? agents = null)
        => StoryletSelector.TrySelect(Request(storylets, agents));

    private static SelectionRequest Request(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null,
        IReadOnlyList<TendencyBundleEntry>? tendencies = null,
        SessionSettings? settings = null,
        IntensityWindow? window = null,
        string? picked = null,
        IReadOnlyDictionary<string, Cooldown>? cooldowns = null,
        decimal tendencyInfluenceCap = 1m,
        ulong seed = 42UL,
        int clockMinute = 300,
        int stepIndex = 1,
        int selectDrawIndex = 0)
    {
        var cast = agents is null ? DramaFixtures.DefaultAgents() : agents;
        var state = DramaFixtures.State(
            agents: cast,
            cooldowns: cooldowns,
            clockMinute: clockMinute,
            stepIndex: stepIndex);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);
        var cooldownMap = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal);
        if (cooldowns is not null)
        {
            foreach (var pair in cooldowns)
            {
                cooldownMap[pair.Key] = pair.Value;
            }
        }

        return new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            cooldownMap,
            boundaries is null ? Array.Empty<BoundaryRuleEntry>() : boundaries,
            tendencies is null ? Array.Empty<TendencyBundleEntry>() : tendencies,
            settings is null ? DramaFixtures.Settings() : settings,
            tendencyInfluenceCap,
            window is null ? new IntensityWindow(1, 5) : window,
            DramaFixtures.ScenarioId,
            picked,
            stepIndex,
            seed,
            selectDrawIndex,
            0,
            DramaFixtures.Locations(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy());
    }
}
