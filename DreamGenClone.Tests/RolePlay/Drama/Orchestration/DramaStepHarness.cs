using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-40: the shared orchestrator harness for the replay and retry tests. It is the same temp-SQLite + scripted
/// completion-client setup T-S2-39's own tests use: a genesis-equivalent step-0 state and snapshot, one ready session, and
/// a small in-memory catalog with one storylet. It exists so the journal and command tests do not re-state that fixture.
/// </summary>
internal sealed class DramaStepHarness : IAsyncDisposable
{
    internal const string SessionId = "session-1";
    internal const string ScenarioId = "the-party";
    internal const string RenderText = "<public>She holds his gaze across the table and says nothing at all.</public>";
    internal const string CloseText = "The room holds its breath while the moment settles between them.";
    internal const string VerifierPass = "{\"violations\":[]}";
    internal const string ExtractionEmpty = "{\"facts\":[]}";

    private DramaStepHarness(
        DramaTestDb db,
        ScriptedCompletionClient completion,
        RecordingHarnessSink sink,
        DramaReplayer replayer,
        DramaStepOrchestrator orchestrator,
        DramaState head,
        InMemoryDramaCatalogStore catalog)
    {
        Db = db;
        Completion = completion;
        Sink = sink;
        Replayer = replayer;
        Orchestrator = orchestrator;
        Head = head;
        Catalog = catalog;
    }

    internal DramaTestDb Db { get; }

    internal ScriptedCompletionClient Completion { get; }

    internal RecordingHarnessSink Sink { get; }

    /// <summary>
    /// The in-memory catalog the orchestrator was built over, exposed so the UI harnesses (the session inspector's
    /// renderer) can register the same catalog builder the step ran on and read the same pinned rows.
    /// </summary>
    internal InMemoryDramaCatalogStore Catalog { get; }


    internal DramaReplayer Replayer { get; }

    internal DramaStepOrchestrator Orchestrator { get; }

    internal DramaState Head { get; }

    public ValueTask DisposeAsync() => Db.DisposeAsync();

    internal static Task<DramaStepHarness> CreateAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        params string[] responses)
        => CreateAsync(maxRepairs, storylets, null, responses);

    internal static Task<DramaStepHarness> CreateAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        Completion? completion,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], completion, null, responses);

    /// <summary>
    /// T-S2-61: the same harness with hard <c>BoundaryRule</c> entries in the pinned catalog, so a step can be observed
    /// being filtered at selection (tag / CEL predicate) or rejected at verification (lexicon).
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithBoundariesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, boundaryRules, null, null, responses);

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the global rules are in the catalog but the scenario's <c>boundaryRuleIds</c> is
    /// EMPTY â€” the measured session <c>196885ea</c> shape. A Global rule must still be in force (and carry its clause into
    /// the contract), because the operator's standing limit is not the scenario's to remove.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithUndeclaredBoundariesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, boundaryRules, null, null, responses, declareBoundariesInSetup: false);

    /// <summary>The boundary-rule harness with extra pinned fact types, so the extraction gate can be exercised.</summary>
    internal static Task<DramaStepHarness> CreateWithBoundariesAndFactTypesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        IReadOnlyList<FactTypeEntry> factTypes,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, boundaryRules, null, null, responses, null, factTypes);

    /// <summary>The same harness with an explicit committed head state (arcs, completion, clock), for completion-kind tests.</summary>
    internal static Task<DramaStepHarness> CreateWithStateAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        DramaState head,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, head, responses);

    /// <summary>
    /// D-298: the same harness with an explicit head state AND extra pinned fact types. The deferred-appointment test seeds a
    /// <c>secret-meeting</c> fact before the session plays, so the fact type must be in the catalog the step reads.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithStateAndFactTypesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<FactTypeEntry> factTypes,
        DramaState head,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, head, responses, null, factTypes);

    /// <summary>
    /// The same harness with an explicit head state and pinned arc recognizers. Completion needs the recognizers to
    /// choose a span-end unnamed closing and to keep an existing arc instance across a commit.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithStateAndRecognizersAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<ArcRecognizerEntry> recognizers,
        DramaState head,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, head, responses, recognizers);

    /// <summary>
    /// The same harness with extra pinned load-bearing fact types. A class the shared harness does not model (for
    /// example Perception's <c>noticed</c>) can be exercised end to end without changing the fact-type set every other
    /// measurement test sees.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithFactTypesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<FactTypeEntry> factTypes,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, null, responses, null, factTypes);

    /// <summary>
    /// A legacy harness factory kept for the retired close-extraction test. D-192 removed the close extraction, so the
    /// setting has no effect; the name remains so older fixtures still compile and the summary-not-extracted proof can
    /// reuse its script shape.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithCloseExtractionAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<FactTypeEntry> factTypes,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, null, responses, null, factTypes, null, closeExtraction: true);

    /// <summary>
    /// D-192: a harness with a supplied close client and close policy, so a failed or timed-out summary can be proven
    /// non-fatal without changing the shared fixture.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithCloseAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<FactTypeEntry> factTypes,
        IDramaCloseClient closeClient,
        DramaClosePolicy closePolicy,
        params string[] responses)
        => CreateCoreAsync(
            maxRepairs,
            storylets,
            [],
            null,
            null,
            responses,
            null,
            factTypes,
            closeClient: closeClient,
            closePolicy: closePolicy);

    /// <summary>
    /// The same harness with an explicit verifier policy. A test that needs the permissive seeded policy (Commitment
    /// accepted with a deviation) rather than the harness default (rejects it) can state exactly which class is
    /// repairable, which is what decides whether the repair loop gates a pass or rejects it outright.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithFactTypesAndPolicyAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<FactTypeEntry> factTypes,
        VerifierPolicy policy,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, null, responses, null, factTypes, policy);

    /// <summary>
    /// D-379 S4: an explicit committed head state AND a policy (for example Commitment AcceptWithDeviation on a ladder
    /// beat whose act-defining clause is missed), so the wrong-act rejection is proven end to end against the same
    /// persisted state the night reads.
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithStateAndPolicyAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        DramaState head,
        VerifierPolicy policy,
        IReadOnlyList<FactTypeEntry>? factTypes = null,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, [], null, head, responses, extraFactTypes: factTypes, policy: policy);

    private static async Task<DramaStepHarness> CreateCoreAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        Completion? completion,
        DramaState? headOverride,
        string[] responses,
        IReadOnlyList<ArcRecognizerEntry>? recognizers = null,
        IReadOnlyList<FactTypeEntry>? extraFactTypes = null,
        VerifierPolicy? policy = null,
        bool declareBoundariesInSetup = true,
        bool closeExtraction = false,
        IDramaCloseClient? closeClient = null,
        DramaClosePolicy? closePolicy = null)
    {
        var db = await DramaTestDb.CreateAsync();
        var completionClient = new ScriptedCompletionClient(responses);
        var sink = new RecordingHarnessSink();

        var render = new DramaRenderClient(completionClient, new FixedModelResolver(AppFunction.DramaRender));
        var verifier = new DramaVerifierClient(completionClient, new FixedModelResolver(AppFunction.DramaVerifier));
        var close = closeClient ?? new DramaCloseClient(completionClient, new FixedModelResolver(AppFunction.DramaNarrativeClose));
        var extraction = new DramaExtractionClient(completionClient, new FixedModelResolver(AppFunction.DramaExtraction));
        var repairLoop = new RepairLoop(render, verifier, sink);
        var catalog = BuildCatalog(maxRepairs, storylets, boundaryRules, recognizers, extraFactTypes, policy, declareBoundariesInSetup, closeExtraction);

        var head = headOverride ?? DramaFixtures.State(
            agents: DefaultAgents(),
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 0,
            // The prologue is step 1 of every session and establishes only (no effects), so these fixtures start from
            // "genesis plus the played prologue": head step 1, first played moment step 2. The prologue itself has its
            // own tests over the real pack.
            stepIndex: 1,
            completion: completion);

        await db.Journal.WriteSnapshotAsync(head);

        var now = DateTime.UtcNow;
        var session = new DramaSessionRecord(
            SessionId,
            ScenarioId,
            DramaSessionStatus.Ready,
            42L,
            "{}",
            JsonSerializer.Serialize(DramaFixtures.Settings(), DramaJson.Options),
            1,
            StateHasher.Compute(head),
            1,
            null,
            now,
            now,
            EngineSchemaVersion: 2);
        await db.Sessions.UpsertSessionAsync(session);

        // B-193 section 8.2 / I-19: the step prompt states the genesis-selected preset, so this fixture carries an
        // accepted seed for the head state it fabricates. The preset ids are the ones the fixture seed below references;
        // their descriptions live in the in-memory catalog (BuildCatalog).
        await db.Sessions.UpsertSeedAsync(new DramaGenesisSeedRecord(
            SessionId,
            GenesisSeedStatus.Accepted,
            DreamGenClone.Application.RolePlay.Drama.GenesisSeedMode.AutoAccept,
            JsonSerializer.Serialize(GenesisDraftBuilder.Build(GenesisTestData.Input()).Seed, DramaJson.Options),
            "[]",
            "Harness",
            now,
            null,
            now,
            now));

        var replayer = new DramaReplayer(db.Journal);
        var orchestrator = new DramaStepOrchestrator(
            db.Sessions,
            db.Journal,
            replayer,
            new DramaStepCatalogBuilder(catalog),
            close,
            extraction,
            repairLoop,
            new NoOpHarnessProjector(),
            sink,
            DramaProjectionPolicy.Default,
            closePolicy: closePolicy,
            finishChooser: new FirstPermittedFinishChooser());

        return new DramaStepHarness(db, completionClient, sink, replayer, orchestrator, head, catalog);
    }

    /// <summary>
    /// The primary harness storylet: a social beat the wife initiates. Its effect gives every committed step a non-empty
    /// dimension delta, so replay exercises the journaled dimension paths too.
    /// </summary>
    internal static StoryletEntry SmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10",
            effects: ["add(agent(wife).need.attention, 5)"]);

    /// <summary>
    /// A second beat with a step-scoped cooldown, so a multi-step test always has one eligible storylet: whichever beat
    /// step 1 draws, the other is still eligible at step 2.
    /// </summary>
    internal static StoryletEntry AltSmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk.alt",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            interest: "10",
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    private static IReadOnlyList<AgentRuntime> DefaultAgents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ];

    private static InMemoryDramaCatalogStore BuildCatalog(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        IReadOnlyList<ArcRecognizerEntry>? recognizers = null,
        IReadOnlyList<FactTypeEntry>? extraFactTypes = null,
        VerifierPolicy? policy = null,
        bool declareBoundariesInSetup = true,
        bool closeExtraction = false)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", BuildEngineSettings(closeExtraction));
        foreach (var (id, payload) in DramaFixtures.EncounterPolicies())
        {
            catalog.AddPayload(CatalogKinds.EncounterPolicy, id, "Global", payload);
        }

        catalog.AddPayload(
            CatalogKinds.VerifierPolicy,
            "verifier.default",
            "Global",
            policy ?? BuildVerifierPolicy(maxRepairs));
        catalog.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.the-party", "Global", DramaFixtures.Timeframe());
        catalog.AddPayload(CatalogKinds.WritingStyle, "style.sultry", "Global", BuildWritingStyle());
        catalog.AddPayload(
            CatalogKinds.TempoBounds,
            "tempo.steady",
            "Global",
            new TempoBounds(TempoMode.Scene, new WordRange(1, 500)));

        // S2: the authored pacing table. The brief cannot be built without it (no code fallback).
        foreach (var (id, payload) in DramaFixtures.PacingBudgets())
        {
            catalog.AddPayload(CatalogKinds.PacingBudget, id, "Global", payload);
        }

        // D-142: the scene-kind table. The brief cannot classify a scene without it (no code fallback).
        foreach (var (id, payload) in DramaFixtures.ActSituations())
        {
            catalog.AddPayload(CatalogKinds.ActSituation, id, "Global", payload);
        }

        // D-379/D-379B: the budget policy's cells and the per-kind packets. The catalog load requires all four
        // packets, and the opening beat's frame resolver reads the selected cell â€” no code fallback.
        foreach (var (id, payload) in DramaFixtures.BudgetPolicies())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicy, id, "Global", payload);
        }

        foreach (var (id, payload) in DramaFixtures.BudgetPolicyPackets())
        {
            catalog.AddPayload(CatalogKinds.ActBudgetPolicyPacket, id, "Global", payload);
        }

        for (var rung = 1; rung <= 5; rung++)
        {
            catalog.AddPayload(
                CatalogKinds.IntensityRung,
                "rung." + rung,
                "Global",
                new IntensityRung(
                    rung,
                    "Rung " + rung,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    ["keep it grounded"],
                    ["purple prose"],
                    "Committed",
                    // D-437 (Â§0 ruling 1): the rung's authored explicit-dialogue ceiling â€” the ruled map 1=X0, 2=X1,
                    // 3=X1, 4=X2, 5=X3, required by the validator, never inferred.
                    SpeechExplicitnessCeiling: rung switch
                    {
                        1 => 0,
                        2 or 3 => 1,
                        4 => 2,
                        _ => 3,
                    }));
        }

        catalog.AddPayload(CatalogKinds.ScenarioSetup, ScenarioId, "Scenario:" + ScenarioId, BuildScenarioSetup(storylets[0].Id, boundaryRules, declareBoundariesInSetup));

        // D-169: the writer-facing band lexicon the real pack ships, so the scene prompt's STATE IN WORDS block can be
        // asserted through a real step instead of only at the builder's unit level.
        catalog.AddPayload(
            CatalogKinds.Vocabulary,
            DimensionBandLexicon.VocabularyId,
            "Global",
            DramaFixtures.DimensionBandsVocabulary());

        // D-619: the writer-facing origin map the scene prompt's RELATIONSHIPS section reads. The head may carry dyads
        // with these origins; a fixture whose state has no origin dyad renders no section.
        catalog.AddPayload(
            CatalogKinds.OriginType,
            "origin.wife-friend",
            "Global",
            FixtureOrigin("They have known each other for years \u2014 an old friendship, not a first meeting."),
            "The wife's friend");
        catalog.AddPayload(
            CatalogKinds.OriginType,
            "origin.friends-husband",
            "Global",
            FixtureOrigin(
                "They are friends through the husband's own circle \u2014 they already know each other; do not stage a first introduction."),
            "A friend of both");

        // The real catalog's disclosure fact type, so an end-to-end step can commit told{a,b} (Private) and watch the
        // influence block run exactly as it does over the content pack.
        catalog.AddPayload(CatalogKinds.FactType, "told", "Global", ToldFactType());

        // The refusal the content pack's couple-time beats commit on a failed advance. Kept in the harness so an
        // end-to-end falls-flat step can assert its effects reached state.
        catalog.AddPayload(CatalogKinds.FactType, "advance-refused", "Global", AdvanceRefusedFactType());

        // D-621: the plan-time public-surface husband witness record. The harness engine carries the required
        // husbandWitness policy, so every witness-eligible beat emits this fact; the pinned catalog must define it.
        catalog.AddPayload(CatalogKinds.FactType, "witness-response", "Global", DramaFixtures.WitnessResponseFactType());

        // A Presence-class fact type: the harness policy accepts Presence with deviation, so a prose-originated claim of
        // this type survives reconciliation and exercises the extraction commit path end to end.
        catalog.AddPayload(
            CatalogKinds.FactType,
            "saw",
            "Global",
            DramaFixtures.MakeFactType("saw", outcomeClass: OutcomeClass.Presence).Payload);

        // The pack's declared presence types (ARCHITECTURE-V2 section 16.1 rule 4): each declares what its address means,
        // so a scripted extraction can move the cast and the committer applies it on the move-effect path.
        catalog.AddPayload(CatalogKinds.FactType, "moved", "Global", PresenceFactType("moved", PresenceEffect.Move));
        catalog.AddPayload(CatalogKinds.FactType, "arrived", "Global", PresenceFactType("arrived", PresenceEffect.Arrive));
        catalog.AddPayload(CatalogKinds.FactType, "left", "Global", PresenceFactType("left", PresenceEffect.Depart));

        if (extraFactTypes is not null)
        {
            foreach (var entry in extraFactTypes)
            {
                catalog.AddPayload(CatalogKinds.FactType, entry.Id, "Global", entry.Payload);
            }
        }

        foreach (var entry in storylets)
        {
            catalog.AddPayload(CatalogKinds.Storylet, entry.Id, "Global", entry.Payload);
        }

        if (recognizers is not null)
        {
            foreach (var entry in recognizers)
            {
                catalog.AddPayload(CatalogKinds.ArcRecognizer, entry.Id, "Global", entry.Payload);
            }
        }

        foreach (var rule in boundaryRules)
        {
            catalog.AddPayload(CatalogKinds.BoundaryRule, rule.Id, "Global", rule.Payload);
        }

        foreach (var (id, voice) in new[]
        {
            ("char.becky", "becky's voice is warm and watchful"),
            ("char.dean", "dean's voice is easy and amused"),
            ("char.ken", "ken's voice is quiet and deliberate"),
        })
        {
            catalog.AddPayload(CatalogKinds.CharacterDefinition, id, "Global", BuildCharacterDefinition(id, voice));
        }

        // B-193 section 8.2: the preset entries the accepted fixture seed references. The step prompt renders their
        // descriptions; the harness catalog's description is the in-memory store's fixed "test entry".
        foreach (var id in new[] { "wife.devoted", "husband.caring", "om.charmer", "bg.host" })
        {
            catalog.AddPayload(
                CatalogKinds.CharacterPreset,
                id,
                "Global",
                new CharacterPreset(PresetLayer.Personality, [], [], null, null, null, null, null, null, null));
        }

        catalog.AddPayload(
            CatalogKinds.CharacterPreset,
            "sexself.balanced",
            "Global",
            new CharacterPreset(PresetLayer.SexualSelf, [], [], null, null, null, null, null, null, null));

        return catalog;
    }

    private static OriginType FixtureOrigin(string writerNote)
        => new(
            new OriginRanges(
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(70m, 90m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(70m, 90m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(35m, 65m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(35m, 65m),
                new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range(10m, 30m),
                null),
            ["her-friends"],
            [],
            [],
            writerNote);

    private static FactType PresenceFactType(string id, PresenceEffect effect)
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
            [],
            [],
            true,
            "The character " + (effect switch
            {
                PresenceEffect.Move => "needs a declared place.",
                PresenceEffect.Arrive => "enters the named place, or the scene's place.",
                _ => "leaves for the named place; off stage only when the destination is 'off-stage'.",
            }),
            PresenceEffect: effect);

    private static FactType ToldFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Disclosure,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
            [],
            [
                new FactInfluence(
                    "b",
                    ["believe(perceiver, fact('told', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
            ],
            true,
            "A character discloses something that changes what the other knows.");

    private static FactType AdvanceRefusedFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Disclosure,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("beat", FactArgType.Tag, true),
            ],
            [],
            [],
            true,
            "A character's advance fell flat: the attempt did not land.");

    private static EngineSettings BuildEngineSettings(bool closeExtraction = false)
        => new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 100,
            SuggestionsTopK: 3,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 5m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000, 4000),
            ChannelFormat: new ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(5),
            SessionDefaults: new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review),
            CloseExtraction: closeExtraction, Commitments: CommitmentFixtures.Settings,
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
            Finish: DramaFixtures.FinishPolicy(),
            Encounter: DramaFixtures.EncounterConfiguration(),
            Director: DramaFixtures.DirectorPolicy(),
            ClaimModes: DramaFixtures.ClaimModePolicy(),
            DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
            Placement: DramaFixtures.PlacementPolicy(),
            PostEncounter: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            Awareness: DramaFixtures.AwarenessPolicy(),
            HusbandWitness: DramaFixtures.HusbandWitnessPolicy(),
            HusbandResponse: DramaFixtures.HusbandResponsePolicy(),
            HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy(),
            Routes: DramaFixtures.RoutePolicy(),
            // D-620: an encounter-opening step draws speech modes; the fixture pack must state the speech policy (no
            // code default is substituted). These are the authored-shape values the orchestrator tests use.
            Speech: new SpeechSettings(
                ArousalLow: 30m,
                ArousalHigh: 70m,
                MidClimb: 1,
                HighClimb: 2,
                HesitantPull: -1,
                FinishClimb: 2,
                AdorationArousalFloor: 45m,
                FacadeConversationCeiling: 1,
                FacadeWhisperCeiling: 2,
                FacadeWhisperAmount: 2,
                FacadeNonSpokenIntensity: 2));

    private static VerifierPolicy BuildVerifierPolicy(int maxRepairs)
        => new(
            maxRepairs,
            new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
            {
                ["Crossing"] = VerifierAction.RejectStep,
                ["Disclosure"] = VerifierAction.RejectStep,
                ["Perception"] = VerifierAction.RejectStep,
                ["Commitment"] = VerifierAction.RejectStep,
                ["Presence"] = VerifierAction.AcceptWithDeviation,
                // D-313 (2026-12-10): the location drift is Continuity; every policy needs an explicit entry for every class.
                ["Continuity"] = VerifierAction.RejectStep,
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
                ["WardrobeContinuity"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));

    private static WritingStyle BuildWritingStyle()
        => new(["keep the prose tactile"], "third", "past", ["purple prose"]);

    private static ScenarioSetup BuildScenarioSetup(
        string openingStoryletId,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        bool declareBoundariesInSetup)
        => new(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast:
            [
                new CastMember("becky", "becky", "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "dean", "char.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "ken", "char.ken", "husband", CastControl.OperatorChoice, true, []),
            ],
            Pairs: [],
            Couples: [],
            Arrangement: "monogamous",
            Locations:
            [
                // ARCHITECTURE-V2 section 16.1: adjacency is authored data, so a prose move between the two rooms has a
                // route and a move to a place the setup does not declare is refusable by name.
                new LocationDefinition(
                    "living-room", "Living room", null, 30m, ["kitchen"], "A room used by the tests.",
                    Surfaces: ["floor", "seat", "wall"],
                    UndressLimit: "partial",
                    Facilities: [],
                    Sound: "muffled",
                    WalkIn: true,
                    Opportunity: "some",
                    OwnerRole: "shared",
                    EncounterRisk: 35m),
                new LocationDefinition(
                    "kitchen", "Kitchen", null, 60m, ["living-room"], "A room used by the tests.",
                    Surfaces: ["counter", "floor", "wall"],
                    UndressLimit: "none",
                    Facilities: ["water"],
                    Sound: "carries",
                    WalkIn: true,
                    Opportunity: "brief",
                    OwnerRole: "shared",
                    EncounterRisk: 45m),
            ],
            StartPresence:
            [
                new Presence("becky", "living-room"),
                new Presence("dean", "living-room"),
                new Presence("ken", "living-room"),
            ],
            OpeningStoryletIds: [openingStoryletId],
            Tendencies: [],
            BoundaryRuleIds: declareBoundariesInSetup ? boundaryRules.Select(rule => rule.Id).ToList() : [],
            SessionDefaults: null,
            SettingAnchor: "A small party in a house; the evening is just beginning and the couple has just arrived.",
            // The prologue is derived from the setup on every catalog load, so a fixture setup needs its premise and the
            // authored opening the prologue must establish.
            Premise: new ScenarioPremise(
                "A small party of friends and co-workers, staying the night.",
                "A house with a garden and a hot tub.",
                "An evening, a night, and a morning."),
            OpeningTitle: "Arrival",
            OpeningText: "The couple has just arrived at the party house, and the party has not started yet.",
            // S2: the ambient environments. The default is declared last with a literal `true` predicate.
            Environments:
            [
                new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
            ],
            DefaultEnvironmentId: "party",
            MaxOtherMen: 1);

    private static CharacterDefinition BuildCharacterDefinition(string id, string voice)
        => new(
            new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, id),
            new CharacterPresets(BuildPreset(), BuildPreset(), null),
            null,
            [],
            [],
            voice,
            Description: null,
            PhysicalAttributes: null,
            BaseStats: null,
            // D-437 (Â§0 ruling 3): the catalog validator requires every cast member's authored speech profile â€” a
            // fixture character authors one real profile within the bands, never a default the loader infers.
            SpeechProfile: new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Praise, SpeechHusbandReference.None));

    private static PresetOptions BuildPreset()
        => new([new PresetOption("preset.default", 1m)]);

    /// <summary>D-465: the harness has no real model row; a finish beat picks the first permitted move deterministically.</summary>
    private sealed class FirstPermittedFinishChooser : IFinishMoveChooser
    {
        public Task<FinishMoveChoiceResult> ChooseAsync(
            FinishMoveChoiceRequest request,
            CancellationToken cancellationToken = default)
        {
            var key = request.Allowed[0].Key;
            var call = new DramaLlmCallRecord(
                Guid.NewGuid().ToString("N"),
                request.SessionId,
                request.StepId,
                "DramaRender",
                "finish-choice",
                1,
                "test-model",
                "test-provider",
                "{}",
                key,
                "{}",
                0,
                DateTime.UtcNow,
                null);
            return Task.FromResult(new FinishMoveChoiceResult(key, null, call));
        }
    }

    private sealed class NoOpHarnessProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}

/// <summary>The debug sink the harness assertions read (the T-S2-39 tests' recording sink, shared here).</summary>
internal sealed class RecordingHarnessSink : IRolePlayDebugEventSink
{
    internal List<RolePlayDebugEventRecord> Events { get; } = [];

    public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
    {
        Events.Add(record);
        return Task.CompletedTask;
    }
}

