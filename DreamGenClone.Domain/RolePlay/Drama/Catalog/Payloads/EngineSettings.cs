using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>EngineSettings.sectionBudgets</c> (characters per prompt section).</summary>
/// <remarks>
/// <c>Anchor</c> is the budget of the <c>SETTING AND TIME</c> section: the scenario's standing setting anchor plus the
/// current story time. It is its own key because it is its own section (A5-01/A5-02); the alternative was to charge two
/// unrelated sections to <c>Location</c>, which would make an overflow name the wrong section.
/// </remarks>
public sealed record SectionBudgets(int System, int Self, int Location, int History, int Beliefs, int Contract, int Style, int Format, int Anchor, int Frame, int Speech);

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
    ExposureRiskSettings? ExposureRisk = null,
    /// <summary>
    /// D-437 (§0 ruling 8): the speech-progression policy. Required when an encounter's dialogue bands are computed;
    /// missing/invalid is a named <c>DRAMA-CFG-002</c>, never a code default. Every value is authored data (I-02): the
    /// arousal thresholds and the climb steps ARE the within-encounter progression, so the pack states them and no C#
    /// literal stands in for one.
    /// </summary>
    SpeechSettings? Speech = null,
    /// <summary>
    /// D-513: the target-response verdict policy. Required for every advance response: one authored row per act band,
    /// read against the raw, UNCAPPED willingness. A non-act offer reads band 1's row. There is no code default or
    /// calculated fallback: a band with no row fails <c>DRAMA-CFG-002</c> by name.
    /// </summary>
    AdvanceResponseSettings? AdvanceResponse = null,
    /// <summary>D-527/Handoff 04: the finish menu's wife-heat gate is authored, persisted engine policy.</summary>
    FinishSettings? Finish = null,
    EncounterSettings? Encounter = null,
    /// <summary>D-527 Phase 3: authored director agent-policy utilities and urgency bounds.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DirectorPolicySettings? Director = null,
    /// <summary>D-527 Phase 3: authored claim-mode attachment ceiling, theme/husband bonuses, and arrangement weights.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ClaimModeSettings? ClaimModes = null,
    /// <summary>D-527 Phase 3: authored display-only risk floor, proximity risks, and thrill bonus.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DisplayRiskSettings? DisplayRisk = null,
    /// <summary>D-527 Phase 3: authored affair-placement house multipliers.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlacementSettings? Placement = null,
    /// <summary>D-527 Phase 4: authored post-encounter window bounds.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PostEncounterSettings? PostEncounter = null,
    /// <summary>D-527 Phase 5: authored default private-channel word and sentence bounds.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PrivateTargetSettings? PrivateTarget = null,
    /// <summary>D-592: authored husband awareness gains (attentiveness and perceptiveness) and per-step caps.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AwarenessSettings? Awareness = null,
    /// <summary>D-621 Slice 1: plan-time public-surface witness weights and knowledge floor. Required; no code defaults.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HusbandWitnessSettings? HusbandWitness = null,
    /// <summary>D-621 R2-04 (Option 3): the authored husband disposition response thresholds shared by the public-surface witness, the display witness and the watcher pass. Required; no code defaults.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HusbandResponseSettings? HusbandResponse = null,
    /// <summary>D-621 Slice 4: seeded oblivious-husband interrupt event policy. Required; no code defaults.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HusbandInterruptSettings? HusbandInterrupt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RouteSettings? Routes = null)
{
    public FinishSettings RequireFinish()
        => Finish ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.finish is required; finish heat and refractory policy has no code defaults.");

    public PostEncounterSettings RequirePostEncounter()
        => PostEncounter ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.postEncounter is required; post-encounter window bounds have no code defaults.");

    public PrivateTargetSettings RequirePrivateTarget()
        => PrivateTarget ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.privateTarget is required; position private word and sentence targets have no code defaults.");

    public DirectorPolicySettings RequireDirector()
        => Director ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.director is required; director utility and urgency bounds have no code defaults.");

    public ClaimModeSettings RequireClaimModes()
        => ClaimModes ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.claimModes is required; claim-mode weights and bonuses have no code defaults.");

    public DisplayRiskSettings RequireDisplayRisk()
        => DisplayRisk ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.displayRisk is required; display risk and thrill policy has no code defaults.");

    public PlacementSettings RequirePlacement()
        => Placement ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.placement is required; affair placement house multipliers have no code defaults.");

    public AwarenessSettings RequireAwareness()
        => Awareness ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.awareness is required; husband awareness gain policy has no code defaults.");

    public HusbandWitnessSettings RequireHusbandWitness()
        => HusbandWitness ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.husbandWitness is required; husband public-surface witness policy has no code defaults.");

    public HusbandResponseSettings RequireHusbandResponse()
        => HusbandResponse ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.husbandResponse is required; husband response thresholds have no code defaults.");

    public HusbandInterruptSettings RequireHusbandInterrupt()
        => HusbandInterrupt ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.husbandInterrupt is required; oblivious-husband interrupt policy has no code defaults.");

    public RouteSettings RequireRoutes()
        => Routes ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.routes is required; encounter route thresholds and alignment have no code defaults.");
}

/// <summary>D-628: authored encounter-route readiness and alignment policy. Missing or invalid values fail DRAMA-CFG-002.</summary>
public sealed record RouteSettings(
    [property: JsonRequired] int PrivateRoomMinAdmittedBand,
    [property: JsonRequired] int WillingSlipMinAdmittedBand,
    [property: JsonRequired] int MinPartyBeatsBeforeWillingRoute,
    [property: JsonRequired] decimal CoverRouteAlignment,
    [property: JsonRequired] decimal TalkSlipRouteAlignment,
    [property: JsonRequired] decimal WillingSlipRouteAlignment,
    [property: JsonRequired] decimal PrivateRoomRouteAlignment,
    [property: JsonRequired] bool NonFinishEndEnabled);

/// <summary>
/// D-621 Slice 1: authored plan-time husband witness policy. Perception propensity is the weighted average of
/// perceptiveness and attentiveness (both 0..100, weights sum to 1); knowledge is "knows" when he perceives and his
/// attentiveness is at least the authored attentive floor. Missing or invalid values fail DRAMA-CFG-002.
/// </summary>
public sealed record HusbandWitnessSettings(
    [property: JsonRequired] decimal PerceptivenessWeight,
    [property: JsonRequired] decimal AttentivenessWeight,
    [property: JsonRequired] decimal AttentiveFloor);

/// <summary>
/// D-621 R2-04 (Option 3): the husband's disposition response thresholds, shared by the public-surface witness
/// (`HusbandWitness`), the display witness (`DisplayWitness`) and the covert watcher pass (`WatcherPass`). The
/// cascade is confront → give-space (public-surface witness only) → join → watch → the `HusbandAcceptance`
/// acceptance fallback → pretends. The acceptance fallback and the watcher's perceptiveness floor remain owned by
/// their own policies. Missing or invalid values fail <c>DRAMA-CFG-002</c>.
/// </summary>
public sealed record HusbandResponseSettings(
    [property: JsonRequired] decimal ConfrontJealousy,
    [property: JsonRequired] decimal ConfrontTension,
    [property: JsonRequired] decimal ConfrontDiscretion,
    [property: JsonRequired] decimal GiveSpaceCompersionFloor,
    [property: JsonRequired] decimal GiveSpaceVoyeurismCeiling,
    [property: JsonRequired] decimal JoinCompersion,
    [property: JsonRequired] decimal JoinAssertiveness,
    [property: JsonRequired] decimal WatchVoyeurism,
    [property: JsonRequired] decimal WatchRiskTolerance);

/// <summary>
/// D-621 Slice 4: authored oblivious-husband interrupt event policy. The event is eligible only for a husband whose
/// perceptiveness is at or below the authored ceiling. Chance is the base plus the authored location/occupancy terms
/// (WalkIn, high Traffic, EncounterRisk) and is clamped to [0, 1] by the caller's named stream. Missing or invalid values
/// fail DRAMA-CFG-002.
/// </summary>
public sealed record HusbandInterruptSettings(
    [property: JsonRequired] decimal BaseChance,
    [property: JsonRequired] decimal WalkInChance,
    [property: JsonRequired] decimal TrafficChance,
    [property: JsonRequired] decimal EncounterRiskChance,
    [property: JsonRequired] decimal ObliviousPerceptivenessCeiling);

/// <summary>
/// D-592 (2026-12-27): authored awareness gains when the husband notices a sign or experiences a near-discovery,
/// with per-step caps. Required on EngineSettings; missing or invalid values fail DRAMA-CFG-002 with no code defaults.
/// </summary>
public sealed record AwarenessSettings(
    [property: JsonRequired] decimal AttentivenessPerNoticed,
    [property: JsonRequired] decimal PerceptivenessPerNoticed,
    [property: JsonRequired] decimal AttentivenessPerNearDiscovery,
    [property: JsonRequired] decimal PerceptivenessPerNearDiscovery,
    [property: JsonRequired] decimal MaxAttentivenessGainPerStep,
    [property: JsonRequired] decimal MaxPerceptivenessGainPerStep);

/// <summary>
/// D-513: the authored per-band advance-response table. Each row names one act band's accept/compromise/defer floors on
/// the raw willingness scale. A non-act advance uses <see cref="NonActBand"/>. The validator and the runtime both
/// require unique, contiguous bands starting at 1, ordered floors in each row, and monotonic floors across bands. No
/// stage, counter or turn count is read; a missing row is a configuration failure, never a substitute threshold.
/// </summary>
public sealed record AdvanceResponseSettings(
    IReadOnlyList<AdvanceResponseBand> Bands,
    AdvanceResponseFormula? Formula = null,
    int? DeferralMinutes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? NonActBand = null)
{
    /// <summary>
    /// The one row for <paramref name="band"/>. D-513: a missing/duplicate row or a non-positive band is an explicit
    /// configuration failure -- never silently use the band-1 row or a generated floor.
    /// </summary>
    public AdvanceResponseBand ForBand(int band)
    {
        if (band < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"EngineSettings.advanceResponse: band {band} is below band 1.");
        }

        if (Bands is null || Bands.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.advanceResponse.bands is required and must contain rows for every act band.");
        }

        AdvanceResponseBand? found = null;
        var previous = 0;
        var previousAccept = -1m;
        var previousCompromise = -1m;
        var previousDefer = -1m;
        foreach (var row in Bands)
        {
            if (row.Band != previous + 1)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"EngineSettings.advanceResponse.bands: expected contiguous band {previous + 1}, "
                    + $"found band {row.Band}. A missing band is not a default.");
            }

            if (row.DeferFloor < 0m
                || row.CompromiseFloor <= row.DeferFloor
                || row.AcceptFloor <= row.CompromiseFloor)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"EngineSettings.advanceResponse.bands[{row.Band}]: must satisfy 0 <= deferFloor "
                    + "< compromiseFloor < acceptFloor.");
            }

            if (row.AcceptFloor < previousAccept
                || row.CompromiseFloor < previousCompromise
                || row.DeferFloor < previousDefer)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"EngineSettings.advanceResponse.bands[{row.Band}]: a higher band must not lower a floor "
                    + "below the previous band.");
            }

            if (row.Band == band)
            {
                found = row;
            }

            previousAccept = row.AcceptFloor;
            previousCompromise = row.CompromiseFloor;
            previousDefer = row.DeferFloor;
            previous = row.Band;
        }

        return found ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"EngineSettings.advanceResponse.bands has no row for band {band}; the response policy has no "
            + "calculated fallback.");
    }

    public AdvanceResponseFormula RequireFormula()
        => Formula ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "EngineSettings.advanceResponse.formula is required; willingness has no code formula.");

    public int RequireDeferralMinutes()
        => DeferralMinutes is > 0
            ? DeferralMinutes.Value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.advanceResponse.deferralMinutes must be greater than zero; no code interval is used.");

    public int RequireNonActBand()
    {
        if (NonActBand is not { } band || band < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.advanceResponse.nonActBand is required and must be at least 1; no code band default is used.");
        }

        ForBand(band);
        return band;
    }
}

/// <summary>D-527 Phase 3 / D-558: persisted agent-policy utilities, urgency bounds, recent-use variety, and band-fit pacing.</summary>
public sealed record DirectorPolicySettings(
    [property: JsonRequired] decimal HusbandAlignedUtility,
    [property: JsonRequired] decimal HusbandUnalignedUtility,
    [property: JsonRequired] decimal HusbandWatchingScale,
    [property: JsonRequired] decimal HusbandFacilitateOpenScale,
    [property: JsonRequired] decimal HusbandFacilitateCovertScale,
    [property: JsonRequired] decimal HusbandParticipatingScale,
    [property: JsonRequired] decimal HusbandCoupleScale,
    [property: JsonRequired] decimal HusbandConfrontScale,
    [property: JsonRequired] decimal HusbandMaxUtility,
    [property: JsonRequired] decimal DisplayBaseUtility,
    [property: JsonRequired] decimal DisplayExhibitionismScale,
    [property: JsonRequired] decimal DisplayMinUtility,
    [property: JsonRequired] decimal DisplayMaxUtility,
    [property: JsonRequired] decimal UrgencyMin,
    [property: JsonRequired] decimal UrgencyMax,
    [property: JsonRequired] int? MaxOpenActContinuationBeats = null,
    [property: JsonRequired] int? RecentActFamilyWindow = null,
    [property: JsonRequired] decimal? RecentActFamilyPenalty = null,
    [property: JsonRequired] decimal? RecentActFamilyPenaltyFloor = null,
    [property: JsonRequired] decimal? ActBandFitSpread = null,
    [property: JsonRequired] decimal? ActBandFitFloor = null,
    [property: JsonRequired] decimal? RecentRouteOpenerDamping = null,
    [property: JsonRequired] decimal? HesitantMaxWifeArousal = null)
{
    public int RequireMaxOpenActContinuationBeats()
        => MaxOpenActContinuationBeats is { } value && value >= 0
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.maxOpenActContinuationBeats is required and must be non-negative; open-act continuation has no code default.");

    public int RequireRecentActFamilyWindow()
        => RecentActFamilyWindow is { } value && value >= 0
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.recentActFamilyWindow is required and must be non-negative; recent-use act variety has no code default.");

    public decimal RequireRecentActFamilyPenalty()
        => RecentActFamilyPenalty is { } value && value > 0m && value <= 1m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.recentActFamilyPenalty is required and must be in (0, 1]; recent-use act variety has no code default.");

    public decimal RequireRecentActFamilyPenaltyFloor()
    {
        var penalty = RequireRecentActFamilyPenalty();
        return RecentActFamilyPenaltyFloor is { } value && value > 0m && value <= penalty
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.recentActFamilyPenaltyFloor is required and must be in (0, recentActFamilyPenalty]; recent-use act variety has no code default.");
    }

    public decimal RequireActBandFitSpread()
        => ActBandFitSpread is { } value && value >= 0m && value <= 0.25m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.actBandFitSpread is required and must be in [0, 0.25]; situation/arousal band-fit has no code default.");

    public decimal RequireActBandFitFloor()
        => ActBandFitFloor is { } value && value > 0m && value <= 1m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.actBandFitFloor is required and must be in (0, 1]; situation/arousal band-fit has no code default.");

    public decimal RequireRecentRouteOpenerDamping()
        => RecentRouteOpenerDamping is { } value && value > 0m && value <= 1m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.recentRouteOpenerDamping is required and must be in (0, 1]; route-opener variety damping has no code default.");

    public decimal RequireHesitantMaxWifeArousal()
        => HesitantMaxWifeArousal is { } value && value >= 0m && value <= 100m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.director.hesitantMaxWifeArousal is required and must be in [0, 100]; hesitant register progression ceiling has no code default.");
}

/// <summary>D-527 Phase 3: persisted claim-mode ceiling, theme/husband bonuses, and arrangement weights.</summary>
public sealed record ClaimModeSettings(
    [property: JsonRequired] decimal AttachmentCeiling,
    [property: JsonRequired] decimal FacadeThemeBonus,
    [property: JsonRequired] decimal StagThemeBonus,
    [property: JsonRequired] decimal HusbandJoinsBonus,
    [property: JsonRequired] decimal HusbandWatchesBonus,
    [property: JsonRequired] decimal PermittedArrangementWeight,
    [property: JsonRequired] decimal PermittedNoArrangementWeight);

/// <summary>D-527 Phase 3: persisted display-only husband-attention floor, proximity risks, and thrill bonus.</summary>
public sealed record DisplayRiskSettings(
    [property: JsonRequired] decimal KnownAttentiveFloor,
    [property: JsonRequired] decimal AttentiveNearRisk,
    [property: JsonRequired] decimal ObliviousNearRisk,
    [property: JsonRequired] decimal BelievedNearThrillBonus);

/// <summary>D-527 Phase 3: persisted affair-placement quiet/normal house multipliers.</summary>
public sealed record PlacementSettings(
    [property: JsonRequired] decimal QuietHouseMultiplier,
    [property: JsonRequired] decimal NormalHouseMultiplier);

/// <summary>
/// Authored coefficients for the raw willingness expression. The formula's structure is stable; every scalar used by it
/// is persisted in the EngineSettings catalog and has no runtime substitute.
/// </summary>
public sealed record AdvanceResponseFormula(
    decimal BaseScore,
    decimal DifferenceScale,
    decimal LibidoWeight,
    decimal ArousalWeight,
    decimal AttractionWeight,
    decimal ConscienceWeight,
    decimal BoundaryWeight,
    decimal PrivacyWeight,
    decimal GuiltWeight,
    decimal WifeReceptivityWeight,
    decimal WifeAttentionWeight,
    decimal WifeMarriageDissatisfactionWeight,
    decimal OtherPursuitWeight,
    decimal OtherTrustWeight,
    decimal OtherStakesWeight,
    decimal OtherAttentionWeight);

/// <summary>D-527/Handoff 04 &amp; Phase 4: the authored cutoff for intense finish landings and post-finish refractory window.</summary>
public sealed record FinishSettings(
    [property: JsonRequired] decimal IntenseWifeHeatThreshold,
    [property: JsonRequired] decimal? RefractoryBase = null,
    [property: JsonRequired] decimal? RefractoryRecoverySlope = null,
    [property: JsonRequired] decimal? RefractoryMinBeats = null,
    [property: JsonRequired] decimal? RefractoryMaxBeats = null)
{
    public decimal RequireRefractoryBase()
        => RefractoryBase is { } value && value > 0m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish.refractoryBase is required and must be positive; finish refractory has no code default.");

    public decimal RequireRefractoryRecoverySlope()
        => RefractoryRecoverySlope is { } value && value >= 0m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish.refractoryRecoverySlope is required and must be non-negative; finish refractory has no code default.");

    public decimal RequireRefractoryMinBeats()
        => RefractoryMinBeats is { } value && value >= 0m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish.refractoryMinBeats is required and must be non-negative; finish refractory has no code default.");

    public decimal RequireRefractoryMaxBeats()
    {
        var min = RequireRefractoryMinBeats();
        return RefractoryMaxBeats is { } value && value >= min
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish.refractoryMaxBeats is required and must be at least finish.refractoryMinBeats; finish refractory has no code default.");
    }
}

/// <summary>D-527 Phase 4: persisted post-encounter window bounds.</summary>
public sealed record PostEncounterSettings(
    [property: JsonRequired] int MaxBeats,
    [property: JsonRequired] int WorldBeatsBeforeRealization);

/// <summary>D-527 Phase 5: persisted default private-channel word and sentence bounds for position contracts.</summary>
public sealed record PrivateTargetSettings(
    [property: JsonRequired] int MinWords,
    [property: JsonRequired] int MaxWords,
    [property: JsonRequired] int MaxSentences)
{
    public WordRange WordRange() => new(MinWords, MaxWords);

    public WordRange SentenceRange() => new(1, MaxSentences);
}

/// <summary>
/// D-513: one act band's persisted response floors on the raw willingness scale. Floors are monotonic non-decreasing
/// across increasing bands, so a higher band may demand more but never less. The band is the act's authored rung band
/// (1 for a non-act advance); no stage or turn counter is involved.
/// </summary>
public sealed record AdvanceResponseBand(int Band, decimal AcceptFloor, decimal CompromiseFloor, decimal DeferFloor);

/// <summary>
/// D-437: how a character's dialogue bands move inside an encounter. The baseline is the journaled per-actor draw; the
/// per-beat band adds the authored climb by arousal, the register's pull and the finish's climb, clamped to the
/// character's profile. The role-relative adoration allowance (D-512) activates from
/// <see cref="AdorationArousalFloor"/> arousal upward. No stage, counter or beat number is an input (I-18): committed
/// state only.
/// </summary>
public sealed record SpeechSettings(
    /// <summary>At or below this arousal a beat climbs nothing; the baseline speaks.</summary>
    decimal ArousalLow,
    /// <summary>The midpoint threshold: at or above it the high climb applies instead of the mid one.</summary>
    decimal ArousalHigh,
    /// <summary>Climb steps added to the baseline between <see cref="ArousalLow"/> and <see cref="ArousalHigh"/>.</summary>
    int MidClimb,
    /// <summary>Climb steps added to the baseline at or above <see cref="ArousalHigh"/>.</summary>
    int HighClimb,
    /// <summary>The pull a <c>hesitant</c> register applies (negative or zero; it can only hold the band down).</summary>
    int HesitantPull,
    /// <summary>Extra climb on a finish beat, so the finish may reach the top of the range.</summary>
    int FinishClimb,
    /// <summary>The arousal from which the role-relative adoration allowance may activate (0-100).</summary>
    decimal AdorationArousalFloor,
    /// <summary>
    /// D-568: the normal-volume conversation ceiling for covered facades (X0-X3 bands, 0-3). NULLABLE ON PURPOSE: a
    /// null fails by name in both validators; no code default is substituted.
    /// </summary>
    int? FacadeConversationCeiling = null,
    /// <summary>D-568: the whispered dirty-talk ceiling for covered facades (X0-X3 bands, 0-3). Null fails by name.</summary>
    int? FacadeWhisperCeiling = null,
    /// <summary>D-568: whispered fragments per speaker per beat (0-5; an authored ceiling, not a quota). Null fails by name.</summary>
    int? FacadeWhisperAmount = null,
    /// <summary>D-568: the non-spoken channel's authored intensity (0-3). Null fails by name.</summary>
    int? FacadeNonSpokenIntensity = null);

/// <summary>
/// D-161 §6 B6: how an open commitment becomes due and how many may reach one beat. Every field is authored data (I-02);
/// the engine supplies no literal.
/// </summary>
public sealed record CommitmentsSettings(
    IReadOnlyDictionary<string, int> HorizonMinutes,
    int GraceMinutes,
    IReadOnlyList<string> ImportanceOrder,
    int MaxSurfaced,
    // D-617 (operator, 2026-12-30): the appointment is turned OFF until a full pass rebuilds it. When false the engine
    // injects no commitment clause, so the actors never talk about the appointment in prose. Default true.
    bool Enabled = true);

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
    int NearbyPeopleCap,
    [property: JsonRequired] decimal? MaxCoverDiscoverRisk = null)
{
    public decimal RequireMaxCoverDiscoverRisk()
        => MaxCoverDiscoverRisk is { } value && value >= 0m && value <= 100m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk is required and must be in [0, 100]; "
                + "the cover discover-risk ceiling has no code default.");
}
