using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-413: the finish beat reads the open act's staging from the committed act plan. New plans carry the position in
/// plan data; an older plan (a live retry or a pinned session) is read from its own <c>Staged:</c> clause.
/// </summary>
public sealed class FinishStagingInheritanceTests
{
    [Fact]
    public void OpenActStagingHint_ReadsTheChosenPositionFromTheActsPlan()
    {
        var open = new OpenAct("wife", "other", "3a", "him inside her", 10, 1);
        var steps = new[]
        {
            Step(9, "{}"),
            Step(10, "{\"stagingPosition\":\"Missionary\"}"),
        };

        Assert.Equal(
            "on her back, him over her or beside her",
            DramaStepOrchestrator.OpenActStagingHint(steps, open));
    }

    [Fact]
    public void OpenActStagingHint_FallsBackToAnOlderPlansStagedClause()
    {
        const string oldPlan = """
            {"positions":[{"contract":{"mustInclude":[
              "The act: him inside her.",
              "Staged: on her back, him over her or beside her.",
              "Stay in that staging for the beat."
            ]}}]}
            """;
        var open = new OpenAct("wife", "other", "3a", "him inside her", 10, 1);

        Assert.Equal(
            "on her back, him over her or beside her",
            DramaStepOrchestrator.OpenActStagingHint([Step(10, oldPlan)], open));
    }

    [Fact]
    public void OpenActStagingHint_IsNullWhenTheActHasNoPlanAtItsStartStep()
    {
        var open = new OpenAct("wife", "other", "3a", "him inside her", 10, 1);

        Assert.Null(DramaStepOrchestrator.OpenActStagingHint([Step(11, "{}")], open));
    }

    [Fact]
    public void PreviousStagingPosition_ReadsThePreviousPlansPosition_OrNull()
    {
        Assert.Equal(
            "Standing",
            DramaStepOrchestrator.PreviousStagingPosition([Step(4, "{\"stagingPosition\":\"Standing\"}")]));
        Assert.Null(DramaStepOrchestrator.PreviousStagingPosition([Step(5, "{}")]));
        Assert.Null(DramaStepOrchestrator.PreviousStagingPosition([]));
    }

    private static DramaStepRecord Step(int stepIndex, string planJson)
        => new(
            StepId: $"step-{stepIndex}",
            SessionId: "session-1",
            StepIndex: stepIndex,
            Attempt: 1,
            Status: DramaStepStatus.Committed,
            Kind: DramaStepKind.Moment,
            ParentStepId: null,
            InputJson: "{}",
            PlanJson: planJson,
            IntentionsJson: null,
            EligibilityJson: null,
            DrawsJson: "[]",
            RendersJson: null,
            VerificationJson: null,
            FactsJson: null,
            DeltasJson: null,
            ClockStart: null,
            ClockEnd: null,
            StateHashBefore: null,
            StateHashAfter: null,
            FailureJson: null,
            TurnId: null,
            CreatedUtc: DateTime.UtcNow);
}
