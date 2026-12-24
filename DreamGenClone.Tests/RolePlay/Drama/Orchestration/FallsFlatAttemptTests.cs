using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// FIX 1 end to end (live DRAMA-VER-001, step <c>3bd4af41-0280-4ed4-a22d-7704073422b3:step:7:1</c>): the live verifier
/// rejected the scene because "Ken draws a breath to say it but Becky stands up and leaves; no attempt is made" did not
/// render the planned <c>falls-flat</c> outcome. These two tests replay that rejection and its mirror:
/// <list type="bullet">
/// <item>the attempt-less scene is rejected exactly as the live verifier rejected it (Disclosure, <c>mustIncludeMissing</c>), and</item>
/// <item>a scene that shows the attempt failing commits with the refusal fact.</item>
/// </list>
/// The model verifier's semantic judgement is a scripted answer in both (the suite never calls a model); what changed is
/// the input it judges: the scene prompt and the verifier prompt now state that the attempt IS made and fails, which
/// <see cref="FallsFlatAttemptContractTests"/> pins.
/// </summary>
public sealed class FallsFlatAttemptTests
{
    private const string Success = "Say the thing that makes it allowed.";
    private const string Failure = "the attempt is made and it goes nowhere";

    /// <summary>The live verifier's answer, in the shape the live run journaled.</summary>
    private const string LiveVerifierRejection = """
        {"violations":[
          {"agentId":"scene","class":"Disclosure","kind":"mustIncludeMissing",
           "evidence":"The living-room moment continues, but no one attempts to say what makes it allowed - the beat's planned outcome (the attempt falls flat) is not rendered."}
        ]}
        """;

    /// <summary>
    /// A scene that shows no attempt at all on a NON-LANDING branch is an omission, not a contradiction, so the step
    /// commits with the miss journaled as a deviation (ARCHITECTURE-V2 section 14, "silence is not a contradiction").
    /// This replaces the earlier expectation that the step be rejected: the 2026-11-18 and 2026-11-19 sessions died on
    /// exactly this shape (the 11-19 rerun after all three attempts), and no rewrite makes a model narrate an absence
    /// the contract itself phrases as "the moment passes unremarked". The contract still ASKS for the attempt (the
    /// scene prompt carries it, asserted below), and a scene that shows the crossing LANDING still fails as a
    /// contradiction through extraction and the reconciler.
    /// </summary>
    [Fact]
    public async Task AttemptLessScene_CommitsWithTheMissJournaledAsADeviation()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DisclosureBeat()],
            DramaStepHarness.RenderText,
            // The verifier's answer: the attempt is missing. Then the prose gate's extraction finds no contradiction,
            // and the close is rendered.
            LiveVerifierRejection,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(
            "<public>The same conversation continues in the living room, with no one else arriving and nothing resetting. "
            + "Ken draws a breath to speak, but Becky turns away before he begins; no attempt is made.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Contains("mustIncludeMissing", step.VerificationJson!, StringComparison.Ordinal);
        Assert.Contains(
            harness.Sink.Events,
            record => string.Equals(record.EventKind, "DramaProseDeviation", StringComparison.Ordinal));

        // The contract the writer was given already demanded the attempt: the deviation is the writer's omission, and
        // the scene prompt told it exactly what to render.
        var scenePrompt = Assert.Single(
            harness.Completion.Requests,
            request => request.System.Contains(
                "You write one moment of a live drama as a single scene",
                StringComparison.Ordinal));
        Assert.Contains(
            "The attempt IS made and it does not land: becky tries to say the thing that makes it allowed and it goes "
            + "nowhere.",
            scenePrompt.User,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task SceneWithTheAttemptThatFails_CommitsWithTheRefusal()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DisclosureBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Completion.UseScene(
            "<public>The same conversation continues in the living room, with no one else arriving and nothing resetting. "
            + "Becky tries to tell Ken what happened, but her voice catches before the words reach him; the attempt is "
            + "made and goes nowhere."
            + "</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        var contract = Assert.Single(plan!.Positions).Contract;
        Assert.Contains(Failure, contract.MustInclude);
        Assert.Contains(
            "The attempt IS made and it does not land:",
            ContractBuilder.Render(contract),
            StringComparison.Ordinal);

        using var facts = JsonDocument.Parse(step.FactsJson!);
        var refused = Assert.Single(
            facts.RootElement.EnumerateArray(),
            fact => fact.GetProperty("factTypeId").GetString() == "advance-refused");
        Assert.Equal("Engine", refused.GetProperty("provenance").GetString());
    }

    /// <summary>
    /// A Disclosure check whose branch is fixed to <c>falls-flat</c> by the propensity (<c>0</c> can never exceed the
    /// draw), the same shape as <c>husband.encourage</c> in the live pack (subject first, the counterpart bound but not
    /// rendering). The refused branch's must-include is the converted attempt-plus-failure wording.
    /// </summary>
    private static StoryletEntry DisclosureBeat()
        => DramaFixtures.MakeStorylet(
            "wife.encourage",
            roles:
            [
                DramaFixtures.Role("wife"),
                // The refusal fact names the husband; the role is bound but does not render, so it needs no position.
                DramaFixtures.Role("husband", order: 1, renders: false),
            ],
            tags: ["agenda:encourage"],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    subjectRole: "wife",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome(
                            "lands",
                            effects: ["fact('told', {a: wife, b: husband}, channel: 'Private')"],
                            mustInclude: [Success]),
                        DramaFixtures.Outcome(
                            "falls-flat",
                            effects:
                            [
                                "fact('advance-refused', {a: wife, b: husband, beat: 'agenda:encourage'}, channel: 'Private')",
                                "add(agent(wife).affect.tension, 4)",
                            ],
                            mustInclude: [Failure]),
                    ]),
            ],
            contract: new StoryletContract([Success], [], "Stop when the moment has passed.", []));
}
