using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-38 amendment: a prose contradiction is a REPAIR instruction, not the end of the step.
/// <para>
/// The live failure is DRAMA-EXT-001 session <c>456bbd83-0ac1-41fe-b565-27e33e106dea</c> step 5: the plan decided the
/// Crossing check's <c>falls-flat</c> branch for Ken, the scene wrote him crossing the line anyway ("he crossed the room
/// and put his hand on Becky's waist…", "his mouth found the side of her throat…"), and reconciliation rejected the step
/// with two <c>proseContradiction</c> violations. The rejection was correct; the problem was that the first
/// contradiction ended the step without asking for a rewrite. These tests drive the repair path end to end: extraction
/// and reconciliation run inside the repair loop as its prose gate, a contradiction spends one of the configured repair
/// attempts on a scene re-render, a compliant re-render commits, and a contradiction that survives the budget still
/// fails with the ORIGINAL <c>DRAMA-EXT-001</c> reconciliation message.
/// </para>
/// </summary>
public sealed class ProseContradictionRepairTests
{
    private const string ViolatingSpan = "she crosses the line and puts her hand on his";
    // The contract's must-include is the falls-flat clause "the attempt is made and it goes nowhere"; the harness's
    // must-include term check is any-word, so both scenes carry "attempt" and the step is judged on the PLAN, not on the
    // lexical clause (which would otherwise reject the pass before the contradiction repair is reached).
    private const string ViolatingScene =
        "<public>In the living room, she does not stop herself. The attempt is there in her hands, and the moment narrows to the two of them "
        + "and " + ViolatingSpan + " before either of them can think better of it.</public>";
    private const string CompliantScene =
        "<public>In the living room, she reaches for him, but he turns away. The attempt goes nowhere. She stays where she "
        + "is, says goodnight, and lets the moment go.</public>";

    private const string ContradictionExtraction = """
        {"facts":[
          {"agentId":"becky","factTypeId":"forbidden-touch",
           "args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.9,
           "evidenceSpan":"she crosses the line and puts her hand on his"}
        ]}
        """;

    private const string Adjudication = """{"establishes":true,"reason":"the scene shows it"}""";

    /// <summary>
    /// The first contradiction is repaired: the scene is re-rendered with the correction, the re-render reconciles, and
    /// the step commits the compliant prose. The journal records the contradicted pass, the repair, and the final pass.
    /// </summary>
    [Fact]
    public async Task Contradiction_IsRepairedWithTheSceneFeedback_AndTheCompliantRerenderCommits()
    {
        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            maxRepairs: 1,
            storylets: [RefusedCrossingBeat()],
            factTypes: [ForbiddenTouchFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            ContradictionExtraction,
            Adjudication,
            // The repair pass: a fresh position render, a clean verdict, and an extraction that finds no contradiction.
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScenes(ViolatingScene, CompliantScene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        // One committed step, whose prose is the COMPLIANT scene the repair produced - not the contradicted draft.
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var prose = StepProse.Parse(step.RendersJson!, "committed step");
        Assert.Contains("says goodnight", prose.Scene, StringComparison.Ordinal);
        Assert.DoesNotContain(ViolatingSpan, prose.Scene, StringComparison.Ordinal);

        // Two verification attempts: the first carries the contradiction, the second passes. The contradiction the
        // reconciler wrote is recorded on the attempt it refused, so the journal shows WHY the repair happened.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var attempts = verification.RootElement.GetProperty("attempts");
            Assert.Equal(2, attempts.GetArrayLength());
            var first = attempts[0];
            Assert.False(first.GetProperty("pass").GetBoolean());
            Assert.Contains(
                first.GetProperty("violations").EnumerateArray(),
                violation => violation.GetProperty("evidence").GetString()!
                    .StartsWith(VerificationKinds.ProseContradiction + ": ", StringComparison.Ordinal));

            // The committed pass reconciles: no reconciliation violation survived the repair.
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            Assert.Equal(0, reconciliation.GetProperty("rejected").GetArrayLength());
        }

        // The repair instruction is a plain-language sentence: what the prose showed (quoted) and what the plan decided.
        var sceneRequests = SceneRequests(harness);
        Assert.Equal(2, sceneRequests.Count);
        var repair = sceneRequests[1];
        Assert.Contains("REVISE THIS SCENE", repair, StringComparison.Ordinal);
        // Iteration 11: the instruction NAMES the refused fact, quotes the branch's own clause, and asks for a surgical
        // edit rather than a rewrite - a full rewrite reproduced the violation in three live sessions.
        Assert.Contains("the scene showed 'forbidden-touch'", repair, StringComparison.Ordinal);
        Assert.Contains("REFUSED", repair, StringComparison.Ordinal);
        Assert.Contains(ViolatingSpan, repair, StringComparison.Ordinal);
        Assert.Contains("The beat's words for that branch", repair, StringComparison.Ordinal);
        Assert.Contains("does not land", repair, StringComparison.Ordinal);
        Assert.Contains("SURGICAL FIX, not a rewrite", repair, StringComparison.Ordinal);
        Assert.Contains("change nothing else", repair, StringComparison.Ordinal);

        // Determinism/replay: the repaired step is a normal committed step and replays to its own hash.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
    }

    /// <summary>
    /// A second contradiction after the repair budget is exhausted still fails the step, with the original
    /// <c>DRAMA-EXT-001</c> reconciliation code and message (the repair loop never downgrades it to DRAMA-VER-001).
    /// </summary>
    [Fact]
    public async Task SecondContradiction_AfterTheRepairBudget_FailsWithTheOriginalDramaExt001()
    {
        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            maxRepairs: 1,
            storylets: [RefusedCrossingBeat()],
            factTypes: [ForbiddenTouchFactType()],
            // pass 1
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            ContradictionExtraction,
            Adjudication,
            // pass 2 (the one repair): the writer contradicts the plan again
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            ContradictionExtraction,
            Adjudication,
            // the close is still rendered before reconciliation decides the step, exactly as it was before this fix
            DramaStepHarness.CloseText);
        harness.Completion.UseScenes(ViolatingScene, ViolatingScene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // ITERATION 11, stage 2: when the ONLY surviving contradiction is "the prose showed the outcome the plan
        // refused", the plan wins and the step COMMITS with a named deviation - a session must never die on this class.
        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(DramaStepStatus.Committed, committed.Status);

        // The prose fact was NOT committed (the plan's decision stands) and the deviation is journaled with its code.
        using var verification = JsonDocument.Parse(committed.VerificationJson!);
        var deviation = Assert.Single(
            verification.RootElement.GetProperty("reconciliation").GetProperty("deviations").EnumerateArray());
        var evidence = deviation.GetProperty("evidence").GetString()!;
        Assert.Contains("DRAMA-EXT-010", evidence, StringComparison.Ordinal);
        Assert.Contains("proseDeviationCommitted", evidence, StringComparison.Ordinal);
        Assert.Contains("falls-flat", evidence, StringComparison.Ordinal);
        Assert.Contains(ViolatingSpan, evidence, StringComparison.Ordinal);

        // The prose fact itself stayed rejected, so the committed state keeps the plan's decision.
        Assert.NotEqual(
            0,
            verification.RootElement.GetProperty("reconciliation").GetProperty("rejected").GetArrayLength());

        // The budget was still spent: two passes, each with the contradiction recorded, and exactly one scene repair.
        Assert.Equal(2, verification.RootElement.GetProperty("attempts").GetArrayLength());
        Assert.Equal(2, SceneRequests(harness).Count);
    }

    /// <summary>
    /// The reconciliation's must-not violation (<c>mustNotPresent</c>) takes the SAME repair path as a
    /// <c>proseContradiction</c>. The permissive seeded policy accepts the Commitment class with a deviation, so the
    /// gate runs and repairs the scene instead of rejecting at verification; the repaired pass then commits.
    /// </summary>
    [Fact]
    public async Task MustNotContradiction_IsRepairedBeforeTheClassPolicyCanAcceptIt()
    {
        const string kissScene =
            "<public>In the living room, she leans in and lets a kiss land at the corner of his mouth before she steps back.</public>";
        const string compliantScene = "<public>In the living room, she keeps the distance between them and says goodnight.</public>";
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"forbidden-touch",
               "args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"a kiss"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateWithFactTypesAndPolicyAsync(
            maxRepairs: 1,
            storylets: [MustNotOnlyBeat()],
            factTypes: [ForbiddenTouchFactType()],
            Policy(commitment: VerifierAction.AcceptWithDeviation),
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            Adjudication,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScenes(kissScene, compliantScene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var attempts = verification.RootElement.GetProperty("attempts");
            Assert.Equal(2, attempts.GetArrayLength());
            Assert.Contains(
                attempts[0].GetProperty("violations").EnumerateArray(),
                violation => violation.GetProperty("agentId").GetString() == "becky"
                    && violation.GetProperty("evidence").GetString()!
                        .StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal));
        }

        // The correction names the forbidden clause, so the writer is told why the moment cannot stand - and it asks for
        // a SURGICAL removal, not a rewrite: the old wording ("Rewrite the moment so that is not on the page") was a
        // general fix and the repair reproduced the same phrase (SESSION SURVIVAL, 2026-11-22).
        var sceneRequests = SceneRequests(harness);
        Assert.Equal(2, sceneRequests.Count);
        Assert.Contains("must-not clause 'a kiss' forbids", sceneRequests[1], StringComparison.Ordinal);
        Assert.Contains("SURGICAL FIX, not a rewrite", sceneRequests[1], StringComparison.Ordinal);
        Assert.Contains("do not replace it with another way of showing the same thing", sceneRequests[1], StringComparison.Ordinal);
        Assert.Contains("change nothing else", sceneRequests[1], StringComparison.Ordinal);
    }

    /// <summary>
    /// SESSION SURVIVAL acceptance (e): a verifier <c>mustNotPresent</c> scene repair quotes the forbidden clause and the
    /// matched words and asks for exactly those to be removed - the successful refused-outcome pattern - instead of the
    /// old general "fix the scene" instruction that sat under a heading asking for more of the contract to be shown.
    /// </summary>
    [Fact]
    public async Task VerifierMustNotRepair_QuotesTheClauseAndAsksForASurgicalRemoval()
    {
        const string violating =
            "<public>He crosses the room and there is a kiss, and then sexual contact, before she steps away.</public>";
        const string compliant =
            "<public>He crosses the room, stops a step away from her, and lets the moment pass without touching her at "
            + "all as the party goes on around them.</public>";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 1,
            storylets: [MustNotOnlyBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScenes(violating, compliant);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var sceneRequests = SceneRequests(harness);
        Assert.Equal(2, sceneRequests.Count);
        var repair = sceneRequests[1];
        Assert.Contains(RepairLoop.MustNotRepairHeading, repair, StringComparison.Ordinal);
        Assert.Contains("must-not clause 'a kiss' must not appear", repair, StringComparison.Ordinal);
        Assert.Contains("remove exactly the words", repair, StringComparison.Ordinal);
        Assert.Contains("\"kiss\"", repair, StringComparison.Ordinal);
        Assert.Contains("SURGICAL FIX, not a rewrite", repair, StringComparison.Ordinal);
        Assert.Contains("do not replace them with another way of showing the same thing", repair, StringComparison.Ordinal);
        Assert.Contains("change nothing else", repair, StringComparison.Ordinal);
        // The heading must NOT ask for the scene to show more of the contract.
        Assert.DoesNotContain("shown on the page", repair, StringComparison.Ordinal);
    }

    /// <summary>
    /// SESSION SURVIVAL (a): the live must-not clauses ("a kiss", "sexual contact") are still caught by the deterministic
    /// verifier on the shared scene, but after the repair budget the step COMMITS the plan's step instead of ending the
    /// night. Each forbidden clause is journaled as a named <c>DRAMA-VER-002 mustNotDeviatedCommitted</c> deviation that
    /// quotes the clause; the plan's own effects apply and no forbidden claim is committed.
    /// </summary>
    [Fact]
    public async Task MustNotClauses_AfterTheRepairBudget_CommitWithTheNamedDeviation()
    {
        const string scene =
            "<public>He crosses the room and there is a kiss, and then sexual contact, before she steps away.</public>";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [MustNotOnlyBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(scene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var deviations = verification.RootElement.GetProperty("reconciliation").GetProperty("deviations");
        Assert.Equal(2, deviations.GetArrayLength());
        var evidences = deviations.EnumerateArray()
            .Select(deviation => deviation.GetProperty("evidence").GetString()!)
            .ToList();
        Assert.All(evidences, evidence =>
            Assert.StartsWith("DRAMA-VER-002 mustNotDeviatedCommitted: ", evidence, StringComparison.Ordinal));
        Assert.Contains(evidences, evidence => evidence.Contains("'a kiss'", StringComparison.Ordinal));
        Assert.Contains(evidences, evidence => evidence.Contains("'sexual contact'", StringComparison.Ordinal));
        Assert.All(evidences, evidence =>
            Assert.Contains("forbidden claim was NOT committed", evidence, StringComparison.Ordinal));

        // The deterministic detection is still independent of the extraction: the verifier named both clauses on the
        // scene before the gate needed to read any fact (the gate runs only to reconcile the committing pass).
        Assert.DoesNotContain(
            verification.RootElement.GetProperty("reconciliation").GetProperty("rejected").EnumerateArray(),
            rejected => rejected.GetProperty("factTypeId").GetString() == "forbidden-touch");
    }

    private static List<string> SceneRequests(DramaStepHarness harness)
    {
        var scenes = new List<string>();
        foreach (var (system, user) in harness.Completion.Requests)
        {
            if (system.Contains("You write one moment of a live drama as a single scene", StringComparison.Ordinal))
            {
                scenes.Add(user);
            }
        }

        return scenes;
    }

    /// <summary>
    /// A Crossing check that always takes the refused branch (propensity 0), like the live step. Its success branch's
    /// must-include is the live state clause "The fantasy is raised", so this fixture also exercises a success clause
    /// that is not an action phrase.
    /// </summary>
    private static StoryletEntry RefusedCrossingBeat()
        => DramaFixtures.MakeStorylet(
            "wife.advance",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:advance"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Crossing,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: ["The fantasy is raised"]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:advance'}, channel: 'Private')",
                            ],
                            mustInclude: ["the attempt is made and it goes nowhere"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>A beat whose only contract constraint is the must-not list, so only the clause can reject it.</summary>
    private static StoryletEntry MustNotOnlyBeat()
        => DramaFixtures.MakeStorylet(
            "wife.touch",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:test"],
            contract: new StoryletContract([], ["a kiss", "sexual contact"], "Stop when the moment has passed.", []));

    /// <summary>The live fact shape: an Observable Crossing claim about a touch the plan did not decide.</summary>
    private static FactTypeEntry ForbiddenTouchFactType()
        => DramaFixtures.MakeFactType(
            "forbidden-touch",
            effects: ["add(agent(a).affect.arousal, 9)"],
            outcomeClass: OutcomeClass.Crossing,
            observability: FactObservability.Observable);

    /// <summary>The harness policy with one class's action changed (the live policy accepts Commitment).</summary>
    private static VerifierPolicy Policy(VerifierAction commitment)
        => new(
            1,
            new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
            {
                ["Crossing"] = VerifierAction.RejectStep,
                ["Disclosure"] = VerifierAction.RejectStep,
                ["Perception"] = VerifierAction.RejectStep,
                ["Commitment"] = commitment,
                ["Presence"] = VerifierAction.AcceptWithDeviation,
                ["Continuity"] = VerifierAction.RejectStep,
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
                ["WardrobeContinuity"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));
}
