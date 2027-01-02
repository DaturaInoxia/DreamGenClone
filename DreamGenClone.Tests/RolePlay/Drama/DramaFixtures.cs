using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using ArcRecognizerPayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>Shared fixtures for the T-S2-29..33 table-driven tests: small, explicit "Party"-shaped state.</summary>
internal static class DramaFixtures
{
    private static readonly Lazy<IReadOnlyList<DimensionBandWord>> DimensionBandsLazy =
        new(() => DimensionBandLexicon.Parse(DimensionBandsVocabulary()));

    /// <summary>D-506: the real authored band lexicon for position prompts that render state in words.</summary>
    internal static IReadOnlyList<DimensionBandWord> DimensionBands() => DimensionBandsLazy.Value;
    /// <summary>The scenario setup the view and prompt tests build against: one room, described once.</summary>
    private static EngineSettings PackEngineSettings()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) as EngineSettings
            ?? throw new InvalidOperationException("The content pack's engine.md did not validate as EngineSettings.");
    }

    /// <summary>The authored encounter exposureRisk block from the content pack (no code default in tests).</summary>
    internal static ExposureRiskSettings ExposureRisk()
        => PackEngineSettings().ExposureRisk
            ?? throw new InvalidOperationException("The content pack's engine settings declare no exposureRisk block.");

    /// <summary>
    /// D-513: the authored per-band advance-response table from the content pack. Tests validate the same production
    /// payload and use its rows; they never substitute a code-authored fallback policy.
    /// </summary>
    internal static AdvanceResponseSettings AdvanceResponsePolicy()
        => PackEngineSettings().AdvanceResponse
            ?? throw new InvalidOperationException(
                "The content pack's engine settings declare no advanceResponse band table.");

    internal static FinishSettings FinishPolicy()
        => PackEngineSettings().RequireFinish();

    internal static PostEncounterSettings PostEncounterPolicy()
        => PackEngineSettings().RequirePostEncounter();

    internal static EncounterSettings EncounterConfiguration()
        => PackEngineSettings().Encounter
            ?? throw new InvalidOperationException("The content pack's engine settings declare no encounter policy.");

    internal static DirectorPolicySettings DirectorPolicy()
        => PackEngineSettings().RequireDirector();

    internal static ClaimModeSettings ClaimModePolicy()
        => PackEngineSettings().RequireClaimModes();

    internal static DisplayRiskSettings DisplayRiskPolicy()
        => PackEngineSettings().RequireDisplayRisk();

    internal static PlacementSettings PlacementPolicy()
        => PackEngineSettings().RequirePlacement();

    internal static PrivateTargetSettings PrivateTargetPolicy()
        => PackEngineSettings().RequirePrivateTarget();

    internal static AwarenessSettings AwarenessPolicy()
        => PackEngineSettings().RequireAwareness();

    internal static HusbandWitnessSettings HusbandWitnessPolicy()
        => PackEngineSettings().RequireHusbandWitness();

    internal static HusbandResponseSettings HusbandResponsePolicy()
        => PackEngineSettings().RequireHusbandResponse();

    internal static HusbandInterruptSettings HusbandInterruptPolicy()
        => PackEngineSettings().RequireHusbandInterrupt();

    internal static RouteSettings RoutePolicy()
        => PackEngineSettings().RequireRoutes();

    private static readonly Lazy<IReadOnlyList<ReasonDefinitionEntry>> ReasonDefinitionsLazy =
        new(() =>
        {
            var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ReasonDefinition");
            return Directory.EnumerateFiles(directory, "*.md", SearchOption.TopDirectoryOnly)
                .Order(StringComparer.Ordinal)
                .Select(path =>
                {
                    var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
                    var reason = (ReasonDefinition)PayloadSchemaValidator.Validate(
                        entry.Kind, entry.EntryId, entry.PayloadJson);
                    return new ReasonDefinitionEntry(entry.EntryId, reason);
                })
                .ToList();
        });

    internal static IReadOnlyList<ReasonDefinitionEntry> ReasonDefinitions()
        => ReasonDefinitionsLazy.Value;

    /// <summary>D-621 IG-05: authored reasons for the fixture's agents, matching genesis role ownership.</summary>
    internal static SortedDictionary<string, ReasonTrack> DefaultReasonTracks(
        IReadOnlyDictionary<string, AgentRuntime> agents)
    {
        var reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal);
        foreach (var agent in agents.Values)
        {
            foreach (var definition in ReasonDefinitionsLazy.Value)
            {
                if (!string.Equals(definition.Payload.SubjectRole, agent.Role, StringComparison.Ordinal))
                {
                    continue;
                }

                reasons[$"{agent.AgentId}|{definition.Id}"] = new ReasonTrack(
                    agent.AgentId,
                    definition.Id,
                    0m,
                    false);
            }
        }

        return reasons;
    }

    internal static IReadOnlyList<(string Id, EncounterPolicy Payload)> EncounterPolicies()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EncounterPolicy");
        return Directory.EnumerateFiles(directory, "*.md", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal)
            .Select(path =>
            {
                var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
                return (entry.EntryId, Payload: (EncounterPolicy)PayloadSchemaValidator.Validate(
                    entry.Kind,
                    entry.EntryId,
                    entry.PayloadJson));
            })
            .ToList();
    }

    /// <summary>
    /// The exposure-gate fixture scenario: the same rooms, but two authored environments so a test can prove the
    /// 8PM/high-traffic and 3AM/quiet readings are the live environment, not the place's cap alone.
    /// </summary>
    internal static ScenarioSetup ExposureSetup() => Setup() with
    {
        Environments =
        [
            new ScenarioEnvironment("party", "The party", "high", "critical", "long", "world.clock.minute < 90"),
            new ScenarioEnvironment("late", "Late night", "none", "relaxed", "long", "true"),
        ],
        DefaultEnvironmentId = "late",
    };

    internal static ScenarioSetup Setup() => new(
        "timeframe.test",
        "style.test",
        [],
        [],
        [],
        null,
        [
            new LocationDefinition(
                "living-room",
                "Living room",
                null,
                40m,
                [],
                "A long low room with the good sofa at one end.",
                Surfaces: ["floor", "seat", "wall"],
                UndressLimit: "partial",
                Facilities: [],
                Sound: "muffled",
                WalkIn: true,
                Opportunity: "some",
                OwnerRole: "shared"),
            new LocationDefinition(
                "kitchen",
                "Kitchen",
                null,
                15m,
                [],
                "Bright, tiled, bottles in ranks on the counter.",
                Surfaces: ["counter", "floor", "wall"],
                UndressLimit: "none",
                Facilities: ["water"],
                Sound: "carries",
                WalkIn: true,
                Opportunity: "brief",
                OwnerRole: "shared"),
            new LocationDefinition(
                "guest-room",
                "Guest room",
                null,
                75m,
                [],
                "A low double bed and a window that sticks.",
                Surfaces: ["bed", "wall", "floor", "seat"],
                UndressLimit: "full",
                Facilities: ["mirror", "lock"],
                Sound: "muffled",
                WalkIn: true,
                Opportunity: "long",
                OwnerRole: "husband-wife"),
        ],
        [],
        [],
        [],
        [],
        null,
        "A small party of friends and co-workers; the evening is just beginning.",
        new ScenarioPremise(
            "A small party of friends and co-workers, staying the night.",
            "A house with a garden and a hot tub.",
            "An evening, a night, and a morning."),
        Environments:
        [
            new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
        ],
        DefaultEnvironmentId: "party");

    /// <summary>
    /// S2: the three pacing budgets every catalog a step runs against needs. They are the shipped authored values
    /// (PacingBudgetConverter), reproduced here because a fixture catalog is built in memory rather than from the pack.
    /// </summary>
    internal static IReadOnlyList<(string Id, PacingBudget Payload)> PacingBudgets() =>
    [
        ("pacing.collapse", new PacingBudget(
            DramaGranularity.Collapse, new BeatRange(1, 2), new BeatRange(4, 8), PacingDensity.Summary, 0.5m)),
        ("pacing.normal", new PacingBudget(
            DramaGranularity.Normal, new BeatRange(4, 8), new BeatRange(2, 3), PacingDensity.Scene, 1.0m)),
        ("pacing.playout", new PacingBudget(
            DramaGranularity.PlayOut, new BeatRange(8, 32), new BeatRange(1, 1), PacingDensity.Scene, 0.75m)),
    ];

    /// <summary>
    /// D-142 (spec v2 §1/§7): the four scene-kind rows every catalog a step runs against needs. They are the shipped
    /// authored values (`content/drama/ActSituation/*.md`), reproduced here because a fixture catalog is built in memory
    /// rather than from the pack.
    /// </summary>
    internal static IReadOnlyList<(string Id, ActSituation Payload)> ActSituations() =>
    [
        (ActSituation.EntryIdOf(ActSituationKind.Facade), new ActSituation(ActSituationKind.Facade, 0, false, 0)),
        (ActSituation.EntryIdOf(ActSituationKind.Brief), new ActSituation(ActSituationKind.Brief, 2, true, 0)),
        (ActSituation.EntryIdOf(ActSituationKind.Private), new ActSituation(ActSituationKind.Private, 3, true, 67)),
        (ActSituation.EntryIdOf(ActSituationKind.Open), new ActSituation(ActSituationKind.Open, 0, false, 0)),
    ];

    /// <summary>
    /// D-379B: the budget policy's matrix cells, matching the shipped pack (`content/drama/ActBudgetPolicy/*.md`): one
    /// budget and one finish behavior per cell. Reproduced here because a fixture catalog is built in memory.
    /// </summary>
    internal static IReadOnlyList<(string Id, ActBudgetPolicy Payload)> BudgetPolicies() =>
    [
        ("actbudget.brief.urgent", new ActBudgetPolicy(
            "actbudget.brief.urgent", ActSituationKind.Brief, DurationIntentKind.Urgent, "urgent",
            2, true, StartRungMode.Any, true, false, 0)),
        ("actbudget.brief.ordinary", new ActBudgetPolicy(
            "actbudget.brief.ordinary", ActSituationKind.Brief, DurationIntentKind.Ordinary, "ordinary",
            2, true, StartRungMode.State, true, false, 0)),
        ("actbudget.brief.lingering", new ActBudgetPolicy(
            "actbudget.brief.lingering", ActSituationKind.Brief, DurationIntentKind.Lingering, "lingering",
            2, true, StartRungMode.Low, true, false, 0)),
        ("actbudget.private.urgent", new ActBudgetPolicy(
            "actbudget.private.urgent", ActSituationKind.Private, DurationIntentKind.Urgent, "urgent",
            3, true, StartRungMode.High, true, true, 67)),
        ("actbudget.private.ordinary", new ActBudgetPolicy(
            "actbudget.private.ordinary", ActSituationKind.Private, DurationIntentKind.Ordinary, "ordinary",
            3, true, StartRungMode.Low, true, true, 67)),
        ("actbudget.private.lingering", new ActBudgetPolicy(
            "actbudget.private.lingering", ActSituationKind.Private, DurationIntentKind.Lingering, "lingering",
            3, true, StartRungMode.Low, true, true, 67)),
        ("actbudget.facade.ordinary", new ActBudgetPolicy(
            "actbudget.facade.ordinary", ActSituationKind.Facade, DurationIntentKind.Ordinary, "ordinary",
            2, true, StartRungMode.State, false, false, 0)),
        ("actbudget.open.ordinary", new ActBudgetPolicy(
            "actbudget.open.ordinary", ActSituationKind.Open, DurationIntentKind.Ordinary, "ordinary",
            0, false, StartRungMode.Any, false, false, 0)),
    ];

    /// <summary>D-379B: the four per-kind packets, matching the shipped pack; each selector is the kind's ordinary cell.</summary>
    internal static IReadOnlyList<(string Id, ActBudgetPolicyPacket Payload)> BudgetPolicyPackets() =>
    [
        ("budgetpacket.brief", new ActBudgetPolicyPacket(
            "budgetpacket.brief",
            ActSituationKind.Brief,
            ["actbudget.brief.urgent", "actbudget.brief.ordinary", "actbudget.brief.lingering"],
            "actbudget.brief.ordinary")),
        ("budgetpacket.private", new ActBudgetPolicyPacket(
            "budgetpacket.private",
            ActSituationKind.Private,
            ["actbudget.private.urgent", "actbudget.private.ordinary", "actbudget.private.lingering"],
            "actbudget.private.ordinary")),
        ("budgetpacket.facade", new ActBudgetPolicyPacket(
            "budgetpacket.facade",
            ActSituationKind.Facade,
            ["actbudget.facade.ordinary"],
            "actbudget.facade.ordinary")),
        ("budgetpacket.open", new ActBudgetPolicyPacket(
            "budgetpacket.open",
            ActSituationKind.Open,
            ["actbudget.open.ordinary"],
            "actbudget.open.ordinary")),
    ];

    /// <summary>The fixture policy table: every shipped cell and packet, built the way the load builds it.</summary>
    internal static ActBudgetPolicyTable BudgetPolicyTable() => ActBudgetPolicyTable.From(
        BudgetPolicies().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
        BudgetPolicyPackets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal));

    /// <summary>
    /// D-379/D-379B: a frame fact for an OPEN fixture scene, exactly the record the opening beat's boundary would have
    /// written (the Brief cell's one budget and finish behavior, the scene's place). <paramref name="situationKind"/>
    /// selects the packet whose cell the frame froze.
    /// </summary>
    internal static Fact MakeFrameFact(
        string factId,
        int sceneNumber,
        string locationId,
        ActSituationKind situationKind = ActSituationKind.Brief,
        int stepIndex = 1,
        int clockMinute = 100)
    {
        var table = BudgetPolicyTable();
        var frame = EncounterFrameResolver.Resolve(
            table,
            situationKind,
            encounterNumber: sceneNumber,
            sceneNumber: sceneNumber,
            openSceneLocationId: locationId,
            currentLocationId: locationId);
        return EncounterFrame.ToFact(factId, frame, sceneNumber, StateCommitter.Provenance, clockMinute, stepIndex);
    }

    /// <summary>
    /// D-169 (2026-12-04): the REAL authored writer-facing band lexicon, loaded from the shipped pack, so a fixture catalog
    /// that needs it (the prompt wiring test) reads the same words the game reads instead of a second hand-kept copy.
    /// </summary>
    internal static Vocabulary DimensionBandsVocabulary()
    {
        var path = Path.Combine(
            DreamGenClone.Tests.Architecture.TestRepositoryRoot.Find(),
            "content",
            "drama",
            "Vocabulary",
            DimensionBandLexicon.VocabularyId + ".md");
        var entry = DreamGenClone.Infrastructure.RolePlay.Drama.Catalog.ContentPackFormat.ReadEntry(
            File.ReadAllText(path));
        return (Vocabulary)DreamGenClone.Domain.RolePlay.Drama.Catalog.PayloadSchemaValidator.Validate(
            entry.Kind,
            entry.EntryId,
            entry.PayloadJson);
    }

    internal const string ScenarioId = "the-party";    internal const string LivingRoom = "living-room";
    internal const string Kitchen = "kitchen";
    internal const string Garden = "garden";

    internal static AgentRuntime Agent(
        string agentId,
        string role,
        decimal attention = 50m,
        decimal arousal = 20m,
        string? location = LivingRoom,
        AgentControl control = AgentControl.Engine,
        IReadOnlyList<Limit>? limits = null,
        string? characterDefinitionId = null,
        bool principal = true)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["need.attention"] = attention,
            ["need.sexual"] = 50m,
            ["need.intimacy"] = 40m,
            ["need.novelty"] = 40m,
            ["affect.arousal"] = arousal,
            ["affect.guilt"] = 0m,
            ["affect.tension"] = 0m,
            // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the refusal's cost reads and writes thrill (+3), so every fixture
            // agent carries it. Genesis seeds it from the `seed.affect.thrill` rule in a real session; 0 keeps every
            // fixture's behaviour unchanged.
            ["affect.thrill"] = 0m,
            ["affect.confidence"] = 0m,
            // D-584: cover.pair.take's interest reads venturesome; every fixture agent carries it so the read is total.
            ["affect.venturesome"] = 50m,
            ["disposition.impulsivity"] = 30m,
            // The resistance pair the crossing gate reads (the ladder and the temptation both read it): 30 + 40 averages
            // 0.35, i.e. below the gate's low band, so a fixture wife's resistance is OPEN unless a test says otherwise.
            ["disposition.boundaryFirmness"] = 30m,
            ["disposition.conscience"] = 40m,
            // HUSBAND-DISPOSITION (2026-11-21): the humiliate.* beats read her assertiveness in the intention (one role is
            // bound there); it exists on every fixture agent so that read is total. A neutral value keeps the fixture wife
            // able to WANT a humiliation beat without any dimension being absent; the beat is still gated on the husband's
            // band, which the fixture husband does not have (0).
            ["disposition.assertiveness"] = 50m,
            ["drive.pursuit"] = 0m,
            // HUSBAND-DISPOSITION (2026-11-21): the two husband-side readings exist on every fixture agent so that a CEL
            // read of them (the facilitate.* preconditions / intentions, the humiliate.* gates) is total. Zero keeps a
            // fixture husband OUT of both families — a fixture is not a session, and the beats must not appear in tests
            // that never asked for them.
            ["disposition.humiliation"] = 0m,
            ["disposition.encouragement"] = 0m,
            // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the two engine accumulators exist on every fixture agent so a
            // CEL read of the gate's neglect term is total, and 0 keeps every fixture's gate exactly where it was before
            // the mechanism existed — a fixture is not a night of neglect.
            ["need.attentionDeficit"] = 0m,
            ["refusalBump"] = 0m,
            // THE CHEATING GRADIENT (2026-11-23): the highest betrayal weight committed, read by the confession/discovery
            // contracts and written by the commit-stage pass. 0 on every fixture, so no fixture's night has a betrayal
            // until a test writes one.
            ["betrayalGravity"] = 0m,
            // EMERGENT-SELECTION / HUSBAND-KNOWLEDGE (2026-11-23): the spark formulas and the acceptance ladder read a
            // whole husband/wife state, and a fixture that omitted a dimension would make the read throw rather than
            // read low. These are neutral values: an inattentive-enough husband (attentiveness 20) so a theme spark has
            // a husband half, and a husband with no jealousy/compersion/voyeurism so no facilitate family is switched on
            // by the fixture itself.
            ["disposition.attentiveness"] = 20m,
            ["disposition.perceptiveness"] = 40m,
            ["disposition.jealousy"] = 0m,
            ["disposition.compersion"] = 0m,
            ["disposition.voyeurism"] = 20m,
            ["disposition.discretion"] = 50m,
            ["disposition.selfRegard"] = 50m,
            ["disposition.exhibitionism"] = 0m,
            ["disposition.receptivity"] = 40m,
            ["disposition.warmth"] = 50m,
            ["disposition.riskTolerance"] = 30m,
            ["disposition.manipulativeness"] = 30m,
            ["disposition.acceptance"] = 0m,
            // AWAKENING COMPLETE (2026-11-23): theme 5's three readings exist on every fixture agent so a CEL read of them
            // (the awakening acts' gates, the drift's writes, the spark's standards term) is total. 50 is the middle of
            // each band: a fixture wife is neither only-certain-men nor anyone, and neither low nor high need — no
            // awakening act is switched on by the fixture itself.
            ["disposition.standards"] = 50m,
            ["need.climax"] = 50m,
            ["need.toGive"] = 50m,
            // AWAKENING COMPLETE: the awakening spark's "skilled lover" term reads the other man's two technique numbers
            // (genesis projects both for every agent). A neutral 50 is a competent lover, not a superlative one.
            ["sex.oralSkill"] = 50m,
            ["sex.sexualConfidence"] = 50m,
            // The finish and shared-pleasure effects (and the bookkeeping pass) read these on whichever agent the fact
            // names; genesis projects/seeds every one for every cast member, so the fixture is total for them too.
            ["sex.libido"] = 50m,
            ["sex.ejaculationIntensity"] = 50m,
            // D-158 (2026-12-01): the refractory after HIS finish reads this dimension (the finish renderer's own gate and
            // the selector's opening gate share the expression), so a fixture must carry the authored mean like a genesis
            // seed does - a missing dimension is a runtime configuration error, not a low reading.
            ["sex.recovery"] = 50m,
            ["memory.lastFinishIntensity"] = 0m,
            ["disposition.impulseControl"] = 50m,
            ["affect.intoxication"] = 0m,
            // STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the movement beats read how sociable a man is (does
            // he take the card table, does he stay in the conversation). A fixture that omitted it would make the read
            // throw rather than read low; 50 keeps both beats reachable from a default fixture, exactly as the dimension's
            // authored mean does in a real genesis seed.
            ["disposition.sociability"] = 50m,
        };

        return new AgentRuntime(
            agentId,
            role,
            control,
            principal,
            agentId,
            characterDefinitionId,
            location,
            dims,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["circumstance"] = "party" },
            [],
            [],
            limits ?? [],
            [],
            []);
    }

    /// <summary>
    /// The dyad the fixture world always has: the pair the ladder and the temptation beat both read
    /// (<c>dyad(wife, other).attraction</c>). It is a directed record under <c>a|b</c>, exactly as genesis builds it, so
    /// content that reads the pair's attraction is evaluable in a fixture - a missing dyad is <c>DRAMA-CEL-003</c> at
    /// selection, which is a step failure, not a low interest.
    /// </summary>
    internal static DyadRuntime Dyad(string a, string b, decimal trust = 40m, decimal attraction = 30m)
        => new(
            a,
            b,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = trust,
                ["attraction"] = attraction,
                ["stakes"] = 0m,
                // STAG COMPLETE (2026-11-23): the stag spark's wife half reads the MARRIAGE dyad's own `love`. The
                // fixture dyad carries it so a fixture that binds the husband to a dyad is total (a missing dimension is a
                // CEL runtime error, not a low score); genesis seeds `love` from the marriage preset in every session.
                ["love"] = 40m,
                // REFUSAL-WEAR (2026-11-22): the pair's wear exists on every fixture dyad (the gate reads it) and is 0,
                // so no fixture's gate moves until a test writes a refusal.
                ["refusalWear"] = 0m,
                // D-079 (2026-11-26): the acceptance formula reads the pair's concealment as its exposure term, so every fixture
                // dyad carries it. 50 is neutral: half-hidden, which neither adds nor removes pressure on its own.
                ["concealment"] = 50m,
                ["opportunity"] = 50m,
            });

    internal static CoupleRuntime Couple(string a, string b, decimal frequency = 30m)
        => new(
            a,
            b,
            "married",
            frequency,
            20m,
            50m,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [a] = 40m,
                [b] = 45m,
            });

    internal static SessionSettings Settings(
        IReadOnlyList<TendencySetting>? tendencies = null,
        decimal tendencyInfluence = 0m,
        decimal crossingScale = 1m,
        int floor = 1,
        int ceiling = 5,
        int? pin = null)
        => new(
            tendencies ?? [],
            tendencyInfluence,
            crossingScale,
            new IntensitySettings(floor, ceiling, pin),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Operator,
                ["host"] = AgentControl.Engine,
            },
            "monogamous",
            GenesisMode.AutoAccept,
            false);

    internal static TimeframeProfile Timeframe(
        int startMinuteOfDay = 1140,
        int spanMinutes = 900,
        IReadOnlyList<IntensityEnvelopePoint>? envelope = null,
        string chapterUnit = TimeframeProfile.ChapterUnitNight)
        => new(
            new TimeOfDay(0, startMinuteOfDay),
            spanMinutes,
            EndBehavior.Close,
            envelope ?? [new IntensityEnvelopePoint(0m, 1m, 5)],
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            chapterUnit,
            // STEP 10: the fixture declares the same chapter count the payload schema requires (a 'night' unit is one).
            TimeframeProfile.DaysFor(spanMinutes));

    internal static TempoBounds Tempo(TempoMode mode = TempoMode.Scene, int minWords = 200, int maxWords = 400)
        => new(mode, new WordRange(minWords, maxWords));

    /// <summary>A scene's story duration. Tempo carries no minutes; the storylet does.</summary>
    internal static MinuteRange Duration(int min = 10, int max = 30) => new(min, max);

    /// <summary>No gap before the beat, which is the common case.</summary>
    internal static MinuteRange NoGap => new(0, 0);

    internal static DramaState State(
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<DyadRuntime>? dyads = null,
        IReadOnlyList<CoupleRuntime>? couples = null,
        IReadOnlyList<Fact>? facts = null,
        IReadOnlyDictionary<string, Cooldown>? cooldowns = null,
        int clockMinute = 300,
        int stepIndex = 1,
        Completion? completion = null)
    {
        var agentList = agents is null ? DefaultAgents() : agents;
        var agentMap = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in agentList)
        {
            agentMap[agent.AgentId] = agent;
        }

        // The fixture world's pair is Becky and Dean, the two agents every fixture selection test uses. It carries the
        // dyad genesis would build for a declared pair, because the ladder's first rungs and the temptation beat read
        // dyad(wife, other).attraction and a missing dyad is DRAMA-CEL-003 (a step failure) rather than a low interest.
        // A test that wants a specific attraction passes `dyads:` itself.
        var dyadList = dyads ?? (agentMap.ContainsKey("becky") && agentMap.ContainsKey("dean")
            ? [Dyad("becky", "dean")]
            : Array.Empty<DyadRuntime>());
        var dyadMap = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal);
        foreach (var dyad in dyadList)
        {
            dyadMap[$"{dyad.A}|{dyad.B}"] = dyad;
        }

        var coupleList = couples is null ? Array.Empty<CoupleRuntime>() : couples;
        var coupleMap = new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal);
        foreach (var couple in coupleList)
        {
            coupleMap[StateCelView.CoupleKey(couple.A, couple.B)] = couple;
        }

        IReadOnlyDictionary<string, Cooldown> cooldownList = cooldowns is null
            ? new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
            : cooldowns;
        var cooldownMap = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal);
        foreach (var pair in cooldownList)
        {
            cooldownMap[pair.Key] = pair.Value;
        }

        var factList = facts is null ? Array.Empty<Fact>() : facts;

        return new DramaState(
            "session-1",
            stepIndex,
            new WorldClock(clockMinute),
            agentMap,
            dyadMap,
            coupleMap,
            DefaultReasonTracks(agentMap),
            new SortedDictionary<string, Belief>(StringComparer.Ordinal),
            factList,
            cooldownMap,
            new SortedDictionary<string, long>(StringComparer.Ordinal),
            "monogamous",
            completion);
    }

    internal static IReadOnlyList<AgentRuntime> DefaultAgents()
        => [Agent("becky", "wife"), Agent("dean", "other"), Agent("ken", "husband", control: AgentControl.Operator)];

    internal static StateCelView View(
        DramaState state,
        SessionSettings? settings = null,
        decimal recentTension = 0m,
        IReadOnlyList<string>? recentTags = null,
        IReadOnlyDictionary<string, decimal>? locationPrivacy = null)
    {
        var privacy = locationPrivacy ?? new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            [LivingRoom] = 30m,
            [Kitchen] = 60m,
            [Garden] = 80m,
        };

        var tags = new HashSet<string>(StringComparer.Ordinal);
        if (recentTags is not null)
        {
            foreach (var tag in recentTags)
            {
                tags.Add(tag);
            }
        }

        return new StateCelView(
            state,
            settings ?? Settings(),
            privacy,
            new RecentBeatWindow(recentTension, tags));
    }

    internal static StoryletEntry MakeStorylet(
        string id,
        string? initiatorRole = "wife",
        bool world = false,
        string intentionPredicate = "agent(wife).need.attention > 0",
        string intentionStrength = "agent(wife).need.attention",
        string preconditions = "true",
        string interest = "10",
        IReadOnlyList<string>? tags = null,
        IReadOnlyList<StoryletRole>? roles = null,
        IReadOnlyList<StoryletCheck>? checks = null,
        IReadOnlyList<string>? effects = null,
        StoryletContract? contract = null,
        StoryletCooldown? cooldown = null,
        IReadOnlyList<StoryletMilestone>? milestones = null,
        IReadOnlyList<string>? closesBasins = null,
        IntensityBand? band = null,
        string tempo = "tempo.steady",
        int version = 1,
        string? location = null,
        string? relocation = null,
        bool dayEnd = false)
    {
        var payload = new Storylet(
            Initiator: new StoryletInitiator(initiatorRole, world ? true : null),
            Intention: world || initiatorRole is null
                ? null
                : new StoryletIntention(intentionPredicate, intentionStrength),
            Roles: roles ?? [],
            Preconditions: preconditions,
            Interest: interest,
            Tags: tags ?? ["agenda:socialize"],
            Checks: checks ?? [],
            Effects: effects ?? [],
            Contract: contract ?? new StoryletContract([], [], "stop when the beat is done", []),
            Tempo: tempo,
            Duration: Duration(),
            Gap: NoGap,
            IntensityBand: band ?? new IntensityBand(1, 2),
            Cooldown: cooldown ?? new StoryletCooldown(60, null, new StoryletScope()),
            Milestones: milestones ?? [],
            ClosesBasins: closesBasins,
            Location: location,
            Relocation: relocation,
            // STEP 10: the night-closing declaration, absent on every beat that does not declare it.
            DayEnd: dayEnd ? true : null);

        // Synthetic encounter acts need the same required metadata the content pack carries; the fixture's generic
        // ladder/contact probes are neutral (no exposure requirement), while the exposure-specific tests load real rows.
        if (ActExposure.IsEncounterAct(payload))
        {
            payload = payload with
            {
                ExposureTier = ExposureTier.None,
                PublicContact = PublicContact.Open,
            };
        }

        return new(id, version, payload);
    }

    internal static StoryletRole Role(string name, string eligibility = "true", bool renders = true, int order = 0)
        => new(name, eligibility, renders, order);

    internal static StoryletCheck Check(
        string id,
        string subjectRole = "wife",
        OutcomeClass outcomeClass = OutcomeClass.Crossing,
        string propensity = "0.5",
        IReadOnlyList<StoryletOutcome>? outcomes = null)
        => new(id, outcomeClass, subjectRole, propensity, outcomes ?? [Outcome("cross"), Outcome("resist")]);

    internal static StoryletOutcome Outcome(
        string id,
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<string>? mustInclude = null,
        IReadOnlyList<string>? mustNot = null)
        => new(id, effects ?? [], new OutcomeContract(mustInclude ?? [], mustNot ?? []), false);

    internal static CovertAction Covert(
        string id,
        string actorRole,
        string description = "a hand on a knee under the table",
        IReadOnlyList<Noticing>? noticing = null)
        => new(id, actorRole, description, noticing ?? [new Noticing("husband", "0.5")]);

    internal static BoundaryRuleEntry Boundary(
        string id,
        BoundaryKind kind,
        BoundaryScope? scope = null,
        IReadOnlyList<string>? tags = null,
        string? predicate = null,
        IReadOnlyList<string>? lexicon = null,
        string? clause = null,
        string? sex = null)
        => new(id, new BoundaryRule(scope ?? new GlobalBoundaryScope(), kind, tags, predicate, lexicon, clause, sex));

    /// <summary>D-621: the plan-time public-surface husband witness record, mirrored from the content pack.</summary>
    internal static FactType WitnessResponseFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Interpretive,
            OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("c", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
                new FactArg("perception", FactArgType.Text, true),
                new FactArg("knowledge", FactArgType.Text, true),
                new FactArg("response", FactArgType.Text, true),
                new FactArg("missReason", FactArgType.Text, true),
                new FactArg("sourceKind", FactArgType.Text, true),
                new FactArg("loc", FactArgType.Text, false),
            ],
            [],
            [],
            false,
            "Engine-owned witness outcome; never extracted from prose.");

    internal static FactTypeEntry MakeFactType(
        string id,
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<FactInfluence>? influence = null,
        FactCategory category = FactCategory.LoadBearing,
        OutcomeClass? outcomeClass = OutcomeClass.Perception,
        FactObservability observability = FactObservability.Observable)
        => new(
            id,
            new FactType(
                category,
                observability,
                outcomeClass,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                effects ?? [],
                influence ?? [],
                false,
                "test fact"));

    internal static Fact MakeFact(string factId, string factTypeId, int clockMinute = 1200, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var arg in args)
        {
            values[arg.Key] = arg.Value;
        }

        return new Fact(factId, factTypeId, values, "Engine", "Public", true, clockMinute, 1, false, null, null);
    }

    internal static ArcRecognizerEntry MakeRecognizer(
        string id,
        IReadOnlyList<ArcRole>? roles = null,
        IReadOnlyList<Milestone>? milestones = null,
        Episode? episode = null,
        IReadOnlyList<Basin>? basins = null,
        UnnamedBasin? unnamed = null,
        int version = 1)
        => new(
            id,
            version,
            new ArcRecognizerPayload(
                roles ?? [new ArcRole("wife", "true"), new ArcRole("other", "true")],
                milestones ?? [],
                episode,
                basins ?? [],
                unnamed ?? new UnnamedBasin("nothing happened", ["closing:unnamed"])));

    internal static IntentionsSnapshot Intentions(params AgentIntention[] intentions)
        => new(intentions);

    /// <summary>A deterministic fact-id sequence ("f1", "f2", ...) for the committer.</summary>
    internal static Func<string> FactIds()
    {
        var next = 0;
        return () =>
        {
            next++;
            return $"f{next}";
        };
    }

    internal static StoryletEntry Closing(
        string id,
        params string[] closesBasins)
        => MakeStorylet(
            id,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            closesBasins: closesBasins,
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    internal static StepPlan Plan(
        string storyletId,
        IReadOnlyList<ResolvedCheck>? checks = null,
        IReadOnlyList<RngDraw>? draws = null,
        int clockStart = 240,
        int clockEnd = 300,
        int stepIndex = 1,
        int rung = 2,
        string tempoId = "tempo.steady",
        string sceneLocationId = LivingRoom,
        IReadOnlyList<string>? arrivedAgentIds = null,
        string? routeRelocation = null,
        bool routeApplied = false)
        => new(
            "step-1",
            stepIndex,
            clockStart,
            clockEnd,
            storyletId,
            1,
            sceneLocationId,
            arrivedAgentIds ?? Array.Empty<string>(),
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            checks ?? [],
            [],
            rung,
            tempoId,
            draws ?? [],
            RouteRelocation: routeRelocation,
            RouteApplied: routeApplied);

    /// <summary>
    /// The scenario's declared places for the test fixtures (ARCHITECTURE-V2 section 16.1): the living room is the hub,
    /// the kitchen and the garden open off it. Selection needs the map to resolve each beat's recorded location and to
    /// judge co-presence, so every fixture that runs the selector passes this list rather than inventing a place.
    /// </summary>
    internal static IReadOnlyList<LocationDefinition> Locations() =>
    [
        new LocationDefinition(LivingRoom, "Living room", null, 40m, [Kitchen, Garden], "A long low room with the good sofa at one end.",
            UndressLimit: "none", Facilities: [], WalkIn: true, Surfaces: ["floor", "seat", "wall"],
            EncounterRisk: 20m, RiskNote: "Fixture public room."),
        new LocationDefinition(Kitchen, "Kitchen", null, 15m, [LivingRoom], "Bright, tiled, bottles in ranks on the counter.",
            UndressLimit: "none", Facilities: ["water"], WalkIn: true, Surfaces: ["counter", "floor", "wall"],
            EncounterRisk: 25m, RiskNote: "Fixture shared kitchen."),
        new LocationDefinition(Garden, "Garden", null, 80m, [LivingRoom], "Gravel, a lit path, and the cold coming up off the ground.",
            UndressLimit: "full", Facilities: ["lock"], WalkIn: false, Surfaces: ["bench", "floor", "tree", "wall"],
            EncounterRisk: 10m, RiskNote: "Fixture secluded garden."),
    ];

    /// <summary>The same declaration as the committer's map, which presence validation reads.</summary>
    internal static DreamGenClone.Domain.RolePlay.Drama.World.LocationMap LocationMap()
        => DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(Locations());
}
