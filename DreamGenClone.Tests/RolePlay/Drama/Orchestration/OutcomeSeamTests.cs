using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// The outcome seam end to end: the resolved branch reaches the writer and the reader's close (A5-03), the extraction
/// can confirm what the scene delivered (S1-1), and an unconfirmed branch does not apply its effects (A8-01).
/// </summary>
public sealed class OutcomeSeamTests
{
    private const string Success = "Get him alone for a few minutes and remember why she married him.";
    private const string Failure = "the attempt is made and it goes nowhere";

    [Fact]
    public async Task FallsFlatStep_RendersFailure_AndCommitsTheRefusal()
    {
        const string sceneBody = "She reaches for him and he steps back. She tries again, softer, and he is already "
            + "turning away. The attempt lands on nobody; the room stays ordinary around them.";
        const string scene = "<public>" + sceneBody + "</public>";
        const string position = "<public>She lets her hand drop.</public>"
            + "<private>She feels foolish and pretends to be interested in the window.</private>";
        const string confirmation = """
            {"facts":[
              {"agentId":"becky","factTypeId":"advance-refused","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken","beat":"agenda:couple-time"},"channel":"Private","confidence":0.8,
               "evidenceSpan":"The attempt lands on nobody"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [CoupleTime()],
            position,
            DramaStepHarness.VerifierPass,
            confirmation,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(scene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);

        // A5-03: the writer was told the attempt fails, and the template's success action is gone from the contract.
        var contract = Assert.Single(plan!.Positions).Contract;
        Assert.Contains(Failure, contract.MustInclude);
        Assert.DoesNotContain(Success, contract.MustInclude);
        var contractText = ContractBuilder.Render(contract);
        Assert.Contains(Failure, contractText, StringComparison.Ordinal);
        Assert.DoesNotContain(Success, contractText, StringComparison.Ordinal);
        Assert.Contains("does NOT land", contractText, StringComparison.Ordinal);

        // The extraction confirmed the planned outcome from the scene, so reconciliation reports no violation.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var violations = verification.RootElement
                .GetProperty("reconciliation")
                .GetProperty("violations");
            Assert.Equal(0, violations.GetArrayLength());
        }

        // The refusal fact the falls-flat branch declares is committed.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            var refused = facts.RootElement.EnumerateArray()
                .Single(fact => fact.GetProperty("factTypeId").GetString() == "advance-refused");
            Assert.Equal("Engine", refused.GetProperty("provenance").GetString());
            Assert.Equal("becky", refused.GetProperty("args").GetProperty("a").GetString());
        }

        // S1-1: the extraction request carries the shared scene â€” the prose that delivered the beat â€” and does not
        // carry the position's discarded <public>.
        var extraction = Assert.Single(harness.Completion.Requests, request =>
            request.System.StartsWith("You extract load-bearing facts", StringComparison.Ordinal));
        Assert.Contains(sceneBody, extraction.User, StringComparison.Ordinal);
        Assert.DoesNotContain("She lets her hand drop.", extraction.User, StringComparison.Ordinal);

        // A5-03: the close is told the same resolved outcome, so it cannot close the moment as a success.
        var close = Assert.Single(harness.Completion.Requests, request =>
            request.System.StartsWith(DramaPromptBuilder.CloseTemplate, StringComparison.Ordinal));
        Assert.Contains("## RESOLVED OUTCOME", close.User, StringComparison.Ordinal);
        Assert.Contains("does NOT land", close.User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnconfirmedOutcome_AcceptedWithDeviation_WithholdsTheBranchesEffects()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [PresenceBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            // D-039 (2026-11-26): the outcome LANDED, so the prose gate re-asks an empty extraction exactly once. This
            // test is about what the commit does with the unconfirmed branch, not about the call budget, so the script
            // carries the second (still empty) answer the guard is entitled to.
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        // The outcome landed in the plan but the extraction did not confirm it. The Presence class is configured
        // AcceptWithDeviation, so the step continues â€” with a journaled deviation and WITHOUT the branch's effects.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.Equal(50m, replay.State.Agents["becky"].Dims["need.attention"]);

        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var reconciliation = verification.RootElement.GetProperty("reconciliation");
        var withheld = reconciliation.GetProperty("withheldOutcomes");
        Assert.Contains(withheld.EnumerateArray(), item => item.GetString() == "beat");
        var deviations = reconciliation.GetProperty("deviations");
        Assert.Contains(
            deviations.EnumerateArray(),
            deviation => deviation.GetProperty("evidence").GetString()!.Contains("WITHHELD", StringComparison.Ordinal));
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaProseDeviation");
    }

    /// <summary>
    /// The live failure: a Perception check whose extraction fact is <c>noticed{a: subject, b: other}</c>. Before the
    /// contract carried a playable perception clause, the only instruction was the storylet's social action and the
    /// template's must-not forbade noticing, so a scene that depicted the noticing contradicted its own contract and a
    /// scene that did not was the extractor's only honest reading. The branch must now name who notices whom, the
    /// extractor must be told what realization looks like, and the run must commit with the outcome confirmed.
    /// </summary>
    [Fact]
    public async Task PerceptionLands_ContractNamesTheNoticing_AndTheStepCommitsConfirmed()
    {
        const string sceneBody = "Becky works the room and notices Ken across it: a sign that something is wrong.";
        const string scene = "<public>" + sceneBody + "</public>";
        const string confirmation = """
            {"facts":[
              {"agentId":"becky","factTypeId":"noticed","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken"},"channel":"Private","confidence":0.9,
               "evidenceSpan":"Becky works the room and notices Ken across it"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [PerceptionBeat(lands: true)],
            [NoticedFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            confirmation,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(scene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        var contract = Assert.Single(plan!.Positions).Contract;
        var contractText = ContractBuilder.Render(contract);

        // The resolved-outcome lines stay, and the branch's own playable perception clause names both agents.
        Assert.Contains("Resolved outcome: check 'beat' took branch 'lands'", contractText, StringComparison.Ordinal);
        Assert.Contains("This branch lands", contractText, StringComparison.Ordinal);
        Assert.Contains("becky notices something about ken", contractText, StringComparison.Ordinal);
        Assert.DoesNotContain("a character noticing something they were not told about", contractText, StringComparison.Ordinal);
        Assert.DoesNotContain(contract.MustNot, ForbidsNoticing);

        // The writer reads the clause: the scene the reader receives can depict the noticing.
        var sceneRequest = Assert.Single(
            harness.Completion.Requests,
            request => request.System.Contains("You write one moment of a live drama as a single scene", StringComparison.Ordinal));
        Assert.Contains("becky notices something about ken", sceneRequest.User, StringComparison.Ordinal);

        // The committed public prose â€” not just the scripted input â€” is the scene that shows the noticing.
        var prose = StepProse.Parse(step.RendersJson!, "step");
        Assert.Contains("notices Ken", prose.Scene, StringComparison.Ordinal);

        // The extractor is told what realization looks like, not just the class and the branch id.
        var extraction = Assert.Single(
            harness.Completion.Requests,
            request => request.System.StartsWith("You extract load-bearing facts", StringComparison.Ordinal));
        Assert.Contains("\"resolvedClauses\"", extraction.User, StringComparison.Ordinal);
        Assert.Contains("becky notices something about ken", extraction.User, StringComparison.Ordinal);

        // The planned outcome was confirmed: no outcomeUnconfirmed violation, no DRAMA-EXT-001.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var violations = verification.RootElement
                .GetProperty("reconciliation")
                .GetProperty("violations");
            Assert.Equal(0, violations.GetArrayLength());
        }

        // The branch's own fact, not a prose invention, is what commits.
        using var facts = JsonDocument.Parse(step.FactsJson!);
        var noticed = facts.RootElement.EnumerateArray()
            .Single(fact => fact.GetProperty("factTypeId").GetString() == "noticed");
        Assert.Equal("Engine", noticed.GetProperty("provenance").GetString());
        Assert.Equal("becky", noticed.GetProperty("args").GetProperty("a").GetString());
        Assert.Equal("ken", noticed.GetProperty("args").GetProperty("b").GetString());
    }

    /// <summary>
    /// The mirror case: a Perception check that falls flat. The contract must state the non-event, the scene must not
    /// depict a noticing, and the planned outcome must still be confirmed from that unremarkable scene.
    /// </summary>
    [Fact]
    public async Task PerceptionFallsFlat_ContractStatesTheNonEvent_AndTheStepCommitsConfirmed()
    {
        const string sceneBody = "Becky works the room but sees nothing worth noting; the attempt lands on nobody "
            + "and the moment passes unremarked.";
        const string scene = "<public>" + sceneBody + "</public>";
        const string confirmation = """
            {"facts":[
              {"agentId":"becky","factTypeId":"advance-refused","plannedCheckId":"beat",
               "args":{"a":"becky","b":"ken","beat":"agenda:watchful"},"channel":"Private","confidence":0.9,
               "evidenceSpan":"the moment passes unremarked"}
            ]}
            """;

        await using var harness = await DramaStepHarness.CreateWithFactTypesAsync(
            0,
            [PerceptionBeat(lands: false)],
            [NoticedFactType()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            confirmation,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(scene);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        var contract = Assert.Single(plan!.Positions).Contract;
        var contractText = ContractBuilder.Render(contract);

        Assert.Contains("Resolved outcome: check 'beat' took branch 'falls-flat'", contractText, StringComparison.Ordinal);
        Assert.Contains("This branch does NOT land", contractText, StringComparison.Ordinal);
        // A Perception branch is not an attempt: the non-landing clause says the perceiver does not notice, and the
        // contract nowhere demands a failed attempt (the live wife.conceal contract did, and rejected the correct scene).
        Assert.Contains(
            "becky does not notice anything about ken; the moment passes unremarked.",
            contractText,
            StringComparison.Ordinal);
        Assert.DoesNotContain("attempt", contractText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("goes nowhere", contractText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("becky notices something about ken", contractText, StringComparison.Ordinal);

        // The extractor receives the failure branch's clause and the scene that shows no noticing.
        var extraction = Assert.Single(
            harness.Completion.Requests,
            request => request.System.StartsWith("You extract load-bearing facts", StringComparison.Ordinal));
        Assert.Contains("becky does not notice", extraction.User, StringComparison.Ordinal);
        var prose = StepProse.Parse(step.RendersJson!, "step");
        Assert.DoesNotContain("notices Ken", prose.Scene, StringComparison.Ordinal);

        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var violations = verification.RootElement
                .GetProperty("reconciliation")
                .GetProperty("violations");
            Assert.Equal(0, violations.GetArrayLength());
        }

        // The refusal branch's fact is committed; no noticing fact exists.
        using var facts = JsonDocument.Parse(step.FactsJson!);
        Assert.Contains(
            facts.RootElement.EnumerateArray(),
            fact => fact.GetProperty("factTypeId").GetString() == "advance-refused");
        Assert.DoesNotContain(
            facts.RootElement.EnumerateArray(),
            fact => fact.GetProperty("factTypeId").GetString() == "noticed");
    }

    private static StoryletEntry PerceptionBeat(bool lands)
        => DramaFixtures.MakeStorylet(
            "wife.watchful",
            initiatorRole: "wife",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:watchful"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Perception,
                    propensity: lands ? "1" : "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('noticed', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: ["Watch the room and see who is standing where."]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:watchful'}, channel: 'Private')",
                            ],
                            // The Perception wording: the perceiver does not notice, and there is no failed attempt.
                            mustInclude: ["the noticing does not happen and the moment passes unremarked"]),
                    ]),
            ],
            contract: new StoryletContract(
                ["Watch the room and see who is standing where."],
                [
                    "a kiss",
                    "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
                ],
                "Stop when the moment has passed.",
                []));

    private static FactTypeEntry NoticedFactType()
        => DramaFixtures.MakeFactType(
            "noticed",
            outcomeClass: OutcomeClass.Perception,
            influence:
            [
                new FactInfluence(
                    "a",
                    ["believe(perceiver, fact('noticed', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ]);

    /// <summary>A must-not contradicts the resolved perception when it forbids noticing without scoping that to the unfounded case.</summary>
    private static bool ForbidsNoticing(string clause)
        => clause.Contains("notic", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("unfounded", StringComparison.OrdinalIgnoreCase)
            && !clause.Contains("resolved perception is exempt", StringComparison.OrdinalIgnoreCase);

    private static StoryletEntry CoupleTime()
        => DramaFixtures.MakeStorylet(
            "wife.couple-time",
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:couple-time"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    outcomeClass: OutcomeClass.Disclosure,
                    // 0 can never exceed the draw, so the resolver always takes the second (falls-flat) branch.
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: [Success]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:couple-time'}, channel: 'Private')",
                                "add(agent(wife).affect.tension, 4)",
                                "add(agent(wife).affect.confidence, -2)",
                            ],
                            mustInclude: [Failure]),
                    ]),
            ],
            contract: new StoryletContract(
                [Success],
                [
                    "a kiss",
                    "sexual contact",
                    "a confession of the affair",
                    "a discovery of the affair",
                    "a character noticing something they were not told about",
                    "a character hiding what they know",
                ],
                "Stop when the moment has passed.",
                []));

    private static StoryletEntry PresenceBeat()
        => DramaFixtures.MakeStorylet(
            "party.presence",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    outcomeClass: OutcomeClass.Presence,
                    propensity: "1",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["add(agent(wife).need.attention, 4)"]),
                        DramaFixtures.Outcome("misses"),
                    ]),
            ],
            contract: new StoryletContract([], [], "Stop when the moment has passed.", []));
}
