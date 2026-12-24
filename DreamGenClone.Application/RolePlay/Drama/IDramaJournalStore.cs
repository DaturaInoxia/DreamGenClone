using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>B-170 DATA-MODEL section 2.5: a journal step's lifecycle.</summary>
public enum DramaStepStatus
{
    Committed,
    Failed,
    Truncated,
}

/// <summary>B-170 DATA-MODEL section 2.5: what a step does.</summary>
public enum DramaStepKind
{
    Genesis,
    Opening,
    Moment,
    TimeSkip,
    Closing,
    /// <summary>
    /// STEP 11 (TIME-AND-OCCASIONS §3.4): a PASSED activity. The step renders nothing, commits one sentence of prose
    /// (the plan's <c>arenaChoice.card.prose</c>) and one or two low-resolution facts, and advances the clock to the
    /// activity's end. It is the montage beat the chooser writes instead of a scene, and it is deliberately distinct from
    /// <see cref="Moment"/> (which must render) and from <see cref="TimeSkip"/> (which has no prose at all).
    /// </summary>
    Montage,
    /// <summary>
    /// D-527 Phase 5 Slice 5B (I-68, DQ-16=1+X+R1): an atomic mid-session cast admission step. It commits a new
    /// other-man actor, required directed dyads (DQ-18=A), reason tracks, resolved speech/preset refs, initial wardrobe
    /// and arrival facts, and recorded RNG draws without mutating prior steps or joining any open encounter (DQ-4).
    /// </summary>
    CastAdmission,
}

/// <summary>
/// B-170 DATA-MODEL section 2.5: one journal entry. JSON columns are pre-serialized by the orchestrator
/// (its <c>StepPlan</c>, <c>RngDraw[]</c>, step prose payload (<c>StepProse</c>), verifier result, committed facts, and
/// deltas); the store persists them verbatim.
/// </summary>
public sealed record DramaStepRecord(
    string StepId,
    string SessionId,
    int StepIndex,
    int Attempt,
    DramaStepStatus Status,
    DramaStepKind Kind,
    string? ParentStepId,
    string InputJson,
    string? PlanJson,
    string? IntentionsJson,
    string? EligibilityJson,
    string DrawsJson,
    string? RendersJson,
    string? VerificationJson,
    string? FactsJson,
    string? DeltasJson,
    int? ClockStart,
    int? ClockEnd,
    string? StateHashBefore,
    string? StateHashAfter,
    string? FailureJson,
    string? TurnId,
    DateTime CreatedUtc);

/// <summary>B-170 DATA-MODEL section 2.6: one journaled LLM call.</summary>
public sealed record DramaLlmCallRecord(
    string CallId,
    string SessionId,
    string StepId,
    string Role,
    string Purpose,
    int Attempt,
    string ModelIdentifier,
    string ProviderName,
    string? RequestJson,
    string ResponseText,
    string? ParsedJson,
    int DurationMs,
    DateTime CreatedUtc,
    DateTime? CompactedUtc);

/// <summary>B-170 DATA-MODEL section 2.7: one state snapshot (the serialized <see cref="DramaState"/>).</summary>
public sealed record DramaSnapshotRecord(
    string SessionId,
    int StepIndex,
    string StateHash,
    string StateJson,
    DateTime CreatedUtc);

/// <summary>B-170 DATA-MODEL section 2.8: a persisted fact (args already serialized).</summary>
public sealed record DramaFactRecord(
    string FactId,
    string SessionId,
    int StepIndex,
    string FactTypeId,
    string ArgsJson,
    string Provenance,
    string Channel,
    bool Truth,
    int ClockMinute,
    bool IsMilestone,
    string? PlannedCheckId,
    string? EvidenceSpan);

/// <summary>B-170 DATA-MODEL section 2.8: a persisted belief (the head value for a proposition).</summary>
public sealed record DramaBeliefRecord(
    string SessionId,
    string HolderId,
    string PropositionKey,
    bool BelievedValue,
    decimal Confidence,
    int Level,
    string? AboutAgentId,
    string Pretence,
    string? SourceFactId,
    int StepIndex);

/// <summary>
/// B-170 DATA-MODEL section 2.7: the journal head = the latest snapshot plus the committed deltas after it.
/// </summary>
public sealed record DramaHeadState(
    DramaSnapshotRecord Snapshot,
    IReadOnlyList<DramaStepRecord> DeltasSinceSnapshot);

/// <summary>
/// B-170 DATA-MODEL sections 2.5-2.8: persistence for <c>DramaSteps</c>, <c>DramaLlmCalls</c>,
/// <c>DramaStateSnapshots</c>, <c>DramaFacts</c>, and <c>DramaBeliefs</c>.
/// </summary>
public interface IDramaJournalStore
{
    /// <summary>
    /// Appends a step and its LLM calls in one transaction. A committed step is protected by the unique
    /// committed index (<c>SessionId, StepIndex</c> where <c>Status = 'Committed'</c>); a second committed
    /// step at the same index throws and rolls back the whole append. Failed attempts are kept, never deleted.
    /// </summary>
    Task AppendStepAsync(DramaStepRecord step, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken cancellationToken = default);

    /// <summary>Committed steps for a session, in replay order (<c>StepIndex</c> ascending).</summary>
    Task<IReadOnlyList<DramaStepRecord>> LoadCommittedStepsAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-39: appends one committed step, its LLM calls, the after-state snapshot, and the step's committed facts in a
    /// single transaction. The step's <c>DeltasJson</c> carries the state delta, so the journal is the replay source.
    /// </summary>
    Task AppendCommittedStepAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// D-527 Phase 6: appends one committed step, its LLM calls, its after-state snapshot, and its committed facts AND
    /// updates the <c>DramaSessions</c> header (<c>PinnedCatalogJson</c>, <c>SettingsJson</c>, <c>HeadStepIndex</c>,
    /// <c>HeadStateHash</c>, <c>ProjectionStepIndex</c>, <c>Status</c>, <c>UpdatedUtc</c>) in a single SQLite
    /// transaction so the journal and session header can never be observed half-applied.
    /// </summary>
    Task AppendCommittedStepAndUpdateSessionAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        DramaSessionRecord updatedSession,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 DATA-MODEL 7: journals the genesis LLM calls before the step exists (the draft is produced before it is
    /// accepted). The calls carry their future step-0 <c>StepId</c>; the step row is written atomically at accept.
    /// </summary>
    Task AppendLlmCallsAsync(string sessionId, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-193 8.1 step 10: appends the step 0 (<c>Kind = Genesis</c>) record, its LLM calls, its state snapshot, and its
    /// backstory facts in one transaction.
    /// </summary>
    Task AppendGenesisAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default);

    /// <summary>Every step for a session (every status), ordered by <c>StepIndex</c> then <c>Attempt</c>.</summary>
    Task<IReadOnlyList<DramaStepRecord>> LoadStepsAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-41: one journal step by id, or <c>null</c> when absent. The compatibility projector uses it to read the
    /// committed plan and the already-projected <c>TurnId</c>, so a re-projection is keyed by the same step.
    /// </summary>
    Task<DramaStepRecord?> LoadStepAsync(string sessionId, string stepId, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-41: records <c>DramaSteps.TurnId</c> after the compatibility projector wrote the legacy turn. Re-projecting
    /// the same step sees the id and never starts a second turn (DATA-MODEL 9.4 idempotency keyed by <c>StepId</c>).
    /// </summary>
    Task SetStepTurnIdAsync(string sessionId, string stepId, string turnId, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-41: every journaled LLM call of a session, in creation order. The projector copies each render's model
    /// identifier and provider onto the legacy interaction (DATA-MODEL 9.1) without inventing values.
    /// </summary>
    Task<IReadOnlyList<DramaLlmCallRecord>> LoadLlmCallsAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Serializes <paramref name="state"/> with <see cref="DramaJson"/> and hashes it with <see cref="StateHasher"/>.</summary>
    Task WriteSnapshotAsync(DramaState state, CancellationToken cancellationToken = default);

    Task<DramaSnapshotRecord?> LoadLatestSnapshotAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Head load = latest snapshot + committed deltas since it; <c>null</c> when no snapshot exists.</summary>
    Task<DramaHeadState?> LoadHeadAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Appends facts (append-only; <c>FactId</c> is unique). Args are serialized with <see cref="DramaJson"/>.</summary>
    Task WriteFactsAsync(string sessionId, IReadOnlyList<Fact> facts, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DramaFactRecord>> LoadFactsAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Upserts beliefs keyed by <c>(HolderId, PropositionKey)</c>; confidence is stored invariant-culture.</summary>
    Task WriteBeliefsAsync(string sessionId, int stepIndex, IReadOnlyList<Belief> beliefs, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DramaBeliefRecord>> LoadBeliefsAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-40 / ARCHITECTURE-V2 section 15: the earliest snapshot at or before <paramref name="maxStepIndex"/>. Replay
    /// starts there, so the hash chain covers every committed step after it (the earliest snapshot is step 0 for a
    /// session whose genesis journaled one).
    /// </summary>
    Task<DramaSnapshotRecord?> LoadEarliestSnapshotAsync(
        string sessionId,
        int maxStepIndex,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The at most <paramref name="count"/> most recent state snapshots at or before <paramref name="maxStepIndex"/>, in
    /// ascending step order (oldest first). This is the committed-beat history the presence diagnostics read: the
    /// isolation guard counts how many consecutive beats a principal has stood alone, and a diagnostic must not become a
    /// full journal replay. Replay itself still starts at the EARLIEST snapshot (<see cref="LoadEarliestSnapshotAsync"/>).
    /// </summary>
    Task<IReadOnlyList<DramaSnapshotRecord>> LoadRecentSnapshotsAsync(
        string sessionId,
        int maxStepIndex,
        int count,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-40: marks the committed steps at or after <paramref name="stepIndex"/> <see cref="DramaStepStatus.Truncated"/>
    /// and drops their after-state snapshots and projected facts, so a retried attempt can commit at that index. Journal
    /// rows are kept: an attempt is never deleted, it is superseded.
    /// </summary>
    Task TruncateAsync(string sessionId, int stepIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-40: replaces the committed journal from <paramref name="step"/>'s index (inclusive) with the new attempt. In
    /// one transaction it truncates the superseded rows, drops their snapshots and facts, and appends the new committed
    /// step, its LLM calls, its after-state snapshot, and its facts, so a replaced step and its replacement can never be
    /// observed half-applied. "Retry prose" uses this to re-render a step with the same plan.
    /// </summary>
    Task AppendReplacementStepAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default);
}
