using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Events;

/// <summary>
/// B-170 DATA-MODEL section 13: every Drama debug event, in one place. Each factory fixes the event kind, the
/// <c>CorrelationId = StepId</c> contract, and the exact <c>MetadataJson</c> shape so the orchestrator, the repair loop,
/// the clients, and the genesis/catalog services cannot drift apart or invent a second payload shape.
/// <para>
/// Events reference journal ids (step, call, fact) instead of embedding prompts or transcripts, per ARCHITECTURE-V2
/// section 21. The sink remains the existing <see cref="IRolePlayDebugEventSink"/>.
/// </para>
/// </summary>
public static class DramaDebugEvents
{
    public const string StepStarted = "DramaStepStarted";
    public const string ConfigResolved = "DramaConfigResolved";
    public const string WorldAdvanced = "DramaWorldAdvanced";
    public const string IntentionsComputed = "DramaIntentionsComputed";
    public const string StoryletSelected = "DramaStoryletSelected";
    public const string CheckResolved = "DramaCheckResolved";
    public const string ContractIssued = "DramaContractIssued";
    public const string RenderCompleted = "DramaRenderCompleted";
    public const string VerifierResult = "DramaVerifierResult";
    public const string RepairAttempt = "DramaRepairAttempt";
    public const string ProseDeviation = "DramaProseDeviation";
    public const string ExtractionResult = "DramaExtractionResult";
    public const string FactCommitted = "DramaFactCommitted";
    public const string BeliefChanged = "DramaBeliefChanged";
    public const string MilestoneRecorded = "DramaMilestoneRecorded";
    public const string ArcRecognized = "DramaArcRecognized";
    public const string SteerApplied = "DramaSteerApplied";
    public const string BoundaryBlocked = "DramaBoundaryBlocked";
    public const string BoundaryAmbiguous = "DramaBoundaryAmbiguous";
    public const string GenesisCompleted = "DramaGenesisCompleted";
    public const string ProjectionFailed = "DramaProjectionFailed";
    public const string ProjectionRecovered = "DramaProjectionRecovered";
    /// <summary>D-192: the optional close/summary call failed or timed out; the step still committed without a summary.</summary>
    public const string SummaryFailed = "DramaSummaryFailed";
    public const string StepCommitted = "DramaStepCommitted";
    public const string StepFailed = "DramaStepFailed";
    public const string ThinEligibility = "DramaEligibilityThin";
    public const string CompletionDeferred = "DramaCompletionDeferred";
    public const string CompletionChosen = "DramaCompletionChosen";
    public const string EndingAvailable = "DramaEndingAvailable";
    public const string EndingTaken = "DramaEndingTaken";
    public const string SessionResumed = "DramaSessionResumed";
    public const string CastOffStage = "DramaCastOffStage";
    public const string CastIsolated = "DramaCastIsolated";

    /// <summary>THE CHOOSER (STEP 11): the activity's verdict and the four terms it was scored on.</summary>
    public const string ArenaChoice = "DramaArenaChoice";

    /// <summary>
    /// D-142 spec v2 §10.10: the act-budget record of one beat — the scene kind, the kind's budget, the acts landed, and
    /// whether an eligible finish was promoted and exempted from the escalation reservation. The plan carries the same
    /// record; this is its per-beat line in the debug log.
    /// </summary>
    public const string BudgetSpent = "DramaBudgetSpent";

    /// <summary>
    /// THE ACT CHAIN, STAGE BY STAGE (2026-11-29, operator request): one line per committed beat naming which of the four
    /// stages — select, draw, verify, record — failed for the act chain, with the act candidates' counts, the reasons they
    /// were refused, the scene kind and the rung's verdict. Without it every failure looks identical from outside ("no act").
    /// </summary>
    public const string ActChain = "DramaActChain";
    /// <summary>One principal agent the cast-off-stage guard named, with the display name the scenario authored.</summary>
    public sealed record OffStageAgent(string AgentId, string DisplayName);

    /// <summary>
    /// One principal the present-but-isolated guard named: who, which authored place, and for how many consecutive beats.
    /// <see cref="AtLeast"/> is true when the streak reached the oldest beat the guard read, so it may be longer.
    /// </summary>
    public sealed record IsolatedAgent(
        string AgentId,
        string DisplayName,
        string LocationId,
        string LocationLabel,
        int ConsecutiveBeats,
        bool AtLeast);

    /// <summary><c>{stepIndex, input}</c> where <c>input</c> is the classified step input.</summary>
    public static RolePlayDebugEventRecord StepStartedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string inputKind,
        IReadOnlyDictionary<string, string> operatorPositions,
        string? pickedStoryletId)
        => Create(
            sessionId,
            stepId,
            StepStarted,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} of session '{sessionId}' started ({inputKind}).",
            new
            {
                stepIndex,
                input = new
                {
                    kind = inputKind,
                    operatorPositions,
                    pickedStoryletId,
                },
            });

    /// <summary><c>{kind, entryId, version, scope, source}</c> — the winning catalog entry and its scope.</summary>
    public static RolePlayDebugEventRecord ConfigResolvedEvent(
        string sessionId,
        string kind,
        string entryId,
        int version,
        string scope,
        string source)
        => Create(
            sessionId,
            null,
            ConfigResolved,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Resolved {kind}/{entryId} from the {source} scope ({scope}).",
            new { kind, entryId, version, scope, source });

    /// <summary>
    /// STEP 11 — THE CHOOSER: one activity's verdict with the four terms it was scored on, verbatim from the journaled
    /// card (<c>arena drinks: pass (fit .2, opp 1, nov 1, pace .3)</c>). The transcript, run.json and the analyser print
    /// the same line, so a sweep reads one record per beat and never re-derives a score.
    /// </summary>
    public static RolePlayDebugEventRecord ArenaChoiceEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string line,
        string verdict,
        decimal score,
        int clockEnd)
        => Create(
            sessionId,
            stepId,
            ArenaChoice,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"{line} — the activity's verdict for step {stepIndex} (score {score:0.##}, clock {clockEnd}).",
            new
            {
                line,
                verdict,
                score,
                clockEnd,
            });

    /// <summary><c>{clockStart, clockEnd, tempo, draw}</c> plus the draw index for replay correlation.</summary>
    public static RolePlayDebugEventRecord WorldAdvancedEvent(
        string sessionId,
        string stepId,
        int clockStart,
        int clockEnd,
        string tempo,
        RngDraw draw)
        => Create(
            sessionId,
            stepId,
            WorldAdvanced,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Advanced the clock from {clockStart} to {clockEnd} minutes at '{tempo}'.",
            new
            {
                clockStart,
                clockEnd,
                tempo,
                draw = draw.Value,
                drawIndex = draw.Index,
            });

    /// <summary><c>{agents: {agentId: {agendaTag: strength}}}</c> from the derived-intentions snapshot.</summary>
    public static RolePlayDebugEventRecord IntentionsComputedEvent(
        string sessionId,
        string stepId,
        IntentionsSnapshot intentions)
        => Create(
            sessionId,
            stepId,
            IntentionsComputed,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Computed {intentions.Intentions.Count} live intention(s).",
            new { agents = intentions.ToEventPayload() });

    /// <summary>The DATA-MODEL 8 <c>EligibilityReport</c> itself.</summary>
    public static RolePlayDebugEventRecord StoryletSelectedEvent(
        string sessionId,
        string stepId,
        EligibilityReport report)
        => Create(
            sessionId,
            stepId,
            StoryletSelected,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Selected storylet '{report.Drawn}'.",
            report);

    /// <summary><c>{checkId, subject, propensity, terms, draw, outcome}</c>.</summary>
    public static RolePlayDebugEventRecord CheckResolvedEvent(
        string sessionId,
        string stepId,
        ResolvedCheck check)
        => Create(
            sessionId,
            stepId,
            CheckResolved,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Resolved check '{check.CheckId}' as '{check.OutcomeId}'.",
            new
            {
                checkId = check.CheckId,
                subject = check.SubjectAgentId,
                propensity = check.Propensity.Effective,
                terms = new
                {
                    raw = check.Propensity.Raw,
                    scale = check.Propensity.Scale,
                    effective = check.Propensity.Effective,
                },
                draw = check.Draw,
                outcome = check.OutcomeId,
            });

    /// <summary><c>{agentId, contract}</c>.</summary>
    public static RolePlayDebugEventRecord ContractIssuedEvent(
        string sessionId,
        string stepId,
        string agentId,
        string contract)
        => Create(
            sessionId,
            stepId,
            ContractIssued,
            "Information",
            actorName: agentId,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Issued the beat contract for '{agentId}'.",
            new { agentId, contract });

    /// <summary>
    /// <c>{agentId, callId, durationMs, channels: {public, covert, private} lengths}</c>; a render that did not parse
    /// reports <c>parsed: false</c> because it has no channels.
    /// </summary>
    public static RolePlayDebugEventRecord RenderCompletedEvent(
        string sessionId,
        string stepId,
        string agentId,
        DramaLlmCallRecord call,
        RenderRecord? record)
    {
        if (record is null)
        {
            return Create(
                sessionId,
                stepId,
                RenderCompleted,
                "Warning",
                agentId,
                call.ModelIdentifier,
                call.ProviderName,
                call.DurationMs,
                $"Rendered position '{agentId}' of step '{stepId}' (unparsed).",
                new { agentId, callId = call.CallId, durationMs = call.DurationMs, parsed = false });
        }

        var covertLength = 0;
        foreach (var segment in record.Covert)
        {
            covertLength += segment.Text.Length;
        }

        return Create(
            sessionId,
            stepId,
            RenderCompleted,
            "Information",
            agentId,
            call.ModelIdentifier,
            call.ProviderName,
            call.DurationMs,
            $"Rendered position '{agentId}' of step '{stepId}'.",
            new
            {
                agentId,
                callId = call.CallId,
                durationMs = call.DurationMs,
                channels = new
                {
                    @public = record.Public.Length,
                    covert = covertLength,
                    @private = record.Private.Length,
                },
            });
    }

    /// <summary>The DATA-MODEL 8 <c>VerificationRecord</c> as <c>{attempt, pass, violations}</c>.</summary>
    public static RolePlayDebugEventRecord VerifierResultEvent(
        string sessionId,
        string stepId,
        VerificationRecord record)
    {
        var violations = new List<object>(record.Violations.Count);
        foreach (var violation in record.Violations)
        {
            violations.Add(new
            {
                agentId = violation.AgentId,
                @class = VerificationClasses.Name(violation.Class),
                evidence = violation.Evidence,
            });
        }

        var severity = "Warning";
        if (record.Pass)
        {
            severity = "Information";
        }

        return Create(
            sessionId,
            stepId,
            VerifierResult,
            severity,
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            record.Pass
                ? $"Step '{stepId}' passed verification on attempt {record.Attempt}."
                : $"Step '{stepId}' reported {record.Violations.Count} violation(s) on attempt {record.Attempt}.",
            new { attempt = record.Attempt, pass = record.Pass, violations });
    }

    /// <summary><c>{agentId, attempt, violations}</c> before a re-render quotes the violations.</summary>
    public static RolePlayDebugEventRecord RepairAttemptEvent(
        string sessionId,
        string stepId,
        string agentId,
        int attempt,
        IReadOnlyList<VerificationViolation> violations)
    {
        var quoted = new List<object>(violations.Count);
        foreach (var violation in violations)
        {
            quoted.Add(new
            {
                @class = VerificationClasses.Name(violation.Class),
                evidence = violation.Evidence,
            });
        }

        return Create(
            sessionId,
            stepId,
            RepairAttempt,
            "Warning",
            agentId,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Re-rendering position '{agentId}' of step '{stepId}' (attempt {attempt}) with {violations.Count} violation(s) quoted.",
            new { agentId, attempt, violations = quoted });
    }

    /// <summary><c>{class, policy, evidence}</c> for an accepted deviation.</summary>
    public static RolePlayDebugEventRecord ProseDeviationEvent(
        string sessionId,
        string stepId,
        string agentId,
        VerificationClass violationClass,
        VerifierAction policy,
        string evidence)
        => Create(
            sessionId,
            stepId,
            ProseDeviation,
            "Warning",
            agentId,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' accepted a {VerificationClasses.Name(violationClass)} deviation.",
            new
            {
                @class = VerificationClasses.Name(violationClass),
                policy = policy.ToString(),
                evidence,
            });

    /// <summary>
    /// <c>{facts, discarded, unusable, reconciliation}</c> - the extraction output, its discarded claims, the record of an
    /// answer that stayed unreadable after its one repair, and its reconciliation. <paramref name="unusable"/> is null for
    /// a readable answer.
    /// </summary>
    public static RolePlayDebugEventRecord ExtractionResultEvent(
        string sessionId,
        string stepId,
        IReadOnlyList<ExtractedFact> facts,
        ReconciliationResult reconciliation,
        IReadOnlyList<ExtractionDiscard> discarded,
        ExtractionUnusable? unusable = null)
        => Create(
            sessionId,
            stepId,
            ExtractionResult,
            unusable is null ? "Information" : "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            unusable is null
                ? $"Step '{stepId}' extracted {facts.Count} load-bearing fact(s) and discarded {discarded.Count}."
                : $"Step '{stepId}' extracted {facts.Count} load-bearing fact(s); its extraction answer was unreadable "
                  + $"after one repair ({unusable.Code}), so the step treats it as silence and withholds any unconfirmed "
                  + "planned outcome.",
            new { facts, discarded, unusable, reconciliation });

    /// <summary><c>{factId, factTypeId, args, provenance, channel}</c> for one committed fact.</summary>
    public static RolePlayDebugEventRecord FactCommittedEvent(string sessionId, string stepId, Fact fact)
        => Create(
            sessionId,
            stepId,
            FactCommitted,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' committed fact '{fact.FactId}' ({fact.FactTypeId}).",
            new
            {
                factId = fact.FactId,
                factTypeId = fact.FactTypeId,
                args = fact.Args,
                provenance = fact.Provenance,
                channel = fact.Channel,
            });

    /// <summary><c>{holderId, propositionKey, before, after}</c>; null <paramref name="before"/> means no prior belief.</summary>
    public static RolePlayDebugEventRecord BeliefChangedEvent(
        string sessionId,
        string stepId,
        BeliefUpdate update,
        bool? before)
        => Create(
            sessionId,
            stepId,
            BeliefChanged,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' changed belief '{update.PropositionKey}' of '{update.HolderId}'.",
            new
            {
                holderId = update.HolderId,
                propositionKey = update.PropositionKey,
                before,
                after = update.BelievedValue,
            });

    /// <summary><c>{recognizerId, milestoneId, factId}</c>.</summary>
    public static RolePlayDebugEventRecord MilestoneRecordedEvent(
        string sessionId,
        string stepId,
        MilestoneUpdate milestone)
        => Create(
            sessionId,
            stepId,
            MilestoneRecorded,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' recorded milestone '{milestone.RecognizerId}:{milestone.MilestoneId}'.",
            new
            {
                recognizerId = milestone.RecognizerId,
                milestoneId = milestone.MilestoneId,
                factId = milestone.FactId,
            });

    /// <summary><c>{instanceId, recognizerId, bindings, basin?}</c>.</summary>
    public static RolePlayDebugEventRecord ArcRecognizedEvent(string sessionId, string stepId, ArcInstance arc)
        => Create(
            sessionId,
            stepId,
            ArcRecognized,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' recognized arc instance '{arc.InstanceId}' at basin '{arc.Basin}'.",
            new
            {
                instanceId = arc.InstanceId,
                recognizerId = arc.RecognizerId,
                bindings = arc.Bindings,
                basin = arc.Basin,
            });

    /// <summary><c>{text, target, rationalization?}</c> for an accepted operator steer.</summary>
    public static RolePlayDebugEventRecord SteerAppliedEvent(
        string sessionId,
        string stepId,
        string text,
        string target,
        string? rationalization)
        => Create(
            sessionId,
            stepId,
            SteerApplied,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' applied a steer to '{target}'.",
            new { text, target, rationalization });

    /// <summary><c>{ruleId, stage, evidence}</c> for a hard-boundary rejection.</summary>
    public static RolePlayDebugEventRecord BoundaryBlockedEvent(
        string sessionId,
        string stepId,
        string? ruleId,
        string stage,
        string evidence)
        => Create(
            sessionId,
            stepId,
            BoundaryBlocked,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' was blocked by a hard boundary at '{stage}'.",
            new { ruleId, stage, evidence });

    /// <summary>
    /// ATTRIBUTION (2026-11-23): <c>{stage, evidence}</c> for a boundary lexicon match whose PAIR could not be attributed.
    /// It is a warning, never a block: the prose stands and the step commits with the deviation. The measured regression
    /// was a heterosexual close failed as "a kiss between two men" by cue counting; the diagnostic exists so an ambiguous
    /// match is still visible without ever costing the night.
    /// </summary>
    public static RolePlayDebugEventRecord BoundaryAmbiguousEvent(
        string sessionId,
        string stepId,
        string stage,
        string evidence)
        => Create(
            sessionId,
            stepId,
            BoundaryAmbiguous,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step '{stepId}' matched a boundary term at '{stage}' whose pair could not be attributed (not blocked).",
            new { stage, evidence });

    /// <summary><c>{mode, acceptedBy, diagnostics, stateHash}</c>.</summary>
    public static RolePlayDebugEventRecord GenesisCompletedEvent(
        string sessionId,
        string stepId,
        string mode,
        string? acceptedBy,
        IReadOnlyList<GenesisDiagnostic> diagnostics,
        string stateHash)
        => Create(
            sessionId,
            stepId,
            GenesisCompleted,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Genesis accepted for session '{sessionId}' ({mode}).",
            new { mode, acceptedBy, diagnostics, stateHash });

    /// <summary><c>{stepIndex, code, error}</c>; the journal step is already committed when this is emitted.</summary>
    public static RolePlayDebugEventRecord ProjectionFailedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string? code,
        string? error)
        => Create(
            sessionId,
            stepId,
            ProjectionFailed,
            "Error",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} committed but its transcript projection failed.",
            new { stepIndex, code, error });

    /// <summary>
    /// D-192: <c>{stepIndex, code, error}</c> when the optional summary call failed or timed out. The step is committed; the
    /// summary is absent and the beat is readable without it.
    /// </summary>
    public static RolePlayDebugEventRecord SummaryFailedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string? code,
        string? error)
        => Create(
            sessionId,
            stepId,
            SummaryFailed,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} committed without a summary: the close call failed.",
            new { stepIndex, code, error });

    /// <summary>
    /// <c>{stepIndex, turnId}</c>: a lagging projection was drained (re-projected from the journal) before the next step
    /// played. DATA-MODEL 9.4 keeps the step committed; this event makes the recovery visible instead of silent.
    /// </summary>
    public static RolePlayDebugEventRecord ProjectionRecoveredEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string? turnId)
        => Create(
            sessionId,
            stepId,
            ProjectionRecovered,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex}'s transcript projection was caught up from the journal before the next step.",
            new { stepIndex, turnId });

    /// <summary><c>{stepIndex, stateHash, durationMs, calls}</c>.</summary>
    public static RolePlayDebugEventRecord StepCommittedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string stateHash,
        int durationMs,
        int calls)
        => Create(
            sessionId,
            stepId,
            StepCommitted,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs,
            $"Step {stepIndex} committed at state hash {stateHash}.",
            new { stepIndex, stateHash, durationMs, calls });

    /// <summary><c>{stepIndex, code, message, stage}</c> for a failed step attempt.</summary>
    public static RolePlayDebugEventRecord StepFailedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string code,
        string message,
        string stage)
        => Create(
            sessionId,
            stepId,
            StepFailed,
            "Error",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} failed at '{stage}' with {code}.",
            new { stepIndex, code, message, stage });

    /// <summary><c>{stepIndex, eligibleCount, blocked}</c> when the eligible set is thinner than two candidates.</summary>
    /// <summary>
    /// D-142 spec v2 §10.10: <c>{stepIndex, actKind, actBudget, actsLanded, finishPromoted, finishExempted}</c> on every
    /// beat whose scene kind carries an act budget. A spent budget with no promoted finish is not a failure: the brief
    /// closes with the return (spec §4).
    /// </summary>
    public static RolePlayDebugEventRecord BudgetSpentEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        DreamGenClone.Domain.RolePlay.Drama.Director.BudgetPromotion budget)
    {
        ArgumentNullException.ThrowIfNull(budget);

        return Create(
            sessionId,
            stepId,
            BudgetSpent,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex}: scene kind {budget.ActKind}, act budget {budget.ActBudget}, {budget.ActsLanded} act(s) "
            + $"landed — budget {(budget.Spent ? "spent" : "not spent")}, finish promoted={budget.FinishPromoted}, "
            + $"reservation exempted={budget.FinishExempted}.",
            new
            {
                stepIndex,
                actKind = budget.ActKind,
                actBudget = budget.ActBudget,
                actsLanded = budget.ActsLanded,
                spent = budget.Spent,
                finishAllowed = budget.FinishAllowed,
                finishPromoted = budget.FinishPromoted,
                finishExempted = budget.FinishExempted,
            });
    }

    /// <summary>
    /// THE ACT CHAIN (2026-11-29): which of the four stages failed for the act chain on this beat, with the evidence. See
    /// <see cref="DreamGenClone.Domain.RolePlay.Drama.Director.ActChainDiagnostic"/>.
    /// </summary>
    public static RolePlayDebugEventRecord ActChainEvent(
        string sessionId,
        string stepId,
        DreamGenClone.Domain.RolePlay.Drama.Director.ActChainDiagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);

        return Create(
            sessionId,
            stepId,
            ActChain,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {diagnostic.StepIndex} ({diagnostic.StoryletId}, kind {diagnostic.SceneKind}, scene "
            + $"{diagnostic.SceneNumber}): acts {diagnostic.ActDrawable}/{diagnostic.ActEligible}/"
            + $"{diagnostic.ActCandidates} drawable/eligible/candidates, selectedIsAct={diagnostic.SelectedIsAct}, "
            + $"rungEarned={diagnostic.RungEarned} — first failed stage: {diagnostic.FirstFailedStage}.",
            new
            {
                stepIndex = diagnostic.StepIndex,
                storyletId = diagnostic.StoryletId,
                sceneKind = diagnostic.SceneKind,
                sceneNumber = diagnostic.SceneNumber,
                actCandidates = diagnostic.ActCandidates,
                actEligible = diagnostic.ActEligible,
                actDrawable = diagnostic.ActDrawable,
                actBlockers = diagnostic.ActBlockers,
                selectedIsAct = diagnostic.SelectedIsAct,
                rungEarned = diagnostic.RungEarned,
                rungWithheldReason = diagnostic.RungWithheldReason,
                rungInput = diagnostic.RungInput,
                finishStorylet = diagnostic.FinishStorylet,
                firstFailedStage = diagnostic.FirstFailedStage,
            });
    }

    public static RolePlayDebugEventRecord ThinEligibilityEvent(        string sessionId,
        string stepId,
        int stepIndex,
        int eligibleCount,
        IReadOnlyList<string> blocked)
        => Create(
            sessionId,
            stepId,
            ThinEligibility,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} has only {eligibleCount} eligible storylet(s); the ambient floor is what keeps the session "
            + "playable.",
            new { stepIndex, eligibleCount, blocked });

    /// <summary>
    /// <c>{stepIndex, basins, closingStoryletId, reason}</c> when a closing is scheduled: THEME-ARC §5 requires the ending
    /// rule to be journaled, including why the chosen closing beat the alternative ("because &lt;theme&gt; was dominant").
    /// </summary>
    public static RolePlayDebugEventRecord CompletionChosenEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        IReadOnlyList<string> basins,
        string closingStoryletId,
        string reason)
        => Create(
            sessionId,
            stepId,
            CompletionChosen,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} reached basin(s) [{string.Join(", ", basins)}] and scheduled '{closingStoryletId}'.",
            new { stepIndex, basins, closingStoryletId, reason });

    /// <summary>
    /// <c>{stepIndex, basins, reason}</c> when the arcs rest in a basin but no closing storylet declares it: the session
    /// continues (completion is never failed by a missing closing) and the diagnostic names the uncovered basins.
    /// </summary>
    public static RolePlayDebugEventRecord CompletionDeferredEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        IReadOnlyList<string> basins,
        string reason)
        => Create(
            sessionId,
            stepId,
            CompletionDeferred,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} reached basin(s) [{string.Join(", ", basins)}] with no covering closing; the session "
            + "continues.",
            new { stepIndex, basins, reason });

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): <c>{stepIndex, closingStoryletId, basins, reason}</c> when a
    /// TERMINAL basin made an ending available. Nothing is scheduled; the session stays Running and keeps playing, and
    /// the operator takes the ending with the explicit end-session action (the closing id is recomputed then).
    /// </summary>
    public static RolePlayDebugEventRecord EndingAvailableEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string closingStoryletId,
        IReadOnlyList<string> basins,
        string reason)
        => Create(
            sessionId,
            stepId,
            EndingAvailable,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} reached basin(s) [{string.Join(", ", basins)}]: an ending is available "
            + $"('{closingStoryletId}'). The session continues until the operator takes it.",
            new { stepIndex, closingStoryletId, basins, reason });

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: <c>{stepIndex, closingStoryletId, basins, reason}</c> when the operator took the
    /// ending and its closing step COMMITTED (so `ending taken` can never name a closing that failed to play).
    /// </summary>
    public static RolePlayDebugEventRecord EndingTakenEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        string closingStoryletId,
        IReadOnlyList<string> basins,
        string reason)
        => Create(
            sessionId,
            stepId,
            EndingTaken,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} took the ending ('{closingStoryletId}') and committed its closing.",
            new { stepIndex, closingStoryletId, basins, reason });

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: <c>{fromStatus, headStepIndex}</c> when a Completed session was resumed to
    /// Running. The journal, the facts and the state stay intact; play continues from the next beat.
    /// </summary>
    public static RolePlayDebugEventRecord SessionResumedEvent(
        string sessionId,
        int headStepIndex,
        string fromStatus)
        => Create(
            sessionId,
            null,
            SessionResumed,
            "Information",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Session '{sessionId}' resumed from {fromStatus} at head step {headStepIndex}; the completion record is "
            + "cleared and play continues.",
            new { fromStatus, headStepIndex });

    /// <summary>
    /// <c>{stepIndex, agents: [{agentId, displayName}], countedAsDeviation}</c> when a committed state leaves every
    /// principal character off stage (only the background cast remains), or an off-stage principal the story still
    /// depends on: one bound to an active arc. ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17).
    /// It never fails the step - a story's ending may legitimately empty the stage - but the shape is never silent.
    /// </summary>
    public static RolePlayDebugEventRecord CastOffStageEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        IReadOnlyList<OffStageAgent> agents,
        bool countedAsDeviation)
        => Create(
            sessionId,
            stepId,
            CastOffStage,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} committed with principal character(s) off stage ("
            + string.Join(", ", agents.Select(agent => agent.DisplayName + " (" + agent.AgentId + ")"))
            + "); the story's own cast is missing from the stage.",
            new
            {
                stepIndex,
                agents = agents.Select(agent => new { agentId = agent.AgentId, displayName = agent.DisplayName }).ToList(),
                countedAsDeviation,
            });

    /// <summary>
    /// <c>{stepIndex, agents: [{agentId, displayName, locationId, locationLabel, consecutiveBeats, atLeast}],
    /// thresholdBeats, countedAsDeviation}</c> when a committed state leaves a principal character present but isolated -
    /// on stage, in a place with no other principal - for more consecutive beats than the guard's threshold.
    /// ARCHITECTURE-V2 section 16.1 rule 7 (proposed 2026-11-18). It never fails the step: it is a diagnostic, not a
    /// director input, and a stranded character is a fact about staging rather than a reason to reject prose.
    /// </summary>
    public static RolePlayDebugEventRecord CastIsolatedEvent(
        string sessionId,
        string stepId,
        int stepIndex,
        IReadOnlyList<IsolatedAgent> agents,
        int thresholdBeats,
        bool countedAsDeviation)
        => Create(
            sessionId,
            stepId,
            CastIsolated,
            "Warning",
            actorName: null,
            modelIdentifier: null,
            providerName: null,
            durationMs: null,
            $"Step {stepIndex} committed with principal character(s) present but isolated ("
            + string.Join(", ", agents.Select(agent => Wording(agent)))
            + "); they are on stage but in no scene with another principal.",
            new
            {
                stepIndex,
                agents = agents.Select(agent => new
                {
                    agentId = agent.AgentId,
                    displayName = agent.DisplayName,
                    locationId = agent.LocationId,
                    locationLabel = agent.LocationLabel,
                    consecutiveBeats = agent.ConsecutiveBeats,
                    atLeast = agent.AtLeast,
                }).ToList(),
                thresholdBeats,
                countedAsDeviation,
            });

    private static string Wording(IsolatedAgent agent)
    {
        var place = string.IsNullOrWhiteSpace(agent.LocationLabel) ? agent.LocationId : agent.LocationLabel;
        var beats = agent.AtLeast
            ? "at least " + agent.ConsecutiveBeats.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : agent.ConsecutiveBeats.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return agent.DisplayName + " (" + agent.AgentId + ") alone in " + place + " for " + beats + " beat(s)";
    }

    private static RolePlayDebugEventRecord Create(
        string sessionId,
        string? correlationId,
        string eventKind,
        string severity,
        string? actorName,
        string? modelIdentifier,
        string? providerName,
        int? durationMs,
        string summary,
        object metadata)
        => new()
        {
            SessionId = sessionId,
            CorrelationId = correlationId,
            EventKind = eventKind,
            Severity = severity,
            ActorName = actorName,
            ModelIdentifier = modelIdentifier,
            ProviderName = providerName,
            DurationMs = durationMs,
            Summary = summary,
            MetadataJson = JsonSerializer.Serialize(metadata, DramaJson.Options),
        };
}
