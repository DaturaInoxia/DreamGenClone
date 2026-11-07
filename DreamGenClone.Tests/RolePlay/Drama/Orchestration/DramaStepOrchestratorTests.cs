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

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-39: the 13-stage step orchestrator over the temp-SQLite persistence pattern and a small in-memory catalog. Every
/// LLM role is the real Infrastructure client driven by a <see cref="ScriptedCompletionClient"/> (the
/// <c>DramaLlmDoubles</c> pattern), so the tests exercise rendering, verification, the reader close, and extraction as
/// the pipeline actually calls them.
/// </summary>
public sealed class DramaStepOrchestratorTests
{
    private const string SessionId = "session-1";
    private const string ScenarioId = "the-party";
    private const string RenderText = "<public>She holds his gaze across the table and says nothing at all.</public>";
    private const string CloseText = "The room holds its breath while the moment settles between them.";
    private const string VerifierPass = "{\"violations\":[]}";
    private const string ExtractionEmpty = "{\"facts\":[]}";

    [Fact]
    public async Task PlayStep_CommittedStep_AdvancesHeadAndJournalsOneStep()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            VerifierPass,
            CloseText,
            ExtractionEmpty);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(1, result.StepIndex);
        Assert.Equal(DramaStepKind.Moment, result.Kind);
        Assert.False(result.SessionCompleted);
        Assert.Equal("turn-1", result.ProjectionTurnId);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(1, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Running, session.Status);
        Assert.Equal(result.StateHashAfter, session.HeadStateHash);

        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        var step = Assert.Single(committed);
        Assert.Equal(1, step.StepIndex);
        Assert.Equal(1, step.Attempt);
        Assert.Equal(DramaStepKind.Moment, step.Kind);
        Assert.NotNull(step.PlanJson);
        Assert.NotNull(step.IntentionsJson);
        Assert.NotNull(step.EligibilityJson);
        Assert.NotNull(step.DeltasJson);
        Assert.NotNull(step.RendersJson);
        Assert.NotNull(step.VerificationJson);
        Assert.Null(step.FailureJson);

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(1, snapshot!.StepIndex);
        Assert.Equal(step.StateHashAfter, snapshot.StateHash);

        var head = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        Assert.NotNull(head);
        Assert.True(head!.Clock.Minute > 0, "stage 0 must advance the clock before the step commits.");
        Assert.Equal(1, head.StepIndex);

        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepCommitted");
        Assert.Equal(4, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_VerifyThrowsLeavesStateUnchangedAndJournalsFailedStepWithTheCode()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            "not a verifier answer",
            "still not a verifier answer");

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));
        Assert.Equal("DRAMA-VER-001", ex.Code);

        await AssertStateUnchangedAsync(harness);
        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);
        Assert.Null(failed.StateHashAfter);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepFailed");
    }

    [Fact]
    public async Task PlayStep_FormatFailureThenValidRender_RepairsAndCommits()
    {
        await using var harness = await Harness.CreateAsync(
            maxRepairs: 2,
            [SmallTalk()],
            "no channel tags at all",
            RenderText,
            VerifierPass,
            CloseText,
            ExtractionEmpty);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.NotNull(step.VerificationJson);
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        Assert.Equal(2, verification.RootElement.GetProperty("attempts").GetArrayLength());

        // 2 renders + 1 verifier + 1 close + 1 extraction.
        Assert.Equal(5, await CountCallsAsync(harness.Db, step.StepId));
    }

    [Fact]
    public async Task PlayStep_RejectPolicy_JournalsFailedStepAndKeepsState()
    {
        var crossingViolation =
            "{\"violations\":[{\"agentId\":\"becky\",\"class\":\"Crossing\",\"kind\":\"mustIncludeMissing\","
            + "\"evidence\":\"the position did not render the planned crossing\"}]}";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk()],
            RenderText,
            crossingViolation);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-VER-001", result.FailureCode);
        await AssertStateUnchangedAsync(harness);

        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(SessionId));
        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Contains("DRAMA-VER-001", failed.FailureJson, StringComparison.Ordinal);
        Assert.Equal(2, await CountCallsAsync(harness.Db, failed.StepId));
    }

    [Fact]
    public async Task PlayStep_OperatorPosition_IsNeverRenderedByTheEngine()
    {
        const string operatorText = "He leans against the doorframe and says nothing at all.";

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [Confide()],
            RenderText,
            VerifierPass,
            CloseText,
            ExtractionEmpty);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = operatorText },
            null));

        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        using var renders = JsonDocument.Parse(step.RendersJson!);
        var records = renders.RootElement.GetProperty("renders");
        Assert.Equal(2, records.GetArrayLength());

        JsonElement? operatorRecord = null;
        foreach (var record in records.EnumerateArray())
        {
            if (string.Equals(record.GetProperty("agentId").GetString(), "ken", StringComparison.Ordinal))
            {
                operatorRecord = record;
            }
        }

        Assert.True(operatorRecord.HasValue, "the operator position must still be journaled as a render record.");
        Assert.Equal(operatorText, operatorRecord!.Value.GetProperty("public").GetString());
        Assert.Equal(0, operatorRecord.Value.GetProperty("callIds").GetArrayLength());

        var renderPrompts = 0;
        foreach (var request in harness.Completion.Requests)
        {
            if (request.System.Contains("You render exactly one character", StringComparison.Ordinal))
            {
                renderPrompts++;
            }
        }

        Assert.Equal(1, renderPrompts);
    }

    [Fact]
    public async Task PlayStep_ClosingStep_MarksTheSessionCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            CloseText,
            ExtractionEmpty);

        var result = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Equal(DramaStepKind.Closing, result.Kind);
        Assert.True(result.SessionCompleted);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Completed, session!.Status);
        Assert.Equal(1, session.HeadStepIndex);
        Assert.Contains(closing.Id, session.CompletionJson!, StringComparison.Ordinal);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Equal(DramaStepKind.Closing, step.Kind);
        Assert.Equal(step.ClockStart, step.ClockEnd);
    }

    [Fact]
    public async Task PlayToEnd_ClosingScheduled_StopsAtCompleted()
    {
        var closing = Closing();
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            closing.Id);

        await using var harness = await Harness.CreateAsync(
            maxRepairs: 0,
            [SmallTalk(), closing],
            completion,
            RenderText,
            VerifierPass,
            CloseText,
            ExtractionEmpty);

        var result = await harness.Orchestrator.PlayToEndAsync(SessionId, maxSteps: 5);

        Assert.True(result.Completed);
        Assert.False(result.LimitReached);
        Assert.Null(result.FailedStep);
        Assert.Single(result.Steps);
        Assert.True(result.Steps[0].SessionCompleted);
    }

    private static async Task AssertStateUnchangedAsync(Harness harness)
    {
        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(0, session!.HeadStepIndex);
        Assert.Equal(DramaSessionStatus.Ready, session.Status);
        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));

        var snapshot = await harness.Db.Journal.LoadLatestSnapshotAsync(SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(0, snapshot!.StepIndex);
        Assert.Equal(StateHasher.Compute(harness.Head), snapshot.StateHash);
    }

    private static async Task<int> CountCallsAsync(DramaTestDb db, string stepId)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaLlmCalls WHERE StepId = $stepId;";
        command.Parameters.AddWithValue("$stepId", stepId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static StoryletEntry SmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10");

    private static StoryletEntry Confide()
        => DramaFixtures.MakeStorylet(
            "party.confide",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("husband", order: 1)],
            tags: ["agenda:socialize"],
            interest: "10");

    private static StoryletEntry Closing()
        => DramaFixtures.MakeStorylet(
            "closing.the-party",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")],
            tags: ["content:closing"],
            interest: "10",
            closesBasins: ["arc.party:unnamed"],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    internal sealed class Harness : IAsyncDisposable
    {
        private Harness(
            DramaTestDb db,
            ScriptedCompletionClient completion,
            RecordingDebugSink sink,
            RecordingProjector projector,
            DramaStepOrchestrator orchestrator,
            DramaState head)
        {
            Db = db;
            Completion = completion;
            Sink = sink;
            Projector = projector;
            Orchestrator = orchestrator;
            Head = head;
        }

        internal DramaTestDb Db { get; }

        internal ScriptedCompletionClient Completion { get; }

        internal RecordingDebugSink Sink { get; }

        internal RecordingProjector Projector { get; }

        internal DramaStepOrchestrator Orchestrator { get; }

        internal DramaState Head { get; }

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            params string[] responses)
            => await CreateAsync(maxRepairs, storylets, null, responses);

        internal static async Task<Harness> CreateAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            params string[] responses)
            => await CreateCoreAsync(maxRepairs, storylets, completion, _ => new RecordingProjector(), responses);

        /// <summary>
        /// T-S2-41: the projection seam under test. The caller supplies a factory because the harness owns the temp
        /// database the real <c>CompatibilityProjector</c> must read and write.
        /// </summary>
        internal static async Task<Harness> CreateWithProjectorAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            params string[] responses)
            => await CreateCoreAsync(maxRepairs, storylets, null, projectorFactory, responses);

        private static async Task<Harness> CreateCoreAsync(
            int maxRepairs,
            IReadOnlyList<StoryletEntry> storylets,
            Completion? completion,
            Func<DramaTestDb, IDramaStepProjector> projectorFactory,
            params string[] responses)
        {
            var db = await DramaTestDb.CreateAsync();
            var completionClient = new ScriptedCompletionClient(responses);
            var sink = new RecordingDebugSink();
            var recordingProjector = new RecordingProjector();
            var projector = projectorFactory(db);
            var model = new FixedModelResolver(AppFunction.DramaRender);

            var render = new DramaRenderClient(completionClient, model);
            var verifier = new DramaVerifierClient(completionClient, new FixedModelResolver(AppFunction.DramaVerifier));
            var close = new DramaCloseClient(completionClient, new FixedModelResolver(AppFunction.DramaNarrativeClose));
            var extraction = new DramaExtractionClient(completionClient, new FixedModelResolver(AppFunction.DramaExtraction));
            var repairLoop = new RepairLoop(render, verifier, sink);
            var catalog = BuildCatalog(maxRepairs, storylets);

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

            var orchestrator = new DramaStepOrchestrator(
                db.Sessions,
                db.Journal,
                new DramaReplayer(db.Journal),
                new DramaStepCatalogBuilder(catalog),
                close,
                extraction,
                repairLoop,
                projector,
                sink);

            return new Harness(db, completionClient, sink, recordingProjector, orchestrator, head);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static IReadOnlyList<AgentRuntime> DefaultAgents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other-man", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator, characterDefinitionId: "char.ken"),
        ];

    private static InMemoryDramaCatalogStore BuildCatalog(int maxRepairs, IReadOnlyList<StoryletEntry> storylets)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(CatalogKinds.EngineSettings, "engine", "Global", BuildEngineSettings());
        catalog.AddPayload(CatalogKinds.VerifierPolicy, "verifier.default", "Global", BuildVerifierPolicy(maxRepairs));
        catalog.AddPayload(CatalogKinds.TimeframeProfile, "timeframe.the-party", "Global", DramaFixtures.Timeframe());
        catalog.AddPayload(CatalogKinds.WritingStyle, "style.sultry", "Global", BuildWritingStyle());
        catalog.AddPayload(CatalogKinds.TempoBounds, "tempo.steady", "Global", new TempoBounds(TempoMode.Scene, new WordRange(1, 500)));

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

        catalog.AddPayload(CatalogKinds.ScenarioSetup, ScenarioId, "Scenario:" + ScenarioId, BuildScenarioSetup(storylets[0].Id));

        foreach (var entry in storylets)
        {
            catalog.AddPayload(CatalogKinds.Storylet, entry.Id, "Global", entry.Payload);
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
            ChannelFormat: new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat("public", "covert", "private"),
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

    private static ScenarioSetup BuildScenarioSetup(string openingStoryletId)
        => new(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast:
            [
                new CastMember("becky", "becky", "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "dean", "char.dean", "other-man", CastControl.Engine, true, []),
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
            BoundaryRuleIds: [],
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

    internal sealed class RecordingDebugSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }

    internal sealed class RecordingProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected("turn-" + request.StepIndex));
    }
}

/// <summary>
/// The small in-memory catalog fixture: it holds one active version per <c>(kind, scope, entryId)</c> and implements the
/// scope query the step catalog builder reads. Only the query surface is implemented; the editor/seeder methods are not
/// part of the orchestrator's contract.
/// </summary>
internal sealed class InMemoryDramaCatalogStore : IDramaCatalogStore
{
    private readonly List<DramaCatalogEntry> _entries = [];

    public void AddPayload<T>(string kind, string entryId, string scope, T payload)
        => AddPayloadJson(kind, entryId, scope, JsonSerializer.Serialize(payload, DramaJson.Options));

    public void AddPayloadJson(string kind, string entryId, string scope, string payloadJson)
    {
        _entries.Add(new DramaCatalogEntry(
            kind,
            entryId,
            1,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-pack",
            entryId,
            "test entry",
            "{\"source\":[\"test\"]}",
            payloadJson,
            "hash-" + entryId,
            DateTime.UtcNow,
            "test"));
    }

    public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var current = Current(kind, entryId, null);
        return Task.FromResult(current);
    }

    public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        var history = new List<DramaCatalogEntry>();
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                history.Add(entry);
            }
        }

        history.Sort((left, right) => left.Version.CompareTo(right.Version));
        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(history);
    }

    public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not edit the catalog.");

    public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not retire catalog entries.");

    public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = new List<DramaCatalogEntry>();
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                ids.Add(entry.EntryId);
            }
        }

        foreach (var id in ids)
        {
            var current = Current(kind, id, scope);
            if (current is null)
            {
                continue;
            }

            if (status is not null && current.Status != status)
            {
                continue;
            }

            result.Add(current);
        }

        return Task.FromResult<IReadOnlyList<DramaCatalogEntry>>(result);
    }

    public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The orchestrator tests do not seed the catalog.");

    private DramaCatalogEntry? Current(string kind, string entryId, string? scope)
    {
        DramaCatalogEntry? current = null;
        foreach (var entry in _entries)
        {
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            if (scope is not null && !string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (current is null || entry.Version > current.Version)
            {
                current = entry;
            }
        }

        return current;
    }
}
