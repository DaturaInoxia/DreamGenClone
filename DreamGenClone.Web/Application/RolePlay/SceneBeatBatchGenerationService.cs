using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Session-wide beat pipeline batch driver. One background task per session walks its phases strictly
/// one item at a time — Beat Catalogues for every completed turn, then a Beat Production plan (item) for
/// every beat of every complete catalogue, then a Moment Set for every complete plan, and — only when
/// the operator selected moment enrichment at start — a Moment Enrichment for every moment of every
/// complete set. Each item is created only when it does not exist yet (existing records are never
/// replaced or retried); the driver waits for the item's terminal status before advancing, and a failed
/// item is recorded and the loop continues with the next one. The run is independent of the Blazor
/// circuit that started it.
/// </summary>
public sealed class SceneBeatBatchGenerationService : ISceneBeatBatchGenerationService
{
    private static readonly TimeSpan WaitPollInterval = TimeSpan.FromSeconds(2);

    /// <summary>The turn repository's own maximum page size (clamped internally to 500).</summary>
    private const int MaximumTurns = 500;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SceneBeatBatchGenerationService> _logger;
    private readonly object _lock = new();
    private readonly Dictionary<string, BatchRun> _runs = new(StringComparer.OrdinalIgnoreCase);

    public SceneBeatBatchGenerationService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<SceneBeatBatchGenerationService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public void Start(string sessionId, bool includeMomentEnrichment)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new InvalidOperationException("Session id is required to start the beat batch.");

        lock (_lock)
        {
            if (_runs.TryGetValue(sessionId, out var existing) && existing.Progress.State == SceneBeatBatchRunState.Running)
                throw new InvalidOperationException("A beat batch is already running for this session.");

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var run = new BatchRun
            {
                Progress = new BatchProgress(sessionId, now, includeMomentEnrichment),
                Cancellation = new CancellationTokenSource()
            };
            _runs[sessionId] = run;
            _ = Task.Run(() => RunAsync(run, run.Cancellation.Token));
        }
    }

    public bool Stop(string sessionId)
    {
        lock (_lock)
        {
            if (!_runs.TryGetValue(sessionId, out var run) || run.Progress.State != SceneBeatBatchRunState.Running)
                return false;
            run.Cancellation.Cancel();
            return true;
        }
    }

    public SceneBeatBatchProgressSnapshot? GetProgress(string sessionId)
    {
        lock (_lock)
        {
            return _runs.TryGetValue(sessionId, out var run) ? run.Progress.Snapshot() : null;
        }
    }

    private async Task RunAsync(BatchRun run, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var stateRepository = scope.ServiceProvider.GetRequiredService<IRolePlayStateRepository>();
            var beatPipeline = scope.ServiceProvider.GetRequiredService<ISceneBeatPipelineService>();
            var beatProduction = scope.ServiceProvider.GetRequiredService<ISceneBeatProductionPipelineService>();
            var momentDiscovery = scope.ServiceProvider.GetRequiredService<ISceneMomentDiscoveryPipelineService>();
            var momentEnrichment = scope.ServiceProvider.GetRequiredService<ISceneMomentEnrichmentPipelineService>();

            var sessionId = run.Progress.SessionId;
            var turns = (await stateRepository.LoadTurnsAsync(sessionId, MaximumTurns, cancellationToken))
                .Where(turn => turn.Status == RolePlayTurnStatus.Completed)
                .OrderBy(turn => turn.TurnIndex)
                .ToList();
            var turnLabels = turns.ToDictionary(turn => turn.TurnId, turn => TurnLabel(turn), StringComparer.OrdinalIgnoreCase);

            var catalogues = await GenerateBeatsAsync(run, sessionId, turns, beatPipeline, cancellationToken);
            var plans = await GenerateItemsAsync(run, turnLabels, catalogues, beatProduction, cancellationToken);
            var momentSets = await GenerateMomentsAsync(run, plans, momentDiscovery, cancellationToken);
            if (run.Progress.IncludesEnrichments)
            {
                await GenerateEnrichmentsAsync(run, momentSets, momentEnrichment, cancellationToken);
            }

            run.Progress.Finish(SceneBeatBatchRunState.Completed, null, _timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (OperationCanceledException)
        {
            run.Progress.Finish(SceneBeatBatchRunState.Stopped, null, _timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Beat batch failed: SessionId={SessionId}", run.Progress.SessionId);
            run.Progress.Finish(SceneBeatBatchRunState.Failed, ex.Message, _timeProvider.GetUtcNow().UtcDateTime);
        }
    }

    /// <summary>Phase 1 — one Beat Catalogue per completed turn, in turn order.</summary>
    private async Task<List<SceneBeatCatalogue>> GenerateBeatsAsync(
        BatchRun run,
        string sessionId,
        IReadOnlyList<RolePlayTurn> turns,
        ISceneBeatPipelineService beatPipeline,
        CancellationToken cancellationToken)
    {
        run.Progress.BeginPhase(SceneBeatBatchPhase.Beats, turns.Count);
        var catalogues = new List<SceneBeatCatalogue>();
        foreach (var turn in turns)
        {
            var label = TurnLabel(turn);
            run.Progress.StartItem(label);
            try
            {
                var existing = await beatPipeline.GetCurrentCatalogueAsync(sessionId, turn.TurnId, cancellationToken);
                SceneBeatCatalogue catalogue;
                if (existing is not null)
                {
                    catalogue = existing;
                }
                else
                {
                    catalogue = await beatPipeline.EnqueueCatalogueAsync(new(sessionId, turn.TurnId), cancellationToken);
                }
                catalogue = await WaitForTerminalAsync(
                    catalogue,
                    View,
                    async (id, token) => await beatPipeline.GetAsync(id, token),
                    cancellationToken);
                if (catalogue.Status == SceneBeatCatalogueStatus.Complete)
                {
                    catalogues.Add(catalogue);
                }
                run.Progress.FinishItem(Outcome(label, View(catalogue), typeof(SceneBeatCatalogue).Name, existed: existing is not null));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Beat batch: Beat Catalogue failed for turn {TurnId}: SessionId={SessionId}", turn.TurnId, sessionId);
                run.Progress.FinishItem(new SceneBeatBatchItemSnapshot(label, SceneBeatBatchItemStatus.Failed, ex.Message));
            }
        }

        return catalogues;
    }

    /// <summary>Phase 2 — one Beat Production plan (item) per beat of every complete catalogue.</summary>
    private async Task<List<PlannedItem>> GenerateItemsAsync(
        BatchRun run,
        IReadOnlyDictionary<string, string> turnLabels,
        IReadOnlyList<SceneBeatCatalogue> catalogues,
        ISceneBeatProductionPipelineService beatProduction,
        CancellationToken cancellationToken)
    {
        run.Progress.BeginPhase(SceneBeatBatchPhase.Items, catalogues.Sum(catalogue => catalogue.Entries.Count));
        var plans = new List<PlannedItem>();
        foreach (var catalogue in catalogues)
        {
            var turnLabel = turnLabels.TryGetValue(catalogue.TurnId, out var label) ? label : $"Turn '{catalogue.TurnId}'";
            foreach (var beat in catalogue.Entries.OrderBy(entry => entry.Order))
            {
                var itemLabel = $"{turnLabel} · Beat {beat.Order}. {beat.Label}";
                run.Progress.StartItem(itemLabel);
                try
                {
                    var existing = await beatProduction.GetCurrentAsync(catalogue.Id, beat.BeatId, cancellationToken);
                    SceneBeatProductionPlan plan;
                    if (existing is not null)
                    {
                        plan = existing;
                    }
                    else
                    {
                        plan = await beatProduction.EnqueueAsync(new(catalogue.Id, beat.BeatId), cancellationToken);
                    }
                    plan = await WaitForTerminalAsync(
                        plan,
                        View,
                        async (id, token) => await beatProduction.GetAsync(id, token),
                        cancellationToken);
                    if (plan.Status == SceneBeatCatalogueStatus.Complete)
                    {
                        plans.Add(new PlannedItem(plan, itemLabel));
                    }
                    run.Progress.FinishItem(Outcome(itemLabel, View(plan), typeof(SceneBeatProductionPlan).Name, existed: existing is not null));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(
                        ex,
                        "Beat batch: Beat Production failed for beat {BeatId} of catalogue {CatalogueId}",
                        beat.BeatId, catalogue.Id);
                    run.Progress.FinishItem(new SceneBeatBatchItemSnapshot(itemLabel, SceneBeatBatchItemStatus.Failed, ex.Message));
                }
            }
        }

        return plans;
    }

    /// <summary>Phase 3 — one Moment Set per complete Beat Production plan. Returns the complete sets for phase 4.</summary>
    private async Task<List<SceneMomentSet>> GenerateMomentsAsync(
        BatchRun run,
        IReadOnlyList<PlannedItem> plans,
        ISceneMomentDiscoveryPipelineService momentDiscovery,
        CancellationToken cancellationToken)
    {
        run.Progress.BeginPhase(SceneBeatBatchPhase.Moments, plans.Count);
        var momentSets = new List<SceneMomentSet>();
        foreach (var planned in plans)
        {
            run.Progress.StartItem(planned.Label);
            try
            {
                var existing = await momentDiscovery.GetCurrentAsync(planned.Plan.Id, cancellationToken);
                SceneMomentSet momentSet;
                if (existing is not null)
                {
                    momentSet = existing;
                }
                else
                {
                    momentSet = await momentDiscovery.EnqueueAsync(new(planned.Plan.Id), cancellationToken);
                }
                momentSet = await WaitForTerminalAsync(
                    momentSet,
                    View,
                    async (id, token) => await momentDiscovery.GetAsync(id, token),
                    cancellationToken);
                if (momentSet.Status == SceneBeatCatalogueStatus.Complete)
                {
                    momentSets.Add(momentSet);
                }
                run.Progress.FinishItem(Outcome(planned.Label, View(momentSet), typeof(SceneMomentSet).Name, existed: existing is not null));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Beat batch: Moment discovery failed for plan {PlanId}", planned.Plan.Id);
                run.Progress.FinishItem(new SceneBeatBatchItemSnapshot(planned.Label, SceneBeatBatchItemStatus.Failed, ex.Message));
            }
        }

        return momentSets;
    }

    /// <summary>Phase 4 — one Moment Enrichment per moment of every complete Moment Set, in moment order.</summary>
    private async Task GenerateEnrichmentsAsync(
        BatchRun run,
        IReadOnlyList<SceneMomentSet> momentSets,
        ISceneMomentEnrichmentPipelineService momentEnrichment,
        CancellationToken cancellationToken)
    {
        run.Progress.BeginPhase(SceneBeatBatchPhase.Enrichments, momentSets.Sum(set => set.Moments.Count));
        foreach (var momentSet in momentSets)
        {
            foreach (var moment in momentSet.Moments.OrderBy(moment => moment.Order))
            {
                var label = $"{momentSet.BeatId} · Moment {moment.Order}. {moment.Label}";
                run.Progress.StartItem(label);
                try
                {
                    var existing = await momentEnrichment.GetCurrentAsync(momentSet.Id, moment.MomentId, cancellationToken);
                    SceneMomentEnrichment enrichment;
                    if (existing is not null)
                    {
                        enrichment = existing;
                    }
                    else
                    {
                        enrichment = await momentEnrichment.EnqueueAsync(new(momentSet.Id, moment.MomentId), cancellationToken);
                    }
                    enrichment = await WaitForTerminalAsync(
                        enrichment,
                        View,
                        async (id, token) => await momentEnrichment.GetAsync(id, token),
                        cancellationToken);
                    run.Progress.FinishItem(Outcome(label, View(enrichment), typeof(SceneMomentEnrichment).Name, existed: existing is not null));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(
                        ex,
                        "Beat batch: Moment enrichment failed for moment {MomentId} of set {MomentSetId}",
                        moment.MomentId, momentSet.Id);
                    run.Progress.FinishItem(new SceneBeatBatchItemSnapshot(label, SceneBeatBatchItemStatus.Failed, ex.Message));
                }
            }
        }
    }

    private sealed record PipelineRecordView(
        string Id,
        SceneBeatCatalogueStatus Status,
        string? ErrorCode,
        string? ErrorMessage);

    private static PipelineRecordView View(SceneBeatCatalogue record) => new(record.Id, record.Status, record.ErrorCode, record.ErrorMessage);

    private static PipelineRecordView View(SceneBeatProductionPlan record) => new(record.Id, record.Status, record.ErrorCode, record.ErrorMessage);

    private static PipelineRecordView View(SceneMomentSet record) => new(record.Id, record.Status, record.ErrorCode, record.ErrorMessage);

    private static PipelineRecordView View(SceneMomentEnrichment record) => new(record.Id, record.Status, record.ErrorCode, record.ErrorMessage);

    private async Task<T> WaitForTerminalAsync<T>(
        T record,
        Func<T, PipelineRecordView> viewOf,
        Func<string, CancellationToken, Task<T?>> get,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var view = viewOf(record);
            if (view.Status is SceneBeatCatalogueStatus.Complete
                or SceneBeatCatalogueStatus.Failed
                or SceneBeatCatalogueStatus.Cancelled
                or SceneBeatCatalogueStatus.Superseded)
            {
                return record;
            }

            await Task.Delay(WaitPollInterval, _timeProvider, cancellationToken);
            record = await get(view.Id, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"{typeof(T).Name} '{view.Id}' disappeared while the beat batch was waiting for it.");
        }
    }

    private static SceneBeatBatchItemSnapshot Outcome(string label, PipelineRecordView view, string recordKind, bool existed)
        => view.Status switch
        {
            SceneBeatCatalogueStatus.Complete => new SceneBeatBatchItemSnapshot(
                label,
                existed ? SceneBeatBatchItemStatus.AlreadyExists : SceneBeatBatchItemStatus.Created,
                null),
            SceneBeatCatalogueStatus.Failed => new SceneBeatBatchItemSnapshot(
                label,
                SceneBeatBatchItemStatus.Failed,
                $"{view.ErrorCode ?? $"{recordKind} failed"}{(!string.IsNullOrWhiteSpace(view.ErrorMessage) ? $": {view.ErrorMessage}" : string.Empty)}"),
            _ => new SceneBeatBatchItemSnapshot(
                label,
                SceneBeatBatchItemStatus.Failed,
                $"{recordKind} '{view.Id}' ended with status {view.Status}.")
        };

    private static string TurnLabel(int turnIndex) => $"Turn {turnIndex + 1}";

    private static string TurnLabel(RolePlayTurn turn) => TurnLabel(turn.TurnIndex);

    private sealed record PlannedItem(SceneBeatProductionPlan Plan, string Label);

    private sealed class BatchRun
    {
        public required BatchProgress Progress { get; init; }
        public required CancellationTokenSource Cancellation { get; init; }
    }

    private sealed class BatchProgress
    {
        private readonly object _lock = new();
        private readonly List<SceneBeatBatchItemSnapshot> _beats = [];
        private readonly List<SceneBeatBatchItemSnapshot> _items = [];
        private readonly List<SceneBeatBatchItemSnapshot> _moments = [];
        private readonly List<SceneBeatBatchItemSnapshot> _enrichments = [];

        public BatchProgress(string sessionId, DateTime startedUtc, bool includesEnrichments)
        {
            SessionId = sessionId;
            StartedUtc = startedUtc;
            IncludesEnrichments = includesEnrichments;
        }

        public string SessionId { get; }
        public DateTime StartedUtc { get; }
        public bool IncludesEnrichments { get; }
        public SceneBeatBatchRunState State { get; private set; } = SceneBeatBatchRunState.Running;
        public SceneBeatBatchPhase Phase { get; private set; } = SceneBeatBatchPhase.NotStarted;
        public int BeatsTotal { get; private set; }
        public int ItemsTotal { get; private set; }
        public int MomentsTotal { get; private set; }
        public int EnrichmentsTotal { get; private set; }
        public string? CurrentLabel { get; private set; }
        public DateTime? CompletedUtc { get; private set; }
        public string? Error { get; private set; }

        public void BeginPhase(SceneBeatBatchPhase phase, int total)
        {
            lock (_lock)
            {
                Phase = phase;
                CurrentLabel = null;
                switch (phase)
                {
                    case SceneBeatBatchPhase.Beats: BeatsTotal = total; break;
                    case SceneBeatBatchPhase.Items: ItemsTotal = total; break;
                    case SceneBeatBatchPhase.Moments: MomentsTotal = total; break;
                    case SceneBeatBatchPhase.Enrichments: EnrichmentsTotal = total; break;
                }
            }
        }

        public void StartItem(string label)
        {
            lock (_lock)
            {
                CurrentLabel = label;
            }
        }

        public void FinishItem(SceneBeatBatchItemSnapshot outcome)
        {
            lock (_lock)
            {
                switch (Phase)
                {
                    case SceneBeatBatchPhase.Beats: _beats.Add(outcome); break;
                    case SceneBeatBatchPhase.Items: _items.Add(outcome); break;
                    case SceneBeatBatchPhase.Moments: _moments.Add(outcome); break;
                    case SceneBeatBatchPhase.Enrichments: _enrichments.Add(outcome); break;
                }
            }
        }

        public void Finish(SceneBeatBatchRunState state, string? error, DateTime completedUtc)
        {
            lock (_lock)
            {
                State = state;
                Error = error;
                CurrentLabel = null;
                CompletedUtc = completedUtc;
            }
        }

        public SceneBeatBatchProgressSnapshot Snapshot()
        {
            lock (_lock)
            {
                return new SceneBeatBatchProgressSnapshot(
                    SessionId,
                    State,
                    Phase,
                    IncludesEnrichments,
                    new SceneBeatBatchPhaseSnapshot(BeatsTotal, _beats.Count, Phase == SceneBeatBatchPhase.Beats ? CurrentLabel : null, [.. _beats]),
                    new SceneBeatBatchPhaseSnapshot(ItemsTotal, _items.Count, Phase == SceneBeatBatchPhase.Items ? CurrentLabel : null, [.. _items]),
                    new SceneBeatBatchPhaseSnapshot(MomentsTotal, _moments.Count, Phase == SceneBeatBatchPhase.Moments ? CurrentLabel : null, [.. _moments]),
                    new SceneBeatBatchPhaseSnapshot(EnrichmentsTotal, _enrichments.Count, Phase == SceneBeatBatchPhase.Enrichments ? CurrentLabel : null, [.. _enrichments]),
                    StartedUtc,
                    CompletedUtc,
                    Error);
            }
        }
    }
}
