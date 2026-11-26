using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.sectionBudgets</c> (characters per prompt section).</summary>
/// <remarks>
/// <c>Anchor</c> is the budget of the <c>SETTING AND TIME</c> section: the scenario's standing setting anchor plus the
/// current story time. It is its own key because it is its own section (A5-01/A5-02); the alternative was to charge two
/// unrelated sections to <c>Location</c>, which would make an overflow name the wrong section.
/// </remarks>
public sealed record SectionBudgets(int System, int Self, int Location, int History, int Beliefs, int Contract, int Style, int Format, int Anchor, int Frame);

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.channelFormat</c> (A-35).</summary>
public sealed record ChannelFormat(string PublicTag, string CovertTag, string PrivateTag);

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.modelSeeds</c>.</summary>
public sealed record ModelSeed(string Role, decimal Temperature, decimal TopP, int MaxTokens, string Thinking);

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.autoPlay</c>.</summary>
public sealed record AutoPlay(int MaxSteps);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>EngineSettings.sessionDefaults</c>: pre-fills on session creation (seeded genesisMode = Review, O-12).
/// </summary>
public sealed record SessionDefaults(
    decimal TendencyInfluence,
    decimal CrossingPropensityScale,
    int IntensityFloor,
    int IntensityCeiling,
    GenesisMode GenesisMode);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>EngineSettings</c>: engine-wide settings (one Global entry 'engine'; scenario entries may
/// override fields, A-20).
/// </summary>
public sealed record EngineSettings(
    int SnapshotEveryK,
    int PromptRetentionSteps,
    int SuggestionsTopK,
    decimal TendencyInfluenceCap,
    decimal GenesisClickSpread,
    int MaxRepairsGenesis,
    SectionBudgets SectionBudgets,
    ChannelFormat ChannelFormat,
    IReadOnlyList<ModelSeed> ModelSeeds,
    AutoPlay AutoPlay,
    SessionDefaults SessionDefaults,
    /// <summary>
    /// WHETHER THE CLOSE GOES THROUGH THE SAME EXTRACTOR AS THE SCENE (D-034/D-045, 2026-11-28). When true the prose gate
    /// judges scene + close together, so the closing paragraph's rung, movement and event facts commit exactly as the
    /// scene's do; when false the close is prose only and the state may record less than the page says.
    /// <para>
    /// It is NULLABLE ON PURPOSE. The pack must SAY which behaviour it wants: a missing field is a configuration error with a
    /// named message, never a silent default, which is this programme's rule for every setting. The cost of the true setting
    /// was MEASURED on a real night at +26% calls (session c75b1391: 916 over 46 beats, against 725 over 46 without it) and,
    /// worse, the recorded state came out SHALLOWER than the control night: the second pass re-extracts the scene and can
    /// omit facts the first pass found. It is therefore OFF in the pack until the pass MERGES the close own facts into the
    /// existing verdict instead of replacing it.
    /// </para>
    /// </summary>
    bool? CloseExtraction = null);
