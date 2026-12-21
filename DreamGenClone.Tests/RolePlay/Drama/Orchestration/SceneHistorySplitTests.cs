using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-506 (2026-12-19): the scene memory (PREVIOUS PAGE) and the interaction history must name disjoint committed beats.
/// The old history skipped only the newest journal row, so when that row carried no prose the row the scene memory
/// actually used as the previous page was repeated in INTERACTION HISTORY too.
/// </summary>
public sealed class SceneHistorySplitTests
{
    [Fact]
    public void PreviousPage_IsNotRepeatedInInteractionHistory_WhenTheNewestRowHasNoProse()
    {
        var steps = new[]
        {
            Step(1, "Older beat text."),
            Step(2, "The previous page text."),
            Step(3, string.Empty),
        };

        var memory = DramaStepOrchestrator.BuildSceneMemory(steps, stepIndex: 4);
        var history = DramaStepOrchestrator.BuildInteractionHistory(steps, stepIndex: 4);

        Assert.NotNull(memory);
        Assert.Equal("The previous page text.", memory!.Scene);
        Assert.NotNull(history);
        Assert.Contains("[beat 1] Older beat text.", history, StringComparison.Ordinal);
        Assert.DoesNotContain("The previous page text.", history, StringComparison.Ordinal);
    }

    [Fact]
    public void InteractionHistory_ContainsOnlyCommittedBeatsOlderThanThePreviousPage()
    {
        var steps = new[]
        {
            Step(1, "First older beat."),
            Step(2, "Second older beat."),
            Step(3, "The previous page text."),
            Step(4, "The current page is not committed yet."),
        };

        var memory = DramaStepOrchestrator.BuildSceneMemory(steps, stepIndex: 4);
        var history = DramaStepOrchestrator.BuildInteractionHistory(steps, stepIndex: 4);

        Assert.NotNull(memory);
        Assert.Equal("The previous page text.", memory!.Scene);
        Assert.NotNull(history);
        Assert.Contains("[beat 1] First older beat.", history, StringComparison.Ordinal);
        Assert.Contains("[beat 2] Second older beat.", history, StringComparison.Ordinal);
        Assert.DoesNotContain("[beat 3]", history, StringComparison.Ordinal);
        Assert.DoesNotContain("The previous page text.", history, StringComparison.Ordinal);
        Assert.DoesNotContain("The current page", history, StringComparison.Ordinal);
    }

    private static DramaStepRecord Step(int index, string scene)
        => new(
            StepId: $"step:{index}",
            SessionId: "session",
            StepIndex: index,
            Attempt: 1,
            Status: DramaStepStatus.Committed,
            Kind: DramaStepKind.Moment,
            ParentStepId: null,
            InputJson: "{}",
            PlanJson: null,
            IntentionsJson: null,
            EligibilityJson: null,
            DrawsJson: "[]",
            RendersJson: new StepProse(scene, [new PositionProse("becky", null, [], string.Empty, [])], null).ToJson(),
            VerificationJson: null,
            FactsJson: null,
            DeltasJson: null,
            ClockStart: 0,
            ClockEnd: 1,
            StateHashBefore: null,
            StateHashAfter: null,
            FailureJson: null,
            TurnId: null,
            CreatedUtc: DateTime.UtcNow);
}
