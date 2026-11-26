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
/// </summary>
public sealed record SessionPresetOverride(string? PersonalityPresetId, string? SexualSelfPresetId);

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
