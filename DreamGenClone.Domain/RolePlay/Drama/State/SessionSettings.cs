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
    DramaGranularity Granularity = DramaGranularity.Normal);
