using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.sectionBudgets</c> (characters per prompt section).</summary>
/// <remarks>
/// <c>Anchor</c> is the budget of the <c>SETTING AND TIME</c> section: the scenario's standing setting anchor plus the
/// current story time. It is its own key because it is its own section (A5-01/A5-02); the alternative was to charge two
/// unrelated sections to <c>Location</c>, which would make an overflow name the wrong section.
/// </remarks>
public sealed record SectionBudgets(int System, int Self, int Location, int History, int Beliefs, int Contract, int Style, int Format, int Anchor);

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
    SessionDefaults SessionDefaults);
