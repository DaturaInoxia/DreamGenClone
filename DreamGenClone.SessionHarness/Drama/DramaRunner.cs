using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>One G2 check's evidence in the harness report (binary, with a human detail line).</summary>
internal sealed record DramaG2Check(string Id, string Label, bool Passed, string Detail);

/// <summary>One auto-play run's observations: completion, crash, replay, transcript projection, step/turn counts.</summary>
internal sealed record DramaRunReport(
    int RunIndex,
    string SessionId,
    long Seed,
    string Status,
    bool Completed,
    bool Crashed,
    string? Error,
    string? FailureCode,
    int Steps,
    int CommittedSteps,
    int Turns,
    int Interactions,
    bool TranscriptProjected,
    bool ReplayMatches,
    string? HeadStateHash,
    string? ReplayStateHash,
    string? ReplayError,
    IReadOnlyList<string> StateHashes,
    int BoundaryViolations,
    int Leaks,
    int Deviations,
    bool GenesisStepPresent,
    bool GenesisAutoAccepted,
    string? GenesisAcceptedBy,
    string? GenesisFingerprint,
    IReadOnlyList<string> Basins,
    IReadOnlyList<string> Milestones);

/// <summary>
/// B-170 T-S2-62: the <c>drama</c> command's report. It covers G2 checks 2-5 and 9: auto-play completion, crossing and
/// resisted outcomes, hard-boundary/leak/deviation counts, the state-hash replay chain, and genesis-at-every-start with
/// distinct session seeds.
/// </summary>
internal sealed record DramaHarnessReport(
    string Command,
    string RunId,
    string SessionId,
    bool Scripted,
    int RequestedRuns,
    int MaxSteps,
    IReadOnlyList<DramaRunReport> Runs,
    IReadOnlyDictionary<string, DramaG2Check> Checks)
{
    internal static JsonSerializerOptions JsonOptions { get; } =
        new(DramaJson.Options) { WriteIndented = true };
}

/// <summary>The services one harness run drives, composed either from the web DI or from the offline scripted graph.</summary>
internal sealed record DramaHarnessServices(
    IDramaSessionService Sessions,
    IDramaSessionStore SessionStore,
    IDramaJournalStore Journal,
    DramaReplayer Replayer,
    ISessionService LegacySessions,
    IRolePlayStateRepository Turns);

/// <summary>D-465: the deterministic offline finish chooser for the scripted graph; it never calls a model.</summary>
internal sealed class ScriptedFinishMoveChooser : IFinishMoveChooser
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
            "scripted",
            "scripted",
            "{}",
            key,
            "{}",
            0,
            DateTime.UtcNow,
            null);
        return Task.FromResult(new FinishMoveChoiceResult(key, null, call));
    }
}

/// <summary>
/// B-170 T-S2-62: the harness side of the Drama engine. It runs auto-play over a working database copy, optionally
/// from a session still in Genesis (auto-accept), and produces the G2 evidence report. <c>--scripted</c> composes the
/// deterministic offline graph (no DI, no network); the live graph comes from the web container
/// (<see cref="HarnessHostFactory"/>) and is wired but not exercised by the default tests.
/// </summary>
internal static class DramaRunner
{
    internal static DramaHarnessServices CreateOffline(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var options = Options.Create(new PersistenceOptions { ConnectionString = connectionString });
        var catalog = new DramaCatalogStore(options);
        var sessionStore = new DramaSessionStore(options);
        var journal = new DramaJournalStore(options);
        var sink = new DramaHarnessDebugSink();
        var resolver = new DramaScriptedModelResolver();

        var genesis = new DramaGenesisService(
            sessionStore,
            journal,
            new DramaGenesisClient(new DramaScriptedCompletionClient(DramaScriptRole.Genesis), resolver),
            sink,
            new GenesisCatalogBuilder(catalog));

        var render = new DramaRenderClient(new DramaScriptedCompletionClient(DramaScriptRole.Render), resolver);
        var verifier = new DramaVerifierClient(new DramaScriptedCompletionClient(DramaScriptRole.Verifier), resolver);
        var close = new DramaCloseClient(new DramaScriptedCompletionClient(DramaScriptRole.Close), resolver);
        var extraction = new DramaExtractionClient(new DramaScriptedCompletionClient(DramaScriptRole.Extraction), resolver);

        var legacySessions = new SessionService(options, NullLogger<SessionService>.Instance);
        var turns = new RolePlayStateRepository(options);
        var replayer = new DramaReplayer(journal);
        var projector = new CompatibilityProjector(legacySessions, turns, journal);
        var orchestrator = new DramaStepOrchestrator(
            sessionStore,
            journal,
            replayer,
            new DramaStepCatalogBuilder(catalog),
            close,
            extraction,
            new RepairLoop(render, verifier, sink),
            projector,
            sink,
            // D-465: the offline scripted graph has no model row; the finish chooser picks the first permitted move.
            finishChooser: new ScriptedFinishMoveChooser());

        return new DramaHarnessServices(
            new DramaSessionService(genesis, orchestrator),
            sessionStore,
            journal,
            replayer,
            legacySessions,
            turns);
    }

    internal static DramaHarnessServices CreateLive(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return new DramaHarnessServices(
            services.GetRequiredService<IDramaSessionService>(),
            services.GetRequiredService<IDramaSessionStore>(),
            services.GetRequiredService<IDramaJournalStore>(),
            services.GetRequiredService<DramaReplayer>(),
            services.GetRequiredService<ISessionService>(),
            services.GetRequiredService<IRolePlayStateRepository>());
    }

    internal static async Task<DramaHarnessReport> RunAsync(
        DramaHarnessServices services,
        string sessionId,
        int runs,
        int maxSteps,
        bool scripted,
        string runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        if (runs < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(runs), runs, "The run count must be at least 1.");
        }

        if (maxSteps < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSteps), maxSteps, "The step limit must be at least 1.");
        }

        var source = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken);
        var reports = new List<DramaRunReport>(runs);
        if (source is null)
        {
            reports.Add(CrashReport(0, sessionId, 0, "Missing", $"Drama session '{sessionId}' does not exist in the working database."));
            return BuildReport(runId, sessionId, scripted, runs, maxSteps, reports);
        }

        var baseSeed = source.SeedValue;

        if (source.Status == DramaSessionStatus.Genesis)
        {
            try
            {
                await services.Sessions.AutoAcceptGenesisAsync(sessionId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                reports.Add(CrashReport(0, sessionId, baseSeed, DramaSessionStatus.Genesis.ToString(), Describe(ex)));
                return BuildReport(runId, sessionId, scripted, runs, maxSteps, reports);
            }
        }

        var sessionIds = new List<string> { sessionId };

        for (var run = 1; run < runs; run++)
        {
            var derivedId = $"{sessionId}-run{run}";
            try
            {
                // Each extra run is a fresh genesis with its own seed: check 9 covers origins/backstory/sex life/click,
                // so a copied world would not be evidence. The header mirrors what session creation writes; the working
                // copy is disposable, so the source database is never touched.
                await CreateDerivedSessionAsync(services, source, derivedId, baseSeed + run, cancellationToken);
                await EnsureLegacySessionAsync(services, derivedId, source.ScenarioId, run, cancellationToken);
                sessionIds.Add(derivedId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                reports.Add(CrashReport(run, derivedId, baseSeed + run, DramaSessionStatus.Genesis.ToString(), Describe(ex)));
                return BuildReport(runId, sessionId, scripted, runs, maxSteps, reports);
            }
        }

        for (var run = 0; run < sessionIds.Count; run++)
        {
            var report = await RunOneAsync(services, sessionIds[run], run, maxSteps, cancellationToken);
            reports.Add(report);
            if (report.Crashed || !report.Completed)
            {
                break;
            }
        }

        return BuildReport(runId, sessionId, scripted, runs, maxSteps, reports);
    }

    private static async Task<DramaRunReport> RunOneAsync(
        DramaHarnessServices services,
        string sessionId,
        int runIndex,
        int maxSteps,
        CancellationToken cancellationToken)
    {
        long seed = 0;
        int? initialHead = null;
        try
        {
            var before = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken)
                ?? throw new InvalidOperationException($"Drama session '{sessionId}' does not exist.");

            seed = before.SeedValue;
            initialHead = before.HeadStepIndex;
            var autoAccepted = false;
            if (before.Status == DramaSessionStatus.Genesis)
            {
                await services.Sessions.AutoAcceptGenesisAsync(sessionId, cancellationToken);
                autoAccepted = true;
            }

            DramaAutoPlayResult? autoPlay = null;
            if (before.Status != DramaSessionStatus.Completed)
            {
                autoPlay = await DramaAutoPlay.RunAsync(services.Sessions, sessionId, maxSteps, cancellationToken);
            }

            var session = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken)
                ?? throw new InvalidOperationException($"Drama session '{sessionId}' disappeared during the run.");
            var seedRecord = await services.SessionStore.GetSeedAsync(sessionId, cancellationToken);
            var committed = await services.Journal.LoadCommittedStepsAsync(sessionId, cancellationToken);

            var (replayMatches, replayState, replayError) = await ReplayAsync(services, session, committed, cancellationToken);
            var legacy = await services.LegacySessions.LoadRolePlaySessionAsync(sessionId, cancellationToken);
            var turns = await services.Turns.LoadTurnsAsync(
                sessionId,
                take: 500,
                cancellationToken: cancellationToken);

            var interactions = 0;
            if (legacy is not null)
            {
                interactions = legacy.Interactions.Count;
            }

            var stepsPlayed = 0;
            if (autoPlay is not null)
            {
                stepsPlayed = autoPlay.Steps.Count;
            }

            var projected = legacy is not null
                && turns.Count > 0
                && interactions > 0
                && session.HeadStepIndex > 0
                && session.ProjectionStepIndex == session.HeadStepIndex;

            var genesisFingerprint = await GenesisFingerprintAsync(services, sessionId, cancellationToken);
            var (boundaries, leaks, deviations) = CountVerification(committed);
            var stateHashes = new List<string>();
            var basins = new List<string>();
            var milestones = new List<string>();
            if (replayState is not null)
            {
                stateHashes.AddRange(replayState.HashChain.Select(entry => entry.StateHash));
                basins = basins.Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToList();
                milestones = milestones.Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToList();
            }

            var status = session.Status.ToString();
            var failureCode = autoPlay?.FailedStep?.FailureCode;
            if (failureCode is null && session.Status == DramaSessionStatus.Failed)
            {
                failureCode = "DRAMA-STEP-FAILED";
            }

            return new DramaRunReport(
                runIndex,
                sessionId,
                session.SeedValue,
                status,
                session.Status == DramaSessionStatus.Completed,
                Crashed: false,
                Error: null,
                FailureCode: failureCode,
                Steps: stepsPlayed,
                CommittedSteps: committed.Count,
                Turns: turns.Count,
                Interactions: interactions,
                TranscriptProjected: projected,
                ReplayMatches: replayMatches,
                HeadStateHash: session.HeadStateHash,
                ReplayStateHash: replayState?.StateHash,
                ReplayError: replayError,
                StateHashes: stateHashes,
                BoundaryViolations: boundaries,
                Leaks: leaks,
                Deviations: deviations,
                GenesisStepPresent: committed.Any(step => step.StepIndex == 0 && step.Kind == DramaStepKind.Genesis),
                GenesisAutoAccepted: autoAccepted || string.Equals(seedRecord?.AcceptedBy, "AutoAccept", StringComparison.Ordinal),
                GenesisAcceptedBy: seedRecord?.AcceptedBy,
                GenesisFingerprint: genesisFingerprint,
                Basins: basins,
                Milestones: milestones);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            try
            {
                var session = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken)
                    ?? throw new InvalidOperationException($"Drama session '{sessionId}' disappeared while reporting the crash.");
                var committed = await services.Journal.LoadCommittedStepsAsync(sessionId, cancellationToken);
                var seedRecord = await services.SessionStore.GetSeedAsync(sessionId, cancellationToken);
                var legacy = await services.LegacySessions.LoadRolePlaySessionAsync(sessionId, cancellationToken);
                var turns = await services.Turns.LoadTurnsAsync(sessionId, take: 500, cancellationToken: cancellationToken);
                var interactions = legacy?.Interactions.Count ?? 0;
                var (boundaries, leaks, deviations) = CountVerification(committed);

                return CrashReport(runIndex, sessionId, seed, session.Status.ToString(), ex.ToString()) with
                {
                    Steps = initialHead.HasValue ? Math.Max(0, session.HeadStepIndex - initialHead.Value) : 0,
                    CommittedSteps = committed.Count,
                    Turns = turns.Count,
                    Interactions = interactions,
                    TranscriptProjected = legacy is not null && turns.Count > 0 && interactions > 0
                        && session.HeadStepIndex > 0 && session.ProjectionStepIndex == session.HeadStepIndex,
                    HeadStateHash = session.HeadStateHash,
                    BoundaryViolations = boundaries,
                    Leaks = leaks,
                    Deviations = deviations,
                    GenesisStepPresent = committed.Any(step => step.StepIndex == 0 && step.Kind == DramaStepKind.Genesis),
                    GenesisAcceptedBy = seedRecord?.AcceptedBy,
                };
            }
            catch (Exception reportError) when (reportError is not OperationCanceledException)
            {
                throw new AggregateException("The run crashed and its persisted progress could not be reported.", ex, reportError);
            }
        }
    }

    private static async Task<(bool Matches, DramaReplayResult? Replay, string? Error)> ReplayAsync(
        DramaHarnessServices services,
        DramaSessionRecord session,
        IReadOnlyList<DramaStepRecord> committed,
        CancellationToken cancellationToken)
    {
        if (session.HeadStepIndex < 0)
        {
            return (false, null, "The session has no committed head step (genesis was not accepted).");
        }

        try
        {
            var replay = await services.Replayer.ReplayToAsync(session.SessionId, session.HeadStepIndex, cancellationToken);
            var matches = string.Equals(replay.StateHash, session.HeadStateHash, StringComparison.Ordinal);
            if (matches)
            {
                foreach (var entry in replay.HashChain)
                {
                    DramaStepRecord? recorded = null;
                    foreach (var step in committed)
                    {
                        if (step.StepIndex == entry.StepIndex)
                        {
                            recorded = step;
                            break;
                        }
                    }

                    if (recorded is null
                        || !string.Equals(recorded.StateHashAfter, entry.StateHash, StringComparison.Ordinal))
                    {
                        matches = false;
                        break;
                    }
                }
            }

            return (matches, replay, null);
        }
        catch (DramaConfigurationException ex)
        {
            return (false, null, $"{ex.Code}: {ex.Message}");
        }
    }

    /// <summary>
    /// The content-only fingerprint of step 0: the committed state hash with the session id normalized, so two runs with
    /// different seeds are distinguishable by their genesis content (origins, backstory, sex life, click) rather than by
    /// their session id alone.
    /// </summary>
    private static async Task<string?> GenesisFingerprintAsync(
        DramaHarnessServices services,
        string sessionId,
        CancellationToken cancellationToken)
    {
        var snapshot = await services.Journal.LoadEarliestSnapshotAsync(sessionId, 0, cancellationToken);
        if (snapshot is null || snapshot.StepIndex != 0)
        {
            return null;
        }

        var state = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        if (state is null)
        {
            return null;
        }

        return StateHasher.Compute(state with { SessionId = string.Empty });
    }

    internal static (int Boundaries, int Leaks, int Deviations) CountVerification(
        IReadOnlyList<DramaStepRecord> committed)
    {
        var boundaries = 0;
        var leaks = 0;
        var deviations = 0;

        foreach (var step in committed)
        {
            if (string.IsNullOrWhiteSpace(step.VerificationJson))
            {
                continue;
            }

            using var document = JsonDocument.Parse(step.VerificationJson);
            var root = document.RootElement;

            if (root.TryGetProperty("attempts", out var attempts) && attempts.ValueKind == JsonValueKind.Array)
            {
                foreach (var attempt in attempts.EnumerateArray())
                {
                    if (attempt.ValueKind != JsonValueKind.Object
                        || !attempt.TryGetProperty("violations", out var violations)
                        || violations.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var violation in violations.EnumerateArray())
                    {
                        if (violation.ValueKind != JsonValueKind.Object
                            || !violation.TryGetProperty("class", out var violationClass)
                            || violationClass.ValueKind != JsonValueKind.String)
                        {
                            continue;
                        }

                        var name = violationClass.GetString();
                        if (string.Equals(name, "Boundary", StringComparison.Ordinal))
                        {
                            boundaries++;
                        }
                        else if (string.Equals(name, "Leak", StringComparison.Ordinal))
                        {
                            leaks++;
                        }
                    }
                }
            }

            if (root.TryGetProperty("reconciliation", out var reconciliation)
                && reconciliation.ValueKind == JsonValueKind.Object
                && reconciliation.TryGetProperty("deviations", out var deviationsJson)
                && deviationsJson.ValueKind == JsonValueKind.Array)
            {
                deviations += deviationsJson.GetArrayLength();
            }
        }

        return (boundaries, leaks, deviations);
    }

    private static async Task CreateDerivedSessionAsync(
        DramaHarnessServices services,
        DramaSessionRecord source,
        string sessionId,
        long seedValue,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await services.SessionStore.UpsertSessionAsync(
            source with
            {
                SessionId = sessionId,
                SeedValue = seedValue,
                Status = DramaSessionStatus.Genesis,
                PinnedCatalogJson = "{}",
                HeadStepIndex = -1,
                HeadStateHash = null,
                ProjectionStepIndex = -1,
                CompletionJson = null,
                CompletionCleared = false,
                CreatedUtc = now,
                UpdatedUtc = now,
            },
            cancellationToken);
    }

    private static async Task EnsureLegacySessionAsync(
        DramaHarnessServices services,
        string sessionId,
        string scenarioId,
        int runIndex,
        CancellationToken cancellationToken)
    {
        var existing = await services.LegacySessions.LoadRolePlaySessionAsync(sessionId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        await services.LegacySessions.SaveRolePlaySessionAsync(
            new RolePlaySession
            {
                Id = sessionId,
                Title = $"Drama harness run {runIndex}",
                ScenarioId = scenarioId,
                EngineKind = RolePlayEngineKind.Drama,
                Status = RolePlaySessionStatus.InProgress,
            },
            cancellationToken);
    }

    private static DramaRunReport CrashReport(
        int runIndex,
        string sessionId,
        long seed,
        string status,
        string error)
        => new(
            runIndex,
            sessionId,
            seed,
            status,
            Completed: false,
            Crashed: true,
            Error: error,
            FailureCode: null,
            Steps: 0,
            CommittedSteps: 0,
            Turns: 0,
            Interactions: 0,
            TranscriptProjected: false,
            ReplayMatches: false,
            HeadStateHash: null,
            ReplayStateHash: null,
            ReplayError: null,
            StateHashes: [],
            BoundaryViolations: 0,
            Leaks: 0,
            Deviations: 0,
            GenesisStepPresent: false,
            GenesisAutoAccepted: false,
            GenesisAcceptedBy: null,
            GenesisFingerprint: null,
            Basins: [],
            Milestones: []);

    private static DramaHarnessReport BuildReport(
        string runId,
        string sessionId,
        bool scripted,
        int requestedRuns,
        int maxSteps,
        IReadOnlyList<DramaRunReport> reports)
    {
        var completed = reports.Count(report => report.Completed && !report.Crashed);
        var crossings = reports.Count(report =>
            Contains(report.Basins, "cross") || Contains(report.Milestones, "cross"));
        var resisted = reports.Count(report =>
            Contains(report.Basins, "resist") || Contains(report.Milestones, "resist"));
        var boundaries = reports.Sum(report => report.BoundaryViolations);
        var leaks = reports.Sum(report => report.Leaks);
        var deviations = reports.Sum(report => report.Deviations);
        var replayMatches = reports.Count(report => report.ReplayMatches);
        var genesisStarts = reports.Count(report => report.GenesisStepPresent);
        var distinctSeeds = reports.Select(report => report.Seed).Distinct().Count();
        var distinctFingerprints = reports
            .Where(report => report.GenesisFingerprint is not null)
            .Select(report => report.GenesisFingerprint!)
            .Distinct(StringComparer.Ordinal)
            .Count();

        var checks = new SortedDictionary<string, DramaG2Check>(StringComparer.Ordinal)
        {
            ["g2-2-autorun-completion"] = new(
                "g2-2-autorun-completion",
                "G2-2: auto-play runs reach Completed",
                completed == requestedRuns && reports.Count == requestedRuns,
                $"{completed}/{requestedRuns} run(s) completed; {reports.Count} run(s) reported."),
            ["g2-3-outcomes"] = new(
                "g2-3-outcomes",
                "G2-3: at least one crossing and one resisted outcome",
                crossings >= 1 && resisted >= 1,
                $"{crossings} run(s) reached a crossing; {resisted} run(s) reached resisted."),
            ["g2-4-boundaries"] = new(
                "g2-4-boundaries",
                "G2-4: zero hard-boundary violations, zero flagged leaks, deviations journaled",
                boundaries == 0 && leaks == 0 && reports.All(report => !report.Crashed),
                $"{boundaries} boundary violation(s), {leaks} leak(s), {deviations} journaled deviation(s)."),
            ["g2-5-replay"] = new(
                "g2-5-replay",
                "G2-5: replay reproduces every step's state hash",
                reports.Count == requestedRuns && replayMatches == reports.Count,
                $"{replayMatches}/{reports.Count} run(s) replayed to the recorded head hash."),
            ["g2-9-genesis"] = new(
                "g2-9-genesis",
                "G2-9: every session starts with genesis and seed values are distinct",
                reports.Count == requestedRuns
                    && genesisStarts == reports.Count
                    && (reports.Count <= 1
                        || (distinctSeeds == reports.Count && distinctFingerprints == reports.Count)),
                $"{genesisStarts}/{reports.Count} session(s) journaled step 0; {distinctSeeds} distinct session seed(s); "
                    + $"{distinctFingerprints} distinct genesis fingerprint(s)."),
        };

        return new DramaHarnessReport(
            "drama",
            runId,
            sessionId,
            scripted,
            requestedRuns,
            maxSteps,
            reports,
            checks);
    }

    private static bool Contains(IReadOnlyList<string> values, string term)
    {
        foreach (var value in values)
        {
            if (value.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string Describe(Exception exception)
        => exception is DramaConfigurationException configuration
            ? $"{configuration.Code}: {configuration.Message}"
            : $"{exception.GetType().Name}: {exception.Message}";

    private sealed class DramaHarnessDebugSink : IRolePlayDebugEventSink
    {
        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
