using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (D/G): the engine-wide catalog entries that no legacy table carries. CONTENT-S2 sections 3.9-3.11:
/// the single <c>verifier.default</c> policy, the tempos (including the prologue's own), the Party timeframe, and the
/// one <c>engine</c> entry. These are pure values (no database read), so the converter is deterministic by construction;
/// every value is recorded with its source and the proposed ones carry a rationale in the description so the operator can
/// review them in the guided editor.
/// </summary>
public static class EngineContentConverter
{
    internal const string VerifierPolicyId = "verifier.default";
    internal const string EngineSettingsId = "engine";
    internal const string TimeframeId = "timeframe.the-party";
    internal const string CampgroundTimeframeId = "timeframe.campground";

    // A-35: the channel tag names (the parser wraps them in angle brackets).
    private const string PublicTag = "public";
    private const string CovertTag = "covert";
    private const string PrivateTag = "private";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();
        return Convert();
    }

    /// <summary>The deterministic entry set (exposed for the tests that assert the values directly).</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>
        {
            Verifier(),
            // Dwell is what the story clock advances for one beat, and it has to match how long a scene actually takes.
            // steady used to be 15-360 minutes and push 60-1080, so six beats consumed a sixteen-hour night and the
            // story ended at rung 2 having never reached the part of the envelope it was building toward.
            Tempo("tempo.linger", TempoMode.Scene, new WordRange(120, 250), "A short beat: a look, a touch, a line of dialogue."),
            Tempo("tempo.steady", TempoMode.Scene, new WordRange(200, 400), "A normal scene beat inside one location."),
            Tempo("tempo.push", TempoMode.Summary, new WordRange(150, 350), "A longer beat that moves the evening on: the room changes, the party thins."),
            // The prologue's own tempo. The value is owned by the builder so the injected entry and the pack can never
            // disagree; the prologue's length is decided by the establishment of its aspects, not by the word band.
            Tempo(
                PrologueBuilder.TempoId,
                PrologueBuilder.Tempo.Mode,
                PrologueBuilder.Tempo.WordTarget,
                "The prologue: one establishing scene, long enough to introduce the people, the place and the situation "
                + "before the story starts."),
            Timeframe(),
            CampgroundTimeframe(),
            Engine(),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Verifier()
    {
        // Q1 / P-01 (operator decision, 2026-11-09): §13 is authoritative. The seed rejects Crossing, Disclosure and
        // Perception, and keeps Commitment and Presence permissive. The earlier blanket AcceptWithDeviation (2026-11-06)
        // reversed the spec without amending it; the description below already claimed the reject, so the runtime
        // silently disagreed with its own plain-language contract. Format, leak and boundary remain hard rejects;
        // style, tempo, commitment and presence accept with a journaled deviation.
        var perClass = new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
        {
            ["Crossing"] = VerifierAction.RejectStep,
            ["Disclosure"] = VerifierAction.RejectStep,
            ["Perception"] = VerifierAction.RejectStep,
            ["Commitment"] = VerifierAction.AcceptWithDeviation,
            ["Presence"] = VerifierAction.AcceptWithDeviation,
            ["Style"] = VerifierAction.AcceptWithDeviation,
            ["Tempo"] = VerifierAction.AcceptWithDeviation,
            ["Format"] = VerifierAction.RejectStep,
            ["Leak"] = VerifierAction.RejectStep,
            ["Boundary"] = VerifierAction.RejectStep,
            // D-135 (2026-11-30, operator ruling Q4): a garment that appears without an explanation re-renders the
            // position before the step commits. If it survives its repairs the deviation is journaled and canon absorbs
            // what the reader saw, so the flag is never lost.
            ["WardrobeContinuity"] = VerifierAction.RejectStep,
        };

        var payload = new VerifierPolicy(
            MaxRepairs: 2,
            PerClass: perClass,
            // The absent-name check is off: it flags any mention of a character who is elsewhere, and an affair story
            // cannot be written without a wife mentioning her husband. It cannot distinguish "spoken about" from
            // "present", so it rejected legitimate prose. The override is the design's own knob; the better fix is to
            // flag an absent character ACTING, and re-enable it when the check can tell the difference.
            Deterministic: new DeterministicVerifierSettings(
                WordBandTolerancePercent: 30,
                AbsentNameCheck: false,
                CovertLeakCheck: true,
                // Must-include is the LLM verifier's job (ARCHITECTURE-V2 section 13). Matching a clause by its content
                // words reduced "Ask how she is doing and mean it." to the word "mean" and failed renders that
                // delivered the beat in substance.
                MustIncludeTermCheck: false,
                // Must-not is the mirror check and is ON: it fires only when EVERY content word of the clause appears,
                // so it is conservative by construction (the must-include false positive above was an ANY-word match,
                // which has no analogue here). The seeded must-not clauses are also already scoped to the beats that
                // forbid the act - the theme storylets that allow a kiss do not carry "a kiss", the couple-time and
                // ambient beats that forbid it do. It is deterministic and free (no model call), and the manifest check
                // exists precisely because the LLM verifier cannot be relied on to report every must-not violation.
                // The previous seed disabled it in the same sentence that justified disabling must-include; there is no
                // recorded decision that must-not term matching itself produced false positives.
                MustNotTermCheck: true));

        return Entry(
            CatalogKinds.VerifierPolicy,
            VerifierPolicyId,
            "Verifier policy (default)",
            "Reject the step on a crossing, disclosure, perception, format, leak or boundary violation; accept "
            + "commitment, presence, style and tempo deviations with a journaled record; at most two repair re-renders.",
            payload);
    }

    private static ContentPackEntry Tempo(string id, TempoMode mode, WordRange wordTarget, string description)
    {
        // Tempo is narrative speed: how a beat relates to story time, plus how many words it takes. No minutes - the
        // story clock advances by the storylet's own duration and gap (TIME-TEMPO-GRANULARITY section 3 and 4).
        var payload = new TempoBounds(
            Mode: mode,
            WordTarget: wordTarget);

        return Entry(CatalogKinds.TempoBounds, id, id, description, payload);
    }

    private static ContentPackEntry Timeframe()
    {
        // The Party: day 0 early evening (19:00) to day 1 late morning (11:00). The night does NOT play to that span end:
        // its HORIZON is the breakfast slot (07:00), and CompletionCheck closes the night there (D-052/D-053). The span
        // stays as authored so the intensity envelope keeps the wall-clock boundaries it was calibrated against; the
        // horizon is scenario data (the `closing`-tagged activity), never a hard-coded minute in the engine.
        var payload = new TimeframeProfile(
            Start: new TimeOfDay(DayIndex: 0, MinuteOfDay: 1140),
            SpanMinutes: 960,
            EndBehavior: EndBehavior.Close,
            IntensityEnvelope:
            [
                new IntensityEnvelopePoint(FromFraction: 0m, ToFraction: 0.125m, MaxRung: 2),
                new IntensityEnvelopePoint(FromFraction: 0.125m, ToFraction: 0.5m, MaxRung: 4),
                new IntensityEnvelopePoint(FromFraction: 0.5m, ToFraction: 0.8125m, MaxRung: 5),
                new IntensityEnvelopePoint(FromFraction: 0.8125m, ToFraction: 1m, MaxRung: 2),
            ],
            HistoryWindow: new HistoryWindow(
                Steps: 12,
                Hours: 6,
                // D-501: explicit writer-memory tiers; no code default or fallback.
                Memory: new MemoryWindow(
                    FullRecentBeats: 1,
                    ExcerptOlderBeats: 4,
                    ExcerptSentences: 2,
                    ExcerptMaxChars: 400)),
            // STEP 10 (TIME-AND-OCCASIONS §3.2): the Party is ONE chapter — a single night. Declaring it here is what
            // keeps the day cycle off for this scenario: the engine reads the unit, it does not infer it from the span.
            ChapterUnit: TimeframeProfile.ChapterUnitNight,
            Days: 1);

        return Entry(
            CatalogKinds.TimeframeProfile,
            TimeframeId,
            "The Party timeframe",
            "Day 0 early evening (19:00) to day 1 late morning (11:00), closing at the end: one night, one chapter. The "
            + "night's horizon is the breakfast slot (07:00), where the engine takes the closing storylet. The "
            + "intensity envelope "
            + "permits rungs 1-2 while the party fills, up to 4 through the evening, every rung through the night, and "
            + "back to 1-2 in the morning; it permits and never commands.",
            payload);
    }

    private static ContentPackEntry CampgroundTimeframe()
    {
        // Campground Intimacy: a two-week midsummer stay, day 0 from 09:00. The envelope permits lower intensity while
        // the heat and the day are still ordinary and every rung once the stay has settled into its rhythm; the last
        // tenth eases back as the stay winds down. It permits and never commands.
        var payload = new TimeframeProfile(
            Start: new TimeOfDay(DayIndex: 0, MinuteOfDay: 540),
            SpanMinutes: 20160,
            EndBehavior: EndBehavior.OfferExtend,
            IntensityEnvelope:
            [
                new IntensityEnvelopePoint(FromFraction: 0m, ToFraction: 0.02m, MaxRung: 2),
                new IntensityEnvelopePoint(FromFraction: 0.02m, ToFraction: 0.9m, MaxRung: 5),
                new IntensityEnvelopePoint(FromFraction: 0.9m, ToFraction: 1m, MaxRung: 3),
            ],
            HistoryWindow: new HistoryWindow(
                Steps: 12,
                Hours: 6,
                // D-501: explicit writer-memory tiers; no code default or fallback.
                Memory: new MemoryWindow(
                    FullRecentBeats: 1,
                    ExcerptOlderBeats: 4,
                    ExcerptSentences: 2,
                    ExcerptMaxChars: 400)),
            // STEP 10: fourteen DAYS, so the chapter is the day and the engine closes and opens one per day played. The
            // day's end is the elapsed-day boundary (09:00, the stay's own starting hour) or the night's bedtime beat.
            ChapterUnit: TimeframeProfile.ChapterUnitDay,
            Days: TimeframeProfile.DaysFor(20160));

        return Entry(
            CatalogKinds.TimeframeProfile,
            CampgroundTimeframeId,
            "Campground Intimacy timeframe",
            "Day 0 mid-morning (09:00) across fourteen days of a midsummer stay, offering to extend at the end: fourteen "
            + "days, and the day is the chapter. The "
            + "intensity envelope permits rungs 1-2 while the stay is still ordinary, every rung through the long middle "
            + "of the stay, and 1-3 as it winds down; it permits and never commands.",
            payload);
    }

    private static ContentPackEntry Engine()
    {
        // CONTENT-S2 3.11: every DATA-MODEL 3.2 field. snapshotEveryK = 1 is the documented S2 seed; the remaining
        // numbers are the conversion's proposal (the operator can edit them in the guided editor).
        var payload = new EngineSettings(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 20,
            SuggestionsTopK: 5,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 20m,
            MaxRepairsGenesis: 1,
            // Safety ceilings, not targets: DramaPromptBuilder never truncates, so a section over budget fails the
            // whole step (DRAMA-BUD-001). Sized for the real converted pack, whose writing styles carry their full
            // legacy prose - style.sultry alone renders ~1650 characters with an intensity rung attached, and the
            // history and belief sections grow with the session. A budget that blocks a legitimate step is worse than
            // a generous ceiling, and the ceiling still catches a runaway prompt.
            SectionBudgets: new SectionBudgets(
                System: 8000,
                // 2026-11-21 night: the self section carries one Intention line per eligible storylet, and the nine
                // display focus acts add nine legitimate live intentions for the wife. The measured Party night with all
                // eight tendencies reached 6,012 characters (the old 6,000 ceiling), so the ceiling moves to 7,000; it
                // is still a runaway guard, not a target.
                // COHESION STAGE 2 (2026-11-22): the same mechanism, one stage further. The pack now carries 206
                // storylets and the fourteen new theme focus acts are all character-initiated with an always-true
                // intention (an act's gate is its precondition, not its drive), so the wife's and the husband's self
                // sections each carry every one of their beats' intention lines. Measured: the Party prologue position
                // reached 7,048-7,239 characters with the acts in the pack (7,114 with the scene-opening family too),
                // over the 7,000 ceiling, and the same overrun appears across the real-pack content suites. 10,000 is
                // 40% headroom for the next stage's acts and still a runaway guard: a section that doubles again fails.
                // GROUPED SCENES / THE COLLECTION (2026-11-23): the same mechanism again. The eight group acts and the
                // six collection acts are all character-initiated with an always-true intention, and the measured
                // real-pack Party run's self section reached 10,033 (33 over the 10,000 ceiling) on a step whose cast
                // had the new intentions live. 11,000 keeps the same ~10% headroom over the measured peak and is still
                // a runaway guard rather than a target.
                Self: 11000,
                Location: 2000,
                History: 12000,
                Beliefs: 4000,
                // The prologue's contract carries the scenario's authored opening and the opening place's full
                // description verbatim; Campground's are long, and a legitimate prologue must not fail its budget.
                Contract: 7000,
                Style: 4000,
                Format: 1500,
                // A5-01/A5-02: the SETTING AND TIME section (the setting anchor plus the clock line) is short authored
                // prose, but it is a section like any other: it gets its own ceiling instead of riding on Location's.
                Anchor: 800,
                // S2 (SCENE-FRAMING DESIGN E.5): the SCENE FRAME section. The measured scene sections leave room
                // (SCENE 4,403/8,000; PLACE 459/2,000; PRESENT 2,851/6,000), so 1,600 is ~14% of the scene prompt, and
                // the section is bounded by construction: eight fields, one header, no prose from the model.
                Frame: 1600,
                // D-437: the SPEECH section — one band line per bound speaker plus the shared instructions and the
                // audibility line, all bounded by construction (no model prose). 2,000 is a generous runaway guard for
                // a group scene's three speakers, in the same spirit as the other budgets.
                Speech: 2000),
            ChannelFormat: new ChannelFormat(PublicTag, CovertTag, PrivateTag),
            ModelSeeds:
            [
                new ModelSeed("DramaRender", 0.9m, 0.95m, 4000, "None"),
                new ModelSeed("DramaNarrativeClose", 0.8m, 0.9m, 600, "None"),
                new ModelSeed("DramaVerifier", 0.2m, 0.9m, 1200, "None"),
                new ModelSeed("DramaExtraction", 0.2m, 0.9m, 2000, "None"),
                new ModelSeed("DramaGenesis", 0.8m, 0.95m, 3000, "None"),
                new ModelSeed("DramaContentConversion", 0.7m, 0.95m, 4000, "None"),
            ],
            // D-052 (2026-11-26): 60, not 12. The auto-play cap is the number of beats one Play run commits before it
            // stops; with 12 a night could never reach its own horizon. MEASURED on a real night (session
            // 3a05e13a-21d5-479f-8374-c6d2608cedbe, seed 51, pack 1.6.27): 40 beats advanced the clock to 645 of the
            // Party's 720-minute horizon — about 16 minutes a beat — so a night needs roughly 45 beats to arrive at
            // breakfast. 60 leaves margin for slower beats without letting a runaway night play forever.
            AutoPlay: new AutoPlay(MaxSteps: 60),
            SessionDefaults: new SessionDefaults(
                TendencyInfluence: 0.5m,
                CrossingPropensityScale: 1.0m,
                IntensityFloor: 1,
                IntensityCeiling: 5,
                GenesisMode: GenesisMode.Review),
            // D-034/D-045 (2026-11-28): the close goes through the same extractor as the scene. Mirrored here so a
            // regeneration of the pack cannot silently drop the setting.
            CloseExtraction: true,
            Commitments: new CommitmentsSettings(
                HorizonMinutes: new SortedDictionary<string, int>(StringComparer.Ordinal)
                {
                    ["soon"] = 90,
                    ["later-tonight"] = 240,
                    ["tomorrow"] = 720,
                },
                GraceMinutes: 30,
                ImportanceOrder: ["critical", "major", "minor"],
                MaxSurfaced: 2,
                // D-617 (operator, 2026-12-30): off until a full pass rebuilds the appointment implementation.
                Enabled: false),
            // Display/encounter separation: this block is encounter-only; display never reads it.
            ExposureRisk: new ExposureRiskSettings(
                WifeWillingness: new ExposureWillingnessSettings(
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["disposition.exhibitionism"] = 25m,
                        ["sex.libido"] = 20m,
                        ["affect.arousal"] = 20m,
                        ["affect.thrill"] = 15m,
                        ["disposition.receptivity"] = 10m,
                        ["disposition.boundaryFirmness"] = -10m,
                    },
                    TierThresholds: new ExposureTierThresholds(Freed: 20m, Bare: 45m, Undressed: 70m)),
                StateBonus: new ExposureStateBonusSettings(
                    MaxTiers: 1,
                    Threshold: 65m,
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["affect.arousal"] = 40m,
                        ["affect.thrill"] = 35m,
                        ["need.climax"] = 25m,
                    }),
                HusbandCaution: new ExposureHusbandCautionSettings(
                    WatchfulFloor: 40m,
                    NearWatchfulCap: 2,
                    NearObliviousCap: 3,
                    BelievedFarCap: 3,
                    UnknownCap: 2),
                OtherMan: new ExposureOtherManSettings(
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["disposition.assertiveness"] = 15m,
                        ["drive.pursuit"] = 15m,
                        ["disposition.discretion"] = -15m,
                    },
                    MaxTierDelta: 1),
                HardCeilings: new ExposureHardCeilingsSettings(
                    VisibleBystanderCap: 0,
                    WalkInUnlockedCap: 0,
                    HighTrafficCap: 0,
                    NearbyPeopleCap: 0,
                    MaxCoverDiscoverRisk: 60m)),
            // D-437 (§0 ruling 8): the speech-progression policy, authored data the planner reads. The thresholds put a
            // quiet start on the warm-up ladder (no climb below 30 arousal, one step through the middle, two at 70+),
            // the hesitant register holds a band down one, a finish climbs two, and the husband-reference allowance
            // activates from 45 arousal. Values are the conversion's proposal; the operator can tune them in the pack.
            Speech: new SpeechSettings(
                ArousalLow: 30m,
                ArousalHigh: 70m,
                MidClimb: 1,
                HighClimb: 2,
                HesitantPull: -1,
                FinishClimb: 2,
                AdorationArousalFloor: 45m,
                // D-568: the facade-voice policy values, matching content/drama/EngineSettings/engine.md. A regenerated
                // pack must carry all four; the validators fail by name when one is missing.
                FacadeConversationCeiling: 1,
                FacadeWhisperCeiling: 2,
                FacadeWhisperAmount: 2,
                FacadeNonSpokenIntensity: 2),
            // D-513: the accepted starting table (raw willingness scale). The conversion writes all eight bands so a
            // regenerated pack always carries the full policy; a missing row is never filled in by code.
            AdvanceResponse: new AdvanceResponseSettings(
            [
                new AdvanceResponseBand(1, AcceptFloor: 0.55m, CompromiseFloor: 0.35m, DeferFloor: 0.20m),
                new AdvanceResponseBand(2, AcceptFloor: 0.65m, CompromiseFloor: 0.45m, DeferFloor: 0.30m),
                new AdvanceResponseBand(3, AcceptFloor: 0.75m, CompromiseFloor: 0.55m, DeferFloor: 0.40m),
                new AdvanceResponseBand(4, AcceptFloor: 0.85m, CompromiseFloor: 0.65m, DeferFloor: 0.50m),
                new AdvanceResponseBand(5, AcceptFloor: 0.95m, CompromiseFloor: 0.75m, DeferFloor: 0.60m),
                new AdvanceResponseBand(6, AcceptFloor: 1.05m, CompromiseFloor: 0.85m, DeferFloor: 0.70m),
                new AdvanceResponseBand(7, AcceptFloor: 1.15m, CompromiseFloor: 0.95m, DeferFloor: 0.80m),
                new AdvanceResponseBand(8, AcceptFloor: 1.25m, CompromiseFloor: 1.05m, DeferFloor: 0.90m),
            ],
            Formula: new AdvanceResponseFormula(
                BaseScore: 0.5m,
                DifferenceScale: 1.15m,
                LibidoWeight: 0.45m,
                ArousalWeight: 0.35m,
                AttractionWeight: 0.20m,
                ConscienceWeight: 0.40m,
                BoundaryWeight: 0.25m,
                PrivacyWeight: 0.20m,
                GuiltWeight: 0.15m,
                WifeReceptivityWeight: 0.15m,
                WifeAttentionWeight: 0.10m,
                WifeMarriageDissatisfactionWeight: 0.20m,
                OtherPursuitWeight: 0.20m,
                OtherTrustWeight: 0.15m,
                OtherStakesWeight: 0.10m,
                OtherAttentionWeight: 0.05m),
            DeferralMinutes: 60,
            NonActBand: 1),
            Finish: new FinishSettings(
                IntenseWifeHeatThreshold: 0.65m,
                RefractoryBase: 9m,
                RefractoryRecoverySlope: 0.07m,
                RefractoryMinBeats: 2m,
                RefractoryMaxBeats: 8m),
            // D-527/D-568: the remaining required policy blocks, authored with the values engine.md carries, so a
            // regenerated pack validates through the full schema validator.
            Encounter: new EncounterSettings(MaxActBudget: 8),
            Director: new DirectorPolicySettings(
                HusbandAlignedUtility: 0.80m,
                HusbandUnalignedUtility: 0.20m,
                HusbandWatchingScale: 0.30m,
                HusbandFacilitateOpenScale: 0.25m,
                HusbandFacilitateCovertScale: 0.30m,
                HusbandParticipatingScale: 0.25m,
                HusbandCoupleScale: 0.20m,
                HusbandConfrontScale: 0.20m,
                HusbandMaxUtility: 1.0m,
                DisplayBaseUtility: 0.70m,
                DisplayExhibitionismScale: 0.30m,
                DisplayMinUtility: 0.70m,
                DisplayMaxUtility: 1.0m,
                UrgencyMin: 0.0m,
                UrgencyMax: 1.0m,
                MaxOpenActContinuationBeats: 1,
                RecentActFamilyWindow: 8,
                RecentActFamilyPenalty: 0.75m,
                RecentActFamilyPenaltyFloor: 0.40m,
                ActBandFitSpread: 0.03m,
                ActBandFitFloor: 0.79m,
                RecentRouteOpenerDamping: 0.50m,
                HesitantMaxWifeArousal: 70m),
            ClaimModes: new ClaimModeSettings(
                AttachmentCeiling: 100m,
                FacadeThemeBonus: 40m,
                StagThemeBonus: 40m,
                HusbandJoinsBonus: 70m,
                HusbandWatchesBonus: 20m,
                PermittedArrangementWeight: 40m,
                PermittedNoArrangementWeight: 1m),
            DisplayRisk: new DisplayRiskSettings(
                KnownAttentiveFloor: 40m,
                AttentiveNearRisk: 1.0m,
                ObliviousNearRisk: 0.5m,
                BelievedNearThrillBonus: 1.0m),
            Placement: new PlacementSettings(QuietHouseMultiplier: 0.8m, NormalHouseMultiplier: 1.0m),
            PostEncounter: new PostEncounterSettings(MaxBeats: 10, WorldBeatsBeforeRealization: 2),
            PrivateTarget: new PrivateTargetSettings(MinWords: 20, MaxWords: 80, MaxSentences: 2),
            Awareness: new AwarenessSettings(
                AttentivenessPerNoticed: 5m,
                PerceptivenessPerNoticed: 2m,
                AttentivenessPerNearDiscovery: 3m,
                PerceptivenessPerNearDiscovery: 1m,
                MaxAttentivenessGainPerStep: 10m,
                MaxPerceptivenessGainPerStep: 4m),
            HusbandWitness: new HusbandWitnessSettings(
                PerceptivenessWeight: 0.5m,
                AttentivenessWeight: 0.5m,
                AttentiveFloor: 40m),
            HusbandResponse: new HusbandResponseSettings(
                ConfrontJealousy: 60m,
                ConfrontTension: 55m,
                ConfrontDiscretion: 50m,
                GiveSpaceCompersionFloor: 55m,
                GiveSpaceVoyeurismCeiling: 45m,
                JoinCompersion: 60m,
                JoinAssertiveness: 60m,
                WatchVoyeurism: 60m,
                WatchRiskTolerance: 40m),
            HusbandInterrupt: new HusbandInterruptSettings(
                BaseChance: 0.05m,
                WalkInChance: 0.1m,
                TrafficChance: 0.05m,
                EncounterRiskChance: 0.1m,
                ObliviousPerceptivenessCeiling: 30m),
            Routes: new RouteSettings(
                PrivateRoomMinAdmittedBand: 1,
                WillingSlipMinAdmittedBand: 1,
                MinPartyBeatsBeforeWillingRoute: 7,
                CoverRouteAlignment: 0.78m,
                TalkSlipRouteAlignment: 0.72m,
                WillingSlipRouteAlignment: 0.84m,
                PrivateRoomRouteAlignment: 0.88m,
                NonFinishEndEnabled: true));

        return Entry(
            CatalogKinds.EngineSettings,
            EngineSettingsId,
            "Engine settings",
            "Engine-wide settings: snapshot every committed step, prompt retention 20 steps, top-5 suggestions, tendency "
            + "influence cap 0.5, genesis click spread 20, one genesis repair, the prompt section budgets, the A-35 "
            + "channel tags (public/covert/private), the per-role model seeds, auto-play capped at 12 steps, session "
            + "defaults with the seeded genesis mode Review, the D-161 open-commitment policy, the Slice 2 encounter "
            + "exposureRisk block (encounter-only; display never reads it), and the D-437 speech progression block.",
            payload);
    }

    private static ContentPackEntry Entry(string kind, string entryId, string title, string description, object payload)
    {
        return new ContentPackEntry(
            kind,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", kind + " " + entryId)),
            MigrationCommon.Serialize(payload));
    }
}
