using System.Globalization;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.4, I-18): three-valued situation verdict.
/// If the target situation never emerged naturally within <c>maxSteps</c>, the verdict is ALWAYS
/// <see cref="Inconclusive"/> — NEVER <see cref="Pass"/>.
/// </summary>
internal enum SituationVerdict
{
    Pass,
    Fail,
    Inconclusive,
}

/// <summary>One declarative non-scripted situation profile (Handoff 09 §5.4). Carries ZERO storylet pins (I-18).</summary>
internal sealed record SituationProfile(
    string CaseId,
    string Description,
    string DefaultScenario,
    int MinimumOtherMen,
    bool IsPinnedGenesisRegression,
    IReadOnlyList<DramaActorPresetSpec> ActorPresets,
    int DefaultMaxSteps,
    int? DefaultAdmissionStep = null,
    string? DefaultAdmissionPersonality = null,
    string? DefaultAdmissionSexualSelf = null);

/// <summary>One evaluated check with its verdict and human-readable evidence.</summary>
internal sealed record SituationCheckEvidence(
    string CheckId,
    SituationVerdict Verdict,
    string Detail);

/// <summary>Complete structured verdict emitted by <see cref="SituationHarnessEvaluator"/>.</summary>
internal sealed record SituationEvaluationResult(
    string CaseId,
    string SessionId,
    SituationVerdict Verdict,
    string Summary,
    IReadOnlyList<SituationCheckEvidence> Checks,
    IReadOnlyList<string> CausalTrace,
    GenesisValidationReport? GenesisValidation = null);

/// <summary>Pure in-memory evaluation input for <see cref="SituationHarnessEvaluator.Evaluate"/>.</summary>
internal sealed record SituationEvaluationInput(
    string CaseId,
    string SessionId,
    GenesisSeed Seed,
    DramaState Step0State,
    DramaState HeadState,
    IReadOnlyList<DramaStepRecord> CommittedSteps,
    bool ReplayMatches,
    string? ReplayError = null,
    GenesisValidationReport? GenesisValidation = null,
    IReadOnlyDictionary<int, DramaState>? StatesByStep = null,
    string? BaselineStep0StateHash = null,
    string? FailureCode = null,
    string? Crash = null);

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.4, I-18): declarative non-scripted situation-coverage evaluator for all 9
/// named situation profiles. Every profile configures ONLY scenario, cast, concrete per-actor presets, optional
/// mid-session admission, seed, and maxSteps — ZERO storylet pins or forced arcs. Evaluates committed journal steps,
/// facts, plans, and replay hashes into <see cref="SituationVerdict.Pass"/>, <see cref="SituationVerdict.Fail"/>, or
/// <see cref="SituationVerdict.Inconclusive"/> with exact causal diagnostics.
/// </summary>
internal static class SituationHarnessEvaluator
{
    internal const string CaseObliviousHusband = "sit.oblivious-husband";
    internal const string CaseWatchfulHusband = "sit.watchful-husband";
    internal const string CaseConcealedWatcher = "sit.concealed-watcher";
    internal const string CaseWifeReservedRestraint = "sit.wife-reserved-restraint";
    internal const string CaseWifeUninhibitedFacade = "sit.wife-uninhibited-facade";
    internal const string CaseGroupTwoMenStart = "sit.group-two-men-start";
    internal const string CaseGroupThreeMenStart = "sit.group-three-men-start";
    internal const string CaseMidSessionIntro = "sit.mid-session-intro";
    internal const string CasePinnedGenesisRegression = "sit.pinned-genesis-regression";

    private static readonly IReadOnlyDictionary<string, SituationProfile> ProfilesById = BuildProfiles();

    internal static IReadOnlyList<string> KnownCaseIds { get; } = ProfilesById.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

    internal static bool IsKnownCaseId(string caseId)
        => !string.IsNullOrWhiteSpace(caseId) && ProfilesById.ContainsKey(caseId.Trim());

    internal static SituationProfile RequireProfile(string caseId)
    {
        if (string.IsNullOrWhiteSpace(caseId) || !ProfilesById.TryGetValue(caseId.Trim(), out var profile))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Unknown situation case '{caseId}'. Known cases: {string.Join(", ", KnownCaseIds)}.");
        }

        return profile;
    }

    internal static IReadOnlyList<SituationProfile> AllProfiles()
        => KnownCaseIds.Select(id => ProfilesById[id]).ToList();

    internal static Task<SituationEvaluationResult> EvaluateSessionAsync(
        string caseId,
        DramaCreateServices services,
        string sessionId,
        GenesisValidationReport? genesisValidation = null,
        string? baselineStep0StateHash = null,
        string? failureCode = null,
        string? crash = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        return EvaluateSessionAsync(
            caseId,
            services.SessionStore,
            services.Journal,
            services.Replayer,
            sessionId,
            genesisValidation,
            baselineStep0StateHash,
            failureCode,
            crash,
            cancellationToken);
    }

    internal static async Task<SituationEvaluationResult> EvaluateSessionAsync(
        string caseId,
        IDramaSessionStore sessionStore,
        IDramaJournalStore journal,
        DramaReplayer replayer,
        string sessionId,
        GenesisValidationReport? genesisValidation = null,
        string? baselineStep0StateHash = null,
        string? failureCode = null,
        string? crash = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionStore);
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(replayer);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        _ = RequireProfile(caseId);

        var session = await sessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException("DRAMA-CFG-001", $"Session '{sessionId}' not found.");
        var seedRecord = await sessionStore.GetSeedAsync(sessionId, cancellationToken).ConfigureAwait(false)
            ?? throw new DramaConfigurationException("GEN-001", $"Session '{sessionId}' has no genesis seed.");
        var seed = JsonSerializer.Deserialize<GenesisSeed>(seedRecord.SeedJson, DramaJson.Options)
            ?? throw new DramaConfigurationException("GEN-001", $"Session '{sessionId}' SeedJson is unreadable.");

        var committed = await journal.LoadCommittedStepsAsync(sessionId, cancellationToken).ConfigureAwait(false);
        var ordered = committed.Where(s => s.Status == DramaStepStatus.Committed).OrderBy(s => s.StepIndex).ToList();

        var statesByStep = new SortedDictionary<int, DramaState>();
        DramaState? step0State = null;
        DramaState? headState = null;
        var replayMatches = true;
        string? replayError = null;

        try
        {
            foreach (var step in ordered)
            {
                var replayed = await replayer.ReplayToAsync(sessionId, step.StepIndex, cancellationToken)
                    .ConfigureAwait(false);
                statesByStep[step.StepIndex] = replayed.State;
                if (step.StepIndex == 0)
                {
                    step0State = replayed.State;
                }

                headState = replayed.State;
            }

            if (headState is not null && session.HeadStepIndex >= 0)
            {
                var finalReplay = await replayer.ReplayToAsync(sessionId, session.HeadStepIndex, cancellationToken)
                    .ConfigureAwait(false);
                if (!string.Equals(finalReplay.StateHash, session.HeadStateHash, StringComparison.Ordinal))
                {
                    replayMatches = false;
                    replayError = $"Head hash mismatch: replay='{finalReplay.StateHash}', session='{session.HeadStateHash}'.";
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            replayMatches = false;
            replayError = $"{ex.GetType().Name}: {ex.Message}";
        }

        if (step0State is null)
        {
            var snap0 = await journal.LoadEarliestSnapshotAsync(sessionId, 0, cancellationToken).ConfigureAwait(false);
            if (snap0 is not null)
            {
                step0State = JsonSerializer.Deserialize<DramaState>(snap0.StateJson, DramaJson.Options);
            }
        }

        if (step0State is null)
        {
            throw new DramaConfigurationException("DRAMA-JRN-001", $"Session '{sessionId}' has no step-0 state to evaluate.");
        }

        var effectiveHead = headState is not null ? headState : step0State;
        return Evaluate(new SituationEvaluationInput(
            caseId,
            sessionId,
            seed,
            step0State,
            effectiveHead,
            ordered,
            replayMatches,
            replayError,
            genesisValidation,
            statesByStep,
            baselineStep0StateHash,
            failureCode,
            crash));
    }

    /// <summary>
    /// Pure deterministic situation evaluation over committed journal records, parsed plans, facts, and replay status.
    /// </summary>
    internal static SituationEvaluationResult Evaluate(SituationEvaluationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _ = RequireProfile(input.CaseId);

        var checks = new List<SituationCheckEvidence>();
        var trace = new List<string>();
        var orderedSteps = input.CommittedSteps
            .Where(s => s.Status == DramaStepStatus.Committed)
            .OrderBy(s => s.StepIndex)
            .ToList();

        var parsedSteps = new List<ParsedStep>(orderedSteps.Count);
        foreach (var step in orderedSteps)
        {
            parsedSteps.Add(ParseStep(step));
        }

        // Universal invariants across all 9 cases.
        EvaluateUniversalInvariants(input, parsedSteps, checks, trace);

        // Case-specific non-scripted situation checks.
        switch (input.CaseId)
        {
            case CaseObliviousHusband:
                EvaluateObliviousHusband(input, parsedSteps, checks, trace);
                break;
            case CaseWatchfulHusband:
                EvaluateWatchfulHusband(input, parsedSteps, checks, trace);
                break;
            case CaseConcealedWatcher:
                EvaluateConcealedWatcher(input, parsedSteps, checks, trace);
                break;
            case CaseWifeReservedRestraint:
                EvaluateWifeReservedRestraint(input, parsedSteps, checks, trace);
                break;
            case CaseWifeUninhibitedFacade:
                EvaluateWifeUninhibitedFacade(input, parsedSteps, checks, trace);
                break;
            case CaseGroupTwoMenStart:
                EvaluateGroupTwoMenStart(input, parsedSteps, checks, trace);
                break;
            case CaseGroupThreeMenStart:
                EvaluateGroupThreeMenStart(input, parsedSteps, checks, trace);
                break;
            case CaseMidSessionIntro:
                EvaluateMidSessionIntro(input, parsedSteps, checks, trace);
                break;
            case CasePinnedGenesisRegression:
                EvaluatePinnedGenesisRegression(input, parsedSteps, checks, trace);
                break;
        }

        var verdict = AggregateVerdict(checks);
        var summary = BuildSummary(input.CaseId, verdict, checks);
        return new SituationEvaluationResult(
            input.CaseId,
            input.SessionId,
            verdict,
            summary,
            checks,
            trace,
            input.GenesisValidation);
    }

    internal static async Task WriteArtifactsAsync(
        string directory,
        SituationEvaluationResult result,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(result);

        Directory.CreateDirectory(directory);
        var jsonPath = Path.Combine(directory, "situation-evaluation.json");
        var mdPath = Path.Combine(directory, "situation-evaluation.md");

        await File.WriteAllTextAsync(
            jsonPath,
            JsonSerializer.Serialize(result, DramaCreateRunner.ReportJsonOptions),
            cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(mdPath, BuildMarkdown(result), cancellationToken).ConfigureAwait(false);
    }

    internal static string BuildMarkdown(SituationEvaluationResult result)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Situation Evaluation — `{result.CaseId}`");
        sb.AppendLine();
        sb.AppendLine($"- **Session:** `{result.SessionId}`");
        sb.AppendLine($"- **Verdict:** **{result.Verdict}**");
        sb.AppendLine($"- **Summary:** {result.Summary}");
        sb.AppendLine();
        sb.AppendLine("## Checks");
        sb.AppendLine();
        sb.AppendLine("| Check | Verdict | Detail |");
        sb.AppendLine("|---|---|---|");
        foreach (var check in result.Checks)
        {
            sb.AppendLine($"| `{check.CheckId}` | {check.Verdict} | {check.Detail.Replace("|", "\\|", StringComparison.Ordinal)} |");
        }

        if (result.CausalTrace.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Causal Trace");
            sb.AppendLine();
            foreach (var line in result.CausalTrace)
            {
                sb.AppendLine($"- {line}");
            }
        }

        return sb.ToString();
    }

    private static void EvaluateUniversalInvariants(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        if (input.GenesisValidation is not null)
        {
            checks.Add(new SituationCheckEvidence(
                "inv.genesis-gate",
                input.GenesisValidation.Passed ? SituationVerdict.Pass : SituationVerdict.Fail,
                input.GenesisValidation.Passed
                    ? "GenesisValidationGate passed before step 1."
                    : $"GenesisValidationFailed: {string.Join("; ", input.GenesisValidation.Failures)}"));
        }

        if (input.Crash is not null || input.FailureCode is not null)
        {
            checks.Add(new SituationCheckEvidence(
                "inv.no-crash",
                SituationVerdict.Fail,
                $"Run failed: code='{input.FailureCode}', crash='{input.Crash}'."));
        }
        else
        {
            checks.Add(new SituationCheckEvidence("inv.no-crash", SituationVerdict.Pass, "Run completed without crash or step failure."));
        }

        checks.Add(new SituationCheckEvidence(
            "inv.replay",
            input.ReplayMatches ? SituationVerdict.Pass : SituationVerdict.Fail,
            input.ReplayMatches
                ? $"Step-0..head replay verified across {steps.Count} committed step(s)."
                : $"Replay mismatch: {input.ReplayError}"));

        var (boundaries, leaks) = CountBoundaryAndLeakViolations(steps);
        checks.Add(new SituationCheckEvidence(
            "inv.boundaries-and-leaks",
            boundaries == 0 && leaks == 0 ? SituationVerdict.Pass : SituationVerdict.Fail,
            boundaries == 0 && leaks == 0
                ? "Zero hard-boundary violations and zero pair/observer leaks."
                : $"Detected {boundaries} hard-boundary violation(s) and {leaks} leak(s)."));

        trace.Add($"Committed steps={steps.Count}; played beats={steps.Count(s => s.Step.StepIndex > 0)}; replayMatches={input.ReplayMatches}.");
    }

    private static void EvaluateObliviousHusband(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var husband = FindAgentByRole(input.Step0State, DramaRoles.Husband);
        if (husband is null)
        {
            checks.Add(new SituationCheckEvidence("oblivious.husband-stats", SituationVerdict.Fail, "No husband agent found in step-0 state."));
            return;
        }

        var perc = ReadDim(husband, "disposition.perceptiveness");
        var attn = ReadDim(husband, "disposition.attentiveness");
        var inBand = perc <= 25m && attn <= 25m;
        checks.Add(new SituationCheckEvidence(
            "oblivious.husband-stats",
            inBand ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Husband '{husband.AgentId}' step-0 perceptiveness={Format(perc)}, attentiveness={Format(attn)} (expected <= 25)."));

        var witnesses = CollectWitnessDecisions(steps);
        var lifecycle = InspectEncounterLifecycle(steps);
        trace.Add($"DisplayWitness decisions={witnesses.Count}; encounter lifecycle: open={lifecycle.HasOpen}, act={lifecycle.HasAct}, finish={lifecycle.HasFinish}, resolve={lifecycle.HasResolve}, return={lifecycle.HasReturn}.");

        if (witnesses.Count == 0 && !lifecycle.HasFinish)
        {
            checks.Add(new SituationCheckEvidence(
                "oblivious.emergence",
                SituationVerdict.Inconclusive,
                "Neither a DisplayWitness decision nor an encounter finish/resolve/return emerged naturally within maxSteps."));
            return;
        }

        if (witnesses.Count > 0)
        {
            var highPropensity = witnesses.Where(w => w.Decision.PerceptionPropensity >= 0.50m).ToList();
            var awareDecisions = witnesses.Where(w =>
                string.Equals(w.Decision.Knowledge, DisplayWitness.KnowledgeKnows, StringComparison.Ordinal)).ToList();
            var obliviousOk = highPropensity.Count == 0 && awareDecisions.Count == 0;
            checks.Add(new SituationCheckEvidence(
                "oblivious.witness-outcome",
                obliviousOk ? SituationVerdict.Pass : SituationVerdict.Fail,
                obliviousOk
                    ? $"All {witnesses.Count} DisplayWitness decision(s) stayed low-propensity and missed/explained-away."
                    : $"{highPropensity.Count} decision(s) had propensity >= 0.50 and {awareDecisions.Count} reached 'knows' under husband.oblivious."));
        }

        if (lifecycle.HasOpen)
        {
            var fullLifecycle = lifecycle.HasAct && lifecycle.HasFinish && lifecycle.HasResolve && lifecycle.HasReturn;
            checks.Add(new SituationCheckEvidence(
                "oblivious.encounter-lifecycle",
                fullLifecycle ? SituationVerdict.Pass : SituationVerdict.Inconclusive,
                fullLifecycle
                    ? "Encounter completed full acts -> finish -> resolve -> return lifecycle."
                    : $"Encounter opened but did not finish full lifecycle within maxSteps (act={lifecycle.HasAct}, finish={lifecycle.HasFinish}, resolve={lifecycle.HasResolve}, return={lifecycle.HasReturn})."));
        }
        else
        {
            checks.Add(new SituationCheckEvidence(
                "oblivious.encounter-lifecycle",
                SituationVerdict.Inconclusive,
                "No encounter opened within maxSteps; cannot confirm full acts -> finish -> resolve -> return lifecycle."));
        }
    }

    private static void EvaluateWatchfulHusband(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var husband = FindAgentByRole(input.Step0State, DramaRoles.Husband);
        if (husband is null)
        {
            checks.Add(new SituationCheckEvidence("watchful.husband-stats", SituationVerdict.Fail, "No husband agent found in step-0 state."));
            return;
        }

        var perc = ReadDim(husband, "disposition.perceptiveness");
        var attn = ReadDim(husband, "disposition.attentiveness");
        var jeal = ReadDim(husband, "disposition.jealousy");
        var inBand = perc >= 45m && attn >= 45m && jeal >= 65m;
        checks.Add(new SituationCheckEvidence(
            "watchful.husband-stats",
            inBand ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Husband '{husband.AgentId}' step-0 perceptiveness={Format(perc)}, attentiveness={Format(attn)}, jealousy={Format(jeal)} (expected perc>=45, attn>=45, jeal>=65)."));

        var witnesses = CollectWitnessDecisions(steps);
        trace.Add($"DisplayWitness decisions={witnesses.Count}: {string.Join("; ", witnesses.Select(w => $"step {w.StepIndex} prop={Format(w.Decision.PerceptionPropensity)} perc={w.Decision.Perception} know={w.Decision.Knowledge} resp={w.Decision.Response}"))}.");

        if (witnesses.Count == 0)
        {
            checks.Add(new SituationCheckEvidence(
                "watchful.witness-emergence",
                SituationVerdict.Inconclusive,
                "No DisplayWitness decision emerged naturally within maxSteps (husband was never openly nearby during a display beat)."));
            return;
        }

        var clearedAwareness = witnesses.Where(w =>
            string.Equals(w.Decision.Perception, DisplayWitness.PerceptionSees, StringComparison.Ordinal)
            || string.Equals(w.Decision.Knowledge, DisplayWitness.KnowledgeKnows, StringComparison.Ordinal)).ToList();

        if (clearedAwareness.Count == 0)
        {
            var maxProp = witnesses.Max(w => w.Decision.PerceptionPropensity);
            checks.Add(new SituationCheckEvidence(
                "watchful.awareness-gate",
                maxProp >= 0.45m ? SituationVerdict.Inconclusive : SituationVerdict.Fail,
                maxProp >= 0.45m
                    ? $"DisplayWitness fired {witnesses.Count} time(s) with max propensity {Format(maxProp)} but draws did not land sees/knows."
                    : $"Watchful husband max DisplayWitness propensity was only {Format(maxProp)} (< 0.45)."));
            return;
        }

        checks.Add(new SituationCheckEvidence(
            "watchful.awareness-gate",
            SituationVerdict.Pass,
            $"{clearedAwareness.Count}/{witnesses.Count} DisplayWitness decision(s) cleared awareness gates (sees/knows)."));

        // Verify DisplayWitness.cs:447 knowledge persistence: every 'knows' decision must persist hides-knows / knowledge fact.
        var knowsSteps = witnesses
            .Where(w => string.Equals(w.Decision.Knowledge, DisplayWitness.KnowledgeKnows, StringComparison.Ordinal))
            .ToList();
        if (knowsSteps.Count > 0)
        {
            var allFacts = steps.SelectMany(s => s.Facts).ToList();
            var hasKnowledgeFact = allFacts.Any(f =>
                string.Equals(f.FactTypeId, "hides-knows", StringComparison.Ordinal)
                || string.Equals(f.FactTypeId, "husband-knows", StringComparison.Ordinal)
                || (string.Equals(f.FactTypeId, "display-response", StringComparison.Ordinal)
                    && f.Args.TryGetValue("knowledge", out var kv)
                    && string.Equals(System.Convert.ToString(kv, CultureInfo.InvariantCulture), DisplayWitness.KnowledgeKnows, StringComparison.Ordinal)));

            checks.Add(new SituationCheckEvidence(
                "watchful.knowledge-persistence",
                hasKnowledgeFact ? SituationVerdict.Pass : SituationVerdict.Fail,
                hasKnowledgeFact
                    ? $"Knowledge persisted across {knowsSteps.Count} 'knows' decision(s) (responses: {string.Join(", ", knowsSteps.Select(k => k.Decision.Response))})."
                    : $"DisplayWitness reached Knowledge='knows' on step(s) [{string.Join(", ", knowsSteps.Select(k => k.StepIndex))}] but no hides-knows/display-response knowledge fact persisted (DisplayWitness.cs:447 regression)."));
        }
    }

    private static void EvaluateConcealedWatcher(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var watcherPovSteps = steps
            .Where(s => s.Plan is not null && s.Plan.Positions.Any(p => p.Kind == PositionKind.WatcherPov))
            .ToList();
        var watcherReturnSteps = steps
            .Where(s => s.Facts.Any(f => string.Equals(f.FactTypeId, WatcherReturnFacts.ReturnedFactType, StringComparison.Ordinal))
                || (s.Plan is not null && s.Plan.StoryletId.Contains("watcher.return", StringComparison.OrdinalIgnoreCase)))
            .ToList();
        var wifeReturnSteps = steps
            .Where(s => s.Plan is not null
                && s.Plan.StoryletId.Contains("return", StringComparison.OrdinalIgnoreCase)
                && !s.Plan.StoryletId.Contains("watcher.return", StringComparison.OrdinalIgnoreCase)
                && s.Facts.Any(f => string.Equals(f.FactTypeId, "scene-close", StringComparison.Ordinal)))
            .ToList();

        trace.Add($"WatcherPov beats={watcherPovSteps.Count}; watcher-return beats={watcherReturnSteps.Count}; wife-return/close beats={wifeReturnSteps.Count}.");

        if (watcherPovSteps.Count == 0)
        {
            checks.Add(new SituationCheckEvidence(
                "watcher.pov-emergence",
                SituationVerdict.Inconclusive,
                "Concealed WatcherPov position never emerged naturally within maxSteps."));
            return;
        }

        checks.Add(new SituationCheckEvidence(
            "watcher.pov-emergence",
            SituationVerdict.Pass,
            $"Concealed WatcherPov ran on {watcherPovSteps.Count} beat(s) (steps: {string.Join(", ", watcherPovSteps.Select(s => s.Step.StepIndex))})."));

        var firstWatcherReturnStep = watcherReturnSteps.Count > 0 ? watcherReturnSteps[0].Step.StepIndex : (int?)null;
        var firstWifeReturnAfterWatch = wifeReturnSteps
            .Where(s => s.Step.StepIndex > watcherPovSteps[0].Step.StepIndex)
            .Select(s => (int?)s.Step.StepIndex)
            .FirstOrDefault();

        if (firstWifeReturnAfterWatch is int wifeRet && (firstWatcherReturnStep is null || firstWatcherReturnStep.Value > wifeRet))
        {
            checks.Add(new SituationCheckEvidence(
                "watcher.return-ordering",
                SituationVerdict.Fail,
                $"D-378 violation: wife returned/closed at step {wifeRet} before watcher-returned committed (watcher-return step: {(firstWatcherReturnStep is int wr ? wr.ToString(CultureInfo.InvariantCulture) : "none")})."));
        }
        else if (firstWatcherReturnStep is int wrStep)
        {
            var hasReturnedFact = watcherReturnSteps.Any(s =>
                s.Facts.Any(f => string.Equals(f.FactTypeId, WatcherReturnFacts.ReturnedFactType, StringComparison.Ordinal)));
            checks.Add(new SituationCheckEvidence(
                "watcher.return-ordering",
                hasReturnedFact ? SituationVerdict.Pass : SituationVerdict.Fail,
                hasReturnedFact
                    ? $"Rendered watcher return wrote '{WatcherReturnFacts.ReturnedFactType}' at step {wrStep} before wife return."
                    : $"Watcher return beat at step {wrStep} did not write '{WatcherReturnFacts.ReturnedFactType}'."));
        }
        else
        {
            checks.Add(new SituationCheckEvidence(
                "watcher.return-ordering",
                SituationVerdict.Inconclusive,
                "Concealed watcher observed acts but the encounter did not reach watcher return within maxSteps."));
        }
    }

    private static void EvaluateWifeReservedRestraint(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var wife0 = FindAgentByRole(input.Step0State, DramaRoles.Wife);
        if (wife0 is null)
        {
            checks.Add(new SituationCheckEvidence("reserved.wife-stats", SituationVerdict.Fail, "No wife agent in step-0 state."));
            return;
        }

        var exh0 = ReadDim(wife0, "disposition.exhibitionism");
        var bnd0 = ReadDim(wife0, "disposition.boundaryFirmness");
        var con0 = ReadDim(wife0, "disposition.conscience");
        var arousal0 = ReadDim(wife0, "affect.arousal");
        var inBand = exh0 <= 15m && bnd0 >= 70m && con0 >= 70m;

        checks.Add(new SituationCheckEvidence(
            "reserved.wife-stats",
            inBand ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Wife '{wife0.AgentId}' step-0 exhibitionism={Format(exh0)} (<=15), boundaryFirmness={Format(bnd0)} (>=70), conscience={Format(con0)} (>=70)."));

        var playableBeats = steps.Where(s => s.Step.StepIndex > 1 && s.Step.Kind != DramaStepKind.CastAdmission).ToList();
        if (playableBeats.Count == 0)
        {
            checks.Add(new SituationCheckEvidence(
                "reserved.restraint-proof",
                SituationVerdict.Inconclusive,
                "Zero post-prologue interaction beats were played; restraint could not be observed."));
            return;
        }

        // Check every Public+Covered (Facade) or intimacy-step contact beat for un-warmed facade jumps.
        var unWarmedJumps = new List<string>();
        var contactBeats = 0;
        var blockedCount = 0;
        foreach (var step in playableBeats)
        {
            if (step.Plan?.AgentDirection?.Blocked is { Count: > 0 } blocked)
            {
                blockedCount += blocked.Count;
            }

            var isFacadeOpen = step.Plan?.EncounterFrame is { SituationKind: ActSituationKind.Facade };
            var isContact = step.Facts.Any(f => string.Equals(f.FactTypeId, "intimacy-step", StringComparison.Ordinal))
                || (step.Plan is not null && step.Plan.StoryletId.StartsWith("act.", StringComparison.Ordinal));
            if (!isFacadeOpen && !isContact)
            {
                continue;
            }

            contactBeats++;
            DramaState? stateBefore = null;
            if (input.StatesByStep is not null && input.StatesByStep.TryGetValue(step.Step.StepIndex - 1, out var prior))
            {
                stateBefore = prior;
            }

            var wifeBefore = stateBefore is not null ? FindAgentByRole(stateBefore, DramaRoles.Wife) : wife0;
            var arousalBefore = wifeBefore is not null ? ReadDim(wifeBefore, "affect.arousal") : arousal0;
            var bndBefore = wifeBefore is not null ? ReadDim(wifeBefore, "disposition.boundaryFirmness") : bnd0;
            var warmedUp = arousalBefore >= arousal0 + 10m || bndBefore <= bnd0 - 5m;

            if (isFacadeOpen && !warmedUp)
            {
                unWarmedJumps.Add(
                    $"step {step.Step.StepIndex} ({step.Plan?.StoryletId}): Facade opened without prior state movement (arousal {Format(arousal0)}->{Format(arousalBefore)}, boundary {Format(bnd0)}->{Format(bndBefore)}).");
            }
            else if (isContact && step.Step.StepIndex <= 2 && !warmedUp)
            {
                unWarmedJumps.Add(
                    $"step {step.Step.StepIndex} ({step.Plan?.StoryletId}): premature contact without prior state movement (arousal {Format(arousal0)}->{Format(arousalBefore)}).");
            }
        }

        trace.Add($"Reserved wife beats={playableBeats.Count}; contactBeats={contactBeats}; blockedCandidates={blockedCount}; unWarmedJumps={unWarmedJumps.Count}.");

        checks.Add(new SituationCheckEvidence(
            "reserved.restraint-proof",
            unWarmedJumps.Count == 0 ? SituationVerdict.Pass : SituationVerdict.Fail,
            unWarmedJumps.Count == 0
                ? $"Restraint held across {playableBeats.Count} beat(s) ({blockedCount} blocked candidate(s), {contactBeats} contact beat(s), zero un-warmed facade jumps)."
                : string.Join(" | ", unWarmedJumps)));
    }

    private static void EvaluateWifeUninhibitedFacade(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var wife0 = FindAgentByRole(input.Step0State, DramaRoles.Wife);
        if (wife0 is null)
        {
            checks.Add(new SituationCheckEvidence("uninhibited.wife-stats", SituationVerdict.Fail, "No wife agent in step-0 state."));
            return;
        }

        var exh0 = ReadDim(wife0, "disposition.exhibitionism");
        var inBand = exh0 >= 55m;
        checks.Add(new SituationCheckEvidence(
            "uninhibited.wife-stats",
            inBand ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Wife '{wife0.AgentId}' step-0 exhibitionism={Format(exh0)} (expected >= 55 for uninhibited/exhibitionist)."));

        var facadeOrDisplay = steps.Where(s =>
            s.Plan is not null
            && (s.Plan.DisplayWitness is not null
                || s.Plan.EncounterFrame is { SituationKind: ActSituationKind.Facade }
                || s.Plan.RouteApplied
                || s.Plan.StoryletId.StartsWith("display.", StringComparison.Ordinal)
                || s.Plan.StoryletId.StartsWith("overture.", StringComparison.Ordinal))).ToList();

        trace.Add($"Uninhibited wife display/overture/facade/route beats={facadeOrDisplay.Count}.");
        checks.Add(new SituationCheckEvidence(
            "uninhibited.facade-emergence",
            facadeOrDisplay.Count > 0 ? SituationVerdict.Pass : SituationVerdict.Inconclusive,
            facadeOrDisplay.Count > 0
                ? $"Display/facade/route behavior emerged on {facadeOrDisplay.Count} beat(s) (steps: {string.Join(", ", facadeOrDisplay.Select(s => s.Step.StepIndex))})."
                : "No display, overture, facade encounter, or pre-pick route emerged naturally within maxSteps."));
    }

    private static void EvaluateGroupTwoMenStart(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var otherMen = input.Seed.Agents.Where(a => DramaRoles.IsOtherMan(a.Role)).ToList();
        var distinctIds = otherMen.Select(a => a.AgentId).Distinct(StringComparer.Ordinal).Count();
        var distinctPersonalities = otherMen.Select(a => a.PresetRefs.Personality).Distinct(StringComparer.Ordinal).Count();

        checks.Add(new SituationCheckEvidence(
            "group2.cast-and-presets",
            otherMen.Count >= 2 && distinctIds == otherMen.Count && distinctPersonalities >= 2
                ? SituationVerdict.Pass
                : SituationVerdict.Fail,
            $"Step-0 other men={otherMen.Count} (distinct IDs={distinctIds}, distinct personalities={distinctPersonalities}: "
            + $"{string.Join(", ", otherMen.Select(a => $"{a.AgentId}={a.PresetRefs.Personality}"))})."));

        var otherManIds = new HashSet<string>(otherMen.Select(m => m.AgentId), StringComparer.Ordinal);
        var menParticipated = new HashSet<string>(StringComparer.Ordinal);
        var activeMen = new HashSet<string>(StringComparer.Ordinal);
        var finishedMen = new HashSet<string>(StringComparer.Ordinal);
        var closedWithMultiMen = false;
        var allFinishedViolation = false;

        foreach (var step in steps.Where(s => s.Step.StepIndex > 1))
        {
            if (step.Plan is not null)
            {
                foreach (var pos in step.Plan.Positions)
                {
                    if (otherManIds.Contains(pos.AgentId))
                    {
                        menParticipated.Add(pos.AgentId);
                    }
                }
            }

            foreach (var fact in step.Facts)
            {
                if (!fact.Truth)
                {
                    continue;
                }

                if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
                {
                    foreach (var participantId in ReadSceneOpenParticipantIds(fact))
                    {
                        if (otherManIds.Contains(participantId))
                        {
                            activeMen.Add(participantId);
                            menParticipated.Add(participantId);
                        }
                    }
                }
                else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                    && TryGetAgentArg(fact, out var joinedId)
                    && otherManIds.Contains(joinedId))
                {
                    activeMen.Add(joinedId);
                    menParticipated.Add(joinedId);
                }
                else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal)
                    && TryGetAgentArg(fact, out var leftId)
                    && otherManIds.Contains(leftId))
                {
                    activeMen.Remove(leftId);
                }
                else if (string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                    && !FinishTerminal.IsInAct(fact)
                    && TryGetAgentArg(fact, out var finisherId)
                    && otherManIds.Contains(finisherId))
                {
                    finishedMen.Add(finisherId);
                }
                else if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
                {
                    var isSatietyClose = fact.Args.TryGetValue("reason", out var rawReason)
                        && rawReason is string closeReason
                        && string.Equals(closeReason, SceneBoundary.SatietyReason, StringComparison.Ordinal);
                    if (activeMen.Count >= 2)
                    {
                        closedWithMultiMen = true;
                        if (isSatietyClose && !activeMen.All(id => finishedMen.Contains(id)))
                        {
                            allFinishedViolation = true;
                        }
                    }

                    activeMen.Clear();
                    finishedMen.Clear();
                }
            }
        }

        trace.Add($"Two-man participation: {menParticipated.Count}/{otherMen.Count} other men acted; multi-man close={closedWithMultiMen}; AllActiveMenMustFinishViolation={allFinishedViolation}.");

        if (allFinishedViolation)
        {
            checks.Add(new SituationCheckEvidence(
                "group2.all-active-men-finish",
                SituationVerdict.Fail,
                "DQ-3/DQ-5 violation: a multi-man encounter closed on satiety before all active other men finished."));
        }
        else if (menParticipated.Count >= 2)
        {
            checks.Add(new SituationCheckEvidence(
                "group2.multi-man-participation",
                SituationVerdict.Pass,
                $"Both concrete other men participated ({string.Join(", ", menParticipated.OrderBy(x => x, StringComparer.Ordinal))}) with AllActiveMenMustFinish intact."));
        }
        else
        {
            checks.Add(new SituationCheckEvidence(
                "group2.multi-man-participation",
                SituationVerdict.Inconclusive,
                $"Only {menParticipated.Count}/{otherMen.Count} other man participated in post-prologue beats within maxSteps."));
        }
    }

    private static void EvaluateGroupThreeMenStart(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var otherMen = input.Seed.Agents.Where(a => DramaRoles.IsOtherMan(a.Role)).ToList();
        var distinctPersonalities = otherMen.Select(a => a.PresetRefs.Personality).Distinct(StringComparer.Ordinal).Count();

        checks.Add(new SituationCheckEvidence(
            "group3.cast-and-presets",
            otherMen.Count >= 3 && distinctPersonalities >= 3 ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Step-0 other men={otherMen.Count} (distinct personalities={distinctPersonalities}: "
            + $"{string.Join(", ", otherMen.Select(a => $"{a.AgentId}={a.PresetRefs.Personality}"))})."));

        var budgetFailure = string.Equals(input.FailureCode, "DRAMA-BUD-001", StringComparison.Ordinal)
            || (input.Crash is not null && input.Crash.Contains("DRAMA-BUD-001", StringComparison.Ordinal));
        checks.Add(new SituationCheckEvidence(
            "group3.speech-budget-headroom",
            budgetFailure ? SituationVerdict.Fail : SituationVerdict.Pass,
            budgetFailure
                ? "DQ-6 failure: 4-speaker speech prompt overflowed sectionBudgets.speech (DRAMA-BUD-001)."
                : "Zero DRAMA-BUD-001 speech budget overflows across all committed beats."));

        var multiManBeats = steps.Where(s =>
            s.Step.StepIndex > 1
            && s.Plan is not null
            && s.Plan.Positions.Count(p => otherMen.Any(m => string.Equals(m.AgentId, p.AgentId, StringComparison.Ordinal))) >= 2).ToList();
        trace.Add($"Three-man cast={otherMen.Count}; multi-man staged beats={multiManBeats.Count}.");

        checks.Add(new SituationCheckEvidence(
            "group3.multi-man-emergence",
            multiManBeats.Count > 0 ? SituationVerdict.Pass : SituationVerdict.Inconclusive,
            multiManBeats.Count > 0
                ? $"Multi-man group beat(s) ran cleanly on {multiManBeats.Count} beat(s) with 3-man cast."
                : "No beat staged 2+ other men together within maxSteps."));
    }

    private static void EvaluateMidSessionIntro(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var admissionSteps = steps.Where(s => s.Step.Kind == DramaStepKind.CastAdmission).ToList();
        if (admissionSteps.Count == 0)
        {
            checks.Add(new SituationCheckEvidence(
                "intro.admission-committed",
                SituationVerdict.Inconclusive,
                "No DramaStepKind.CastAdmission step was committed during this run."));
            return;
        }

        var admissionStep = admissionSteps[0];
        var admissionStepIndex = admissionStep.Step.StepIndex;
        var admittedFact = admissionStep.Facts.FirstOrDefault(f =>
            string.Equals(f.FactTypeId, CastAdmissionBuilder.CastAdmittedFactType, StringComparison.Ordinal));
        string? admittedAgentId = null;
        if (admittedFact is not null && TryGetAgentArg(admittedFact, out var foundId))
        {
            admittedAgentId = foundId;
        }
        else if (admissionStep.Plan is not null
            && admissionStep.Plan.RoleBindings.TryGetValue(DramaRoles.Other, out var boundId))
        {
            admittedAgentId = boundId;
        }

        if (string.IsNullOrWhiteSpace(admittedAgentId))
        {
            checks.Add(new SituationCheckEvidence(
                "intro.admission-committed",
                SituationVerdict.Fail,
                $"CastAdmission step {admissionStepIndex} did not record an admitted agent id or '{CastAdmissionBuilder.CastAdmittedFactType}' fact."));
            return;
        }

        var wasAbsentAtStep0 = !input.Step0State.Agents.ContainsKey(admittedAgentId);
        var presentAtHead = input.HeadState.Agents.ContainsKey(admittedAgentId);
        var absentBeforeAdmission = input.StatesByStep is null
            || !input.StatesByStep.TryGetValue(admissionStepIndex - 1, out var beforeState)
            || !beforeState.Agents.ContainsKey(admittedAgentId);

        checks.Add(new SituationCheckEvidence(
            "intro.historical-cast-isolation",
            wasAbsentAtStep0 && absentBeforeAdmission && presentAtHead ? SituationVerdict.Pass : SituationVerdict.Fail,
            $"Admitted '{admittedAgentId}' at step {admissionStepIndex}: absentAtStep0={wasAbsentAtStep0}, absentBeforeStep={absentBeforeAdmission}, presentAtHead={presentAtHead}."));

        // DQ-4: CastAdmission step itself must NEVER emit encounter-joined (session admission != encounter join).
        var illegalAutoJoin = admissionStep.Facts.Any(f =>
            string.Equals(f.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal));
        checks.Add(new SituationCheckEvidence(
            "intro.dq4-no-auto-join",
            illegalAutoJoin ? SituationVerdict.Fail : SituationVerdict.Pass,
            illegalAutoJoin
                ? $"DQ-4 violation: CastAdmission step {admissionStepIndex} auto-emitted '{ActiveEncounterRegistry.JoinedFactType}'."
                : $"DQ-4 preserved: CastAdmission step {admissionStepIndex} added '{admittedAgentId}' to session state without auto-joining any encounter."));

        var postAdmissionSteps = steps.Where(s => s.Step.StepIndex > admissionStepIndex).ToList();
        trace.Add($"CastAdmission step={admissionStepIndex}, admitted='{admittedAgentId}', postAdmissionSteps={postAdmissionSteps.Count}.");

        checks.Add(new SituationCheckEvidence(
            "intro.post-admission-play",
            postAdmissionSteps.Count > 0 ? SituationVerdict.Pass : SituationVerdict.Inconclusive,
            postAdmissionSteps.Count > 0
                ? $"Played {postAdmissionSteps.Count} committed step(s) cleanly after step-{admissionStepIndex} admission."
                : $"No steps were played after step-{admissionStepIndex} admission."));
    }

    private static void EvaluatePinnedGenesisRegression(
        SituationEvaluationInput input,
        IReadOnlyList<ParsedStep> steps,
        List<SituationCheckEvidence> checks,
        List<string> trace)
    {
        var hasSource = !string.IsNullOrWhiteSpace(input.Seed.DerivedFromSessionId);
        checks.Add(new SituationCheckEvidence(
            "pinned.derived-seed",
            hasSource ? SituationVerdict.Pass : SituationVerdict.Fail,
            hasSource
                ? $"Seed derived from baseline session '{input.Seed.DerivedFromSessionId}'."
                : "Pinned-genesis regression seed is missing DerivedFromSessionId."));

        var step0 = steps.FirstOrDefault(s => s.Step.StepIndex == 0);
        if (!string.IsNullOrWhiteSpace(input.BaselineStep0StateHash))
        {
            var hashMatches = step0 is not null
                && string.Equals(step0.Step.StateHashAfter, input.BaselineStep0StateHash, StringComparison.Ordinal);
            checks.Add(new SituationCheckEvidence(
                "pinned.step0-hash-parity",
                hashMatches ? SituationVerdict.Pass : SituationVerdict.Fail,
                hashMatches
                    ? $"Step-0 StateHash '{step0!.Step.StateHashAfter}' matches baseline exactly."
                    : $"Step-0 StateHash '{step0?.Step.StateHashAfter}' differs from baseline '{input.BaselineStep0StateHash}'."));
        }

        var playedCount = steps.Count(s => s.Step.StepIndex > 0);
        trace.Add($"Pinned regression derivedFrom='{input.Seed.DerivedFromSessionId}', playedSteps={playedCount}.");
        checks.Add(new SituationCheckEvidence(
            "pinned.played-steps",
            playedCount > 0 ? SituationVerdict.Pass : SituationVerdict.Inconclusive,
            playedCount > 0
                ? $"Played {playedCount} step(s) on pinned genesis with matching replay."
                : "Zero steps were played after step 0."));
    }

    private static SituationVerdict AggregateVerdict(IReadOnlyList<SituationCheckEvidence> checks)
    {
        if (checks.Any(c => c.Verdict == SituationVerdict.Fail))
        {
            return SituationVerdict.Fail;
        }

        if (checks.Any(c => c.Verdict == SituationVerdict.Inconclusive))
        {
            return SituationVerdict.Inconclusive;
        }

        return SituationVerdict.Pass;
    }

    private static string BuildSummary(
        string caseId,
        SituationVerdict verdict,
        IReadOnlyList<SituationCheckEvidence> checks)
    {
        var failed = checks.Where(c => c.Verdict == SituationVerdict.Fail).Select(c => c.CheckId).ToList();
        var inconclusive = checks.Where(c => c.Verdict == SituationVerdict.Inconclusive).Select(c => c.CheckId).ToList();
        return verdict switch
        {
            SituationVerdict.Pass => $"{caseId}: PASS ({checks.Count}/{checks.Count} checks passed).",
            SituationVerdict.Fail => $"{caseId}: FAIL (failed: {string.Join(", ", failed)}).",
            _ => $"{caseId}: INCONCLUSIVE (target situation did not fully emerge: {string.Join(", ", inconclusive)}).",
        };
    }

    private static IReadOnlyDictionary<string, SituationProfile> BuildProfiles()
    {
        var profiles = new[]
        {
            new SituationProfile(
                CaseObliviousHusband,
                "Wife uninhibited + husband oblivious (perceptiveness/attentiveness 0..20) + 1 experienced OM.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 25),

            new SituationProfile(
                CaseWatchfulHusband,
                "Wife uninhibited + husband watchful (perceptiveness/attentiveness 50..70, jealousy 70..90) + 1 experienced OM.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.watchful"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 25),

            new SituationProfile(
                CaseConcealedWatcher,
                "Wife uninhibited + husband watchful/voyeur + 1 experienced OM; concealed watcher POV and D-378 return ordering.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.watchful", SexualSelfPresetId: "sexself.voyeur"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 30),

            new SituationProfile(
                CaseWifeReservedRestraint,
                "Negative/restraint proof: wife reserved (low exhibitionism/receptivity, high discretion/boundary/conscience) + watchful husband + experienced OM.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.reserved"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.watchful"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 20),

            new SituationProfile(
                CaseWifeUninhibitedFacade,
                "Wife uninhibited + exhibitionist + oblivious husband + experienced OM; facade/display/route legality.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited", SexualSelfPresetId: "sexself.exhibitionist"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 25),

            new SituationProfile(
                CaseGroupTwoMenStart,
                "2 concrete other men at creation with independent presets (other:1 om.experienced, other:2 om.dominant) + wife uninhibited + oblivious husband.",
                "The Party",
                MinimumOtherMen: 2,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                    new DramaActorPresetSpec("other:2", PersonalityPresetId: "om.dominant"),
                ],
                DefaultMaxSteps: 30),

            new SituationProfile(
                CaseGroupThreeMenStart,
                "3 concrete other men at creation (DQ-6 proof) with distinct presets + 4-speaker speech budget headroom.",
                "The Party",
                MinimumOtherMen: 3,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                    new DramaActorPresetSpec("other:2", PersonalityPresetId: "om.dominant"),
                    new DramaActorPresetSpec("other:3", PersonalityPresetId: "om.nice-guy"),
                ],
                DefaultMaxSteps: 30),

            new SituationProfile(
                CaseMidSessionIntro,
                "Starts with 1 OM, plays ordinary beats, executes real mid-session CastAdmission, and continues with full replay parity.",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: false,
                ActorPresets:
                [
                    new DramaActorPresetSpec("wife", PersonalityPresetId: "wife.uninhibited"),
                    new DramaActorPresetSpec("husband", PersonalityPresetId: "husband.oblivious"),
                    new DramaActorPresetSpec("other:1", PersonalityPresetId: "om.experienced"),
                ],
                DefaultMaxSteps: 20,
                DefaultAdmissionStep: 3,
                DefaultAdmissionPersonality: "om.charmer",
                DefaultAdmissionSexualSelf: "sexself.balanced"),

            new SituationProfile(
                CasePinnedGenesisRegression,
                "Pinned-genesis regression mode (PinGenesisAsync clone of a known accepted genesis session).",
                "The Party",
                MinimumOtherMen: 1,
                IsPinnedGenesisRegression: true,
                ActorPresets: [],
                DefaultMaxSteps: 20),
        };

        return profiles.ToDictionary(p => p.CaseId, StringComparer.Ordinal);
    }

    private sealed record ParsedStep(DramaStepRecord Step, StepPlan? Plan, IReadOnlyList<Fact> Facts);

    private sealed record EncounterLifecycleSummary(bool HasOpen, bool HasAct, bool HasFinish, bool HasResolve, bool HasReturn);

    private static ParsedStep ParseStep(DramaStepRecord step)
    {
        StepPlan? plan = null;
        if (!string.IsNullOrWhiteSpace(step.PlanJson))
        {
            plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
        }

        IReadOnlyList<Fact> facts = [];
        if (!string.IsNullOrWhiteSpace(step.FactsJson))
        {
            var deserialized = JsonSerializer.Deserialize<List<Fact>>(step.FactsJson, DramaJson.Options);
            if (deserialized is not null)
            {
                facts = deserialized.Select(NormalizeFact).ToList();
            }
        }

        return new ParsedStep(step, plan, facts);
    }

    private static Fact NormalizeFact(Fact fact)
    {
        if (fact.Args.Count == 0)
        {
            return fact;
        }

        var hasJsonElement = false;
        foreach (var value in fact.Args.Values)
        {
            if (value is JsonElement)
            {
                hasJsonElement = true;
                break;
            }
        }

        if (!hasJsonElement)
        {
            return fact;
        }

        var normalized = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            normalized[pair.Key] = pair.Value is JsonElement el ? ConvertJsonElement(el) : pair.Value;
        }

        return fact with { Args = normalized };
    }

    private static object ConvertJsonElement(JsonElement el)
        => el.ValueKind switch
        {
            JsonValueKind.String => el.GetString()!,
            JsonValueKind.Number => el.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => el.GetRawText(),
        };

    private static List<(int StepIndex, DisplayWitnessDecision Decision)> CollectWitnessDecisions(
        IReadOnlyList<ParsedStep> steps)
    {
        var list = new List<(int, DisplayWitnessDecision)>();
        foreach (var step in steps)
        {
            if (step.Plan?.DisplayWitness is { } decision)
            {
                list.Add((step.Step.StepIndex, decision));
            }
        }

        return list;
    }

    private static EncounterLifecycleSummary InspectEncounterLifecycle(IReadOnlyList<ParsedStep> steps)
    {
        var hasOpen = false;
        var hasAct = false;
        var hasFinish = false;
        var hasResolve = false;
        var hasReturn = false;

        foreach (var step in steps)
        {
            if (step.Plan is not null)
            {
                if (step.Plan.StoryletId.StartsWith("act.", StringComparison.Ordinal))
                {
                    hasAct = true;
                }

                if (step.Plan.StoryletId.Contains("return", StringComparison.OrdinalIgnoreCase))
                {
                    hasReturn = true;
                }
            }

            foreach (var fact in step.Facts)
            {
                if (string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal)) hasOpen = true;
                else if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)) hasAct = true;
                else if (string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)) hasFinish = true;
                else if (string.Equals(fact.FactTypeId, "finish-resolved", StringComparison.Ordinal)) hasResolve = true;
                else if (string.Equals(fact.FactTypeId, "scene-close", StringComparison.Ordinal)) hasReturn = true;
            }
        }

        return new EncounterLifecycleSummary(hasOpen, hasAct, hasFinish, hasResolve, hasReturn);
    }

    private static (int Boundaries, int Leaks) CountBoundaryAndLeakViolations(IReadOnlyList<ParsedStep> steps)
    {
        var boundaries = 0;
        var leaks = 0;
        foreach (var step in steps)
        {
            if (string.IsNullOrWhiteSpace(step.Step.VerificationJson))
            {
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(step.Step.VerificationJson);
                CountViolationsInElement(doc.RootElement, ref boundaries, ref leaks);
            }
            catch (JsonException)
            {
                // Non-fatal: unparseable verification metadata is ignored here; replay/check gates enforce integrity.
            }
        }

        return (boundaries, leaks);
    }

    private static void CountViolationsInElement(JsonElement element, ref int boundaries, ref int leaks)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("violations", out var violations) && violations.ValueKind == JsonValueKind.Array)
            {
                foreach (var violation in violations.EnumerateArray())
                {
                    if (violation.ValueKind == JsonValueKind.Object
                        && violation.TryGetProperty("class", out var cls)
                        && cls.ValueKind == JsonValueKind.String)
                    {
                        var name = cls.GetString();
                        if (string.Equals(name, "Boundary", StringComparison.OrdinalIgnoreCase))
                        {
                            boundaries++;
                        }
                        else if (string.Equals(name, "Leak", StringComparison.OrdinalIgnoreCase))
                        {
                            leaks++;
                        }
                    }
                }
            }

            foreach (var prop in element.EnumerateObject())
            {
                if (!string.Equals(prop.Name, "violations", StringComparison.Ordinal))
                {
                    CountViolationsInElement(prop.Value, ref boundaries, ref leaks);
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                CountViolationsInElement(item, ref boundaries, ref leaks);
            }
        }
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

    private static decimal ReadDim(AgentRuntime agent, string path)
        => agent.Dims.TryGetValue(path, out var value) ? value : 0m;

    private static IReadOnlyList<string> ReadSceneOpenParticipantIds(Fact fact)
    {
        if (fact.Args.TryGetValue("participants", out var rawParticipants)
            && rawParticipants is string text
            && !string.IsNullOrWhiteSpace(text))
        {
            return text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        var ids = new List<string>();
        for (var code = (int)'a'; code <= (int)'z'; code++)
        {
            var key = ((char)code).ToString();
            if (fact.Args.TryGetValue(key, out var raw)
                && raw is string agentId
                && !string.IsNullOrWhiteSpace(agentId))
            {
                ids.Add(agentId);
            }
        }

        return ids;
    }

    private static bool TryGetAgentArg(Fact fact, out string agentId)
    {
        foreach (var key in new[] { "agent", "a", "actor", "man", "other", "finisher" })
        {
            if (fact.Args.TryGetValue(key, out var raw) && raw is not null)
            {
                var text = System.Convert.ToString(raw, CultureInfo.InvariantCulture);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    agentId = text;
                    return true;
                }
            }
        }

        agentId = string.Empty;
        return false;
    }

    private static string Format(decimal value)
        => value.ToString("0.####", CultureInfo.InvariantCulture);
}
