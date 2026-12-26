using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.SessionHarness.Convert;
using DreamGenClone.SessionHarness.Drama;
using DreamGenClone.SessionHarness.Headless;
using DreamGenClone.SessionHarness.Legacy;
using DreamGenClone.SessionHarness.Reporting;
using DreamGenClone.SessionHarness.V1;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.SessionHarness;

/// <summary>
/// B-177/B-178 (S1): wires the <c>legacy</c> and <c>v1</c> commands to the runners. The live LLM execution happens on
/// the operator's main machine (O-17); this is the glue that makes those commands runnable there.
/// </summary>
internal static class HarnessCommands
{
    internal static async Task<int> RunLegacyAsync(string repoRoot, LegacyCommand command, CancellationToken cancellationToken)
    {
        var paths = HarnessRunPaths.Create(repoRoot, "legacy", command.Out);
        var workingDb = Path.Combine(paths.WorkingDir, "session.db");

        await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);
        var recipe = LegacyRecipeLoader.Load(File.ReadAllText(command.Recipe));

        using var host = new HarnessHostFactory(paths);
        var results = await LegacyRunner.RunAsync(host, recipe, command.Runs, command.MaxSteps, cancellationToken).ConfigureAwait(false);

        var aggregates = ComputeLegacyAggregates(results);
        var report = new HarnessReport(
            paths.RunId,
            "legacy",
            Environment.MachineName,
            DateTimeOffset.UtcNow,
            new Dictionary<string, string>
            {
                ["source-db"] = command.SourceDb,
                ["recipe"] = command.Recipe,
                ["runs"] = command.Runs.ToString(),
                ["max-steps"] = command.MaxSteps.ToString(),
            },
            results,
            aggregates);

        Directory.CreateDirectory(paths.TranscriptsDir);
        ReportWriter.WriteJson(report, paths.ReportJson);
        ReportWriter.WriteXlsx(report, paths.ReportXlsx);
        foreach (var run in results)
        {
            TranscriptWriter.Write(run, Path.Combine(paths.TranscriptsDir, $"run-{run.RunIndex}.md"));
        }

        Console.WriteLine($"legacy done: {results.Count} run(s) -> {paths.Root}");
        return 0;
    }

    internal static async Task<int> RunV1Async(string repoRoot, V1Command command, CancellationToken cancellationToken)
    {
        var paths = HarnessRunPaths.Create(repoRoot, "v1", command.Out);
        var workingDb = Path.Combine(paths.WorkingDir, "session.db");

        await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);
        var cases = V1FixtureLoader.Load(command.Fixtures).Where(c => command.Only is null || c.CaseId == command.Only).ToList();

        using var host = new HarnessHostFactory(paths);
        using var scope = host.Services.CreateScope();
        var completion = scope.ServiceProvider.GetRequiredService<ICompletionClient>();
        var resolution = scope.ServiceProvider.GetRequiredService<IModelResolutionService>();

        async Task<string> Render(V1Prompt prompt, CancellationToken ct)
        {
            var model = await resolution.ResolveAsync(AppFunction.RolePlayGeneration, cancellationToken: ct).ConfigureAwait(false);
            return await completion.GenerateAsync(prompt.System, prompt.User, model, ct).ConfigureAwait(false);
        }

        async Task<bool> Judge(V1RubricItem item, string text, CancellationToken ct)
        {
            var model = await resolution.ResolveAsync(AppFunction.RolePlayGeneration, cancellationToken: ct).ConfigureAwait(false);
            var raw = await completion.GenerateAsync(BuildJudgePrompt(item, text), model, ct).ConfigureAwait(false);
            return ParseJudgeVerdict(raw);
        }

        var result = await V1Runner.RunAsync(cases, command.Samples, Render, Judge, cancellationToken).ConfigureAwait(false);

        var aggregates = result.Cases.Select(V1Runner.Aggregate).ToList();
        var (passed, failures) = V1Verdict.Compute(aggregates, command.Samples);
        var report = new
        {
            runId = paths.RunId,
            command = "v1",
            machine = Environment.MachineName,
            startedUtc = DateTimeOffset.UtcNow,
            passed,
            failures,
            cases = aggregates,
            samples = result,
        };

        Directory.CreateDirectory(paths.Root);
        File.WriteAllText(paths.ReportJson, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

        Console.WriteLine($"v1 done: verdict={(passed ? "PASS" : "FAIL")} -> {paths.Root}");
        return passed ? 0 : 4;
    }

    internal static async Task<int> RunConvertAsync(ConvertCommand command, CancellationToken cancellationToken)
    {
        await ConvertRunner.RunAsync(command.SourceDb, command.Out, cancellationToken).ConfigureAwait(false);
        return 0;
    }

    /// <summary>
    /// Rebuilds the pack manifest from the directory (see <see cref="PackManifest"/>). The pack id comes from the
    /// existing pack.json unless the operator passes one.
    /// </summary>
    internal static async Task<int> RunPackManifestAsync(PackManifestCommand command, CancellationToken cancellationToken)
    {
        return await PackManifest.RunAsync(command.Dir, command.Version, command.PackId, cancellationToken)
            .ConfigureAwait(false);
    }

    internal static async Task<int> RunHeadlessAsync(HeadlessCommand command, CancellationToken cancellationToken)
    {
        var report = await HeadlessRunner.RunAsync(
            command.SourceDb,
            command.Recipe,
            command.Runs,
            command.MaxSteps,
            command.Seed,
            cancellationToken).ConfigureAwait(false);

        var options = new JsonSerializerOptions(DramaJson.Options) { WriteIndented = true };
        Console.WriteLine(JsonSerializer.Serialize(report, options));
        return 0;
    }

    /// <summary>
    /// B-170 T-S2-62: the <c>drama</c> command. It copies the source database, composes either the deterministic offline
    /// graph (<c>--scripted</c>) or the web container's real Drama services, auto-accepts genesis when the session is
    /// still in Genesis, auto-plays the requested number of runs, prints the G2 report JSON, and returns a non-zero exit
    /// when a run crashes, does not complete, or does not replay to its recorded head hash.
    /// </summary>
    internal static async Task<int> RunDramaAsync(
        string repoRoot,
        DramaCommand command,
        CancellationToken cancellationToken,
        TextWriter? output = null)
    {
        if (command is DramaSituationCommand situation)
        {
            return await RunDramaSituationAsync(repoRoot, situation, cancellationToken, output).ConfigureAwait(false);
        }

        if (command is DramaCompareCommand compare)
        {
            return await RunDramaCompareAsync(repoRoot, compare, cancellationToken, output).ConfigureAwait(false);
        }

        if (command.LiveFreshGenesis)
        {
            var freshPaths = HarnessRunPaths.Create(repoRoot, "drama-live-fresh", command.Out);
            var createCommand = new DramaCreateCommand(
                command.SourceDb,
                freshPaths.Root,
                Runs: 1,
                command.MaxSteps,
                command.Seed,
                command.Scenario!,
                WifePersonality: null,
                WifeSexualSelf: null,
                WifeDimensions: [],
                LiveFreshGenesis: true,
                AddedOthers: command.AddedOthers,
                RemovedOthers: command.RemovedOthers,
                ActorPresets: command.ActorPresets,
                Introductions: command.Introductions);
            return await RunDramaCreateAsync(repoRoot, createCommand, cancellationToken, output).ConfigureAwait(false);
        }

        var paths = HarnessRunPaths.Create(repoRoot, "drama", command.Out);
        if (command.LiveNewSession || command.LiveResume)
        {
            return await RunLiveDramaAsync(repoRoot, paths, command, output ?? Console.Out, cancellationToken)
                .ConfigureAwait(false);
        }

        var workingDb = Path.Combine(paths.WorkingDir, "session.db");

        await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);
        var connectionString = $"Data Source={workingDb};Pooling=False";

        if (command.Scripted)
        {
            var offline = DramaRunner.CreateOffline(connectionString);
            return await ExecuteDramaAsync(paths, offline, command, output, cancellationToken).ConfigureAwait(false);
        }

        using var host = new HarnessHostFactory(paths);
        host.VerifyWorkingConnectionString();
        using var scope = host.Services.CreateScope();
        var live = DramaRunner.CreateLive(scope.ServiceProvider);
        return await ExecuteDramaAsync(paths, live, command, output, cancellationToken).ConfigureAwait(false);
    }

    private static string RequireLiveDevelopmentDatabase(string repoRoot, string sourceDb)
    {
        var databasePath = Path.GetFullPath(sourceDb);
        var developmentDatabase = Path.GetFullPath(Path.Combine(repoRoot, "DreamGenClone.Web", "data", "dreamgenclone.dev.db"));
        if (!string.Equals(databasePath, developmentDatabase, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(databasePath))
        {
            throw new InvalidOperationException("Live mode requires the existing DreamGenClone.Web development database.");
        }

        return databasePath;
    }

    private static async Task<int> RunLiveDramaAsync(
        string repoRoot,
        HarnessRunPaths paths,
        DramaCommand command,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (command.LiveNewSession == command.LiveResume || command.Scripted || command.Runs != 1 || command.MaxSteps is < 1 or > 40)
        {
            throw new InvalidOperationException("Live mode requires one unscripted run of at most 40 steps.");
        }

        var databasePath = Path.GetFullPath(command.SourceDb);
        var developmentDatabase = Path.GetFullPath(Path.Combine(repoRoot, "DreamGenClone.Web", "data", "dreamgenclone.dev.db"));
        if (!string.Equals(databasePath, developmentDatabase, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(databasePath))
        {
            throw new InvalidOperationException("Live mode requires the existing DreamGenClone.Web development database.");
        }

        using var host = new HarnessHostFactory(paths, databasePath);
        host.VerifyWorkingConnectionString();
        using var scope = host.Services.CreateScope();
        var services = DramaRunner.CreateLive(scope.ServiceProvider);
        var sessionId = command.Session;
        if (command.LiveNewSession)
        {
            sessionId = await CreateLiveSessionAsync(services, command.Session, paths, output, cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            await ValidateLiveResumeAsync(services, sessionId, command.MaxSteps, cancellationToken).ConfigureAwait(false);
            output.WriteLine($"Continuing live Drama session {sessionId}.");
        }
        return await ExecuteDramaAsync(
            paths, services, command with { Session = sessionId }, output, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task ValidateLiveResumeAsync(
        DramaHarnessServices services,
        string sessionId,
        int maxSteps,
        CancellationToken cancellationToken)
    {
        var header = await services.LegacySessions.LoadRolePlaySessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Live harness session '{sessionId}' has no role-play header.");
        var session = await services.SessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Live harness session '{sessionId}' does not exist.");
        var seed = await services.SessionStore.GetSeedAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Live harness session '{sessionId}' has no genesis seed.");
        // Live resume accepts two session shapes:
        // - derived: created by CreateLiveSessionAsync (parent linkage set on both header and seed)
        // - self-origin: created by --live-fresh-genesis (no parent, no derivation; the session IS the origin)
        var linked = !string.IsNullOrWhiteSpace(header.ParentSessionId)
            && string.Equals(header.ParentSessionId, seed.DerivedFromSessionId, StringComparison.Ordinal);
        var selfOrigin = string.IsNullOrWhiteSpace(header.ParentSessionId)
            && string.IsNullOrWhiteSpace(seed.DerivedFromSessionId);
        if (header.EngineKind != RolePlayEngineKind.Drama
            || !header.Title.StartsWith("Drama harness - ", StringComparison.Ordinal)
            || (!linked && !selfOrigin)
            || seed.Status != GenesisSeedStatus.Accepted)
        {
            throw new InvalidOperationException($"Session '{sessionId}' is not an accepted live harness session.");
        }

        if (session.Status is not (DramaSessionStatus.Ready or DramaSessionStatus.Running)
            || session.HeadStepIndex < 0
            || session.ProjectionStepIndex != session.HeadStepIndex)
        {
            throw new InvalidOperationException(
                $"Live harness session '{sessionId}' cannot continue: status {session.Status}, head {session.HeadStepIndex}, projection {session.ProjectionStepIndex}.");
        }

        if (maxSteps < 1 || maxSteps > 40 - session.HeadStepIndex)
        {
            throw new InvalidOperationException(
                $"Live harness session '{sessionId}' is at beat {session.HeadStepIndex}; {maxSteps} additional beats exceeds the 40-beat limit.");
        }
    }

    internal static async Task<string> CreateLiveSessionAsync(
        DramaHarnessServices services,
        string sourceSessionId,
        HarnessRunPaths paths,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var source = await services.LegacySessions.LoadRolePlaySessionAsync(sourceSessionId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Source session '{sourceSessionId}' has no role-play header.");
        if (source.EngineKind != RolePlayEngineKind.Drama)
        {
            throw new InvalidOperationException($"Source session '{sourceSessionId}' is not a Drama session.");
        }
        var sourceDrama = await services.SessionStore.GetSessionAsync(sourceSessionId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Source session '{sourceSessionId}' has no Drama session record.");

        var sessionId = Guid.NewGuid().ToString();
        output.WriteLine($"Creating live Drama session {sessionId} from {sourceSessionId}.");
        await services.Sessions.PinGenesisAsync(
            sourceSessionId, sessionId, DramaSessionCreation.NewSeedValue(), cancellationToken).ConfigureAwait(false);
        await services.LegacySessions.SaveRolePlaySessionAsync(
            new RolePlaySession
            {
                Id = sessionId,
                Title = $"Drama harness - {source.Title}",
                EngineKind = RolePlayEngineKind.Drama,
                ScenarioId = source.ScenarioId,
                Status = RolePlaySessionStatus.InProgress,
                ParentSessionId = sourceSessionId,
                PersonaName = source.PersonaName,
                PersonaCharacterId = source.PersonaCharacterId,
                SceneImageProductionSchemaGeneration = source.SceneImageProductionSchemaGeneration,
            },
            cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(paths.Root);
        await File.WriteAllTextAsync(Path.Combine(paths.Root, "session-id.txt"), sessionId, cancellationToken)
            .ConfigureAwait(false);
        output.WriteLine($"Live session: /drama/session/{sessionId}");
        output.WriteLine("Re-pinning the new session using the app's active-catalog operation.");
        var repinned = await services.Sessions.RepinAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (!JsonNode.DeepEquals(
                JsonNode.Parse(sourceDrama.PinnedCatalogJson),
                JsonSerializer.SerializeToNode(repinned.PinnedCatalog, DramaJson.Options)))
        {
            throw new InvalidOperationException(
                $"The active catalog for new session '{sessionId}' differs from source session '{sourceSessionId}'; "
                + "the session was not played.");
        }
        return sessionId;
    }

    /// <summary>
    /// The <c>drama-create</c> command. It copies the source database, composes the web container's real Drama services,
    /// and lets <see cref="DramaCreateRunner"/> create, edit, accept, and auto-play the sessions; the live completion
    /// client and its call log come from the same <see cref="HarnessHostFactory"/> the <c>drama</c> command uses.
    /// </summary>
    internal static async Task<int> RunDramaCreateAsync(
        string repoRoot,
        DramaCreateCommand command,
        CancellationToken cancellationToken,
        TextWriter? output = null)
    {
        var writer = output is not null ? output : Console.Out;
        var paths = HarnessRunPaths.Create(repoRoot, "drama-create", command.Out);

        if (command.LiveFreshGenesis)
        {
            if (command.Runs != 1 || command.MaxSteps is < 1 or > 40)
            {
                throw new InvalidOperationException("Live fresh-genesis mode requires one run of at most 40 steps.");
            }

            if (command.StoryletPins is { Count: > 0 })
            {
                throw new InvalidOperationException("Live fresh-genesis mode forbids --pin-storylet (I-18: no scripted arcs).");
            }

            var liveDb = RequireLiveDevelopmentDatabase(repoRoot, command.SourceDb);
            using var liveHost = new HarnessHostFactory(paths, liveDb);
            liveHost.VerifyWorkingConnectionString();
            using var liveScope = liveHost.Services.CreateScope();
            var liveServices = DramaCreateRunner.CreateLive(liveScope.ServiceProvider);
            return await DramaCreateRunner.RunAsync(
                liveServices,
                command,
                paths,
                () => liveHost.Calls,
                writer,
                cancellationToken).ConfigureAwait(false);
        }

        var workingDb = Path.Combine(paths.WorkingDir, "session.db");
        await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);

        using var host = new HarnessHostFactory(paths);
        host.VerifyWorkingConnectionString();
        using var scope = host.Services.CreateScope();
        var services = DramaCreateRunner.CreateLive(scope.ServiceProvider);
        return await DramaCreateRunner.RunAsync(
            services,
            command,
            paths,
            () => host.Calls,
            writer,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// D-527 Phase 7 Slice 7B (Handoff 09 §5.4, I-18): executes one named non-scripted situation profile (either
    /// fresh-genesis or pinned-genesis regression) and writes <c>situation-evaluation.json</c> +
    /// <c>situation-evaluation.md</c> with verdict <c>Pass</c>, <c>Fail</c>, or <c>Inconclusive</c>.
    /// </summary>
    internal static async Task<int> RunDramaSituationAsync(
        string repoRoot,
        DramaSituationCommand command,
        CancellationToken cancellationToken,
        TextWriter? output = null)
    {
        var writer = output is not null ? output : Console.Out;
        var profile = SituationHarnessEvaluator.RequireProfile(command.CaseId);
        if (command.Scripted && command.Live)
        {
            throw new InvalidOperationException("--live and --scripted cannot be combined.");
        }

        if (command.Scripted && !profile.IsPinnedGenesisRegression)
        {
            throw new InvalidOperationException(
                $"Option '--scripted' is only supported for '{SituationHarnessEvaluator.CasePinnedGenesisRegression}'; "
                + $"fresh-genesis situation '{command.CaseId}' requires live LLM genesis creation and cannot run with '--scripted'.");
        }

        var paths = HarnessRunPaths.Create(repoRoot, "drama-situation", command.Out);

        if (profile.IsPinnedGenesisRegression && command.Scripted)
        {
            var scriptedWorkingDb = Path.Combine(paths.WorkingDir, "session.db");
            await WorkingDatabase.CreateAsync(command.SourceDb, scriptedWorkingDb, cancellationToken).ConfigureAwait(false);
            var connectionString = $"Data Source={scriptedWorkingDb};Pooling=False";
            var offlineServices = DramaRunner.CreateOffline(connectionString);

            var sessionId = Guid.NewGuid().ToString();
            var baselineHash = await ComputeBaselinePinnedStep0HashAsync(
                offlineServices.Replayer,
                offlineServices.Journal,
                command.Session,
                sessionId,
                cancellationToken).ConfigureAwait(false);
            var seedVal = command.Seed is long s ? s : DramaSessionCreation.NewSeedValue();
            await offlineServices.Sessions.PinGenesisAsync(command.Session, sessionId, seedVal, cancellationToken)
                .ConfigureAwait(false);
            var sourceHeader = await offlineServices.LegacySessions.LoadRolePlaySessionAsync(command.Session, cancellationToken)
                .ConfigureAwait(false);
            if (sourceHeader is not null)
            {
                await offlineServices.LegacySessions.SaveRolePlaySessionAsync(
                    new RolePlaySession
                    {
                        Id = sessionId,
                        Title = $"Drama situation - {command.CaseId}",
                        EngineKind = RolePlayEngineKind.Drama,
                        ScenarioId = sourceHeader.ScenarioId,
                        Status = RolePlaySessionStatus.InProgress,
                        ParentSessionId = command.Session,
                        PersonaName = sourceHeader.PersonaName,
                        PersonaCharacterId = sourceHeader.PersonaCharacterId,
                        SceneImageProductionSchemaGeneration = sourceHeader.SceneImageProductionSchemaGeneration,
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            var dramaReport = await DramaRunner.RunAsync(
                offlineServices,
                sessionId,
                runs: 1,
                command.MaxSteps,
                scripted: true,
                paths.RunId,
                cancellationToken).ConfigureAwait(false);
            var run0 = dramaReport.Runs[0];
            var offlineEvaluation = await SituationHarnessEvaluator.EvaluateSessionAsync(
                command.CaseId,
                offlineServices.SessionStore,
                offlineServices.Journal,
                offlineServices.Replayer,
                sessionId,
                genesisValidation: null,
                baselineStep0StateHash: baselineHash,
                failureCode: run0.FailureCode,
                crash: run0.Error,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            await SituationHarnessEvaluator.WriteArtifactsAsync(paths.Root, offlineEvaluation, cancellationToken)
                .ConfigureAwait(false);
            writer.WriteLine(offlineEvaluation.Summary);
            writer.WriteLine($"situation evaluation: {Path.Combine(paths.Root, "situation-evaluation.json")}");

            return offlineEvaluation.Verdict switch
            {
                SituationVerdict.Pass => 0,
                SituationVerdict.Inconclusive => 2,
                _ => 4,
            };
        }

        string? liveDb = null;
        if (command.Live)
        {
            if (command.MaxSteps is < 1 or > 40)
            {
                throw new InvalidOperationException("Live situation mode requires unscripted execution of at most 40 steps.");
            }

            liveDb = RequireLiveDevelopmentDatabase(repoRoot, command.SourceDb);
        }
        else
        {
            var workingDb = Path.Combine(paths.WorkingDir, "session.db");
            await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);
        }

        using var host = new HarnessHostFactory(paths, liveDb);
        host.VerifyWorkingConnectionString();
        using var scope = host.Services.CreateScope();
        var services = DramaCreateRunner.CreateLive(scope.ServiceProvider);

        SituationEvaluationResult evaluation;
        if (profile.IsPinnedGenesisRegression)
        {
            var harnessServices = DramaRunner.CreateLive(scope.ServiceProvider);

            string sessionId;
            if (command.Live)
            {
                sessionId = await CreateLiveSessionAsync(harnessServices, command.Session, paths, writer, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                sessionId = Guid.NewGuid().ToString();
                var seedVal = command.Seed is long s ? s : DramaSessionCreation.NewSeedValue();
                await services.Sessions.PinGenesisAsync(command.Session, sessionId, seedVal, cancellationToken)
                    .ConfigureAwait(false);
                var sourceHeader = await services.LegacySessions.LoadRolePlaySessionAsync(command.Session, cancellationToken)
                    .ConfigureAwait(false);
                if (sourceHeader is not null)
                {
                    await services.LegacySessions.SaveRolePlaySessionAsync(
                        new RolePlaySession
                        {
                            Id = sessionId,
                            Title = $"Drama situation - {command.CaseId}",
                            EngineKind = RolePlayEngineKind.Drama,
                            ScenarioId = sourceHeader.ScenarioId,
                            Status = RolePlaySessionStatus.InProgress,
                            ParentSessionId = command.Session,
                            PersonaName = sourceHeader.PersonaName,
                            PersonaCharacterId = sourceHeader.PersonaCharacterId,
                            SceneImageProductionSchemaGeneration = sourceHeader.SceneImageProductionSchemaGeneration,
                        },
                        cancellationToken).ConfigureAwait(false);
                }
            }

            var baselineHash = await ComputeBaselinePinnedStep0HashAsync(
                services.Replayer,
                services.Journal,
                command.Session,
                sessionId,
                cancellationToken).ConfigureAwait(false);

            var dramaReport = await DramaRunner.RunAsync(
                harnessServices,
                sessionId,
                runs: 1,
                command.MaxSteps,
                scripted: false,
                paths.RunId,
                cancellationToken).ConfigureAwait(false);
            var run0 = dramaReport.Runs[0];
            evaluation = await SituationHarnessEvaluator.EvaluateSessionAsync(
                command.CaseId,
                services,
                sessionId,
                genesisValidation: null,
                baselineStep0StateHash: baselineHash,
                failureCode: run0.FailureCode,
                crash: run0.Error,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var mergedPresets = MergeSituationPresets(profile.ActorPresets, command.ActorPresets);
            var scenarioName = !string.IsNullOrWhiteSpace(command.Scenario) ? command.Scenario! : profile.DefaultScenario;

            var createCmd = new DramaCreateCommand(
                command.SourceDb,
                paths.Root,
                Runs: 1,
                command.MaxSteps,
                command.Seed,
                scenarioName,
                WifePersonality: null,
                WifeSexualSelf: null,
                WifeDimensions: [],
                LiveFreshGenesis: command.Live,
                AddedOthers: command.AddedOthers,
                RemovedOthers: command.RemovedOthers,
                ActorPresets: mergedPresets,
                Introductions: command.Introductions);

            var report = await DramaCreateRunner.RunAndReturnReportAsync(
                services, createCmd, paths, () => host.Calls, writer, cancellationToken).ConfigureAwait(false);
            var run0 = report.Runs[0];

            if (string.Equals(run0.SessionId, "unknown", StringComparison.Ordinal))
            {
                evaluation = new SituationEvaluationResult(
                    command.CaseId,
                    run0.SessionId,
                    SituationVerdict.Fail,
                    $"{command.CaseId}: FAIL — session creation failed ({run0.FailureCode}: {run0.FailureMessage}).",
                    [new SituationCheckEvidence("inv.creation", SituationVerdict.Fail, run0.FailureMessage ?? run0.Crash ?? "Creation failed.")],
                    [$"Creation error: {run0.Crash ?? run0.FailureMessage}"],
                    run0.GenesisValidation);
            }
            else
            {
                evaluation = await SituationHarnessEvaluator.EvaluateSessionAsync(
                    command.CaseId,
                    services,
                    run0.SessionId,
                    genesisValidation: run0.GenesisValidation,
                    baselineStep0StateHash: null,
                    failureCode: run0.FailureCode,
                    crash: run0.Crash,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }
        }

        await SituationHarnessEvaluator.WriteArtifactsAsync(paths.Root, evaluation, cancellationToken)
            .ConfigureAwait(false);
        writer.WriteLine(evaluation.Summary);
        writer.WriteLine($"situation evaluation: {Path.Combine(paths.Root, "situation-evaluation.json")}");

        return evaluation.Verdict switch
        {
            SituationVerdict.Pass => 0,
            SituationVerdict.Inconclusive => 2,
            _ => 4,
        };
    }

    /// <summary>
    /// D-527 Phase 7 Slice 7B (Handoff 09 §5.5, DQ-17=A): executes paired A-vs-B preset-sensitivity comparison on one
    /// shared database/host and writes <c>comparison.json</c> + <c>comparison.md</c>.
    /// </summary>
    internal static async Task<int> RunDramaCompareAsync(
        string repoRoot,
        DramaCompareCommand command,
        CancellationToken cancellationToken,
        TextWriter? output = null)
    {
        var writer = output is not null ? output : Console.Out;
        if (command.Scripted)
        {
            throw new InvalidOperationException(
                "Option '--scripted' is not supported on 'drama-compare'; paired A-vs-B comparison creates fresh genesis via live LLM.");
        }

        var paths = HarnessRunPaths.Create(repoRoot, "drama-compare", command.Out);

        string? liveDb = null;
        if (command.Live)
        {
            if (command.MaxSteps is < 1 or > 40)
            {
                throw new InvalidOperationException("Live comparison mode requires unscripted execution of at most 40 steps per run.");
            }

            liveDb = RequireLiveDevelopmentDatabase(repoRoot, command.SourceDb);
        }
        else
        {
            var workingDb = Path.Combine(paths.WorkingDir, "session.db");
            await WorkingDatabase.CreateAsync(command.SourceDb, workingDb, cancellationToken).ConfigureAwait(false);
        }

        using var host = new HarnessHostFactory(paths, liveDb);
        host.VerifyWorkingConnectionString();
        using var scope = host.Services.CreateScope();
        var services = DramaCreateRunner.CreateLive(scope.ServiceProvider);

        return await DramaComparisonRunner.RunAsync(
            services,
            command,
            paths,
            () => host.Calls,
            writer,
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string?> ComputeBaselinePinnedStep0HashAsync(
        DreamGenClone.Web.Application.RolePlay.Drama.Journal.DramaReplayer replayer,
        IDramaJournalStore journal,
        string sourceSessionId,
        string pinnedSessionId,
        CancellationToken cancellationToken)
    {
        var sourceSteps = await journal.LoadCommittedStepsAsync(sourceSessionId, cancellationToken)
            .ConfigureAwait(false);
        if (!sourceSteps.Any(s => s.StepIndex == 0))
        {
            return null;
        }

        var sourceState0 = await replayer.ReplayToAsync(sourceSessionId, 0, cancellationToken)
            .ConfigureAwait(false);
        return StateHasher.Compute(sourceState0.State with { SessionId = pinnedSessionId });
    }

    private static IReadOnlyList<DramaActorPresetSpec> MergeSituationPresets(
        IReadOnlyList<DramaActorPresetSpec> profilePresets,
        IReadOnlyList<DramaActorPresetSpec>? overrides)
    {
        var byTarget = new Dictionary<string, DramaActorPresetSpec>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        foreach (var preset in profilePresets)
        {
            byTarget[preset.Target] = preset;
            order.Add(preset.Target);
        }

        if (overrides is not null)
        {
            foreach (var ov in overrides)
            {
                if (!byTarget.ContainsKey(ov.Target))
                {
                    order.Add(ov.Target);
                }

                byTarget[ov.Target] = ov;
            }
        }

        return order.Select(target => byTarget[target]).ToList();
    }

    private static async Task<int> ExecuteDramaAsync(
        HarnessRunPaths paths,
        DramaHarnessServices services,
        DramaCommand command,
        TextWriter? output,
        CancellationToken cancellationToken)
    {
        var report = await DramaRunner.RunAsync(
            services,
            command.Session,
            command.Runs,
            command.MaxSteps,
            command.Scripted,
            paths.RunId,
            cancellationToken).ConfigureAwait(false);

        var json = JsonSerializer.Serialize(report, DramaHarnessReport.JsonOptions);
        Directory.CreateDirectory(paths.Root);
        await File.WriteAllTextAsync(paths.ReportJson, json, cancellationToken).ConfigureAwait(false);
        (output ?? Console.Out).WriteLine(json);

        return report.Runs.All(run =>
            !run.Crashed && run.FailureCode is null && run.ReplayMatches
            && (run.Completed || ((command.LiveNewSession || command.LiveResume) && run.Steps == command.MaxSteps))) ? 0 : 4;
    }

    private static IReadOnlyDictionary<string, double> ComputeLegacyAggregates(IReadOnlyList<LegacyRunResult> results)
    {
        var allCalls = results.SelectMany(r => r.Calls).ToList();
        var byRole = allCalls.GroupBy(c => c.Role).ToDictionary(g => g.Key, g => g.Select(c => c.DurationMs).OrderBy(v => v).ToList());

        var aggregates = new Dictionary<string, double>();
        foreach (var (role, durations) in byRole)
        {
            if (durations.Count == 0)
            {
                continue;
            }

            aggregates[$"{role}:latency-p50"] = MetricsCalculator.Percentile(durations, 0.50);
            aggregates[$"{role}:latency-p95"] = MetricsCalculator.Percentile(durations, 0.95);
        }

        aggregates["diversity"] = MetricsCalculator.Diversity(
            results.Select(r => (IReadOnlyList<string>)r.PhaseSequence).ToList());
        return aggregates;
    }

    private static string BuildJudgePrompt(V1RubricItem item, string text)
        => $"{File.ReadAllText(Path.Combine(HarnessRunPaths.FindRepositoryRoot(), "tools", "drama-v1", "prompts", "judge.md"))}\n\nRubric item: id='{item.Id}' question='{item.Question}' expected='{item.Expected}'.\n\nRendered output to judge:\n{text}";

    private static bool ParseJudgeVerdict(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return false;
        }

        using var doc = JsonDocument.Parse(raw[start..(end + 1)]);
        var verdict = doc.RootElement.GetProperty("verdict").GetString();
        return string.Equals(verdict, "yes", StringComparison.OrdinalIgnoreCase);
    }
}
