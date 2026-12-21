namespace DreamGenClone.Application.RolePlay;

public enum SceneBeatBatchPhase
{
    NotStarted = 0,
    Beats = 1,
    Items = 2,
    Moments = 3,
    Enrichments = 4
}

public enum SceneBeatBatchItemStatus
{
    Created = 0,
    AlreadyExists = 1,
    Failed = 2
}

public enum SceneBeatBatchRunState
{
    Running = 0,
    Completed = 1,
    Stopped = 2,
    Failed = 3
}

public sealed record SceneBeatBatchItemSnapshot(
    string Label,
    SceneBeatBatchItemStatus Status,
    string? Error);

public sealed record SceneBeatBatchPhaseSnapshot(
    int Total,
    int Processed,
    string? CurrentLabel,
    IReadOnlyList<SceneBeatBatchItemSnapshot> Items);

public sealed record SceneBeatBatchProgressSnapshot(
    string SessionId,
    SceneBeatBatchRunState State,
    SceneBeatBatchPhase Phase,
    bool IncludesEnrichments,
    SceneBeatBatchPhaseSnapshot Beats,
    SceneBeatBatchPhaseSnapshot Items,
    SceneBeatBatchPhaseSnapshot Moments,
    SceneBeatBatchPhaseSnapshot Enrichments,
    DateTime? StartedUtc,
    DateTime? CompletedUtc,
    string? Error)
{
    public bool IsRunning => State == SceneBeatBatchRunState.Running;
}

/// <summary>
/// Drives the session-wide, strictly sequential, create-only beat pipeline batch: Beat Catalogues for
/// every completed turn, then a Beat Production plan (item) for every beat, then a Moment Set for every
/// plan, then — only when the operator selected it at start — a Moment Enrichment for every moment of
/// every complete set. Existing records are never replaced; a failed item is recorded and the loop moves on.
/// </summary>
public interface ISceneBeatBatchGenerationService
{
    /// <summary>
    /// Starts the batch for the session. Throws when a batch is already running for it. The operator's
    /// <paramref name="includeMomentEnrichment"/> choice decides whether the run continues past Moment
    /// discovery into per-moment enrichment; there is no default — the caller must pass the choice.
    /// </summary>
    void Start(string sessionId, bool includeMomentEnrichment);

    /// <summary>Requests the running batch to stop after the item currently in flight. Returns false when no batch is running.</summary>
    bool Stop(string sessionId);

    SceneBeatBatchProgressSnapshot? GetProgress(string sessionId);
}
