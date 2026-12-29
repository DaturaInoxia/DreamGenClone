using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>B-170 DATA-MODEL section 4.4: genesis acceptance mode.</summary>
public enum GenesisMode
{
    Review,
    AutoAccept,
}

/// <summary>A chosen tendency and its weight (DATA-MODEL 4.4: <c>tendencies: { tendencyId, weight }[]</c>).</summary>
public sealed record TendencySetting(string TendencyId, decimal Weight);

/// <summary>Intensity band (DATA-MODEL 4.4: <c>intensity: { floor, ceiling, pin? }</c>).</summary>
public sealed record IntensitySettings(int Floor, int Ceiling, int? Pin);

/// <summary>
/// B-193 8.2: the operator's session-creation choice of one agent's layer presets. A null field leaves that layer to the
/// genesis draw (the character's weighted preset options); a set field fixes the preset the genesis draft is built from,
/// so the review screen's next step already shows the re-derived values.
/// <para>
/// D-437 (§0 ruling 11, amended 2026-12-18) / D-512 (2026-12-20) / D-525 (2026-12-21): the four SPEECH pins are
/// per-axis — <see cref="SpeechVocal"/> and <see cref="SpeechExplicit"/> fix that axis's session baseline (the starting
/// value; the engine's progression still climbs inside the character's authored range), <see cref="SpeechAdoration"/>
/// fixes the session's adoration allowance (the wife's cock-adoration ladder, the man's pussy-adoration ladder), and
/// <see cref="SpeechHusbandReference"/> fixes the other man's husband-reference allowance (None/Mention/Compare/Claim).
/// Null leaves the axis to the genesis draw and the character's standing profile. The intensity caps for vocal and
/// adoration are deferred (operator ruling); the explicit rung ceiling stays as ruled.
/// </para>
/// </summary>
public sealed record SessionPresetOverride(
    string? PersonalityPresetId,
    string? SexualSelfPresetId,
    int? SpeechVocal = null,
    int? SpeechExplicit = null,
    SpeechAdoration? SpeechAdoration = null,
    SpeechHusbandReference? SpeechHusbandReference = null);

/// <summary>
/// B-170 DATA-MODEL section 4.4: per-session settings. Every field is required at creation and pre-filled from the
/// scenario setup and <c>EngineSettings.sessionDefaults</c>.
/// </summary>
public sealed record SessionSettings(
    IReadOnlyList<TendencySetting> Tendencies,
    decimal TendencyInfluence,
    decimal CrossingPropensityScale,
    IntensitySettings Intensity,
    SortedDictionary<string, AgentControl> AgentControl,
    string Arrangement,
    GenesisMode GenesisMode,
    bool AutoPlay,
    DramaGranularity Granularity = DramaGranularity.Normal,
    /// <summary>
    /// B-193 8.2: the per-agent preset choices made on the session-creation step. Null (or a missing agent) lets genesis
    /// draw the character's preset as before; a chosen preset is applied when the genesis draft is built.
    /// </summary>
    SortedDictionary<string, SessionPresetOverride>? PresetOverrides = null,
    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): the verification profile this session runs — the catalog entry id of a pinned
    /// <c>VerifierPolicy</c> (<c>verifier.default</c> = Strict, <c>verifier.prose-first</c> = Prose-first). Session
    /// creation selects Strict explicitly; the session-settings popup changes it for this session only. A session whose
    /// settings predate this field resolves to <c>verifier.default</c> by the compatibility ruling (the entry id is the
    /// explicit Strict profile, never a silent fallback); a profile id that names no pinned catalog entry fails with a
    /// named <c>DRAMA-CFG-001</c> diagnostic, never a substituted policy.
    /// </summary>
    string VerificationProfileId = "verifier.default",
    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): the session-settings revision. Every saved settings change (the verification
    /// profile today) increments it; the effective profile and the revision are persisted with each step's verification
    /// record so journal/replay can name which policy accepted or rejected a beat. An in-flight beat and all of its
    /// automatic repair rounds keep the revision captured when the beat began; the next explicitly started beat or
    /// retry reads the saved one.
    /// </summary>
    int SettingsRevision = 0);
