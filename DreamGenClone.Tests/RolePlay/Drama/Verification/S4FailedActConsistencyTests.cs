using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// D-379 S4 (2026-12-15): FAILED-ACT CONSISTENCY. On a ladder or finish beat, a render that misses the selected act's
/// defining must-include or mechanics clause is a wrong act, not an ordinary Commitment deviation: the repair loop
/// promotes it to the named <see cref="VerificationClass.ActDefining"/> class, which is always RejectStep independent of
/// the configured Commitment policy. A wrong-act render is therefore rejected before any act-in-progress/intimacy-step/
/// finish/scene-close is committed; attempts are diagnostics only and do not move ladder history. Ordinary non-act beats
/// keep the configured Commitment policy, and a genuine boundary/limit/consent rejection stays a rejection.
/// </summary>
public sealed class S4FailedActConsistencyTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public async Task LadderWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation()
    {
        var storylet = LoadStorylet("act.bare-skin").Payload;
        var defining = storylet.Contract.MustInclude[0];
        var physical = ContractBuilder.PhysicalClause(storylet, storylet.Mechanics);
        var contract = Contract("becky", defining, physical);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "act.bare-skin");
        var definingClauses = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Contains(defining, definingClauses);
        Assert.Contains(physical, definingClauses);

        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"the must-include clause '{physical}' was missed: the prose staged a different act."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], definingClauses);

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Contains(VerificationClass.ActDefining, rejected.Violations.Select(v => v.Class));
        Assert.Contains("[ActDefining]", rejected.Message, StringComparison.Ordinal);
        // The classification is unconditional: the policy entry for Commitment was AcceptWithDeviation.
        Assert.Equal(
            VerifierAction.AcceptWithDeviation,
            VerificationClasses.ActionFor(PermissivePolicy(), VerificationClass.Commitment));
    }

    [Fact]
    public async Task FinishWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation()
    {
        var storylet = LoadStorylet("finish.him").Payload;
        var defining = storylet.Contract.MustInclude[0];
        var physical = ContractBuilder.PhysicalClause(storylet, storylet.Mechanics);
        var contract = Contract("becky", defining, physical, "She is a willing participant — this is not done to her, she is in it.");
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "finish.him");
        var definingClauses = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Contains(defining, definingClauses);
        Assert.Contains(physical, definingClauses);

        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"the must-include clause '{physical}' was missed: the page staged another act."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], definingClauses);

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Contains(VerificationClass.ActDefining, rejected.Violations.Select(v => v.Class));
        Assert.Contains("[ActDefining]", rejected.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rejection_WritesNoActInProgressOrIntimacyStepOrFinishFact()
    {
        var storylet = LoadStorylet("act.kiss");
        var defining = storylet.Payload.Contract.MustInclude[0];
        var verification = VerificationResponse(
            "mustIncludeMissing",
            $"the must-include clause '{defining}' was missed: the prose staged a different act.");
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: DramaFixtures.LivingRoom,
                    characterDefinitionId: "char.becky"),
                DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.LivingRoom,
                    characterDefinitionId: "char.dean"),
                DramaFixtures.Agent(Husband, "husband", control: AgentControl.Operator, location: DramaFixtures.Kitchen,
                    characterDefinitionId: "char.ken"),
            ],
            facts:
            [
                DramaFixtures.MakeFact("lovers-before", "lovers-before", 0,
                    ("a", Wife), ("b", Other)),
            ],
            clockMinute: 0,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAndPolicyAsync(
            maxRepairs: 0,
            storylets: [storylet],
            head: head,
            policy: PermissivePolicy(),
            factTypes: [],
            responses: [DramaStepHarness.RenderText, DramaStepHarness.RenderText, verification]);
        harness.Completion.UseScene(
            "<public>She lets her look linger on him across the room, and neither of them looks away while the party goes on.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        Assert.Contains("[ActDefining]", result.FailureMessage, StringComparison.Ordinal);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, harness.Head.StepIndex);
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == ActContinuity.InProgressFactType);
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == "intimacy-step");
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == "finish");
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
    }

    [Fact]
    public async Task Rejection_DoesNotCloseThePreviouslyOpenActOrAdvanceLadderHistory()
    {
        var storylet = LoadStorylet("act.bare-skin");
        var defining = storylet.Payload.Contract.MustInclude[0];
        var verification = VerificationResponse(
            "mustIncludeMissing",
            $"the must-include clause '{defining}' was missed: the prose staged a different act.");

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", 0,
                ("a", Wife), ("b", Other), ("loc", DramaFixtures.LivingRoom), ("scene", 1m)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("step-1", "intimacy-step", 0,
                ("a", Wife), ("b", Other), ("code", "1a"), ("scene", 1m)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("act-1", ActContinuity.InProgressFactType, 0,
                ("a", Wife), ("b", Other), ("code", "1a"), ("what", "the look that lingers"),
                ("started", 1m), ("scene", 1m)) with { StepIndex = 1 },
            DramaFixtures.MakeFrameFact("frame", 1, DramaFixtures.LivingRoom, situationKind: ActSituationKind.Brief, stepIndex: 1),
        };
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: DramaFixtures.LivingRoom, characterDefinitionId: "char.becky"),
                DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.LivingRoom, characterDefinitionId: "char.dean"),
                DramaFixtures.Agent(Husband, "husband", control: AgentControl.Operator, location: DramaFixtures.Kitchen,
                    characterDefinitionId: "char.ken"),
            ],
            facts: facts,
            dyads: [DramaFixtures.Dyad(Wife, Other)],
            clockMinute: 0,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAndPolicyAsync(
            maxRepairs: 0,
            storylets: [storylet],
            head: head,
            policy: PermissivePolicy(),
            factTypes: [],
            responses: [DramaStepHarness.RenderText, DramaStepHarness.RenderText, verification]);
        harness.Completion.UseScene(
            "<public>His hands move over her bare skin and he maps every inch of her while the room stays quiet.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        Assert.Contains("[ActDefining]", result.FailureMessage, StringComparison.Ordinal);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, head.StepIndex);
        var open = ActContinuity.Open(replay.State.Facts, Wife, Other);
        Assert.NotNull(open);
        Assert.Equal("1a", open!.Code);
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == ActContinuity.ClosedFactType);
        Assert.DoesNotContain(replay.State.Facts, fact =>
            fact.FactTypeId == "intimacy-step" && fact.Args.TryGetValue("code", out var code) && code as string == "2a");
        Assert.Single(replay.State.Facts, fact => fact.FactTypeId == "intimacy-step");
    }

    [Fact]
    public void Attempts_AreDiagnosticsOnly_AndDoNotCountAsLandedActs()
    {
        // An attempt-only ladder state: no landed rung, no open act, no landed count.
        var attemptFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", 0,
                ("a", Wife), ("b", Other), ("loc", DramaFixtures.LivingRoom), ("scene", 1m)) with { StepIndex = 1 },
            DramaFixtures.MakeFact("attempt", "intimacy-attempt", 0,
                ("a", Wife), ("b", Other), ("code", "5a"), ("scene", 1m)) with { StepIndex = 1 },
        };
        var state = DramaFixtures.State(facts: attemptFacts, stepIndex: 1);

        Assert.Equal(0, DramaStepOrchestrator.ActsLandedInKind(state, sceneNumber: 1, "brief", new Dictionary<int, string>()));
        Assert.Null(ActContinuity.Open(state.Facts, Wife, Other));

        // The selector's ladder gate must not read the attempt as a recorded rung: a lower-band act is not refused as
        // `ladder:down`, and the same-code act is not refused as `ladder:repeat`.
        var lowerBand = SelectGaze(attemptFacts, attemptCode: "5a");
        Assert.True(lowerBand.Eligible, string.Join(",", lowerBand.Failed));
        var sameBand = SelectGaze(attemptFacts, attemptCode: "1a");
        Assert.True(sameBand.Eligible, string.Join(",", sameBand.Failed));
    }

    [Fact]
    public async Task OrdinaryNonActBeat_CommitmentAcceptWithDeviation_BehaviorUnchanged()
    {
        var storylet = LoadStorylet("wife.seek-attention").Payload;
        var clause = storylet.Contract.MustInclude[0];
        var contract = Contract("becky", clause);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "wife.seek-attention");
        var definingClauses = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Empty(definingClauses);

        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"the must-include clause '{clause}' was missed: a soft social deviation."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], definingClauses);

        Assert.True(
            outcome is RepairOutcome.AcceptedWithDeviation,
            outcome is RepairOutcome.Rejected rejectedForMessage
                ? rejectedForMessage.Message
                : outcome.ToString());
        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        var acceptedViolation = Assert.Single(accepted.Violations);
        Assert.Equal(VerificationClass.Commitment, acceptedViolation.Class);
        Assert.Equal(
            VerifierAction.AcceptWithDeviation,
            VerificationClasses.ActionFor(PermissivePolicy(), acceptedViolation.Class));
        Assert.DoesNotContain(accepted.Violations, item => item.Class == VerificationClass.ActDefining);
    }

    [Fact]
    public void D367_CommitmentClauseMiss_StillRejectsTheRungCorrectly()
    {
        var storylet = LoadStorylet("act.gaze").Payload;
        var own = storylet.Contract.MustInclude;
        var attempt = new VerificationRecord(
            1,
            Pass: false,
            [
                new VerificationViolation(
                    DeterministicVerifier.SceneAgentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustIncludeMissing,
                        $"the must-include clause '{own[0]}' was missed: the act was not on the page.")),
            ]);

        Assert.False(RungEarned.Of(proseVerified: false, [attempt], own));
        Assert.False(RungEarned.ActStaged(attempt.Violations, own));
    }

    [Fact]
    public async Task D161_InjectedOpenCommitmentClause_DoesNotVetoRung()
    {
        var storylet = LoadStorylet("act.gaze").Payload;
        const string injected = "The appointment is still coming: Becky promised Dean - \"go up now and she will follow to the room\".";
        var clauses = new List<string>(storylet.Contract.MustInclude) { injected };
        var contract = Contract("becky", [.. storylet.Contract.MustInclude, injected]);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "act.gaze");
        var definingClauses = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.DoesNotContain(injected, definingClauses);

        var attempt = new VerificationRecord(
            1,
            Pass: false,
            [
                new VerificationViolation(
                    DeterministicVerifier.SceneAgentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustIncludeMissing,
                        $"the must-include clause '{injected}' was missed: the appointment was missed.")),
            ]);
        var rungOwned = DramaStepOrchestrator.RungOwnedClauses(clauses, [injected]);
        Assert.True(RungEarned.Of(proseVerified: false, [attempt], rungOwned));

        var violation = new VerificationViolation(
            DeterministicVerifier.SceneAgentId,
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"the must-include clause '{injected}' was missed: the appointment was missed."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], definingClauses);
        Assert.True(
            outcome is RepairOutcome.AcceptedWithDeviation,
            outcome is RepairOutcome.Rejected rejectedForMessage
                ? rejectedForMessage.Message
                : outcome.ToString());
    }

    [Fact]
    public void D382_PromotedFinish_StillOwnsSpentBrief_WhenActDefiningClausesArePresent()
    {
        var finishStorylet = LoadStorylet("finish.him").Payload;
        var finishDefining = finishStorylet.Contract.MustInclude[0];
        var definition = ActDefiningClauses.Of(
            finishStorylet,
            [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky", mustInclude: [finishDefining]))]);
        Assert.Contains(finishDefining, definition);

        var act = DramaFixtures.MakeStorylet(
            "act.manual.her",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3c', scene: world.scene.number})"],
            contract: new StoryletContract([], [], "stop at the act", []));
        var finish = DramaFixtures.MakeStorylet(
            "finish.manual.her",
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            contract: new StoryletContract([finishDefining], [], "stop at the finish", []));

        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen),
        };
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", 100,
                ("a", Wife), ("b", Other), ("scene", 1m)),
            DramaFixtures.MakeFact("step", "intimacy-step", 110,
                ("a", Wife), ("b", Other), ("code", "3b"), ("scene", 1m)),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts, clockMinute: 120, stepIndex: 3);
        var view = DramaFixtures.View(state);
        var storylets = new List<StoryletEntry> { act, finish };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            BeatsInScene = 4,
            LadderDepth = 1,
            ActKind = "brief",
            ActBudget = 2,
            ActFinishAllowed = true,
            ActsLanded = 2,
            FinishPending = true,
            OpenActCode = "3c",
        };

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            4,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene));

        Assert.Equal("finish.manual.her", outcome.Result!.Storylet.Id);
        Assert.True(outcome.Result.Budget!.FinishPromoted);
    }

    [Fact]
    public async Task GenuineBoundaryLimitConsent_RemainsARejection()
    {
        var storylet = LoadStorylet("act.gaze").Payload;
        var defining = storylet.Contract.MustInclude[0];
        var contract = Contract("becky", defining);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "act.gaze");
        var definingClauses = ActDefiningClauses.Of(storylet, plan.Positions);

        var boundary = DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.s4", "cuckold");
        var planWithRule = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "act.gaze");
        var prompt = Prompt("becky");
        var render = new ScriptedRenderClient(
            "<public>She looks at him and a cuckold's smile plays at her mouth.</public>",
            DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient();
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());
        var request = new RepairRequest(
            "session-1",
            planWithRule,
            [new RepairPosition.Engine(planWithRule.Positions[0], prompt)],
            DramaVerifyFixtures.Presence(),
            [boundary],
            PermissivePolicy(boundary: VerifierAction.RejectStep),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene(),
            ActDefiningClauses: definingClauses);

        var outcome = await loop.RunAsync(request);

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-BND-001", rejected.Code);
        Assert.Contains(rejected.Violations, violation => violation.Class == VerificationClass.Boundary);
        Assert.DoesNotContain(rejected.Violations, violation => violation.Class == VerificationClass.ActDefining);
    }

    [Fact]
    public async Task NewActMustNot_OnFinish_PromotesToActDefiningBeforeMustNotCorroboration()
    {
        var storylet = LoadStorylet("finish.him").Payload;
        var open = new OpenAct(Wife, Other, "1g", "grinding against him clothed", StartedStep: 6, Scene: 1);
        var openClause = ContractBuilder.OpenActAroundClause(open);
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: [openClause],
            mustNot: [ContractBuilder.NewActProhibition],
            covertActionIds: ["touch"],
            wordMin: 1,
            wordMax: 500);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "finish.him");
        var defining = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Contains(openClause, defining);
        Assert.Contains(ContractBuilder.NewActProhibition, defining);

        // The model reports the "a new act starting" prohibition as mustNotPresent. It is an absence the deterministic
        // matcher cannot corroborate, so before this correction MustNotDeviations would drop it. The defining clause must
        // win first (session 1e56d413 step 7).
        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustNotPresent,
                $"the must-not clause '{ContractBuilder.NewActProhibition}' was present: the page started another act."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], defining);

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Contains(VerificationClass.ActDefining, rejected.Violations.Select(v => v.Class));
        Assert.Contains("[ActDefining]", rejected.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidOralOpenActFinish_IsNotRejectedByTheActDefiningGuard()
    {
        var storylet = LoadStorylet("finish.him").Payload;
        var open = new OpenAct(Wife, Other, "5a", "her mouth on him", StartedStep: 6, Scene: 1);
        var openClause = ContractBuilder.OpenActAroundClause(open);
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: [storylet.Contract.MustInclude[0], openClause],
            mustNot: [ContractBuilder.NewActProhibition],
            covertActionIds: ["touch"],
            wordMin: 1,
            wordMax: 500);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "finish.him");
        var defining = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Contains(openClause, defining);
        Assert.Contains(ContractBuilder.NewActProhibition, defining);

        // A valid finish on an oral open act has no violation. The expanded defining set must not turn a clean pass
        // into a rejection; the existing FinishOutcomeSpaceTests keep In Mouth Swallow reachable after oral.
        var outcome = await RunLoop(plan, PermissivePolicy(), [], defining);

        Assert.IsType<RepairOutcome.Passed>(outcome);
    }

    [Fact]
    public async Task UncorroboratedNonActMustNot_IsPersistedOnTheAttempt()
    {
        var storylet = LoadStorylet("wife.seek-attention").Payload;
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustNot: ["a kiss"],
            covertActionIds: ["touch"],
            wordMin: 1,
            wordMax: 500);
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract)], storyletId: "wife.seek-attention");
        var defining = ActDefiningClauses.Of(storylet, plan.Positions);
        Assert.Empty(defining);

        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustNotPresent,
                $"the must-not clause 'a kiss' was present: a soft social over-call."));
        var outcome = await RunLoop(plan, PermissivePolicy(), [violation], defining);

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        var attempt = Assert.Single(passed.Attempts);
        Assert.NotNull(attempt.DiscardedMustNots);
        var discarded = Assert.Single(attempt.DiscardedMustNots!);
        Assert.Contains("a kiss", discarded.Evidence, StringComparison.Ordinal);
        // The audit is part of the serialized VerificationJson attempts, not a debug-only event.
        var json = JsonSerializer.Serialize(passed.Attempts, DramaJson.Options);
        Assert.Contains("discardedMustNots", json, StringComparison.Ordinal);
        Assert.Contains("mustNotPresent", json, StringComparison.Ordinal);
    }

    // ── direct repair-loop helper and scripted doubles ────────────────────────────────────────────────────────────

    private static async Task<RepairOutcome> RunLoop(
        StepPlan plan,
        VerifierPolicy policy,
        IReadOnlyList<VerificationViolation> violations,
        IReadOnlyList<string>? definingClauses)
    {
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient([.. violations]);
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());
        var request = new RepairRequest(
            "session-1",
            plan,
            [new RepairPosition.Engine(plan.Positions[0], Prompt("becky"))],
            DramaVerifyFixtures.Presence(),
            [],
            policy,
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene(),
            ActDefiningClauses: definingClauses);
        return await loop.RunAsync(request);
    }

    private static BeatContract Contract(string agentId, params string[] mustInclude)
        => DramaVerifyFixtures.Contract(
            agentId,
            mustInclude: mustInclude,
            covertActionIds: ["touch"],
            wordMin: 1,
            wordMax: 500);

    private static RenderRequest Prompt(string agentId)
        => new(
            "session-1",
            "step-1",
            agentId,
            "You are Becky. Answer with tagged channels only.",
            "Write the moment where the selected act happens.",
            "You sit at the green table with Dean; Ken is across the room.",
            DramaVerifyFixtures.Format);

    private static VerifierPolicy PermissivePolicy(
        VerifierAction commitment = VerifierAction.AcceptWithDeviation,
        VerifierAction boundary = VerifierAction.RejectStep)
    {
        var perClass = new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal);
        foreach (var value in Enum.GetValues<VerificationClass>())
        {
            perClass[VerificationClasses.Name(value)] = VerifierAction.RejectStep;
        }

        perClass[nameof(VerificationClass.Commitment)] = commitment;
        perClass[nameof(VerificationClass.Boundary)] = boundary;
        perClass[nameof(VerificationClass.Presence)] = VerifierAction.AcceptWithDeviation;
        perClass[nameof(VerificationClass.Style)] = VerifierAction.AcceptWithDeviation;
        perClass[nameof(VerificationClass.Tempo)] = VerifierAction.AcceptWithDeviation;
        return new VerifierPolicy(
            0,
            perClass,
            new DeterministicVerifierSettings(
                WordBandTolerancePercent: 50,
                AbsentNameCheck: false,
                CovertLeakCheck: false,
                MustIncludeTermCheck: false,
                MustNotTermCheck: false));
    }

    private static string VerificationResponse(string kind, string evidence)
        => JsonSerializer.Serialize(new
        {
            violations = new[]
            {
                new { agentId = "becky", @class = "Commitment", kind, evidence },
            },
        });

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static EligibilityCandidate SelectGaze(IReadOnlyList<Fact> facts, string attemptCode)
    {
        var stateFacts = facts.Select(fact =>
            string.Equals(fact.FactTypeId, "intimacy-attempt", StringComparison.Ordinal)
                ? fact with
                {
                    Args = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
                    {
                        ["code"] = attemptCode,
                    },
                }
                : fact).ToList();
        var state = DramaFixtures.State(agents: WarmAgents(), facts: stateFacts, clockMinute: 100, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var storylets = new List<StoryletEntry> { LoadStorylet("act.gaze") };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(1, true, 1),
            BeatsInScene = 1,
            LadderDepth = 1,
            ActKind = "brief",
            ActBudget = 2,
            ActFinishAllowed = true,
            ActsLanded = 0,
        };
        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            WarmAgents(),
            IntentionCalculator.Compute(WarmAgents(), storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            3,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene));
        return outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.gaze");
    }

    private static List<AgentRuntime> WarmAgents()
        =>
        [
            DramaFixtures.Agent(Wife, "wife", arousal: 70m, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Other, "other", arousal: 60m, location: DramaFixtures.LivingRoom),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen),
        ];

    private sealed class ScriptedRenderClient : IDramaRenderClient
    {
        private const string SceneText =
            "<public>The room settles into the moment before anyone speaks, and her hand rests on the green felt while nobody moves.</public>";

        private readonly Queue<string> _texts;

        internal ScriptedRenderClient(params string[] texts)
        {
            _texts = new Queue<string>(texts);
        }

        public Task<RenderCallResult> RenderAsync(RenderRequest prompt, CancellationToken cancellationToken = default)
        {
            if (string.Equals(prompt.AgentId, RepairLoop.SceneAgentId, StringComparison.Ordinal))
            {
                var call = Call(prompt, "scene-call-1");
                var parsed = ChannelParser.Parse(SceneText, prompt.Format);
                if (parsed is ChannelParseResult.Fail failure)
                {
                    return Task.FromResult<RenderCallResult>(
                        new RenderCallResult.ParseFailed(failure.Errors, SceneText, call));
                }

                var channels = ((ChannelParseResult.Ok)parsed).Channels;
                return Task.FromResult<RenderCallResult>(
                    new RenderCallResult.Rendered(RenderRecord.From(prompt.AgentId, channels, [call.CallId]), SceneText, call));
            }

            if (_texts.Count == 0)
            {
                throw new InvalidOperationException("The render script has no response left.");
            }

            var raw = _texts.Dequeue();
            var positionCall = Call(prompt, "render-call-1");
            var parse = ChannelParser.Parse(raw, prompt.Format);
            if (parse is ChannelParseResult.Fail positionFailure)
            {
                return Task.FromResult<RenderCallResult>(
                    new RenderCallResult.ParseFailed(positionFailure.Errors, raw, positionCall));
            }

            var positionChannels = ((ChannelParseResult.Ok)parse).Channels;
            return Task.FromResult<RenderCallResult>(
                new RenderCallResult.Rendered(
                    RenderRecord.From(prompt.AgentId, positionChannels, [positionCall.CallId]), raw, positionCall));
        }

        private static DramaLlmCallRecord Call(RenderRequest prompt, string callId)
            => new(
                callId,
                prompt.SessionId,
                prompt.StepId,
                "DramaRender",
                "render",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                "{}",
                null,
                5,
                DateTime.UtcNow,
                null);
    }

    private sealed class ScriptedVerifierClient : IDramaVerifierClient
    {
        private readonly Queue<VerificationViolation[]> _verdicts;

        internal ScriptedVerifierClient(params VerificationViolation[][] verdicts)
        {
            _verdicts = new Queue<VerificationViolation[]>(verdicts);
        }

        public Task<VerifierCallResult> VerifyAsync(VerifierRequest request, CancellationToken cancellationToken = default)
        {
            if (_verdicts.Count == 0)
            {
                _verdicts.Enqueue([]);
            }

            var call = new DramaLlmCallRecord(
                "verifier-call-1",
                request.SessionId,
                request.StepId,
                "DramaVerifier",
                "verifier",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                "{}",
                null,
                3,
                DateTime.UtcNow,
                null);
            return Task.FromResult(new VerifierCallResult(_verdicts.Dequeue(), [call], 1));
        }
    }

    private sealed class RecordingDebugSink : IRolePlayDebugEventSink
    {
        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
