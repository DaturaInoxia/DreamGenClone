using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Domain.RolePlay;

/// <summary>
/// B-170 DATA-MODEL 2.9 (A-13): which engine owns a role-play session. Every pre-existing session is legacy by
/// definition, so the enum's zero value is the correct reading of an old payload; new sessions always set it explicitly.
/// </summary>
public enum RolePlayEngineKind
{
    Legacy = 0,
    Drama = 1,
}

public sealed class RolePlaySession
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Title { get; set; } = "Untitled Role-Play";

    /// <summary>B-170 A-13: the engine that owns this session (legacy role-play or the Drama Engine).</summary>
    public RolePlayEngineKind EngineKind { get; set; } = RolePlayEngineKind.Legacy;

    public string? ScenarioId { get; set; }

    public RolePlaySessionStatus Status { get; set; } = RolePlaySessionStatus.NotStarted;

    public BehaviorMode BehaviorMode { get; set; } = BehaviorMode.TakeTurns;

    public string? ParentSessionId { get; set; }

    public string PersonaName { get; set; } = "You";

    public string PersonaDescription { get; set; } = string.Empty;

    public CharacterPerspectiveMode PersonaPerspectiveMode { get; set; } = CharacterPerspectiveMode.FirstPersonInternalMonologue;

    public string? PersonaTemplateId { get; set; }

    public string PersonaGender { get; set; } = "Unknown";

    public string PersonaRole { get; set; } = "Unknown";

    public string? PersonaRelationTargetId { get; set; }

    public DreamGenClone.Domain.Templates.PhysicalAttributes? PersonaPhysicalAttributes { get; set; }

    /// <summary>The scenario character ID of the persona for this session.</summary>
    public string? PersonaCharacterId { get; set; }

    public List<RolePlayInteraction> Interactions { get; set; } = [];

    /// <summary>Active perspective modes for scenario characters in this session.</summary>
    public List<RolePlayCharacterPerspective> CharacterPerspectives { get; set; } = [];

    /// <summary>When true, narrative blocks are auto-generated during overflow continue.</summary>
    public bool AutoNarrative { get; set; } = true;

    /// <summary>Maximum number of scene-character turns to generate per overflow continue click.</summary>
    public int SceneContinueBatchSize { get; set; } = 3;

    /// <summary>Tracks consecutive NPC/bot turns without user input for turn-taking enforcement.</summary>
    public int ConsecutiveNpcTurns { get; set; }

    /// <summary>Whose turn it is in TakeTurns mode. Reset when user submits a message.</summary>
    public TurnState CurrentTurnState { get; set; } = TurnState.Any;

    /// <summary>Number of consecutive NPC turns before signaling it's the user's turn.</summary>
    public int TurnTakingThreshold { get; set; } = 4;

    /// <summary>Number of recent interactions to include in prompt context window.</summary>
    public int ContextWindowSize { get; set; } = 12;

    /// <summary>Persisted session model override ID (null = use function default).</summary>
    public string? SessionModelId { get; set; }

    /// <summary>Persisted temperature override for this session.</summary>
    public double SessionTemperature { get; set; } = 0.7;

    /// <summary>Persisted top-p override for this session.</summary>
    public double SessionTopP { get; set; } = 0.9;

    /// <summary>Persisted max tokens override for this session.</summary>
    public int SessionMaxTokens { get; set; } = 500;

    /// <summary>Persisted assistant model override ID (null = use function default for RolePlayAssistant).</summary>
    public string? AssistantModelId { get; set; }

    /// <summary>Persisted assistant temperature override.</summary>
    public double AssistantTemperature { get; set; } = 0.7;

    /// <summary>Persisted assistant top-p override.</summary>
    public double AssistantTopP { get; set; } = 0.9;

    /// <summary>Persisted assistant max tokens override.</summary>
    public int AssistantMaxTokens { get; set; } = 2000;

    /// <summary>Selected theme profile for this session.</summary>
    [JsonPropertyName("SelectedThemeProfileId")]
    public string? SelectedThemeProfileId { get; set; }

    /// <summary>Selected RP theme profile for this session.</summary>
    public string? SelectedRPThemeProfileId { get; set; }

    /// <summary>
    /// Per-session theme selections set on session create.
    /// When non-empty, these selections override <see cref="SelectedRPThemeProfileId"/> and the adaptive seed
    /// initializes the tracker exclusively from this list using the stored tier for each theme.
    /// </summary>
    public List<SessionThemeSelection> SessionThemeSelections { get; set; } = [];

    /// <summary>Selected Husband Awareness Profile for this session (engine wire-up deferred).</summary>
    public string? SelectedAwarenessProfileId { get; set; }

    /// <summary>
    /// <summary>Legacy alias — maps old SelectedRankingProfileId → SelectedThemeProfileId during deserialization.</summary>
    [JsonInclude]
    [JsonPropertyName("SelectedRankingProfileId")]
    public string? LegacySelectedRankingProfileId
    {
        get => null; // never serialize under old name
        set { if (value is not null && SelectedThemeProfileId is null) SelectedThemeProfileId = value; }
    }

    /// <summary>Selected intensity profile for this session.</summary>
    public string? SelectedIntensityProfileId { get; set; }

    /// <summary>
    /// Persisted adaptive intensity profile used when pin is off.
    /// This state should not be overwritten when pin is toggled on.
    /// </summary>
    public string? AdaptiveIntensityProfileId { get; set; }

    /// <summary>Selected steering profile for this session.</summary>
    public string? SelectedSteeringProfileId { get; set; }

    /// <summary>Session-level intensity floor override.</summary>
    public string? IntensityFloorOverride { get; set; }

    /// <summary>Session-level intensity ceiling override.</summary>
    public string? IntensityCeilingOverride { get; set; }

    /// <summary>
    /// Sticky continuation-settings override (B-082): pacing, beat style, time shift,
    /// granularity, deepening, scene presence, Climax Mode, Aftermath, and word-count target.
    /// Null = no override (theme markers / phase defaults decide). Persisted with the session.
    /// </summary>
    public ContinuationOverride? ContinuationOverride { get; set; }

    /// <summary>When true, the intensity profile is pinned by the user and auto-adaptation is suppressed.</summary>
    public bool IsIntensityManuallyPinned { get; set; }

    /// <summary>Most recently resolved intensity label used by generation.</summary>
    public string? LastResolvedIntensityLabel { get; set; }

    /// <summary>Most recent resolution reason text.</summary>
    public string? LastResolvedIntensityReason { get; set; }

    /// <summary>When the last resolved intensity snapshot was computed.</summary>
    public DateTime? LastResolvedIntensityUtc { get; set; }

    /// <summary>Last adaptive transition reason code produced by the adaptive engine.</summary>
    public string? AdaptiveIntensityLastTransitionReason { get; set; }

    /// <summary>When the adaptive intensity profile was last changed.</summary>
    public DateTime? AdaptiveIntensityLastTransitionUtc { get; set; }

    /// <summary>Most recent adaptive transition source profile id.</summary>
    public string? AdaptiveIntensityLastFromProfileId { get; set; }

    /// <summary>Most recent adaptive transition destination profile id.</summary>
    public string? AdaptiveIntensityLastToProfileId { get; set; }

    /// <summary>Recent adaptive intensity transition records for diagnostics and UI transparency.</summary>
    public List<AdaptiveIntensityTransitionRecord> AdaptiveIntensityTransitions { get; set; } = [];

    /// <summary>Adaptive theme and stat state updated per interaction. Lives exclusively in V2 tables (RolePlayV2AdaptiveStates); not serialized into PayloadJson.</summary>
    [JsonIgnore]
    public AdaptiveScenarioState AdaptiveState { get; set; } = new();

    /// <summary>
    /// When true, structured RP theme AI guidance notes are included as soft prompt hints.
    /// </summary>
    public bool UseThemeAIGuidanceNotesInPrompt { get; set; } = true;

    /// <summary>
    /// Soft influence weight for structured RP theme AI guidance notes (0-100).
    /// </summary>
    public int ThemeAIGuidanceInfluencePercent { get; set; } = 100;

    /// <summary>
    /// Upper bound on how many structured RP theme AI guidance notes are injected into the prompt.
    /// </summary>
    public int MaxThemeAIGuidanceNotes { get; set; } = 30;

    /// <summary>Decision points already applied in this session.</summary>
    public List<string> AppliedDecisionPointIds { get; set; } = [];

    /// <summary>Decision points deferred for later review.</summary>
    public List<string> DeferredDecisionPointIds { get; set; } = [];

    /// <summary>
    /// When true, the next Continue As turn suppresses narrative generation once, then clears this flag.
    /// Used to keep post-decision direct answers contiguous without an intermediary narrative beat.
    /// </summary>
    public bool SuppressNextNarrativeAfterDecision { get; set; }

    /// <summary>Persisted assistant chat threads for standard chat CRUD behavior.</summary>
    public List<RolePlayAssistantChatThread> AssistantChats { get; set; } = [];

    /// <summary>Currently selected assistant chat thread ID.</summary>
    public string? ActiveAssistantChatId { get; set; }

    /// <summary>
    /// Per-session override for the number of phase milestones to inject into prompts.
    /// Null means use the global RolePlayMemoryOptions.MaxMilestonesToInject default.
    /// </summary>
    public int? MaxMilestonesToInject { get; set; }

    /// <summary>
    /// Per-session override for the number of ArcCompletion entries (prior arcs) to inject.
    /// Null means use the global RolePlayMemoryOptions.MaxArcCompletionsToInject default.
    /// </summary>
    public int? MaxArcCompletionsToInject { get; set; }

    /// <summary>
    /// Per-session override for the number of EncounterCompletion entries (encounter-boundary
    /// memories for the current arc) to inject. Null means use the global
    /// RolePlayMemoryOptions.MaxEncounterCompletionsToInject default.
    /// </summary>
    public int? MaxEncounterCompletionsToInject { get; set; }

    // ── RP Prompt Redesign: per-session prompt configuration (seeded at creation, no code defaults) ──

    /// <summary>
    /// Maximum prompt characters allowed before budget enforcement trims Zone B slots.
    /// Null or &lt;= 0 at runtime causes fail-fast. Seeded with
    /// <see cref="Infrastructure.Configuration.RolePlayPromptOptions.RecommendedInitialMaxPromptChars"/> (35000).
    /// </summary>
    public int? MaxPromptChars { get; set; }

    /// <summary>Turn-based history window for prompt building (replaces ContextWindowSize interaction count for prompts).</summary>
    public int? ContextWindowTurns { get; set; }

    /// <summary>Turn band after which scenario context compresses to 2-3 line summary (FR-012).</summary>
    public int? ScenarioCompressionTurnThreshold { get; set; }

    /// <summary>Number of recent turns with full character+narrative detail (FR-015 Layer 1).</summary>
    public int? HistoryFullDetailTurnBand { get; set; }

    /// <summary>Number of middle turns with narrative-only summaries (FR-015 Layer 2).</summary>
    public int? HistoryNarrativeOnlyTurnBand { get; set; }

    /// <summary>Turn after which long-term memory compresses (FR-016 Tier 1).</summary>
    public int? SessionMemoryLongTermTurnThreshold { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Schema compatibility marker used by RolePlay v2 validation.</summary>
    public string RolePlayV2SchemaVersion { get; set; } = "v2";

    /// <summary>
    /// B-032 production schema generation stamped only by current session-creation paths.
    /// Null identifies a session created before the production baseline.
    /// </summary>
    public int? SceneImageProductionSchemaGeneration { get; set; }

    /// <summary>
    /// Per-character turn overrides keyed by character name (case-insensitive).
    /// Persona ("You") is excluded from this dictionary.
    /// </summary>
    public Dictionary<string, CharacterTurnOverride> CharacterTurnOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Probability (0.0–1.0) that the highest participation-scoring character
    /// leads the turn regardless of PreferredPosition groups. Default 0.15 means
    /// the First/Last position bias is overridden ~15% of turns. Clamped to [0,1] on save.
    /// </summary>
    public double PreferredPositionOverrideChance { get; set; } = 0.15;

    /// <summary>Transient cache of LLM-ordered actor names from last selection. Not persisted.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public List<string>? LastActorOrdering { get; set; }

    /// <summary>Transient composite fingerprint from last selection cache hit. Not persisted.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? LastContextFingerprint { get; set; }

    /// <summary>Transient interaction count at last location detection enqueue. Not persisted.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int LastLocationDetectionInteractionCount { get; set; }
}

public sealed class RolePlayAssistantChatThread
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "New Chat";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public List<RolePlayAssistantChatMessage> Messages { get; set; } = [];
}

public sealed class AdaptiveIntensityTransitionRecord
{
    public string FromProfileId { get; set; } = string.Empty;
    public string ToProfileId { get; set; } = string.Empty;
    public string ReasonCode { get; set; } = string.Empty;
    public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;
    public string Source { get; set; } = "adaptive-engine";
}

public sealed class RolePlayCharacterPerspective
{
    public string CharacterId { get; set; } = string.Empty;
    public string CharacterName { get; set; } = string.Empty;
    public CharacterPerspectiveMode PerspectiveMode { get; set; } = CharacterPerspectiveMode.ThirdPersonExternalOnly;
}

public sealed class RolePlayAssistantChatMessage
{
    public string Role { get; set; } = "assistant";
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
