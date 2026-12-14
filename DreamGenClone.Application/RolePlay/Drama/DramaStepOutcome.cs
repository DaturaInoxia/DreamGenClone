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
    DramaGranularity? Granularity = null,
    /// <summary>
    /// S3 validation control: do not apply prose-originated PRESENCE facts (moved / arrived / left) for this step. It is
    /// off by default and is never set by the app; the harness sets it for the controlled frame runs, where the prose's
    /// own staging of a room change is not the variable under test and would otherwise move the pair between beats. The
    /// facts are still journaled as discards and deviations, so the run says exactly what it pinned.
    /// </summary>
    bool IgnoreProsePresenceMoves = false,
    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (operator request 2026-11-22): the explicit operator action that TAKES an
    /// available ending. The step it plays is the chosen closing beat (re-evaluated over the current reached basins with
    /// the existing preference rule at the moment the ending is taken) and the session becomes <c>Completed</c>. It is
    /// never set by auto-play: a terminal basin only OFFERS the ending, and the span end is the only forced closing.
    /// </summary>
    bool EndSession = false,
    /// <summary>
    /// D-168 (2026-12-03): run the AGENT DIRECTOR for this step instead of the selector's global argmax. Off by default;
    /// the harness enables it for the intent-based probe until the director is proven and the UI turns it on.
    /// </summary>
    bool AgentDirected = false)
{
    /// <summary>The plain Continue request: no operator input and no forced storylet.</summary>
    public static DramaStepRequest Continue(string sessionId, DramaGranularity? granularity = null, bool agentDirected = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        return new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            null,
            granularity,
            AgentDirected: agentDirected);
    }

    /// <summary>
    /// The explicit "End the story" request: take the ending that is available now. The closing is chosen when this
    /// request runs, never when the offer was first recorded.
    /// </summary>
    public static DramaStepRequest Ending(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        return new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            null,
            Granularity: null,
            EndSession: true);
    }
}

/// <summary>
/// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the ending a terminal basin offered at this step. <see cref="Reason"/>
/// is the completion check's own line (it names the chosen closing, the one it beat, and the theme that decided it);
/// <see cref="BasinKeys"/> are the reached <c>&lt;recognizerId&gt;:&lt;basinId&gt;</c> keys the choice was made over.
/// Nothing is scheduled: the offer is a decision about the state and the closing id is recomputed when the ending is
/// taken (<see cref="DramaStepRequest.EndSession"/>), so a session that keeps playing can be offered again later.
/// </summary>
public sealed record DramaEndingOffer(
    string ClosingStoryletId,
    string Reason,
    IReadOnlyList<string> BasinKeys);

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
    string? ProjectionFailureCode,
    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the ending a terminal basin made available on this step, or null
    /// when there is no offer. When it is set the session is still <c>Running</c>, no closing is scheduled or played,
    /// and play continues; the operator takes the ending with <see cref="DramaStepRequest.EndSession"/> (the closing id
    /// is recomputed then), and only then does the closing beat commit and the session become <c>Completed</c>.
    /// </summary>
    DramaEndingOffer? EndingAvailable = null)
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
/// <see cref="Renders"/> are the accepted position records (all channels), <see cref="SummaryText"/> is the step's recap
/// (null when the optional close call failed or the step has no summary), and the names come from the plan so the
/// projector can write the turn's trigger source and initiator without re-reading the journal.
/// <see cref="AgentDisplayNames"/> is the cast's display name per agent id, and <see cref="SummaryCallId"/> is the
/// journaled close call (null when there is no summary) so the projected rows carry the model that produced them.
/// </summary>
public sealed record DramaProjectionRequest(
    string SessionId,
    string StepId,
    int StepIndex,
    DramaStepKind Kind,
    IReadOnlyList<RenderRecord> Renders,
    string? SummaryText,
    string SceneLocationId,
    string InitiatorDisplayName,
    string TriggerSource,
    IReadOnlyDictionary<string, string> AgentDisplayNames,
    string? SummaryCallId);

/// <summary>
/// The projector's answer. A failure is a value (never an exception) so the orchestrator can retry it and emit
/// <c>DramaProjectionFailed</c> without a recovery catch: the journal is already committed and
/// <c>ProjectionStepIndex</c> stays behind <c>HeadStepIndex</c>, which the next step drains (DATA-MODEL 9.4).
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

/// <summary>
/// DATA-MODEL 9.4: how the orchestrator keeps the reader transcript caught up with the journal head. The invariant never
/// changes — no step plays past an unprojected one — but a lagging projection is DRAINED (bounded, with a retry for a
/// transient store fault) instead of being turned into an operator-facing dead end, and a projection that genuinely keeps
/// failing surfaces a legible error naming the step and the cause.
/// </summary>
public sealed record DramaProjectionPolicy(
    int MaxAttempts = 3,
    int MaxPendingSteps = 100,
    double AttemptTimeoutSeconds = 30,
    double RetryDelayMilliseconds = 250,
    double DrainTimeoutSeconds = 120)
{
    /// <summary>The production policy: three attempts per projected step, 30s each, 250ms/500ms backoff, 2min per drain.</summary>
    public static DramaProjectionPolicy Default { get; } = new();

    /// <summary>The wall-clock bound on one projection attempt (a local transcript write is normally milliseconds).</summary>
    public TimeSpan AttemptTimeout => TimeSpan.FromSeconds(AttemptTimeoutSeconds);

    /// <summary>The pause before the second and later attempts of one projection (attempt × delay).</summary>
    public TimeSpan RetryDelay => TimeSpan.FromMilliseconds(RetryDelayMilliseconds);

    /// <summary>The wall-clock bound on one whole catch-up drain (however many steps are pending).</summary>
    public TimeSpan DrainTimeout => TimeSpan.FromSeconds(DrainTimeoutSeconds);
}

/// <summary>
/// D-192 (2026-12-05): the close call writes the step's SUMMARY, so it is optional by design. A summary that fails or
/// times out never fails the step; the step commits without one, and the failure is journaled as a
/// <c>SummaryFailed</c> event. <see cref="TimeoutSeconds"/> bounds one call so a hung model cannot stall a beat.
/// </summary>
public sealed record DramaClosePolicy(double TimeoutSeconds = 45)
{
    /// <summary>The production policy: one close call, bounded at 45 seconds.</summary>
    public static DramaClosePolicy Default { get; } = new();

    /// <summary>The wall-clock bound on the close call.</summary>
    public TimeSpan Timeout => TimeSpan.FromSeconds(TimeoutSeconds);
}
