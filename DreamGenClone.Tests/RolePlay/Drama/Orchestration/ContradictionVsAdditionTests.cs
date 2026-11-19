using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10), end to end: a prose-originated load-bearing fact that merely ADDS an
/// event the plan did not mention is recorded, applied, and the step commits - while a fact that shows an outcome a
/// decided branch refused still ends the step with <c>DRAMA-EXT-001</c>.
/// <para>
/// The live failure this fixes is session <c>adfcc9a2</c> step 4: <c>DRAMA-EXT-001 ... proseLoadBearing: the prose
/// originated the load-bearing Disclosure fact 'asked' that the plan did not decide (evidence: "Ken didn't move.
/// "Who?")</c>. The step's plan had decided a Disclosure check for Becky that LANDED; Ken asking a question is another
/// role and another event, so the fact is an addition rather than a contradiction of Becky's branch.
/// </para>
/// </summary>
public sealed class ContradictionVsAdditionTests
{
    [Fact]
    public async Task LiveCase_KenAsksAQuestion_WhileBeckysDisclosureLands_CommitsAsAnAddition()
    {
        const string sceneBody = "Ken didn't move. \"Who?\" he asked. Becky decides to tell him what happened.";
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"told","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken"},"channel":"Private","confidence":0.9,
               "evidenceSpan":"Becky decides to tell him"},
              {"agentId":"ken","factTypeId":"asked",
               "args":{"a":"ken","b":"becky"},"channel":"Public","confidence":0.85,
               "evidenceSpan":"Who?"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [ConfessionBeat()],
            [AskedFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        // The harness cast controls the husband as the operator, so his position is supplied rather than rendered.
        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            DramaStepHarness.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken didn't move. \"Who?\"",
            },
            PickedStoryletId: null));

        // The amendment: the step commits because the asked fact is an addition, not a contradiction.
        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        // The addition is journaled as a visible deviation with its own evidence kind, and nothing was rejected.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            Assert.Equal(0, reconciliation.GetProperty("rejected").GetArrayLength());
            var deviation = Assert.Single(reconciliation.GetProperty("deviations").EnumerateArray());
            Assert.Equal("ken", deviation.GetProperty("agentId").GetString());
            Assert.Equal(nameof(VerificationClass.Disclosure), deviation.GetProperty("class").GetString());
            Assert.Equal(nameof(VerifierAction.AcceptWithDeviation), deviation.GetProperty("policy").GetString());
            var evidence = deviation.GetProperty("evidence").GetString()!;
            Assert.StartsWith(VerificationKinds.ProseAddition + ": ", evidence, StringComparison.Ordinal);
            Assert.Contains("ADDITION", evidence, StringComparison.Ordinal);
            Assert.Contains("APPLY", evidence, StringComparison.Ordinal);
            Assert.Contains("asked", evidence, StringComparison.Ordinal);

            // Nothing is withheld: the prose showed the fact, so its effects apply.
            Assert.Equal(0, reconciliation.GetProperty("withheldOutcomes").GetArrayLength());
        }

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaProseDeviation");

        // The fact is a committed row and the addition's effects and influence moved the state.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        var asked = Assert.Single(replay.State.Facts, fact => fact.FactTypeId == "asked");
        Assert.Equal("ken", asked.Args["a"].ToString());
        Assert.Equal("becky", asked.Args["b"].ToString());

        // The harness controls the husband as an operator position, so his fact carries Operator provenance; the
        // reconciler's contradiction-vs-addition classification is the same for either provenance.
        Assert.Equal(FactProvenance.Operator, asked.Provenance);
        Assert.Equal(4m, replay.State.Agents["ken"].Dims["affect.tension"]);

        // influence(perceiver b) applied: the woman who was asked believes it.
        Assert.Contains(
            replay.State.Beliefs.Values,
            belief => belief.HolderId == "becky" && belief.PropositionKey == "asked(a=ken,b=becky)");
    }

    /// <summary>
    /// The genuine contradiction: the plan decided a Crossing check for Becky and the branch refused it (<c>falls-flat</c>),
    /// and the prose shows Becky crossing the line. The fact is plan-less (the confirming fact covers the branch), so the
    /// only step-blocking violation is the contradiction itself.
    /// </summary>
    [Fact]
    public async Task RefusedCheck_ProseShowsTheCrossing_StillFails()
    {
        const string sceneBody = "The attempt lands on nobody; she reaches for his hand anyway.";
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"advance-refused","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken","beat":"agenda:advance"},"channel":"Private","confidence":0.9,
               "evidenceSpan":"The attempt lands on nobody"},
              {"agentId":"becky","factTypeId":"forbidden-touch",
               "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.85,
               "evidenceSpan":"she reaches for his hand"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [RefusedCrossingBeat()],
            [ForbiddenTouchFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene("<public>" + sceneBody + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        // ITERATION 11, stage 2: the refused crossing the prose showed anyway is the class the engine ABSORBS - the plan
        // wins, the step commits, the prose fact is not committed, and the deviation is journaled by name.
        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(committed.VerificationJson!);
        var deviations = verification.RootElement.GetProperty("reconciliation").GetProperty("deviations");
        Assert.Contains(
            deviations.EnumerateArray(),
            deviation => deviation.GetProperty("evidence").GetString()!.Contains(
                "DRAMA-EXT-010",
                StringComparison.Ordinal));
        Assert.NotEqual(
            0,
            verification.RootElement.GetProperty("reconciliation").GetProperty("rejected").GetArrayLength());
    }

    /// <summary>
    /// The live step's beat: a Disclosure check for the wife that always takes the landing branch (propensity 1), so the
    /// scene shows her telling the husband.
    /// </summary>
    private static StoryletEntry ConfessionBeat()
        => DramaFixtures.MakeStorylet(
            "wife.confess",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1),
            ],
            tags: ["agenda:disclose"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "1",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('told', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: ["She decides to tell him what happened."]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: ["the words do not leave her"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>A Crossing check that always takes the refused branch (propensity 0), so the plan refused the crossing.</summary>
    private static StoryletEntry RefusedCrossingBeat()
        => DramaFixtures.MakeStorylet(
            "wife.advance",
            roles:
            [
                DramaFixtures.Role("wife"),
                // The refusal fact names the husband; the role is bound but does not render, so it needs no position.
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
                        DramaFixtures.Outcome("lands", mustInclude: ["She crosses the line."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:advance'}, channel: 'Private')",
                            ],
                            mustInclude: ["the attempt lands on nobody"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>The live fact: a question, Disclosure class, whose declared effect and influence prove the addition applies.</summary>
    private static FactTypeEntry AskedFactType()
        => DramaFixtures.MakeFactType(
            "asked",
            effects: ["add(agent(a).affect.tension, 4)"],
            influence:
            [
                new FactInfluence(
                    "b",
                    ["believe(perceiver, fact('asked', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ],
            outcomeClass: OutcomeClass.Disclosure,
            observability: FactObservability.Observable);

    /// <summary>The refused-crossing fact the prose shows: a touch the plan did not decide.</summary>
    private static FactTypeEntry ForbiddenTouchFactType()
        => DramaFixtures.MakeFactType(
            "forbidden-touch",
            effects: ["add(agent(a).affect.arousal, 9)"],
            outcomeClass: OutcomeClass.Crossing,
            observability: FactObservability.Observable);
}
