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
    /// <para>
    /// D-192 (2026-12-05): the close is now the step's SUMMARY, a recap, and it is never extracted, boundary-checked or
    /// relocation-checked. The field remains accepted for pack compatibility and has no effect; do not turn it on.
    /// </para>
    /// </summary>
    bool? CloseExtraction = null
    ,
    /// <summary>
    /// D-161 §6 B6 (2026-12-02): the open-commitment policy. NULLABLE ON PURPOSE, like
    /// <see cref="CloseExtraction"/>: a pack that does not say how a promise comes due must fail with a named
    /// configuration error, never run on a silent default.
    /// <para>
    /// <see cref="CommitmentsSettings.HorizonMinutes"/> maps every authored horizon tag to the minutes added to the
    /// commitment's commit clock. The numbers are operational policy the operator can tune in the catalogs; the pack
    /// states them explicitly and the reader refuses an unknown tag.
    /// </para>
    /// </summary>
    CommitmentsSettings? Commitments = null,
    /// <summary>
    /// DISPLAY EXPOSURE Slice 2: the encounter actor-risk configuration. Required for a pack that runs encounter acts;
    /// missing/invalid is a named <c>DRAMA-CFG-002</c>, never a code default. Display never reads this block. The
    /// operator-approved starting values live in the pack, not here.
    /// </summary>
    ExposureRiskSettings? ExposureRisk = null);

/// <summary>
/// D-161 §6 B6: how an open commitment becomes due and how many may reach one beat. Every field is authored data (I-02);
/// the engine supplies no literal.
/// </summary>
public sealed record CommitmentsSettings(
    IReadOnlyDictionary<string, int> HorizonMinutes,
    int GraceMinutes,
    IReadOnlyList<string> ImportanceOrder,
    int MaxSurfaced);

/// <summary>
/// ENCOUNTER EXPOSURE Slice 2: the persisted actor-risk calculus. Every value is authored/tunable in the pack; a
/// missing or invalid value fails the encounter gate by name. This block is encounter-only and is never read by display.
/// </summary>
public sealed record ExposureRiskSettings(
    ExposureWillingnessSettings WifeWillingness,
    ExposureStateBonusSettings StateBonus,
    ExposureHusbandCautionSettings HusbandCaution,
    ExposureOtherManSettings OtherMan,
    ExposureHardCeilingsSettings HardCeilings);

public sealed record ExposureWillingnessSettings(
    IReadOnlyDictionary<string, decimal> Weights,
    ExposureTierThresholds TierThresholds);

public sealed record ExposureTierThresholds(decimal Freed, decimal Bare, decimal Undressed);

public sealed record ExposureStateBonusSettings(
    int MaxTiers,
    decimal Threshold,
    IReadOnlyDictionary<string, decimal> Weights);

public sealed record ExposureHusbandCautionSettings(
    decimal WatchfulFloor,
    int NearWatchfulCap,
    int NearObliviousCap,
    int BelievedFarCap,
    int UnknownCap);

public sealed record ExposureOtherManSettings(
    IReadOnlyDictionary<string, decimal> Weights,
    int MaxTierDelta);

public sealed record ExposureHardCeilingsSettings(
    int VisibleBystanderCap,
    int WalkInUnlockedCap,
    int HighTrafficCap,
    int NearbyPeopleCap);
