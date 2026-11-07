using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;


/// <summary>
/// B-170 ARCHITECTURE-V2 section 7 / DATA-MODEL 2.5: one step request. <see cref="OperatorPositions"/> supplies the text
/// of every operator-controlled rendering position (an empty map is a plain Continue);
/// <see cref="PickedStoryletId"/> forces one pinned storylet (the steer/suggestion path). The orchestrator classifies the
/// input into the journal's <c>InputJson</c>.
/// </summary>
public sealed record DramaStepRequest(
    string SessionId,
    IReadOnlyDictionary<string, string> OperatorPositions,
    string? PickedStoryletId,
    DramaGranularity? Granularity = null)
{
    /// <summary>The plain Continue request: no operator input and no forced storylet.</summary>
    public static DramaStepRequest Continue(string sessionId, DramaGranularity? granularity = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        return new DramaStepRequest(sessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), null, granularity);
    }
}

/// <summary>
/// The outcome of one <c>PlayStepAsync</c>. A committed step carries its state hash and whether the session became
/// <c>Completed</c>; a step rejected by a configured policy (verification, reconciliation) is journaled as
/// <see cref="DramaStepStatus.Failed"/> and carries its diagnostic code. Failures that the engine can only report by
/// throwing (a missing storylet, a prompt-budget overflow, an unreadable extraction) journal the failed step first and
/// then rethrow, so state never commits.
/// </summary>
public sealed record DramaStepResult(
    string StepId,
    int StepIndex,
    DramaStepStatus Status,
    DramaStepKind Kind,
    string? FailureCode,
    string? FailureMessage,
    string? StateHashAfter,
    bool SessionCompleted,
    string? ProjectionTurnId,
    bool ProjectionFailed,
    string? ProjectionFailureCode)
{
    /// <summary>A journaled failed attempt: state and head are unchanged.</summary>
    public static DramaStepResult Failed(string stepId, int stepIndex, DramaStepKind kind, string code, string message)
        => new(stepId, stepIndex, DramaStepStatus.Failed, kind, code, message, null, false, null, false, null);
}

/// <summary>
/// The auto-play result (T-S2-58 stops at <c>Completed</c> or the step limit and shows the failure code). It is also the
/// type the session harness consumes.
/// </summary>
public sealed record DramaAutoPlayResult(
    IReadOnlyList<DramaStepResult> Steps,
    bool Completed,
    bool LimitReached,
    DramaStepResult? FailedStep);

/// <summary>
/// B-170 DATA-MODEL 9.4 / T-S2-41: the projection stage's input — the reader-facing material of one committed step.
/// <see cref="Renders"/> are the accepted position records (all channels), <see cref="CloseText"/> is the reader close
/// (null on a step with no moment), and the names come from the plan so the projector can write the turn's trigger
/// source and initiator without re-reading the journal. <see cref="AgentDisplayNames"/> is the cast's display name per
/// agent id, and <see cref="CloseCallId"/> is the journaled close call (null when there is no close) so the projected
/// rows carry the model that produced them.
/// </summary>
public sealed record DramaProjectionRequest(
    string SessionId,
    string StepId,
    int StepIndex,
    DramaStepKind Kind,
    IReadOnlyList<RenderRecord> Renders,
    string? CloseText,
    string SceneLocationId,
    string InitiatorDisplayName,
    string TriggerSource,
    IReadOnlyDictionary<string, string> AgentDisplayNames,
    string? CloseCallId);

/// <summary>
/// The projector's answer. A failure is a value (never an exception) so the orchestrator can emit
/// <c>DramaProjectionFailed</c> without a recovery catch: the journal is already committed and
/// <c>ProjectionStepIndex</c> stays behind <c>HeadStepIndex</c>, which blocks the next step (DATA-MODEL 9.4).
/// </summary>
public sealed record DramaProjectionResult(string? TurnId, bool Failed, string? FailureCode, string? FailureMessage)
{
    /// <summary>A successful projection; <paramref name="turnId"/> is null until the projector writes a turn.</summary>
    public static DramaProjectionResult Projected(string? turnId) => new(turnId, false, null, null);

    /// <summary>A projection failure; the next step is blocked until a catch-up succeeds.</summary>
    public static DramaProjectionResult Failure(string code, string message) => new(null, true, code, message);
}

/// <summary>
/// B-170 ARCHITECTURE-V2 section 8.2 <c>CompatibilityProjector</c> (T-S2-41): the stage-11 seam. T-S2-39 depends only on
/// this port; the real projector (interactions, the turn, <c>DramaSteps.TurnId</c>) is injected in T-S2-41.
/// </summary>
public interface IDramaStepProjector
{
    Task<DramaProjectionResult> ProjectAsync(DramaProjectionRequest request, CancellationToken cancellationToken = default);
}
