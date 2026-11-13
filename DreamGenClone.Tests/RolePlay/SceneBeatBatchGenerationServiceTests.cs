using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay;

public sealed class SceneBeatBatchGenerationServiceTests
{
    [Fact]
    public async Task Start_CreatesEveryStageForEveryCompletedTurn_InTurnOrder()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-2", 1), Turn("turn-1", 0, RolePlayTurnStatus.Started), Turn("turn-0", 0)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1), Beat("b2", 2)];

        var progress = await fixture.RunToCompletionAsync("session-1");

        Assert.Equal(["turn-0", "turn-2"], fixture.Beats.Enqueued.Select(request => request.TurnId));
        Assert.Equal(4, fixture.Items.Enqueued.Count);
        Assert.Equal(4, fixture.Moments.Enqueued.Count);
        Assert.Equal(SceneBeatBatchRunState.Completed, progress.State);
        Assert.Equal((2, 2), (progress.Beats.Processed, progress.Beats.Total));
        Assert.Equal((4, 4), (progress.Items.Processed, progress.Items.Total));
        Assert.Equal((4, 4), (progress.Moments.Processed, progress.Moments.Total));
        Assert.All(progress.Beats.Items, item => Assert.Equal(SceneBeatBatchItemStatus.Created, item.Status));

        // The phases run strictly one after another: every beat enqueue precedes every item enqueue,
        // and every item enqueue precedes every moment enqueue.
        var order = fixture.CallLog;
        Assert.True(order.LastIndexOf("beats") < order.IndexOf("items"), "beats must finish before items start");
        Assert.True(order.LastIndexOf("items") < order.IndexOf("moments"), "items must finish before moments start");
    }

    [Fact]
    public async Task Start_NeverRecreatesExistingRecords_AndFlowsThemForward()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0), Turn("turn-2", 1)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        fixture.Beats.SeedCurrent(new SceneBeatCatalogue
        {
            Id = "cat-existing",
            SessionId = "session-1",
            TurnId = "turn-1",
            Status = SceneBeatCatalogueStatus.Complete,
            Entries = [Beat("b1", 1)]
        });

        var progress = await fixture.RunToCompletionAsync("session-1");

        var enqueuedTurns = fixture.Beats.Enqueued.Select(request => request.TurnId).ToList();
        Assert.DoesNotContain("turn-1", enqueuedTurns);
        Assert.Equal(["turn-2"], enqueuedTurns);
        var existingOutcome = Assert.Single(progress.Beats.Items, item => item.Label == "Turn 1");
        Assert.Equal(SceneBeatBatchItemStatus.AlreadyExists, existingOutcome.Status);
        // The existing catalogue's beats still flow into the items phase.
        Assert.Contains(fixture.Items.Enqueued, request => request.CatalogueId == "cat-existing" && request.BeatId == "b1");
        Assert.Equal(SceneBeatBatchRunState.Completed, progress.State);
    }

    [Fact]
    public async Task Start_ContinuesToTheNextItem_WhenOneItemFails()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0), Turn("turn-2", 1), Turn("turn-3", 2)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        fixture.Beats.FailTurn("turn-2", new InvalidOperationException("analyzer configuration missing"));

        var progress = await fixture.RunToCompletionAsync("session-1");

        Assert.Equal(["turn-1", "turn-2", "turn-3"], fixture.Beats.Enqueued.Select(request => request.TurnId));
        var failed = Assert.Single(progress.Beats.Items, item => item.Status == SceneBeatBatchItemStatus.Failed);
        Assert.Equal("Turn 2", failed.Label);
        Assert.Contains("analyzer configuration missing", failed.Error, StringComparison.Ordinal);
        Assert.Equal(2, progress.Beats.Items.Count(item => item.Status == SceneBeatBatchItemStatus.Created));
        // The failed turn produced no items; the other two turns' beats did.
        Assert.Equal(2, fixture.Items.Enqueued.Count);
        Assert.Equal(SceneBeatBatchRunState.Completed, progress.State);
    }

    [Fact]
    public async Task Start_FailedCatalogue_ProducesNoItemsForItsBeats()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0), Turn("turn-2", 1)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        fixture.Beats.EnqueueStatusOverride["turn-1"] = SceneBeatCatalogueStatus.Failed;

        var progress = await fixture.RunToCompletionAsync("session-1");

        var failed = Assert.Single(progress.Beats.Items, item => item.Status == SceneBeatBatchItemStatus.Failed);
        Assert.Equal("Turn 1", failed.Label);
        Assert.Single(fixture.Items.Enqueued, request => request.CatalogueId != "cat-turn-1");
        Assert.DoesNotContain(fixture.Items.Enqueued, request => request.CatalogueId == "cat-turn-1");
        Assert.Equal(SceneBeatBatchRunState.Completed, progress.State);
    }

    [Fact]
    public async Task Start_NeverRecreatesAnExistingFailedRecord()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        fixture.Beats.SeedCurrent(new SceneBeatCatalogue
        {
            Id = "cat-failed",
            SessionId = "session-1",
            TurnId = "turn-1",
            Status = SceneBeatCatalogueStatus.Failed,
            ErrorCode = "scene_beat_validation",
            ErrorMessage = "the model returned no beats"
        });

        var progress = await fixture.RunToCompletionAsync("session-1");

        Assert.Empty(fixture.Beats.Enqueued);
        var outcome = Assert.Single(progress.Beats.Items);
        Assert.Equal(SceneBeatBatchItemStatus.Failed, outcome.Status);
        Assert.Contains("scene_beat_validation", outcome.Error, StringComparison.Ordinal);
        Assert.Empty(fixture.Items.Enqueued);
    }

    [Fact]
    public async Task Start_WaitsForAnInFlightRecordToReachTerminalStatus()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        fixture.Beats.CompleteOnGet = true;

        var progress = await fixture.RunToCompletionAsync("session-1");

        var outcome = Assert.Single(progress.Beats.Items);
        Assert.Equal(SceneBeatBatchItemStatus.Created, outcome.Status);
        Assert.Single(fixture.Items.Enqueued, request => request.CatalogueId == "cat-turn-1");
    }

    [Fact]
    public async Task Start_WhileARunIsAlreadyRunning_Throws()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        var gate = fixture.Beats.GateEnqueue("turn-1");

        fixture.Service.Start("session-1");
        try
        {
            await fixture.WaitUntilRunningAsync("session-1");
            var exception = Assert.Throws<InvalidOperationException>(() => fixture.Service.Start("session-1"));
            Assert.Contains("already running", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            gate.SetResult();
            await fixture.WaitUntilFinishedAsync("session-1");
        }
    }

    [Fact]
    public async Task Stop_StopsTheRun_AfterTheItemInFlight()
    {
        var fixture = new Fixture();
        fixture.State.Turns = [Turn("turn-1", 0), Turn("turn-2", 1)];
        fixture.Beats.CatalogueEntries = [Beat("b1", 1)];
        var gate = fixture.Beats.GateEnqueue("turn-1");

        fixture.Service.Start("session-1");
        try
        {
            await fixture.WaitUntilRunningAsync("session-1");
            Assert.True(fixture.Service.Stop("session-1"));
        }
        finally
        {
            gate.SetResult();
        }

        var progress = await fixture.WaitUntilFinishedAsync("session-1");
        Assert.Equal(SceneBeatBatchRunState.Stopped, progress.State);
        Assert.Empty(fixture.Items.Enqueued);
        Assert.Empty(fixture.Moments.Enqueued);
        Assert.False(fixture.Service.Stop("session-1"));
    }

    [Fact]
    public void GetProgress_ReturnsNull_ForASessionWithNoRun()
    {
        var fixture = new Fixture();
        Assert.Null(fixture.Service.GetProgress("no-such-session"));
    }

    private static RolePlayTurn Turn(string turnId, int turnIndex, RolePlayTurnStatus status = RolePlayTurnStatus.Completed)
        => new()
        {
            TurnId = turnId,
            SessionId = "session-1",
            TurnIndex = turnIndex,
            TurnKind = "UserSubmission",
            TriggerSource = "test",
            Status = status
        };

    private static SceneBeatCatalogueEntry Beat(string beatId, int order)
        => new()
        {
            CatalogueId = "catalogue",
            BeatId = beatId,
            Order = order,
            Label = $"Beat {order}"
        };

    private sealed class Fixture
    {
        public FakeStateRepository State { get; } = new();
        public FakeBeatPipeline Beats { get; } = new();
        public FakeBeatProduction Items { get; } = new();
        public FakeMomentDiscovery Moments { get; } = new();

        /// <summary>One shared log every fake appends its stage name to, so phase ordering is assertable.</summary>
        public List<string> CallLog { get; } = [];

        public SceneBeatBatchGenerationService Service { get; }

        public Fixture()
        {
            Beats.CallLog = CallLog;
            Items.CallLog = CallLog;
            Moments.CallLog = CallLog;
            var services = new ServiceCollection();
            services.AddSingleton<IRolePlayStateRepository>(State);
            services.AddSingleton<ISceneBeatPipelineService>(Beats);
            services.AddSingleton<ISceneBeatProductionPipelineService>(Items);
            services.AddSingleton<ISceneMomentDiscoveryPipelineService>(Moments);
            var provider = services.BuildServiceProvider();
            var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
            Service = new SceneBeatBatchGenerationService(
                scopeFactory,
                TimeProvider.System,
                NullLogger<SceneBeatBatchGenerationService>.Instance);
        }

        public async Task<SceneBeatBatchProgressSnapshot> RunToCompletionAsync(string sessionId)
        {
            Service.Start(sessionId);
            return await WaitUntilFinishedAsync(sessionId);
        }

        public async Task<SceneBeatBatchProgressSnapshot> WaitUntilFinishedAsync(string sessionId)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < deadline)
            {
                var progress = Service.GetProgress(sessionId);
                if (progress is not null && !progress.IsRunning)
                {
                    return progress;
                }
                await Task.Delay(25);
            }
            throw new TimeoutException("The beat batch did not finish in time.");
        }

        public async Task WaitUntilRunningAsync(string sessionId)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline)
            {
                var progress = Service.GetProgress(sessionId);
                if (progress is { IsRunning: true } && progress.Beats.CurrentLabel is not null)
                {
                    return;
                }
                await Task.Delay(25);
            }
            throw new TimeoutException("The beat batch did not start in time.");
        }
    }

    private sealed class FakeStateRepository : IRolePlayStateRepository
    {
        public IReadOnlyList<RolePlayTurn> Turns { get; set; } = [];

        public Task<IReadOnlyList<RolePlayTurn>> LoadTurnsAsync(string sessionId, int take = 100, CancellationToken cancellationToken = default)
            => Task.FromResult(Turns);

        public Task<RolePlayTurn> StartTurnAsync(string sessionId, string turnKind, string triggerSource, string? initiatedByActorName, string? inputInteractionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task CompleteTurnAsync(string sessionId, string turnId, IReadOnlyList<string> outputInteractionIds, bool succeeded, string? failureReason = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveAdaptiveStateAsync(AdaptiveScenarioState state, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveAdaptiveStateSemanticFieldsAsync(AdaptiveScenarioState state, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveAdaptiveStateLocationFieldsAsync(AdaptiveScenarioState state, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<AdaptiveScenarioState?> LoadAdaptiveStateAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveCandidateEvaluationsAsync(IReadOnlyList<ScenarioCandidateEvaluation> evaluations, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<ScenarioCandidateEvaluation>> LoadCandidateEvaluationsAsync(string sessionId, int take = 50, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveTransitionEventAsync(NarrativePhaseTransitionEvent transitionEvent, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<NarrativePhaseTransitionEvent>> LoadTransitionEventsAsync(string sessionId, int take = 50, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveCompletionMetadataAsync(ScenarioCompletionMetadata metadata, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveDecisionPointAsync(DecisionPoint decisionPoint, IReadOnlyList<DecisionOption> options, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionPoint>> LoadDecisionPointsAsync(string sessionId, int take = 50, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionOption>> LoadDecisionOptionsAsync(string decisionPointId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveConceptInjectionAsync(string sessionId, ConceptInjectionResult result, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveFormulaVersionReferenceAsync(string sessionId, FormulaConfigVersion version, int cycleIndex, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveUnsupportedSessionErrorAsync(UnsupportedSessionError error, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<UnsupportedSessionError>> LoadUnsupportedSessionErrorsAsync(string sessionId, int take = 20, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveThemeMachineDiagnosticEventsAsync(IReadOnlyList<ThemeMachineDiagnosticEvent> events, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<ThemeMachineDiagnosticEvent>> LoadThemeMachineDiagnosticEventsAsync(string sessionId, int take = 100, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task SaveEncounterSummaryAsync(EncounterSummaryRecord record, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task UpdateEncounterSummaryLlmAsync(string summaryId, string llmSummary, DateTime llmEnhancedUtc, string? enrichmentPrompt = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyList<EncounterSummaryRecord>> LoadEncounterSummariesForSessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    /// <summary>Fakes the catalogue stage. Enqueued catalogues complete immediately unless configured otherwise.</summary>
    private sealed class FakeBeatPipeline : ISceneBeatPipelineService
    {
        private readonly Dictionary<string, SceneBeatCatalogue> _current = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TaskCompletionSource> _gates = new(StringComparer.OrdinalIgnoreCase);

        public List<GenerateSceneBeatCatalogueRequest> Enqueued { get; } = [];
        public List<SceneBeatCatalogueEntry> CatalogueEntries { get; set; } = [];
        public Dictionary<string, SceneBeatCatalogueStatus> EnqueueStatusOverride { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Exception> EnqueueFailures { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool CompleteOnGet { get; set; }
        public List<string> CallLog { get; set; } = [];

        public TaskCompletionSource GateEnqueue(string turnId)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _gates[turnId] = gate;
            return gate;
        }

        public void SeedCurrent(SceneBeatCatalogue catalogue) => _current[catalogue.TurnId] = catalogue;

        public void FailTurn(string turnId, Exception exception) => EnqueueFailures[turnId] = exception;

        public async Task<SceneBeatCatalogue> EnqueueCatalogueAsync(GenerateSceneBeatCatalogueRequest request, CancellationToken cancellationToken = default)
        {
            CallLog.Add("beats");
            Enqueued.Add(request);
            if (_gates.TryGetValue(request.TurnId, out var gate))
            {
                await gate.Task.WaitAsync(cancellationToken);
            }
            if (EnqueueFailures.TryGetValue(request.TurnId, out var failure))
            {
                throw failure;
            }
            var catalogue = new SceneBeatCatalogue
            {
                Id = $"cat-{request.TurnId}",
                SessionId = request.SessionId,
                TurnId = request.TurnId,
                Status = EnqueueStatusOverride.GetValueOrDefault(request.TurnId, SceneBeatCatalogueStatus.Complete),
                Entries = CatalogueEntries.Select(entry => new SceneBeatCatalogueEntry
                {
                    CatalogueId = $"cat-{request.TurnId}",
                    BeatId = entry.BeatId,
                    Order = entry.Order,
                    Label = entry.Label
                }).ToList()
            };
            _current[request.TurnId] = catalogue;
            return catalogue;
        }

        public Task<SceneBeatCatalogue?> GetCurrentCatalogueAsync(string sessionId, string turnId, CancellationToken cancellationToken = default)
            => Task.FromResult(_current.TryGetValue(turnId, out var catalogue) ? catalogue : null);

        public Task<SceneBeatCatalogue?> GetAsync(string catalogueId, CancellationToken cancellationToken = default)
        {
            var catalogue = _current.Values.FirstOrDefault(item => string.Equals(item.Id, catalogueId, StringComparison.Ordinal));
            if (catalogue is not null && CompleteOnGet && catalogue.Status != SceneBeatCatalogueStatus.Complete)
            {
                catalogue.Status = SceneBeatCatalogueStatus.Complete;
            }
            return Task.FromResult(catalogue);
        }

        public Task<SceneBeatCatalogue> ReplaceCatalogueAsync(GenerateSceneBeatCatalogueRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task CancelCatalogueAsync(string catalogueId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    /// <summary>Fakes the item (Beat Production plan) stage. Enqueued plans complete immediately.</summary>
    private sealed class FakeBeatProduction : ISceneBeatProductionPipelineService
    {
        private readonly Dictionary<string, SceneBeatProductionPlan> _current = new(StringComparer.OrdinalIgnoreCase);

        public List<GenerateSceneBeatProductionPlanRequest> Enqueued { get; } = [];
        public List<string> CallLog { get; set; } = [];

        public Task<SceneBeatProductionPlan> EnqueueAsync(GenerateSceneBeatProductionPlanRequest request, CancellationToken cancellationToken = default)
        {
            CallLog.Add("items");
            Enqueued.Add(request);
            var plan = new SceneBeatProductionPlan
            {
                Id = $"plan-{request.CatalogueId}-{request.BeatId}",
                CatalogueId = request.CatalogueId,
                BeatId = request.BeatId,
                Status = SceneBeatCatalogueStatus.Complete
            };
            _current[$"{request.CatalogueId}|{request.BeatId}"] = plan;
            return Task.FromResult(plan);
        }

        public Task<SceneBeatProductionPlan?> GetCurrentAsync(string catalogueId, string beatId, CancellationToken cancellationToken = default)
            => Task.FromResult(_current.TryGetValue($"{catalogueId}|{beatId}", out var plan) ? plan : null);

        public Task<SceneBeatProductionPlan?> GetAsync(string planId, CancellationToken cancellationToken = default)
            => Task.FromResult(_current.Values.FirstOrDefault(plan => string.Equals(plan.Id, planId, StringComparison.Ordinal)));

        public Task<SceneBeatProductionPlan> ReplaceAsync(GenerateSceneBeatProductionPlanRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<SceneBeatProductionStatus?> GetCurrentStatusAsync(string catalogueId, string beatId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task CancelAsync(string planId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    /// <summary>Fakes the moment stage. Enqueued moment sets complete immediately.</summary>
    private sealed class FakeMomentDiscovery : ISceneMomentDiscoveryPipelineService
    {
        private readonly Dictionary<string, SceneMomentSet> _current = new(StringComparer.OrdinalIgnoreCase);

        public List<GenerateSceneMomentsRequest> Enqueued { get; } = [];
        public List<string> CallLog { get; set; } = [];

        public Task<SceneMomentSet> EnqueueAsync(GenerateSceneMomentsRequest request, CancellationToken cancellationToken = default)
        {
            CallLog.Add("moments");
            Enqueued.Add(request);
            var momentSet = new SceneMomentSet
            {
                Id = $"moments-{request.BeatProductionPlanId}",
                BeatProductionPlanId = request.BeatProductionPlanId,
                Status = SceneBeatCatalogueStatus.Complete
            };
            _current[request.BeatProductionPlanId] = momentSet;
            return Task.FromResult(momentSet);
        }

        public Task<SceneMomentSet?> GetCurrentAsync(string beatProductionPlanId, CancellationToken cancellationToken = default)
            => Task.FromResult(_current.TryGetValue(beatProductionPlanId, out var momentSet) ? momentSet : null);

        public Task<SceneMomentSet?> GetAsync(string momentSetId, CancellationToken cancellationToken = default)
            => Task.FromResult(_current.Values.FirstOrDefault(set => string.Equals(set.Id, momentSetId, StringComparison.Ordinal)));

        public Task<SceneMomentSet> ReplaceAsync(GenerateSceneMomentsRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task CancelAsync(string momentSetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
