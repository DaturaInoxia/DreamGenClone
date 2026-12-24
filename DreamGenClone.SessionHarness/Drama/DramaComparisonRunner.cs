using System.Globalization;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.SessionHarness.Recording;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>Verdict of a paired A-vs-B preset-sensitivity comparison (Handoff 09 §5.5, DQ-17=A).</summary>
internal enum ComparisonVerdict
{
    Pass,
    Fail,
    Inconclusive,
}

/// <summary>One numeric dimension difference between Run A and Run B.</summary>
internal sealed record ComparisonDimensionDelta(string Path, decimal ValueA, decimal ValueB, decimal Delta);

/// <summary>One directed dyad's attraction/relationship L1 delta between Run A and Run B at step 0.</summary>
internal sealed record ComparisonDyadDelta(
    string DyadKey,
    string? OriginA,
    string? OriginB,
    decimal VectorL1Delta,
    IReadOnlyList<ComparisonDimensionDelta> DimensionDeltas);

/// <summary>Step-0 genesis diff: flipped-actor preset &amp; dimension delta, unflipped-actor stream isolation, dyad deltas.</summary>
internal sealed record ComparisonGenesisDiff(
    string FlippedAgentId,
    string FlippedRole,
    GenesisPresetRefs PresetsA,
    GenesisPresetRefs PresetsB,
    decimal FlippedActorDimensionL1,
    IReadOnlyList<ComparisonDimensionDelta> FlippedActorDimensionDeltas,
    IReadOnlyDictionary<string, decimal> UnflippedActorDrift,
    IReadOnlyList<ComparisonDyadDelta> DyadAttractionDeltas);

internal sealed record ComparisonStoryletDiff(
    int StepIndex,
    string? StoryletA,
    string? StoryletB,
    bool BindingsDiffer);

internal sealed record ComparisonDisplayWitnessDiff(
    int StepIndex,
    decimal? PropensityA,
    string? PerceptionA,
    string? KnowledgeA,
    string? ResponseA,
    decimal? PropensityB,
    string? PerceptionB,
    string? KnowledgeB,
    string? ResponseB);

internal sealed record ComparisonExposureRiskDiff(
    int StepIndex,
    int? WifeScoreA,
    int? ActorCapA,
    int? HusbandCapA,
    int? WifeScoreB,
    int? ActorCapB,
    int? HusbandCapB);

internal sealed record ComparisonAgentUtilityDiff(
    int StepIndex,
    string AgentId,
    string? StoryletA,
    decimal? UtilityA,
    string? StoryletB,
    decimal? UtilityB);

/// <summary>Beat-by-beat decision diff between Run A and Run B.</summary>
internal sealed record ComparisonDecisionDiff(
    int? FirstDifferingStepIndex,
    int StepsCountA,
    int StepsCountB,
    bool FlippedChannelExercised,
    bool DecisionsIdentical,
    IReadOnlyList<ComparisonStoryletDiff> StoryletDiffs,
    IReadOnlyList<ComparisonDisplayWitnessDiff> DisplayWitnessDiffs,
    IReadOnlyList<ComparisonExposureRiskDiff> ExposureRiskDiffs,
    IReadOnlyList<ComparisonAgentUtilityDiff> AgentPolicyUtilityDiffs);

/// <summary>End-state diff across all agents and committed fact types.</summary>
internal sealed record ComparisonEndStateDiff(
    IReadOnlyDictionary<string, decimal> PerAgentDimensionL1,
    IReadOnlyDictionary<string, int> FactTypeDeltas);

/// <summary>Complete structured output written to <c>comparison.json</c> and <c>comparison.md</c>.</summary>
internal sealed record DramaComparisonReport(
    string Scenario,
    long Seed,
    int MaxSteps,
    string FlippedActorTarget,
    string FlippedAgentId,
    string SessionIdA,
    string SessionIdB,
    ComparisonVerdict Verdict,
    string VerdictReason,
    ComparisonGenesisDiff GenesisDiff,
    ComparisonDecisionDiff DecisionDiff,
    ComparisonEndStateDiff EndStateDiff,
    IReadOnlyList<string> CausalNotes);

/// <summary>Pure snapshot of one side (A or B) fed into <see cref="DramaComparisonRunner.Compare"/>.</summary>
internal sealed record ComparisonRunSnapshot(
    string Label,
    string SessionId,
    string Scenario,
    long Seed,
    int MaxSteps,
    GenesisSeed SeedData,
    DramaState Step0State,
    DramaState HeadState,
    IReadOnlyList<DramaStepRecord> CommittedSteps,
    bool ReplayMatches,
    string? ReplayError = null,
    GenesisValidationReport? GenesisValidation = null,
    IReadOnlyDictionary<int, ExposureRiskReading>? ExposureReadingsByStep = null,
    string? FailureCode = null,
    string? Crash = null);

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.5, DQ-17=A): paired A-vs-B preset-sensitivity runner and comparator.
/// Executes Run A and Run B holding scenario, seed, cast, and active catalog pins identical while flipping exactly one
/// actor's preset override, then computes Genesis / Decision / End-State diffs and emits <c>comparison.json</c> and
/// <c>comparison.md</c>.
/// </summary>
internal static class DramaComparisonRunner
{
    internal static async Task<int> RunAsync(
        DramaCreateServices services,
        DramaCompareCommand command,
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

        var seed = command.Seed!.Value;
        var outRoot = paths.Root;
        Directory.CreateDirectory(outRoot);

        var runADir = Path.Combine(outRoot, "run-a");
        var runBDir = Path.Combine(outRoot, "run-b");
        var pathsA = HarnessRunPaths.Create(HarnessRunPaths.FindRepositoryRoot(), "drama-compare-a", runADir);
        var pathsB = HarnessRunPaths.Create(HarnessRunPaths.FindRepositoryRoot(), "drama-compare-b", runBDir);

        var presetsA = BuildActorPresetList(command.ActorPresets, command.PresetA);
        var presetsB = BuildActorPresetList(command.ActorPresets, command.PresetB);

        var cmdA = new DramaCreateCommand(
            command.SourceDb,
            runADir,
            Runs: 1,
            command.MaxSteps,
            seed,
            command.Scenario!,
            WifePersonality: null,
            WifeSexualSelf: null,
            WifeDimensions: [],
            LiveFreshGenesis: command.Live,
            AddedOthers: command.AddedOthers,
            RemovedOthers: command.RemovedOthers,
            ActorPresets: presetsA);

        var cmdB = new DramaCreateCommand(
            command.SourceDb,
            runBDir,
            Runs: 1,
            command.MaxSteps,
            seed,
            command.Scenario!,
            WifePersonality: null,
            WifeSexualSelf: null,
            WifeDimensions: [],
            LiveFreshGenesis: command.Live,
            AddedOthers: command.AddedOthers,
            RemovedOthers: command.RemovedOthers,
            ActorPresets: presetsB);

        output.WriteLine($"drama-compare Run A: actor '{command.ActorTarget}' preset={DescribePreset(command.PresetA)}, seed={seed}");
        var reportA = await DramaCreateRunner.RunAndReturnReportAsync(services, cmdA, pathsA, calls, output, cancellationToken)
            .ConfigureAwait(false);
        output.WriteLine($"drama-compare Run B: actor '{command.ActorTarget}' preset={DescribePreset(command.PresetB)}, seed={seed}");
        var reportB = await DramaCreateRunner.RunAndReturnReportAsync(services, cmdB, pathsB, calls, output, cancellationToken)
            .ConfigureAwait(false);

        var runA = reportA.Runs[0];
        var runB = reportB.Runs[0];

        var snapA = await LoadSnapshotAsync("A", services, runA, command.Scenario!, seed, command.MaxSteps, cancellationToken)
            .ConfigureAwait(false);
        var snapB = await LoadSnapshotAsync("B", services, runB, command.Scenario!, seed, command.MaxSteps, cancellationToken)
            .ConfigureAwait(false);

        var sessionA = await services.SessionStore.GetSessionAsync(runA.SessionId, cancellationToken).ConfigureAwait(false);
        ScenarioSetup? setupA = sessionA is not null && !string.IsNullOrWhiteSpace(sessionA.ResolvedSetupJson)
            ? JsonSerializer.Deserialize<ScenarioSetup>(sessionA.ResolvedSetupJson, DramaJson.Options)
            : null;

        var flippedAgentId = setupA is not null
            ? DramaCreateRunner.ResolveTargetAgentId(setupA.Cast, command.ActorTarget, "--actor")
            : DramaCreateRunner.ResolveTargetAgentId(snapA.SeedData.Agents, command.ActorTarget, "--actor");

        var comparison = Compare(snapA, snapB, command.ActorTarget, flippedAgentId);
        await WriteComparisonArtifactsAsync(outRoot, comparison, cancellationToken).ConfigureAwait(false);

        output.WriteLine($"drama-compare verdict: {comparison.Verdict} — {comparison.VerdictReason}");
        output.WriteLine($"comparison artifacts: {Path.Combine(outRoot, "comparison.json")} & {Path.Combine(outRoot, "comparison.md")}");

        return comparison.Verdict == ComparisonVerdict.Pass ? 0 : 4;
    }

    /// <summary>
    /// Pure deterministic A-vs-B comparison over two committed run snapshots.
    /// Flags <c>Identical</c> decisions as <see cref="ComparisonVerdict.Fail"/> when the flipped actor's channel was
    /// exercised, reports causal preset divergence as <see cref="ComparisonVerdict.Pass"/>, and reports an unexercised
    /// channel as <see cref="ComparisonVerdict.Inconclusive"/>.
    /// </summary>
    internal static DramaComparisonReport Compare(
        ComparisonRunSnapshot runA,
        ComparisonRunSnapshot runB,
        string flippedActorTarget,
        string flippedAgentId)
    {
        ArgumentNullException.ThrowIfNull(runA);
        ArgumentNullException.ThrowIfNull(runB);
        ArgumentException.ThrowIfNullOrWhiteSpace(flippedActorTarget);
        ArgumentException.ThrowIfNullOrWhiteSpace(flippedAgentId);

        var causalNotes = new List<string>();
        var genesisDiff = ComputeGenesisDiff(runA, runB, flippedAgentId, causalNotes);
        var decisionDiff = ComputeDecisionDiff(runA, runB, flippedAgentId, causalNotes);
        var endStateDiff = ComputeEndStateDiff(runA, runB);

        var (verdict, reason) = DetermineVerdict(runA, runB, genesisDiff, decisionDiff, causalNotes);

        return new DramaComparisonReport(
            runA.Scenario,
            runA.Seed,
            runA.MaxSteps,
            flippedActorTarget,
            flippedAgentId,
            runA.SessionId,
            runB.SessionId,
            verdict,
            reason,
            genesisDiff,
            decisionDiff,
            endStateDiff,
            causalNotes);
    }

    internal static async Task WriteComparisonArtifactsAsync(
        string directory,
        DramaComparisonReport report,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(report);

        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "comparison.json"),
            JsonSerializer.Serialize(report, DramaCreateRunner.ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "comparison.md"),
            BuildMarkdown(report),
            cancellationToken).ConfigureAwait(false);
    }

    internal static string BuildMarkdown(DramaComparisonReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Drama Preset-Sensitivity Comparison — `{report.FlippedActorTarget}` (`{report.FlippedAgentId}`)");
        sb.AppendLine();
        sb.AppendLine($"- **Verdict:** **{report.Verdict}** — {report.VerdictReason}");
        sb.AppendLine($"- **Scenario:** {report.Scenario} | **Seed:** `{report.Seed}` | **Max Steps:** {report.MaxSteps}");
        sb.AppendLine($"- **Run A:** `{report.SessionIdA}` (`{report.GenesisDiff.PresetsA.Personality}` + `{report.GenesisDiff.PresetsA.SexualSelf}`)");
        sb.AppendLine($"- **Run B:** `{report.SessionIdB}` (`{report.GenesisDiff.PresetsB.Personality}` + `{report.GenesisDiff.PresetsB.SexualSelf}`)");
        sb.AppendLine();

        sb.AppendLine("## 1. Genesis Diff");
        sb.AppendLine();
        sb.AppendLine($"- **Flipped actor (`{report.GenesisDiff.FlippedAgentId}`, `{report.GenesisDiff.FlippedRole}`) Dimension L1 Delta:** `{Format(report.GenesisDiff.FlippedActorDimensionL1)}`");
        if (report.GenesisDiff.FlippedActorDimensionDeltas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("| Dimension | Run A | Run B | Delta (B - A) |");
            sb.AppendLine("|---|---:|---:|---:|");
            foreach (var d in report.GenesisDiff.FlippedActorDimensionDeltas)
            {
                sb.AppendLine($"| `{d.Path}` | {Format(d.ValueA)} | {Format(d.ValueB)} | {FormatSigned(d.Delta)} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("### Unflipped Actor Drift (Independent Stream Check)");
        foreach (var pair in report.GenesisDiff.UnflippedActorDrift)
        {
            sb.AppendLine($"- `{pair.Key}`: L1 = `{Format(pair.Value)}`");
        }

        if (report.GenesisDiff.DyadAttractionDeltas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Dyad Attraction Deltas");
            sb.AppendLine("| Dyad | Origin A | Origin B | Vector L1 |");
            sb.AppendLine("|---|---|---|---:|");
            foreach (var dyad in report.GenesisDiff.DyadAttractionDeltas)
            {
                sb.AppendLine($"| `{dyad.DyadKey}` | `{dyad.OriginA ?? "-"}` | `{dyad.OriginB ?? "-"}` | {Format(dyad.VectorL1Delta)} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## 2. Decision Diff");
        sb.AppendLine();
        sb.AppendLine($"- **Flipped Channel Exercised:** `{report.DecisionDiff.FlippedChannelExercised}`");
        sb.AppendLine($"- **Decisions Identical:** `{report.DecisionDiff.DecisionsIdentical}`");
        sb.AppendLine($"- **First Differing Step:** `{(report.DecisionDiff.FirstDifferingStepIndex is int s ? s.ToString(CultureInfo.InvariantCulture) : "none")}`");
        sb.AppendLine($"- **Steps Played:** Run A = {report.DecisionDiff.StepsCountA}, Run B = {report.DecisionDiff.StepsCountB}");

        if (report.DecisionDiff.StoryletDiffs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Storylet / Binding Diffs");
            sb.AppendLine("| Step | Run A | Run B | Bindings Differ |");
            sb.AppendLine("|---:|---|---|---|");
            foreach (var diff in report.DecisionDiff.StoryletDiffs)
            {
                sb.AppendLine($"| {diff.StepIndex} | `{diff.StoryletA ?? "-"}` | `{diff.StoryletB ?? "-"}` | {diff.BindingsDiffer} |");
            }
        }

        if (report.DecisionDiff.DisplayWitnessDiffs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### DisplayWitness Diffs");
            sb.AppendLine("| Step | Prop A | Perc/Know/Resp A | Prop B | Perc/Know/Resp B |");
            sb.AppendLine("|---:|---:|---|---:|---|");
            foreach (var w in report.DecisionDiff.DisplayWitnessDiffs)
            {
                sb.AppendLine($"| {w.StepIndex} | {FormatOpt(w.PropensityA)} | {w.PerceptionA}/{w.KnowledgeA}/{w.ResponseA} | {FormatOpt(w.PropensityB)} | {w.PerceptionB}/{w.KnowledgeB}/{w.ResponseB} |");
            }
        }

        if (report.DecisionDiff.ExposureRiskDiffs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### ExposureRisk Diffs");
            sb.AppendLine("| Step | WifeScore A | ActorCap A | HusbandCap A | WifeScore B | ActorCap B | HusbandCap B |");
            sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var e in report.DecisionDiff.ExposureRiskDiffs)
            {
                sb.AppendLine($"| {e.StepIndex} | {e.WifeScoreA} | {e.ActorCapA} | {e.HusbandCapA} | {e.WifeScoreB} | {e.ActorCapB} | {e.HusbandCapB} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## 3. End-State Diff");
        sb.AppendLine();
        foreach (var pair in report.EndStateDiff.PerAgentDimensionL1)
        {
            sb.AppendLine($"- Agent `{pair.Key}` end-state dimension L1 = `{Format(pair.Value)}`");
        }

        if (report.EndStateDiff.FactTypeDeltas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("| Fact Type | Count Delta (B - A) |");
            sb.AppendLine("|---|---:|");
            foreach (var pair in report.EndStateDiff.FactTypeDeltas)
            {
                sb.AppendLine($"| `{pair.Key}` | {(pair.Value >= 0 ? "+" : "")}{pair.Value} |");
            }
        }

        if (report.CausalNotes.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## 4. Causal Notes");
            sb.AppendLine();
            foreach (var note in report.CausalNotes)
            {
                sb.AppendLine($"- {note}");
            }
        }

        return sb.ToString();
    }

    private static ComparisonGenesisDiff ComputeGenesisDiff(
        ComparisonRunSnapshot runA,
        ComparisonRunSnapshot runB,
        string flippedAgentId,
        List<string> causalNotes)
    {
        var agentA = runA.SeedData.Agents.FirstOrDefault(a => string.Equals(a.AgentId, flippedAgentId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException("DRAMA-CFG-002", $"Flipped agent '{flippedAgentId}' not found in Run A genesis seed.");
        var agentB = runB.SeedData.Agents.FirstOrDefault(a => string.Equals(a.AgentId, flippedAgentId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException("DRAMA-CFG-002", $"Flipped agent '{flippedAgentId}' not found in Run B genesis seed.");

        var flippedDeltas = DiffDimensions(agentA.Dimensions, agentB.Dimensions, out var flippedL1);

        var unflippedDrift = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var agentsBById = runB.SeedData.Agents.ToDictionary(a => a.AgentId, StringComparer.Ordinal);
        foreach (var otherA in runA.SeedData.Agents)
        {
            if (string.Equals(otherA.AgentId, flippedAgentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (agentsBById.TryGetValue(otherA.AgentId, out var otherB))
            {
                _ = DiffDimensions(otherA.Dimensions, otherB.Dimensions, out var l1);
                unflippedDrift[otherA.AgentId] = l1;
                if (l1 > 0m)
                {
                    causalNotes.Add($"Note: unflipped actor '{otherA.AgentId}' showed step-0 dimension L1={Format(l1)} (check affect/need cross-actor rules vs independent stream drift).");
                }
            }
        }

        var dyadsA = runA.SeedData.Dyads.ToDictionary(d => GenesisCollections.DirectedKey(d.A, d.B), StringComparer.Ordinal);
        var dyadsB = runB.SeedData.Dyads.ToDictionary(d => GenesisCollections.DirectedKey(d.A, d.B), StringComparer.Ordinal);
        var allDyadKeys = dyadsA.Keys.Union(dyadsB.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal);
        var dyadDeltas = new List<ComparisonDyadDelta>();
        foreach (var key in allDyadKeys)
        {
            dyadsA.TryGetValue(key, out var dA);
            dyadsB.TryGetValue(key, out var dB);
            var vecA = dA is not null ? dA.Vector : new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var vecB = dB is not null ? dB.Vector : new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var dims = DiffDimensions(vecA, vecB, out var l1);
            if (l1 > 0m || !string.Equals(dA?.OriginTypeId, dB?.OriginTypeId, StringComparison.Ordinal))
            {
                dyadDeltas.Add(new ComparisonDyadDelta(key, dA?.OriginTypeId, dB?.OriginTypeId, l1, dims));
            }
        }

        return new ComparisonGenesisDiff(
            flippedAgentId,
            agentA.Role,
            agentA.PresetRefs,
            agentB.PresetRefs,
            flippedL1,
            flippedDeltas,
            unflippedDrift,
            dyadDeltas);
    }

    private static ComparisonDecisionDiff ComputeDecisionDiff(
        ComparisonRunSnapshot runA,
        ComparisonRunSnapshot runB,
        string flippedAgentId,
        List<string> causalNotes)
    {
        var stepsA = ParseNonGenesisSteps(runA.CommittedSteps);
        var stepsB = ParseNonGenesisSteps(runB.CommittedSteps);

        var indices = stepsA.Keys.Union(stepsB.Keys).OrderBy(i => i).ToList();
        int? firstDiff = null;
        var flippedExercised = false;

        var storyletDiffs = new List<ComparisonStoryletDiff>();
        var witnessDiffs = new List<ComparisonDisplayWitnessDiff>();
        var exposureDiffs = new List<ComparisonExposureRiskDiff>();
        var utilityDiffs = new List<ComparisonAgentUtilityDiff>();

        foreach (var idx in indices)
        {
            stepsA.TryGetValue(idx, out var pA);
            stepsB.TryGetValue(idx, out var pB);

            if (WasChannelExercised(pA, flippedAgentId) || WasChannelExercised(pB, flippedAgentId))
            {
                flippedExercised = true;
            }

            var stepDiffers = false;

            var sA = pA?.StoryletId;
            var sB = pB?.StoryletId;
            var bindingsDiffer = !BindingsEqual(pA?.RoleBindings, pB?.RoleBindings);
            if (!string.Equals(sA, sB, StringComparison.Ordinal) || bindingsDiffer)
            {
                storyletDiffs.Add(new ComparisonStoryletDiff(idx, sA, sB, bindingsDiffer));
                stepDiffers = true;
            }

            var wA = pA?.DisplayWitness;
            var wB = pB?.DisplayWitness;
            if (wA is not null || wB is not null)
            {
                if (wA is null || wB is null
                    || wA.PerceptionPropensity != wB.PerceptionPropensity
                    || !string.Equals(wA.Perception, wB.Perception, StringComparison.Ordinal)
                    || !string.Equals(wA.Knowledge, wB.Knowledge, StringComparison.Ordinal)
                    || !string.Equals(wA.Response, wB.Response, StringComparison.Ordinal))
                {
                    witnessDiffs.Add(new ComparisonDisplayWitnessDiff(
                        idx,
                        wA?.PerceptionPropensity, wA?.Perception, wA?.Knowledge, wA?.Response,
                        wB?.PerceptionPropensity, wB?.Perception, wB?.Knowledge, wB?.Response));
                    stepDiffers = true;
                }
            }

            ExposureRiskReading? eA = null;
            ExposureRiskReading? eB = null;
            if (runA.ExposureReadingsByStep is not null) runA.ExposureReadingsByStep.TryGetValue(idx, out eA);
            if (runB.ExposureReadingsByStep is not null) runB.ExposureReadingsByStep.TryGetValue(idx, out eB);
            if (eA is not null || eB is not null)
            {
                if (eA is null || eB is null
                    || eA.WifeScore != eB.WifeScore
                    || eA.ActorCap != eB.ActorCap
                    || eA.HusbandCap != eB.HusbandCap)
                {
                    exposureDiffs.Add(new ComparisonExposureRiskDiff(
                        idx,
                        eA?.WifeScore, eA?.ActorCap, eA?.HusbandCap,
                        eB?.WifeScore, eB?.ActorCap, eB?.HusbandCap));
                    stepDiffers = true;
                }
            }

            CollectUtilityDiffs(idx, pA?.AgentDirection, pB?.AgentDirection, utilityDiffs, ref stepDiffers);

            if (stepDiffers && firstDiff is null)
            {
                firstDiff = idx;
            }
        }

        if (!flippedExercised && (witnessDiffs.Count > 0 || exposureDiffs.Count > 0))
        {
            flippedExercised = true;
        }

        var decisionsIdentical = firstDiff is null
            && stepsA.Count == stepsB.Count
            && storyletDiffs.Count == 0
            && witnessDiffs.Count == 0
            && exposureDiffs.Count == 0
            && utilityDiffs.Count == 0;

        causalNotes.Add(
            $"Compared {indices.Count} beat index(es): flippedChannelExercised={flippedExercised}, decisionsIdentical={decisionsIdentical}, "
            + $"firstDiff={(firstDiff is int f ? f.ToString(CultureInfo.InvariantCulture) : "none")}, "
            + $"storyletDiffs={storyletDiffs.Count}, witnessDiffs={witnessDiffs.Count}, exposureDiffs={exposureDiffs.Count}, utilityDiffs={utilityDiffs.Count}.");

        return new ComparisonDecisionDiff(
            firstDiff,
            stepsA.Count,
            stepsB.Count,
            flippedExercised,
            decisionsIdentical,
            storyletDiffs,
            witnessDiffs,
            exposureDiffs,
            utilityDiffs);
    }

    private static ComparisonEndStateDiff ComputeEndStateDiff(ComparisonRunSnapshot runA, ComparisonRunSnapshot runB)
    {
        var perAgentL1 = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var allAgentIds = runA.HeadState.Agents.Keys
            .Union(runB.HeadState.Agents.Keys, StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal);

        foreach (var id in allAgentIds)
        {
            runA.HeadState.Agents.TryGetValue(id, out var a);
            runB.HeadState.Agents.TryGetValue(id, out var b);
            var dimsA = a is not null ? a.Dims : new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var dimsB = b is not null ? b.Dims : new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            _ = DiffDimensions(dimsA, dimsB, out var l1);
            perAgentL1[id] = l1;
        }

        var countsA = CountFactsByType(runA.CommittedSteps);
        var countsB = CountFactsByType(runB.CommittedSteps);
        var factDeltas = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var type in countsA.Keys.Union(countsB.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            countsA.TryGetValue(type, out var cA);
            countsB.TryGetValue(type, out var cB);
            if (cB != cA)
            {
                factDeltas[type] = cB - cA;
            }
        }

        return new ComparisonEndStateDiff(perAgentL1, factDeltas);
    }

    private static (ComparisonVerdict Verdict, string Reason) DetermineVerdict(
        ComparisonRunSnapshot runA,
        ComparisonRunSnapshot runB,
        ComparisonGenesisDiff genesis,
        ComparisonDecisionDiff decisions,
        List<string> causalNotes)
    {
        if (runA.GenesisValidation is { Passed: false })
        {
            return (ComparisonVerdict.Fail, $"Run A failed GenesisValidationGate: {string.Join("; ", runA.GenesisValidation.Failures)}");
        }

        if (runB.GenesisValidation is { Passed: false })
        {
            return (ComparisonVerdict.Fail, $"Run B failed GenesisValidationGate: {string.Join("; ", runB.GenesisValidation.Failures)}");
        }

        if (runA.Crash is not null || runA.FailureCode is not null)
        {
            return (ComparisonVerdict.Fail, $"Run A failed: {runA.FailureCode ?? runA.Crash}");
        }

        if (runB.Crash is not null || runB.FailureCode is not null)
        {
            return (ComparisonVerdict.Fail, $"Run B failed: {runB.FailureCode ?? runB.Crash}");
        }

        if (!runA.ReplayMatches)
        {
            return (ComparisonVerdict.Fail, $"Run A replay failed: {runA.ReplayError}");
        }

        if (!runB.ReplayMatches)
        {
            return (ComparisonVerdict.Fail, $"Run B replay failed: {runB.ReplayError}");
        }

        if (Equals(genesis.PresetsA, genesis.PresetsB)
            && !SpeechPinsDiffer(runA.SeedData, runB.SeedData, genesis.FlippedAgentId))
        {
            return (ComparisonVerdict.Fail, "Run A and Run B landed identical PresetRefs and speech pins on the flipped actor.");
        }

        if (genesis.FlippedActorDimensionL1 == 0m
            && !SpeechPinsDiffer(runA.SeedData, runB.SeedData, genesis.FlippedAgentId))
        {
            return (ComparisonVerdict.Fail, $"Flipped actor '{genesis.FlippedAgentId}' had zero step-0 dimension or speech delta across Run A and Run B.");
        }

        if (!decisions.FlippedChannelExercised)
        {
            return (ComparisonVerdict.Inconclusive,
                $"Flipped actor '{genesis.FlippedAgentId}' channel was never exercised within {runA.MaxSteps} step(s).");
        }

        if (decisions.DecisionsIdentical)
        {
            return (ComparisonVerdict.Fail,
                $"Identical decisions across all {decisions.StepsCountA} step(s) despite flipped actor '{genesis.FlippedAgentId}' channel being exercised.");
        }

        // Directional sanity checks for well-known preset contrast pairs (Handoff 09 §5.5).
        var directionError = CheckKnownDirection(genesis, decisions, causalNotes);
        if (directionError is not null)
        {
            return (ComparisonVerdict.Fail, directionError);
        }

        return (ComparisonVerdict.Pass,
            $"Causal divergence confirmed on '{genesis.FlippedAgentId}' (genesis L1={Format(genesis.FlippedActorDimensionL1)}, first differing step={decisions.FirstDifferingStepIndex}).");
    }

    private static string? CheckKnownDirection(
        ComparisonGenesisDiff genesis,
        ComparisonDecisionDiff decisions,
        List<string> causalNotes)
    {
        var pA = genesis.PresetsA.Personality;
        var pB = genesis.PresetsB.Personality;

        if ((string.Equals(pA, "husband.oblivious", StringComparison.Ordinal)
                && string.Equals(pB, "husband.watchful", StringComparison.Ordinal))
            || (string.Equals(pB, "husband.oblivious", StringComparison.Ordinal)
                && string.Equals(pA, "husband.watchful", StringComparison.Ordinal)))
        {
            var watchfulIsB = string.Equals(pB, "husband.watchful", StringComparison.Ordinal);
            foreach (var diff in decisions.DisplayWitnessDiffs)
            {
                if (diff.PropensityA is decimal propA && diff.PropensityB is decimal propB)
                {
                    var watchfulProp = watchfulIsB ? propB : propA;
                    var obliviousProp = watchfulIsB ? propA : propB;
                    if (watchfulProp <= obliviousProp)
                    {
                        return $"Inverted direction at step {diff.StepIndex}: husband.watchful propensity ({Format(watchfulProp)}) was not higher than husband.oblivious ({Format(obliviousProp)}).";
                    }

                    causalNotes.Add($"Direction verified at step {diff.StepIndex}: watchful propensity {Format(watchfulProp)} > oblivious {Format(obliviousProp)}.");
                }
            }
        }

        if ((string.Equals(pA, "wife.reserved", StringComparison.Ordinal)
                && string.Equals(pB, "wife.uninhibited", StringComparison.Ordinal))
            || (string.Equals(pB, "wife.reserved", StringComparison.Ordinal)
                && string.Equals(pA, "wife.uninhibited", StringComparison.Ordinal)))
        {
            var uninhibitedIsB = string.Equals(pB, "wife.uninhibited", StringComparison.Ordinal);
            foreach (var diff in decisions.ExposureRiskDiffs)
            {
                if (diff.WifeScoreA is int scoreA && diff.WifeScoreB is int scoreB)
                {
                    var uninhibitedScore = uninhibitedIsB ? scoreB : scoreA;
                    var reservedScore = uninhibitedIsB ? scoreA : scoreB;
                    if (uninhibitedScore < reservedScore)
                    {
                        return $"Inverted direction at step {diff.StepIndex}: wife.uninhibited ExposureRisk score ({uninhibitedScore}) was below wife.reserved ({reservedScore}).";
                    }

                    causalNotes.Add($"Direction verified at step {diff.StepIndex}: uninhibited ExposureRisk score {uninhibitedScore} >= reserved {reservedScore}.");
                }
            }
        }

        return null;
    }

    private static bool SpeechPinsDiffer(GenesisSeed seedA, GenesisSeed seedB, string agentId)
    {
        var a = seedA.Agents.FirstOrDefault(x => string.Equals(x.AgentId, agentId, StringComparison.Ordinal));
        var b = seedB.Agents.FirstOrDefault(x => string.Equals(x.AgentId, agentId, StringComparison.Ordinal));
        if (a is null || b is null) return false;
        return a.SpeechVocal != b.SpeechVocal
            || a.SpeechExplicit != b.SpeechExplicit
            || a.SpeechAdoration != b.SpeechAdoration
            || a.SpeechHusbandReference != b.SpeechHusbandReference;
    }

    private static async Task<ComparisonRunSnapshot> LoadSnapshotAsync(
        string label,
        DramaCreateServices services,
        ReviewRun run,
        string scenario,
        long seed,
        int maxSteps,
        CancellationToken cancellationToken)
    {
        var session = await services.SessionStore.GetSessionAsync(run.SessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException("DRAMA-CFG-001", $"Comparison Run {label} session '{run.SessionId}' not found.");
        var seedRecord = await services.SessionStore.GetSeedAsync(run.SessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException("GEN-001", $"Comparison Run {label} session '{run.SessionId}' has no genesis seed.");
        var seedData = JsonSerializer.Deserialize<GenesisSeed>(seedRecord.SeedJson, DramaJson.Options)
            ?? throw new DramaConfigurationException("GEN-001", $"Comparison Run {label} SeedJson unreadable.");
        var committed = await services.Journal.LoadCommittedStepsAsync(run.SessionId, cancellationToken).ConfigureAwait(false);
        var ordered = committed.Where(s => s.Status == DramaStepStatus.Committed).OrderBy(s => s.StepIndex).ToList();

        var step0Replay = await services.Replayer.ReplayToAsync(run.SessionId, 0, cancellationToken).ConfigureAwait(false);
        var headIndex = session.HeadStepIndex >= 0 ? session.HeadStepIndex : 0;
        var replayMatches = true;
        string? replayError = null;
        DramaState headState = step0Replay.State;
        try
        {
            var headReplay = await services.Replayer.ReplayToAsync(run.SessionId, headIndex, cancellationToken).ConfigureAwait(false);
            headState = headReplay.State;
            if (!string.Equals(headReplay.StateHash, session.HeadStateHash, StringComparison.Ordinal))
            {
                replayMatches = false;
                replayError = $"Head hash mismatch: replay='{headReplay.StateHash}', session='{session.HeadStateHash}'.";
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            replayMatches = false;
            replayError = $"{ex.GetType().Name}: {ex.Message}";
        }

        return new ComparisonRunSnapshot(
            label,
            run.SessionId,
            scenario,
            seed,
            maxSteps,
            seedData,
            step0Replay.State,
            headState,
            ordered,
            replayMatches,
            replayError,
            run.GenesisValidation,
            ExposureReadingsByStep: null,
            run.FailureCode,
            run.Crash);
    }

    private static IReadOnlyList<DramaActorPresetSpec> BuildActorPresetList(
        IReadOnlyList<DramaActorPresetSpec>? shared,
        DramaActorPresetSpec flipped)
    {
        var list = new List<DramaActorPresetSpec>();
        if (shared is not null)
        {
            list.AddRange(shared);
        }

        list.Add(flipped);
        return list;
    }

    private static SortedDictionary<int, StepPlan> ParseNonGenesisSteps(IReadOnlyList<DramaStepRecord> steps)
    {
        var map = new SortedDictionary<int, StepPlan>();
        foreach (var step in steps)
        {
            if (step.Status != DramaStepStatus.Committed || step.StepIndex <= 0 || string.IsNullOrWhiteSpace(step.PlanJson))
            {
                continue;
            }

            var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
            if (plan is not null)
            {
                map[step.StepIndex] = plan;
            }
        }

        return map;
    }

    private static bool WasChannelExercised(StepPlan? plan, string agentId)
    {
        if (plan is null || plan.StepIndex <= 1)
        {
            return false;
        }

        if (plan.Positions.Any(p => string.Equals(p.AgentId, agentId, StringComparison.Ordinal)))
        {
            return true;
        }

        if (plan.RoleBindings.Values.Any(v => string.Equals(v, agentId, StringComparison.Ordinal)))
        {
            return true;
        }

        if (plan.DisplayWitness is { } w
            && (string.Equals(w.HusbandAgentId, agentId, StringComparison.Ordinal)
                || string.Equals(w.WifeAgentId, agentId, StringComparison.Ordinal)
                || string.Equals(w.OtherAgentId, agentId, StringComparison.Ordinal)))
        {
            return true;
        }

        if (plan.Checks.Any(c => string.Equals(c.SubjectAgentId, agentId, StringComparison.Ordinal)))
        {
            return true;
        }

        if (plan.AgentDirection is { } dir)
        {
            if (dir.Proposals.Any(p => string.Equals(p.AgentId, agentId, StringComparison.Ordinal)))
            {
                return true;
            }

            if (dir.Blocked is not null && dir.Blocked.Any(b => string.Equals(b.AgentId, agentId, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static void CollectUtilityDiffs(
        int stepIndex,
        AgentTurnJournal? dirA,
        AgentTurnJournal? dirB,
        List<ComparisonAgentUtilityDiff> target,
        ref bool stepDiffers)
    {
        if (dirA is null && dirB is null)
        {
            return;
        }

        var mapA = dirA is null
            ? new Dictionary<string, AgentProposalRecord>(StringComparer.Ordinal)
            : dirA.Proposals.GroupBy(p => p.AgentId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var mapB = dirB is null
            ? new Dictionary<string, AgentProposalRecord>(StringComparer.Ordinal)
            : dirB.Proposals.GroupBy(p => p.AgentId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        foreach (var agentId in mapA.Keys.Union(mapB.Keys, StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal))
        {
            mapA.TryGetValue(agentId, out var pA);
            mapB.TryGetValue(agentId, out var pB);
            if (pA is null || pB is null
                || !string.Equals(pA.StoryletId, pB.StoryletId, StringComparison.Ordinal)
                || pA.Utility != pB.Utility)
            {
                target.Add(new ComparisonAgentUtilityDiff(
                    stepIndex,
                    agentId,
                    pA?.StoryletId,
                    pA?.Utility,
                    pB?.StoryletId,
                    pB?.Utility));
                stepDiffers = true;
            }
        }
    }

    private static bool BindingsEqual(
        IReadOnlyDictionary<string, string>? a,
        IReadOnlyDictionary<string, string>? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        foreach (var pair in a)
        {
            if (!b.TryGetValue(pair.Key, out var val) || !string.Equals(pair.Value, val, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static List<ComparisonDimensionDelta> DiffDimensions(
        IReadOnlyDictionary<string, decimal> a,
        IReadOnlyDictionary<string, decimal> b,
        out decimal l1)
    {
        l1 = 0m;
        var deltas = new List<ComparisonDimensionDelta>();
        foreach (var path in a.Keys.Union(b.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            a.TryGetValue(path, out var vA);
            b.TryGetValue(path, out var vB);
            var delta = vB - vA;
            if (delta != 0m)
            {
                l1 += Math.Abs(delta);
                deltas.Add(new ComparisonDimensionDelta(path, vA, vB, delta));
            }
        }

        return deltas;
    }

    private static SortedDictionary<string, int> CountFactsByType(IReadOnlyList<DramaStepRecord> steps)
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var step in steps)
        {
            if (step.Status != DramaStepStatus.Committed || string.IsNullOrWhiteSpace(step.FactsJson))
            {
                continue;
            }

            var facts = JsonSerializer.Deserialize<List<Fact>>(step.FactsJson, DramaJson.Options);
            if (facts is null)
            {
                continue;
            }

            foreach (var fact in facts)
            {
                counts.TryGetValue(fact.FactTypeId, out var c);
                counts[fact.FactTypeId] = c + 1;
            }
        }

        return counts;
    }

    private static string DescribePreset(DramaActorPresetSpec spec)
    {
        var parts = new List<string>();
        if (spec.PersonalityPresetId is not null) parts.Add("personality=" + spec.PersonalityPresetId);
        if (spec.SexualSelfPresetId is not null) parts.Add("sexualSelf=" + spec.SexualSelfPresetId);
        if (spec.SpeechVocal is int v) parts.Add("vocal=" + v.ToString(CultureInfo.InvariantCulture));
        if (spec.SpeechExplicit is int e) parts.Add("explicit=" + e.ToString(CultureInfo.InvariantCulture));
        if (spec.SpeechAdoration is SpeechAdoration a) parts.Add("adoration=" + a);
        if (spec.SpeechHusbandReference is SpeechHusbandReference h) parts.Add("husbandRef=" + h);
        return string.Join(",", parts);
    }

    private static string Format(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string FormatSigned(decimal value) => (value >= 0m ? "+" : "") + Format(value);

    private static string FormatOpt(decimal? value) => value is decimal d ? Format(d) : "-";
}
