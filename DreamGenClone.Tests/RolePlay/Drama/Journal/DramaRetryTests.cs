using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: retry prose keeps the plan and the draws and only re-renders the prose;
/// retry step withdraws the attempt and draws new values. Both keep the superseded attempt in the journal.
/// </summary>
public sealed class DramaRetryTests
{
    private const string RetryRender = "<public>He answers with a slow smile and lets the silence work for him.</public>";
    private const string RetryClose = "The moment turns, and the room seems to lean in with it.";

    [Fact]
    public async Task RetryProse_KeepsThePlanAndDraws_AndOnlyReRendersTheProse()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.CloseText,
            DramaStepHarness.ExtractionEmpty,
            RetryRender,
            DramaStepHarness.VerifierPass,
            RetryClose,
            DramaStepHarness.ExtractionEmpty);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var superseded = Assert.Single(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var retried = await harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 1);

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(1, retried.StepIndex);
        Assert.NotEqual(first.StepId, retried.StepId);

        // The outcome does not change: same plan, same draws, no prose fact in either attempt.
        Assert.Equal(first.StateHashAfter, retried.StateHashAfter);

        var rows = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(2, rows.Count);
        var old = Assert.Single(rows, row => row.Attempt == 1);
        var replacement = Assert.Single(rows, row => row.Attempt == 2);

        Assert.Equal(DramaStepStatus.Truncated, old.Status);
        Assert.Equal(DramaStepStatus.Committed, replacement.Status);
        Assert.Equal(superseded.PlanJson, replacement.PlanJson);
        Assert.Equal(superseded.DrawsJson, replacement.DrawsJson);

        // Only the prose moved: the render and the close are the new ones, and the calls are journaled for the new attempt.
        Assert.NotNull(replacement.RendersJson);
        Assert.Contains("slow smile", replacement.RendersJson!, StringComparison.Ordinal);
        Assert.DoesNotContain("holds his gaze", replacement.RendersJson!, StringComparison.Ordinal);
        Assert.NotNull(replacement.VerificationJson);
        Assert.Equal(4, await CountCallsAsync(harness, replacement.StepId));

        var head = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(replacement.StepId, head.StepId);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(1, session!.HeadStepIndex);
        Assert.Equal(replacement.StateHashAfter, session.HeadStateHash);
    }

    [Fact]
    public async Task RetryStep_DrawsNewValues_AndKeepsBothAttempts()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.CloseText,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.CloseText,
            DramaStepHarness.ExtractionEmpty);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var superseded = Assert.Single(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var retried = await harness.Orchestrator.RetryStepAsync(DramaStepHarness.SessionId, 1);

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(1, retried.StepIndex);
        Assert.NotEqual(first.StepId, retried.StepId);

        var rows = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(2, rows.Count);
        var old = Assert.Single(rows, row => row.Attempt == 1);
        var replacement = Assert.Single(rows, row => row.Attempt == 2);

        Assert.Equal(DramaStepStatus.Truncated, old.Status);
        Assert.Equal(DramaStepStatus.Committed, replacement.Status);
        Assert.Equal(superseded.StepId, old.StepId);

        // The attempt number is mixed into the draw seed, so the retried step draws new values.
        Assert.NotEqual(superseded.DrawsJson, replacement.DrawsJson);
        Assert.NotEqual(superseded.StateHashAfter, replacement.StateHashAfter);

        var head = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.Equal(replacement.StepId, head.StepId);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(1, session!.HeadStepIndex);
        Assert.Equal(replacement.StateHashAfter, session.HeadStateHash);
    }

    [Fact]
    public async Task RetryProse_GenesisStep_IsRejected()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.CloseText,
            DramaStepHarness.ExtractionEmpty);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 0));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
    }

    private static async Task<int> CountCallsAsync(DramaStepHarness harness, string stepId)
    {
        await using var connection = harness.Db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE StepId = $stepId;";
        command.Parameters.AddWithValue("$stepId", stepId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
