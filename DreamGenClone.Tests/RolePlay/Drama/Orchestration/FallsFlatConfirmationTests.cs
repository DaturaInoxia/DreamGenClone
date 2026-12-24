using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// The live failure (session <c>adfcc9a2</c>, step 4): <c>DRAMA-EXT-001 ... [Disclosure] a9e0782a: outcomeUnconfirmed: the
/// plan decided 'beat=falls-flat' (Disclosure) but the extraction did not confirm it in the rendered step.</c>
/// <para>
/// The plan decided the disclosure DOES NOT LAND, and the extraction can confirm presence, never absence: there is no
/// sentence to quote for "the disclosure did not happen". So every <c>falls-flat</c> branch is unconfirmable by
/// construction, and with <c>RejectStep</c> configured for Disclosure, Crossing, and Perception every such beat ended the
/// session. The rule (ARCHITECTURE-V2 section 14, amended 2026-11-10) is that <b>only a <c>lands</c> outcome requires
/// confirmation</b>: a decided non-landing branch is confirmed by default, and its planned effects apply as they do for a
/// confirmed landing branch.
/// </para>
/// <para>
/// The opposite case stays covered by the contradiction rule (<c>FactReconciler</c> clause (a),
/// <c>proseContradiction</c>): a prose-originated fact that shows the act the branch refused still rejects the step. The
/// dedicated contract instruction that asks the writer to show the non-event also stays.
/// </para>
/// </summary>
public sealed class FallsFlatConfirmationTests
{
    private const string Failure = "the attempt is made and it goes nowhere";
    private const string Adjudication = """{"establishes":true}""";

    /// <summary>
    /// BEFORE THE FIX this test fails with <c>DRAMA-EXT-001</c> / <c>outcomeUnconfirmed</c> and nothing commits: the live
    /// step exactly. The extraction reports no fact for a planned branch that decided the disclosure does not land.
    /// </summary>
    [Fact]
    public async Task LiveCase_FallsFlatDisclosure_WithNoExtractionFact_Commits()
    {
        const string sceneBody = "The same moment continues in the living room, with no one else arriving and nothing "
            + "resetting. Becky tries to tell Ken what happened, but the words do not come; the attempt is made and goes nowhere.";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [DisclosureBeat(lands: false)],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);

        // The dedicated contract instruction for a falls-flat branch stays: the writer is still told to show the
        // non-event, which is how the verifier can judge that the beat was written at all.
        var contractText = ContractBuilder.Render(Assert.Single(plan!.Positions).Contract);
        Assert.Contains("Resolved outcome: check 'beat' took branch 'falls-flat'", contractText, StringComparison.Ordinal);
        Assert.Contains("This branch does NOT land", contractText, StringComparison.Ordinal);
        Assert.Contains(Failure, contractText, StringComparison.Ordinal);

        // A falls-flat outcome with nothing in the prose is CONFIRMED BY DEFAULT: no outcomeUnconfirmed violation, and
        // nothing is withheld from the branch that was decided.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            Assert.Equal(0, reconciliation.GetProperty("withheldOutcomes").GetArrayLength());
        }

        // Treated as confirmed means the decided branch's planned effects commit, exactly as a confirmed lands branch's
        // do: the refusal fact the pack's arcs read, and the branch's dimension adds.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            var refused = Assert.Single(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "advance-refused");
            Assert.Equal("Engine", refused.GetProperty("provenance").GetString());
        }

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.Equal(4m, replay.State.Agents["becky"].Dims["affect.tension"]);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): SILENCE IS NOT A CONTRADICTION. A <c>lands</c> outcome the
    /// extraction does not confirm no longer fails the step, even under a class configured <c>RejectStep</c> (Disclosure
    /// is <c>RejectStep</c> in this harness). The step commits, the committed prose stands, the branch's effects and its
    /// outcome-gated milestones are withheld, the miss is journaled as an <c>unconfirmedWithheld</c> deviation, and replay
    /// reproduces the same state hash (the withheld effects never entered the delta).
    /// </summary>
    [Fact]
    public async Task LandsDisclosure_WithNoExtractionFact_CommitsWithWithheldEffectsAndReplaysIdentically()
    {
        const string sceneBody = "The same moment continues in the living room, with no one else arriving and nothing "
            + "resetting. She decides to tell him what happened; the words leave her before she can stop them.";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [DisclosureBeat(lands: true)],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            // D-039 (2026-11-26): a LANDED outcome makes an empty extraction a re-ask (once), so the script carries the
            // second empty answer. What the commit does with the miss — withhold the branch's effects, journal why — is
            // unchanged and is what this test proves.
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // The step commits: an extraction miss is evidence about the extraction, not about the prose.
        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        // The withheld set names the branch, and the deviation names why: the SAME journal fields an unconfirmed
        // outcome always used, and the SAME DramaProseDeviation event.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            var withheld = Assert.Single(reconciliation.GetProperty("withheldOutcomes").EnumerateArray());
            Assert.Equal("beat", withheld.GetString());
            // TWO deviations, deliberately (D-039, 2026-11-26). One is the reconciler's: the plan's landed branch was
            // never confirmed, so its effects were withheld. The other is the extraction's: it answered NOTHING — twice,
            // the second time with the clause the beat owed named in the prompt — which is a different fact about the
            // night and is what stops "the extractor found nothing" from being indistinguishable from "nothing happened".
            // The old single-deviation assertion was a statement about how many ways the engine could say this; the guard
            // gives it a second, named way on purpose (WS-1.3: "record an extraction-empty deviation instead of committing
            // silently").
            var deviations = reconciliation.GetProperty("deviations").EnumerateArray().ToList();
            Assert.Equal(2, deviations.Count);
            var empty = Assert.Single(deviations, deviation => deviation.GetProperty("evidence").GetString()!
                .StartsWith(ProseDeviationCodes.ExtractionEmpty, StringComparison.Ordinal));
            Assert.Contains("extractionEmpty", empty.GetProperty("evidence").GetString()!, StringComparison.Ordinal);
            Assert.Contains("She decides to tell him", empty.GetProperty("evidence").GetString()!, StringComparison.Ordinal);
            var deviation = Assert.Single(deviations, deviation => deviation.GetProperty("evidence").GetString()!
                .StartsWith(VerificationKinds.UnconfirmedWithheld + ": ", StringComparison.Ordinal));
            var evidence = deviation.GetProperty("evidence").GetString()!;
            Assert.StartsWith(VerificationKinds.UnconfirmedWithheld + ": ", evidence, StringComparison.Ordinal);
            Assert.Contains("WITHHELD", evidence, StringComparison.Ordinal);
            Assert.Equal(nameof(VerifierAction.AcceptWithDeviation), deviation.GetProperty("policy").GetString());
        }

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaProseDeviation");

        // Nothing from the unconfirmed lands branch moved state: its fact is absent, and the fall-through branch's
        // effects were not applied either.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            Assert.DoesNotContain(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "told");
            Assert.DoesNotContain(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "advance-refused");
        }

        // Replay reproduces the committed hash: the withheld effects are absent from the journaled delta, not merely
        // skipped at commit time.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == "told");

        // The writer was still told the branch lands: withholding the state does not rewrite the prose instruction.
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        var contractText = ContractBuilder.Render(Assert.Single(plan!.Positions).Contract);
        Assert.Contains("This branch lands", contractText, StringComparison.Ordinal);
        Assert.DoesNotContain("does NOT land", contractText, StringComparison.Ordinal);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): an extraction answer that stays unusable after its one repair is
    /// SILENCE, not <c>DRAMA-EXT-001</c>. The step commits with the planned lands outcome withheld exactly as case (1),
    /// and the unreadable answer itself is journaled with a code and reason (in both the reconciliation deviation and
    /// <c>extraction.unusable</c>) so the operator can see why the effects were withheld.
    /// </summary>
    [Fact]
    public async Task LandsDisclosure_WithAnUnreadableExtractionAnswer_CommitsWithWithheldEffects()
    {
        const string sceneBody = "The same moment continues in the living room, with no one else arriving and nothing "
            + "resetting. She decides to tell him what happened; the words leave her before she can stop them.";

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [DisclosureBeat(lands: true)],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            // The extraction role's first answer and its one repair are both unreadable.
            "I could not read this scene.",
            "I could not read this scene either.",
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            var withheld = Assert.Single(reconciliation.GetProperty("withheldOutcomes").EnumerateArray());
            Assert.Equal("beat", withheld.GetString());

            // The deviation kind tells this apart from ordinary silence and quotes the answer's code and reason.
            var deviation = Assert.Single(reconciliation.GetProperty("deviations").EnumerateArray());
            var evidence = deviation.GetProperty("evidence").GetString()!;
            Assert.StartsWith(VerificationKinds.ExtractionUnusable + ": ", evidence, StringComparison.Ordinal);
            Assert.Contains("DRAMA-EXT-003", evidence, StringComparison.Ordinal);
            Assert.Contains("unusable after its one repair", evidence, StringComparison.Ordinal);
            Assert.Contains("WITHHELD", evidence, StringComparison.Ordinal);

            // The unusable answer has its own journaled, visible record - not a failed step.
            var unusable = verification.RootElement.GetProperty("extraction").GetProperty("unusable");
            Assert.Equal("DRAMA-EXT-003", unusable.GetProperty("code").GetString());
            Assert.Contains("unusable after one repair", unusable.GetProperty("reason").GetString()!, StringComparison.Ordinal);
        }

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaProseDeviation");

        // The branch's effects are withheld and replay reproduces the committed hash.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            Assert.DoesNotContain(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "told");
        }

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.DoesNotContain(replay.State.Facts, fact => fact.FactTypeId == "told");
    }

    /// <summary>
    /// The mirror case the amendment already covered, re-checked with no confirming fact present: the plan decided the
    /// disclosure does NOT land, and the prose shows her telling him anyway. Clause (a) rejects it as
    /// <c>proseContradiction</c> - and, because the non-landing branch is now confirmed by default, the
    /// <c>outcomeUnconfirmed</c> violation that used to accompany it is gone.
    /// </summary>
    [Fact]
    public async Task FallsFlat_ProseShowsTheAct_StillRejectsAsProseContradiction()
    {
        const string sceneBody = "The same moment continues in the living room. The attempt lands on nobody, and yet "
            + "she tells him everything: the words leave her.";
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"told",
               "args":{"a":"becky","b":"ken"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"she tells him everything"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [DisclosureBeat(lands: false)],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            Adjudication,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // ITERATION 11, stage 2: with no repair budget left and the refused outcome shown by the prose, the plan wins and
        // the step COMMITS with a named deviation - this shape (a refused disclosure written anyway) is the one class the
        // engine absorbs, because a session must never die on it.
        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(committed.VerificationJson!);
        var deviations = verification.RootElement.GetProperty("reconciliation").GetProperty("deviations");
        var deviation = Assert.Single(deviations.EnumerateArray());
        Assert.Contains(
            "DRAMA-EXT-010",
            deviation.GetProperty("evidence").GetString()!,
            StringComparison.Ordinal);

        // The prose fact stayed rejected: the committed state keeps the plan's decision.
        Assert.NotEqual(
            0,
            verification.RootElement.GetProperty("reconciliation").GetProperty("rejected").GetArrayLength());
    }

    /// <summary>
    /// A Disclosure check whose branch decision is fixed by the propensity: <c>1</c> always takes the first (landing)
    /// outcome and <c>0</c> always takes the second (<c>falls-flat</c>), exactly as the live couple-time beat does.
    /// </summary>
    private static StoryletEntry DisclosureBeat(bool lands)
        => DramaFixtures.MakeStorylet(
            "wife.disclose",
            roles:
            [
                DramaFixtures.Role("wife"),
                // The refusal fact names the husband; the role is bound but does not render, so it needs no position.
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:disclose"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: lands ? "1" : "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('told', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: ["She decides to tell him what happened."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:disclose'}, channel: 'Private')",
                                "add(agent(wife).affect.tension, 4)",
                            ],
                            mustInclude: [Failure]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));
}
