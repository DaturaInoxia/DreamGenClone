using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>D-527 Phase 6 Slice 6C (I-68; DQ-14=A): one real authored candidate offered for mid-session other-man introduction.</summary>
public sealed record DramaCastAdmissionCandidateOption(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string SourceLabel,
    SpeechProfile? SpeechAxes = null);

/// <summary>D-527 Phase 6 Slice 6C (I-68): one role-filtered preset choice for mid-session introduction.</summary>
public sealed record DramaCastAdmissionPresetOption(string PresetId, string Label);

/// <summary>D-527 Phase 6 Slice 6C (I-68; DQ-18=A): one active origin type choice for a required partner dyad.</summary>
public sealed record DramaCastAdmissionOriginOption(string OriginTypeId, string Label);

/// <summary>D-527 Phase 6 Slice 6C (I-68; DQ-18=A): one existing cast member requiring an explicit OriginType with the admitted man.</summary>
public sealed record DramaCastAdmissionPartnerOption(string AgentId, string DisplayName, string Role);

/// <summary>D-527 Phase 6 Slice 6C (I-68): one arrival location choice (authored scenario room or explicit off-stage).</summary>
public sealed record DramaCastAdmissionLocationOption(string LocationId, string Label, bool IsOffStage = false);

/// <summary>D-527 Phase 6 Slice 6C (I-68): one labeled choice on a 4-axis speech pin ladder.</summary>
public sealed record DramaCastAdmissionSpeechChoice(string Value, string Label);

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): UI-backed option set for introducing a brand-new
/// other man mid-session. Every option is loaded from live state, effective setup, and active catalog entries.
/// </summary>
public sealed record DramaCastAdmissionOptions(
    string SessionId,
    string ScenarioId,
    int CurrentOtherManCount,
    int MaxOtherMen,
    bool CanAdmit,
    IReadOnlyList<DramaCastAdmissionCandidateOption> Candidates,
    IReadOnlyList<DramaCastAdmissionPresetOption> PersonalityPresets,
    IReadOnlyList<DramaCastAdmissionPresetOption> SexualSelfPresets,
    IReadOnlyList<DramaCastAdmissionOriginOption> OriginTypes,
    IReadOnlyList<DramaCastAdmissionPartnerOption> RequiredPartners,
    IReadOnlyList<DramaCastAdmissionLocationOption> Locations,
    IReadOnlyList<DramaCastAdmissionSpeechChoice> VocalChoices,
    IReadOnlyList<DramaCastAdmissionSpeechChoice> ExplicitChoices,
    IReadOnlyList<DramaCastAdmissionSpeechChoice> PussyAdorationChoices,
    IReadOnlyList<DramaCastAdmissionSpeechChoice> HusbandReferenceChoices);

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): operator-selected mid-session other-man introduction
/// request. Every field is explicit; missing presets, origins, definitions, or locations fail fast.
/// </summary>
public sealed record DramaCastAdmissionRequest(
    string SessionId,
    string AgentId,
    string CharacterDefinitionId,
    string PersonalityPresetId,
    string SexualSelfPresetId,
    string? ArrivalLocationId,
    IReadOnlyDictionary<string, string> PairOrigins,
    bool OffStage = false,
    string? DisplayName = null,
    string? CircumstancePresetId = null,
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null);

/// <summary>D-527 Phase 6 Slice 6C (I-68): atomic journaled result of a committed mid-session cast admission step.</summary>
public sealed record DramaCastAdmissionResult(
    string StepId,
    int StepIndex,
    string AgentId,
    string DisplayName,
    string? LocationId,
    string StateHashBefore,
    string StateHashAfter,
    int CurrentOtherManCount,
    int MaxOtherMen);

/// <summary>
/// B-170 DATA-MODEL 2.4/7, B-193 8.1: the Drama session service. S2's genesis slice implements draft, edit, accept,
/// auto-accept, and pin; later S2 tasks add the step orchestrator and replay to this same port.
/// </summary>
public interface IDramaSessionService
{
    /// <summary>
    /// B-193 8.1 steps 1-8: loads the pinned setup, builds the deterministic draft, calls <c>DramaGenesis</c>, validates
    /// and applies the proposal, and persists the seed as <see cref="GenesisSeedStatus.Draft"/>. Replaces an existing
    /// draft; throws when the seed is already accepted (an accepted seed is immutable).
    /// </summary>
    /// <summary>
    /// Moves the session's pinned catalog to the versions that are active now, the explicit operator action that
    /// resolves DRAMA-CFG-001 version drift. Refused once a played step has committed, because those steps were decided
    /// against the old pins.
    /// </summary>
    Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Loads the persisted draft; returns null when no genesis seed exists yet.</summary>
    Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies operator edits to an unaccepted draft. Validates the edited seed (GEN-006/007/010/011 and the
    /// contradiction rules) and persists it; an accepted seed cannot be edited (re-genesis by pin only).
    /// </summary>
    Task<GenesisSeed> EditGenesisDraftAsync(string sessionId, GenesisSeed seed, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-193 8.1 step 10: journals step 0 (<c>Kind = Genesis</c>) and its state snapshot atomically, marks the seed
    /// accepted, advances the session to Ready, and emits <c>DramaGenesisCompleted</c>.
    /// </summary>
    Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Creates the draft when needed and accepts it as <c>AutoAccept</c> (auto-play and the first-run test).</summary>
    Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-193 8.4 pin: copies an accepted seed into a new session (new <c>SessionId</c>, <c>DerivedFromSessionId</c> = the
    /// source), journals its step 0 and snapshot, and marks it accepted. The same world starts under a new session.
    /// </summary>
    Task<GenesisSeed> PinGenesisAsync(
        string sourceSessionId,
        string newSessionId,
        long seedValue,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 ARCHITECTURE-V2 section 7 / T-S2-39: runs stages 0-12 for one Continue step. The step is atomic: the state
    /// delta is built in memory, and only a fully verified step commits (step + calls + snapshot + facts in one journal
    /// transaction). A policy-rejected step is journaled as <c>Failed</c> and returns its diagnostic code; an engine
    /// failure journals the failed attempt and rethrows. The state and the session head never move on failure.
    /// </summary>
    /// <summary>
    /// Plays one step. <paramref name="granularity"/> is the operator's choice for THIS beat only: Collapse resolves the
    /// scene in one compressed beat, Normal plays it at the storylet's stepping, PlayOut cuts it into smaller beats. It
    /// changes turns and words, never story time.
    /// </summary>
    Task<DramaStepResult> PlayStepAsync(
        string sessionId,
        DramaGranularity? granularity = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// T-S2-58 / T-S2-39: the auto-play loop. It continues steps until the session is <c>Completed</c>, a step fails, or
    /// <c>EngineSettings.autoPlay.maxSteps</c> is reached.
    /// </summary>
    Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the explicit operator action that takes the ending available now.
    /// The closing storylet is re-evaluated over the current reached basins with the existing preference rule at the
    /// moment this runs, the closing beat plays as one committed <c>Closing</c> step, and the session becomes
    /// <c>Completed</c>. A terminal basin never does this on its own; the span end still forces the closing.
    /// </summary>
    Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): resumes a <c>Completed</c> session. Its status returns to
    /// <c>Running</c>, its completion record is cleared, its facts/state/journal are untouched, and play continues from
    /// the next beat (the committed closing step stays in the journal and the transcript).
    /// </summary>
    Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: re-renders, re-verifies, re-extracts, and re-commits the head step with
    /// its journaled <c>StepPlan</c> and draws. The plan and its draws do not change; only the prose (renders, verifier
    /// records, extraction, and the prose facts committed from it) is redone. The replacement is journaled as the next
    /// attempt at the same index and the superseded attempt stays as <c>Truncated</c>.
    /// </summary>
    Task<DramaStepResult> RetryProseAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: withdraws the head step and plays it again from the state before it with
    /// new draws. The attempt number is raised and mixed into the session seed, so the world advance, selection, and
    /// checks draw new values; the journal keeps the withdrawn attempt and the new one.
    /// </summary>
    Task<DramaStepResult> RetryStepAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): loads the mid-session "Introduce Other Man"
    /// options (capacity, candidate pool, role-filtered presets, required partner origins, locations + off-stage, and
    /// 4-axis speech pin lists) from the session's live state, effective setup, and active catalog.
    /// </summary>
    Task<DramaCastAdmissionOptions> LoadCastAdmissionOptionsAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            "This IDramaSessionService implementation does not support mid-session cast admission options.");

    /// <summary>
    /// D-527 Phase 6 Slice 6C (I-68; DQ-14=A, DQ-16=1+X+R1, DQ-18=A): atomically admits a real authored other man
    /// mid-session as a committed <see cref="DramaStepKind.CastAdmission"/> journal step, extending
    /// <c>PinnedCatalogJson</c> without downgrading existing pins and updating <c>SettingsJson</c>.
    /// </summary>
    Task<DramaCastAdmissionResult> AdmitOtherManAsync(
        DramaCastAdmissionRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            "This IDramaSessionService implementation does not support mid-session cast admission.");

    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): saves the session's verification profile from the session-settings popup. The
    /// selection is stored with the session only (a new settings revision); committed history, the shared catalog and
    /// the in-flight beat are untouched, and saving never invokes a model or retries a failed draft. The profile must
    /// name an active catalog entry; a missing or invalid selection fails by name.
    /// </summary>
    Task<SessionSettings> SaveVerificationProfileAsync(
        string sessionId,
        string verificationProfileId,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            "This IDramaSessionService implementation does not support mid-session settings saves.");
}
