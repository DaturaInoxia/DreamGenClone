using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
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
        DramaState head)
    {
        Db = db;
        Completion = completion;
        Sink = sink;
        Replayer = replayer;
        Orchestrator = orchestrator;
        Head = head;
    }

    internal DramaTestDb Db { get; }

    internal ScriptedCompletionClient Completion { get; }

    internal RecordingHarnessSink Sink { get; }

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
        => CreateCoreAsync(maxRepairs, storylets, [], completion, responses);

    /// <summary>
    /// T-S2-61: the same harness with hard <c>BoundaryRule</c> entries in the pinned catalog, so a step can be observed
    /// being filtered at selection (tag / CEL predicate) or rejected at verification (lexicon).
    /// </summary>
    internal static Task<DramaStepHarness> CreateWithBoundariesAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        params string[] responses)
        => CreateCoreAsync(maxRepairs, storylets, boundaryRules, null, responses);

    private static async Task<DramaStepHarness> CreateCoreAsync(
        int maxRepairs,
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        Completion? completion,
        params string[] responses)
    {
        var db = await DramaTestDb.CreateAsync();
        var completionClient = new ScriptedCompletionClient(responses);
        var sink = new RecordingHarnessSink();

        var render = new DramaRenderClient(completionClient, new FixedModelResolver(AppFunction.DramaRender));
        var verifier = new DramaVerifierClient(completionClient, new FixedModelResolver(AppFunction.DramaVerifier));
        var close = new DramaCloseClient(completionClient, new FixedModelResolver(AppFunction.DramaNarrativeClose));
        var extraction = new DramaExtractionClient(completionClient, new FixedModelResolver(AppFunction.DramaExtraction));
        var repairLoop = new RepairLoop(render, verifier, sink);
        var catalog = BuildCatalog(maxRepairs, storylets, boundaryRules);

        var head = DramaFixtures.State(
            agents: DefaultAgents(),
            dyads: [DramaFixtures.Dyad("becky", "dean")],
            clockMinute: 0,
            stepIndex: 0,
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
            0,
            StateHasher.Compute(head),
            0,
            null,
            now,
            now);
        await db.Sessions.UpsertSessionAsync(session);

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
            sink);

        return new DramaStepHarness(db, completionClient, sink, replayer, orchestrator, head);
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
        IReadOnlyList<BoundaryRuleEntry> boundaryRules)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", BuildEngineSettings());
        catalog.AddPayload(CatalogKinds.VerifierPolicy, "verifier.default", "Global", BuildVerifierPolicy(maxRepairs));
        catalog.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.the-party", "Global", DramaFixtures.Timeframe());
        catalog.AddPayload(CatalogKinds.WritingStyle, "style.sultry", "Global", BuildWritingStyle());
        catalog.AddPayload(
            CatalogKinds.TempoBounds,
            "tempo.steady",
            "Global",
            new TempoBounds(TempoMode.Scene, new WordRange(1, 500)));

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
                    "Committed"));
        }

        catalog.AddPayload(CatalogKinds.ScenarioSetup, ScenarioId, "Scenario:" + ScenarioId, BuildScenarioSetup(storylets[0].Id, boundaryRules));

        foreach (var entry in storylets)
        {
            catalog.AddPayload(CatalogKinds.Storylet, entry.Id, "Global", entry.Payload);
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

        return catalog;
    }

    private static EngineSettings BuildEngineSettings()
        => new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 100,
            SuggestionsTopK: 3,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 5m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(20000, 20000, 20000, 20000, 20000, 20000, 20000, 20000),
            ChannelFormat: new ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(5),
            SessionDefaults: new SessionDefaults(0m, 1m, 1, 5, GenesisMode.Review));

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
                ["Style"] = VerifierAction.AcceptWithDeviation,
                ["Tempo"] = VerifierAction.AcceptWithDeviation,
                ["Format"] = VerifierAction.RejectStep,
                ["Leak"] = VerifierAction.RejectStep,
                ["Boundary"] = VerifierAction.RejectStep,
            },
            new DeterministicVerifierSettings(20, true, true));

    private static WritingStyle BuildWritingStyle()
        => new(["keep the prose tactile"], "third", "past", ["purple prose"]);

    private static ScenarioSetup BuildScenarioSetup(string openingStoryletId, IReadOnlyList<BoundaryRuleEntry> boundaryRules)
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
                new LocationDefinition("living-room", "Living room", null, 30m, []),
                new LocationDefinition("kitchen", "Kitchen", null, 60m, []),
            ],
            StartPresence:
            [
                new Presence("becky", "living-room"),
                new Presence("dean", "living-room"),
                new Presence("ken", "living-room"),
            ],
            OpeningStoryletIds: [openingStoryletId],
            Tendencies: [],
            BoundaryRuleIds: boundaryRules.Select(rule => rule.Id).ToList(),
            SessionDefaults: null);

    private static CharacterDefinition BuildCharacterDefinition(string id, string voice)
        => new(
            new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, id),
            new CharacterPresets(BuildPreset(), BuildPreset(), null),
            null,
            [],
            [],
            voice);

    private static PresetOptions BuildPreset()
        => new([new PresetOption("preset.default", 1m)]);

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
