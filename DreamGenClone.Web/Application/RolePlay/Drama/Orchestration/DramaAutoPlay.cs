using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// B-170 T-S2-58 / EDITORS-S2 section 6: the auto-play loop. It plays consecutive steps through
/// <see cref="IDramaSessionService.PlayStepAsync"/> and stops on the first of three limits:
/// <list type="bullet">
/// <item>the session reports <see cref="DramaStepResult.SessionCompleted"/> — <see cref="DramaAutoPlayResult.Completed"/>;</item>
/// <item>a step is journaled as <see cref="DramaStepStatus.Failed"/> — the result carries that step, so its diagnostic
/// code and message are surfaced instead of being swallowed;</item>
/// <item>the requested step limit is reached — <see cref="DramaAutoPlayResult.LimitReached"/>.</item>
/// </list>
/// The loop is bounded by the step limit, so it can never run forever: at most <c>maxSteps</c> calls are made. The
/// overload that takes a step delegate exists so the orchestrator's catalog-configured <c>PlayToEndAsync</c> and the
/// workspace's auto-play button share this one implementation.
/// </summary>
public static class DramaAutoPlay
{
    /// <summary>
    /// Plays at most <paramref name="maxSteps"/> steps of <paramref name="sessionId"/> through the session service.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSteps"/> is less than 1.</exception>
    public static Task<DramaAutoPlayResult> RunAsync(
        IDramaSessionService session,
        string sessionId,
        int maxSteps,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        return RunAsync(
            token => session.PlayStepAsync(sessionId, DramaGranularity.Normal, token),
            maxSteps,
            cancellationToken);
    }

    /// <summary>
    /// S2: the same loop at a PINNED pacing. The validation harness uses it to play a run at Collapse or PlayOut without
    /// changing the session's standing choice; the app keeps the overload above (Normal).
    /// </summary>
    public static Task<DramaAutoPlayResult> RunAsync(
        IDramaSessionService session,
        string sessionId,
        int maxSteps,
        DramaGranularity granularity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        return RunAsync(
            token => session.PlayStepAsync(sessionId, granularity, token),
            maxSteps,
            cancellationToken);
    }

    /// <summary>
    /// Plays at most <paramref name="maxSteps"/> steps through <paramref name="playStep"/>. This is the shared loop the
    /// session service overload delegates to; it performs exactly one call per step and never retries a failed step.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSteps"/> is less than 1.</exception>
    public static async Task<DramaAutoPlayResult> RunAsync(
        Func<CancellationToken, Task<DramaStepResult>> playStep,
        int maxSteps,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(playStep);
        if (maxSteps < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxSteps),
                maxSteps,
                "The auto-play step limit must be at least 1.");
        }

        var steps = new List<DramaStepResult>(maxSteps);
        for (var i = 0; i < maxSteps; i++)
        {
            var result = await playStep(cancellationToken);
            steps.Add(result);

            if (result.Status == DramaStepStatus.Failed)
            {
                return new DramaAutoPlayResult(steps, Completed: false, LimitReached: false, FailedStep: result);
            }

            if (result.SessionCompleted)
            {
                return new DramaAutoPlayResult(steps, Completed: true, LimitReached: false, FailedStep: null);
            }
        }

        return new DramaAutoPlayResult(steps, Completed: false, LimitReached: true, FailedStep: null);
    }
}
