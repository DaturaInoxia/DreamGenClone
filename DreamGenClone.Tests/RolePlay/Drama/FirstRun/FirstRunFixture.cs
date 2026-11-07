using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.FirstRun;

/// <summary>
/// T-S2-59: the offline "first run" fixture. It is a complete, deterministic Drama content pack built in code (no
/// <c>content/drama</c> directory, no network, no real model): the B-193 genesis catalog from
/// <see cref="GenesisTestData"/>, one moment storylet, one arc recognizer whose basin the seeded guilt already reaches,
/// and the closing storylet for that basin. It seeds a fresh temp SQLite database, creates the session header plus its
/// legacy <see cref="RolePlaySession"/> reader row, and composes the real
/// <see cref="DramaSessionService"/>/<see cref="DramaStepOrchestrator"/> around scripted completion clients.
/// <para>
/// The same fixture also backs the T-S2-62 harness tests: they need a temp database that already carries a Drama
/// session, exactly as an operator database would. <see cref="CreateAsync"/> can leave the session in Genesis so the
/// harness exercises its own auto-accept path.
/// </para>
/// </summary>
internal static class FirstRunFixture
{
    internal const string ScenarioId = "the-party";
    internal const string SessionId = "first-run-session";
    internal const long SeedValue = 1313L;

    internal const string EngineSettingsId = "engine";
    internal const string VerifierPolicyId = "verifier.default";
    internal const string TimeframeId = "timeframe.party";
    internal const string WritingStyleId = "style.party";
    internal const string TempoId = "tempo.steady";
    internal const string BoundaryId = "boundary.global.blocked";
    internal const string MomentStoryletId = "scene.first";
    internal const string ClosingStoryletId = "closing.arc.affair.recommitted";
    internal const string RecognizerId = "arc.affair";

    internal const string RenderText =
        "<public>The room settles into a careful quiet while the moment holds between them.</public>";

    internal const string CloseText =
        "The room holds its breath while the moment settles between them.";

    internal const string VerifierPass = "{\"violations\":[]}";

    internal const string ExtractionEmpty = "{\"facts\":[]}";

    internal const string GenesisProposal =
        "{\"origins\":[{\"a\":\"becky\",\"b\":\"dean\",\"originTypeId\":\"origin.husband-best-friend\","
        + "\"rationale\":\"They met through Ken years ago.\"}],\"backstory\":[],\"couples\":[],"
        + "\"climate\":\"A quiet party with old friends and one unresolved history.\"}";

    /// <summary>
    /// Seeds a fresh temp database. <paramref name="autoAcceptGenesis"/> accepts step 0 immediately; otherwise the
    /// session stays in <see cref="DramaSessionStatus.Genesis"/> for the caller (the harness) to auto-accept.
    /// </summary>
    internal static async Task<FirstRunHarness> CreateAsync(bool autoAcceptGenesis = true)
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await SeedCatalogAsync(db);
            await CreateSessionHeaderAsync(db);
            await CreateLegacySessionAsync(db);

            var harness = BuildService(db);
            if (autoAcceptGenesis)
            {
                await harness.Service.AutoAcceptGenesisAsync(SessionId);
            }

            return harness;
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    /// <summary>Creates the legacy session row a pinned harness run needs before its first step is projected.</summary>
    internal static async Task CreateLegacySessionAsync(
        DramaTestDb db,
        string sessionId = SessionId,
        string title = "The Party")
    {
        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        await sessions.SaveRolePlaySessionAsync(new RolePlaySession
        {
            Id = sessionId,
            Title = title,
            ScenarioId = ScenarioId,
            EngineKind = RolePlayEngineKind.Drama,
            Status = RolePlaySessionStatus.InProgress,
        });
    }

    /// <summary>
    /// The real service around scripted clients. <paramref name="renderText"/> and <paramref name="extractionJson"/>
    /// exist so a test can exercise what a beat's outcome actually commits: the outcome effects are applied by
    /// <c>StateCommitter</c> from the plan, and the extraction only confirms the planned check.
    /// </summary>
    internal static FirstRunHarness BuildService(
        DramaTestDb db,
        string? genesisProposal = null,
        string? renderText = null,
        string? extractionJson = null)
    {
        var sink = new RecordingHarnessSink();

        var genesisClient = new DramaGenesisClient(
            new ScriptedCompletionClient(genesisProposal ?? GenesisProposal),
            new FixedModelResolver(AppFunction.DramaGenesis));
        var renderClient = new DramaRenderClient(
            new ScriptedCompletionClient(repeatLast: true, renderText ?? RenderText),
            new FixedModelResolver(AppFunction.DramaRender));
        var verifierClient = new DramaVerifierClient(
            new ScriptedCompletionClient(repeatLast: true, VerifierPass),
            new FixedModelResolver(AppFunction.DramaVerifier));
        var closeClient = new DramaCloseClient(
            new ScriptedCompletionClient(repeatLast: true, CloseText),
            new FixedModelResolver(AppFunction.DramaNarrativeClose));
        var extractionClient = new DramaExtractionClient(
            new ScriptedCompletionClient(repeatLast: true, extractionJson ?? ExtractionEmpty),
            new FixedModelResolver(AppFunction.DramaExtraction));

        var genesis = new DramaGenesisService(
            db.Sessions,
            db.Journal,
            genesisClient,
            sink,
            new GenesisCatalogBuilder(db.Catalog));

        var repairLoop = new RepairLoop(renderClient, verifierClient, sink);
        var replayer = new DramaReplayer(db.Journal);
        var projector = new CompatibilityProjector(
            new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance),
            new RolePlayStateRepository(db.PersistenceOptions),
            db.Journal);
        var orchestrator = new DramaStepOrchestrator(
            db.Sessions,
            db.Journal,
            replayer,
            new DramaStepCatalogBuilder(db.Catalog),
            closeClient,
            extractionClient,
            repairLoop,
            projector,
            sink);

        var service = new DramaSessionService(genesis, orchestrator);
        return new FirstRunHarness(db, service, orchestrator, sink, replayer);
    }

    private static async Task CreateSessionHeaderAsync(DramaTestDb db)
    {
        var now = DateTime.UtcNow;
        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            SessionId,
            ScenarioId,
            DramaSessionStatus.Genesis,
            SeedValue,
            "{}",
            JsonSerializer.Serialize(Settings(), DramaJson.Options),
            -1,
            null,
            -1,
            null,
            now,
            now));
    }

    internal static SessionSettings Settings()
        => new(
            [],
            0m,
            1m,
            new IntensitySettings(1, 5, null),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["host"] = AgentControl.Engine,
            },
            "none",
            GenesisMode.AutoAccept,
            false);

    private static async Task SeedCatalogAsync(DramaTestDb db)
    {
        foreach (var preset in GenesisTestData.Presets())
        {
            await SeedAsync(db, CatalogKinds.CharacterPreset, preset.Key, preset.Value, "Global");
        }

        foreach (var character in GenesisTestData.Characters())
        {
            await SeedAsync(db, CatalogKinds.CharacterDefinition, character.Key, character.Value, "Global");
        }

        foreach (var origin in GenesisTestData.Origins())
        {
            await SeedAsync(db, CatalogKinds.OriginType, origin.Key, origin.Value, "Global");
        }

        foreach (var rule in GenesisTestData.SeedRules())
        {
            await SeedAsync(db, CatalogKinds.GenesisRule, rule.Key, rule.Value, "Global");
        }

        foreach (var rule in GenesisTestData.ClickRules())
        {
            await SeedAsync(db, CatalogKinds.CompatibilityRule, rule.Key, rule.Value, "Global");
        }

        await SeedAsync(db, CatalogKinds.EngineSettings, EngineSettingsId, Engine(), "Global");
        await SeedAsync(db, CatalogKinds.TimeframeProfile, TimeframeId, DramaFixtures.Timeframe(), "Global");
        await SeedAsync(db, CatalogKinds.WritingStyle, WritingStyleId, WritingStyle(), "Global");
        await SeedAsync(db, CatalogKinds.TempoBounds, TempoId, Tempo(), "Global");
        await SeedAsync(db, CatalogKinds.VerifierPolicy, VerifierPolicyId, VerifierPolicy(), "Global");

        for (var rung = 1; rung <= 5; rung++)
        {
            await SeedAsync(db, CatalogKinds.IntensityRung, rung.ToString(System.Globalization.CultureInfo.InvariantCulture), Rung(rung), "Global");
        }

        await SeedAsync(
            db,
            CatalogKinds.BoundaryRule,
            BoundaryId,
            DramaFixtures.Boundary(BoundaryId, BoundaryKind.Tag, tags: ["content:blocked"]).Payload,
            "Global");

        await SeedAsync(db, CatalogKinds.Storylet, MomentStoryletId, MomentStorylet().Payload, "Global");
        await SeedAsync(db, CatalogKinds.Storylet, ClosingStoryletId, ClosingStorylet().Payload, "Global");
        await SeedAsync(db, CatalogKinds.ArcRecognizer, RecognizerId, Recognizer().Payload, "Global");
        await SeedAsync(db, CatalogKinds.ScenarioSetup, "setup", Setup(), "Scenario:" + ScenarioId);
    }

    private static async Task SeedAsync(DramaTestDb db, string kind, string entryId, object payload, string scope)
    {
        var payloadJson = JsonSerializer.Serialize(payload, DramaJson.Options);
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            kind,
            entryId,
            0,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "first-run-fixture",
            entryId,
            "First-run fixture content.",
            "[]",
            payloadJson,
            "hash-" + kind + "-" + entryId,
            DateTime.UtcNow,
            "seeder:first-run-fixture"));
    }

    private static EngineSettings Engine()
        => new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 100,
            SuggestionsTopK: 3,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 10m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000),
            ChannelFormat: new ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(10),
            SessionDefaults: new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review));

    private static WritingStyle WritingStyle()
        => new(["keep the prose tactile"], "third", "past", ["purple prose"]);

    private static TempoBounds Tempo()
        => new(TempoMode.Scene, new WordRange(1, 500));

    private static VerifierPolicy VerifierPolicy()
        => new(
            0,
            new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
            {
                ["Crossing"] = VerifierAction.RejectStep,
                ["Disclosure"] = VerifierAction.RejectStep,
                ["Perception"] = VerifierAction.RejectStep,
                ["Commitment"] = VerifierAction.RejectStep,
                ["Presence"] = VerifierAction.AcceptWithDeviation,
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));

    private static IntensityRung Rung(int rung)
        => new(
            rung,
            "Rung " + rung.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
            [],
            [],
            "Committed");

    private static StoryletEntry MomentStorylet()
        => DramaFixtures.MakeStorylet(
            MomentStoryletId,
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).need.attention > 0",
            intentionStrength: "agent(wife).need.attention",
            interest: "20",
            tags: ["agenda:attention"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["add(dyad(wife, other).attraction, 5)"],
            milestones: [new StoryletMilestone(RecognizerId, "engaged", null)],
            cooldown: new StoryletCooldown(60, null, new StoryletScope()));

    private static StoryletEntry ClosingStorylet()
        => DramaFixtures.MakeStorylet(
            ClosingStoryletId,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            roles: [DramaFixtures.Role("wife", renders: false)],
            closesBasins: [RecognizerId + ":recommitted"],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    private static ArcRecognizerEntry Recognizer()
        => DramaFixtures.MakeRecognizer(
            RecognizerId,
            roles:
            [
                new ArcRole("wife", "true"),
                new ArcRole("other", "true"),
                new ArcRole("husband", "true"),
            ],
            milestones: [new Milestone("engaged", "engaged", false, "true")],
            basins:
            [
                new Basin(
                    "crossed",
                    "crossed a line",
                    "ending.crossed",
                    "exists(fact('intimacy-step', {a: wife, b: other, code: '2b'}))",
                    ["closing:crossed"]),
                new Basin(
                    "recommitted",
                    "recommitted",
                    "ending.recommitted",
                    "agent(wife).affect.guilt >= 8",
                    ["closing:recommitted"]),
            ],
            unnamed: new UnnamedBasin("nothing happened", ["closing:unnamed"]));

    private static ScenarioSetup Setup()
        => GenesisTestData.Setup(openPair: true) with
        {
            TimeframeId = TimeframeId,
            WritingStyleId = WritingStyleId,
            StartPresence =
            [
                new Presence("becky", "living-room"),
                new Presence("ken", "living-room"),
                new Presence("dean", "living-room"),
                new Presence("host", "living-room"),
            ],
            OpeningStoryletIds = [MomentStoryletId],
            BoundaryRuleIds = [BoundaryId],
        };
}

/// <summary>The composed first-run services plus the temp database and the debug sink the test asserts against.</summary>
internal sealed class FirstRunHarness : IAsyncDisposable
{
    internal FirstRunHarness(
        DramaTestDb db,
        DramaSessionService service,
        DramaStepOrchestrator orchestrator,
        RecordingHarnessSink sink,
        DramaReplayer replayer)
    {
        Db = db;
        Service = service;
        Orchestrator = orchestrator;
        Sink = sink;
        Replayer = replayer;
    }

    internal DramaTestDb Db { get; }

    internal DramaSessionService Service { get; }

    /// <summary>The orchestrator, for a step that forces a storylet (the steer pick path).</summary>
    internal DramaStepOrchestrator Orchestrator { get; }

    internal RecordingHarnessSink Sink { get; }

    internal DramaReplayer Replayer { get; }

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}
