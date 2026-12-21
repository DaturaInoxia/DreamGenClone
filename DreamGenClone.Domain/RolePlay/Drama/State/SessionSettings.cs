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
    SortedDictionary<string, SessionPresetOverride>? PresetOverrides = null);
