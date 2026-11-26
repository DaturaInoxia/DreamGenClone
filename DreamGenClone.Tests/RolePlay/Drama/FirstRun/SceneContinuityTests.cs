using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.FirstRun;

/// <summary>
/// The scene writer's continuity: after the first rendered step, the scene prompt carries the most recent committed
/// prose (the live repetition came from every scene being written cold), and the close prompt stays in the room the
/// scene actually happened in instead of drifting to another part of the house.
/// </summary>
public sealed class SceneContinuityTests
{
    private const string SceneTemplateMarker = "You write one moment of a live drama as a single scene";

    [Fact]
    public async Task SecondScenePrompt_CarriesTheFirstSceneUnderTheContinuityHeading_AndTheFirstDoesNot()
    {
        await using var harness = await FirstRunFixture.CreateAsync();

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(FirstRunFixture.SessionId));
        Assert.Equal(DramaStepStatus.Committed, first.Status);

        var second = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(FirstRunFixture.SessionId));
        Assert.Equal(DramaStepStatus.Committed, second.Status);

        var scenes = harness.Completion.Requests
            .Where(request => request.System.Contains(SceneTemplateMarker, StringComparison.Ordinal))
            .ToList();
        Assert.True(scenes.Count >= 2, $"expected two scene calls, saw {scenes.Count}.");

        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, scenes[0].System, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, scenes[0].User, StringComparison.Ordinal);
        // The memory lives in its own HISTORY section, which travels in the scene call's user text; the scene system body
        // must stay free of it (that was the SYSTEM-budget overflow in the live session).
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, scenes[1].System, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.SceneMemoryHeading, scenes[1].User, StringComparison.Ordinal);
        Assert.Contains("The room is theirs for the night and it shows it", scenes[1].User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClosePrompt_CarriesTheScenesLocationAndItsPresentCast()
    {
        await using var harness = await FirstRunFixture.CreateAsync();

        // D-021 (2026-11-28): the OPENING step spends no close - it has just opened the scene, so a closing paragraph on
        // it would end everything it began. The close prompt is proved on the first MOMENT beat instead, which is where the
        // close does its work.
        var first = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(FirstRunFixture.SessionId));
        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.Empty(harness.CloseCompletion.Requests);

        var moment = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(FirstRunFixture.SessionId));
        Assert.Equal(DramaStepStatus.Committed, moment.Status);

        var close = Assert.Single(harness.CloseCompletion.Requests);

        // The scene assertion reads the COMMITTED step current scene rather than a fixture constant, so it proves the
        // close prompt carries the prose the reader actually saw.
        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(FirstRunFixture.SessionId);
        var momentStep = committed.Single(step => step.Kind == DramaStepKind.Moment);
        using var renders = JsonDocument.Parse(momentStep.RendersJson!);
        var scene = renders.RootElement.GetProperty("scene").GetString()!;
        Assert.NotEmpty(scene);

        Assert.Contains("## SCENE", close.User, StringComparison.Ordinal);
        Assert.Contains(scene[..Math.Min(40, scene.Length)], close.User, StringComparison.Ordinal);
        Assert.Contains("## PLACE", close.User, StringComparison.Ordinal);
        Assert.Contains("Location: living-room", close.User, StringComparison.Ordinal);
        Assert.Contains("A room used by the tests.", close.User, StringComparison.Ordinal);
        Assert.Contains("## PRESENT", close.User, StringComparison.Ordinal);
        Assert.Contains("- becky (wife)", close.User, StringComparison.Ordinal);
        Assert.Contains("- ken (husband)", close.User, StringComparison.Ordinal);
    }
}
