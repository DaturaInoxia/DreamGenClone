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
/// SESSION SURVIVAL (2026-11-22), end to end: a contradicted step commits with a journaled deviation instead of ending
/// the night. The measured drivers were seed 7 (<c>DRAMA-VER-001</c>, stage render-verify, a must-not phrase the scene
/// carried) and seed 33 (<c>DRAMA-EXT-001</c>, reconcile, a plan-decided crossing the prose attributed to the reverse
/// author).
/// <para>
/// These are the level proofs for the classes the normal path must absorb; the hard cases (the planned-pair rule and a
/// mixed violation set) are here too, so the boundary is proven from both sides.
/// </para>
/// </summary>
public sealed class SessionSurvivalDeviationTests
{
    /// <summary>
    /// Proof (b): a Disclosure check the plan decided for the HUSBAND, "confirmed" by a fact the WIFE authored, is a
    /// plan-decided prose contradiction. After the repair budget the plan wins: the step commits with
    /// <c>DRAMA-EXT-011 proseContradictionDeviatedCommitted</c>, the reversed prose fact is rejected, and the husband's
    /// planned <c>told</c> effect (the plan's own decision) is what commits.
    /// </summary>
    [Fact]
    public async Task BindingContradiction_CommitsWithTheSiblingDeviation_AndThePlanWins()
    {
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"told","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken"},"channel":"Private","confidence":0.9,
               "evidenceSpan":"She tells him what happened"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [HusbandDisclosureBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Contains(
                reconciliation.GetProperty("deviations").EnumerateArray(),
                deviation => deviation.GetProperty("evidence").GetString()!
                    .StartsWith("DRAMA-EXT-011 proseContradictionDeviatedCommitted: ", StringComparison.Ordinal)
                    && deviation.GetProperty("evidence").GetString()!
                        .Contains("'ken'", StringComparison.Ordinal));
            Assert.Contains(
                reconciliation.GetProperty("rejected").EnumerateArray(),
                rejected => rejected.GetProperty("factTypeId").GetString() == "told"
                    && rejected.GetProperty("agentId").GetString() == "becky");

            // The plan's decision wins: the check is confirmed for the plan, so its branch is not withheld.
            Assert.DoesNotContain(
                reconciliation.GetProperty("withheldOutcomes").EnumerateArray(),
                withheld => withheld.GetString() == "beat");
        }

        // The committed fact is the PLAN's direction (husband tells wife), never the prose's reverse (wife tells
        // husband). The reversed claim is not in state.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            var told = Assert.Single(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "told");
            Assert.Equal("ken", told.GetProperty("args").GetProperty("a").GetString());
            Assert.Equal("becky", told.GetProperty("args").GetProperty("b").GetString());
        }

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
    }

    /// <summary>
    /// Proof (c): a prose fact for a pair the beat did not stage is the planned-pair rule. The plan cannot absorb it, so
    /// the step still hard-fails with <c>DRAMA-EXT-001</c> even though every other deviable class now commits.
    /// </summary>
    [Fact]
    public async Task WrongPairFact_StillHardFails()
    {
        const string extraction = """
            {"facts":[
              {"agentId":"becky","factTypeId":"pair-mark","args":{"a":"becky","b":"dean"},"channel":"Public",
               "confidence":0.9,"evidenceSpan":"marks him as hers"}
            ]}
            """;
        const string adjudication = """{"establishes":true}""";

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [PairBeat()],
            [PairMarkFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            adjudication,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(
            "<public>In the living room, she holds his gaze across the table and marks him as hers before anyone notices.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-EXT-001", result.FailureCode);
        Assert.Contains("cannot be written for another pair", result.FailureMessage, StringComparison.Ordinal);

        // Nothing committed: the pair rule is not a deviation class.
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
    }

    /// <summary>
    /// Proof (d): a must-not verdict mixed with a different rejecting class is not eligible. The commit-with-deviation
    /// rule covers EVERY rejecting violation or none, so the step keeps its <c>DRAMA-VER-001</c> hard failure.
    /// </summary>
    [Fact]
    public async Task MixedMustNotAndAnotherRejectingClass_StillHardFails()
    {
        const string scene =
            "<public>He crosses the room and there is a kiss, and then sexual contact, before she steps away.</public>";
        const string mixedVerifier = """
            {"violations":[
              {"agentId":"scene","class":"Commitment","kind":"mustNotPresent","evidence":"a kiss"},
              {"agentId":"scene","class":"Perception","kind":"mustIncludeMissing",
               "evidence":"the room's watcher was not shown"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [MustNotOnlyBeat()],
            DramaStepHarness.RenderText,
            mixedVerifier);
        harness.Completion.UseScene(scene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        Assert.Contains("mustNotPresent", result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains("Perception", result.FailureMessage, StringComparison.Ordinal);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
    }

    /// <summary>
    /// A Disclosure check the plan resolves for the husband (he tells her), with the wife rendering the beat.
    /// </summary>
    private static StoryletEntry HusbandDisclosureBeat()
        => DramaFixtures.MakeStorylet(
            "husband.confide",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:disclose"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "husband",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "1",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('told', {a: husband, b: wife}, channel: 'Private')"],
                            mustInclude: ["He decides to tell her what happened."]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: ["the words do not leave him"]),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>A beat whose own effect writes a fact for the wife/husband pair.</summary>
    private static StoryletEntry PairBeat()
        => DramaFixtures.MakeStorylet(
            "wife.mark",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:test"],
            effects: ["fact('pair-mark', {a: wife, b: husband}, channel: 'Private')"],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));

    /// <summary>A beat whose only contract constraint is the must-not list.</summary>
    private static StoryletEntry MustNotOnlyBeat()
        => DramaFixtures.MakeStorylet(
            "wife.touch",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:test"],
            contract: new StoryletContract([], ["a kiss", "sexual contact"], "Stop when the moment has passed.", []));

    private static FactTypeEntry PairMarkFactType()
        => DramaFixtures.MakeFactType(
            "pair-mark",
            effects: ["add(agent(a).affect.arousal, 9)"],
            outcomeClass: OutcomeClass.Crossing,
            observability: FactObservability.Observable);
}
