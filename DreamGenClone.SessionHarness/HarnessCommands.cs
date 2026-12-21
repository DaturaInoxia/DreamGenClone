using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.SessionHarness.Convert;
using DreamGenClone.SessionHarness.Drama;
using DreamGenClone.SessionHarness.Headless;
using DreamGenClone.SessionHarness.Legacy;
using DreamGenClone.SessionHarness.Reporting;
using DreamGenClone.SessionHarness.V1;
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
        var paths = HarnessRunPaths.Create(repoRoot, "drama", command.Out);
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
        var paths = HarnessRunPaths.Create(repoRoot, "drama-create", command.Out);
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
            output ?? Console.Out,
            cancellationToken).ConfigureAwait(false);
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

        return report.Runs.All(run => run.Completed && !run.Crashed && run.ReplayMatches) ? 0 : 4;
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
