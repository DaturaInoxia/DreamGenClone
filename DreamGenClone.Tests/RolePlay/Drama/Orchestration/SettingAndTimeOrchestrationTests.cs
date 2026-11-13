using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// A5-01/A5-02 at the orchestrator seam: the prompts the step actually sends — not a hand-built request — carry the
/// scenario's setting anchor and the state clock. The prologue is step 1; every played moment is step 2 or later, so the
/// "party has just begun" statement and "it is 19:22" are in the scene render and in every position render.
/// </summary>
public sealed class SettingAndTimeOrchestrationTests
{
    private const string Anchor =
        "A small party in a house; the evening is just beginning and the couple has just arrived.";

    private const string RendererPrefix = "You render exactly one character's present moment";

    [Fact]
    public async Task PlayStepAtStepTwo_EverySceneAndPositionPrompt_CarriesTheClockAndTheAnchor()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        // The prologue is step 1 of the same session; the first played moment is step 2.
        Assert.Equal(2, result.StepIndex);

        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(2, committed.StepIndex);
        Assert.NotNull(committed.ClockEnd);

        var line = SettingAndTime.TimeLine(DramaFixtures.Timeframe(), committed.ClockEnd!.Value);
        AssertRenderPromptsCarry(harness.Completion, line);
    }

    [Fact]
    public async Task PlayStepAtClock140_EverySceneAndPositionPrompt_CarriesTheWallTimeNotTheRawOffset()
    {
        // The measured defect: at clock 140 the prose woke to "dawn". The head is placed at that clock so the prompt
        // must state the wall time the engine's clock actually resolves to (21:20 onward), not "140 minutes".
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
                DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 140,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            head,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(2, result.StepIndex);

        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.NotNull(committed.ClockEnd);

        var line = SettingAndTime.TimeLine(DramaFixtures.Timeframe(), committed.ClockEnd!.Value);
        Assert.StartsWith("It is 21:", line, StringComparison.Ordinal);
        AssertRenderPromptsCarry(harness.Completion, line);
    }

    /// <summary>Every scene/render request actually sent carries the setting anchor and the exact clock line.</summary>
    private static void AssertRenderPromptsCarry(ScriptedCompletionClient completion, string clockLine)
    {
        var scenePrompts = completion.Requests
            .Where(request => request.System.StartsWith(DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal))
            .ToList();
        var positionPrompts = completion.Requests
            .Where(request => request.System.Contains(RendererPrefix, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(scenePrompts);
        Assert.NotEmpty(positionPrompts);

        foreach (var prompt in scenePrompts.Concat(positionPrompts))
        {
            var text = prompt.System + "\n" + prompt.User;
            Assert.Contains(clockLine, text, StringComparison.Ordinal);
            Assert.Contains(Anchor, text, StringComparison.Ordinal);
            Assert.Contains("## " + SettingAndTime.Heading, text, StringComparison.Ordinal);
        }
    }
}
