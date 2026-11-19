using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using DreamGenClone.SessionHarness.Recording;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>One agent the beat staged, with the display name the reader saw.</summary>
internal sealed record ReviewStaged(string AgentId, string DisplayName, bool Principal);

/// <summary>One resolved check of the beat, with the branch it took and whether that branch is the landing one.</summary>
internal sealed record ReviewCheck(
    string CheckId,
    string Class,
    string SubjectAgentId,
    decimal RawPropensity,
    decimal Scale,
    decimal EffectivePropensity,
    decimal Draw,
    string OutcomeId,
    bool? Lands);

/// <summary>
/// The four gating/erosion dimensions after the beat: the values, the observed step delta, the drift that produced part of
/// it, and the residual the beat's own effects produced (<c>observed - drift</c>; a <c>tension-spike</c> fact shows here as
/// boundary -0.4 / conscience -0.25).
/// </summary>
internal sealed record ReviewWifeDims(
    decimal BoundaryFirmness,
    decimal Conscience,
    decimal Arousal,
    decimal Tension,
    decimal ImpulseControl,
    decimal SelfRegard,
    decimal Libido,
    IReadOnlyDictionary<string, decimal> Delta,
    IReadOnlyDictionary<string, decimal> DriftDelta,
    IReadOnlyDictionary<string, decimal> EffectDelta);

/// <summary>
/// The erosion pieces for one beat: elapsed hours, whether the exposure window was open, the rules that applied, the
/// total drift delta, and the part of it the four reviewed exposure rules produced.
/// </summary>
internal sealed record ReviewDrift(
    decimal ElapsedHours,
    bool Exposed,
    IReadOnlyList<string> AppliedRuleIds,
    IReadOnlyDictionary<string, decimal> Delta,
    IReadOnlyDictionary<string, decimal> ExposureDelta);

/// <summary>
/// The <c>wife.keep-distance</c> gate traced over the committed state after one beat: the real <see cref="CheckResolver"/>
/// propensity plus the terms it is composed from, so the resistance gate can be read from the same journaled state the
/// next selection used. <see cref="Drawn"/> is the plan's own resolved propensity when that storylet was the beat.
/// </summary>
internal sealed record ReviewKeepDistance(
    decimal RawPropensity,
    decimal EffectivePropensity,
    decimal Resistance,
    decimal Gate,
    decimal Appetite,
    bool FormulaMatches,
    decimal? DrawnPropensity,
    string? DrawnOutcome,
    bool? DrawnLands);

/// <summary>The journaled eligibility report's line for <c>wife.keep-distance</c> at that beat's selection.</summary>
internal sealed record ReviewKeepDistanceEligibility(
    bool Present,
    bool Eligible,
    IReadOnlyList<string> Failed,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience,
    bool Drawn);

/// <summary>One rendered position's prose, verbatim from the journal.</summary>
internal sealed record ReviewPosition(
    string AgentId,
    string DisplayName,
    string? Public,
    IReadOnlyList<string> Covert,
    string Private);

/// <summary>One committed beat of the run, from its own journal row.</summary>
internal sealed record ReviewBeat(
    int StepIndex,
    string Kind,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    string StoryletTitle,
    string LocationId,
    string LocationLabel,
    string Rung,
    string TempoId,
    IReadOnlyList<ReviewStaged> Staged,
    IReadOnlyList<string> Arrived,
    IReadOnlyList<ReviewCheck> Checks,
    bool Crossing,
    bool IntimacyStep,
    IReadOnlyList<string> Facts,
    ReviewWifeDims Wife,
    ReviewDrift Drift,
    ReviewKeepDistance? KeepDistance,
    ReviewKeepDistanceEligibility Eligibility,
    string Scene,
    string? Close,
    IReadOnlyList<ReviewPosition> Positions);

/// <summary>One genesis diagnostic the accepted seed carried (a GEN-W02 dead hand is the warning that matters here).</summary>
internal sealed record ReviewDiagnostic(string Code, string Severity, string Message, bool BlocksStart);

/// <summary>The wife's profile as the accepted genesis seed recorded it (before the first beat moved anything).</summary>
internal sealed record ReviewWifeProfile(
    string AgentId,
    string DisplayName,
    string Personality,
    string SexualSelf,
    IReadOnlyDictionary<string, decimal> Dimensions);

/// <summary>The cast and the diagnostics the accepted genesis seed recorded.</summary>
internal sealed record ReviewGenesis(
    string Mode,
    string? AcceptedBy,
    string? Climate,
    IReadOnlyList<ReviewWifeProfile> Cast,
    IReadOnlyList<ReviewDiagnostic> Diagnostics);

/// <summary>The present-but-isolated guard's warning for one run.</summary>
internal sealed record ReviewIsolation(
    string EventKind,
    string Severity,
    string Summary,
    string MetadataJson);

/// <summary>One G2 check, in the same shape and with the same ids the <c>drama</c> command prints.</summary>
internal sealed record ReviewG2Check(string Id, string Label, bool Passed, string Detail);

/// <summary>The journaled failed step a crashed or failed run left behind: where, what storylet, and the code/stage.</summary>
internal sealed record ReviewFailedStep(
    int StepIndex,
    string? StoryletId,
    string? Code,
    string? Stage,
    string? Message);

/// <summary>One created and auto-played session: what it became, what it cost, and what happened in it.</summary>
internal sealed record ReviewRun(
    int RunIndex,
    string SessionId,
    long Seed,
    string Status,
    bool Completed,
    bool LimitReached,
    int MaxSteps,
    int StepsPlayed,
    int CommittedSteps,
    long WallMilliseconds,
    int LlmCalls,
    int LlmCallFailures,
    IReadOnlyDictionary<string, int> LlmCallsByRole,
    string? FailedAtStep,
    string? FailureCode,
    string? FailureStage,
    string? FailureMessage,
    string? Crash,
    ReviewGenesis Genesis,
    IReadOnlyList<ReviewBeat> Beats,
    IReadOnlyList<ReviewIsolation> IsolationWarnings,
    IReadOnlyList<ReviewG2Check> G2,
    /// <summary>
    /// The transport fault this session was retried after (iteration 9). A provider <c>HttpRequestException</c> is not an
    /// engine outcome, so auto-play is retried ONCE from the state already committed; when the retry succeeds this carries
    /// the first attempt's failure, so a report can never mistake a flake for the night's result. Null when no retry
    /// happened.
    /// </summary>
    string? RetriedAfterCrash = null);

/// <summary>The whole <c>drama-create</c> run report, written to <c>--out/report.json</c>.</summary>
internal sealed record ReviewSessionReport(
    string Command,
    string Scenario,
    string ScenarioId,
    string Profile,
    string? WifePersonality,
    string? WifeSexualSelf,
    IReadOnlyList<DramaDimensionPin> WifeDimensionPins,
    long? RequestedSeed,
    int MaxSteps,
    string SourceDb,
    IReadOnlyDictionary<string, string> Paths,
    IReadOnlyList<ReviewRun> Runs);

/// <summary>The services <c>drama-create</c> drives, composed from the web container (the same path the UI uses).</summary>
internal sealed record DramaCreateServices(
    IScenarioService Scenarios,
    ISceneAssetService Assets,
    ICharacterProfileService Profiles,
    IDramaCatalogStore Catalog,
    IDramaSessionStore SessionStore,
    IDramaSessionService Sessions,
    IDramaJournalStore Journal,
    DramaReplayer Replayer,
    ISessionService LegacySessions,
    IRolePlayStateRepository Turns,
    string ConnectionString);

/// <summary>
/// The <c>drama-create</c> runner (operator request 2026-11-18): create a Drama session for a scenario and seed, apply the
/// wife's preset/dimension overrides through the same genesis draft-edit path the review screen calls, accept it as the
/// operator would, then auto-play N steps with the real completion client.
/// <para>
/// Nothing here forks the creation path: <see cref="DramaSessionCreation.LoadOptionsAsync"/>/<see cref="DramaSessionCreation.BuildSettings"/>/
/// <see cref="DramaSessionCreation.CreateAsync"/> write the header, the live locations projection and voyeur resolution
/// are the ones the web component runs, and <see cref="IDramaSessionService.CreateGenesisDraftAsync"/>,
/// <see cref="IDramaSessionService.EditGenesisDraftAsync"/> and <see cref="IDramaSessionService.AcceptGenesisAsync"/> are the
/// same calls the review screen makes.
/// </para>
/// </summary>
internal static class DramaCreateRunner
{
    internal const string KeepDistanceId = "wife.keep-distance";
    private const string WifeRole = "wife";
    private const string OtherRole = "other";
    private const string HusbandRole = "husband";

    internal static readonly JsonSerializerOptions ReportJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    internal static DramaCreateServices CreateLive(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return new DramaCreateServices(
            services.GetRequiredService<IScenarioService>(),
            services.GetRequiredService<ISceneAssetService>(),
            services.GetRequiredService<ICharacterProfileService>(),
            services.GetRequiredService<IDramaCatalogStore>(),
            services.GetRequiredService<IDramaSessionStore>(),
            services.GetRequiredService<IDramaSessionService>(),
            services.GetRequiredService<IDramaJournalStore>(),
            services.GetRequiredService<DramaReplayer>(),
            services.GetRequiredService<ISessionService>(),
            services.GetRequiredService<IRolePlayStateRepository>(),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<DreamGenClone.Infrastructure.Configuration.PersistenceOptions>>().Value.ConnectionString);
    }

    /// <summary>
    /// Runs <c>--runs</c> independent sessions. Every session is created from scratch with the same scenario and profile
    /// and seed <c>baseSeed + i</c>, then auto-played for at most <c>--max-steps</c> steps. A crash or a policy-failed step
    /// is recorded on that run (with the journal code and the step it happened on) and the remaining runs still run.
    /// </summary>
    internal static async Task<int> RunAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Func<IReadOnlyList<RecordedCall>> calls,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(output);

        var scenario = await ResolveScenarioAsync(services, command.Scenario, cancellationToken).ConfigureAwait(false);
        var baseSeed = command.Seed ?? DramaSessionCreation.NewSeedValue();
        var profile = DescribeProfile(command);
        Directory.CreateDirectory(paths.Root);
        Directory.CreateDirectory(paths.TranscriptsDir);

        var runs = new List<ReviewRun>(command.Runs);
        for (var runIndex = 0; runIndex < command.Runs; runIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var seed = unchecked(baseSeed + runIndex);

            output.WriteLine(
                $"drama-create run {runIndex + 1}/{command.Runs}: scenario '{scenario.Name}', seed {seed}, profile {profile}");

            var run = await RunOneAsync(services, command, paths, scenario, runIndex, seed, calls, cancellationToken)
                .ConfigureAwait(false);
            runs.Add(run);
            await WriteRunArtifactsAsync(paths, Path.Combine(paths.Root, $"run-{runIndex}"), run, cancellationToken)
                .ConfigureAwait(false);

            output.WriteLine(
                $"  session {run.SessionId}: {run.Status}, {run.StepsPlayed} step(s), "
                + $"{run.LlmCalls} call(s), {run.WallMilliseconds} ms"
                + (run.FailedAtStep is null ? string.Empty : $", FAILED at {run.FailedAtStep} ({run.FailureCode}: {run.FailureMessage})"));
        }

        var pathsWritten = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["root"] = paths.Root,
            ["report"] = Path.Combine(paths.Root, "report.json"),
            ["sessionIds"] = Path.Combine(paths.Root, "session-ids.txt"),
            ["runs"] = Path.Combine(paths.Root, "run-*"),
        };

        var report = new ReviewSessionReport(
            "drama-create",
            scenario.Name ?? scenario.Id,
            scenario.Id,
            profile,
            command.WifePersonality,
            command.WifeSexualSelf,
            command.WifeDimensions,
            command.Seed,
            command.MaxSteps,
            command.SourceDb,
            pathsWritten,
            runs);

        await File.WriteAllTextAsync(
            Path.Combine(paths.Root, "report.json"),
            JsonSerializer.Serialize(report, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);

        var sessionIds = new StringBuilder();
        foreach (var run in runs)
        {
            sessionIds.AppendLine(run.SessionId);
        }

        await File.WriteAllTextAsync(
            Path.Combine(paths.Root, "session-ids.txt"),
            sessionIds.ToString(),
            cancellationToken).ConfigureAwait(false);

        output.WriteLine($"created session id(s): {string.Join(", ", runs.Select(run => run.SessionId))}");
        output.WriteLine($"report: {Path.Combine(paths.Root, "report.json")}");
        foreach (var run in runs)
        {
            output.WriteLine($"  run {run.RunIndex}: {Path.Combine(paths.Root, $"run-{run.RunIndex}")}");
        }

        var clean = runs.All(run => run.Completed && run.Crash is null && run.FailureCode is null);
        return clean ? 0 : 4;
    }

    private static async Task<ReviewRun> RunOneAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        HarnessRunPaths paths,
        Scenario scenario,
        int runIndex,
        long seed,
        Func<IReadOnlyList<RecordedCall>> calls,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var callsBefore = calls().Count;
        var runDirectory = Path.Combine(paths.Root, $"run-{runIndex}");
        Directory.CreateDirectory(runDirectory);

        string sessionId;
        SessionSettings settings;
        try
        {
            (sessionId, settings) = await CreateHeaderAsync(services, command, scenario, runIndex, seed, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            stopwatch.Stop();
            return FailedRun(runIndex, "unknown", seed, command, callsBefore, calls, stopwatch, exception, null);
        }

        ReviewGenesis genesis;
        DramaSessionRecord session;
        try
        {
            await services.Sessions.CreateGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false);
            await ApplyProfileAsync(services, sessionId, command, cancellationToken).ConfigureAwait(false);
            var accepted = await services.Sessions.AcceptGenesisAsync(sessionId, cancellationToken).ConfigureAwait(false);
            genesis = BuildGenesis(accepted);
            session = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Drama session '{sessionId}' disappeared after genesis.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            stopwatch.Stop();
            return FailedRun(runIndex, sessionId, seed, command, callsBefore, calls, stopwatch, exception, sessionId);
        }

        DramaAutoPlayResult? autoPlay = null;
        string? crash = null;
        string? retriedAfterCrash = null;

        // A provider transport fault (HttpRequestException: "Error while copying content to a stream") is not an engine
        // outcome: iteration 8 lost two of five seeds to it. Retry ONCE, resuming from the state already committed (the
        // session is durable), and record that the retry happened so the report never presents a flake as a night. The
        // retry's budget is the REMAINING steps: passing the full cap again let one resumed session play 31 beats against
        // a 25-beat command (iteration 9, seed 42), which is a harness defect, not a story one.
        var committedBefore = 0;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                var budget = attempt == 1 ? command.MaxSteps : Math.Max(1, command.MaxSteps - committedBefore);
                autoPlay = await DramaAutoPlay.RunAsync(services.Sessions, sessionId, budget, cancellationToken)
                    .ConfigureAwait(false);
                crash = null;
                break;
            }
            catch (HttpRequestException exception)
            {
                crash = Describe(exception);
                if (attempt == 2)
                {
                    break;
                }

                retriedAfterCrash = crash;
                committedBefore = await CountCommittedStepsAsync(
                    services.ConnectionString,
                    sessionId,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                crash = Describe(exception);
                break;
            }
        }

        stopwatch.Stop();
        var finished = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? session;

        var (beats, committedSteps, committed) = await AnalyzeAsync(
            services, finished, settings, cancellationToken).ConfigureAwait(false);

        var (replayMatches, replayError) = await ReplayMatchesAsync(services, finished, cancellationToken).ConfigureAwait(false);
        var g2 = BuildG2(
            finished,
            autoPlay,
            beats,
            committed,
            committedSteps,
            replayMatches,
            replayError);

        var failedStep = autoPlay?.FailedStep;
        var failedJournal = await ReadFailedStepAsync(services.ConnectionString, sessionId, cancellationToken)
            .ConfigureAwait(false);
        string? failedAt = null;
        string? failureCode = failedStep?.FailureCode ?? failedJournal?.Code;
        string? failureStage = failedJournal?.Stage;
        string? failureMessage = failedStep?.FailureMessage ?? failedJournal?.Message;
        if (failedStep is not null)
        {
            var storylet = beats.FirstOrDefault(beat => beat.StepIndex == failedStep.StepIndex)?.StoryletId;
            failedAt = $"step {failedStep.StepIndex}" + (storylet is null ? string.Empty : $" ({storylet})");
        }
        else if (failedJournal is not null)
        {
            failedAt = $"step {failedJournal.StepIndex}"
                + (failedJournal.StoryletId is null ? string.Empty : $" ({failedJournal.StoryletId})");
        }

        var isolation = await ReadIsolationWarningsAsync(services.ConnectionString, sessionId, cancellationToken)
            .ConfigureAwait(false);

        var callsThisRun = calls().Skip(callsBefore).ToList();
        var run = new ReviewRun(
            runIndex,
            sessionId,
            seed,
            finished.Status.ToString(),
            autoPlay?.Completed ?? finished.Status == DramaSessionStatus.Completed,
            autoPlay?.LimitReached ?? false,
            command.MaxSteps,
            autoPlay?.Steps.Count ?? 0,
            committedSteps,
            stopwatch.ElapsedMilliseconds,
            callsThisRun.Count,
            callsThisRun.Count(call => call.Error is not null),
            CallsByRole(callsThisRun),
            failedAt,
            failureCode,
            failureStage,
            failureMessage,
            crash,
            genesis,
            beats,
            isolation,
            g2,
            retriedAfterCrash);

        return run;
    }

    /// <summary>
    /// A run that never reached a playable session. The session id is kept when creation reached the header write, so the
    /// operator can open the half-created session instead of hunting for it; the error carries the journal code.
    /// </summary>
    private static ReviewRun FailedRun(
        int runIndex,
        string sessionId,
        long seed,
        DramaCreateCommand command,
        int callsBefore,
        Func<IReadOnlyList<RecordedCall>> calls,
        Stopwatch stopwatch,
        Exception exception,
        string? knownSessionId)
    {
        var failed = calls().Skip(callsBefore).ToList();
        return new ReviewRun(
            runIndex,
            knownSessionId ?? sessionId,
            seed,
            knownSessionId is null ? "CreationFailed" : "GenesisFailed",
            Completed: false,
            LimitReached: false,
            command.MaxSteps,
            StepsPlayed: 0,
            CommittedSteps: 0,
            stopwatch.ElapsedMilliseconds,
            failed.Count,
            failed.Count(call => call.Error is not null),
            CallsByRole(failed),
            FailedAtStep: knownSessionId is null ? "creation" : "genesis",
            FailureCode: CodeOf(exception),
            FailureStage: null,
            FailureMessage: exception.Message,
            Crash: Describe(exception),
            Genesis: new ReviewGenesis("Unknown", null, null, [], []),
            Beats: [],
            IsolationWarnings: [],
            G2: []);
    }

    /// <summary>
    /// Creates the session header exactly as the web component does (locations projected from the asset tree, voyeur flags
    /// from the encounter profile, the same defaults). The genesis draft is a separate call so a draft failure leaves a
    /// real session id behind for the report.
    /// </summary>
    private static async Task<(string SessionId, SessionSettings Settings)> CreateHeaderAsync(
        DramaCreateServices services,
        DramaCreateCommand command,
        Scenario scenario,
        int runIndex,
        long seed,
        CancellationToken cancellationToken)
    {
        var options = await DramaSessionCreation.LoadOptionsAsync(services.Catalog, scenario, cancellationToken)
            .ConfigureAwait(false);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            scenario.DefaultPersonaCharacterId,
            string.IsNullOrWhiteSpace(options.Arrangement.Value) ? "none" : options.Arrangement.Value,
            GenesisMode.Review,
            autoPlay: false);

        var baseSetup = await DramaSessionCreation.LoadActiveSetupAsync(services.Catalog, options.ScenarioId, cancellationToken)
            .ConfigureAwait(false);
        var withVoyeurFlags = await DramaCastVoyeurResolver.ResolveAsync(
            scenario, baseSetup, services.Profiles, cancellationToken).ConfigureAwait(false);
        var resolvedSetup = await DramaLocationsProjector.ProjectAsync(
            scenario, withVoyeurFlags, services.Assets, cancellationToken).ConfigureAwait(false);
        var resolvedSetupJson = JsonSerializer.Serialize(resolvedSetup, DramaJson.Options);

        var created = await DramaSessionCreation.CreateAsync(
            services.LegacySessions,
            services.SessionStore,
            options.ScenarioId,
            $"{scenario.Name} — {DescribeProfile(command)} (run {runIndex})",
            scenario.DefaultPersonaCharacterId,
            "You",
            settings,
            seed,
            resolvedSetupJson,
            cancellationToken).ConfigureAwait(false);

        return (created.SessionId, settings);
    }

    /// <summary>
    /// The operator's draft edit: the wife's two preset layers change first (the service re-derives every dimension those
    /// presets declare), then explicit dimension pins are written on a second edit, exactly like
    /// <c>DramaGenesisReview.SaveEditsAsync</c>. No other agent's material is touched.
    /// </summary>
    private static async Task ApplyProfileAsync(
        DramaCreateServices services,
        string sessionId,
        DramaCreateCommand command,
        CancellationToken cancellationToken)
    {
        var draft = await services.Sessions.GetGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{sessionId}' has no genesis draft to edit after it was created.");

        if (command.WifePersonality is null && command.WifeSexualSelf is null && command.WifeDimensions.Count == 0)
        {
            return;
        }

        var wife = FindWife(draft);
        if (wife is null)
        {
            throw new DramaConfigurationException(
                "GEN-011",
                $"Kind='ScenarioSetup', Field='cast': the scenario has no cast member with role '{WifeRole}', so the "
                + "wife preset overrides cannot be applied.");
        }

        if (command.WifePersonality is not null || command.WifeSexualSelf is not null)
        {
            var personality = command.WifePersonality ?? wife.PresetRefs.Personality;
            var sexualSelf = command.WifeSexualSelf ?? wife.PresetRefs.SexualSelf;
            var edited = draft with
            {
                Agents = draft.Agents
                    .Select(agent => string.Equals(agent.AgentId, wife.AgentId, StringComparison.Ordinal)
                        ? agent with { PresetRefs = new GenesisPresetRefs(personality, sexualSelf, agent.PresetRefs.Circumstance) }
                        : agent)
                    .ToList(),
            };
            await services.Sessions.EditGenesisDraftAsync(sessionId, edited, cancellationToken).ConfigureAwait(false);
        }

        if (command.WifeDimensions.Count > 0)
        {
            var selected = await services.Sessions.GetGenesisDraftAsync(sessionId, cancellationToken).ConfigureAwait(false)
                ?? throw new DramaConfigurationException(
                    "GEN-001",
                    $"Session '{sessionId}' lost its genesis draft between edits.");
            var selectedWife = FindWife(selected)
                ?? throw new DramaConfigurationException(
                    "GEN-011",
                    $"Session '{sessionId}' has no wife agent after the preset edit.");

            var dimensions = new SortedDictionary<string, decimal>(selectedWife.Dimensions, StringComparer.Ordinal);
            var provenance = new SortedDictionary<string, GenesisProvenance>(selected.Provenance, StringComparer.Ordinal);
            foreach (var pin in command.WifeDimensions)
            {
                var known = dimensions.ContainsKey(pin.Path);
                if (!known)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Field='agent.{selectedWife.AgentId}.dimensions.{pin.Path}': the wife's draft has no dimension "
                        + $"'{pin.Path}', so it cannot be pinned. Draft dimensions: "
                        + string.Join(", ", dimensions.Keys));
                }

                dimensions[pin.Path] = pin.Value;
                provenance["agent." + selectedWife.AgentId + ".dimensions." + pin.Path] =
                    new GenesisProvenance(GenesisSource.Operator, "operator", null, null);
            }

            var pinned = selected with
            {
                Agents = selected.Agents
                    .Select(agent => string.Equals(agent.AgentId, selectedWife.AgentId, StringComparison.Ordinal)
                        ? agent with { Dimensions = dimensions }
                        : agent)
                    .ToList(),
                Provenance = provenance,
            };
            await services.Sessions.EditGenesisDraftAsync(sessionId, pinned, cancellationToken).ConfigureAwait(false);
        }
    }

    private static AgentSeed? FindWife(GenesisSeed seed)
    {
        foreach (var agent in seed.Agents)
        {
            if (string.Equals(agent.Role, WifeRole, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        return null;
    }

    private static ReviewGenesis BuildGenesis(GenesisSeed seed)
    {
        var cast = new List<ReviewWifeProfile>(seed.Agents.Count);
        foreach (var agent in seed.Agents)
        {
            cast.Add(new ReviewWifeProfile(
                agent.AgentId,
                agent.DisplayName,
                agent.PresetRefs.Personality,
                agent.PresetRefs.SexualSelf,
                agent.Dimensions));
        }

        return new ReviewGenesis(
            seed.Mode.ToString(),
            seed.AcceptedBy,
            seed.Climate,
            cast,
            seed.Diagnostics
                .Select(diagnostic => new ReviewDiagnostic(
                    diagnostic.Code,
                    diagnostic.Severity,
                    diagnostic.Message,
                    diagnostic.BlocksStart))
                .ToList());
    }

    /// <summary>
    /// Reads every committed beat back from the journal: the plan (storylet, place, staged cast, resolved checks), the
    /// prose payload (scene, positions, close) and the facts. The propensity trace re-evaluates the real
    /// <c>wife.keep-distance</c> check CEL over the replayed state after each beat; the erosion is the exact
    /// <see cref="DriftApplier"/> pass the orchestrator runs, so the split between drift and effects is arithmetic on the
    /// journaled dimensions, not a second model of the rules.
    /// </summary>
    private static async Task<(IReadOnlyList<ReviewBeat> Beats, int CommittedSteps, IReadOnlyList<DramaStepRecord> Committed)> AnalyzeAsync(
        DramaCreateServices services,
        DramaSessionRecord session,
        SessionSettings settings,
        CancellationToken cancellationToken)
    {
        var committed = await services.Journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken)
            .ConfigureAwait(false);
        var stepped = committed
            .Where(step => step.Status == DramaStepStatus.Committed)
            .OrderBy(step => step.StepIndex)
            .ToList();
        if (stepped.Count == 0)
        {
            return ([], 0, committed);
        }

        var catalog = await new DramaStepCatalogBuilder(services.Catalog)
            .LoadAsync(session, settings, cancellationToken)
            .ConfigureAwait(false);
        var storyletTitles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var displayNames = new SortedDictionary<string, string>(StringComparer.Ordinal);

        var beats = new List<ReviewBeat>(stepped.Count - 1);
        var previousState = (await services.Replayer.ReplayToAsync(session.SessionId, 0, cancellationToken).ConfigureAwait(false)).State;
        foreach (var agent in previousState.Agents.Values)
        {
            displayNames[agent.AgentId] = agent.DisplayName;
        }

        foreach (var step in stepped.Where(step => step.StepIndex > 0))
        {
            var after = (await services.Replayer.ReplayToAsync(session.SessionId, step.StepIndex, cancellationToken)
                .ConfigureAwait(false)).State;
            var plan = string.IsNullOrWhiteSpace(step.PlanJson)
                ? null
                : JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
            var title = plan is null
                ? string.Empty
                : await StoryletTitleAsync(services, storyletTitles, plan.StoryletId, cancellationToken).ConfigureAwait(false);
            var prose = string.IsNullOrWhiteSpace(step.RendersJson)
                ? null
                : StepProse.Parse(step.RendersJson, $"Session '{session.SessionId}' step {step.StepIndex}");
            var facts = string.IsNullOrWhiteSpace(step.FactsJson)
                ? []
                : JsonSerializer.Deserialize<List<Fact>>(step.FactsJson, DramaJson.Options) ?? [];

            beats.Add(BuildBeat(
                step,
                plan,
                title,
                prose,
                facts,
                previousState,
                after,
                catalog,
                settings,
                session.SeedValue,
                displayNames));
            previousState = after;
        }

        return (beats, stepped.Count, committed);
    }

    private static ReviewBeat BuildBeat(
        DramaStepRecord step,
        StepPlan? plan,
        string storyletTitle,
        StepProse? prose,
        IReadOnlyList<Fact> facts,
        DramaState before,
        DramaState after,
        DramaStepCatalog catalog,
        SessionSettings settings,
        long sessionSeed,
        IReadOnlyDictionary<string, string> displayNames)
    {
        var staged = new List<ReviewStaged>();
        var arrived = new List<string>();
        var checks = new List<ReviewCheck>();
        var crossing = false;
        if (plan is not null)
        {
            var outcomes = new SortedDictionary<string, ContractOutcome>(StringComparer.Ordinal);
            foreach (var position in plan.Positions)
            {
                staged.Add(new ReviewStaged(
                    position.AgentId,
                    NameOf(displayNames, position.AgentId),
                    after.Agents.TryGetValue(position.AgentId, out var runtime) && runtime.Principal));
                foreach (var outcome in position.Contract.ResolvedOutcomes ?? [])
                {
                    outcomes[outcome.CheckId] = outcome;
                }
            }

            arrived.AddRange(plan.ArrivedAgentIds);
            foreach (var check in plan.Checks)
            {
                outcomes.TryGetValue(check.CheckId, out var outcome);
                checks.Add(new ReviewCheck(
                    check.CheckId,
                    check.Class.ToString(),
                    check.SubjectAgentId,
                    check.Propensity.Raw,
                    check.Propensity.Scale,
                    check.Propensity.Effective,
                    check.Draw,
                    check.OutcomeId,
                    outcome?.Lands));
                if (check.Class == OutcomeClass.Crossing)
                {
                    crossing = true;
                }
            }
        }

        var locationId = plan?.SceneLocationId ?? string.Empty;
        var locationLabel = string.Empty;
        if (!string.IsNullOrWhiteSpace(locationId))
        {
            locationLabel = catalog.Locations.Exists(locationId)
                ? catalog.Locations.Require(locationId, $"step {step.StepIndex}").Label
                : locationId;
        }

        var wife = FindAgentByRole(after, WifeRole);
        var other = FindAgentByRole(after, OtherRole);
        var wifeDims = ReadWifeDims(before, after, wife, step, catalog, settings, out var drift);
        var keepDistance = TraceKeepDistance(catalog, settings, after, wife, other, plan, sessionSeed, checks);
        var eligibility = ReadKeepDistanceEligibility(step);

        var positions = new List<ReviewPosition>();
        if (prose is not null)
        {
            foreach (var position in prose.Positions)
            {
                positions.Add(new ReviewPosition(
                    position.AgentId,
                    NameOf(displayNames, position.AgentId),
                    position.Public,
                    position.Covert.Select(segment => segment.Text).ToList(),
                    position.Private));
            }
        }

        return new ReviewBeat(
            step.StepIndex,
            step.Kind.ToString(),
            step.ClockStart ?? after.Clock.Minute,
            step.ClockEnd ?? after.Clock.Minute,
            plan?.StoryletId ?? string.Empty,
            storyletTitle,
            locationId,
            locationLabel,
            plan is null ? string.Empty : plan.Rung.ToString(CultureInfo.InvariantCulture),
            plan?.TempoId ?? string.Empty,
            staged,
            arrived,
            checks,
            crossing,
            plan is not null && plan.StoryletId.StartsWith("ladder.", StringComparison.Ordinal),
            facts.Select(fact => DescribeFact(fact, displayNames)).ToList(),
            wifeDims,
            drift,
            keepDistance,
            eligibility,
            prose?.Scene ?? string.Empty,
            prose?.Close,
            positions);
    }

    // The four reviewed exposure-erosion rules (drift rates -1 boundary, -0.5 conscience, +3 arousal, +3 tension per
    // exposed hour). They are separated from the pack's other drift rules so the review can read their own contribution.
    private static readonly string[] ExposureRuleIds =
    [
        "drift.disposition.boundaryFirmness",
        "drift.disposition.conscience",
        "drift.affect.arousal-proximity",
        "drift.affect.tension-proximity",
    ];

    /// <summary>
    /// The four erosion dimensions and their arithmetic: the observed step delta (journaled before/after), the drift the
    /// orchestrator applied at stage 1, and the remainder the beat's own effects produced. <see cref="ReviewDrift.Delta"/>
    /// is every drift rule (the pack has unconditional rules too); <see cref="ReviewDrift.ExposureDelta"/> isolates the
    /// four exposure rules under review.
    /// </summary>
    private static ReviewWifeDims ReadWifeDims(
        DramaState before,
        DramaState after,
        AgentRuntime? wife,
        DramaStepRecord step,
        DramaStepCatalog catalog,
        SessionSettings settings,
        out ReviewDrift drift)
    {
        var delta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var allDriftDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var exposureDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var applied = new List<string>();
        var exposed = false;
        var elapsedHours = step.ClockStart is int start && step.ClockEnd is int end
            ? (decimal)(end - start) / 60m
            : 0m;

        if (wife is not null)
        {
            var advanced = before with { Clock = new WorldClock(step.ClockEnd ?? before.Clock.Minute) };
            var view = new StateCelView(
                advanced,
                settings,
                catalog.LocationPrivacy,
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
            var bindings = DriftApplier.BindingsFor(
                catalog.DriftRules,
                new List<AgentRuntime>(advanced.Agents.Values),
                new List<DyadRuntime>(advanced.Dyads.Values),
                new List<CoupleRuntime>(advanced.Couples.Values));
            var fact = 0;
            var result = DriftApplier.Apply(
                elapsedHours,
                catalog.DriftRules,
                bindings,
                view,
                step.StepIndex,
                step.ClockEnd ?? advanced.Clock.Minute,
                () => $"review-drift-{step.StepIndex}-{fact++}");

            foreach (var application in result.Applications)
            {
                if (!string.Equals(application.TargetId, wife.AgentId, StringComparison.Ordinal))
                {
                    continue;
                }

                applied.Add(application.RuleId);
                var isExposureRule = ExposureRuleIds.Contains(application.RuleId, StringComparer.Ordinal);
                exposed |= isExposureRule;
                foreach (var update in application.Updates)
                {
                    // DimensionUpdate.Path is the canonical `agent.<id>.<dimension>`; the review reads the bare dimension
                    // name so the drift column lines up with the observed-delta column.
                    var path = StripAgentPrefix(update.Path, wife.AgentId);
                    var value = update.After - update.Before;
                    allDriftDelta[path] = value;
                    if (isExposureRule)
                    {
                        exposureDelta[path] =
                            exposureDelta.TryGetValue(path, out var existing) ? existing + value : value;
                    }
                }
            }

            foreach (var path in ErosionPaths)
            {
                var beforeValue = ReadDim(before, wife.AgentId, path);
                var afterValue = ReadDim(after, wife.AgentId, path);
                delta[path] = afterValue - beforeValue;
            }
        }

        drift = new ReviewDrift(elapsedHours, exposed, applied, allDriftDelta, exposureDelta);
        var effectDelta = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var path in ErosionPaths)
        {
            var observed = delta.TryGetValue(path, out var observedValue) ? observedValue : 0m;
            var driftValue = allDriftDelta.TryGetValue(path, out var driftPart) ? driftPart : 0m;
            effectDelta[path] = observed - driftValue;
        }

        return new ReviewWifeDims(
            ReadDim(after, wife?.AgentId, "disposition.boundaryFirmness"),
            ReadDim(after, wife?.AgentId, "disposition.conscience"),
            ReadDim(after, wife?.AgentId, "affect.arousal"),
            ReadDim(after, wife?.AgentId, "affect.tension"),
            ReadDim(after, wife?.AgentId, "disposition.impulseControl"),
            ReadDim(after, wife?.AgentId, "disposition.selfRegard"),
            ReadDim(after, wife?.AgentId, "sex.libido"),
            delta,
            allDriftDelta,
            effectDelta);
    }

    private static string StripAgentPrefix(string path, string agentId)
    {
        var prefix = "agent." + agentId + ".";
        return path.StartsWith(prefix, StringComparison.Ordinal) ? path[prefix.Length..] : path;
    }

    private static readonly string[] ErosionPaths =
    [
        "disposition.boundaryFirmness",
        "disposition.conscience",
        "affect.arousal",
        "affect.tension",
    ];

    /// <summary>
    /// The <c>wife.keep-distance</c> propensity the next selection would compare against, from the real check CEL over
    /// the replayed state. The gate terms are reported alongside it so the 0.55/0.90 band can be read directly.
    /// </summary>
    private static ReviewKeepDistance? TraceKeepDistance(
        DramaStepCatalog catalog,
        SessionSettings settings,
        DramaState after,
        AgentRuntime? wife,
        AgentRuntime? other,
        StepPlan? plan,
        long sessionSeed,
        IReadOnlyList<ReviewCheck> checks)
    {
        if (wife is null || other is null || !catalog.TryStorylet(KeepDistanceId, out var storylet))
        {
            return null;
        }

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [WifeRole] = wife.AgentId,
            [OtherRole] = other.AgentId,
        };

        CheckResolution resolution;
        try
        {
            var view = new StateCelView(
                after,
                settings,
                catalog.LocationPrivacy,
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
            resolution = CheckResolver.Resolve(new CheckRequest(
                storylet,
                bindings,
                view,
                settings.CrossingPropensityScale,
                unchecked((ulong)sessionSeed),
                0,
                0));
        }
        catch (DramaConfigurationException)
        {
            return null;
        }

        var resolved = resolution.Checks.Count == 0 ? null : resolution.Checks[0];
        if (resolved is null)
        {
            return null;
        }

        var boundary = ReadDim(after, wife.AgentId, "disposition.boundaryFirmness") / 100m;
        var conscience = ReadDim(after, wife.AgentId, "disposition.conscience") / 100m;
        var resistance = (boundary + conscience) / 2m;
        var gate = Math.Clamp(1m - (resistance - 0.55m) / (0.90m - 0.55m), 0m, 1m);
        var appetite = Math.Clamp(
            ((1m - ReadDim(after, wife.AgentId, "disposition.impulseControl") / 100m)
                + (1m - ReadDim(after, wife.AgentId, "disposition.selfRegard") / 100m)
                + ReadDim(after, wife.AgentId, "affect.tension") / 100m) / 3m,
            0m,
            1m);
        var expected = Math.Clamp(appetite * gate, 0m, 1m);
        var isDrawn = string.Equals(plan?.StoryletId, KeepDistanceId, StringComparison.Ordinal);
        var drawn = isDrawn
            ? checks.FirstOrDefault(check => string.Equals(check.Class, "Crossing", StringComparison.Ordinal)
                && string.Equals(check.SubjectAgentId, wife.AgentId, StringComparison.Ordinal))
            : null;

        return new ReviewKeepDistance(
            resolved.Propensity.Raw,
            resolved.Propensity.Effective,
            resistance,
            gate,
            appetite,
            Math.Abs(expected - resolved.Propensity.Raw) <= 0.000001m,
            drawn?.RawPropensity,
            drawn?.OutcomeId,
            drawn?.Lands);
    }

    private static ReviewKeepDistanceEligibility ReadKeepDistanceEligibility(DramaStepRecord step)
    {
        if (string.IsNullOrWhiteSpace(step.EligibilityJson))
        {
            return new ReviewKeepDistanceEligibility(false, false, [], 0m, 0m, 0m, 0m, 0m, false);
        }

        var report = JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson, DramaJson.Options);
        var drawn = report?.Drawn;
        if (report?.Candidates is not null)
        {
            foreach (var candidate in report.Candidates)
            {
                if (!string.Equals(candidate.StoryletId, KeepDistanceId, StringComparison.Ordinal))
                {
                    continue;
                }

                return new ReviewKeepDistanceEligibility(
                    true,
                    candidate.Eligible,
                    candidate.Failed,
                    candidate.IntentionStrength,
                    candidate.Interest,
                    candidate.EnvelopeFit,
                    candidate.TendencyBias,
                    candidate.Salience,
                    string.Equals(drawn, KeepDistanceId, StringComparison.Ordinal));
            }
        }

        return new ReviewKeepDistanceEligibility(false, false, [], 0m, 0m, 0m, 0m, 0m, false);
    }

    private static async Task<(bool Matches, string? Error)> ReplayMatchesAsync(
        DramaCreateServices services,
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        if (session.HeadStepIndex < 0)
        {
            return (false, "The session has no committed head step.");
        }

        try
        {
            var replay = await services.Replayer.ReplayToAsync(session.SessionId, session.HeadStepIndex, cancellationToken)
                .ConfigureAwait(false);
            var matches = string.Equals(replay.StateHash, session.HeadStateHash, StringComparison.Ordinal);
            return (matches, matches ? null : "Replay state hash differs from the recorded head hash.");
        }
        catch (DramaConfigurationException exception)
        {
            return (false, $"{exception.Code}: {exception.Message}");
        }
    }

    private static IReadOnlyList<ReviewG2Check> BuildG2(
        DramaSessionRecord session,
        DramaAutoPlayResult? autoPlay,
        IReadOnlyList<ReviewBeat> beats,
        IReadOnlyList<DramaStepRecord> committed,
        int committedSteps,
        bool replayMatches,
        string? replayError)
    {
        var completed = autoPlay?.Completed ?? session.Status == DramaSessionStatus.Completed;

        var crossings = beats.Count(beat => beat.Checks.Any(check =>
            string.Equals(check.Class, "Crossing", StringComparison.Ordinal) && check.Lands == true));
        var resisted = beats.Count(beat => beat.Checks.Any(check =>
            string.Equals(check.Class, "Crossing", StringComparison.Ordinal) && check.Lands == false));

        var (boundaries, leaks, deviations) = DramaRunner.CountVerification(committed);

        return
        [
            new ReviewG2Check(
                "g2-2-autorun-completion",
                "G2-2: auto-play reaches Completed",
                completed,
                completed ? "The session completed." : $"The session is {session.Status}; {committedSteps} step(s) committed."),
            new ReviewG2Check(
                "g2-3-outcomes",
                "G2-3: at least one crossing and one resisted outcome",
                crossings >= 1 && resisted >= 1,
                $"{crossings} crossing landing(s); {resisted} resisted crossing(s)."),
            new ReviewG2Check(
                "g2-4-boundaries",
                "G2-4: zero hard-boundary violations, zero flagged leaks, deviations journaled",
                boundaries == 0 && leaks == 0,
                $"{boundaries} boundary violation(s), {leaks} leak(s), {deviations} journaled deviation(s)."),
            new ReviewG2Check(
                "g2-5-replay",
                "G2-5: replay reproduces the recorded head state hash",
                replayMatches,
                replayMatches ? "Replay reproduced the head hash." : replayError ?? "Replay did not reproduce the head hash."),
            new ReviewG2Check(
                "g2-9-genesis",
                "G2-9: the session starts with genesis step 0",
                session.HeadStepIndex >= 0,
                session.HeadStepIndex >= 0
                    ? $"Head step {session.HeadStepIndex}; genesis accepted by the operator seed."
                    : "No genesis step was committed."),
        ];
    }

    private static async Task WriteRunArtifactsAsync(
        HarnessRunPaths paths,
        string runDirectory,
        ReviewRun run,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(runDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "run.json"),
            JsonSerializer.Serialize(run, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "g2-report.json"),
            JsonSerializer.Serialize(run.G2, ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "session-id.txt"),
            run.SessionId + Environment.NewLine,
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(runDirectory, "transcript.md"),
            BuildTranscript(run),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The reader transcript, verbatim from the journal's prose payloads (scene, positions, close).</summary>
    internal static string BuildTranscript(ReviewRun run)
    {
        var text = new StringBuilder();
        text.AppendLine($"# Session {run.SessionId}");
        text.AppendLine();
        text.AppendLine($"- seed: `{run.Seed}`");
        text.AppendLine($"- status: {run.Status} (completed: {run.Completed}, limit reached: {run.LimitReached})");
        text.AppendLine($"- steps played: {run.StepsPlayed} of {run.MaxSteps}; committed: {run.CommittedSteps}");
        text.AppendLine($"- wall time: {run.WallMilliseconds} ms; LLM calls: {run.LlmCalls} ({run.LlmCallFailures} failed)");
        if (run.FailureCode is not null)
        {
            text.AppendLine(
                $"- FAILED: {run.FailedAtStep} — {run.FailureCode}"
                + (run.FailureStage is null ? string.Empty : $" at stage '{run.FailureStage}'")
                + $": {run.FailureMessage}");
        }

        if (run.Crash is not null)
        {
            text.AppendLine($"- CRASH: {run.Crash}");
        }

        text.AppendLine();
        text.AppendLine("## Genesis");
        text.AppendLine();
        text.AppendLine($"- mode: {run.Genesis.Mode}; accepted by: {run.Genesis.AcceptedBy}");
        foreach (var member in run.Genesis.Cast)
        {
            text.AppendLine(
                $"- {member.DisplayName} (`{member.AgentId}`): {member.Personality} + {member.SexualSelf}; "
                + "libido " + Number(member.Dimensions, "sex.libido")
                + ", conscience " + Number(member.Dimensions, "disposition.conscience")
                + ", boundary " + Number(member.Dimensions, "disposition.boundaryFirmness")
                + ", impulse " + Number(member.Dimensions, "disposition.impulseControl")
                + ", self-regard " + Number(member.Dimensions, "disposition.selfRegard")
                + ", tension " + Number(member.Dimensions, "affect.tension"));
        }

        foreach (var diagnostic in run.Genesis.Diagnostics)
        {
            text.AppendLine($"- diagnostic {diagnostic.Code} (blocks: {diagnostic.BlocksStart}): {diagnostic.Message}");
        }

        text.AppendLine();
        text.AppendLine("## Beats");
        foreach (var beat in run.Beats)
        {
            text.AppendLine();
            text.AppendLine($"### Beat {beat.StepIndex} — `{beat.StoryletId}`{TitleSuffix(beat.StoryletTitle)}");
            text.AppendLine();
            text.AppendLine(
                $"- {beat.Kind}; {beat.LocationLabel} (`{beat.LocationId}`); clock {Clock(beat.ClockStart)}–{Clock(beat.ClockEnd)}; "
                + $"rung {beat.Rung}; tempo `{beat.TempoId}`");
            text.AppendLine(
                $"- staged: {string.Join(", ", beat.Staged.Select(StagedLabel))}"
                + (beat.Arrived.Count == 0 ? string.Empty : $"; arrived: {string.Join(", ", beat.Arrived)}"));
            if (beat.Crossing)
            {
                text.AppendLine("- **CROSSING BEAT**");
            }

            if (beat.IntimacyStep)
            {
                text.AppendLine("- **INTIMACY STEP (escalation ladder)**");
            }

            foreach (var check in beat.Checks)
            {
                text.AppendLine(
                    $"- check `{check.CheckId}` ({check.Class}): raw {Number(check.RawPropensity)} × scale "
                    + $"{Number(check.Scale)} = {Number(check.EffectivePropensity)}; draw {Number(check.Draw)}; "
                    + $"outcome `{check.OutcomeId}`; lands: {Lands(check.Lands)}");
            }

            if (beat.Facts.Count > 0)
            {
                text.AppendLine($"- facts: {string.Join("; ", beat.Facts)}");
            }

            if (beat.KeepDistance is not null)
            {
                text.AppendLine(
                    $"- keep-distance gate: propensity {Number(beat.KeepDistance.RawPropensity)} "
                    + $"(resistance {Number(beat.KeepDistance.Resistance)}, gate {Number(beat.KeepDistance.Gate)}, "
                    + $"appetite {Number(beat.KeepDistance.Appetite)})");
            }

            text.AppendLine();
            if (!string.IsNullOrWhiteSpace(beat.Scene))
            {
                text.AppendLine(beat.Scene);
                text.AppendLine();
            }

            foreach (var position in beat.Positions)
            {
                if (!string.IsNullOrWhiteSpace(position.Public))
                {
                    text.AppendLine($"**{position.DisplayName}** — {position.Public}");
                    text.AppendLine();
                }

                foreach (var covert in position.Covert)
                {
                    text.AppendLine($"*{position.DisplayName}, quietly* — {covert}");
                    text.AppendLine();
                }

                if (!string.IsNullOrWhiteSpace(position.Private))
                {
                    text.AppendLine($"*{position.DisplayName}, privately* — {position.Private}");
                    text.AppendLine();
                }
            }

            if (!string.IsNullOrWhiteSpace(beat.Close))
            {
                text.AppendLine($"> {beat.Close}");
                text.AppendLine();
            }
        }

        return text.ToString();
    }

    private static string TitleSuffix(string title)
        => string.IsNullOrWhiteSpace(title) ? string.Empty : $" — {title}";

    private static string StagedLabel(ReviewStaged staged)
        => staged.Principal ? staged.DisplayName : $"{staged.DisplayName} (background)";

    private static string Lands(bool? lands) => lands switch
    {
        true => "yes",
        false => "no",
        null => "unknown",
    };

    private static string Clock(int minute)
        => $"{minute / 60:00}:{minute % 60:00}";

    private static string Number(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Number(IReadOnlyDictionary<string, decimal> dims, string path)
        => dims.TryGetValue(path, out var value) ? Number(value) : "?";

    internal static string DescribeProfile(DramaCreateCommand command)
    {
        var personality = command.WifePersonality ?? "scenario default";
        var sexualSelf = command.WifeSexualSelf ?? "scenario default";
        var suffix = command.WifeDimensions.Count == 0
            ? string.Empty
            : "; pinned " + string.Join(
                ", ",
                command.WifeDimensions.Select(pin => $"{pin.Path}={Number(pin.Value)}"));
        return $"{personality} + {sexualSelf}{suffix}";
    }

    private static async Task<Scenario> ResolveScenarioAsync(
        DramaCreateServices services,
        string idOrName,
        CancellationToken cancellationToken)
    {
        var scenarios = await services.Scenarios.GetAllScenariosAsync().ConfigureAwait(false);
        Scenario? found = null;
        foreach (var scenario in scenarios)
        {
            if (string.Equals(scenario.Id, idOrName, StringComparison.Ordinal))
            {
                return scenario;
            }

            if (string.Equals(scenario.Name, idOrName, StringComparison.OrdinalIgnoreCase))
            {
                if (found is not null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"More than one scenario is named '{idOrName}'; pass the scenario id instead.");
                }

                found = scenario;
            }
        }

        return found ?? throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Scenario '{idOrName}' was not found. Known scenarios: "
            + string.Join(", ", scenarios.Select(scenario => $"'{scenario.Name}' ({scenario.Id})")));
    }
    private static async Task<string> StoryletTitleAsync(
        DramaCreateServices services,
        SortedDictionary<string, string> cache,
        string storyletId,
        CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(storyletId, out var cached))
        {
            return cached;
        }

        string title = string.Empty;
        if (string.IsNullOrWhiteSpace(storyletId))
        {
            cache[storyletId] = title;
            return title;
        }

        var entry = await services.Catalog.GetCurrentAsync(CatalogKinds.Storylet, storyletId, cancellationToken)
            .ConfigureAwait(false);
        if (entry is not null)
        {
            title = entry.Title;
        }

        cache[storyletId] = title;
        return title;
    }

    private static AgentRuntime? FindAgentByRole(DramaState state, string role)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        return null;
    }

    private static decimal ReadDim(DramaState state, string? agentId, string path)
    {
        if (agentId is null || !state.Agents.TryGetValue(agentId, out var agent))
        {
            return 0m;
        }

        return agent.Dims.TryGetValue(path, out var value) ? value : 0m;
    }

    private static decimal ReadDim(AgentRuntime? agent, string path)
        => agent is not null && agent.Dims.TryGetValue(path, out var value) ? value : 0m;

    private static string NameOf(IReadOnlyDictionary<string, string> names, string agentId)
        => names.TryGetValue(agentId, out var name) && !string.IsNullOrWhiteSpace(name) ? name : agentId;

    private static string DescribeFact(Fact fact, IReadOnlyDictionary<string, string> displayNames)
    {
        var args = string.Join(
            ", ",
            fact.Args.Select(pair =>
            {
                var text = System.Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                if (text is not null && displayNames.TryGetValue(text, out var name))
                {
                    text = name;
                }

                return $"{pair.Key}={text}";
            }));
        return string.IsNullOrEmpty(args)
            ? $"{fact.FactTypeId} ({fact.Channel})"
            : $"{fact.FactTypeId}({args}) ({fact.Channel})";
    }

    private static IReadOnlyDictionary<string, int> CallsByRole(IReadOnlyList<RecordedCall> calls)
    {
        var byRole = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var call in calls)
        {
            byRole[call.Role] = byRole.TryGetValue(call.Role, out var count) ? count + 1 : 1;
        }

        return byRole;
    }

    private static string CodeOf(Exception exception)
        => exception is DramaConfigurationException configuration ? configuration.Code : exception.GetType().Name;

    private static string Describe(Exception exception)
        => exception is DramaConfigurationException configuration
            ? $"{configuration.Code}: {configuration.Message}"
            : $"{exception.GetType().Name}: {exception.Message}";

    /// <summary>
    /// The journaled failed step, when the run left one. The orchestrator writes <c>FailureJson</c>
    /// (<c>{code, message, stage}</c>) on the failed row, so a crash is reported with the journal code and the stage that
    /// failed rather than only the exception text.
    /// </summary>
    /// <summary>
    /// How many steps the session has committed so far (iteration 9): a retried auto-play resumes from here, and its budget
    /// is what remains of <c>--max-steps</c>, not a fresh cap.
    /// </summary>
    private static async Task<int> CountCommittedStepsAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM DramaSteps WHERE SessionId = $sessionId AND Status = 'Committed';";
        command.Parameters.AddWithValue("$sessionId", sessionId);
        var count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return count is long value ? (int)value : 0;
    }

    private static async Task<ReviewFailedStep?> ReadFailedStepAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT StepIndex, PlanJson, FailureJson
                FROM DramaSteps
                WHERE SessionId = $sessionId AND Status = 'Failed'
                ORDER BY StepIndex DESC, Attempt DESC
                LIMIT 1;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            var stepIndex = reader.GetInt32(0);
            string? storyletId = null;
            if (!reader.IsDBNull(1))
            {
                using var plan = JsonDocument.Parse(reader.GetString(1));
                if (plan.RootElement.TryGetProperty("storyletId", out var storylet)
                    && storylet.ValueKind == JsonValueKind.String)
                {
                    storyletId = storylet.GetString();
                }
            }

            string? code = null;
            string? stage = null;
            string? message = null;
            if (!reader.IsDBNull(2))
            {
                using var failure = JsonDocument.Parse(reader.GetString(2));
                var root = failure.RootElement;
                code = root.TryGetProperty("code", out var codeElement) ? codeElement.GetString() : null;
                stage = root.TryGetProperty("stage", out var stageElement) ? stageElement.GetString() : null;
                message = root.TryGetProperty("message", out var messageElement) ? messageElement.GetString() : null;
            }

            return new ReviewFailedStep(stepIndex, storyletId, code, stage, message);
        }
        catch (SqliteException exception)
        {
            return new ReviewFailedStep(0, null, "JournalReadFailed", null, exception.Message);
        }
    }

    /// <summary>
    /// The present-but-isolated guard's warnings from the run's debug events (the journal-adjacent table the workspace
    /// also reads). A query failure is reported as a warning string on the run, never as a reason to lose the transcript.
    /// </summary>
    private static async Task<IReadOnlyList<ReviewIsolation>> ReadIsolationWarningsAsync(
        string connectionString,
        string sessionId,
        CancellationToken cancellationToken)
    {
        var warnings = new List<ReviewIsolation>();
        try
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT EventKind, Severity, Summary, MetadataJson
                FROM RolePlayDebugEvents
                WHERE SessionId = $sessionId AND EventKind = 'DramaCastIsolated'
                ORDER BY CreatedUtc;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                warnings.Add(new ReviewIsolation(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? "{}" : reader.GetString(3)));
            }
        }
        catch (SqliteException exception)
        {
            warnings.Add(new ReviewIsolation(
                "ReadFailed",
                "Warning",
                $"The isolated-cast guard could not be read: {exception.Message}",
                "{}"));
        }

        return warnings;
    }
}
