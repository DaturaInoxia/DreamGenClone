using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10), end to end: only an <c>Observable</c> fact type may reject a step as
/// a prose-originated load-bearing fact. An <c>Interpretive</c> one follows the deviation policy, is journaled exactly as
/// an accepted deviation, and - because the plan did not decide it - its effects are withheld through the same withheld
/// set an unconfirmed outcome uses (<see cref="CommitInput.WithheldOutcomeCheckIds"/>).
/// <para>
/// The live failure this fixes is session <c>adfcc9a2</c> step 3: <c>DRAMA-EXT-001 ... proseLoadBearing: the prose
/// originated the load-bearing Perception fact 'husband-attentive' that the plan did not decide</c>. Attentiveness is an
/// interpretation, not an event, so the step must commit with a visible deviation and unchanged state while a plan-less
/// <c>forbidden-touch</c> (a touch the prose shows) still rejects exactly as before.
/// </para>
/// </summary>
public sealed class ObservabilityGateTests
{
    private const string SceneBody = "He clears a place for her at the table without being asked, asks about her day, "
        + "and watches her while the others talk around them.";
    private const string Evidence = "asks about her day, and watches her";

    /// <summary>The live case: a prose-originated <c>husband-attentive</c> commits, with a deviation and withheld effects.</summary>
    [Fact]
    public async Task ProseOriginatedInterpretiveFact_Commits_WithDeviationAndNoStateChangeFromIt()
    {
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"husband-attentive","args":{"a":"ken","b":"becky"},"channel":"Public",
               "confidence":0.9,"evidenceSpan":"asks about her day, and watches her"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            [HusbandAttentiveFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + SceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // The step commits: the Interpretation is not a contradiction of the plan.
        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        // The withholding is journaled in the SAME place an unconfirmed outcome is, under the same family of keys.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            var withheld = reconciliation.GetProperty("withheldOutcomes");
            Assert.Contains(
                withheld.EnumerateArray(),
                item => item.GetString() == WithheldOutcomeKeys.Fact("husband-attentive"));

            var deviation = Assert.Single(reconciliation.GetProperty("deviations").EnumerateArray());
            var evidence = deviation.GetProperty("evidence").GetString()!;
            Assert.StartsWith(VerificationKinds.InterpretiveWithheld + ": ", evidence, StringComparison.Ordinal);
            Assert.Contains("WITHHELD", evidence, StringComparison.Ordinal);
            Assert.Equal(nameof(VerifierAction.AcceptWithDeviation), deviation.GetProperty("policy").GetString());

            // Not a step-blocking rejection: nothing was rejected and no violation was produced.
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            Assert.Equal(0, reconciliation.GetProperty("rejected").GetArrayLength());
        }

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaProseDeviation");

        // The claim does not enter state, so nothing follows from it: no fact, no declared effect, no belief ABOUT it.
        // (The engine's own sightings of the co-located cast are separate facts and DO form beliefs: that is the presence
        // feature, not a consequence of the withheld claim.)
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.DoesNotContain(
            replay.State.Facts,
            fact => fact.FactTypeId == "husband-attentive");
        Assert.Equal(20m, replay.State.Agents["ken"].Dims["affect.arousal"]);
        Assert.DoesNotContain(
            replay.State.Beliefs.Keys,
            key => key.Contains("husband-attentive", StringComparison.Ordinal));

        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            Assert.DoesNotContain(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "husband-attentive");
        }
    }

    /// <summary>
    /// SESSION SURVIVAL (a), reconciler side: a touch the prose shows is <c>Observable</c>, and here it violates the
    /// beat's must-not clause. An added fact that violates a must-not is a CONTRADICTION (section 14, amended 2026-11-10
    /// clause (b)); after the repair budget the plan wins - the step commits, the prose fact is REJECTED, and the
    /// deviation is journaled as <c>DRAMA-VER-002 mustNotDeviatedCommitted</c> with the clause, matched words and beat.
    /// </summary>
    [Fact]
    public async Task ProseOriginatedObservableFact_ViolatingAMustNotClause_CommitsWithTheNamedDeviation()
    {
        const string sceneBody = "In the Living room, she keeps the moment light and ordinary.";
        const string position = "<public>She keeps the moment light.</public>"
            + "<private>I let a forbidden touch linger and say nothing.</private>";
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"forbidden-touch","args":{"a":"becky","b":"dean"},"channel":"Private",
               "confidence":0.9,"evidenceSpan":"a forbidden touch"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [MustNotBeat()],
            [ForbiddenTouchFactType()],
            position,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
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
            var deviation = Assert.Single(reconciliation.GetProperty("deviations").EnumerateArray());
            var evidence = deviation.GetProperty("evidence").GetString()!;
            Assert.StartsWith("DRAMA-VER-002 mustNotDeviatedCommitted: ", evidence, StringComparison.Ordinal);
            Assert.Contains("'a forbidden touch'", evidence, StringComparison.Ordinal);
            Assert.Contains("forbidden, touch", evidence, StringComparison.Ordinal);
            Assert.Contains("forbidden claim was NOT committed", evidence, StringComparison.Ordinal);

            // The forbidden claim stayed rejected, so the plan's decision - not the prose - is what committed.
            Assert.Contains(
                reconciliation.GetProperty("rejected").EnumerateArray(),
                rejected => rejected.GetProperty("factTypeId").GetString() == "forbidden-touch");
        }

        // The rejected fact's effect never applied and the fact never entered state.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.Equal(20m, replay.State.Agents["becky"].Dims["affect.arousal"]);
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            Assert.DoesNotContain(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "forbidden-touch");
        }
    }

    /// <summary>
    /// A beat with a must-not clause and no checks: the only thing that can reject the added touch is the clause itself.
    /// </summary>
    private static StoryletEntry MustNotBeat()
        => DramaFixtures.MakeStorylet(
            "wife.touch",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:test"],
            contract: new StoryletContract([], ["a forbidden touch"], "Stop when the moment has passed.", []));

    /// <summary>
    /// The real pack's <c>husband-attentive</c> shape: an Interpretive Perception claim whose declared effect would move a
    /// dimension if the commit applied it.
    /// </summary>
    private static FactTypeEntry HusbandAttentiveFactType()
        => DramaFixtures.MakeFactType(
            "husband-attentive",
            effects: ["add(agent(a).affect.arousal, 9)"],
            influence:
            [
                new FactInfluence(
                    "a",
                    ["believe(perceiver, fact('husband-attentive', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ],
            outcomeClass: OutcomeClass.Perception,
            observability: FactObservability.Interpretive);

    /// <summary>The real pack's <c>forbidden-touch</c> shape: an Observable Crossing claim with a declared effect.</summary>
    private static FactTypeEntry ForbiddenTouchFactType()
        => DramaFixtures.MakeFactType(
            "forbidden-touch",
            effects: ["add(agent(a).affect.arousal, 9)"],
            outcomeClass: OutcomeClass.Crossing,
            observability: FactObservability.Observable);
}
