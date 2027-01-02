using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// B-170 T-S2-39 / ARCHITECTURE-V2 section 7: the 13-stage step orchestrator. It runs stages 0-12 in order Ã¢â‚¬â€ advance the
/// clock, drift and derive intentions, select, bind, intensify and build contracts, build views and prompts, render,
/// verify and repair (RepairLoop), close, extract, reconcile, commit, project, and completion Ã¢â‚¬â€ and owns the atomic
/// commit boundary.
/// <para>
/// Atomicity: the step builds the full state delta in memory. Nothing is written until every deterministic layer and
/// every LLM output has succeeded, and then the step row (with its deltas), its LLM calls, the after-state snapshot, and
/// its committed facts are appended in one journal transaction. A step the configured policy rejects is journaled as
/// <see cref="DramaStepStatus.Failed"/> and returns its code; an engine failure journals the failed attempt and rethrows.
/// In both cases <see cref="DramaState"/> and the session head are unchanged. LLM calls made before a failure are
/// journaled through <see cref="IDramaJournalStore.AppendLlmCallsAsync"/>.
/// </para>
/// <para>
/// Stage 11 is the projector seam (<see cref="IDramaStepProjector"/>); T-S2-41 injects the compatibility projector. Its
/// failure is a value the step still reports, but a lagging <c>ProjectionStepIndex</c> is drained (re-projected from the
/// journal, bounded and retried) before the next step plays; a projection that keeps failing is one legible
/// <c>DRAMA-PRJ-001</c> naming the step and the cause, never a silent dead end (DATA-MODEL 9.4,
/// <c>DramaStepOrchestrator.Projection.cs</c>).
/// </para>
/// </summary>
public sealed partial class DramaStepOrchestrator
{
    private const string StepStartedEvent = DramaDebugEvents.StepStarted;
    private const string WorldAdvancedEvent = DramaDebugEvents.WorldAdvanced;
    private const string IntentionsComputedEvent = DramaDebugEvents.IntentionsComputed;
    private const string StoryletSelectedEvent = DramaDebugEvents.StoryletSelected;
    private const string CheckResolvedEvent = DramaDebugEvents.CheckResolved;
    private const string ContractIssuedEvent = DramaDebugEvents.ContractIssued;
    private const string ExtractionResultEvent = DramaDebugEvents.ExtractionResult;
    private const string ProseDeviationEvent = DramaDebugEvents.ProseDeviation;
    private const string CastOffStageEvent = DramaDebugEvents.CastOffStage;
    private const string StepCommittedEvent = DramaDebugEvents.StepCommitted;
    private const string StepFailedEvent = DramaDebugEvents.StepFailed;
    private const string ProjectionFailedEvent = DramaDebugEvents.ProjectionFailed;

    internal static IReadOnlyList<GarmentAssertion> RequireContractGarments(ContractSet contracts, int stepIndex)
        => contracts.Garments ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"ContractBuilder returned a null garment assertion list for step {stepIndex}.");

    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly DramaReplayer _replayer;
    private readonly DramaStepCatalogBuilder _catalogBuilder;
    private readonly IDramaCloseClient _close;
    private readonly IDramaExtractionClient _extraction;
    private readonly RepairLoop _repairLoop;
    private readonly IDramaStepProjector _projector;
    private readonly IRolePlayDebugEventSink _debugEvents;
    private readonly DramaProjectionPolicy _projectionPolicy;
    private readonly DramaClosePolicy _closePolicy;
    private readonly IFinishMoveChooser? _finishChooser;
    private readonly DreamGenClone.Application.RolePlay.IWardrobeLeanRuleRepository? _wardrobeLeanRules;

    public DramaStepOrchestrator(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        DramaReplayer replayer,
        DramaStepCatalogBuilder catalogBuilder,
        IDramaCloseClient close,
        IDramaExtractionClient extraction,
        RepairLoop repairLoop,
        IDramaStepProjector projector,
        IRolePlayDebugEventSink debugEvents,
        IFinishMoveChooser? finishChooser = null)
        : this(
            sessions,
            journal,
            replayer,
            catalogBuilder,
            close,
            extraction,
            repairLoop,
            projector,
            debugEvents,
            DramaProjectionPolicy.Default,
            finishChooser: finishChooser)
    {
    }

    public DramaStepOrchestrator(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        DramaReplayer replayer,
        DramaStepCatalogBuilder catalogBuilder,
        IDramaCloseClient close,
        IDramaExtractionClient extraction,
        RepairLoop repairLoop,
        IDramaStepProjector projector,
        IRolePlayDebugEventSink debugEvents,
        DramaProjectionPolicy projectionPolicy,
        DreamGenClone.Application.RolePlay.IWardrobeLeanRuleRepository? wardrobeLeanRules = null,
        DramaClosePolicy? closePolicy = null,
        IFinishMoveChooser? finishChooser = null)
    {
        _sessions = sessions;
        _journal = journal;
        _replayer = replayer;
        _catalogBuilder = catalogBuilder;
        _close = close;
        _extraction = extraction;
        _repairLoop = repairLoop;
        _projector = projector;
        _debugEvents = debugEvents;
        _projectionPolicy = projectionPolicy;
        _closePolicy = closePolicy ?? DramaClosePolicy.Default;
        _finishChooser = finishChooser;
        _wardrobeLeanRules = wardrobeLeanRules;
    }

    /// <summary>Plays one plain Continue step (the session service's entry point).</summary>
    public Task<DramaStepResult> PlayStepAsync(string sessionId, CancellationToken cancellationToken = default)
        => PlayStepAsync(DramaStepRequest.Continue(sessionId), cancellationToken);

    /// <summary>
    /// CONCURRENT PLAY GUARD (2026-12-11, session 9ca16636): two circuits (or a double-clicked Auto-Play) can both read the
    /// same head and plan the same step index; the first insert then wins and the second hits
    /// <c>UNIQUE constraint failed: DramaSteps.SessionId, DramaSteps.StepIndex</c>, which escaped the component and
    /// killed the Blazor circuit ("An unhandled error has occurred. Reload"). One gate per session serializes the step:
    /// the second call waits, then reads the advanced head and plays the NEXT step instead of duplicating the first.
    /// </summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> SessionStepGates = new(StringComparer.Ordinal);

    /// <summary>The per-session step lock; play, retries, and mid-session cast admission all serialize through it.</summary>
    internal static async Task<T> WithSessionStepGateAsync<T>(
        string sessionId,
        Func<Task<T>> work,
        CancellationToken cancellationToken)
    {
        var gate = SessionStepGates.GetOrAdd(sessionId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await work().ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Plays one step with an explicit input (operator positions and/or a picked storylet). The session must be
    /// <c>Ready</c> or <c>Running</c>, its genesis seed accepted, and its projection caught up.
    /// </summary>
    public Task<DramaStepResult> PlayStepAsync(
        DramaStepRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);

        return WithSessionStepGateAsync(
            request.SessionId,
            () => PlayStepCoreAsync(request, cancellationToken),
            cancellationToken);
    }

    private async Task<DramaStepResult> PlayStepCoreAsync(
        DramaStepRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);

        var session = await RequireSessionAsync(request.SessionId, cancellationToken);
        RequireLiveSchema(session);
        RequirePlayable(session);

        var settings = ParseSettings(session);
        // The request carries an override for this beat only; the session settings carry the standing choice.
        var granularity = request.Granularity is { } requested ? requested : settings.Granularity;
        var committedSteps = await _journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken);
        var head = await LoadHeadAsync(session, cancellationToken);
        var stepIndex = session.HeadStepIndex + 1;
        var catalog = await _catalogBuilder.LoadAsync(session, settings, committedSteps, stepIndex, cancellationToken);

        // DATA-MODEL 9.4: no step may be played past an unprojected one. That invariant is enforced by CATCHING the
        // transcript up here, under a bounded budget with a retry per step, instead of refusing the step: a projection
        // that lagged (a failed write, a process that stopped between commit and projection, a session restored from a
        // backup) is repaired before the next beat, and only a projection that genuinely keeps failing is an error - one
        // that names the step and the cause and says the journal is intact.
        if (session.ProjectionStepIndex < session.HeadStepIndex)
        {
            session = await DrainProjectionAsync(session, head, committedSteps, catalog, cancellationToken);
        }

        var attempt = await NextAttemptAsync(session.SessionId, stepIndex, cancellationToken);
        var stepId = BuildStepId(session.SessionId, stepIndex, attempt);

        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a COMPLETED session can be resumed, which clears its completion
        // RECORD on the session header but leaves the journal (and its committed closing step) intact. The head snapshot
        // still carries the old Completion; the next step must ignore it (it is history) and clear it in its own delta,
        // so replay stays exact. This derivation is the single definition of "the completion record was cleared".
        var completionCleared = CompletionWasCleared(session);

        // ENDINGS ARE OFFERED, NOT FORCED: taking the ending is an explicit operator action. The closing id is computed
        // HERE, at the moment the ending is taken, over the current reached basins with the existing preference rule -
        // never at the moment the offer was first recorded.
        Completion? takenCompletion = null;
        if (request.EndSession)
        {
            takenCompletion = ResolveEndingAtTake(session, catalog, head, completionCleared);
        }

        // Step 1 of every session is the scenario's prologue: it is SCHEDULED, never drawn (the selector is never asked
        // to choose it). The prologue RE-ISSUES as another Opening step while any of its declared aspects is still
        // unestablished; that decision is made from committed facts, never from a step counter. Once the last committed
        // step is not the prologue, the prologue is never drawn again: ordinary play has begun and the selector excludes
        // its storylet. A session whose completion is already scheduled still opens with its prologue first.
        // D-527 Slice 6C (I-68): a CastAdmission step is not a story beat, so an admission right after genesis still
        // opens with the prologue (on the expanded cast), and an admission during an unfinished prologue still lets the
        // prologue finish its missing aspects.
        var prologueMissing = PrologueAspectProgress.Missing(catalog.Setup, head);
        var lastStoryStep = LastNonAdmissionStep(committedSteps);
        var onlyGenesisOrAdmission = committedSteps.Count > 0
            && (lastStoryStep is null || lastStoryStep.Kind == DramaStepKind.Genesis);
        var lastStepWasOpening = lastStoryStep is { Kind: DramaStepKind.Opening };
        var kind = DramaStepKind.Moment;
        if (request.EndSession)
        {
            // The take is the closing step, whatever else the state would have made the next beat.
            kind = DramaStepKind.Closing;
        }
        else if (head.StepIndex == 0 || onlyGenesisOrAdmission || (lastStepWasOpening && prologueMissing.Count > 0))
        {
            kind = DramaStepKind.Opening;
        }
        else if (head.Completion?.ClosingStoryletId is not null && !completionCleared)
        {
            kind = DramaStepKind.Closing;
        }

        var journal = new StepAttempt(
            stepId,
            stepIndex,
            attempt,
            kind,
            BuildInputJson(request, granularity),
            StateHasher.Compute(head))
        {
            ClockStart = head.Clock.Minute,
            ClockEnd = head.Clock.Minute,
            ClosingStoryletId = takenCompletion?.ClosingStoryletId,
            TakenCompletion = takenCompletion,
        };

        await _debugEvents.WriteAsync(
            DramaDebugEvents.StepStartedEvent(
                session.SessionId,
                stepId,
                stepIndex,
                InputKind(request),
                request.OperatorPositions,
                request.PickedStoryletId),
            cancellationToken);

        try
        {
            return await RunStagesAsync(
                session,
                settings,
                catalog,
                head,
                committedSteps,
                request,
                journal,
                completionCleared,
                cancellationToken);
        }
        catch (DramaConfigurationException ex) when (IsStepFailureCode(ex.Code))
        {
            await JournalFailureAsync(session, journal, ex.Code, ex.Message, cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Plays steps until the session is <c>Completed</c>, a step fails, or <c>EngineSettings.autoPlay.maxSteps</c> is
    /// reached. A failing step is reported, not swallowed (T-S2-58: the failure shows its code).
    /// </summary>
    public Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default)
        => PlayToEndAsync(sessionId, agentDirected: false, cancellationToken);

    /// <summary>
    /// D-175 (2026-12-04, operator: "the manager setting is NOT on"): the APP's auto-play. The encounter manager /
    /// director (D-168) runs only when <see cref="DramaStepRequest.AgentDirected"/> is set on the step request, so the
    /// app's auto-play sets it on every step. The engine's plain overload above stays off, keeping the harness's plain
    /// determinism unchanged.
    /// </summary>
    public async Task<DramaAutoPlayResult> PlayToEndAsync(
        string sessionId,
        bool agentDirected,
        CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        if (session.Status == DramaSessionStatus.Completed)
        {
            return new DramaAutoPlayResult([], true, false, null);
        }

        var settings = ParseSettings(session);
        var catalog = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);
        if (catalog.Engine.AutoPlay.MaxSteps < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='engine' field 'autoPlay.maxSteps': "
                + $"{catalog.Engine.AutoPlay.MaxSteps} must be at least 1.");
        }

        return await PlayLoopAsync(sessionId, catalog.Engine.AutoPlay.MaxSteps, agentDirected, cancellationToken);
    }

    /// <summary>Plays at most <paramref name="maxSteps"/> steps (the harness and the first-run test use this form).</summary>
    public async Task<DramaAutoPlayResult> PlayToEndAsync(
        string sessionId,
        int maxSteps,
        CancellationToken cancellationToken = default)
    {
        if (maxSteps < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSteps), maxSteps, "The auto-play step limit must be at least 1.");
        }

        return await PlayLoopAsync(sessionId, maxSteps, agentDirected: false, cancellationToken);
    }

    private Task<DramaAutoPlayResult> PlayLoopAsync(
        string sessionId,
        int maxSteps,
        bool agentDirected,
        CancellationToken cancellationToken)
        => DramaAutoPlay.RunAsync(
            token => PlayStepAsync(
                DramaStepRequest.Continue(sessionId, granularity: null, agentDirected: agentDirected),
                token),
            maxSteps,
            cancellationToken);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED (operator request 2026-11-22): the explicit operator action that TAKES the ending
    /// that is available now. The closing storylet is re-evaluated over the current reached basins, with the existing
    /// preference rule, at the moment this runs Ã¢â‚¬â€ not at the moment the offer was first recorded Ã¢â‚¬â€ and the chosen
    /// closing plays as one committed <c>Closing</c> step that makes the session <c>Completed</c>. A terminal basin
    /// never does this on its own; the span end still forces the closing.
    /// </summary>
    public Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default)
        => PlayStepAsync(DramaStepRequest.Ending(sessionId), cancellationToken);

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: resumes a <c>Completed</c> session. Its status returns to <c>Running</c> and its
    /// completion record is cleared; the journal (including the committed closing beat and its prose), the facts and the
    /// state are untouched, so play continues from the next beat. The next step ignores and clears the stale head
    /// completion in its own delta, which keeps replay exact. A session that is already in play is returned unchanged:
    /// resume must never clear a completion that is legitimately scheduled (the span-end forced closing).
    /// </summary>
    public async Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await RequireSessionAsync(sessionId, cancellationToken);
        switch (session.Status)
        {
            case DramaSessionStatus.Completed:
                break;
            case DramaSessionStatus.Running:
            case DramaSessionStatus.Ready:
                return session;
            case DramaSessionStatus.Genesis:
            case DramaSessionStatus.Failed:
            default:
                throw new DramaConfigurationException(
                    "DRAMA-END-002",
                    $"Session '{sessionId}' is {session.Status}; only a Completed session can be resumed.");
        }

        var resumed = session with
        {
            Status = DramaSessionStatus.Running,
            // The completion RECORD is cleared. The head snapshot keeps the committed closing's Completion as journal
            // history; the next step's delta clears it (the CompletionCleared flag makes that step ignore it), so the
            // replayed state matches the committed one exactly.
            CompletionJson = null,
            CompletionCleared = true,
            UpdatedUtc = DateTime.UtcNow,
        };
        await _sessions.UpsertSessionAsync(resumed, cancellationToken);
        await _debugEvents.WriteAsync(
            DramaDebugEvents.SessionResumedEvent(
                sessionId,
                session.HeadStepIndex,
                DramaSessionStatus.Completed.ToString()),
            cancellationToken);
        return resumed;
    }

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: the single definition of "the session's completion record was cleared by a
    /// resume". It is the explicit <see cref="DramaSessionRecord.CompletionCleared"/> flag (set by
    /// <see cref="ResumeAsync"/>, reset by the next committed step) so a journal whose header record is null beside a
    /// head completion Ã¢â‚¬â€ every test fixture, for one Ã¢â‚¬â€ is never mistaken for a resume.
    /// </summary>
    private static bool CompletionWasCleared(DramaSessionRecord session)
        => session.CompletionCleared;

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED: the closing the operator's take resolves, computed NOW over the current reached
    /// basins with the existing preference rule. A terminal basin (or the span end, or an already-scheduled completion)
    /// gives the choice; when neither holds, the content's declared <c>unnamed</c> closing is the ending the night earns
    /// (A-42: the story can always end). Only content that declares no unnamed closing at all refuses the take.
    /// </summary>
    private static Completion ResolveEndingAtTake(
        DramaSessionRecord session,
        DramaStepCatalog catalog,
        DramaState head,
        bool completionCleared)
    {
        var state = completionCleared ? head with { Completion = null } : head;
        var evaluation = CompletionCheck.Evaluate(new CompletionInput(
            state,
            catalog.Timeframe,
            catalog.Storylets,
            ClosingStepPlayed: false,
            catalog.Recognizers,
            CompletionCheck.HorizonMinuteOf(catalog.Timeframe, catalog.Setup.Activities)));

        if (evaluation.ClosingStoryletId is not null
            && evaluation.Decision is CompletionDecision.EndingAvailable or CompletionDecision.ClosingScheduled
            && evaluation.Completion is not null)
        {
            return evaluation.Completion;
        }

        IReadOnlyList<ArcInstance> stateArcs;
        if (state.Arcs is not null)
        {
            stateArcs = state.Arcs;
        }
        else
        {
            stateArcs = [];
        }

        var unnamed = CompletionCheck.TryScheduleUnnamedClosing(
            stateArcs,
            catalog.Recognizers,
            catalog.Storylets);
        if (unnamed?.ClosingStoryletId is not null)
        {
            return unnamed;
        }

        throw new DramaConfigurationException(
            "DRAMA-END-001",
            $"Session '{session.SessionId}' has no ending available: no terminal basin is reached, the span has not "
            + "ended, and the pinned content declares no unnamed closing to take. Play on until an ending is offered.");
    }

    private async Task<DramaStepResult> RunStagesAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        DramaStepCatalog catalog,
        DramaState head,
        IReadOnlyList<DramaStepRecord> committedSteps,
        DramaStepRequest request,
        StepAttempt journal,
        bool completionCleared,
        CancellationToken cancellationToken)
    {
        var sessionId = session.SessionId;
        // B-193 section 8.2: the operator's genesis preset selection, resolved once per step (including any committed
        // mid-session CastAdmission steps at or before this step) so every render prompt states the character the
        // session actually runs on.
        var presetNotes = await LoadPresetNotesAsync(session, catalog, committedSteps, journal.StepIndex, cancellationToken);
        // D-437 (§0 ruling 11, amended 2026-12-18) / D-527 Slice 6C: the genesis seed's plus any admitted other men's
        // per-agent speech sessions — effective profiles and per-axis baseline pins.
        var speechPins = await LoadSpeechSessionAsync(session, committedSteps, journal.StepIndex, cancellationToken);
        // The session's standing choice, overridden by this beat's request (TIME-TEMPO-GRANULARITY section 5).
        // The request carries an override for this beat only; the session settings carry the standing choice.
        var granularity = request.Granularity is { } requested ? requested : settings.Granularity;
        // T-S2-40: a retried attempt draws on a seed that mixes in its attempt number, so "retry step" draws new values
        // on the same session seed while attempt 1 stays exactly the session's seeded stream.
        var seed = RandomStreams.AttemptSeed((ulong)session.SeedValue, journal.Attempt);
        var clockStart = head.Clock.Minute;
        var closing = journal.Kind == DramaStepKind.Closing;
        var opening = journal.Kind == DramaStepKind.Opening;
        var recent = BuildRecentWindow(committedSteps, catalog);

        // Prologue safety diagnostic (not a length limit): a prologue re-issues until its declared aspects are on the
        // page, and after MaxBeats Opening beats a still-missing aspect means the prose never delivered what the opening
        // asked for. Fail the step with a named error listing every missing code and description instead of looping.
        if (opening)
        {
            var missingAspects = PrologueAspectProgress.Missing(catalog.Setup, head);
            var openingBeats = CountOpeningBeats(committedSteps);
            if (missingAspects.Count > 0 && openingBeats >= PrologueAspectProgress.MaxBeats)
            {
                throw new DramaConfigurationException(
                    "DRAMA-PRO-001",
                    PrologueAspectProgress.DescribeMissing(
                        openingBeats,
                        missingAspects,
                        PrologueAspectProgress.Declared(catalog.Setup).Count));
            }
        }

        int clockEnd;
        // STEP 10: the declared night skip this beat's advance applied (0 unless the previous beat was the pack's bedtime
        // beat in a multi-day span). A closing step is an epilogue and advances nothing, so it skips nothing.
        var nightSkip = 0;
        // D-298 (2026-12-09): the declared skip to a deferred appointment. It is 0 until the social window has had its
        // beats; then the advance jumps the clock to the appointment minute and the drift runs over the whole passage.
        var deferredSkip = 0;
        var deferredAtMinute = 0;
        // TIME-SYSTEM-DESIGN section 4.1 (D-006, Phase A): the band this beat's elapsed was chosen inside and the source
        // that chose it. Recorded with the plan so "why did the clock move 36 minutes" is journaled, not inferred. Phase A
        // records the existing mechanism unchanged (a uniform draw inside the played storylet's duration+gap); Phase B
        // replaces the draw with the close's own time cue.
        var advanceBandMin = 0;
        var advanceBandMax = 0;
        var timeSource = TimeSource.None;

        // --- Stage 0: advance the clock (WorldAdvancer). A closing step is an epilogue: it does not advance it. ---
        if (closing)
        {
            clockEnd = clockStart;
        }
        else
        {
            var advanceTempoId = opening && committedSteps.Count == 0
                ? catalog.Prologue.Storylet.Payload.Tempo
                : ResolveAdvanceTempo(committedSteps, catalog);
            var advanceDuration = opening && committedSteps.Count == 0
                ? (Scene: catalog.Prologue.Storylet.Payload.Duration, Gap: catalog.Prologue.Storylet.Payload.Gap)
                : ResolveAdvanceDuration(committedSteps, catalog, granularity);
            // STEP 10 (TIME-AND-OCCASIONS Ã‚Â§3.1): a multi-day span's day boundary. If the previous committed beat ended the
            // night (the pack's `world.bedtime` beat), the night PASSES as a declared skip on this beat's advance: the plan
            // then carries the whole night in clockStart..clockEnd, drift applies for it (a night's sleep is a night of
            // drift), and the commit sees the day boundary crossed and journals the close and the open. A single-night
            // span returns 0 here and nothing about the Party changes.
            nightSkip = DayCycle.NightSkipMinutes(catalog.Timeframe, head);
            // The band is the advance's own: the played storylet's duration plus its declared gap. It is journaled with the
            // beat precisely so a "moment" that took 36 minutes is visible as a wide band rather than an unexplained jump.
            advanceBandMin = advanceDuration.Scene.Min + advanceDuration.Gap.Min;
            advanceBandMax = advanceDuration.Scene.Max + advanceDuration.Gap.Max;
            var advance = WorldAdvancer.Advance(
                head.Clock,
                advanceTempoId,
                advanceDuration.Scene,
                advanceDuration.Gap,
                catalog.Timeframe,
                seed,
                NextIndex(head, WorldAdvancer.JitterStream),
                $"advance:{journal.StepIndex}",
                nightSkip);

            journal.Draws.Add(advance.Draw);
            clockEnd = advance.ClockEnd.Minute;
            timeSource = nightSkip > 0 ? TimeSource.Skip : TimeSource.Draw;

            // D-298 (2026-12-09): THE DEFERRED APPOINTMENT'S DECLARED SKIP. The phase holds the approach while the clock
            // is before the appointment minute; after the social window (three beats) the next advance jumps to the
            // minute instead of ticking more 10-15 minute slots. The elapsed is the whole passage, so the drift applies
            // over it (a skipped hour is an hour of drift), and the night board prints it as a skip.
            var advanceContext = SceneSelectionContext.For(
                head.Facts,
                head.Agents.Values.ToList(),
                journal.StepIndex,
                catalog.Engine.RequirePostEncounter());
            if (advanceContext is { Phase: EncounterPhase.Deferred } deferredContext
                && deferredContext.DeferredSinceStep is { } deferredSinceStep
                && journal.StepIndex - deferredSinceStep >= 3
                && deferredContext.DeferredAtMinute - clockEnd > 15)
            {
                deferredSkip = deferredContext.DeferredAtMinute - clockEnd;
                deferredAtMinute = deferredContext.DeferredAtMinute;
            }

            journal.ClockEnd = clockEnd;

            await _debugEvents.WriteAsync(
                DramaDebugEvents.WorldAdvancedEvent(
                    sessionId,
                    journal.StepId,
                    clockStart,
                    clockEnd,
                    advance.TempoId,
                    advance.Draw),
                cancellationToken);
        }

        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): what the scenario's timetable has open at this beat's clock. ONE
        // read, used by three consumers Ã¢â‚¬â€ the selector (the interest bias), the plan (the per-beat "arenas live"
        // journal) and the commit (the room pass). The arenas never gate a candidate and never order the beats: several
        // are live at once and which one the night plays is the chooser's decision.
        var arenaMinuteOfDay = ArenaSchedule.MinuteOfDay(catalog.Timeframe, clockEnd);
        var liveArenas = ArenaSchedule.LiveAt(catalog.Setup.Activities, arenaMinuteOfDay);

        // --- Stage 0b: THE CHOOSER (STEP 11, TIME-AND-OCCASIONS Ã‚Â§3.4-3.6). ---
        // What happens to the activity the timetable is due to run: play it with real beats, pass it in a sentence (the
        // clock jumps to its end), skip it (it does not happen), or deviate (play it where its people actually are). The
        // verdict is a four-term score against two thresholds, journaled in full on the plan; it is not a second director
        // and it changes nothing about selection except the one place a deviate reroutes. A prologue and a closing are
        // SCHEDULED beats and are never judged; a scenario with no schedule (the campground, a fixture) has no card at all.
        ArenaChoice? arenaChoice = null;
        // THE CHOOSER'S EXPLICIT NO-DECISION RECORD (2026-11-24): every ordinary beat carries either a verdict or the
        // named reason there is none (no schedule / no arena open / nothing left to decide). Before this, a null
        // arenaChoice was silent Ã¢â‚¬â€ the operator's page and a replay could not tell the three cases apart, and a beat with
        // no verdict looked like an engine that never ran the chooser.
        ArenaGap? arenaGap = null;
        var montage = false;
        if (!opening && !closing)
        {
            if (catalog.Setup.Activities is { Count: > 0 })
            {
                // The night has not opened until an ordinary beat has committed: the first activity is always played (a
                // montage first beat would begin the evening with a sentence about something never on the page).
                var nightNotYetOpened = true;
                foreach (var committed in committedSteps)
                {
                    if (committed.Kind is DramaStepKind.Moment or DramaStepKind.TimeSkip or DramaStepKind.Montage)
                    {
                        nightNotYetOpened = false;
                        break;
                    }
                }

                arenaChoice = ArenaChooser.Decide(new ArenaChoiceInput(
                    catalog.Setup.Activities,
                    liveArenas,
                    arenaMinuteOfDay,
                    catalog.Timeframe.Start.MinuteOfDay,
                    clockEnd,
                    granularity,
                    new List<AgentRuntime>(head.Agents.Values),
                    new List<string>(catalog.Setup.Locations.Select(location => location.Id)),
                    LiveThemeFamilies(head, journal.StepIndex),
                    ThemeActRoles(catalog),
                    PriorArenaVerdicts(committedSteps),
                    NightNotYetOpened: nightNotYetOpened));
                if (arenaChoice is not null)
                {
                    // The deviate's ONE lever on the rest of the step: the live-arena list the selector and the commit read
                    // names the place the activity's people are actually in.
                    if (arenaChoice.Card.Verdict == ArenaVerdict.Deviate)
                    {
                        liveArenas = arenaChoice.Arenas;
                    }

                    montage = arenaChoice.IsMontage;
                    if (montage)
                    {
                        // Passed: the clock jumps to the activity's end (never over the last spine activity's window, and
                        // never past the span's own end). The drift below then charges the whole montage at the engine's own
                        // per-hour rate, so time is never free; the beat commits the fragment and one or two facts and
                        // renders nothing.
                        clockEnd = arenaChoice.ClockEnd;
                        var spanEnd = WorldAdvancer.EndMinute(catalog.Timeframe);
                        if (clockEnd > spanEnd)
                        {
                            clockEnd = spanEnd;
                        }

                        journal.ClockEnd = clockEnd;
                        journal.Kind = DramaStepKind.Montage;
                    }

                    await _debugEvents.WriteAsync(
                        DramaDebugEvents.ArenaChoiceEvent(
                            sessionId,
                            journal.StepId,
                            journal.StepIndex,
                            arenaChoice.Line(),
                            arenaChoice.Card.Verdict.ToString(),
                            arenaChoice.Card.Score,
                            clockEnd),
                        cancellationToken);
                }
            }

            if (arenaChoice is null)
            {
                arenaGap = ArenaChooser.Gap(catalog.Setup.Activities, liveArenas);
            }
        }

        // TIME-SYSTEM-DESIGN section 4.1 (Phase A): the beat's time record. A montage's elapsed is the declared window the
        // chooser jumped the clock to, not a draw inside a storylet band, so its band is the elapsed itself and its source
        // says montage. Everything else keeps the source the advance decided (draw, or skip for the night between days).
        if (montage)
        {
            timeSource = TimeSource.Montage;
            advanceBandMin = clockEnd - clockStart;
            advanceBandMax = clockEnd - clockStart;
        }

        // D-298 (2026-12-09): the deferred appointment wins the clock over any activity montage on the same beat. The
        // social window's activity may pass, but the night still arrives at the appointment minute, and the recorded
        // source says the jump was the appointment's skip.
        if (deferredAtMinute > 0)
        {
            clockEnd = deferredAtMinute;
            timeSource = TimeSource.Skip;
            advanceBandMin = clockEnd - clockStart;
            advanceBandMax = clockEnd - clockStart;
            journal.ClockEnd = clockEnd;
        }

        var beatTime = new BeatTime(
            clockEnd - clockStart,
            advanceBandMin,
            advanceBandMax,
            timeSource,
            null,
            nightSkip + deferredSkip);

        // --- Stage 1: drift, then derived intentions from each agent's own state. ---
        journal.Stage = "drift";
        var advancedState = head with { Clock = new WorldClock(clockEnd) };
        var agents = CastOrderedAgents(catalog.Setup.Cast, advancedState.Agents.Values);
        var locationPrivacy = catalog.LocationPrivacy;
        var driftView = new StateCelView(advancedState, settings, locationPrivacy, recent);
        var driftBindings = DriftApplier.BindingsFor(
            catalog.DriftRules,
            agents,
            new List<DyadRuntime>(advancedState.Dyads.Values),
            new List<CoupleRuntime>(advancedState.Couples.Values));
        var elapsedHours = (decimal)(clockEnd - clockStart) / 60m;
        var factIds = CreateFactIdSequence(journal.StepIndex);
        var drift = DriftApplier.Apply(
            elapsedHours,
            catalog.DriftRules,
            driftBindings,
            driftView,
            journal.StepIndex,
            clockEnd,
            factIds);

        var driftState = StateCommitter.ApplyDelta(
            advancedState,
            new StateDelta(drift.DimensionUpdates, [], [], [], [], []),
            head.StepIndex,
            clockEnd,
            advancedState.Completion,
            []);

        var driftCel = new StateCelView(driftState, settings, locationPrivacy, recent);
        var intentions = IntentionCalculator.Compute(
            new List<AgentRuntime>(driftState.Agents.Values),
            catalog.Storylets,
            driftCel);
        journal.IntentionsJson = Serialize(intentions.ToEventPayload());

        await _debugEvents.WriteAsync(
            DramaDebugEvents.IntentionsComputedEvent(sessionId, journal.StepId, intentions),
            cancellationToken);

        // --- Stage 2: select (a closing step forces the storylet completion scheduled; an opening step is scheduled too). ---
        journal.Stage = "select";
        // COHESION STAGE 1: the scene's thread, read from committed facts before the draw. It biases the candidates
        // (SceneThread.ContinueInterestMultiplier / ResolveInterestMultiplier / WorldInterestCap, and the mismatch
        // exclusion) and it is written back as facts with the beat once the checks have decided the beat's final kind.
        var threadState = SceneThread.Read(driftState.Facts, journal.StepIndex);
        string? picked = request.PickedStoryletId;
        if (closing)
        {
            // A scheduled closing (the span end, or an already-scheduled completion) names the storylet on the head
            // state; a TAKEN ending (ENDINGS ARE OFFERED, NOT FORCED) names the closing chosen at take time, which is
            // the one the operator's request resolved over the current basins.
            var closingId = journal.ClosingStoryletId;
            if (closingId is null && head.Completion is not null)
            {
                closingId = head.Completion.ClosingStoryletId;
            }

            if (closingId is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{sessionId}' is playing a closing step without a scheduled closing storylet.");
            }

            picked = closingId;
        }

        StoryletEntry storylet;
        SortedDictionary<string, string> bindings;
        IReadOnlyList<string> boundaryRuleIds;
        string sceneLocation;
        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): true when this beat is the one that must end the encounter.
        var finishPending = false;
        // D-368 (2026-12-14): the open encounter's single resolved frame. Selection and the brief both consume it; the
        // selected beat's own place stays a separate thing. Null for the prologue/montage/closing (no selector context).
        SceneSelectionContext? sceneContext = null;
        DramaStepCommitPreparation? selectionCommitPreparation = null;
        IReadOnlyList<string> arrivedAgentIds = [];
        // S2: the storylets the selector ADMITTED for this beat. The scene brief reads its allowed set from them and never
        // re-evaluates willingness (SCENE-FRAMING A.2); the prologue admits nothing, because it is scheduled, not drawn.
        IReadOnlyList<string> eligibleStoryletIds = [];
        // THEMES-IGNITE (2026-11-21): the beat's ignition journal, the engine effect that records a theme taking a slot,
        // and the additive scene condition a mid-scene transforming ignition carries. They are plan data from here on.
        ThemeIgnitionReport? ignition = null;
        IReadOnlyList<string> ignitionEffects = [];
        string? sceneCondition = null;
        // D-142: the act budget's per-beat decision, when a selector ran with a scene kind that carries a budget.
        BudgetPromotion? budget = null;
        // THE ACT CHAIN (2026-11-29, operator request): the selection half of the per-beat diagnostic; the commit half is
        // added after the commit, where the rung's verdict and the encounter's number are known.
        EligibilityReport? actChainSelection = null;
        // D-444: the thread pass that shaped this beat's pre-manager pool, carried from the selection block to the plan.
        ThreadSelectionReport? selectionThread = null;
        // D-446: the engine-side answer to an advance beat, resolved once from the target's state and journaled on the plan.
        AdvanceResponseDecision? advanceResponse = null;
        // D-223 (2026-12-07): the encounter identity of THIS beat, captured where the selection context is built and
        // recorded on the plan. Null for the prologue/montage, which no round reads.
        EncounterIdentity? encounterIdentity = null;
        // 2026-11-21: the affair's ambient place ranking (the husband's presence, the window and the traffic). It is
        // computed in the selected-beat branch; the prologue never relocates, so its default carries EngineSettings.placement.
        var affairAmbient = AffairContext.None with { Placement = catalog.Engine.RequirePlacement() };
        SelectionRequest? liveSelectionRequest = null;
        if (montage)
        {
            // STEP 11, a PASSED activity: no storylet is selected (nothing was drawn), so the beat commits under the
            // engine's montage storylet Ã¢â‚¬â€ no roles, no checks, no effects Ã¢â‚¬â€ in the place the timetable named. The plan
            // records the chooser's card, and the commit stage writes the fragment's one or two facts.
            storylet = ArenaMontage.Storylet();
            bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
            boundaryRuleIds = [];
            sceneLocation = arenaChoice!.Card.LocationId;
        }
        else if (opening)
        {
            // The prologue is not selected: it is the scenario's own establishing beat, derived from its setup, and the
            // selector is never asked to choose it. It re-issues until its declared aspects are established, so an
            // operator pick for any prologue beat is rejected rather than silently replaced.
            if (picked is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEL-001",
                    $"Step {journal.StepIndex} is the scenario's prologue (the session opens with it, scheduled and never "
                    + "drawn), so storylet "
                    + $"'{picked}' cannot be selected for it. The prologue is derived from the scenario setup and is "
                    + "scheduled, never drawn.");
            }

            storylet = catalog.Prologue.Storylet;
            bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in catalog.Prologue.Bindings)
            {
                bindings[pair.Key] = pair.Value;
            }

            // B7 (2026-11-28, session 4b579265): THE OPENING DESCRIBES THIS COUPLE. The prologue is derived from the scenario
            // setup, which is shared by every session of that scenario, so on its own it can only ever state a template - and
            // the audit read two opposite casts and found the same arrival-only opening ("sex 0, bed 0, tired 0, years 0,
            // desire 0"). The state the genesis seed decided is read here, per session, and added as a must-include so the
            // verifier enforces it rather than the prompt hoping for it.
            var openingSituation = OpeningSituation.Clause(driftState, bindings);
            if (openingSituation is not null)
            {
                storylet = storylet with
                {
                    Payload = storylet.Payload with
                    {
                        Contract = storylet.Payload.Contract with
                        {
                            MustInclude = [.. storylet.Payload.Contract.MustInclude, openingSituation],
                        },
                    },
                };
            }

            // BOUNDARY-PROSE (2026-11-22): the prologue is rendered prose too, so it carries every rule in force
            // (Global always, scoped when matched) - not only the scenario's own declared list. The measured session
            // 196885ea opened on this exact path with an empty declaration, and the prologue is where a closing
            // paragraph's defect could just as easily have been written.
            boundaryRuleIds = [.. catalog.BoundaryRules.Select(rule => rule.Id)];
            // The prologue is not selected; it happens where its people already are, the place the derived prologue
            // resolves from the scenario's own opening (PrologueBuilder validates that they are there).
            sceneLocation = catalog.Prologue.LocationId;
        }
        else
        {
            var intensityWindow = IntensityExecutor.PermittedWindow(catalog.Timeframe, clockEnd, settings.Intensity);
            var candidates = closing
                ? catalog.Storylets
                : SelectableStorylets(catalog.Storylets, catalog.Prologue.StoryletId);

            // An operator may deliberately play a closed arc's closing storylet as a MOMENT beat while the story
            // continues; it is not the session's ending unless completion scheduled it.
            if (!closing && picked is not null)
            {
                candidates = IncludePickedClosing(catalog, candidates, picked);
            }
            sceneContext = SceneBudget(
                SceneSelectionContextFor(driftState, journal.StepIndex, catalog.Engine.RequirePostEncounter()),
                driftState,
                catalog,
                committedSteps);
            // D-379 S3: the START-RUNG preference must reach the beat that OPENS the encounter (the frame is only
            // written at that beat's commit). The prospective kind is the same derivation the opening beat will use;
            // its packet cell supplies the StartRungMode the selector and director rank with. An open encounter already
            // carries the frozen frame's mode (SceneBudget above); a world beat reads the frame and never re-resolves it.
            if (sceneContext is { IsOpen: false })
            {
                if (ProspectiveStartRung(catalog, driftState, sceneContext) is { } prospectiveStartRung)
                {
                    sceneContext = sceneContext with { StartRung = prospectiveStartRung };
                }
            }

            encounterIdentity = sceneContext?.Encounter;
            finishPending = sceneContext?.FinishPending == true;
            var affairAmbientLocal = AffairAmbientFor(catalog, driftState, driftCel);
            affairAmbient = affairAmbientLocal;
            // D-168/D-194: the round and the display window are computed before the request so the selector's theme
            // reservation can honour the same "one entry display per encounter" rule the director's policy uses.
            var roundActed = RoundActedAgents(committedSteps, sceneContext?.Encounter);
            var displayConsumedFamilies = DisplayConsumedThisEncounter(driftState.Facts, agents);
            // D-315 (2026-12-11), narrowed by D-316/P5 (operator: "no fluff"): the S4 watcher pass writes
            // `watch-response` on the step the concealed watcher witnessed the act. Only a world-changing response
            // (`join`/`confront`) reserves the next beat; `watch`/`pretend` are his reaction and the act already carries
            // it. The value is read only from the step immediately before this one.
            var watchResponse = (string?)null;
            foreach (var fact in driftState.Facts)
            {
                if (!string.Equals(fact.FactTypeId, WatcherPass.ResponseFactType, StringComparison.Ordinal)
                    || fact.StepIndex != journal.StepIndex - 1)
                {
                    continue;
                }

                if (fact.Args.TryGetValue("response", out var value) && value is string response)
                {
                    watchResponse = response;
                }
            }

            // D-316 option A+B (2026-12-11, session 9ca16636): the pair slipped away unnoticed on the previous step. The
            // watcher's catch-up reserves the next beat, because the designed order (take while together, then follow)
            // can never start after a slip and the pair's next act would otherwise play in a room he never reaches.
            // D-487 (operator report, run 8 85f9b71c): the cue is the pair's slip-away/overheard HISTORY, not only the
            // previous step, so a released voyeur watcher catches up with later encounters too (the trail's own
            // preconditions and the no-op reservation still decide whether the beat exists).
            var watcherTrailPending = WatcherTrailCue.Pending(
                driftState.Facts,
                new List<AgentRuntime>(driftState.Agents.Values),
                journal.StepIndex,
                catalog.Engine.RequirePostEncounter());
            var selectionRequest = new SelectionRequest(
                candidates,
                agents,
                intentions,
                driftCel,
                driftState.Cooldowns,
                catalog.BoundaryRules,
                catalog.TendencyBundles,
                settings,
                catalog.Engine.TendencyInfluenceCap,
                intensityWindow,
                session.ScenarioId,
                picked,
                journal.StepIndex,
                seed,
                NextIndex(driftState, StoryletSelector.SelectStream),
                NextIndex(driftState, StoryletSelector.TiebreakStream),
                catalog.Setup.Locations,
                // D-142 spec v2 Ã‚Â§4/Ã‚Â§5: the open scene with its kind's act budget attached, so the selector can promote the
                // matching finish on a budget-spent beat. The kind is derived from the committed facts and the place the
                // pair are IN (not from a beat not yet selected) Ã¢â‚¬â€ the budget belongs to the scene they are already in.
                sceneContext,
                affairAmbient,
                // THEMES-IGNITE: the live slots and cooldown heads are read from the committed facts, exactly as the
                // headless run reads them. THEME-ARC adds the committed arcs (the family gate and the arc-paced release).
                // LIVENESS adds the dud deadline (read from the facts and the beat index) and the running theme counters,
                // which continue from the previous beat's journaled report because a refusal writes no fact.
                ThemeIgnition.Read(driftState.Facts, journal.StepIndex, []) with
                {
                    Counters = ReadPreviousThemeCounters(committedSteps),
                },
                threadState,
                // THE PARTY AS CONCURRENT ARENAS: the live timetable. A beat staged in a live arena whose expected roles
                // are there (or arrive with it) keeps 1 + 0.5*draw times its interest Ã¢â‚¬â€ the existing term, scaled.
                liveArenas,
                // D-048/D-049: the run of act kinds and bound roles the last beats made, so the alternation cap and the
                // husband rotation can see a run at all.
                BuildRecentBeats(committedSteps, catalog),
                // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the move catalog, so the ending beat is offered only when a
                // move is permitted in this state (her limits, the act family, his intensity).
                catalog.FinishMoves,
                // D-180: the manager-first cast condition Ã¢â‚¬â€ every encounter role keeps a candidate even inside a
                // theme's reservation window, so the theme reserves the act slot, not the cast.
                RequiredCastRoles: [DramaRoleNames.Wife, DramaRoleNames.Husband, DramaRoleNames.Other],
                DisplayConsumedFamilies: displayConsumedFamilies,
                WatchResponse: watchResponse,
                WatcherTrailPending: watcherTrailPending,
                Setup: catalog.Setup,
                ExposureRisk: catalog.Engine.ExposureRisk,
                // D-621: the oblivious-husband interrupt event policy is authored EngineSettings data.
                HusbandInterruptPolicy: catalog.Engine.RequireHusbandInterrupt(),
                HusbandInterruptDrawIndex: NextIndex(driftState, StoryletSelector.HusbandInterruptStream),
                // D-513: the authored per-band response table, required wherever an advance's target response is
                // evaluated during selection. There is no code default.
                AdvanceResponsePolicy: RequireAdvanceResponsePolicy(catalog.Engine),
                FinishPolicy: catalog.Engine.RequireFinish(),
                RoutePolicy: catalog.Engine.RequireRoutes(),
                // D-458: the seeded equal-utility tiebreak stream the agent director draws from (one draw per agent per
                // agent-directed beat). It is a separate stream from the selector's select/tiebreak streams.
                AgentTiebreakDrawIndex: NextIndex(driftState, AgentPolicy.TiebreakStream));
            liveSelectionRequest = selectionRequest;
            // D-168 / D-527 Phase 7: live selection enters the same scenario-aware planner as headless and previews.
            var selectionPlan = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
                selectionRequest,
                catalog.Storylets,
                catalog.Setup,
                request.AgentDirected,
                roundActed,
                displayConsumedFamilies,
                DirectorPolicy: catalog.Engine.RequireDirector()));
            var selection = StoryletSelector.RequireResult(selectionPlan.Selection);
            selectionCommitPreparation = selectionPlan.CommitPreparation;

            journal.AgentDirection = selection.AgentDirection;
            journal.Draws.AddRange(selection.Draws);
            journal.EligibilityJson = Serialize(selection.Report);
            actChainSelection = selection.Report;
            selectionThread = selection.Thread;

            var eligibleCount = 0;
            var blocked = new List<string>();
            var admitted = new List<string>();
            foreach (var candidate in selection.Report.Candidates)
            {
                if (candidate.Eligible)
                {
                    eligibleCount++;
                    admitted.Add(candidate.StoryletId);
                }
                else
                {
                    blocked.Add(candidate.StoryletId);
                }
            }

            eligibleStoryletIds = admitted;

            if (eligibleCount < 2)
            {
                // Journaled, not a failure: the ambient floor should keep this from happening, and when it does the
                // diagnostic names the blocked set instead of leaving a one-candidate step invisible.
                await _debugEvents.WriteAsync(
                    DramaDebugEvents.ThinEligibilityEvent(
                        sessionId,
                        journal.StepId,
                        journal.StepIndex,
                        eligibleCount,
                        blocked),
                    cancellationToken);
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.StoryletSelectedEvent(sessionId, journal.StepId, selection.Report),
                cancellationToken);

            storylet = selection.Storylet;
            bindings = selection.Bindings;
            boundaryRuleIds = selection.BoundaryRuleIds;
            // ARCHITECTURE-V2 section 16.1 rule 1: the beat's place is resolved ONCE, in selection, from the storylet's
            // declared location or the initiator's place; the plan records it and everything downstream reads that value.
            sceneLocation = selection.SceneLocationId;

            // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator): a reserved finish beat happens WHERE THEY ARE. The
            // place is the one the pair already share, so "the finish was not eligible because they are not in the same
            // room any more" cannot happen for a beat the engine has committed to ending the scene.
            //
            // 2026-12-10 (session 6b17084d step 8): the override belongs to the FINISH beat, not to every beat selected
            // after the budget is spent. A world beat (`world.misses-the-couple`, bound to a background guest in the
            // living room) was drawn while the finish was pending but had no permitted move; the override moved the
            // world beat to the wife's game room, so the bound guest was not at the scene and the render refused with
            // DRAMA-CFG-002. A non-finish beat keeps the place selection resolved for it.
            if (FinishBeatSceneLocation(storylet, finishPending, driftState) is { } finishPlace)
            {
                sceneLocation = finishPlace;
            }
            arrivedAgentIds = selection.ArrivedAgentIds;
            ignition = selection.Ignition;
            if (selection.IgnitionEffects is { } effects)
            {
                ignitionEffects = effects;
            }

            sceneCondition = selection.SceneCondition;

            // D-130 DESTINATION GATE (2026-12-03, session 25fb64b0 step 16): a scene-transforming theme's condition
            // that demands a witness ("Someone else is in the room, close enough to turn and see") is evaluated against
            // the state BEFORE the beat, but the beat may relocate the pair away from him (the under-the-table theme
            // ignited while all three were together, then the act moved them to a private room). If the witness is not
            // at the beat's DESTINATION, the condition is false in the rendered scene: drop the condition AND do not
            // ignite the theme on this beat (no `theme-ignited` effect, so no slot is spent on an impossible scene).
            if (sceneCondition is not null
                && !WitnessInScene(driftState, sceneLocation, bindings, sceneContext, catalog.Setup))
            {
                sceneCondition = null;
                ignitionEffects = [];
                if (ignition is not null)
                {
                    ignition = ignition with { SceneCondition = null };
                }
            }

            // D-142 spec v2 Ã‚Â§10.10: the budget's decision, journaled per beat, so "did the promotion fire, and was the
            // finish exempted from the reservation" is a record rather than an inference. It is Information, never a
            // failure: a budget-spent beat with no eligible finish is the normal brief that closes with the return.
            if (selection.Budget is { } selectionBudget)
            {
                budget = selectionBudget;
                await _debugEvents.WriteAsync(
                    DramaDebugEvents.BudgetSpentEvent(sessionId, journal.StepId, journal.StepIndex, selectionBudget),
                    cancellationToken);
            }
        }

        // D-446 / D-527: a selected advance (formal proposition, display offer, or join) is answered from
        // the target's own state here - once, before the contracts - so the writer renders the verdict and the commit
        // writes the same advance-answered fact on the retry. Null on every non-advance beat.
        // D-513: the same persisted per-band table that selection used owns the floors; missing configuration fails by
        // name rather than resolving against a code default.
        advanceResponse = AdvanceMatrix.Resolve(
            storylet,
            bindings,
            driftCel,
            RequireAdvanceResponsePolicy(catalog.Engine),
            encounterId: sceneContext?.Frame?.EncounterId,
            encounterSceneNumber: sceneContext?.Frame?.SceneNumber);

        // LIVENESS (2026-11-23): a CLOSING step is scheduled, not drawn, so it runs no spark test and its plan carried no
        // ignition report Ã¢â‚¬â€ which meant a live theme whose dud deadline fell on the night's last beat was never released
        // and never journaled (measured: the collection theme ignited on beat 48 of a 54-beat night and the 54th beat was
        // the closing, so neither an act, a dud nor a decay was ever recorded). The release is a STATE read, not a draw,
        // so the closing beat reads and journals it exactly as a drawn beat would.
        // EXHAUSTION (2026-11-24): the same is true of any beat with no ignition report, not just the closing one. A
        // late ignition can now land on the final ordinary beat after a slot frees; if that beat's plan is empty (no
        // theme sparks were tested), the dud/exhaustion deadline must still be journaled. ReleaseReport returns null when
        // nothing is due, so ordinary no-report beats keep their shape.
        if (ignition is null)
        {
            ignition = ThemeIgnition.ReleaseReport(driftState.Facts, journal.StepIndex, []);
        }

        // --- Stage 3: bind (the selector's binding is validated against the cast and the session's controls). ---
        journal.Stage = "bind";
        var controls = ResolveControls(bindings, driftState, settings);

        // --- Stage 4: intensity and contracts, then the plan (the plan records every draw). ---
        journal.Stage = "intensify";
        var tempo = ApplyGranularity(catalog.RequireTempo(storylet.Payload.Tempo), granularity);

        journal.Stage = "contracts";
        var checks = CheckResolver.Resolve(new CheckRequest(
            storylet,
            bindings,
            driftCel,
            settings.CrossingPropensityScale,
            seed,
            NextIndex(driftState, CheckResolver.ChecksStream),
            NextIndex(driftState, CheckResolver.NoticingStream)));
        journal.Draws.AddRange(checks.Draws);

        // DISPLAY EXPOSURE Slice 1: the display's optional openly-nearby husband. Resolved once, after the storylet and
        // its bindings are known and before the contract, so the position, the response and its effects are the same
        // decision on the render, the retry and the commit. It uses the display's own draw stream, never the encounter's.
        var displayWitness = DisplayWitness.Resolve(
            storylet,
            bindings,
            driftState,
            sceneLocation,
            seed,
            NextIndex(driftState, DisplayWitness.DrawStream),
            settings.AgentControl,
            catalog.Engine.RequireDisplayRisk(),
            catalog.Engine.RequireHusbandResponse());
        if (displayWitness is not null && displayWitness.Draw is { } displayDraw)
        {
            journal.Draws.Add(displayDraw);
        }

        // D-621 Slice 1: the general public-surface witness. Display rows stay with DisplayWitness above; this seam owns
        // ordinary wife–other beats (courtship, banter, approach, cover-take, departure) where the husband is openly
        // present or adjacent to sound. Plan data like the display witness; it adds the husband's own render position
        // only when its decided response is worth rendering (F9).
        var husbandWitness = HusbandWitness.Resolve(
            storylet,
            bindings,
            driftState,
            sceneLocation,
            DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(catalog.Setup.Locations),
            seed,
            NextIndex(driftState, HusbandWitness.DrawStream),
            catalog.Engine.RequireHusbandWitness(),
            catalog.Engine.RequireHusbandResponse());
        if (husbandWitness is not null && husbandWitness.Draw is { } husbandWitnessDraw)
        {
            journal.Draws.Add(husbandWitnessDraw);
        }

        // The witness is a BOUND scene participant even on the sixteen rows that do not declare him as a storylet role:
        // the plan's role map is what the verifier's role-substitution and the husband-stance binding read. Add him after
        // the selection/stance decisions, before the contract, so the witness position is not mistaken for a bystander.
        if (displayWitness is not null)
        {
            bindings[DramaRoles.Husband] = displayWitness.HusbandAgentId;
        }

        // D-621 / F9: the general witness earns the same position and private channel as the display witness only when
        // he is in the scene room and its decided response is an inward reaction worth rendering. Bind him and supply his
        // control before the contract so the appended position is a real scene participant (the control map was resolved
        // from the bindings above, which did not yet name him).
        if (husbandWitness is not null && HusbandWitness.RendersObserverPosition(husbandWitness))
        {
            bindings[DramaRoles.Husband] = husbandWitness.HusbandAgentId;
            controls[husbandWitness.HusbandAgentId] = RequireSessionControl(settings, husbandWitness.HusbandAgentId);
        }

        // D-592: plan-time observation grounding for discovery.someone-notices*.
        var discoveryGround = DiscoveryGround.Resolve(
            storylet,
            bindings,
            driftState,
            AgentDisplayNames(driftState));

        // COHESION STAGE 1 (2026-11-22): the thread facts this beat commits (thread-start / thread-continue /
        // thread-resolve). Computed AFTER the checks because a ladder rung whose crossing LANDED changes the thread it
        // belongs to (pressure -> intimacy); committed with the beat so the thread is journaled and replayable, and read
        // back by the next step's selection. The effects carry literal participant ids, so no role binding is needed at
        // the commit; the boundary stamps the scene number. A PINNED or SCHEDULED beat (operator pick, closing, prologue)
        // writes none: an override is not the scene's thread.
        var threadEffects = picked is null && !opening
            ? SceneThread.Effects(threadState, storylet, bindings, checks.Checks)
            : [];

        // D-316 W6b (operator 2026-12-11: "they should not be moving, the wife and other actors â€¦ it should not â€¦
        // try to move them to be private area"): AN ACT NEVER MOVES THE PAIR. The act is the encounter's continuation,
        // and the pair are already where they are; the one content row that declares `private-room` is the world beat
        // `world.commit.a-private-room`, and every act row declares the weaker `private-if-needed`, which still walked
        // them garden -> den -> garden mid-encounter in 52b3225c while the same contract said "not a cut back to the
        // party and not a restart of the moment". Safe because every act already gates on the place being private
        // enough, covered or slipped away before it can be selected, so leaving the walk out cannot put an act anywhere
        // its own gates rejected.
        // It is a GENERAL rule: nothing here reads the watcher. The pair stay because an act does not move them, not
        // because an observer is present.
        var actNeverRelocates = StoryletRelocations.IsActThatNeverMoves(storylet.Payload);
        var refusalHolds = storylet.Payload.Relocation is not null
            && (CrossedAndRefused(storylet.Payload, checks.Checks) || actNeverRelocates);

        // --- The walk is the CONSEQUENCE of the escalation (iteration 6, ARCHITECTURE-V2 section 16.1 rule 3). ---
        // A storylet that declares a relocation takes the pair somewhere private because the moment landed. When a
        // crossing check decided that it did NOT land, the pair do not leave the party: the recorded scene stays where
        // they are and nobody is recorded as arrived, so the contract cannot demand a walk the refused branch forbids
        // (the measured DRAMA-EXT-001 shape: "her lips came to his" AND "Becky leaves where this beat started", both on
        // the same pass). The refusal is the beat's content; the chain still advances through intimacy-attempt.
        if (refusalHolds)
        {
            sceneLocation = ScenePlacement.TryResolve(
                storylet.Payload,
                bindings,
                driftState.Agents.Values,
                DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(catalog.Setup.Locations),
                storylet.Id,
                allowRelocation: false,
                affair: AffairPlacement.ForBeat(affairAmbient, bindings));
            arrivedAgentIds = [];
        }

        var relocationApplied = !actNeverRelocates
            && (ScenePlacement.RelocationApplied(
                storylet.Payload,
                bindings,
                driftState.Agents.Values,
                DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(catalog.Setup.Locations),
                sceneLocation,
                allowRelocation: !refusalHolds,
                affair: AffairPlacement.ForBeat(affairAmbient, bindings))
                // THE PARTY AS CONCURRENT ARENAS (2026-11-23): an ARENA beat takes its bound roles to the arena's place, so
                // the contract stages the walk to that place by name exactly as it does for a relocation.
                || ScenePlacement.ArenaArrival(storylet.Payload, sceneLocation));

        var intensity = IntensityExecutor.Resolve(
            catalog.Timeframe,
            clockEnd,
            settings.Intensity,
            storylet.Payload.IntensityBand,
            catalog.IntensityRungs,
            // A-41: the rung the situation supports - the place's privacy, the actor's arousal, the pair's intimacy
            // history and their inhibiting affect - inside the storylet's band, capped by the envelope. The privacy is
            // the RECORDED SCENE's (section 16.1 rule 1), i.e. the place the beat commits in after any relocation.
            // STEP 11: a montage has no bound role (nothing was selected), so there is no pair whose heat could be read;
            // its band is [1, 1] and a neutral context resolves it to rung 1 without inventing a character.
            montage
                ? new RungContext(0m, 0m, 0, 0m, 0m)
                : IntensityExecutor.ReadContext(
                    driftCel,
                    storylet.Payload,
                    bindings,
                    ScenePrivacyOf(catalog.Setup.Locations, sceneLocation)));
        // D-122 (2026-11-28): AN ACT'S CEILING IS ITS OWN CODE. A storylet's band is wider than the act it performs (a `2a`
        // act with a [2,4] band), so a private room resolved a 2a beat at rung 4 and the prompt then printed a rung-4 heat
        // ceiling with rung-4 style text on a 2a act - the writer obeyed the style and landed 3a/4a/5a (session 65f7ef4d,
        // beat 13). For a LADDER act the resolved rung is clamped to the number of its own intimacy-step code. A non-act beat
        // is untouched, and a finish is untouched because finishing IS the top of the ladder.
        var actCeiling = ActRungs.CeilingOf(storylet.Payload);
        if (actCeiling is { } ceiling && intensity.Rung > ceiling)
        {
            var atCeiling = catalog.IntensityRungs.FirstOrDefault(rungDef => rungDef.Rung == ceiling)?.Payload;
            intensity = atCeiling is null ? intensity : intensity with { Rung = ceiling, Definition = atCeiling };
        }

        // The recorded place's authored label, for the contract's relocation clause (a beat that takes the pair
        // somewhere private stages the walk to that place by name; ARCHITECTURE-V2 section 16.1 rule 3).
        var sceneLocationLabel = SceneLocationLabelOf(catalog.Setup.Locations, sceneLocation);

        // D-135 section 3.6 (operator ruling A3): the engine re-dresses at the two declared discontinuities Ã¢â‚¬â€ the night
        // skip and arrival at a place whose authored garment hints the worn set does not match. The facts are
        // engine-declared (journaled with this step) and the prompts read the state that includes them, so no swap is
        // ever silent; the scene prompt is additionally told to acknowledge it in one clause.
        var reDressFacts = await BuildReDressFactsAsync(
            catalog,
            driftState,
            sceneLocation,
            sceneLocationLabel,
            nightSkip > 0,
            session.SeedValue,
            factIds,
            cancellationToken);
        var wardrobeState = reDressFacts.Count > 0
            ? driftState with { Facts = [.. driftState.Facts, .. reDressFacts] }
            : driftState;
        var wardrobeAcknowledgement = reDressFacts.Count > 0
            ? $"The wardrobe changed since the last beat: everyone present is now dressed for {sceneLocationLabel}. "
              + "Show what they took off and what they put on, in one clause before the beat continues."
            : null;
        // 2026-11-21: where the most recent encounter actually happened, for a confession beat's grounding clause.
        var encounterPlace = ConfessionGrounding.LatestEncounter(driftState.Facts, catalog.Setup.Locations);

        // --- Stage 4b: the scene frame and the brief (S2, SCENE-FRAMING DESIGN A.5/E.4). ---
        // This runs AFTER selection (so the admitted set is the selector's own output) and BEFORE the contract (so the
        // frame's enforceable clauses are in every position's mustNot). It is one pure computation, journalled on the plan;
        // it reads no clock, rolls no dice and cannot stop or extend a scene.
        var presenceForBrief = AgentPresence.ForState(driftState, sceneLocation, arrivedAgentIds);
        // 2026-11-21: the marital room's door/risk reading. The recorded place is the wife's own room and her husband is
        // one door away, so the brief prints the risk and the contract asks the writer to stage it.
        var maritalRoomScore = DreamGenClone.Domain.RolePlay.Drama.World.LocationMap
            .From(catalog.Setup.Locations)
            .TryScore(sceneLocation, AffairPlacement.ForBeat(affairAmbient, bindings));
        var maritalRoomRisk = maritalRoomScore is not null && maritalRoomScore.MaritalRisk;

        // D-142 (spec v2 Ã‚Â§1/Ã‚Â§2): THE SCENE KIND, re-derived EVERY BEAT from journal facts Ã¢â‚¬â€ never cached, never once per
        // scene. The four readings are the spec's own table: the pair's cover, the recorded slip-away the return has not
        // superseded, the authored place's privacy, who else is in the room.
        // D-379/D-379B: resolve the opening frame before the brief. The frame's axes (D-549: Public+Covered is a facade
        // even when the husband is concealed) feed the live scene kind the brief carries; the commit's boundary still
        // writes the encounter-frame when the scene actually opens.
        var briefPrincipals = EncounterPrincipalsForBrief(driftState, head.StepIndex, catalog.Setup.Cast,
            catalog.Setup.MaxOtherMen, bindings);
        var briefPair = SceneBoundary.PairState(
            driftState.Facts,
            briefPrincipals.Count > 0 ? briefPrincipals[0] : string.Empty,
            briefPrincipals.Count > 1 ? briefPrincipals[1] : string.Empty,
            head.StepIndex);
        var opensEncounter = !briefPair.IsOpen
            && DramaStepPlanner.MayOpenEncounter(storylet.Payload, driftState.Facts, bindings);
        var pendingFrame = opensEncounter
            ? DramaStepPlanner.ResolvePendingFrame(storylet, bindings, sceneContext,
                PolicyContext(catalog, driftState, settings, recent), briefPair.SceneNumber, sceneLocation,
                husbandParticipates: storylet.Payload.GroupParticipants?.Contains(DramaRoles.Husband, StringComparer.Ordinal) == true)
            : null;
        EncounterFrame? encounterFrameForSituation = null;
        if (opensEncounter)
        {
            if (pendingFrame is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {journal.StepIndex}: the beat opens an encounter but resolved no pending frame.");
            }

            encounterFrameForSituation = pendingFrame;
        }
        else if (sceneContext is { IsOpen: true, Frame: { } openFrame })
        {
            encounterFrameForSituation = openFrame;
        }

        var sceneSituation = ActSituationDerivation.Resolve(
            catalog.ActSituations,
            SceneSituationFacts(driftState, catalog, sceneLocation, presenceForBrief, encounterFrameForSituation));

        // D-368 (2026-12-14, session 668beaf9 steps 15-16): the world beat's own place drives this frame's prose and
        // situation, but the OPEN ENCOUNTER's budget comes from the one `SceneBudget` frame the selector used. This is
        // the same sceneContext computed before selection, so the brief and the selector cannot disagree.
        var sceneBrief = BuildSceneBrief(
            catalog,
            driftState,
            driftCel,
            sceneLocation,
            bindings,
            storylet,
            eligibleStoryletIds,
            presenceForBrief,
            granularity,
            intensity.Rung,
            journal.StepIndex,
            head.StepIndex,
            maritalRoomRisk,
            sceneCondition,
            sceneSituation,
            clockStart,
            encounter: sceneContext,
            pendingFrame: pendingFrame);

        // D-379 S2: only an opening or already-open encounter can own a policy route. A pre-encounter private move
        // still commits through the ordinary movement path, but has no encounter frame or durable identity to succeed.
        // Use scene state, not the presence of an id: an open scene missing its durable id must still reach the boundary's
        // explicit configuration error instead of being silently reclassified as a pre-encounter move.
        var encounterOwnsRoute = sceneBrief.SceneOpens || sceneContext?.IsOpen == true;
        var routeRelocation = encounterOwnsRoute
            && StoryletRelocations.IsPrivatePolicy(storylet.Payload.Relocation)
                ? storylet.Payload.Relocation
                : null;
        var routeApplied = routeRelocation is not null && relocationApplied;
        var encounterTransition = DramaStepPlanner.PlanEncounterTransition(
            storylet,
            sceneContext,
            sceneContext?.Encounter,
            sceneContext?.EncounterId,
            pendingFrame,
            routeRelocation,
            routeApplied);
        pendingFrame = encounterTransition.PendingFrame;
        routeRelocation = encounterTransition.RouteRelocation;
        routeApplied = encounterTransition.RouteApplied;

        // D-437 (§0 ruling 5) / D-527 Phase 4: the beat that OPENS the encounter draws each bound principal's speech
        // mode; an accepted mid-encounter advance:join beat draws a seeded baseline for each joining man who does not
        // yet have a committed speech-mode for that encounter. The commit's boundary writes the `speech-mode` facts; a
        // retry renders the plan's modes, never a redraw.
        IReadOnlyList<SpeechMode>? pendingSpeechModes = null;
        if (sceneBrief.SceneOpens)
        {
            // D-568 7A: the opening draw reads the frame already resolved for this step (pendingFrame); no second
            // resolution happens here.
            pendingSpeechModes = PendingSpeechModes(catalog, driftState, bindings, seed, speechPins, pendingFrame);
        }
        else if (sceneContext is { IsOpen: true, EncounterId: { } openSpeechEncounterId }
            && advanceResponse is { Kind: AdvanceResponse.Join })
        {
            pendingSpeechModes = PendingJoinSpeechModes(
                catalog,
                driftState,
                openSpeechEncounterId,
                sceneContext.Encounter.Number,
                advanceResponse,
                seed,
                speechPins,
                sceneContext.Frame);
        }

        // D-142 (spec v2 Ã‚Â§9): THE ACT RECORD is written at the COMMIT, not here (see stage 10), because it follows the
        // RUNG: an act's `intimacy-step` is withheld when the prose did not earn it (D-122 change 4), and a record written
        // from the plan would claim an act is open that the state does not have (measured on night 75af4199: an
        // `act-in-progress` carrying scene 0 on a beat with no rung, and the next beat told to continue an act that had
        // never opened a scene).

        // D-142 spec v2 Ã‚Â§3/Ã‚Â§8: the act the scene has open, for the contract's suppression rule. It is read from the SAME
        // committed facts the effect above read, so the clause the writer gets and the record the commit writes cannot
        // disagree about which act is open. The pair is the career's, not this beat's: the record is keyed on the two
        // people it belongs to, and a beat that binds neither simply has no act beat to suppress.
        var contractWife = WifeAgentId(driftState);
        var contractOther = BoundOtherAgentId(bindings);
        var openAct = contractWife is not null && contractOther is not null
            ? ActContinuity.Open(driftState.Facts, contractWife, contractOther)
            : null;

        // D-161 Ã‚Â§6 B3/B4 (2026-12-02): OPEN COMMITMENTS. A promise with a future time stays owed until it is settled Ã¢â‚¬â€
        // the 2 a.m. appointment of prose session 9373e52d was loaded in step 5 and never mentioned again. At most
        // commitments.maxSurfaced reach one beat, ranked by the authored importance order then by time; each one gets
        // exactly one this-moment clause, and a promise whose hour passed while the pair were apart is settled `lapsed`
        // by the engine so the NEXT beats cannot raise it again. Kept / kept-early / broken / superseded are reported by
        // the extraction (the page shows them) and close the commitment through the same fact.
        var commitmentSettings = catalog.Engine.Commitments
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Kind='EngineSettings' field 'commitments': required for a Drama step; the promise ledger has no default policy.");

        var (commitmentClauses, commitmentEffects) = OpenCommitmentClauses(
            storylet, bindings, driftState, driftCel, commitmentSettings);

        if (commitmentClauses.Count > 0 || commitmentEffects.Count > 0)
        {
            storylet = storylet with
            {
                Payload = storylet.Payload with
                {
                    Contract = storylet.Payload.Contract with
                    {
                        MustInclude = [.. storylet.Payload.Contract.MustInclude, .. commitmentClauses],
                    },
                    Effects = [.. storylet.Payload.Effects, .. commitmentEffects],
                },
            };
        }

        // B10 (2026-11-28, session 4b579265) / D-161 T0.3 (2026-12-02): THE HAND-OFF.
        // A live stated intention is owed
        // by this beat, and the beat addresses it only when it binds every agent the promise names - the declarer and the
        // person it was given to. Binding the declarer alone is what let step 10 of session 9373e52d walk past "I'll be
        // right behind you" without a word: selection already journals the refusal (intention:due), and this is the
        // clause that makes the page say it - keeping it, or marking the break as a decision.
        var commitment = StatedIntention.Live(driftCel, journal.StepIndex);
        if (commitment is not null && !StatedIntention.Addresses(commitment, bindings.Values))
        {
            var name = driftState.Agents.TryGetValue(commitment.AgentId, out var declarer) ? declarer.DisplayName : commitment.AgentId;
            var aimedAt = commitment.AimedAtAgentId is not null && driftState.Agents.TryGetValue(commitment.AimedAtAgentId, out var target)
                ? target.DisplayName
                : null;
            storylet = storylet with
            {
                Payload = storylet.Payload with
                {
                    Contract = storylet.Payload.Contract with
                    {
                        MustInclude = [.. storylet.Payload.Contract.MustInclude, StatedIntention.Clause(commitment, name, aimedAt)],
                    },
                },
            };
        }

        // D-063 (2026-11-26): the claim mode is planned from HER readings, the arrangement and the live themes - never from a
        // trope. Only the two acts that put the decision on the page carry it.
        var claimPlan = storylet.Id is "om.claim" or "wife.test-him"
            ? ClaimModes.Compute(
                ClaimModeReadings(driftState, bindings, catalog.Setup.Arrangement),
                catalog.Engine.RequireClaimModes())
            : null;

        // D-064 part 5 (D-137: named, each in its own voice): the bound agents' state in words, for the writer. Computed from the drift state the beat is being planned against, so
        // what the prompt says is what the gate and the effects read.
        var moodNotes = AffectMoodNotes(driftState, bindings);

        // D-465: the finish-move chooser needs the wife's first-time/cheating context before the writer contract;
        // these same values feed the scene contract below, so they are computed once here.
        var situationHusbandId = HusbandAgentId(driftState);
        var situationWifeId = WifeAgentId(driftState);
        KnowledgeState? situationKnowledge = situationHusbandId is not null && situationWifeId is not null
            ? SituationKnowledge.Of(driftState.Facts, situationHusbandId, situationWifeId)
            : null;

        // D-325 (operator 2026-12-13: "he should have full memory of what he saw each act"): the act-by-act record of what
        // he has watched, straight from the journal â€” every committed step that carried a WatcherPov position for him,
        // with the act its own `act-in-progress` fact recorded. Empty on any beat before he has watched anything.
        var watchedActs = situationHusbandId is null
            ? []
            : WatchedActsFor(committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)step.StepIndex)), situationHusbandId);
        // D-393: watch memory is evidence, not any Secret knowledge state. The display witness's hides-knows makes the
        // husband Secret long before this point, but only a WatcherPov committed for him is encounter watch memory. A
        // finish-only watcher has no act list, so check the committed plans as well as the act list.
        var watchedEncounter = situationHusbandId is not null
            && (watchedActs.Count > 0
                || WatchedEncounterFor(
                    committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)step.StepIndex)),
                    situationHusbandId));
        // D-432: first watch is per ENCOUNTER, not per beat. While this is the first encounter he has watched, every
        // step of it is still his first time; a later watched encounter is recognition, not discovery. The current
        // encounter is the same identity the plan below records: an opening beat takes the next epoch, a continuation
        // its open scene.
        EncounterIdentity? currentEncounter = encounterIdentity is null
            ? null
            : sceneBrief.SceneOpens ? encounterIdentity.Opening() : encounterIdentity;
        var currentEncounterId = sceneBrief.SceneOpens
            ? EncounterId.ForOpening(
                journal.StepIndex,
                currentEncounter?.Number
                    ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Step {journal.StepIndex} opens an encounter without a selection identity."))
            : sceneContext?.EncounterId;
        bool? firstWatchedEncounter = situationHusbandId is not null
            && currentEncounter is { Number: > 0 } currentWatchEncounter
                ? !WatchedEarlierEncounterFor(
                    committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)step.StepIndex)),
                    situationHusbandId,
                    currentWatchEncounter.Number)
                : null;
        // D-434: the wife's own two novelty axes, both per encounter. "First with this man" also respects the dyad's
        // lovers-before history; "first cheating" is the first other-man intimacy in this run. A prior-history
        // lovers-before fact is not, by itself, evidence of a prior affair: it can be a pre-marriage romance.
        var situationOtherId = BoundOtherAgentId(bindings);
        bool? firstTimeWithThisMan = situationWifeId is not null
            && situationOtherId is not null
            && currentEncounter is { Number: > 0 } currentManEncounter
                ? !WifeHasBeenWithThisManBefore(
                    driftState,
                    situationWifeId,
                    situationOtherId,
                    currentManEncounter.Number)
                : null;
        bool? firstTimeCheating = situationWifeId is not null
            && situationHusbandId is not null
            && situationOtherId is not null
            && currentEncounter is { Number: > 0 } currentAffairEncounter
                ? !WifeHasCheatedBefore(
                    driftState,
                    situationWifeId,
                    situationHusbandId,
                    currentAffairEncounter.Number)
                : null;


        // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending beat has no place of its own. The move is selected once,
        // here, and both the contract and the `finish` fact read it Ã¢â‚¬â€ the page and the record cannot disagree. RULING C
        // (2026-12-06): the same is true of a finish-in-act ACT Ã¢â‚¬â€ the finish is the model's, not the act's.
        var stopPoint = DecideStopPoint(storylet, driftState, bindings);
        var finishInAct = string.Equals(stopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal);
        var finishChoice = await FinishChoiceForAsync(
            catalog,
            storylet,
            driftState,
            driftCel,
            agents,
            bindings,
            journal,
            sessionId,
            sceneLocation,
            firstTimeWithThisMan,
            firstTimeCheating,
            finishInAct,
            cancellationToken);

        // D-413 (session beb2e274 steps 10-11): an inside finish is the open act continuing. Carry the open act's
        // staging position into the finish contract (read from the act's committed plan); otherwise the finish writer
        // has no position and silently defaults to another (observed: legs-up -> lap). Only the inside landings inherit;
        // a landing off her body may legitimately reposition and the finish writer stages that move.
        var finishStagingHint = finishChoice is { } chosenFinish
            && storylet.Payload.Tags.Contains("finish-renderer", StringComparer.Ordinal)
            && FrameBands.InsideFinishLocations.Contains(chosenFinish.Move.Key, StringComparer.Ordinal)
                ? OpenActStagingHint(committedSteps, openAct)
                : null;


        // ARC SLICE 1 (ruling 1C, 2026-12-03): the knowledge state is derived from the committed facts, not declared.
        // Null when the cast has no husband/wife pair (a fixture, a scene without the marriage), so the contract is
        // unchanged; a provided state is what SituationKnowledge.Of returned and is never defaulted. The stance is not
        // wired yet (3C's source is still open), so only the stance-free frames (conceal) can select for now.
        // Q5/A3 (2026-12-03, the wardrobe implementor's ruling): the staging reads the folded garment state (post
        // re-dress) so it can declare the minimum transition the act's exposure needs.
        var foldedWardrobes = WardrobeStateFold.Build(wardrobeState.Facts, catalog.Setup);

        // D-437 (§0 rulings 5-8): this beat's per-actor speech bands — the journaled baselines moved by the authored
        // progression (arousal thresholds, the act register's pull, the finish's climb) and capped by the rung's authored
        // ceiling. ONE computation, two consumers: the watcher's hearing clause and the scene's SPEECH section, so the
        // cover and the scene cannot disagree about what is said and how far it carries.
        var speechBands = SpeechBandsFor(
            catalog,
            driftState,
            storylet.Payload,
            bindings,
            currentEncounter,
            pendingSpeechModes,
            speechPins,
            RequireRung(catalog, intensity.Rung),
            IsFinishBeat(storylet),
            currentEncounterId,
            sceneBrief.SceneOpens,
            // D-568 7B: the opening reads the pending frame; a continuation reads the frame already resolved for the
            // step (pendingFrame is null there, and encounterFrameForSituation equals the open frame).
            pendingFrame ?? encounterFrameForSituation);

        // Ruling 3C, first pass: the stance is DERIVED from state that already exists Ã¢â‚¬â€ knowledge, co-location, and
        // whether the beat binds him into the act. A transition beat can move it later; nothing is stored yet.
        var husbandInScene = situationHusbandId is not null
            && driftState.Agents.TryGetValue(situationHusbandId, out var husbandAgent)
            && string.Equals(husbandAgent.LocationId, sceneLocation, StringComparison.Ordinal);
        var husbandInTheAct = storylet.Payload.Roles.Any(role =>
            string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal));
        // D-534 (operator, session 9f3b8f38): a covered pair is hidden from the husband. He is in the room and knowing,
        // but the cover hides the pair from him: the stance is Hidden (in the room, not watching), not Watches. The
        // perception gate is the D-525 shape; D-526 reverted it because it was not requested.
        var situationConcealment = ConcealmentState.InForce(driftState);
        // D-544: the opening facade contact has no committed cover fact yet (FacadeCover.Effects writes it at commit).
        // Its own authored facade sightline is the room cover the act is legal through and already hides the pair from
        // every husband vantage, so the opening contract/stance reads that cover instead of the watch frame.
        var roomCoverHidesPair = FacadeCover.RoomCoverHidesPair(sceneBrief);
        var husbandCanSeePair = !roomCoverHidesPair
            && husbandInScene
            && situationHusbandId is not null
            && situationWifeId is not null
            && situationConcealment.Perceives(situationHusbandId, situationWifeId)
            && DramaRoles.OtherBindings(bindings)
                .All(pair => situationConcealment.Perceives(situationHusbandId, pair.Value));
        SceneStance? sceneStance = situationKnowledge is { } known
            ? SituationStance.Of(known, husbandInScene, husbandInTheAct, husbandCanSeePair)
            : null;
        var watcherId = sceneStance == SceneStance.Watches ? situationHusbandId : null;
        // D-316 (operator 2026-12-11): the concealed watcher's POV. The predicate is computed ONCE here and decides only
        // whether the POV position is appended â€” it never feeds the scene location, the frame (beyond W4b's conceal rule),
        // the scene kind, the brief or the pair's contracts. The operator's ruling: "there should be no difference
        // wheather there is a watcher or not".
        var watcherPovId = WatcherPov.AgentId(
            driftState,
            sceneLocation,
            storylet,
            bindings,
            ConcealmentState.InForce(driftState));
        var watcherPositions = ResolveWatcherPositions(catalog.Setup.Cast, settings, watcherId, watcherPovId);
        watcherId = watcherPositions.WatcherId;
        watcherPovId = watcherPositions.WatcherPovId;

        // FINISH-FACIAL MODEL (2026-12-03): a facial finish carries the authored facial state's cues and sentence, so
        // the page renders the model instead of inventing euphemism from the label "Facial Eyes Closed".
        var finishFacialDetail = finishChoice?.Facial is { Length: > 0 } facialState
            && catalog.FinishFacialTypes.TryGetValue(facialState, out var facialModel)
                ? facialModel
                : null;

        // D-220 (2026-12-07, operator: "the man can be dominant or not (get on your knees, open your mouth)" / "different
        // reactions from the wife role (reluctant, eager, begging for it)"): the chosen control level and her register
        // carry the pack's own words into the finish contract, so the page stages the reaction rather than only the place.
        var finishControlDetail = finishChoice is { } withControl
            && catalog.FinishControls.TryGetValue(withControl.Control, out var controlModel)
                ? controlModel
                : null;
        var finishReceptivityDetail = finishChoice is { } withRegister
            && catalog.FinishReceptivities.TryGetValue(withRegister.Receptivity, out var receptivityModel)
                ? receptivityModel
                : null;

        // FINISH-RETURN / D-527: both the wife's finish-return and the watcher's rendered return carry every terminal
        // HIS finish from the newest finished encounter, naming each man distinctly without filtering to a single man.
        var isFinishReturn = storylet.Payload.Tags.Contains("content:finish-return", StringComparer.Ordinal);
        var isWatcherReturn = storylet.Payload.Tags.Contains(WatcherReturnFacts.WatcherReturnTag, StringComparer.Ordinal);
        // D-532: the brief path's composed return is a return beat too (IsReturnBeat already covers it), so its wife's
        // private carries the same finish-residue clause the canonical return gets. It is deliberately NOT a
        // content:finish-return beat, so it gets no RecentFinishDetail scene clause - the residue stays private.
        var isBriefReturn = storylet.Id.StartsWith("brief.return-composed", StringComparison.Ordinal);
        var finishMemory = isFinishReturn || isWatcherReturn || isBriefReturn
            ? FinishMemoryFor(driftState, situationWifeId)
            : null;
        var recentFinishDetail = isFinishReturn && finishMemory is not null
            ? RecentFinishClause(driftState.Clock.Minute, finishMemory)
            : null;

        var scenePlaceDefinition = catalog.Setup.Locations
            .FirstOrDefault(location => string.Equals(location.Id, sceneLocation, StringComparison.Ordinal));
        var facadeCoverZone = scenePlaceDefinition is not null && sceneBrief.FacadeSightline is { } briefSightline
            ? RoomGraph.Zone(scenePlaceDefinition, briefSightline.ZoneId)
            : null;
        var alreadyAtFacadeCover = !sceneBrief.SceneOpens
            && sceneBrief.FacadeSightline is { } activeFacadeSightline
            && encounterFrameForSituation is { CoverZoneId: { Length: > 0 } committedZoneId }
            && string.Equals(committedZoneId, activeFacadeSightline.ZoneId, StringComparison.Ordinal)
            && string.Equals(encounterFrameForSituation.CurrentLocationId, sceneLocation, StringComparison.Ordinal);

        IReadOnlyList<string>? privateRoomAdmittedFamilies = null;
        bool? privateRoomFinishPermitted = null;
        if (string.Equals(storylet.Id, "world.commit.a-private-room", StringComparison.Ordinal)
            && liveSelectionRequest is not null)
        {
            var readiness = RouteReadiness.Evaluate(
                storylet,
                bindings,
                sceneLocation,
                liveSelectionRequest,
                catalog.Engine.RequireRoutes().PrivateRoomMinAdmittedBand);
            privateRoomAdmittedFamilies = readiness.AdmittedActFamilies;
            privateRoomFinishPermitted = readiness.FinishPermitted;
        }

        var contracts = ContractBuilder.Build(new ContractRequest(            storylet,
            bindings,
            checks.Checks,
            checks.Noticing,
            tempo,
            storylet.Payload.Tempo,
            intensity.Rung,
            boundaryRuleIds,
            controls,
            AgentDisplayNames(driftState),
            Spouses.Map(driftState.Couples),
            // ARCHITECTURE-V2 section 16.1 rule 3: a beat whose own declared movement brings a bound agent into the scene
            // stages the arrival in that agent's contract ("he comes to her"), never as a silent teleport.
            arrivedAgentIds,
            // The recorded place's authored label: a beat that relocates the pair stages the WALK to it by name
            // (ARCHITECTURE-V2 section 16.1 rule 3, relocation amendment 2026-11-19).
            sceneLocationLabel,
            // S2: the brief's must-not clauses are the frame's enforceable half and join every position's contract.
            sceneBrief,
            // S4b: a suppressed private-if-needed policy is a beat in the room the pair are already in, so its arrival
            // is staged as "he comes to her", not as the relocation walk.
            relocationApplied,
            // 2026-11-21: the marriage bed with her husband one door away carries the door/risk clause.
            MaritalRoomRisk: maritalRoomRisk,
            EncounterPlaceLabel: encounterPlace.Label,
            // THEMES-IGNITE: a mid-scene transforming ignition adds its condition to every position's contract.
            SceneCondition: sceneCondition,
            // BOUNDARY-PROSE (2026-11-22): the applicable rules' payloads, so each position's contract states the
            // prohibition in the payload's own concrete clause instead of rendering an internal id as words.
            BoundaryRules: catalog.BoundaryRules,
            // MULTIPLE OTHER MEN (2026-11-23): a two-suitor cast states which man each beat is about; a one-other cast
            // passes a single name and its contract is unchanged.
            OtherManNames: OtherManNames(driftState),
            // THE CHEATING GRADIENT (2026-11-23): her night's highest betrayal weight and the act it was, so a confession
            // or a discovery beat names what actually happened ("a blowjob") instead of the binary "cheated".
            Betrayal: BetrayalHistory.Of(driftState, bindings),
            // B2 (2026-11-28, session 4b579265): who has already arrived somewhere in this session. A beat that brings one
            // of them into a room stages a MOVE, never a second party arrival - the audit night replayed the prologue's
            // arrival at beat 6, bag in hand and the front door not yet shut, an hour after it happened.
            AlreadyInTheHouseAgentIds: AgentsAlreadyArrived(driftState),
            // B5 REGISTER: the om family speaks in his voice, resolved from his own dimensions at plan time.
            Agents: driftState.Agents,
            // D-063: a claim beat carries the mode her own numbers reach and the disposition note those numbers imply.
            ClaimDisposition: claimPlan?.DispositionNote,
            ClaimPlannedMode: claimPlan is null ? null : ClaimModes.Tag(claimPlan.Planned),
            // D-142 spec v2 Ã‚Â§3/Ã‚Â§8: the open act, so an act beat's one-act rule is replaced by the continuity clause.
            ActInProgress: openAct,
            // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending the move catalog selected, so the page states where it
            // lands and how she takes it instead of the writer inventing a place.
            Finish: finishChoice,
            Knowledge: situationKnowledge,
            WatchedActs: watchedActs,
            WatchedEncounter: watchedEncounter,
            FirstWatchedEncounter: firstWatchedEncounter,
            FirstTimeWithThisMan: firstTimeWithThisMan,
            FirstTimeCheating: firstTimeCheating,
            Wardrobes: foldedWardrobes,
            Stance: sceneStance,
            WatcherAgentId: watcherId,
            WatcherControl: watcherPositions.WatcherControl,
            FinishFacialDetail: finishFacialDetail,
            FinishControlDetail: finishControlDetail,
            FinishReceptivityDetail: finishReceptivityDetail,
            RecentFinishDetail: recentFinishDetail,
            FinishMemory: finishMemory,
            WatcherPovAgentId: watcherPovId,
            WatcherPovControl: watcherPositions.WatcherPovControl,
            // D-377 T1 (2026-12-15): the POV contract states the scene's authored voyeur text as the vantage.
            SceneVoyeurDescription: catalog.Setup.Locations
                .FirstOrDefault(location => string.Equals(location.Id, sceneLocation, StringComparison.Ordinal))?.VoyeurDescription,
            // D-339: the sightline his hiding beat recorded, so the POV contract can bound what he sees.
            WatcherVantage: WatcherVantageFor(driftState, watcherPovId),
            // DISPLAY EXPOSURE Slice 1: the display's optional nearby husband and his resolved response, or null.
            DisplayWitness: displayWitness,
            // D-621 / F9: the public-surface witness; when the response is worth rendering the builder appends the
            // husband's own scene position and private channel, mirroring the display witness.
            HusbandWitness: husbandWitness,
            // D-446: the engine-side answer to an advance, or null on a non-advance beat.
            AdvanceResponse: advanceResponse,
            PrivateRoomAdmittedFamilies: privateRoomAdmittedFamilies,
            PrivateRoomFinishPermitted: privateRoomFinishPermitted,
            // D-413: the open act's position for an inside finish; null everywhere else.
            OpenActStagingHint: finishStagingHint,
            // D-505: the previous committed page's staging position, so an act continuing in the same staging does
            // not ask for the move that reaches it (which fought the Continue: clause and replayed the page).
            PreviousStagingPosition: PreviousStagingPosition(committedSteps),
            // D-437: the beat's speech bands — the watcher's hearing clause reads the pair's loudest band.
            SpeechBands: speechBands,
            // D-527 Phase 5: persisted default private-channel word and sentence bounds; every rendered/verified
            // position contract carries explicit targets with no runtime fallback.
            PrivateTarget: catalog.Engine.RequirePrivateTarget(),
            DiscoveryGround: discoveryGround,
            FacadeCoverZone: facadeCoverZone,
            AlreadyAtFacadeCover: alreadyAtFacadeCover));

        // Q5/A3: the staging's declared garment transitions become engine facts. They are built here, before the render
        // and the verifier, and committed with the prose (same commit), so the verifier judges the page against the
        // post-transition wardrobe instead of rejecting a correct removal.
        var stagingGarmentFacts = new List<Fact>();
        foreach (var assertion in RequireContractGarments(contracts, journal.StepIndex))
        {
            stagingGarmentFacts.Add(new Fact(
                factIds(),
                assertion.FactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["agent"] = assertion.AgentId,
                    ["article"] = assertion.Article,
                    ["detail"] = assertion.Detail,
                },
                FactProvenance.Engine,
                "Backstory",
                true,
                driftState.Clock.Minute,
                driftState.StepIndex + 1,
                false,
                null,
                "declared garment transition for the act's staging"));
        }

        var beatWardrobeState = stagingGarmentFacts.Count > 0
            ? wardrobeState with { Facts = [.. wardrobeState.Facts, .. stagingGarmentFacts] }
            : wardrobeState;

        // ARC SLICE 1: the frame's state (the watch frame writes `watched`) commits with the beat.
        var situationFrame = contracts.Frame;
        var situationFrameFacts = new List<Fact>();
        if (situationFrame?.WritesFactType is { } frameFactType
            && situationHusbandId is not null && situationWifeId is not null)
        {
            situationFrameFacts.Add(new Fact(
                factIds(),
                frameFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = situationHusbandId,
                    ["b"] = situationWifeId,
                },
                FactProvenance.Engine,
                "Backstory",
                true,
                driftState.Clock.Minute,
                driftState.StepIndex + 1,
                false,
                null,
                "situation frame state"));
        }

        // The prologue's declared aspects are must-include clauses for the writer. A re-issued prologue asks only for
        // the aspects its earlier beats did not establish: the storylet carries every declared aspect, and this replaces
        // that set with the missing subset (never none when the beat is being played at all).
        if (opening)
        {
            contracts = PrologueAspectProgress.ForStep(
                contracts,
                PrologueAspectProgress.Missing(catalog.Setup, head));
        }

        var plan = new StepPlan(
            journal.StepId,
            journal.StepIndex,
            clockStart,
            clockEnd,
            storylet.Id,
            storylet.Version,
            sceneLocation,
            arrivedAgentIds,
            bindings,
            checks.Checks,
            contracts.Positions,
            intensity.Rung,
            storylet.Payload.Tempo,
            new List<RngDraw>(journal.Draws),
            sceneBrief,
            ignition,
            // FINISH-VARIATION: the place the planned finish effect will record, evaluated once against the same state
            // the commit will read (the finish itself is not committed yet, so the rotation index is the same).
            DreamGenClone.Domain.RolePlay.Drama.Director.FinishVariation.IsFinish(storylet)
                ? DreamGenClone.Domain.RolePlay.Drama.Director.FinishVariation.PlannedPlace(storylet, driftCel, bindings)
                : null,
            // COHESION STAGE 1: a pinned/scheduled beat is an override, not a drawn thread beat. The flag is plan data so a
            // prose retry re-commits the same decision (and writes no thread facts either).
            Picked: picked is not null || opening,
            // THE PARTY AS CONCURRENT ARENAS: the live timetable, read against the cast BEFORE the beat, journaled with
            // the plan so the report prints "what was available when" instead of recomputing it.
            ArenaSchedule.Read(liveArenas, new List<AgentRuntime>(driftState.Agents.Values)),
            // THE CHOOSER (STEP 11): the verdict this beat's activity received, its four terms and, for a pass, the
            // sentence the beat commits. Plan data: the transcript, run.json, the analyser and a replay read this record
            // and never re-derive the score from a state that has moved.
            arenaChoice,
            // THE CHOOSER'S NO-DECISION RECORD: set only when the chooser had nothing to judge, so an ordinary beat with
            // no verdict carries its named cause (no schedule / nothing open / nothing left to decide).
            arenaGap,
            // TIME-SYSTEM-DESIGN (D-006 Phase A): the elapsed minutes, the band and the source, journaled with the decision
            // that produced them. Phase A changes no behaviour; it makes the per-beat spread visible.
            beatTime,
            // D-123 (2026-11-28): the beat declared stop point travels with the plan, so the verifier and the rung check honour
            // the beat that was planned instead of inferring it from the prose.
            // D-123 A3 (2026-11-28, operator ruling): THE ACT PERMITS, THE PLAN CHOOSES.
            StopPoint: stopPoint,
            // D-142: the act budget's per-beat record, so a replay reads the same promotion decision the draw used.
            Budget: budget,
            // D-168: the director's decision (proposals, scheduler pick, manager verdict) travels with the plan.
            AgentDirection: journal.AgentDirection,
            // D-444: the thread classifier's pass over the pre-manager pool, including exclusions the final pinned report
            // does not show.
            Thread: selectionThread,
            // D-223: the encounter the beat is played in Ã¢â‚¬â€ the one it OPENS when the brief says so, so the next beat's
            // round sees the opener as its first member instead of breaking against it.
            Encounter: encounterIdentity is null
                ? null
                : sceneBrief.SceneOpens ? encounterIdentity.Opening() : encounterIdentity,
            // D-379/D-379B: the frame the opening beat resolved, written by the boundary when the scene actually opens.
            EncounterFrame: pendingFrame,
            // D-379 S2: the committed route's own record — the beat's private relocation policy and whether the beat's
            // own placement recorded it as applied. The boundary writes the successor encounter-frame from these two
            // values; a refused/suppressed movement carries false and writes nothing.
            RouteRelocation: routeRelocation,
            RouteApplied: routeApplied,
            // DISPLAY EXPOSURE Slice 1: the witness decision is plan data, so the retry renders and commits the same
            // perception/response instead of re-deciding from a state that has moved.
            DisplayWitness: displayWitness,
            // D-621 Slice 1: the public-surface witness decision is plan data, reused verbatim by retry and replay.
            HusbandWitness: husbandWitness,
            // D-413: the act beat's chosen position travels with the plan so its following finish can continue it.
            StagingPosition: contracts.Staging?.Position,
            // D-437: the opening beat's drawn per-actor speech modes — plan data, committed beside the scene-open.
            SpeechModes: pendingSpeechModes,
            // D-446: the advance answer is plan data so the inspect panel shows the path and a retry re-commits it.
            AdvanceResponse: advanceResponse,
            EncounterId: currentEncounterId,
            MaxOtherMen: currentEncounterId is null ? null : catalog.Setup.MaxOtherMen,
            MaterialChangeFrames: null,
            AdvanceDeferralMinutes: RequireAdvanceResponsePolicy(catalog.Engine).RequireDeferralMinutes(),
            DiscoveryGround: discoveryGround);
        journal.Plan = plan;

        foreach (var check in checks.Checks)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.CheckResolvedEvent(sessionId, journal.StepId, check),
                cancellationToken);
        }

        foreach (var position in contracts.Positions)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.ContractIssuedEvent(
                    sessionId,
                    journal.StepId,
                    position.AgentId,
                    ContractBuilder.Render(position.Contract)),
                cancellationToken);
        }

        // --- Stage 5: views and prompts. ---
        journal.Stage = "views";

        // B3 (2026-11-28, session 4b579265): THE MAP AND THE PAGE. A beat whose bound cast is mostly somewhere else, and which
        // brings nobody there, is planned from a place the cast has left - the audit read beat 6 with Ken "elsewhere" although
        // beats 3-5 had put him in the game room. It is journaled by name; nothing is moved.
        var spreadFromScene = LocationAgreement.Disagree(
            [.. plan.Positions.Select(position => position.AgentId)],
            plan.SceneLocationId,
            CommittedLocations(driftState),
            arrivedAgentIds);
        var locationDeviations = new List<ProseDeviation>();
        if (spreadFromScene.Count > 0)
        {
            locationDeviations.Add(new ProseDeviation(
                    plan.Positions[0].AgentId,
                    VerificationClass.Presence,
                    VerifierAction.AcceptWithDeviation,
                    LocationAgreement.Evidence(
                        spreadFromScene,
                        plan.SceneLocationId,
                        CommittedLocations(driftState),
                        AgentDisplayNames(driftState))));
        }

        // The place comes from the plan and nowhere else: the render-time derivation from the initiator's current
        // location (the pre-amendment ResolveSceneLocation) is what let a beat be written in a room the state never
        // recorded (ARCHITECTURE-V2 section 16.1 rule 1).
        var presence = presenceForBrief;
        var format = ChannelFormat.FromSettings(catalog.Engine.ChannelFormat);
        var views = ViewBuilder.Build(new ViewRequest(
            wardrobeState,
            plan.Positions,
            [],
            checks.Noticing,
            bindings,
            storylet.Payload.Contract.CovertActions,
            intentions,
            sceneLocation,
            catalog.Timeframe.HistoryWindow,
            catalog.Voices,
            catalog.FactTypes,
            catalog.Setup,
            arrivedAgentIds,
            PresetNotes: presetNotes));

        journal.Stage = "prompts";
        var previousWatcherCovers = BuildPreviousWatcherCovers(committedSteps, journal.StepIndex);
        var repairPositions = BuildRepairPositions(
            sessionId,
            journal.StepId,
            catalog,
            driftState,
            views,
            plan.Positions,
            request,
            format,
            opening,
            // The state clock this moment happens at: the advanced clock the plan commits (the same value the reader
            // transcript stamps the step with), never a clock the render is asked to advance itself (A5-01).
            plan.ClockEnd,
            committedSteps,
            journal.StepIndex,
            previousWatcherCovers);

        // --- Stages 6-7: render, verify, and repair (RepairLoop); then the reader close. ---
        IReadOnlyList<RenderRecord> renders = [];
        string sceneText = string.Empty;
        string? summaryText = null;
        string? summaryCallId = null;
        var positions = repairPositions;
        // T-S2-38 amendment: extraction and reconciliation run INSIDE the repair loop, as its prose gate. A contradiction
        // therefore spends one repair attempt (a scene re-render with the violation feedback) before the class policy
        // can fail the step; this state is the LAST pass the gate judged, which is the pass that commits (or the pass
        // the original DRAMA-EXT-001 failure names).
        ProseGateState? gate = null;
        // D-122 change 4 (2026-11-28): the LAST attempt's verification record is the authoritative pass value for the rung, so
        // it is threaded into the commit explicitly rather than inferred from deviations. Declared here because the commit stage is
        // outside the render block.
        var proseVerified = true;
        var rungEarned = true;

        // SESSION SURVIVAL (2026-11-22): the named deviations the repair loop committed with when its only rejecting
        // class was the verifier's mustNotPresent. Declared outside the render block because the reconciliation stage
        // (a later block) is what writes them into the committed step's journal.
        IReadOnlyList<ProseDeviation> verifierDeviations = [];

        if (positions.Count > 0)
        {
            journal.Stage = "render-verify";
            var sceneMemory = BuildSceneMemory(committedSteps, journal.StepIndex);
            // 2026-12-08 (session a68df937 step 16): the first act of a NEW encounter is not a continuation of the
            // previous encounter. D-174's last-five-beats history is the previous encounter's finish and lead-in; on this
            // beat the writer replayed that encounter (the phone, the husband at the bunkie door) instead of continuing
            // the previous page and walking to the bunkie. SCENE MEMORY carries the previous page, which is the only
            // lead-in a new scene needs; the history is for the escalation INSIDE an open encounter.
            var interactionHistory = plan.Brief is { SceneOpens: true } && IsEncounterAct(catalog, plan)
                ? null
                : BuildInteractionHistory(committedSteps, journal.StepIndex);
            // D-303 (2026-12-11): the previous committed page's place, read from its plan. The opening predicate compares it
            // to this beat's place; an unavailable row (first beat, replay) leaves the open scene as the only truth.
            var previousSceneLocation = PreviousCommittedSceneLocation(committedSteps);
            gate = new ProseGateState();
            var gateState = gate;
            var outcome = await _repairLoop.RunAsync(
                new RepairRequest(
                    sessionId,
                    plan,
                    positions,
                    presence,
                    catalog.BoundaryRules,
                    catalog.Policy,
                    format,
                    BuildScenePrompt(catalog, plan, presence, wardrobeState, sceneLocation, opening, sceneMemory, closing, presetNotes, moodNotes, wardrobeAcknowledgement, interactionHistory, previousSceneLocation, speechBands),
                    Gate: (pass, ct) => RunProseGateAsync(
                        sessionId,
                        journal.StepId,
                        plan,
                        storylet,
                        catalog,
                        wardrobeState,
                        opening,
                        gateState,
                        pass,
                        request.IgnoreProsePresenceMoves
                            || (finishPending && IsFinishBeat(storylet))
                            // D-621 milestone M1a (agent decision, operator-vetoable): a route-opening beat's plan owns
                            // the move into the encounter frame. A prose-originated presence move (the extractor
                            // misattributed another character's kitchen line to the wife) must not split the pair and
                            // stop the route fact opening the scene (DRAMA-CFG-003). The drop is journaled.
                            || plan.Brief?.SceneOpens == true,
                        commitmentClauses,
                        ct),
                    Views: views,
                    LocationLabels: LocationLabels(catalog.Setup.Locations),
                    // BOUNDARY-PROSE: the same known-sex cast the extraction gate and the close gate use.
                    BoundaryAgents: BoundarySexes.Of(driftState.Agents.Values),
                    // D-135 section 3.4: the recorded wardrobe the pass is judged against (empty when nothing is recorded).
                    Wardrobe: FlattenWardrobe(beatWardrobeState, catalog.Setup),
                    // D-239: the place the beat is staged in, for the verifier's facade sightline check.
                    ScenePlace: catalog.Setup.Locations.FirstOrDefault(location =>
                        string.Equals(location.Id, sceneLocation, StringComparison.Ordinal)),
                    // D-315: a movement beat's page may open at the place the arriving agents came from.
                    DepartureLocationIds: DepartureLocationIds(plan, storylet, driftState),
                    // D-379 S4: the selected ladder/finish act's defining clauses, so a wrong-act render is a RejectStep
                    // rather than an accepted Commitment deviation. Empty for non-act beats (ordinary policy unchanged).
                    ActDefiningClauses: ActDefiningClauses.Of(storylet.Payload, plan.Positions),
                    // GROK-PROSE-FIRST (2026-12-28): the previous committed page, the journaled state the Prose-first
                    // advisory classifier reads. The same SceneMemory the scene prompt's handoff was built from.
                    PreviousPageText: sceneMemory?.Scene),
                cancellationToken);

            journal.Attempts.AddRange(outcome.Attempts);
            journal.Calls.AddRange(outcome.Calls);
            // D-122 change 4: the last attempt's own verification record decides whether the rung is earned.
            // D-122 change 4 (2026-11-28, operator): NO ATTEMPTS MEANS NOT VERIFIED. A path that commits without a verdict did not
            // earn the rung, so the default is false rather than true.
            proseVerified = outcome.Attempts.Count > 0 && outcome.Attempts[^1].Pass;

            // D-140 COHESION (2026-11-29): an act that was STAGED but overran still earned its rung - the act happened on the
            // page, and the overrun is a separate defect. Only a beat whose own clause was MISSED (a Commitment violation on a
            // POSITION, e.g. mustIncludeMissing of the act's mechanics) did not stage the act, and only that withholds the rung.
            // THE SCENE IS NOBODY'S POSITION (2026-11-29, operator session 8df71e24): a Commitment miss on `agentId: "scene"`
            // is a FRAME clause (the register's "the other man is Dean", the relocation walk), not a statement that the act did
            // not happen - it was withholding the rung on the operator's step 3, where the act WAS staged and the only violation
            // was the scene's walk clause. The rule now lives in `RungEarned`, where it is unit-tested.
            // 2026-12-01: the storylet's OWN must-include clauses veto the rung too, even when the verifier attributes the miss
            // to the scene position (the ladder beats render their act clause there).
            //
            // D-367 (2026-12-14, session 668beaf9 steps 8-15): a promise clause is NOT an act clause. D-161 appends the
            // open-commitment clause to the storylet's contract for the writer, but passing the WHOLE contract to
            // RungEarned made a missed appointment clause veto the act's rung. The act had happened (the prose said so);
            // only the separate appointment beat was missed. The result was `intimacy-attempt` with scene 0 instead of
            // `intimacy-step`, so the scene never opened and the encounter could never reach its terminal finish.
            // Exclude exactly the clauses D-161 injected; every real act/frame clause still vetoes as before.
            var rungOwnedClauses = RungOwnedClauses(
                storylet.Payload.Contract.MustInclude, commitmentClauses);
            rungEarned = RungEarned.Of(proseVerified, outcome.Attempts, rungOwnedClauses);

            if (outcome is RepairOutcome.AcceptedWithDeviation acceptedDeviationOutcome)
            {
                verifierDeviations = acceptedDeviationOutcome.Deviations;
            }

            // B3: the place disagreement is a property of the PLAN, so it is journaled whatever the render did.
            if (locationDeviations.Count > 0)
            {
                verifierDeviations = [.. verifierDeviations, .. locationDeviations];
            }

            if (outcome is RepairOutcome.Rejected rejected)
            {
                journal.VerificationJson = Serialize(new
                {
                    attempts = journal.Attempts,
                    // GROK-PROSE-FIRST (2026-12-28): the failed beat names the policy that rejected it.
                    verificationProfile = catalog.PolicyProfileId,
                    settingsRevision = catalog.SettingsRevision,
                });
                await JournalFailureAsync(session, journal, rejected.Code, rejected.Message, cancellationToken);
                return DramaStepResult.Failed(
                    journal.StepId,
                    journal.StepIndex,
                    journal.Kind,
                    rejected.Code,
                    rejected.Message);
            }

            renders = outcome.Renders;
            sceneText = outcome.Scene;

            // The loop calls the gate on every pass it would otherwise decide, so a non-rejected outcome with positions
            // always carries the gate's last pass. A missing one is a programming error, never a silent second extraction.
            if (gate.Reconciliation is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{journal.StepId}' committed without the prose gate judging its last pass; the repair loop "
                    + "must run the gate before it returns a committable outcome.");
            }

            journal.Stage = "close";

            // D-192 (2026-12-05): the close call is now the step's SUMMARY, so it is optional. A failed or timed-out
            // summary never fails the step: the beat commits without one, and the failure is journaled as a
            // `SummaryFailed` event. The opening beat still skips it for the D-021 reason below.
            if (journal.Kind != DramaStepKind.Opening)
            {
                var close = await CloseAsync(
                    sessionId,
                    journal.StepId,
                    plan,
                    storylet,
                    intensity,
                    catalog,
                    renders,
                    outcome.Scene,
                    sceneLocation,
                    presence,
                    driftState,
                    cancellationToken);
                if (close is not null)
                {
                    journal.Calls.Add(close.Call);

                    // D-315 (2026-12-11, session 6b17084d step 14): the recap is fed into the next beat's scene memory.
                    // When the beat's must-not forbids a discovery, a recap that says "Ken walked in onâ€¦" is the only
                    // place the forbidden discovery exists and it propagates it. Discard the recap; the step still
                    // commits and the scene's verdict is unchanged (D-192: the summary is optional).
                    if (SummaryGuard.Forbidden(plan, close.Text) is { } summaryReason)
                    {
                        await EmitSummaryFailureAsync(
                            sessionId,
                            journal.StepId,
                            plan.StepIndex,
                            "summary:forbidden-discovery",
                            summaryReason,
                            cancellationToken);
                    }
                    else
                    {
                        summaryText = close.Text;
                        summaryCallId = close.Call.CallId;
                    }
                }
            }

            journal.RendersJson = Serialize(StepProse.From(outcome.Scene, plan.Positions, renders, summaryText));

            // D-192 (2026-12-05): the close call writes the step's SUMMARY, a recap. It is not story prose, so it is not
            // extracted, boundary-checked, relocation-checked, or otherwise validated: it can never fail the step or
            // write a fact. The scene's own verdict (the gate above) is the only one that commits facts. A failed or
            // timed-out summary is already handled by CloseAsync (SummaryFailed) and the step commits without it.
            // D-315 adds one exception: a recap that asserts a forbidden discovery is DISCARDED (SummaryGuard), never
            // committed and never fed to the next beat's memory.
        }
        else
        {
            if (journal.Kind == DramaStepKind.Moment)
            {
                journal.Kind = DramaStepKind.TimeSkip;
            }
        }

        // --- Stages 8-9: the reconciliation the gate produced for the committed pass. ---
        var acceptedProseFacts = new List<Fact>();
        var withheldOutcomes = new List<string>();
        // The committed pass's gate result, kept past the block so the cast-off-stage guard can re-serialize the same
        // verification record with its extra deviation (ARCHITECTURE-V2 section 16.1 rule 6).
        ExtractionCallResult? committedExtraction = null;
        IReadOnlyList<ExtractionDiscard> committedDiscards = [];
        ReconciliationResult? committedReconciliation = null;
        if (positions.Count > 0)
        {
            // The close has already run, as it did when extraction followed it; a contradiction that survives the repair
            // budget fails here, with the same code and message the fatal path always used.
            journal.Stage = "reconcile";
            var committed = gate!;
            var extraction = committed.Extraction;
            var extractionDiscards = committed.Discards;
            var extractedFacts = committed.Facts;
            var reconciliation = committed.Reconciliation;
            committedExtraction = extraction;
            committedDiscards = extractionDiscards;
            committedReconciliation = reconciliation;

            // A8-01 / ARCHITECTURE-V2 section 14 (amended 2026-11-10): a planned lands outcome the extraction did not
            // confirm is a deviation, not a failed step. The branch's effects must NOT be committed - the prose the
            // reader saw did not show that branch - so every unconfirmed check id goes to the committer's withheld set
            // and every withheld Interpretive claim's fact-type key joins it. The step commits; the prose stands.
            withheldOutcomes.AddRange(committed.Withheld);

            await _debugEvents.WriteAsync(
                DramaDebugEvents.ExtractionResultEvent(
                    sessionId,
                    journal.StepId,
                    extractedFacts,
                    reconciliation,
                    extractionDiscards,
                    extraction.Unusable),
                cancellationToken);

            foreach (var deviation in reconciliation.Deviations)
            {
                await _debugEvents.WriteAsync(
                    DramaDebugEvents.ProseDeviationEvent(
                        sessionId,
                        journal.StepId,
                        deviation.AgentId,
                        deviation.Class,
                        deviation.Policy,
                        deviation.Evidence),
                    cancellationToken);
            }

            // SESSION SURVIVAL (2026-11-22): a pass whose only rejecting class was the verifier's mustNotPresent commits
            // with the named DRAMA-VER-002 deviation. The repair loop emitted the event; the deviation itself must be
            // durable in the step's own reconciliation so the transcript ("- deviation:"), the analyser and the Director
            // panel read it. It is merged BEFORE this journal write, so the committed row carries it. It is not merged
            // before the event loop above, or the orchestrator would emit the same event a second time.
            if (verifierDeviations.Count > 0)
            {
                var mergedDeviations = new List<ProseDeviation>(
                    verifierDeviations.Count + reconciliation.Deviations.Count);
                mergedDeviations.AddRange(verifierDeviations);
                mergedDeviations.AddRange(reconciliation.Deviations);
                reconciliation = reconciliation with { Deviations = mergedDeviations };
                committedReconciliation = reconciliation;
            }

            var rejecting = new List<VerificationViolation>();
            foreach (var violation in reconciliation.Violations)
            {
                if (VerificationClasses.ActionFor(catalog.Policy, violation.Class) == VerifierAction.RejectStep)
                {
                    rejecting.Add(violation);
                }
            }

            journal.VerificationJson = SerializeReconciliation(
                journal.Attempts,
                extraction,
                extractionDiscards,
                reconciliation,
                withheldOutcomes,
                presenceRejections: null,
                verificationProfile: catalog.PolicyProfileId,
                settingsRevision: catalog.SettingsRevision);

            if (rejecting.Count > 0)
            {
                // ITERATION 11, stage 2: when the ONLY thing the prose did wrong is show the outcome the plan refused,
                // the plan wins and the step commits - the session must never die on this class. The prose facts stay
                // rejected (the committed state keeps the plan's decision); the deviation is journaled with its code and
                // the prose fragment, so the Director panel shows it. Anything else in the rejecting set keeps today's
                // behaviour (repair, then reject), which is why the eligible set must cover EVERY rejecting violation.
                var committable = ProseDeviations.Committable(reconciliation.Contradictions, rejecting);
                if (committable.Count == 0)
                {
                    var message = BuildReconciliationMessage(journal.StepIndex, rejecting);
                    await JournalFailureAsync(session, journal, "DRAMA-EXT-001", message, cancellationToken);
                    return DramaStepResult.Failed(
                        journal.StepId,
                        journal.StepIndex,
                        journal.Kind,
                        "DRAMA-EXT-001",
                        message);
                }

                // SESSION SURVIVAL (2026-11-22): the named deviation is already in reconciliation.Deviations, written by
                // the reconciler when it created the contradiction (so it is journaled whether its class is
                // AcceptWithDeviation or RejectStep). It was emitted by the loop above and is in the journal write above;
                // adding it here too would duplicate the entry in the transcript, the analyser and the Director panel.
            }

            acceptedProseFacts.AddRange(BuildCommittedFacts(reconciliation.Accepted, plan, factIds));
        }

        // STEP 11: a PASSED activity's own low-resolution record commits with the beat Ã¢â‚¬â€ one or two engine facts
        // (`activity-passed` plus `joined-activity` for who was there), and a SKIP's `activity-skipped` on its first
        // reading only. They join the step's facts exactly as a storylet's effects would, so the journal, the store and a
        // replay read one list.
        if (arenaChoice is not null
            && arenaChoice.Card.Verdict is ArenaVerdict.Pass or ArenaVerdict.Skip)
        {
            acceptedProseFacts.AddRange(ArenaMontage.Facts(
                arenaChoice.Card,
                clockEnd,
                journal.StepIndex,
                driftState.Agents.Values,
                factIds));
        }

        // --- Stage 10: commit (effects, perception, milestones, arc recognition, cooldowns). ---
        journal.Stage = "commit";

        // THE ACT CHAIN, per beat (2026-11-29, operator request): one record naming which of the four stages Ã¢â‚¬â€ select,
        // draw, verify, record Ã¢â‚¬â€ failed for the act chain, with the act candidates' counts, the reasons they were refused,
        // the scene kind and the rung's verdict. It answers "why is there no act" without a night.
        var actChain = ActChainOf(
            catalog,
            actChainSelection,
            storylet,
            sceneBrief,
            rungEarned,
            journal.Attempts,
            journal.StepIndex,
            proseVerified,
            storylet.Payload.Contract.MustInclude);

        // D-142 (spec v2 Ã‚Â§9): THE ACT RECORD, written with the rung it describes. An act that LANDED writes
        // `act-in-progress` (the pair, its code, the act's own words, the step, the scene); the act it replaces is closed
        // first with `how: escalated`, and a finish closes it with `how: finished`. The boundary stamps both with the scene
        // they belong to and writes `how: scene-closed|separated` when a close ends the encounter under an open act.
        // `rungEarned` is the gate: an act beat whose prose did not earn its rung writes no record at all.
        var actEffects = ActContinuity.Effects(
            storylet.Payload,
            bindings,
            driftState.Facts,
            sceneBrief.SceneNumber,
            journal.StepIndex,
            actLanded: rungEarned);

        // D-521: the facade encounter's room cover is state. The act's room-cover reading made it legal, but the
        // facade-only beats read a cover fact; record the cover the opening act used, once, so those beats are no
        // longer blocked behind a cover state the act never wrote. This does not reclassify the encounter.
        var facadeCoverEffects = FacadeCover.Effects(
            bindings,
            sceneBrief.FacadeSightline,
            sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),
            opensScene: sceneBrief.SceneOpens,
            actLanded: rungEarned,
            facadeContactAct: string.Equals(sceneBrief.ActKind, "facade", StringComparison.Ordinal) && sceneBrief.ContactAct,
            facts: driftState.Facts);

        // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending beat carries no place. The engine selects the move from
        // the catalog (her limits, the dominance line, the act family, his intensity) and writes the `finish` fact itself Ã¢â‚¬â€
        // place, facial, swallow, willingness, control, receptivity Ã¢â‚¬â€ so the prose and the record cannot disagree and no
        // counter rotation survives. Her ending does not close the encounter; only his does.
        var finishEffects = FinishEffectsFor(storylet, finishChoice);

        // 2026-12-02 (the b27823f8 read): A RUNG THAT DID NOT LAND IS NOT RETRIED IN THE SAME SCENE. Beats 6 and 8 of
        // that night drew the bare grind, wrote no rung, and the next beat drew the same rung again Ã¢â‚¬â€ because the ladder
        // only counts rungs that LANDED. Recording the attempt makes the ladder move past a rung it cannot write,
        // instead of spending the scene on it. The attempt is not a ladder step: it writes no arousal and no rung, and
        // only the selector's monotonic gate reads it.
        var attemptEffects = AttemptEffectsFor(storylet, bindings, rungEarned, sceneBrief.SceneNumber);

        // 2026-12-02 (the b27823f8 read): ONE FINISH PER BEAT. When the engine's own move wrote the finish, a prose
        // finish extracted from the same page is the same event in different words Ã¢â‚¬â€ step 16 of that night committed a
        // grinding Pull-out AND a handjob on the thigh. The engine's record is the plan's decision; the prose copy is
        // dropped rather than appended.
        if (finishEffects.Count > 0)
        {
            acceptedProseFacts.RemoveAll(fact => string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal));
        }

        // D-135 section 3.6: an engine-declared re-dress commits with this beat, on the same list as the extracted facts,
        // so the journal, the store and a replay read one list and the next step's fold includes it.
        if (reDressFacts.Count > 0)
        {
            acceptedProseFacts.AddRange(reDressFacts);
        }

        // Q5/A3: the staging's declared garment transitions commit with this beat, on the same list as the extracted
        // facts, so the journal, the store and a replay read one list and the next step's fold includes them.
        if (stagingGarmentFacts.Count > 0)
        {
            acceptedProseFacts.AddRange(stagingGarmentFacts);
        }

        if (situationFrameFacts.Count > 0)
        {
            acceptedProseFacts.AddRange(situationFrameFacts);
        }


        // D-276 (2026-12-09): THE SITUATION STATE IS JOURNALED. The modifiers and the mode are the model's live state; a
        // beat would otherwise carry no record of which of them is in force, and the brief/selector could only re-derive it
        // silently. They commit as facts (family/name) beside the act record, so the journal says what the night is.
        var situationEffects = SituationEffectsFor(agents, driftState.Facts);
        var displayWitnessEffects = new List<string>();
        if (displayWitness is not null)
        {
            displayWitnessEffects.AddRange(displayWitness.Effects);
        }

        var husbandWitnessEffects = new List<string>();
        if (husbandWitness is not null)
        {
            husbandWitnessEffects.AddRange(husbandWitness.Effects);
        }

        // D-446: the engine-authored advance answer commits with the beat (the fact, and the appointment when deferred).
        var advanceResponseEffects = new List<string>();
        if (advanceResponse is not null)
        {
            advanceResponseEffects.AddRange(advanceResponse.Effects);
            if (advanceResponse.AdditionalTargets is { } additionalTargets)
            {
                foreach (var target in additionalTargets)
                {
                    advanceResponseEffects.AddRange(target.Effects);
                }
            }
        }

        // D-620: the D-122 prospective-opening-act cleanup was cleared when an opening beat's rung was withheld. Since
        // D-589 an encounter opens on its ROUTE fact (slipped-away/cover) or finish, not on an act's rung, so clearing the
        // plan's encounter identity there left SceneBoundary opening the scene without a durable encounter id
        // (DRAMA-CFG-003). The route/finish facts commit regardless of the rung, so the identity stays; when no scene
        // actually opens, the post-commit check below clears the plan identity instead.

        DramaStepCommitPreparation commitPreparation;
        if (montage || opening)
        {
            commitPreparation = DramaStepPlanner.PrepareScheduledCommit(storylet, plan);
        }
        else if (selectionCommitPreparation is not null)
        {
            commitPreparation = selectionCommitPreparation;
        }
        else
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Selected step '{journal.StepId}' reached commit without selection commit preparation.");
        }
        var commit = DramaStepPlanner.PrepareCommit(
            commitPreparation,
            new CommitInput(
                driftState,
                plan,
                storylet,
                catalog.FactTypes,
                catalog.Recognizers,
                catalog.Storylets,
                checks.Noticing,
                catalog.Timeframe,
                settings,
                catalog.LocationPrivacy,
                catalog.Locations,
                recent,
                sceneLocation,
                factIds,
                withheldOutcomes,
                // FINISH-SYSTEM-DESIGN decision 12 / S1b: the scene satiety predicate is the SCENARIO's authored pack
                // data, handed to the commit-stage boundary pass so the engine evaluates content, never a code constant.
                catalog.Setup.SceneSatiety,
                // THEMES-IGNITE: the ignition engine's own effects (the theme-ignited fact) commit with the beat.
                // COHESION STAGE 1: the thread facts commit with it too, on the same path (ids, channels, scene stamp).
                [.. ignitionEffects, .. threadEffects, .. actEffects, .. facadeCoverEffects, .. finishEffects, .. attemptEffects, .. situationEffects,
                    .. displayWitnessEffects, .. husbandWitnessEffects, .. advanceResponseEffects],
                // THE PARTY AS CONCURRENT ARENAS: the arenas live at this beat's clock, so the commit's room pass writes
                // `both-absent` on the transition into absence. The SAME set the selector was offered Ã¢â‚¬â€ one read.
                liveArenas,
                // STEP 10: the night's sleep this beat's advance applied (0 for an ordinary beat), so the day boundary's
                // journal line can say the day ended on the night rather than on the clock's own end.
                nightSkip,
                // D-122 change 4: the last attempt's verification record, so the rung is earned rather than assumed.
                Verified: rungEarned,
                EncounterPolicyContext: PolicyContext(catalog, driftState, settings, recent),
                Awareness: catalog.Engine.RequireAwareness(),
                HusbandResponse: catalog.Engine.RequireHusbandResponse(),
                Reasons: catalog.Reasons),
            acceptedProseFacts);

        // THE ACT CHAIN, emitted after the commit so the record carries the rung's verdict and the encounter's number.
        // `sceneNumber` is read back from the committed state, so an act that earned its rung and opened a scene says so and
        // one whose rung was withheld says scene 0 - the two facts the operator needs to see without a night.
        var committedSceneNumber = CommittedActChainSceneNumber(commit.State, bindings, journal.StepIndex);
        if (plan.EncounterId is { } prospectiveOpenId
            && prospectiveOpenId.IsOpenedAtStep(journal.StepIndex)
            && !commit.NewFacts.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)))
        {
            plan = plan with { EncounterId = null, EncounterFrame = null, SpeechModes = null };
            journal.Plan = plan;
        }
        await _debugEvents.WriteAsync(
            DramaDebugEvents.ActChainEvent(
                sessionId,
                journal.StepId,
                actChain with { SceneNumber = committedSceneNumber }),
            cancellationToken);

        // ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17): a committed state must never leave
        // the principal cast off stage silently. The original defect (session 3b52193b) left EVERY principal
        // LocationId null and the engine kept committing ambient/world beats. Session a227cf3b showed that the extreme
        // shape is not the dangerous one: only Becky and Ken left, Dean stayed, and "all principals off" never held -
        // ten beats of world/background activity followed. The guard now also names any off-stage principal bound to an
        // ACTIVE arc (the characters the story currently depends on), and keeps the all-principals case.
        // This is a WARNING, never a step failure (a story's very end may legitimately empty the stage); it names the
        // agents and, when the seeded Presence policy accepts deviations, journals it as one.
        var everyPrincipal = CastPresence.AllPrincipalsOffStage(commit.State, catalog.Setup.Cast);
        var castOffStage = CastPresence.PrincipalsOffStage(commit.State, catalog.Setup.Cast, commit.Arcs);
        ProseDeviation? castOffStageDeviation = null;
        if (castOffStage.Count > 0)
        {
            var shape = everyPrincipal.Count > 0
                ? $"every principal character is off stage after step {journal.StepIndex} "
                    + $"({string.Join(", ", castOffStage)}); only the background cast remains."
                : $"principal character(s) bound to an active arc are off stage after step {journal.StepIndex} "
                    + $"({string.Join(", ", castOffStage)}), so the story's own cast cannot be staged.";
            if (catalog.Policy.PerClass.TryGetValue(
                    VerificationClasses.Name(VerificationClass.Presence),
                    out var presencePolicy)
                && presencePolicy == VerifierAction.AcceptWithDeviation)
            {
                castOffStageDeviation = new ProseDeviation(
                    castOffStage[0],
                    VerificationClass.Presence,
                    presencePolicy,
                    VerificationKinds.Evidence(
                        VerificationKinds.CastOffStage,
                        shape + " The step is not failed - an ending may legitimately empty the stage - but the shape is "
                        + "never silent."));
            }

            var named = new List<DramaDebugEvents.OffStageAgent>(castOffStage.Count);
            foreach (var agentId in castOffStage)
            {
                var displayName = agentId;
                foreach (var member in catalog.Setup.Cast)
                {
                    if (string.Equals(member.AgentId, agentId, StringComparison.Ordinal))
                    {
                        displayName = member.DisplayName;
                        break;
                    }
                }

                named.Add(new DramaDebugEvents.OffStageAgent(agentId, displayName));
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.CastOffStageEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    named,
                    castOffStageDeviation is not null),
                cancellationToken);
        }

        // ARCHITECTURE-V2 section 16.1 rule 7 (proposed 2026-11-18): the sibling of the off-stage guard. A principal can be
        // ON stage and still be stranded - present, in a place with no other principal, beat after beat (live session
        // 3d22aa48: Ken stood in the hallway from step 2 to step 12 while every selected beat bound the wife and the other
        // man). The off-stage guard above cannot see this shape because the character never left the world. This guard is
        // a DIAGNOSTIC: it reads committed states, names the agent, the room and the streak, journals a deviation under
        // the same Presence policy the off-stage guard uses, and NEVER fails the step. It is not a director input; no
        // selection, salience or completion path reads it.
        var isolationDeviations = new List<ProseDeviation>();
        var isolationAlerts = await FindIsolatedPrincipalsAsync(
            sessionId,
            commit.State,
            catalog,
            journal.StepIndex,
            cancellationToken);
        if (isolationAlerts.Count > 0)
        {
            var isolationPolicy = VerifierAction.RejectStep;
            var countedAsDeviation = catalog.Policy.PerClass.TryGetValue(
                    VerificationClasses.Name(VerificationClass.Presence),
                    out isolationPolicy)
                && isolationPolicy == VerifierAction.AcceptWithDeviation;

            var named = new List<DramaDebugEvents.IsolatedAgent>(isolationAlerts.Count);
            foreach (var alert in isolationAlerts)
            {
                var label = alert.LocationId;
                foreach (var location in catalog.Setup.Locations)
                {
                    if (string.Equals(location.Id, alert.LocationId, StringComparison.Ordinal))
                    {
                        label = location.Label;
                        break;
                    }
                }

                named.Add(new DramaDebugEvents.IsolatedAgent(
                    alert.AgentId,
                    alert.DisplayName,
                    alert.LocationId,
                    label,
                    alert.ConsecutiveBeats,
                    alert.AtLeast));

                if (!countedAsDeviation)
                {
                    continue;
                }

                var beats = alert.AtLeast ? "at least " + alert.ConsecutiveBeats : alert.ConsecutiveBeats.ToString();
                isolationDeviations.Add(new ProseDeviation(
                    alert.AgentId,
                    VerificationClass.Presence,
                    isolationPolicy,
                    VerificationKinds.Evidence(
                        VerificationKinds.CastIsolated,
                        $"{alert.DisplayName} ({alert.AgentId}) has been on stage and alone among the principals in "
                        + $"'{label}' for {beats} consecutive beat(s); no other principal shares the room. The threshold "
                        + $"is more than {IsolationWatch.DefaultThresholdBeats} consecutive beats. The step is not "
                        + "failed - this is a staging diagnostic, never a director input - but the shape is never silent.")));
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.CastIsolatedEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    named,
                    IsolationWatch.DefaultThresholdBeats,
                    countedAsDeviation),
                cancellationToken);
        }

        // ARCHITECTURE-V2 section 14: a committed extraction claim the commit boundary refused (an Agent argument naming
        // nobody in the cast) is a journaled deviation about the FACT, never a step failure. Session 840bd051 step 17
        // died on exactly this claim; it now shows up here and the beat plays on. The class is the existing
        // "the world model refused a prose claim" bucket (Presence) because adding a policy class would mean a new
        // seeded perClass entry; the distinct KIND is what names this refusal.
        foreach (var rejection in commit.FactRejections)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.ProseDeviationEvent(
                    sessionId,
                    journal.StepId,
                    rejection.Value,
                    VerificationClass.Presence,
                    VerifierAction.AcceptWithDeviation,
                    VerificationKinds.Evidence(
                        VerificationKinds.FactRejected,
                        $"{rejection.Code}: {rejection.Reason}")),
                cancellationToken);
        }

        // ARCHITECTURE-V2 section 16.1 rule 4: a prose movement the world model refused is a journaled deviation, never
        // a silent ignore and never a step failure. It is recorded with the rest of the step's verification so the
        // operator can see why somebody the prose moved did not move in state.
        if (commit.PresenceRejections.Count > 0)
        {
            foreach (var rejection in commit.PresenceRejections)
            {
                await _debugEvents.WriteAsync(
                    DramaDebugEvents.ProseDeviationEvent(
                        sessionId,
                        journal.StepId,
                        rejection.AgentId,
                        VerificationClass.Presence,
                        VerifierAction.AcceptWithDeviation,
                        VerificationKinds.Evidence(
                            VerificationKinds.PresenceRejected,
                            $"{rejection.Code}: {rejection.Reason}")),
                    cancellationToken);
            }
        }

        if (commit.PresenceRejections.Count > 0 || castOffStageDeviation is not null || isolationDeviations.Count > 0)
        {
            if (committedReconciliation is not null && committedExtraction is not null)
            {
                var guardDeviations = new List<ProseDeviation>();
                if (castOffStageDeviation is not null)
                {
                    guardDeviations.Add(castOffStageDeviation);
                }

                guardDeviations.AddRange(isolationDeviations);
                journal.VerificationJson = SerializeReconciliation(
                    journal.Attempts,
                    committedExtraction,
                    committedDiscards,
                    committedReconciliation,
                    withheldOutcomes,
                    commit.PresenceRejections.Count > 0 ? commit.PresenceRejections : null,
                    guardDeviations,
                    verificationProfile: catalog.PolicyProfileId,
                    settingsRevision: catalog.SettingsRevision);
            }
        }

        // --- Stage 12: completion. ---
        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a TERMINAL basin OFFERS the chosen closing
        // (CompletionDecision.EndingAvailable) and the offer is recorded on the step RESULT; nothing is scheduled and the
        // session stays Running. Only the span end still FORCES a closing into the state (ClosingScheduled), and only a
        // committed closing step completes the session. A resumed session's stale head completion is ignored here (and
        // cleared by this step's delta).
        journal.Stage = "completion";
        var completionBase = completionCleared ? commit.State with { Completion = null } : commit.State;
        var completion = CompletionCheck.Evaluate(new CompletionInput(
            completionBase,
            catalog.Timeframe,
            catalog.Storylets,
            closing,
            catalog.Recognizers,
            CompletionCheck.HorizonMinuteOf(catalog.Timeframe, catalog.Setup.Activities)));

        DramaEndingOffer? endingAvailable = null;
        if (completion.Decision == CompletionDecision.EndingAvailable
            && completion.ClosingStoryletId is { } offeredClosing)
        {
            // The offer is a result, never a schedule: the state keeps Completion null and the operator decides. The
            // closing id is recomputed when the ending is taken, so this record is the CURRENT choice, not a promise.
            endingAvailable = new DramaEndingOffer(offeredClosing, completion.Reason, completion.BasinKeys);
            await _debugEvents.WriteAsync(
                DramaDebugEvents.EndingAvailableEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    offeredClosing,
                    completion.BasinKeys,
                    completion.Reason),
                cancellationToken);
        }
        else if (completion.Decision == CompletionDecision.None
            && completion.Reason.Contains("no closing storylet declares", StringComparison.Ordinal))
        {
            // A reached basin with no covering closing is logged, not failed: play continues.
            await _debugEvents.WriteAsync(
                DramaDebugEvents.CompletionDeferredEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    completion.BasinKeys,
                    completion.Reason),
                cancellationToken);
        }
        else if (completion.Decision == CompletionDecision.ClosingScheduled
            && completion.ClosingStoryletId is { } scheduledClosing)
        {
            // THEME-ARC Ã‚Â§5: the ending preference is journaled with its reason ("chose X over Y because <theme> was
            // dominant"). It is the only record of the rule the operator can read. Only the span end reaches here now.
            await _debugEvents.WriteAsync(
                DramaDebugEvents.CompletionChosenEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    completion.BasinKeys,
                    scheduledClosing,
                    completion.Reason),
                cancellationToken);
        }

        var finalState = completionBase;
        var completed = false;
        if (completion.Decision == CompletionDecision.ClosingScheduled && completion.Completion is not null)
        {
            finalState = finalState with { Completion = completion.Completion };
        }
        else if (completion.Decision == CompletionDecision.Completed)
        {
            // The closing step's own record: the journaled schedule, or (a taken ending) the completion resolved when
            // the operator took it. A closing step is over even if the schedule is somehow absent.
            var record = journal.TakenCompletion;
            if (record is null)
            {
                record = completion.Completion;
            }

            if (record is null)
            {
                record = completionBase.Completion;
            }

            if (record is not null)
            {
                finalState = finalState with { Completion = record };
            }

            completed = true;
        }

        var stateHash = StateHasher.Compute(finalState);
        journal.FactsJson = Serialize(commit.NewFacts);
        journal.DeltasJson = DramaJournalDelta.Serialize(DramaJournalDelta.Create(
            BuildDeltas(drift.DimensionUpdates, commit.DimensionUpdates),
            commit.BeliefUpdates,
            commit.Cooldowns,
            commit.Moves,
            finalState.Completion,
            finalState.Arcs,
            reasonUpdates: commit.ReasonUpdates));

        var step = new DramaStepRecord(
            journal.StepId,
            sessionId,
            journal.StepIndex,
            journal.Attempt,
            DramaStepStatus.Committed,
            journal.Kind,
            null,
            journal.InputJson,
            Serialize(plan),
            journal.IntentionsJson,
            journal.EligibilityJson,
            Serialize(journal.Draws),
            journal.RendersJson,
            journal.VerificationJson,
            journal.FactsJson,
            journal.DeltasJson,
            clockStart,
            clockEnd,
            journal.StateHashBefore,
            stateHash,
            null,
            null,
            DateTime.UtcNow);

        await _journal.AppendCommittedStepAsync(step, journal.Calls, finalState, commit.NewFacts, cancellationToken);

        // AWARENESS-PROFILES-FIT section 1: the belief projection is written on the COMMIT path, not only by tests. Until
        // now every belief lived in the head state and the `DramaBeliefs` table was empty, so the machinery was
        // decorative. The rows carry the evidence: which fact the belief came from (`SourceFactId`) and who it is about
        // (`AboutAgentId`). The rows are the step's own delta, so re-running against the same journal rebuilds them
        // identically (`drama-rebuild-projections`).
        await _journal.WriteBeliefsAsync(
            sessionId,
            journal.StepIndex,
            BeliefRows(commit.BeliefUpdates),
            cancellationToken);

        var updatedSession = session with
        {
            // Running means the session is in play, not that a step is in flight: Ready is genesis accepted with nothing
            // played yet. The workspace badge showing Running after a commit is correct.
            Status = completed ? DramaSessionStatus.Completed : DramaSessionStatus.Running,
            HeadStepIndex = journal.StepIndex,
            HeadStateHash = stateHash,
            CompletionJson = CompletionJson(finalState.Completion),
            // The step's own delta is the thing that clears a resumed completion; the flag has done its job.
            CompletionCleared = false,
            UpdatedUtc = DateTime.UtcNow,
        };

        await _sessions.UpsertSessionAsync(updatedSession, cancellationToken);

        await _debugEvents.WriteAsync(
            DramaDebugEvents.StepCommittedEvent(
                sessionId,
                journal.StepId,
                journal.StepIndex,
                stateHash,
                (int)journal.Clock.ElapsedMilliseconds,
                journal.Calls.Count),
            cancellationToken);

        // ENDINGS ARE OFFERED, NOT FORCED: a taken ending is journaled only once its closing step has actually committed
        // (the operator's decision became a beat), so `ending taken` can never name a closing that failed to play.
        if (journal.TakenCompletion is { } taken)
        {
            // ResolveEndingAtTake never returns a completion without a chosen closing, so the id is non-null here; the
            // null-forgiving operator states that invariant without a default or a post-commit throw.
            await _debugEvents.WriteAsync(
                DramaDebugEvents.EndingTakenEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    taken.ClosingStoryletId!,
                    taken.Basins.Keys.ToList(),
                    "the operator took the ending that was available"),
                cancellationToken);
        }

        // DATA-MODEL 13: one event per committed fact, belief change, milestone, and newly recognized arc. The step's
        // own commit event is already written; these name the journal rows it produced instead of embedding state.
        foreach (var fact in commit.NewFacts)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.FactCommittedEvent(sessionId, journal.StepId, fact),
                cancellationToken);
        }

        foreach (var belief in commit.BeliefUpdates)
        {
            bool? before = null;
            if (driftState.Beliefs.TryGetValue($"{belief.HolderId}|{belief.PropositionKey}", out var prior))
            {
                before = prior.BelievedValue;
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.BeliefChangedEvent(sessionId, journal.StepId, belief, before),
                cancellationToken);
        }

        foreach (var milestone in commit.Milestones)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.MilestoneRecordedEvent(sessionId, journal.StepId, milestone),
                cancellationToken);
        }

        IReadOnlyList<ArcInstance> priorArcs;
        if (driftState.Arcs is not null)
        {
            priorArcs = driftState.Arcs;
        }
        else
        {
            priorArcs = [];
        }

        foreach (var arc in commit.Arcs)
        {
            if (ArcChanged(priorArcs, arc))
            {
                await _debugEvents.WriteAsync(
                    DramaDebugEvents.ArcRecognizedEvent(sessionId, journal.StepId, arc),
                    cancellationToken);
            }
        }


        // --- Stage 11: project (the T-S2-41 seam). A failure is retried within the step and, if it still fails, is a
        // value the next step's drain retries; only a projection that keeps failing becomes the legible DRAMA-PRJ-001
        // (DATA-MODEL 9.4, DramaStepOrchestrator.Projection.cs). ---
        var projection = await ProjectWithRetryAsync(
            new DramaProjectionRequest(
                sessionId,
                journal.StepId,
                journal.StepIndex,
                journal.Kind,
                renders,
                summaryText,
                sceneLocation,
                InitiatorDisplayName(storylet, bindings, driftState),
                InputKind(request),
                AgentDisplayNames(driftState),
                summaryCallId),
            $"The transcript projection of step {journal.StepIndex}",
            cancellationToken);

        if (projection.Failed)
        {
            await _debugEvents.WriteAsync(
                DramaDebugEvents.ProjectionFailedEvent(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    projection.FailureCode,
                    projection.FailureMessage),
                cancellationToken);
        }
        else
        {
            var projectedSession = await RequireSessionAsync(sessionId, cancellationToken);
            await _sessions.UpsertSessionAsync(
                projectedSession with
                {
                    ProjectionStepIndex = journal.StepIndex,
                    UpdatedUtc = DateTime.UtcNow,
                },
                cancellationToken);
        }

        return new DramaStepResult(
            journal.StepId,
            journal.StepIndex,
            DramaStepStatus.Committed,
            journal.Kind,
            null,
            null,
            stateHash,
            completed,
            projection.TurnId,
            projection.Failed,
            projection.FailureCode,
            endingAvailable);
    }

    private async Task<CloseCallResult?> CloseAsync(
        string sessionId,
        string stepId,
        StepPlan plan,
        StoryletEntry storylet,
        IntensityDecision intensity,
        DramaStepCatalog catalog,
        IReadOnlyList<RenderRecord> renders,
        string sceneText,
        string sceneLocation,
        IReadOnlyList<AgentPresence> presence,
        DramaState state,
        CancellationToken cancellationToken)
    {
        try
        {
            string? description = null;
            string? label = null;
            foreach (var location in catalog.Setup.Locations)
            {
                if (string.Equals(location.Id, sceneLocation, StringComparison.Ordinal))
                {
                    description = location.Description;
                    label = location.Label;
                    break;
                }
            }

            var prompt = DramaPromptBuilder.BuildClose(new DramaPromptBuilder.ClosePromptRequest(
                plan.StepIndex,
                plan.TempoId,
                // D-506: the summary's stop line is the same effective stop the scene/positions rendered (for an open
                // act that is ContractBuilder.OpenActStopClause, not the authored base stop).
                plan.Positions.Count > 0
                    ? plan.Positions[0].Contract.StopCondition
                    : storylet.Payload.Contract.StopCondition,
                catalog.Style,
                intensity.Definition,
                renders,
                sceneText,
                sceneLocation,
                description,
                PresentAgents(presence, state, plan.StepId),
                label,
                plan.Positions.Count > 0 ? plan.Positions[0].Contract.ResolvedOutcomes : null));

            return await _close.CloseAsync(
                new CloseRequest(sessionId, stepId, prompt.SystemText, prompt.Text),
                cancellationToken).WaitAsync(_closePolicy.Timeout, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            await EmitSummaryFailureAsync(
                sessionId,
                stepId,
                plan.StepIndex,
                "DRAMA-SUM-001",
                $"the summary call timed out after {_closePolicy.Timeout.TotalSeconds:0.#}s",
                cancellationToken);
            return null;
        }
        catch (TimeoutException)
        {
            await EmitSummaryFailureAsync(
                sessionId,
                stepId,
                plan.StepIndex,
                "DRAMA-SUM-001",
                $"the summary call timed out after {_closePolicy.Timeout.TotalSeconds:0.#}s",
                cancellationToken);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // D-192: the summary is optional. A missing model row, an empty answer, a transport failure, or any other
            // close-call failure is journaled and the step still commits.
            var code = ex is DramaConfigurationException configuration
                ? configuration.Code
                : "DRAMA-SUM-002";
            await EmitSummaryFailureAsync(sessionId, stepId, plan.StepIndex, code, ex.Message, cancellationToken);
            return null;
        }
    }

    private Task EmitSummaryFailureAsync(
        string sessionId,
        string stepId,
        int stepIndex,
        string code,
        string error,
        CancellationToken cancellationToken)
        => _debugEvents.WriteAsync(
            DramaDebugEvents.SummaryFailedEvent(sessionId, stepId, stepIndex, code, error),
            cancellationToken);

    private static IReadOnlyList<RepairPosition> BuildRepairPositions(
        string sessionId,
        string stepId,
        DramaStepCatalog catalog,
        DramaState state,
        IReadOnlyList<ActorView> views,
        IReadOnlyList<PositionPlan> positions,
        DramaStepRequest request,
        ChannelFormat format,
        bool isPrologue,
        int clockMinute,
        IReadOnlyList<DramaStepRecord> committedSteps,
        int stepIndex,
        IReadOnlyDictionary<string, string>? previousWatcherCovers = null)
    {
        var result = new List<RepairPosition>(views.Count);
        var operatorPositions = new SortedSet<string>(StringComparer.Ordinal);
        // D-500: the writer's per-character memory is derived from the committed steps before this one; it is NOT a
        // journal table and does not touch StateCommitter, the committed state hash, or replay. The prompt builder gets
        // it as explicit input (no hidden database lookup inside the pure builder).
        var memorySteps = committedSteps
            .Select(step => new ActorMemoryStep(step.StepIndex, step.PlanJson, step.RendersJson))
            .ToList();
        // D-494: the wife's knowledge of the two men's bodies (full for the husband always, the other man after the
        // crossing), passed to her position prompt for the private / any comparison she makes.
        var wifeKnowledge = views.Any(view => string.Equals(view.Self.Role, DramaRoles.Wife, StringComparison.Ordinal))
            ? WifeCharacterKnowledge.Build(catalog, state)
            : null;

        foreach (var view in views)
        {
            var position = RequirePosition(positions, view.AgentId);
            if (position.Control == AgentControl.Operator)
            {
                operatorPositions.Add(view.AgentId);
                if (!request.OperatorPositions.TryGetValue(view.AgentId, out var text))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step '{stepId}' has operator-controlled position '{view.AgentId}' but the request supplies no "
                        + "text for it; the engine never decides an operator position (A-29).");
                }

                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step '{stepId}' has an empty operator position for agent '{view.AgentId}'.");
                }

                result.Add(new RepairPosition.Operator(position, text));
                continue;
            }

            var voice = catalog.RequireVoice(view.AgentId, view.Self.CharacterDefinitionId);

            // D-172 (2026-12-04): the character knows their own body; the own appearance goes in SELF. The others'
            // bodies stay in BODIES and are gated by perception (the seen/exposed facts).
            string? selfDescription = null;
            if (view.Self.CharacterDefinitionId is { Length: > 0 } selfDefinitionId
                && catalog.CharacterDefinitions is { } definitions
                && definitions.TryGetValue(selfDefinitionId, out var selfDefinition))
            {
                var text = CharacterDescriptionBuilder.Text(selfDefinition);
                selfDescription = text.Length > 0 ? text : null;
            }

            var previousWatcherCover = previousWatcherCovers is not null
                && position.Contract.CovertWordTarget is not null
                && position.Contract.CovertActionIds.Contains(ContractBuilder.WatcherPovCovertId, StringComparer.Ordinal)
                && previousWatcherCovers.TryGetValue(view.AgentId, out var priorCover)
                    ? priorCover
                    : null;
            var memory = ActorMemoryBuilder.Build(
                view.AgentId,
                memorySteps,
                stepIndex,
                clockMinute,
                catalog.Timeframe.HistoryWindow,
                previousWatcherCover);
            var prompt = DramaPromptBuilder.Build(new RenderPromptRequest(
                view,
                position.Contract,
                catalog.Engine,
                catalog.Style,
                RequireRung(catalog, position.Contract.IntensityCeiling),
                voice,
                isPrologue,
                catalog.Timeframe,
                clockMinute,
                memory,
                selfDescription,
                // D-316: a watcher position's must-include IS its instruction (what he sees, how it reaches him, that
                // the private carries how it lands). Every cast position keeps D-179 (no must-include in its prompt).
                IncludeMustInclude: position.Kind != PositionKind.Scene,
                PreviousWatcherCover: previousWatcherCover,
                // D-494: only the wife's position receives the two-men knowledge block.
                KnownCharacters: string.Equals(view.Self.Role, DramaRoles.Wife, StringComparison.Ordinal)
                    ? wifeKnowledge
                    : null,
                // D-506: the writer SELF section renders state in the authored band words, never raw affect./need. keys.
                // D-618 Phase 3a: this character's own active motives in words, under SELF's MOTIVES block.
                DimensionBands: catalog.DimensionBands,
                MotiveNote: ReasonMood.Note(state, view.AgentId, catalog.Reasons, catalog.ReasonDescriptions)));

            result.Add(new RepairPosition.Engine(
                position,
                new RenderRequest(
                    sessionId,
                    stepId,
                    view.AgentId,
                    prompt.SystemText,
                    prompt.Text,
                    prompt.ViewReference,
                    format,
                    IsScene: false)));
        }

        foreach (var pair in request.OperatorPositions)
        {
            if (!operatorPositions.Contains(pair.Key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{stepId}' received operator text for agent '{pair.Key}', but that agent is not an "
                    + "operator-controlled rendering position of this step.");
            }
        }

        return result;
    }

    /// <summary>
    /// D-437 (§0 rulings 2, 5, 11): the per-actor speech modes an encounter opening draws. Every bound principal's
    /// speech source resolves through <see cref="ResolveSpeechProfile"/> (the seed's pinned profile when the character
    /// authors options, else the standing one); the draw runs on the named <c>speech</c> stream, two per agent (vocal,
    /// explicit), indices assigned in the bindings' deterministic order.
    /// </summary>
    internal static IReadOnlyList<SpeechMode>? PendingSpeechModes(
        DramaStepCatalog catalog,
        DramaState state,
        IReadOnlyDictionary<string, string> bindings,
        ulong seed,
        IReadOnlyDictionary<string, SpeechSessionPin> speechPins,
        EncounterFrame? frame)
    {
        var agents = bindings.Values
            .Where(agentId => state.Agents.TryGetValue(agentId, out var agent) && agent.Principal)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(agentId => agentId, StringComparer.Ordinal)
            .ToList();
        if (agents.Count == 0)
        {
            return null;
        }

        // D-568 7A: the facade-voice eligibility reads each agent's BINDING-SLOT role (wife / other / other2 / …),
        // never agent.Role.
        return DrawSpeechModesForAgents(
            catalog, state, agents, BindingRoleByAgent(bindings), seed, speechPins, frame);
    }

    /// <summary>
    /// D-527 Phase 4: draws seeded <c>speech-mode</c> baselines on the <c>speech</c> stream for joining other men whose
    /// <c>advance:join</c> beat is accepted and who do not yet have a committed <c>speech-mode</c> for the open encounter.
    /// </summary>
    internal static IReadOnlyList<SpeechMode>? PendingJoinSpeechModes(
        DramaStepCatalog catalog,
        DramaState state,
        EncounterId encounterId,
        int sceneNumber,
        AdvanceResponseDecision advanceResponse,
        ulong seed,
        IReadOnlyDictionary<string, SpeechSessionPin> speechPins,
        EncounterFrame? frame = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(encounterId);
        ArgumentNullException.ThrowIfNull(advanceResponse);
        ArgumentNullException.ThrowIfNull(speechPins);

        if (!string.Equals(advanceResponse.Kind, AdvanceResponse.Join, StringComparison.Ordinal))
        {
            return null;
        }

        var joiningMen = new HashSet<string>(StringComparer.Ordinal);
        // D-568 7A: the joining man's pool slot (other / other2 / …) from the advance verdict, so the facade-voice
        // eligibility reads the binding slot rather than agent.Role.
        var joiningRoles = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.Equals(advanceResponse.Verdict, AdvanceResponse.Accept, StringComparison.Ordinal))
        {
            var initiatorIsOther = DramaRoles.IsOtherMan(advanceResponse.InitiatorRole);
            var joiner = initiatorIsOther
                ? advanceResponse.InitiatorAgentId
                : advanceResponse.TargetAgentId;
            var joinerRole = initiatorIsOther
                ? advanceResponse.InitiatorRole
                : advanceResponse.TargetRole;
            if (!string.IsNullOrWhiteSpace(joiner))
            {
                joiningMen.Add(joiner);
                if (!string.IsNullOrWhiteSpace(joinerRole))
                {
                    joiningRoles[joiner] = joinerRole;
                }
            }
        }

        if (advanceResponse.AdditionalTargets is { Count: > 0 } additionalTargets)
        {
            foreach (var target in additionalTargets)
            {
                if (string.Equals(target.Verdict, AdvanceResponse.Accept, StringComparison.Ordinal)
                    && DramaRoles.IsOtherMan(target.TargetRole)
                    && !string.IsNullOrWhiteSpace(target.TargetAgentId))
                {
                    joiningMen.Add(target.TargetAgentId);
                    joiningRoles[target.TargetAgentId] = target.TargetRole;
                }
            }
        }

        var agents = joiningMen
            .Where(agentId =>
                state.Agents.TryGetValue(agentId, out var agent)
                && agent.Principal
                && DramaRoles.IsOtherMan(agent.Role)
                && SpeechMode.LatestFor(state.Facts, encounterId, agentId) is null)
            .OrderBy(agentId => agentId, StringComparer.Ordinal)
            .ToList();
        if (agents.Count == 0)
        {
            return null;
        }

        return DrawSpeechModesForAgents(
            catalog, state, agents, joiningRoles, seed, speechPins, frame, sceneNumber, encounterId);
    }

    /// <summary>D-568 7A: agent id → binding-slot role (wife / other / other2 / …) read from the bindings map.</summary>
    private static Dictionary<string, string> BindingRoleByAgent(IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            if (!string.IsNullOrWhiteSpace(pair.Value))
            {
                map[pair.Value] = pair.Key;
            }
        }

        return map;
    }

    private static IReadOnlyList<SpeechMode> DrawSpeechModesForAgents(
        DramaStepCatalog catalog,
        DramaState state,
        IReadOnlyList<string> agents,
        IReadOnlyDictionary<string, string> bindingRoles,
        ulong seed,
        IReadOnlyDictionary<string, SpeechSessionPin> speechPins,
        EncounterFrame? frame = null,
        int sceneNumber = 0,
        EncounterId? encounterId = null)
    {
        var settings = RequireSpeechSettings(catalog);
        var streamSeed = RandomStreams.StreamSeed(seed, DialoguePlanner.StreamName);
        var modes = new List<SpeechMode>(agents.Count);
        var drawIndex = 0;
        foreach (var agentId in agents)
        {
            var agent = state.Agents[agentId];
            speechPins.TryGetValue(agentId, out var pin);
            // D-568 7A: the facade-voice flag comes from the frame and the agent's binding-slot role — never agent.Role.
            var facadeVoice = FacadeVoice.AppliesTo(
                frame,
                bindingRoles.TryGetValue(agentId, out var bindingRole) ? bindingRole : null);
            var mode = DialoguePlanner.Baseline(
                ResolveSpeechProfile(catalog, agent, agentId, pin?.Profile),
                agent,
                settings,
                RandomStreams.Uniform(RandomStreams.Draw(streamSeed, drawIndex)),
                RandomStreams.Uniform(RandomStreams.Draw(streamSeed, drawIndex + 1)),
                facadeVoice);
            var vocal = mode.VocalBaseline;
            var explicitBand = mode.ExplicitBaseline;
            var adoration = mode.Adoration;
            var husbandRef = mode.HusbandReference;
            if (pin is not null)
            {
                if (pin.Vocal is { } pinnedVocal)
                {
                    vocal = pinnedVocal;
                }

                if (pin.Explicit is { } pinnedExplicit)
                {
                    explicitBand = pinnedExplicit;
                }

                if (pin.Adoration is { } pinnedAdoration)
                {
                    adoration = pinnedAdoration;
                }

                if (pin.HusbandReference is { } pinnedHusbandReference)
                {
                    husbandRef = pinnedHusbandReference;
                }
            }

            modes.Add(mode with
            {
                SceneNumber = sceneNumber,
                EncounterId = encounterId,
                VocalBaseline = vocal,
                ExplicitBaseline = explicitBand,
                Adoration = adoration,
                HusbandReference = husbandRef,
            });
            drawIndex += 2;
        }

        return modes;
    }

    /// <summary>
    /// D-437 (§0 rulings 5-8): one beat's per-actor speech bands. An opener reads the plan's pending modes; a
    /// continuation reads the committed <c>speech-mode</c> facts of the open scene (and on an <c>advance:join</c> beat,
    /// reads the joining man's pending mode before it commits). A beat with no open encounter, no modes for its
    /// principals, or an act whose sound forbids speech carries no bands — the section and the watcher's hearing clause
    /// keep their pre-feature shapes, never an invented mode.
    /// </summary>
    internal static IReadOnlyDictionary<string, SpeechBeat>? SpeechBandsFor(
        DramaStepCatalog catalog,
        DramaState state,
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        EncounterIdentity? encounter,
        IReadOnlyList<SpeechMode>? pendingModes,
        IReadOnlyDictionary<string, SpeechSessionPin> speechPins,
        IntensityRung rung,
        bool isFinish,
        EncounterId? encounterId,
        bool isOpening,
        EncounterFrame? encounterFrame = null)
    {
        if (encounter is not { Number: > 0, IsOpen: true } open)
        {
            return null;
        }

        if (ContractBuilder.ActForbidsSpeech(storylet))
        {
            return null;
        }

        var durableId = encounterId ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"Open encounter {open.Number} requires a durable encounter id for speech-mode resolution.");

        var settings = RequireSpeechSettings(catalog);
        var register = ContractBuilder.RegisterKindOf(storylet);
        var isJoinBeat = storylet.Tags.Contains("advance:join", StringComparer.Ordinal);

        // D-568 7B: the bound wife id, the distinct bound other-man ids, and the per-agent binding-slot role, all read
        // from the bindings map (never agent.Role). The facade cover is computed once, lazily, only when a flagged
        // mode exists.
        string? facadeWifeId = null;
        var facadeOtherIds = new List<string>();
        var bindingRoles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            bindingRoles[pair.Value] = pair.Key;
            if (string.Equals(pair.Key, DramaRoles.Wife, StringComparison.Ordinal))
            {
                facadeWifeId ??= pair.Value;
            }
            else if (DramaRoles.IsOtherMan(pair.Key) && !facadeOtherIds.Contains(pair.Value, StringComparer.Ordinal))
            {
                facadeOtherIds.Add(pair.Value);
            }
        }

        var facadeCoverHolds = false;
        var facadeCoverResolved = false;

        var bands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal);
        foreach (var agentId in bindings.Values
                     .Where(agentId => state.Agents.TryGetValue(agentId, out var agent) && agent.Principal)
                     .Distinct(StringComparer.Ordinal)
                     .OrderBy(agentId => agentId, StringComparer.Ordinal))
        {
            var agent = state.Agents[agentId];
            SpeechMode? mode;
            if (isOpening)
            {
                mode = pendingModes?.FirstOrDefault(candidate =>
                    string.Equals(candidate.AgentId, agentId, StringComparison.Ordinal));
            }
            else
            {
                mode = SpeechMode.LatestFor(state.Facts, durableId, agentId);
                if (mode is null && isJoinBeat && pendingModes is not null)
                {
                    mode = pendingModes.FirstOrDefault(candidate =>
                        string.Equals(candidate.AgentId, agentId, StringComparison.Ordinal));
                }
            }

            if (mode is null)
            {
                continue;
            }

            // D-568 7B: the facade cover is resolved once and only when a flagged mode exists; a flagged mode with no
            // frame fails by name through FacadeVoice.Active, never degrades to ordinary.
            if (mode.FacadeVoice && !facadeCoverResolved)
            {
                facadeCoverHolds = FacadeVoice.CoverHolds(state.Facts, facadeWifeId ?? string.Empty, facadeOtherIds);
                facadeCoverResolved = true;
            }

            var bindingRole = bindingRoles.TryGetValue(agentId, out var role) ? role : null;
            var facadeVoiceHolds = FacadeVoice.Active(mode, encounterFrame, bindingRole, facadeCoverHolds, isOpening);

            var beat = DialoguePlanner.Beat(
                mode,
                ResolveSpeechProfile(catalog, agent, agentId, speechPins.TryGetValue(agentId, out var agentPin) ? agentPin.Profile : null),
                agent,
                register,
                rung,
                settings,
                isFinish,
                rung.Label,
                facadeVoiceHolds);
            if (beat is not null)
            {
                bands[agentId] = beat;
            }
        }

        return bands.Count > 0 ? bands : null;
    }

    /// <summary>
    /// D-437 (§0 rulings 2, 3, 11): the catalog lookup, then the ONE resolution rule
    /// (<see cref="DialoguePlanner.Resolve"/>): the seed's pinned profile when the character authors options, else the
    /// definition's standing profile.
    /// </summary>
    private static SpeechProfile ResolveSpeechProfile(
        DramaStepCatalog catalog,
        AgentRuntime agent,
        string agentId,
        SpeechProfile? pinned)
    {
        if (catalog.CharacterDefinitions is not { } definitions
            || agent.CharacterDefinitionId is not { Length: > 0 } definitionId
            || !definitions.TryGetValue(definitionId, out var definition))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agent '{agentId}' has no character definition '{agent.CharacterDefinitionId ?? "(none)"}'; the speech "
                + "profile cannot resolve.");
        }

        return DialoguePlanner.Resolve(definition, agentId, pinned);
    }

    /// <summary>The authored speech-progression policy, or a named configuration failure.</summary>
    private static SpeechSettings RequireSpeechSettings(DramaStepCatalog catalog)
    {
        if (catalog.Engine.Speech is not { } settings)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings 'engine' carries no speech block: the pack must state the speech-progression policy "
                + "(arousal thresholds, climb steps, husband floor); no code default is substituted.");
        }

        DialoguePlanner.ValidateSettings(settings);
        return settings;
    }


    /// <summary>
    /// ARCHITECTURE-V2 12.1a: builds the ONE scene prompt the step renders before its position prompts. The contract is
    /// the plan's first position contract (the plan has no plan-level contract; positions are in the deterministic role
    /// order <see cref="ContractBuilder"/> assigns), with ONE change: its word target is the scene band, not position
    /// zero's band. The scene renders every position's part of the beat and the close, so position zero's 200-400 cannot
    /// describe it; <see cref="ContractBuilder.SceneWordBand"/> derives the band from the positions and the policy
    /// tolerance, and the deterministic and model verifiers are handed the same band. The place is the step's scene
    /// location, and the cast is the agents actually present there.
    /// </summary>
    private static ScenePrompt BuildScenePrompt(
        DramaStepCatalog catalog,
        StepPlan plan,
        IReadOnlyList<AgentPresence> presence,
        DramaState state,
        string sceneLocation,
        bool isPrologue,
        SceneMemory? memory,
        bool isClosing,
        IReadOnlyDictionary<string, IReadOnlyList<string>> presetNotes,
        IReadOnlyDictionary<string, string> moodNotes,
        string? wardrobeAcknowledgement = null,
        string? interactionHistory = null,
        string? previousSceneLocation = null,
        IReadOnlyDictionary<string, SpeechBeat>? speechBands = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(presence);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocation);
        ArgumentNullException.ThrowIfNull(presetNotes);

        if (plan.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{plan.StepId}' has no position; the scene render needs the plan's beat contract.");
        }

        var present = PresentAgents(
            presence,
            state,
            plan.StepId,
            visibleOnly: true,
            stagedAgentIds: plan.RoleBindings.Values.ToList());
        var presentAgentIds = new HashSet<string>(
            present.Select(person => person.AgentId),
            StringComparer.Ordinal);
        var presentScenePositions = ContractBuilder.ScenePositionsOf(plan.Positions)
            .Where(position => presentAgentIds.Contains(position.AgentId))
            .ToList();

        // D-618 Phase 3a + D-641: only present agents' active motives belong on the shared scene prompt.
        var motiveNotes = ReasonMood.Notes(
            state,
            catalog.Reasons,
            catalog.ReasonDescriptions,
            presentAgentIds);
        var presentMoodNotes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in moodNotes)
        {
            if (presentAgentIds.Contains(pair.Key))
            {
                presentMoodNotes[pair.Key] = pair.Value;
            }
        }

        // The prompt states the band the verifier enforces: the sum of the rendering positions plus the close allowance,
        // already widened by the configured tolerance (see ContractBuilder.SceneWordBand's design-gap note). The live
        // failure wrote against "Words: 200-400" while the verifier rejected 662 against 170-460.
        var sceneBand = ContractBuilder.SceneWordBand(
            plan.Positions,
            catalog.Policy.Deterministic.WordBandTolerancePercent);
        var sceneContract = ContractBuilder.SceneContractFor(plan, sceneBand);

        // D-135 section 3.5: what each present character is recorded wearing. Folded from the committed facts (this
        // step's garment facts do not exist yet), so the writer can never be told about clothing the state lacks.
        var foldedWardrobe = WardrobeStateFold.Build(state.Facts, catalog.Setup);
        var wardrobeNotes = new SortedDictionary<string, IReadOnlyList<WornGarment>>(StringComparer.Ordinal);
        foreach (var person in present)
        {
            var worn = WardrobeStateFold.For(foldedWardrobe, person.AgentId);
            if (!worn.IsEmpty)
            {
                wardrobeNotes[person.AgentId] = worn.Articles;
            }
        }

        // D-169 (2026-12-04): the writer's words for the ten prose-driving dimensions, one line per rendering position's
        // agent, out of the same state the beat is planned against. Only the dimensions the agent actually carries are
        // described; a dimension the state does not hold is skipped, never defaulted.
        // D-316 + D-641: present scene positions only — both the appended watcher POV and any off-room not-together
        // position stay out of the shared scene's state and narration-interiority authority.
        var dimensionBandNotes = DimensionBandLexicon.Notes(
            presentScenePositions,
            state,
            catalog.DimensionBands);

        SceneNarrationContext? narration = null;
        if (catalog.Policy.ProseFirst?.Narration?.AllowParticipantInteriority is true)
        {
            var participantStates = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var position in presentScenePositions)
            {
                if (!dimensionBandNotes.TryGetValue(position.AgentId, out var stateNote)
                    || string.IsNullOrWhiteSpace(stateNote))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step '{plan.StepId}' narration participant '{position.AgentId}' requires present, supplied state.");
                }

                var lines = new List<string> { stateNote };
                if (presentMoodNotes.TryGetValue(position.AgentId, out var moodNote)
                    && !string.IsNullOrWhiteSpace(moodNote))
                {
                    lines.Add(moodNote);
                }
                if (!participantStates.TryAdd(position.AgentId, string.Join("\n", lines)))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Step '{plan.StepId}' narration participant '{position.AgentId}' has duplicate scene positions.");
                }
            }
            if (participantStates.Count == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{plan.StepId}' narration requires at least one active scene participant.");
            }
            narration = new SceneNarrationContext(participantStates);
        }

        // D-171 (2026-12-04, operator: "we also need the character description"): the present agents' appearance and
        // observable body from their CharacterDefinition, rendered in the scene prompt's CHARACTERS block. The private
        // sensation stats keep living in the position prompts' BODIES.
        var characterDescriptions = CharacterDescriptionBuilder.Build(catalog, present, state);

        // D-619: the present cast's seeded dyad origins, in public writer-facing words, rendered as RELATIONSHIPS so the
        // shared scene writer cannot present old friends as strangers or stage an introduction that never happened.
        var relationshipContext = RelationshipContext.Build(catalog, state, present);

        // D-494: what the wife knows of the two men's bodies, for her spoken lines. Only when she is in this scene; the
        // block is her knowledge, distinct from the narrator's CHARACTERS reference.
        var wifeKnowledge = present.Any(person => string.Equals(person.Role, DramaRoles.Wife, StringComparison.Ordinal))
            ? WifeCharacterKnowledge.Build(catalog, state)
            : null;

        return DramaScenePromptBuilder.Build(new ScenePromptRequest(
            sceneContract,
            catalog.Setup,
            sceneLocation,
            present,
            catalog.Voices,
            catalog.Engine,
            catalog.Style,
            RequireRung(catalog, plan.Rung),
            isPrologue ? catalog.Prologue : null,
            catalog.Timeframe,
            plan.ClockEnd,
            memory,
            isClosing,
            plan.Brief,
            presetNotes,
            // D-064 part 5 (D-137) + D-641: each present agent's state in words, named and voiced (AffectMood).
            presentMoodNotes,
            // D-124/D-090 (C3): the husband's current stance, named, when he is in the scene.
            StanceNote(state, present),
            // D-135 (2026-11-30): the recorded wardrobe per present character (empty when nothing is recorded).
            wardrobeNotes.Count > 0 ? wardrobeNotes : null,
            wardrobeAcknowledgement,
            // D-169: each rendering position agent's state in the writer's words (null when the pack has no lexicon).
            dimensionBandNotes.Count > 0 ? dimensionBandNotes : null,
            // D-171: the present characters' appearance/observable body (null when no definition carries one).
            characterDescriptions,
            // D-174: the last 5 committed beats before the previous scene (null on the first scenes).
            interactionHistory,
            // D-303/D-433: continue at the place the previous page ended unless this beat opens a new scene, is the
            // prologue, or cuts to another place; the encounter frame's open flag is not the page handoff gate.
            SceneOpeningPolicy.ContinuesFromPreviousPage(
                plan.Brief,
                isPrologue,
                sceneLocation,
                previousSceneLocation,
                plan.ArrivedAgentIds.Count > 0),
            // D-437: the beat's speech bands — the SPEECH section renders from the same bands the watcher clause reads.
            SpeechBands: speechBands,
            // D-494: the wife's knowledge of both men's bodies (full for the husband always, the other man after the
            // crossing) — the writer's source for her spoken comparison.
            WifeCharacterKnowledge: wifeKnowledge,
            Narration: narration,
            MotiveNotes: motiveNotes.Count > 0 ? motiveNotes : null,
            // D-619: the present cast's relationship origins (null when no present pair has a committed origin).
            RelationshipContext: relationshipContext));
    }

    /// <summary>
    /// D-135 section 3.6 (operator ruling A3): the engine-declared re-dress facts for this beat. Triggered by the declared
    /// night skip, or by arriving at a place whose authored garment hints the character's worn set does not match; the
    /// outfit is re-chosen from the character's own catalogue by the same pure resolver the genesis start uses. Every
    /// fact carries Engine provenance; a re-dress that would change nothing emits nothing. Nothing is invented here: a
    /// character with no catalogue is left as the state has them (documented absence).
    /// <para>
    /// The re-dress is a replacement, not an addition: <see cref="WardrobeReDress.Plan"/> removes every active article
    /// absent from the new outfit and resets an unchanged article still carrying an on-body adjustment, so the state the
    /// next prompt prints is the outfit the page just put on (session beb2e274 steps 7 and 15 kept a dress, a swimsuit
    /// and a pulled-aside underwear record at once).
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<Fact>> BuildReDressFactsAsync(
        DramaStepCatalog catalog,
        DramaState state,
        string sceneLocation,
        string sceneLocationLabel,
        bool nightSkip,
        long sessionSeed,
        Func<string> nextFactId,
        CancellationToken cancellationToken)
    {
        var facts = new List<Fact>();
        if (catalog.Setup.Cast.Count == 0)
        {
            return facts;
        }

        IReadOnlyList<DreamGenClone.Domain.RolePlay.WardrobeLeanRule> rules = [];
        var rulesLoaded = false;
        var folded = WardrobeStateFold.Build(state.Facts, catalog.Setup);

        foreach (var member in catalog.Setup.Cast)
        {
            if (member.Wardrobe is null || member.Wardrobe.Catalogue.Count == 0)
            {
                continue;
            }

            if (!state.Agents.TryGetValue(member.AgentId, out var agent) || !agent.Principal)
            {
                continue;
            }

            var worn = WardrobeStateFold.For(folded, member.AgentId);
            var triggered = nightSkip
                || WardrobeStartResolver.NeedsReDress(worn, member, sceneLocation, catalog.Setup.Locations);
            if (!triggered)
            {
                continue;
            }

            if (!rulesLoaded)
            {
                rules = _wardrobeLeanRules is null
                    ? []
                    : await _wardrobeLeanRules.ListAsync(cancellationToken);
                rulesLoaded = true;
            }

            var statValues = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var dim in agent.Dims)
            {
                statValues[dim.Key] = (int)decimal.Round(dim.Value, MidpointRounding.AwayFromZero);
            }

            var lean = DreamGenClone.Domain.RolePlay.WardrobeLeanRuleEvaluator.EvaluateDetailed(
                rules,
                new DreamGenClone.Domain.RolePlay.WardrobeLeanCharacterState(
                    agent.Role,
                    statValues,
                    EncounterStats: null));

            var outfit = WardrobeStartResolver.Resolve(member, sceneLocation, catalog.Setup.Locations, lean, sessionSeed);
            foreach (var change in WardrobeReDress.Plan(worn, outfit))
            {
                var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["agent"] = member.AgentId,
                    ["article"] = change.Article,
                    ["garment"] = change.Garment,
                };

                // The removed fact type declares no assetId or over; the old garment's words are enough to make the
                // "taken off" line readable and the article still carries the authoritative slot.
                if (!string.Equals(change.FactType, GarmentFactTypes.Removed, StringComparison.Ordinal))
                {
                    if (!string.IsNullOrWhiteSpace(change.AssetId))
                    {
                        args["assetId"] = change.AssetId;
                    }

                    if (!string.IsNullOrWhiteSpace(change.Over))
                    {
                        args["over"] = change.Over;
                    }
                }

                facts.Add(new Fact(
                    nextFactId(),
                    change.FactType,
                    args,
                    FactProvenance.Engine,
                    "Backstory",
                    true,
                    state.Clock.Minute,
                    state.StepIndex + 1,
                    false,
                    null,
                    $"declared re-dress for {sceneLocationLabel}"));
            }
        }

        return facts;
    }

    /// <summary>
    /// D-135: the folded garment state of every character, flattened for the extraction and verifier requests (each
    /// article carries its own agent id). Empty when the state records no garment.
    /// </summary>
    private static IReadOnlyList<WornGarment> FlattenWardrobe(DramaState state, ScenarioSetup setup)
    {
        var folded = WardrobeStateFold.Build(state.Facts, setup);
        var articles = new List<WornGarment>();
        foreach (var character in folded.Values)
        {
            articles.AddRange(character.Articles);
        }

        return articles;
    }

    /// <summary>
    /// D-124 / D-090 (C3): the husband's stance line for the scene prompt, or null when he is not among the present agents
    /// (his state governs what the writer stages; a man who is not in the room has nothing to stage here). The wording is
    /// <see cref="HusbandStance.Note"/> so the prompt and the claim planner read one state.
    /// </summary>
    private static string? StanceNote(DramaState state, IReadOnlyList<PresentAgent> present)    {
        foreach (var person in present)
        {
            if (state.Agents.TryGetValue(person.AgentId, out var agent)
                && string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                return HusbandStance.Note(agent.DisplayName, HusbandStance.Current(state.Facts));
            }
        }

        return null;
    }

    /// <summary>The fact types only the escalation families may write: a prose-originated rung or finish is a bypass.</summary>
    private static readonly IReadOnlySet<string> EscalationFactTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "intimacy-step",
        "intimacy-attempt",
        "finish",
    };

    private static bool IsEscalationBeat(StoryletEntry storylet)
        => storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            || storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal);

    private static bool IsFinishBeat(StoryletEntry storylet)
        => storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal);

    /// <summary>
    /// THE FINISH HAPPENS WHERE THEY ARE (2026-11-29), and ONLY the finish. While a finish is pending the orchestrator used
    /// to move every selected beat to the wife's place; a world beat drawn because no finish had a permitted move then
    /// stranded its bound background guest (session <c>6b17084d</c> step 8, <c>world.misses-the-couple</c> bound guest-1
    /// in the living room while the wife was in the game room, and the render refused with <c>DRAMA-CFG-002</c>). The
    /// override is therefore the finish beat's alone; every other beat keeps the place selection resolved for it.
    /// </summary>
    public static string? FinishBeatSceneLocation(StoryletEntry storylet, bool finishPending, DramaState state)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(state);

        if (!finishPending || !IsFinishBeat(storylet))
        {
            return null;
        }

        if (WifeAgentId(state) is not { } wife
            || !state.Agents.TryGetValue(wife, out var runtime))
        {
            return null;
        }

        return runtime.LocationId;
    }

    /// <summary>
    /// The <c>intimacy-step</c> facts stamped with <paramref name="sceneNumber"/> whose OWN committed step carried
    /// <paramref name="kind"/>. A scene can change kind mid-scene (an <c>open</c> scene becomes <c>facade</c> when the
    /// husband arrives), and the new kind's act budget must not be spent by the previous kind's acts (session
    /// <c>6b17084d</c> step 8: `act.gaze`/`act.bare-skin` landed under `open`, then the facade's 2-act budget counted
    /// them and a finish became pending). A step with no recorded kind counts, preserving the pre-kind-aware behaviour.
    /// </summary>
    public static int ActsLandedInKind(
        DramaState state,
        int sceneNumber,
        string kind,
        IReadOnlyDictionary<int, string> kindByStep)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(kindByStep);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);

        // The budget counts ACT BEATS, not every intimacy-step fact. A planned act can write an engine rung and a prose rung
        // on the same step (session 093d0854 steps 12-15 wrote `8f` + `8a`), and counting both spends two budget units for
        // one planned act. Distinct StepIndex keeps the ladder evidence intact while the encounter budget once per beat.
        var actSteps = new HashSet<int>();
        foreach (var fact in state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("scene", out var value)
                || value is not decimal number
                || (int)number != sceneNumber)
            {
                continue;
            }

            if (kindByStep.TryGetValue(fact.StepIndex, out var landedKind)
                && !string.Equals(landedKind, kind, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            actSteps.Add(fact.StepIndex);
        }

        return actSteps.Count;
    }

    /// <summary>The plan's scene kind (<c>brief.situation.kind</c>), or null when the plan carries none.</summary>
    private static string? ReadPlanSituationKind(string planJson, int stepIndex)
    {
        try
        {
            using var document = JsonDocument.Parse(planJson);
            if (document.RootElement.TryGetProperty("brief", out var brief)
                && brief.ValueKind == JsonValueKind.Object
                && brief.TryGetProperty("situation", out var situation)
                && situation.ValueKind == JsonValueKind.Object
                && situation.TryGetProperty("kind", out var kind)
                && kind.ValueKind == JsonValueKind.String)
            {
                return kind.GetString();
            }
        }
        catch (JsonException exception)
        {
            throw JournalJsonError(stepIndex, "PlanJson", exception);
        }

        return null;
    }

    /// <summary>
    /// D-367: the clauses <see cref="RungEarned"/> is allowed to treat as the ACT's own. D-161 injects open-commitment
        /// clauses into the storylet contract so the writer sees them; they are not act staging clauses, and a missed
        /// appointment may not veto the rung. Exactly those injected clauses are removed; every authored act/frame clause
        /// stays. Internal so the orchestrator-level regression pins the same list the commit path uses.
    /// </summary>
    internal static IReadOnlyList<string> RungOwnedClauses(
        IReadOnlyList<string> contractClauses,
        IReadOnlyList<string> injectedCommitmentClauses)
    {
        ArgumentNullException.ThrowIfNull(contractClauses);
        ArgumentNullException.ThrowIfNull(injectedCommitmentClauses);

            return contractClauses.Except(injectedCommitmentClauses, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// The rung a ladder storylet itself plans (2026-11-21): the <c>code</c> of any <c>fact('intimacy-step', {code: Ã¢â‚¬Â¦})</c>
    /// in its own effects or its declared outcomes. It is the code the chain is allowed to advance through; a prose rung
    /// with any other code is a deviation (defect 2(c)). Null when the storylet plans no rung.
    /// </summary>
    private static string? PlannedRungCode(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (TryRungCode(effect, out var code))
            {
                return code;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (TryRungCode(effect, out var code))
                    {
                        return code;
                    }
                }
            }
        }

        return null;
    }

    private static bool TryRungCode(string effect, out string code)
    {
        code = string.Empty;
        if (CelParser.Parse(effect) is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
            || call.Arguments.Count < 2
            || call.Arguments[0].Value is not CelString factType
            || !string.Equals(factType.Value, "intimacy-step", StringComparison.Ordinal)
            || call.Arguments[1].Value is not CelObject args)
        {
            return false;
        }

        foreach (var field in args.Fields)
        {
            if (string.Equals(field.Name, "code", StringComparison.Ordinal) && field.Value is CelString value)
            {
                code = value.Value;
                return true;
            }
        }

        return false;
    }

    private static bool IsEscalationFact(string factTypeId) => EscalationFactTypes.Contains(factTypeId);

    /// <summary>
    /// The committed state's own textual record, for the observation guard: every fact's evidence span. A physical
    /// condition a previous fact already named is established; one no fact names is new even if the current prose
    /// mentions it, which is what stops an incidental invention from becoming canon (2026-11-20).
    /// </summary>
    private static IReadOnlyList<string> EstablishedFactDetails(DramaState state)
    {
        var details = new List<string>();
        foreach (var fact in state.Facts)
        {
            if (!string.IsNullOrWhiteSpace(fact.EvidenceSpan))
            {
                details.Add(fact.EvidenceSpan);
            }
        }

        return details;
    }

    /// <summary>
    /// The scene state the SELECTOR needs (2026-11-20 scene loop). It is derived from committed facts only: the pair's
    /// open/close counts, whether they are in the same room now, and whether the previous step closed a scene (the
    /// one-beat between-scenes gap). It reads no clock and no step counter as a budget; the step index is only used to
    /// identify the IMMEDIATELY previous beat, which is what "one beat of gap" means.
    /// </summary>
    private static SceneSelectionContext? SceneSelectionContextFor(
        DramaState state,
        int stepIndex,
        PostEncounterSettings postEncounter)
        => SceneSelectionContext.For(state.Facts, new List<AgentRuntime>(state.Agents.Values), stepIndex, postEncounter);

    /// <summary>
    /// D-379 S3: the start-rung preference for a beat that may OPEN an encounter (no frame fact exists yet). It resolves
    /// the SAME per-kind packet cell the opening beat's pending frame will freeze — the situation kind is the per-beat
    /// derivation at the wife's current place — and returns its authored <c>StartRungMode</c>. Nothing is persisted here;
    /// the frame is still resolved once and written by the boundary when the beat actually opens the scene. Null when
    /// the pair/place is not assembled (no wife or no declared place, where no act can open); a missing packet/cell is
    /// the resolver's own DRAMA-CFG-002, never a default.
    /// </summary>
    internal static StartRungMode? ProspectiveStartRung(
        DramaStepCatalog catalog,
        DramaState state,
        SceneSelectionContext? scene)
    {
        if (scene is null || scene.IsOpen)
        {
            return null;
        }

        var wife = WifeAgentId(state);
        if (wife is null || !state.Agents.TryGetValue(wife, out var wifeRuntime) || wifeRuntime.LocationId is not { } placeId)
        {
            return null;
        }

        if (!catalog.Setup.Locations.Any(location => string.Equals(location.Id, placeId, StringComparison.Ordinal)))
        {
            return null;
        }

        var presence = AgentPresence.ForState(state, placeId);
        var situation = ActSituationDerivation.Resolve(
            catalog.ActSituations,
            SceneSituationFacts(state, catalog, placeId, presence, frame: null));
        return null; // D-462 retired start-rung ranking; policy does not select or order acts.
    }

    private static EncounterPolicyContext PolicyContext(DramaStepCatalog catalog, DramaState state,
        SessionSettings settings, RecentBeatWindow recent)
        => new(catalog.EncounterPolicies
            ?? throw new DramaConfigurationException("DRAMA-CFG-002", "Pinned EncounterPolicy catalog is required."),
            catalog.Setup, state, settings, catalog.LocationPrivacy, recent,
            catalog.Engine.ExposureRisk?.HardCeilings?.RequireMaxCoverDiscoverRisk());

    /// <summary>
    /// D-325 (2026-12-13, operator: "he should have full memory of what he saw each act"): what the concealed watcher has
    /// already watched, in journal order. A step counts when its plan carried a <see cref="PositionKind.WatcherPov"/>
    /// position for him; the act is the step's own <c>act-in-progress</c> fact ("his mouth on her breast"), the same record
    /// the engine used to open the act. Deduped. Never fabricated: a step with no act record contributes nothing, and an
    /// malformed journal JSON fails the beat with a named diagnostic.
    /// </summary>
    /// <summary>
    /// D-393: true only when a committed plan actually staged a <see cref="PositionKind.WatcherPov"/> for the husband.
    /// This is the watch-memory evidence the D-322/D-325/D-378 clauses require; a display witness or any other Secret
    /// knowledge state is not a substitute.
    /// </summary>
    internal static bool WatchedEncounterFor(
        IEnumerable<(string? PlanJson, string? FactsJson)> committedSteps,
        string husbandId)
        => WatchedEncounterFor(committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)null)), husbandId);

    private static bool WatchedEncounterFor(
        IEnumerable<(string? PlanJson, string? FactsJson, int? StepIndex)> committedSteps,
        string husbandId)
    {
        foreach (var step in committedSteps)
        {
            if (step.PlanJson is { Length: > 0 } planJson
                && PlanWatchesAsPov(planJson, husbandId, step.StepIndex, out _))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// D-161 §6 B3/B4: the open-commitment clauses this beat surfaces, and the lapsed settlements it writes. The clauses
    /// are injected into the storylet contract for the writer; D-367 removes them from the act rung gate and D-574
    /// removes them from the extraction-vs-verifier contradiction. One builder so the primary step and a prose retry of
    /// the same plan see the same injected list.
    /// </summary>
    internal static (List<string> Clauses, List<string> Effects) OpenCommitmentClauses(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        DramaState driftState,
        StateCelView driftCel,
        CommitmentsSettings commitmentSettings)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(driftState);
        ArgumentNullException.ThrowIfNull(driftCel);
        ArgumentNullException.ThrowIfNull(commitmentSettings);

        // D-617 (operator, 2026-12-30): the appointment is off until a full pass rebuilds it. With the setting disabled
        // no commitment clause is injected, so the actors never talk about the appointment in prose.
        if (!commitmentSettings.Enabled)
        {
            return (new List<string>(), new List<string>());
        }

        var commitmentClauses = new List<string>();
        var commitmentEffects = new List<string>();
        var boundAgents = new HashSet<string>(bindings.Values, StringComparer.Ordinal);
        foreach (var owed in OpenCommitments.Rank(OpenCommitments.For(driftCel, commitmentSettings), commitmentSettings))
        {
            if (commitmentClauses.Count >= commitmentSettings.MaxSurfaced)
            {
                break;
            }

            // Only the person who owes the promise can keep it or notice that it passed.
            if (!boundAgents.Contains(owed.AgentId))
            {
                continue;
            }

            // D-161 follow-up (2026-12-11, session 52b3225c step 24): the clause belongs to the PROMISER's page. A beat
            // that binds the promiser but does not render him - `watch.pretend`, `conceal.watcher.*`, the watcher-only
            // responses - cannot keep or mention his promise, and the clause was landing on the watcher's scene instead
            // (the step failed "The appointment is still coming: Dean promised Becky..." with the watcher on the page).
            // Surface it only when the promiser is a rendering role in this beat.
            var promiserRenders = storylet.Payload.Roles.Any(role => role.Renders
                && bindings.TryGetValue(role.Name, out var bound)
                && string.Equals(bound, owed.AgentId, StringComparison.Ordinal));
            if (!promiserRenders)
            {
                continue;
            }

            var promiserIsInitiator = PromiserIsTheInitiator(storylet, bindings, owed.AgentId);
            var name = driftState.Agents.TryGetValue(owed.AgentId, out var promiser)
                ? promiser.DisplayName
                : owed.AgentId;
            var aimedAt = owed.AimedAtAgentId is not null
                && driftState.Agents.TryGetValue(owed.AimedAtAgentId, out var promised)
                    ? promised.DisplayName
                    : null;
            var together = owed.AimedAtAgentId is null || boundAgents.Contains(owed.AimedAtAgentId);

            if (driftCel.ClockMinute >= owed.DueMinute + commitmentSettings.GraceMinutes && !together)
            {
                commitmentClauses.Add(
                    $"The {owed.Horizon} appointment {name} kept was due and has come and gone without the pair "
                    + $"ever being alone for it. In this beat {name} notices that it did - a thought, a look at the clock, "
                    + "a word - so the missed appointment is acknowledged on the page, not dropped.");
                commitmentEffects.Add(Settlement(owed, "lapsed"));
            }
            else if (driftCel.ClockMinute >= owed.DueMinute)
            {
                commitmentClauses.Add(
                    $"The appointment is due now: {name} promised {aimedAt ?? "them"} - \"{owed.What}\". In this "
                    + $"beat {name} either keeps it, or breaks it and the break is on the page.");
            }
            else if (together && promiserIsInitiator)
            {
                // D-438 (session 241a8285 step 18): the pre-due reminder belongs on the promiser's own beat, not on every
                // beat where the promiser merely renders. On a husband-initiated discovery beat the clause reached the
                // scene writer alongside the handoff and it replayed the previous appointment exchange instead of
                // continuing. Due/overdue clauses still surface on any beat; only the early reminder is narrowed.
                commitmentClauses.Add(
                    $"The appointment is still coming: {name} promised {aimedAt ?? "them"} - \"{owed.What}\". "
                    + $"{name} may not be able to wait; if the beat takes it early, say plainly what the standing "
                    + "appointment now is.");
            }
        }

        return (commitmentClauses, commitmentEffects);
    }

    /// <summary>
    /// D-438: the standing-appointment early reminder belongs to the promiser's own beat. The discovery beat's initiator
    /// was the husband, while the promise belonged to the wife; surfacing the reminder there pulled the previous
    /// appointment exchange back into the scene.
    /// </summary>
    internal static bool PromiserIsTheInitiator(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        string promiserId)
    {
        var initiatorRole = storylet.Payload.Initiator?.Role;
        return initiatorRole is not null
            && bindings.TryGetValue(initiatorRole, out var initiator)
            && string.Equals(initiator, promiserId, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-432: true when the husband had a WatcherPov in an encounter number earlier than this one. The current
    /// encounter's own prior watch beats do not count, so every beat of the first watched encounter is still first-time.
    /// </summary>
    internal static bool WatchedEarlierEncounterFor(
        IEnumerable<(string? PlanJson, string? FactsJson)> committedSteps,
        string husbandId,
        int currentEncounter)
        => WatchedEarlierEncounterFor(
            committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)null)), husbandId, currentEncounter);

    private static bool WatchedEarlierEncounterFor(
        IEnumerable<(string? PlanJson, string? FactsJson, int? StepIndex)> committedSteps,
        string husbandId,
        int currentEncounter)
    {
        foreach (var step in committedSteps)
        {
            if (step.PlanJson is { Length: > 0 } planJson
                && PlanWatchesAsPov(planJson, husbandId, step.StepIndex, out _)
                && PlanEncounterNumber(planJson, step.StepIndex) is { } encounter
                && encounter < currentEncounter)
            {
                return true;
            }
        }

        return false;
    }

    private static int? PlanEncounterNumber(string planJson, int? stepIndex)
    {
        try
        {
            using var document = JsonDocument.Parse(planJson);
            if (document.RootElement.TryGetProperty("encounter", out var encounter)
                && encounter.ValueKind == JsonValueKind.Object
                && encounter.TryGetProperty("number", out var number)
                && number.TryGetInt32(out var value))
            {
                return value;
            }
        }
        catch (JsonException exception)
        {
            throw JournalJsonError(stepIndex, "PlanJson", exception);
        }

        return null;
    }

    internal static IReadOnlyList<string> WatchedActsFor(
        IEnumerable<(string? PlanJson, string? FactsJson)> committedSteps,
        string husbandId)
        => WatchedActsFor(committedSteps.Select(step => (step.PlanJson, step.FactsJson, (int?)null)), husbandId);

    private static IReadOnlyList<string> WatchedActsFor(
        IEnumerable<(string? PlanJson, string? FactsJson, int? StepIndex)> committedSteps,
        string husbandId)
    {
        var acts = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var step in committedSteps)
        {
            if (step.PlanJson is not { Length: > 0 } planJson)
            {
                continue;
            }

            if (!PlanWatchesAsPov(planJson, husbandId, step.StepIndex, out var storyletId))
            {
                continue;
            }

            var what = step.FactsJson is { Length: > 0 } factsJson
                ? ActInProgressWhat(factsJson, step.StepIndex)
                : null;
            // D-378: the terminal finish and its resolve carry no `act-in-progress`. Their authoritative memory is the
            // finish/finish-resolved facts, passed separately to the return contracts. Never substitute a storylet id
            // for an act the journal did not record.
            if (!string.IsNullOrWhiteSpace(what) && seen.Add(what))
            {
                acts.Add(what);
            }
        }

        return acts;
    }

    /// <summary>
    /// D-434: true when this wife/other dyad has any prior intimacy - lovers-before at genesis, or a committed
    /// intimacy-step in an earlier encounter. Same-encounter acts do not make the first encounter a repeat.
    /// </summary>
    internal static bool WifeHasBeenWithThisManBefore(
        DramaState state,
        string wifeId,
        string otherId,
        int currentEncounter)
    {
        foreach (var fact in state.Facts)
        {
            if (string.Equals(fact.FactTypeId, DyadHistory.FactType, StringComparison.Ordinal)
                && FactArg(fact, "a") == wifeId
                && FactArg(fact, "b") == otherId)
            {
                return true;
            }

            if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && FactArg(fact, "a") == wifeId
                && FactArg(fact, "b") == otherId
                && IntimacyWasInEarlierEncounter(fact, currentEncounter))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// D-434: true when this wife has had an other-man intimacy in an earlier encounter. Per run: a lovers-before
    /// Backstory fact alone is not proof of a prior affair (it can be a pre-marriage romance).
    /// </summary>
    internal static bool WifeHasCheatedBefore(
        DramaState state,
        string wifeId,
        string husbandId,
        int currentEncounter)
    {
        foreach (var fact in state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                || FactArg(fact, "a") != wifeId
                || !IntimacyWasInEarlierEncounter(fact, currentEncounter))
            {
                continue;
            }

            var partner = FactArg(fact, "b");
            if (partner is null
                || string.Equals(partner, wifeId, StringComparison.Ordinal)
                || string.Equals(partner, husbandId, StringComparison.Ordinal))
            {
                continue;
            }

            if (state.Agents.TryGetValue(partner, out var agent) && DramaRoles.IsOtherMan(agent.Role))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IntimacyWasInEarlierEncounter(Fact fact, int currentEncounter)
    {
        if (!fact.Args.TryGetValue("scene", out var raw))
        {
            return false;
        }

        var scene = raw switch
        {
            decimal number => (int)number,
            int number => number,
            _ => 0,
        };
        return scene > 0 && scene < currentEncounter;
    }

    private static string? FactArg(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) ? value as string : null;

    /// <summary>
    /// D-339 (2026-12-13): the sightline the watcher's hiding place gives him, from the newest `vantage` fact the hiding
    /// beat wrote. Null when no beat recorded one, which leaves the POV contract as it was.
    /// </summary>
    private static string? WatcherVantageFor(DramaState state, string? agentId)
    {
        if (string.IsNullOrWhiteSpace(agentId))
        {
            return null;
        }

        string? detail = null;
        var best = int.MinValue;
        foreach (var fact in state.Facts)
        {
            if (!fact.Truth || !string.Equals(fact.FactTypeId, "vantage", StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("agent", out var agent) || agent is not string named
                || !string.Equals(named, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("detail", out var value) || value is not string text
                || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (fact.StepIndex >= best)
            {
                best = fact.StepIndex;
                detail = text;
            }
        }

        return detail;
    }
    /// <summary>
    /// D-419: the concealed watcher position(s) a committed plan carried — an appended <see cref="PositionKind.WatcherPov"/>
    /// for an act, or the watcher's own <see cref="PositionKind.Scene"/> concealed beat with the watch covert action.
    /// A display witness or an open watcher is not this hidden view. Null when the plan has none.
    /// </summary>
    internal static IReadOnlyList<string>? WatcherAgentIdsFromPlan(string? planJson, int? stepIndex = null)
    {
        if (string.IsNullOrWhiteSpace(planJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(planJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("positions", out var positions)
                || positions.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var ids = new List<string>();
            foreach (var position in positions.EnumerateArray())
            {
                if (position.ValueKind != JsonValueKind.Object
                    || !position.TryGetProperty("agentId", out var agent)
                    || agent.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(agent.GetString()))
                {
                    continue;
                }

                var id = agent.GetString()!;
                var watcher = position.TryGetProperty("kind", out var kind)
                    && kind.ValueKind == JsonValueKind.String
                    && string.Equals(kind.GetString(), nameof(PositionKind.WatcherPov), StringComparison.Ordinal);
                if (!watcher
                    && position.TryGetProperty("contract", out var contract)
                    && contract.ValueKind == JsonValueKind.Object
                    && contract.TryGetProperty("covertActionIds", out var covert)
                    && covert.ValueKind == JsonValueKind.Array)
                {
                    foreach (var action in covert.EnumerateArray())
                    {
                        if (action.ValueKind == JsonValueKind.String
                            && string.Equals(
                                action.GetString(),
                                ContractBuilder.WatcherPovCovertId,
                                StringComparison.Ordinal))
                        {
                            watcher = true;
                            break;
                        }
                    }
                }

                if (watcher && !ids.Contains(id, StringComparer.Ordinal))
                {
                    ids.Add(id);
                }
            }

            return ids.Count > 0 ? ids : null;
        }
        catch (JsonException exception)
        {
            throw JournalJsonError(stepIndex, "PlanJson", exception);
        }
    }

    private static bool PlanWatchesAsPov(string planJson, string husbandId, int? stepIndex, out string? storyletId)
    {
        storyletId = null;
        try
        {
            using var document = JsonDocument.Parse(planJson);
            var root = document.RootElement;
            if (root.TryGetProperty("storyletId", out var storylet) && storylet.ValueKind == JsonValueKind.String)
            {
                storyletId = storylet.GetString();
            }

            if (!root.TryGetProperty("positions", out var positions) || positions.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var position in positions.EnumerateArray())
            {
                if (position.TryGetProperty("agentId", out var agent)
                    && agent.ValueKind == JsonValueKind.String
                    && string.Equals(agent.GetString(), husbandId, StringComparison.Ordinal)
                    && position.TryGetProperty("kind", out var kind)
                    && kind.ValueKind == JsonValueKind.String
                    && string.Equals(kind.GetString(), nameof(PositionKind.WatcherPov), StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
        catch (JsonException exception)
        {
            throw JournalJsonError(stepIndex, "PlanJson", exception);
        }
    }

    private static string? ActInProgressWhat(string factsJson, int? stepIndex)
    {
        try
        {
            using var document = JsonDocument.Parse(factsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var fact in document.RootElement.EnumerateArray())
            {
                if (fact.TryGetProperty("factTypeId", out var type)
                    && type.ValueKind == JsonValueKind.String
                    && string.Equals(type.GetString(), "act-in-progress", StringComparison.Ordinal)
                    && fact.TryGetProperty("args", out var args)
                    && args.ValueKind == JsonValueKind.Object
                    && args.TryGetProperty("what", out var what)
                    && what.ValueKind == JsonValueKind.String)
                {
                    return what.GetString();
                }
            }

            return null;
        }
        catch (JsonException exception)
        {
            throw JournalJsonError(stepIndex, "FactsJson", exception);
        }
    }

    private static DramaConfigurationException JournalJsonError(int? stepIndex, string column, JsonException exception)
        => new(
            "DRAMA-JRN-001",
            $"Step {(stepIndex.HasValue ? stepIndex.Value.ToString() : "unknown")} has unreadable {column} "
            + $"({exception.Message}) (DRAMA-JRN-001).");

    /// <summary>
    /// D-142 spec v2 Ã‚Â§4/Ã‚Â§5: the selector's scene context with the scene KIND's act budget attached, so a budget-spent beat
    /// can promote the matching finish. The kind is derived from the COMMITTED facts and the place the pair are already in
    /// (selection has not resolved a place yet, and the budget belongs to the scene in progress, not to a beat that may
    /// relocate them). The acts landed is the number of <c>intimacy-step</c> facts stamped with the open scene Ã¢â‚¬â€ a fact
    /// count, never a counter.
    /// </summary>
    internal static SceneSelectionContext? SceneBudget(
        SceneSelectionContext? scene,
        DramaState state,
        DramaStepCatalog catalog,
        IReadOnlyList<DramaStepRecord> committedSteps)
        => DramaStepPlanner.SceneBudget(scene, state, catalog.Setup, catalog.ActSituations);

    /// <summary>Read-only budget projection for explicitly legacy historical journals.</summary>
    internal static SceneSelectionContext? LegacySceneBudget(
        SceneSelectionContext? scene,
        DramaState state,
        DramaStepCatalog catalog,
        IReadOnlyList<DramaStepRecord> committedSteps)
    {
        if (scene is not { IsOpen: true } || scene.Encounter.Number <= 0)
        {
            return scene;
        }

        var wife = WifeAgentId(state);
        if (wife is null || !state.Agents.TryGetValue(wife, out var wifeRuntime))
        {
            return scene;
        }

        // D-527 Phase 2: v2 resolves the current place from the latest frame for the durable encounter. A missing frame
        // is corrupt state, not permission to fall back to the opening location. The scene-number path and its
        // opening-location behavior remain only for v1 journals that have no durable encounter id.
        EncounterFrame? frame;
        string sceneLocation;
        if (scene.EncounterId is { } encounterId)
        {
            frame = EncounterFrame.LatestFor(state.Facts, encounterId)
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Open encounter '{encounterId.Value}' has no '{EncounterFrame.FactType}' frame.");
            sceneLocation = frame.CurrentLocationId;
        }
        else
        {
            frame = EncounterFrame.LatestFor(state.Facts, scene.Encounter.Number);
            var openLocation = OpenSceneLocation(state.Facts, wife, scene.Encounter.Number);
            if (openLocation is not null)
            {
                sceneLocation = openLocation;
            }
            else if (frame is not null && !string.IsNullOrWhiteSpace(frame.CurrentLocationId))
            {
                sceneLocation = frame.CurrentLocationId;
            }
            else if (!scene.Encounter.IsOpen)
            {
                if (wifeRuntime.LocationId is null)
                {
                    return scene;
                }

                sceneLocation = wifeRuntime.LocationId;
            }
            else
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Open legacy scene {scene.Encounter.Number} has neither a '{SceneBoundary.OpenFactType}' "
                    + $"location nor an '{EncounterFrame.FactType}' location.");
            }
        }

        var presence = AgentPresence.ForState(state, sceneLocation);
        var situation = ActSituationDerivation.Resolve(
            catalog.ActSituations,
            LegacySceneSituationFacts(state, catalog, sceneLocation, presence));

        // THE FINISH FOLLOWS THE ACT (2026-11-29) / D-527 Phase 4: read the open act across the open encounter's
        // active other men (from ActiveEncounterRegistry / EncounterPolicyContext for v2, or cast-ordered open scene
        // participants for legacy v1) rather than assuming a single first other man.
        var activeOtherMen = ActiveEncounterOtherMen(state, catalog.Setup, scene, frame);
        OpenAct? openAct = null;
        string? openActMan = null;
        foreach (var manId in activeOtherMen)
        {
            if (ActContinuity.Open(state.Facts, wife, manId) is { } candidateOpenAct)
            {
                openAct = candidateOpenAct;
                openActMan = manId;
                break;
            }
        }

        var openActCode = openAct?.Code;
        // D-476: the open act's tone is carried beside its code, so continuing the act continues the register instead
        // of letting the D-458 tiebreak flip hungry to hesitant. Null when the open act is a base act (no act-register).
        string? openActRegister = null;
        var registerFloor = scene.EncounterId?.OpenedAtStep;
        if (openActMan is not null)
        {
            openActRegister = ActRegisters.LatestKind(state.Facts, wife, openActMan, registerFloor);
        }
        else if (activeOtherMen.Count > 0)
        {
            openActRegister = ActRegisters.LatestKind(state.Facts, wife, activeOtherMen[0], registerFloor);
        }

        // THE KIND'S BUDGET COUNTS THE KIND'S ACTS (2026-12-10, session 6b17084d step 8). The scene can change kind
        // mid-scene (the husband arrives and an `open` scene becomes `facade`). Counting every intimacy-step in the
        // scene spent the facade's 2-act budget with two acts that landed under `open` (`act.gaze` 1a, `act.bare-skin`
        // 2a), so a finish was "pending" that the facade had never earned. Count only the acts whose own committed step
        // carried the current kind; a step whose kind was not recorded keeps the old behaviour.
        var kindByStep = new Dictionary<int, string>();
        foreach (var step in committedSteps)
        {
            if (step.PlanJson is not null && ReadPlanSituationKind(step.PlanJson, step.StepIndex) is { } stepKind)
            {
                kindByStep[step.StepIndex] = stepKind;
            }
        }

        var actsLanded = scene.EncounterId is { } budgetEncounterId
            ? EncounterBudgetAccountant.ActsLanded(state.Facts, budgetEncounterId)
            : ActsLandedInKind(state, scene.Encounter.Number, situation.Kind.ToString(), kindByStep);

        // D-379/D-379B (2026-12-14): the open encounter's budget and finish permission are the FROZEN FRAME's — the
        // per-kind packet's selected cell, resolved once when the encounter opened and persisted as the sibling
        // `encounter-frame` fact. The opportunity window never overrides the situation (the D-227 correction; its
        // `OpportunityActBudget(...)` primary path is deleted, not wrapped in a new fallback). The LIVE kind stays the
        // legality/contract/accounting reading (design §2B.3); only the budget and the finish permission are frozen.
        if (frame is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"No '{EncounterFrame.FactType}' fact names the open scene {scene.Encounter.Number}. An open "
                + "encounter must carry the frame its opening beat resolved (D-379 design §2B.5); no budget default is "
                + "substituted.");
        }

        return scene with
        {
            ActKind = situation.Kind.ToString().ToLowerInvariant(),
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            ActsLanded = actsLanded,
            OpenActCode = openActCode,
            OpenActRegister = openActRegister,
            // D-379 S2: the frame itself rides with the context, so the selector's private-route reservation and the
            // completed-route exclusion read the frame's own policy fields — the one route source, never a re-derivation.
            Frame = frame,
            // D-379 S3: the start-rung preference is the frame's frozen StartRungMode. A world beat reads the same frame
            // and the same preference; it never re-resolves the packet.
            StartRung = frame.StartRungMode,
            // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator): the budget is spent and the man has not finished in
            // this scene, so the NEXT beat is the one that must end it. Read from committed facts (the budget, the acts and
            // the finish), never from a counter: as soon as his finish lands the flag clears by itself.
            // D-374 (2026-12-14, session 4f7e9d76): the authored top rung is also an ending condition. At 8g there is no
            // next act, so the finish is promoted even when the act budget still has units left; otherwise the ladder
            // dead-ended and the open encounter fell through to a world beat.
            // D-379B: the finish permission is the selected cell's own; the situation row's is not consulted once the
            // frame exists (design §2B.2).
            // D-462 (2026-12-18): the act ladder's top-rung ending condition is removed; the finish is promoted when the
            // encounter's act budget is spent (and the frame permits the finish). The act/finish gates decide the rest.
            FinishPending = frame.FinishAllowed
                && frame.ActBudget > 0
                && EncounterBudgetAccountant.IsExhausted(frame.ActBudget, actsLanded)
                && (scene.EncounterId is { } finishEncounterId && frame.FinishPolicy is not null
                    ? HasUnfinishedEncounterMan(state, frame, catalog.Setup)
                    : !HasHisFinish(state.Facts, wife, scene.Encounter.Number)),
        };
    }

    private static bool HasUnfinishedEncounterMan(DramaState state, EncounterFrame frame, ScenarioSetup setup)
    {
        var members = EncounterPolicyContext.ParticipantsFor(frame, state.Facts, state,
            setup.MaxOtherMen ?? throw new DramaConfigurationException("DRAMA-CFG-002", "ScenarioSetup.maxOtherMen is required."));
        return frame.FinishPolicy == EncounterFinishPolicy.SingleFinishEnds
            ? members.FinishedOtherManIds.Count == 0 : members.ActiveOtherManIds.Count > 0;
    }

    /// <summary>
    /// D-368: the place the open scene happened in, read from its <c>scene-open</c> fact's <c>loc</c>. D-366 fixed the
    /// scene identity for a world beat whose bindings name only the husband; this fixes the matching input for the
    /// encounter's budget. Null when the journal predates scene-open locations or records no such scene, so the caller
    /// uses the pair's current place explicitly.
    /// </summary>
    internal static string? OpenSceneLocation(IReadOnlyList<Fact> facts, string? wifeId, int sceneNumber)
    {
        if (wifeId is null || sceneNumber <= 0)
        {
            return null;
        }

        for (var index = facts.Count - 1; index >= 0; index--)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var a)
                || !string.Equals(a as string, wifeId, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("scene", out var scene)
                || scene is not decimal sceneValue
                || (int)sceneValue != sceneNumber
                || !fact.Args.TryGetValue("loc", out var loc)
                || loc is not string location
                || string.IsNullOrWhiteSpace(location))
            {
                continue;
            }

            return location;
        }

        return null;
    }

    /// <summary>
    /// THE SCENE CONTRACT IS THE POSITIONS' SHARED BEAT, NOT THEIR INTERIORITY (2026-12-08, session ad34b608 step 14): the
    /// scene contract was the first position's contract verbatim, so the return beat's "Her private thought names what
    /// just happened..." reached the scene writer, was written into the shared prose, and the verifier rejected it as
    /// privateInPublic three attempts in a row. A clause about her PRIVATE THOUGHT belongs to the position's private
    /// render; the scene drops it and states the leak rule instead.
    /// </summary>
    internal static BeatContract SceneContractFor(BeatContract positionContract, WordRange sceneBand)
        => ContractBuilder.SceneContractFor(positionContract, sceneBand);

    /// <summary>
    /// D-231 (2026-12-08, operator: the continuation change is "to only target the sex acts in an encounter, so a sexual
    /// encounter flowed and had proper continuity and buildup"): true for the ladder acts, the finish and the finish
    /// resolve. Everything else - the world, the social, the display, the flirt - keeps the establishing opening, where a
    /// cold open is the right shape.
    /// </summary>
    private static bool IsEncounterAct(DramaStepCatalog catalog, StepPlan plan)
    {
        var entry = catalog.Storylets.FirstOrDefault(storylet =>
            string.Equals(storylet.Id, plan.StoryletId, StringComparison.Ordinal));
        if (entry is null)
        {
            return false;
        }

        return entry.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            || entry.Payload.Tags.Contains("finish", StringComparer.Ordinal)
            || entry.Id.StartsWith("finishresolve.", StringComparison.Ordinal);
    }

    /// <summary>
    /// D-303 (2026-12-11): the place of the previous committed page, from its journaled plan. The opening predicate compares
    /// it to this beat's place. Null when there is no previous row or the row carries no plan (first beat, replay, an old
    /// journal) - the caller then leaves the open scene as the only truth.
    /// </summary>
    private static string? PreviousCommittedSceneLocation(IReadOnlyList<DramaStepRecord> committedSteps)
    {
        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            var step = committedSteps[i];
            if (step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission)
            {
                continue;
            }

            if (step.PlanJson is not { Length: > 0 } json)
            {
                return null;
            }

            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(json);
                return document.RootElement.TryGetProperty("sceneLocationId", out var location)
                    ? location.GetString()
                    : null;
            }
            catch (JsonException exception)
            {
                throw JournalJsonError(step.StepIndex, "PlanJson", exception);
            }
        }

        return null;
    }

    /// <summary>True when a TERMINAL finish fact stamped with <paramref name="sceneNumber"/> names the MAN as the one
    /// who came (<c>{a: other, b: wife}</c>; hers writes <c>{a: wife}</c>). A prose orgasm recorded in-act is not
    /// terminal (ruling A) and does not count here.</summary>
    private static bool HasHisFinish(IReadOnlyList<Fact> facts, string wifeId, int sceneNumber)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
                || FinishTerminal.IsInAct(fact))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("scene", out var value) || value is not decimal number || (int)number != sceneNumber)
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var who) && who is string agent && string.Equals(agent, wifeId, StringComparison.Ordinal))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// The affair's ambient place-ranking state for this step (2026-11-21): the cast's husband and wife, the world's
    /// window (the pair's <c>dyad.opportunity</c>, read through the never-throwing brief reader) and the environment's
    /// traffic. One read per step, so selection, the refusal re-resolution and the contract score every place the same.
    /// </summary>
    private static AffairContext AffairAmbientFor(DramaStepCatalog catalog, DramaState state, StateCelView view)
    {
        OpportunityBand? window = null;
        string? wife = null;
        var others = new List<AgentRuntime>(2);
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                wife = agent.AgentId;
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                others.Add(agent);
            }
        }

        // MULTIPLE OTHER MEN (2026-11-23): the ambient window is one reading; the pool's first suitor (pool order, then
        // ordinal id) supplies it deterministically instead of the last-iterated "other".
        others.Sort((left, right) =>
        {
            var byPool = DramaRoles.PoolOrder(left.Role).CompareTo(DramaRoles.PoolOrder(right.Role));
            return byPool != 0 ? byPool : string.CompareOrdinal(left.AgentId, right.AgentId);
        });
        var other = others.Count == 0 ? null : others[0].AgentId;

        if (wife is not null && other is not null)
        {
            var reading = SceneBriefBuilder.ReadDyadReading(state.Dyads, wife, other, "opportunity");
            if (reading is not null)
            {
                window = FrameBands.Opportunity(reading.Value);
            }
        }

        var environment = SceneBriefBuilder.SelectEnvironment(catalog.Setup, view);
        if (!FrameBands.TryParseTraffic(environment.Traffic, out var traffic))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ScenarioSetup' environment '{environment.Id}' field 'traffic': '{environment.Traffic}' is not "
                + "a known traffic band.");
        }

        // D-240: the environment's discretion scales the encounter risk (a critical house makes an unexplained presence
        // worse). A malformed value is a named configuration failure, never a silent 1.0.
        if (!FrameBands.TryParseDiscretion(environment.Discretion, out var discretion))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ScenarioSetup' environment '{environment.Id}' field 'discretion': '{environment.Discretion}' is "
                + "not a known discretion level.");
        }

        // D-379 S2b (2026-12-15): the husband's visibility is D-317's concealment read, computed once here from the
        // committed facts and carried into the ambient context, so the route scoring and the occupancy block share one
        // visible-occupancy truth.
        return AffairPlacement.Ambient(
            new List<AgentRuntime>(state.Agents.Values),
            window,
            traffic,
            discretion,
            ConcealmentState.InForce(state),
            catalog.Engine.RequirePlacement());
    }

    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN A.5/E.4): assembles the frame and computes the brief. Everything the brief reads is passed
    /// in Ã¢â‚¬â€ the authored place, the resolved environment, the authored pacing budget, the admitted storylets, the visible
    /// presence and the committed beats of this scene Ã¢â‚¬â€ so the builder stays a pure function and the plan journals the
    /// answer. Nothing here reads the clock: the environment's <c>when</c> predicates may (scheduling is not pacing), but no
    /// field of the brief is a time.
    /// </summary>
    internal static SceneBrief BuildSceneBrief(
        DramaStepCatalog catalog,
        DramaState state,
        StateCelView view,
        string sceneLocation,
        IReadOnlyDictionary<string, string> bindings,
        StoryletEntry storylet,
        IReadOnlyList<string> eligibleStoryletIds,
        IReadOnlyList<AgentPresence> presence,
        DramaGranularity granularity,
        int rung,
        int stepIndex,
        int headStepIndex,
        bool maritalRoomRisk = false,
        string? themeCondition = null,
        ActSituation? situation = null,
        int clockMinute = 0,
        SceneSelectionContext? encounter = null,
        EncounterFrame? pendingFrame = null)
    {
        var place = catalog.Setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, sceneLocation, StringComparison.Ordinal));
        if (place is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step {stepIndex} records scene location '{sceneLocation}', which the scenario setup does not declare; the "
                + "scene frame cannot read a place it does not have.");
        }

        var environment = SceneBriefBuilder.SelectEnvironment(catalog.Setup, view);

        // The admitted set: the eligible FINISH storylets (the willingness model's own output) plus the picked storylet
        // when the beat itself is a finish. Nothing is re-evaluated.
        var admitted = new List<StoryletEntry>();
        var wanted = new HashSet<string>(eligibleStoryletIds, StringComparer.Ordinal);
        if (wanted.Count == 0 && storylet.Id.StartsWith("finish.", StringComparison.Ordinal))
        {
            wanted.Add(storylet.Id);
        }

        foreach (var candidate in catalog.Storylets)
        {
            if (!wanted.Contains(candidate.Id)
                || !candidate.Id.StartsWith("finish.", StringComparison.Ordinal))
            {
                continue;
            }

            admitted.Add(candidate);
        }

        var principals = EncounterPrincipalsForBrief(state, headStepIndex, catalog.Setup.Cast, catalog.Setup.MaxOtherMen, bindings);
        var pair = SceneBoundary.PairState(
            state.Facts,
            principals.Count > 0 ? principals[0] : string.Empty,
            principals.Count > 1 ? principals[1] : string.Empty,
            headStepIndex);

        // The belief header may only name the agents the scene's PRESENT section renders, so it is built from exactly the
        // visible present list minus the pair (SCENE-FRAMING A.4/D.8).
        var principalSet = new HashSet<string>(principals, StringComparer.Ordinal);
        var others = PresentAgents(presence, state, $"step {stepIndex}", visibleOnly: true)
            .Where(person => !principalSet.Contains(person.AgentId))
            .Select(person => person.DisplayName)
            .ToList();

        // The cover in force: a dyad cover the pair share. S1b's beat writes `kind: 'table'`; S3's cover-change family is
        // where a cover becomes a state dimension, and this read is what will carry it.
        var concealment = ConcealmentState.InForce(state);
        string? coverKind = null;
        var concealed = false;
        if (principals.Count > 1
            && concealment.SharesGroupWith(principals[0], principals[1]))
        {
            concealed = true;
            coverKind = concealment.CoverOf(principals[0]);
        }

        // S3 (SCENE-FRAMING DESIGN E.2): the pair's three frame dimensions, read from committed state. Each is NULL when
        // the dimension is absent (a legacy session, a fixture), and the brief then falls back to the authored place and
        // environment readings exactly as S2 did. The read never throws.
        decimal? opportunityReading = null;
        decimal? concealmentReading = null;
        decimal? noiseReading = null;
        if (principals.Count > 1)
        {
            opportunityReading = SceneBriefBuilder.ReadDyadReading(state.Dyads, principals[0], principals[1], "opportunity");
            concealmentReading = SceneBriefBuilder.ReadDyadReading(state.Dyads, principals[0], principals[1], "concealment");
            noiseReading = SceneBriefBuilder.ReadDyadReading(state.Dyads, principals[0], principals[1], "noise");
        }

        // D-368: the encounter frame is open-scene data. When a scene is open in committed state the caller must supply
        // the resolved open encounter context (never silently falling back to the interrupting beat's place derivation);
        // closed/pre-scene beats carry no open encounter context and keep the per-beat derivation.
        var openEncounter = encounter is { IsOpen: true } ? encounter : null;
        if (pair.IsOpen != (openEncounter is not null))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                pair.IsOpen
                    ? $"Step {stepIndex}: scene {pair.SceneNumber} is open in committed state, so BuildSceneBrief "
                      + "requires an open SceneSelectionContext with its resolved encounter frame."
                    : $"Step {stepIndex}: BuildSceneBrief received an open encounter context while no scene is open "
                      + "in committed state.");
        }

        // CIRCUMSTANCE (2026-12-03, operator: "it is not just the room on its own, it is the circumstance"): the pair
        // alone at their place — the party over, everyone in bed — is Hidden concealment, so the place's undress limit
        // lifts. The selector's window arm reads the same state through alone(wife, other).
        var pairAlone = principals.Count >= 2
            && ActSituationDerivation.PairAlone(state, principals[0], principals[1]);

        // D-385 Slice 2: the same live exposure reading the gate uses; the brief consumes its environment, traffic,
        // walk-in, cover and pair-concealment instead of resolving those a second time.
        var exposureInnerCircle = new HashSet<string>(principals, StringComparer.Ordinal);
        ActSituation? encounterSituation = null;
        ActSituation? briefSituation;
        int briefActBeats;
        int? encounterActBudget;
        decimal? framePrivacyFloor = null;
        if (openEncounter is not null)
        {
            var liveKind = openEncounter.ActKind switch
            {
                "brief" => ActSituationKind.Brief,
                "private" => ActSituationKind.Private,
                "facade" => ActSituationKind.Facade,
                "open" => ActSituationKind.Open,
                _ => throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step {stepIndex}: selector act kind '{openEncounter.ActKind}' is not a scene kind."),
            };

            var encounterFrame = openEncounter.Frame
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Open encounter at step {stepIndex} has no policy frame for exposure projection.");
            // D-549: the frozen frame owns the encounter's budget and finish; the live kind owns act legality,
            // contracts and the plan's scene kind. The two readings are kept separate (design §2B.3), but the
            // plan's situation row must carry the frame's budget/finish so the brief cannot disagree with the frame.
            encounterSituation = new ActSituation(
                liveKind,
                encounterFrame.ActBudget,
                encounterFrame.FinishAllowed,
                checked((int)encounterFrame.PrivacyFloor));
            var maxOtherMen = catalog.Setup.MaxOtherMen
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "ScenarioSetup.maxOtherMen is required to project the open encounter exposure audience.");
            exposureInnerCircle.UnionWith(EncounterPolicyContext.ParticipantsFor(
                encounterFrame,
                state.Facts,
                state,
                maxOtherMen).InnerCircleAgentIds);

            briefSituation = encounterSituation;
            briefActBeats = openEncounter.ActsLanded;
            encounterActBudget = encounterFrame.ActBudget;
            framePrivacyFloor = encounterFrame.PrivacyFloor;
        }
        else if (pendingFrame is not null)
        {
            // D-549: the opening beat has no open scene yet, so the frame is still the plan's pending frame. Its
            // budget/finish are policy values; the kind is the live derivation (which already reads the pending
            // frame's Public+Covered axes). The brief must carry both, not the legacy Open row.
            if (situation is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Step {stepIndex}: the opening beat has a pending encounter frame but no live scene situation.");
            }

            encounterSituation = new ActSituation(
                situation.Kind,
                pendingFrame.ActBudget,
                pendingFrame.FinishAllowed,
                checked((int)pendingFrame.PrivacyFloor));
            briefSituation = encounterSituation;
            briefActBeats = pair.ActBeatsInScene;
            encounterActBudget = pendingFrame.ActBudget;
            framePrivacyFloor = pendingFrame.PrivacyFloor;
        }
        else
        {
            briefSituation = situation;
            briefActBeats = pair.ActBeatsInScene;
            encounterActBudget = null;
        }

        var exposureContext = principals.Count >= 2
            ? ExposureContextReader.Read(
                view,
                catalog.Setup,
                place,
                sceneLocation,
                principals[0],
                principals[1],
                exposureInnerCircle,
                openFrame: pair.IsOpen,
                framePrivacyFloor: framePrivacyFloor)
            : null;

        var activeCoverFrame = encounter?.Frame is not null ? encounter.Frame : pendingFrame;
        var pinnedCoverZoneId = activeCoverFrame is not null
            && string.Equals(activeCoverFrame.CurrentLocationId, sceneLocation, StringComparison.Ordinal)
                ? activeCoverFrame.CoverZoneId
                : null;

        var frame = new SceneFrame(
            catalog.Setup,
            place,
            environment,
            catalog.RequirePacingBudget(granularity),
            admitted,
            principals,
            others,
            pair.IsOpen,
            pair.SceneNumber,
            pair.BeatsInScene,
            rung,
            coverKind,
            concealed,
            opportunityReading,
            concealmentReading,
            noiseReading,
            // The committed facts the brief reads its recorded window/cover moves from, and the step this scene opened
            // at so a mover from an earlier encounter is never printed as this one's.
            state.Facts,
            pair.OpenedAtStepIndex,
            MaritalRoomRisk: maritalRoomRisk,
            ThemeCondition: themeCondition,
            Situation: briefSituation,
            // D-157: no scene open + this beat writes an opening rung (not 1a/1b) or is a finish = the beat OPENS.
            OpensScene: !pair.IsOpen
                && DramaStepPlanner.MayOpenEncounter(storylet.Payload, state.Facts, bindings),
            // D-158: the plan's own clock, so the brief can say how long ago the last encounter ended.
            ClockMinute: clockMinute,
            PairAlone: pairAlone,
            // D-239: the picked beat, so the brief can read the act family the room's facade sightline is judged for.
            Selected: storylet,
            ActBeatsInScene: briefActBeats,
            EncounterActBudget: encounterActBudget,
            EncounterSituation: encounterSituation,
            ExposureContext: exposureContext,
            MaxCoverDiscoverRisk: catalog.Engine.ExposureRisk?.HardCeilings?.RequireMaxCoverDiscoverRisk(),
            PinnedCoverZoneId: pinnedCoverZoneId);

        // D-368: one resolved encounter frame for selector + brief. The world beat's place still drives its prose and
        // frame; it may not re-derive the open encounter's budget/kind. A prologue/montage passes null and keeps the
        // pre-D-368 per-beat derivation.
        return SceneBriefBuilder.Build(frame);
    }

    /// <summary>
    /// Session `020dc906-5aa8-4be5-a722-7e280fb41821` steps 12-13 (2026-12-14). A world beat binds only `husband`, so
    /// deriving the scene's pair from the selected storylet's bindings made <see cref="SceneBoundary.PairState"/> receive
    /// "" and "world-beat-agent": it returned `IsOpen=false`, scene 0, beat 1. The plan reset the open encounter to a
    /// closed scene, so the budget/finish path disappeared and the world beat took the pair's beat. The selected
    /// storylet's bindings supply the scene's CAST, not its identity. The pair is the session's wife and the other man
    /// who owns the currently open scene (the same deterministic pool order the rest of the engine uses), falling back
    /// to the first other man when no scene is open.
    /// </summary>
    internal static IReadOnlyList<string> EncounterPrincipalsForBrief(
        DramaState state,
        int headStepIndex,
        IReadOnlyList<CastMember>? cast = null,
        int? maxOtherMen = null,
        IReadOnlyDictionary<string, string>? bindings = null)
    {
        var wife = WifeAgentId(state);
        if (wife is null)
        {
            return [];
        }

        var others = cast is not null
            ? RoleBinder.CastOrderedAgents(cast, state.Agents.Values)
                .Where(agent => DramaRoles.IsOtherMan(agent.Role))
                .ToList()
            : state.Agents.Values
                .Where(agent => DramaRoles.IsOtherMan(agent.Role))
                .OrderBy(agent => DramaRoles.PoolOrder(agent.Role))
                .ThenBy(agent => agent.AgentId, StringComparer.Ordinal)
                .ToList();
        if (others.Count == 0)
        {
            return [wife];
        }

        // D-527 Phase 4: when a v2 encounter is open in ActiveEncounterRegistry, return the wife plus all active and
        // finished participating other men in deterministic cast/ordinal order.
        if (TryResolveOpenV2Encounter(state, headStepIndex, maxOtherMen) is { } activeEncounter
            && string.Equals(activeEncounter.Participants.WifeId, wife, StringComparison.Ordinal))
        {
            var memberIds = new HashSet<string>(activeEncounter.Participants.ActiveOtherManIds, StringComparer.Ordinal);
            foreach (var finishedId in activeEncounter.Participants.FinishedOtherManIds)
            {
                memberIds.Add(finishedId);
            }

            var orderedMembers = new List<string>(memberIds.Count + 1) { wife };
            foreach (var other in others)
            {
                if (memberIds.Contains(other.AgentId))
                {
                    orderedMembers.Add(other.AgentId);
                }
            }

            if (orderedMembers.Count > 1)
            {
                return orderedMembers;
            }
        }

        var openMen = new List<string>();
        foreach (var other in others)
        {
            var pair = SceneBoundary.PairState(state.Facts, wife, other.AgentId, headStepIndex);
            if (pair.IsOpen)
            {
                openMen.Add(other.AgentId);
            }
        }

        if (openMen.Count > 0)
        {
            return [wife, .. openMen];
        }

        // Pre-scene beat: honor the beat's own bound other men first (in deterministic pool-slot order), so a beat
        // bound to `other = sam` resolves [wife, sam] even when another cast man is co-located with the wife.
        var boundOtherMen = new List<string>();
        var seenBound = new HashSet<string>(StringComparer.Ordinal);
        foreach (var binding in DramaRoles.OtherBindings(bindings))
        {
            var boundId = binding.Value;
            if (!string.IsNullOrWhiteSpace(boundId)
                && state.Agents.TryGetValue(boundId, out var boundAgent)
                && DramaRoles.IsOtherMan(boundAgent.Role)
                && seenBound.Add(boundId))
            {
                boundOtherMen.Add(boundId);
            }
        }

        if (boundOtherMen.Count > 0)
        {
            return [wife, .. boundOtherMen];
        }

        // Pre-scene beat binding no other man (e.g. solo/husband/world beat): pick the first co-located cast other man
        // if one is with the wife, otherwise the first cast man.
        var wifeLocation = state.Agents[wife].LocationId;
        foreach (var other in others)
        {
            if (!string.IsNullOrWhiteSpace(other.LocationId)
                && string.Equals(other.LocationId, wifeLocation, StringComparison.Ordinal))
            {
                return [wife, other.AgentId];
            }
        }

        return [wife, others[0].AgentId];
    }

    private static ActiveEncounter? TryResolveOpenV2Encounter(
        DramaState state,
        int headStepIndex,
        int? maxOtherMen)
    {
        var capacity = maxOtherMen;
        if (capacity is null)
        {
            return null;
        }

        var lifecycleFacts = new List<Fact>();
        foreach (var fact in state.Facts)
        {
            if (fact.StepIndex <= headStepIndex
                && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawId)
                && rawId is string)
            {
                lifecycleFacts.Add(fact);
            }
        }

        if (lifecycleFacts.Count == 0)
        {
            return null;
        }

        var husbandRoles = new SortedDictionary<string, EncounterHusbandRole>(StringComparer.Ordinal);
        foreach (var fact in lifecycleFacts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawId)
                || rawId is not string idText
                || string.IsNullOrWhiteSpace(idText))
            {
                continue;
            }

            var id = EncounterId.Parse(idText);
            var frame = EncounterFrame.LatestFor(lifecycleFacts, id);
            if (frame?.Axes is not { } axes)
            {
                return null;
            }

            husbandRoles[id.Value] = axes.HusbandRole;
        }

        if (husbandRoles.Count == 0)
        {
            return null;
        }

        var open = ActiveEncounterRegistry.Build(lifecycleFacts, state.Agents, headStepIndex, capacity.Value, husbandRoles);
        return open.Count > 0 ? open[0] : null;
    }

    private static IReadOnlyList<string> ActiveEncounterOtherMen(
        DramaState state,
        ScenarioSetup setup,
        SceneSelectionContext scene,
        EncounterFrame? frame)
    {
        if (scene.EncounterId is { } encounterId && frame is not null && frame.Axes is not null)
        {
            var maxOtherMen = setup.MaxOtherMen ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "ScenarioSetup.maxOtherMen is required.");
            var activeEncounters = ActiveEncounterRegistry.ValidateCommittedState(
                state.Facts,
                state.Agents,
                state.StepIndex,
                maxOtherMen,
                encounterId);
            var matched = activeEncounters.FirstOrDefault(item => item.EncounterId == encounterId);
            if (matched is not null)
            {
                return OrderAgentIdsByCast(setup.Cast, state.Agents.Values, matched.Participants.ActiveOtherManIds);
            }
        }

        if (scene.EncounterId is { } openId && frame is not null && setup.MaxOtherMen is { } capacity)
        {
            var members = EncounterPolicyContext.ParticipantsFor(frame, state.Facts, state, capacity);
            return OrderAgentIdsByCast(setup.Cast, state.Agents.Values, members.ActiveOtherManIds);
        }

        if (!string.IsNullOrWhiteSpace(scene.OtherAgentId))
        {
            return [scene.OtherAgentId];
        }

        var wife = WifeAgentId(state);
        if (wife is null)
        {
            return [];
        }

        var result = new List<string>();
        foreach (var agent in RoleBinder.CastOrderedAgents(setup.Cast, state.Agents.Values))
        {
            if (DramaRoles.IsOtherMan(agent.Role)
                && SceneBoundary.LegacyPairState(state.Facts, wife, agent.AgentId, state.StepIndex).IsOpen)
            {
                result.Add(agent.AgentId);
            }
        }

        return result;
    }

    private static IReadOnlyList<string> OrderAgentIdsByCast(
        IReadOnlyList<CastMember> cast,
        IEnumerable<AgentRuntime> stateAgents,
        IReadOnlySet<string> ids)
    {
        var ordered = new List<string>(ids.Count);
        foreach (var agent in RoleBinder.CastOrderedAgents(cast, stateAgents))
        {
            if (ids.Contains(agent.AgentId))
            {
                ordered.Add(agent.AgentId);
            }
        }

        return ordered;
    }

    /// <summary>
    /// D-157 (2026-12-01): does this beat start an encounter? True for a finish beat and for any beat whose effects write
    /// an <c>intimacy-step</c> Ã¢â‚¬â€ the same test the selector's ladder gate uses, so the brief and the gate cannot disagree
    /// about what counts as an escalation beat.
    /// </summary>

    /// <summary>
    /// D-142 (spec v2 Ã‚Â§2): the four readings the scene-kind derivation sees, all of them from committed state or the
    /// authored place. Nothing here is a roll or a clock:
    /// <list type="bullet">
    /// <item><c>cover</c> Ã¢â‚¬â€ the pair share a cover in force (the same reading the brief's concealment band uses);</item>
    /// <item><c>slipped-away</c> Ã¢â‚¬â€ the recorded departure the return has not superseded. The content's own predicate is
    /// D-291: superseded by EITHER <c>returned-composed</c> OR the return aftermath (<c>aftermath {a: wife, kind:
    /// 'return'}</c>): the physical return ends the brief even when the composure beat never plays (session a3290526);</item>
    /// <item><c>privacy</c> Ã¢â‚¬â€ the authored place's privacy, the number <c>location(agent).privacy</c> reads;</item>
    /// <item>who is present Ã¢â‚¬â€ the visible scene cast: nobody but the pair makes a private place PRIVATE, and her husband
    /// among them makes it a facade.</item>
    /// </list>
    /// </summary>
    private static ActSituationFacts SceneSituationFacts(
        DramaState state,
        DramaStepCatalog catalog,
        string sceneLocation,
        IReadOnlyList<AgentPresence> presence,
        EncounterFrame? frame)
        => DramaStepPlanner.SceneSituationFacts(state, catalog.Setup, sceneLocation, presence, frame);

    private static ActSituationFacts LegacySceneSituationFacts(
        DramaState state,
        DramaStepCatalog catalog,
        string sceneLocation,
        IReadOnlyList<AgentPresence> presence)
    {
        var wife = WifeAgentId(state);
        var other = (string?)null;
        var husband = (string?)null;
        foreach (var agent in state.Agents.Values)
        {
            if (DramaRoles.IsOtherMan(agent.Role) && other is null)
            {
                other = agent.AgentId;
            }
            else if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                husband = agent.AgentId;
            }
        }

        var concealment = ConcealmentState.InForce(state);
        var coverInForce = wife is not null && other is not null
            && concealment.SharesGroupWith(wife, other)
            && !string.Equals(concealment.CoverOf(wife), "none", StringComparison.Ordinal);

        // D-523: a facade-scoped room cover (the cover D-521 writes when a facade act opens) is NOT the pair's Brief
        // cover. It conceals them and the facade-only beats read it, but it must not reclassify the open encounter as a
        // Brief scene on the next beat (session 449e3573: the un-scoped cover turned the facade into Brief and let the
        // act budget reset into a penetrative act on step 7 there). The scene-kind derivation ignores this scope; the
        // ordinary pair-cover beats write no scope and keep their Brief meaning.
        if (coverInForce && FacadeCover.IsFacadeScopedCover(state.Facts, wife!, other!))
        {
            coverInForce = false;
        }

        // D-291: the return (aftermath {kind: 'return'}) ends the slip as surely as the composure does. The rule lives on
        // ActSituationDerivation so it is unit-tested; before this, a composure beat that never played left every later
        // scene deriving `brief` (session a3290526: hot tub and bunkie stayed brief after the step-13 return).
        var slippedAway = ActSituationDerivation.SlipIsLive(state.Facts, wife);

        var place = catalog.Setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, sceneLocation, StringComparison.Ordinal));
        if (place is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step records scene location '{sceneLocation}', which the scenario setup does not declare; the scene kind "
                + "cannot be derived from a place the scenario does not have.");
        }

        // D-316/D-317 (operator 2026-12-11): the readings come from the VISIBLE cast â€” a concealed husband is at the
        // place but is not an audience, so he must not turn the pair's private scene into a facade. The derivation's own
        // table stays the single rule; ActSituationDerivation.Facts is where the visibility is applied and tested.
        return ActSituationDerivation.Facts(
            wife,
            other,
            husband,
            presence,
            concealment,
            place.Privacy,
            coverInForce,
            slippedAway,
            publicCovered: false);
    }

    /// <summary>The wife's agent id, or a fail-fast: the wife is the derivation's subject and it has no fallback.</summary>
    private static string? WifeAgentId(DramaState state)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    /// <summary>
    /// FINISH-RETURN / D-527 Phase 4: collects ALL terminal HIS <c>finish</c> facts from the newest finished encounter
    /// (matched by durable <c>encounter</c> id, else positive <c>scene</c> number, else the single newest finish),
    /// attaching each finisher's <see cref="AgentRuntime.DisplayName"/>, landing, act, and per-finisher residue.
    /// </summary>
    internal static FinishMemory? FinishMemoryFor(DramaState state, string? wifeId)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (wifeId is null)
        {
            return null;
        }

        Fact? latestFinish = null;
        foreach (var fact in state.Facts)
        {
            if (!TryTerminalHisFinish(fact, state, wifeId, out _))
            {
                continue;
            }

            if (latestFinish is null || fact.StepIndex >= latestFinish.StepIndex)
            {
                latestFinish = fact;
            }
        }

        if (latestFinish is null)
        {
            return null;
        }

        string? targetEncounterId = null;
        if (latestFinish.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEnc)
            && rawEnc is string encText
            && !string.IsNullOrWhiteSpace(encText))
        {
            targetEncounterId = encText;
        }

        int? targetSceneNumber = null;
        if (latestFinish.Args.TryGetValue("scene", out var rawScene)
            && rawScene is decimal sceneDec
            && sceneDec > 0m)
        {
            targetSceneNumber = checked((int)sceneDec);
        }

        var encounterFinishes = new List<(Fact Finish, AgentRuntime Finisher)>();
        foreach (var fact in state.Facts)
        {
            if (!TryTerminalHisFinish(fact, state, wifeId, out var finisher))
            {
                continue;
            }

            bool sameEncounter;
            if (targetEncounterId is not null)
            {
                sameEncounter = fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var factEnc)
                    && factEnc is string factEncText
                    && string.Equals(factEncText, targetEncounterId, StringComparison.Ordinal);
            }
            else if (targetSceneNumber is not null)
            {
                sameEncounter = fact.Args.TryGetValue("scene", out var factScene)
                    && factScene is decimal factSceneDec
                    && checked((int)factSceneDec) == targetSceneNumber.Value;
            }
            else
            {
                sameEncounter = ReferenceEquals(fact, latestFinish);
            }

            if (sameEncounter)
            {
                encounterFinishes.Add((fact, finisher));
            }
        }

        if (encounterFinishes.Count == 0)
        {
            return null;
        }

        var memories = new List<FinishMemory>(encounterFinishes.Count);
        foreach (var (finish, finisher) in encounterFinishes)
        {
            string? how = null;
            foreach (var fact in state.Facts)
            {
                if (!fact.Truth
                    || fact.StepIndex < finish.StepIndex
                    || !string.Equals(fact.FactTypeId, "finish-resolved", StringComparison.Ordinal)
                    || !NamesPair(fact, wifeId, finisher.AgentId))
                {
                    continue;
                }

                if (targetEncounterId is not null
                    && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var resEnc)
                    && resEnc is string resEncText
                    && !string.IsNullOrWhiteSpace(resEncText)
                    && !string.Equals(resEncText, targetEncounterId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (targetEncounterId is null
                    && targetSceneNumber is not null
                    && fact.Args.TryGetValue("scene", out var resScene)
                    && resScene is decimal resSceneDec
                    && resSceneDec > 0m
                    && checked((int)resSceneDec) != targetSceneNumber.Value)
                {
                    continue;
                }

                if (!fact.Args.TryGetValue("how", out var howValue)
                    || howValue is not string resolvedHow
                    || string.IsNullOrWhiteSpace(resolvedHow))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"finish-resolved fact '{fact.FactId}' is missing required text argument 'how'");
                }

                how = resolvedHow;
            }

            if (!finish.Args.TryGetValue("place", out var placeValue)
                || placeValue is not string place
                || string.IsNullOrWhiteSpace(place))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"finish fact '{finish.FactId}' is missing required text argument 'place'");
            }

            if (!finish.Args.TryGetValue("act", out var actValue)
                || actValue is not string act
                || string.IsNullOrWhiteSpace(act))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"finish fact '{finish.FactId}' is missing required text argument 'act'");
            }

            memories.Add(new FinishMemory(
                place,
                act,
                finish.ClockMinute,
                how,
                FinisherName: finisher.DisplayName));
        }

        if (memories.Count == 1)
        {
            return memories[0];
        }

        return memories[0] with { AdditionalFinishes = memories.Skip(1).ToList() };
    }

    private static bool TryTerminalHisFinish(
        Fact fact,
        DramaState state,
        string wifeId,
        out AgentRuntime finisher)
    {
        finisher = null!;
        if (!fact.Truth
            || !string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
            || FinishTerminal.IsInAct(fact))
        {
            return false;
        }

        if (!fact.Args.TryGetValue("a", out var aValue) || aValue is not string finisherId
            || !fact.Args.TryGetValue("b", out var bValue) || bValue is not string partnerId)
        {
            return false;
        }

        if (!string.Equals(partnerId, wifeId, StringComparison.Ordinal))
        {
            return false;
        }

        if (!state.Agents.TryGetValue(finisherId, out var agent) || !DramaRoles.IsOtherMan(agent.Role))
        {
            return false;
        }

        finisher = agent;
        return true;
    }

    private static string? RecentFinishClause(int currentMinute, FinishMemory memory)
    {
        if (memory.AdditionalFinishes is { Count: > 0 } additional)
        {
            var finishes = new List<FinishMemory>(additional.Count + 1) { memory };
            finishes.AddRange(additional);
            var latestClock = memory.ClockMinute;
            foreach (var item in additional)
            {
                if (item.ClockMinute > latestClock)
                {
                    latestClock = item.ClockMinute;
                }
            }

            var elapsed = currentMinute - latestClock;
            if (elapsed < 0)
            {
                elapsed = 0;
            }

            var descriptions = finishes.Select(item =>
                $"{item.FinisherName} finished {item.Place} ({ContractBuilder.ResolvedDetail(item.ResolvedHow)})");
            return $"The finishes are recent and still on her: {elapsed} minutes ago — {string.Join("; ", descriptions)}. "
                + "Keep each man's landing and residue distinct; never merge two men into one body. The ordinary "
                + "conversation is the contrast: her private thought names each act, place, residue and the lie, and "
                + "the surface never breaks.";
        }

        var minutes = Math.Max(0, currentMinute - memory.ClockMinute);
        var subject = "he";
        if (!string.IsNullOrWhiteSpace(memory.FinisherName))
        {
            subject = memory.FinisherName;
        }

        return $"The finish is recent and still on her: {minutes} minutes ago {subject} finished {memory.Place}, and "
            + $"{ContractBuilder.ResolvedDetail(memory.ResolvedHow)}. The ordinary conversation is the contrast: "
            + "her private thought names the act, the place, the residue and the lie, and the surface never breaks.";
    }

    private static bool NamesPair(Fact fact, string a, string b)
    {
        var first = fact.Args.TryGetValue("a", out var av) ? av as string : null;
        var second = fact.Args.TryGetValue("b", out var bv) ? bv as string : null;
        return (string.Equals(first, a, StringComparison.Ordinal) && string.Equals(second, b, StringComparison.Ordinal))
            || (string.Equals(first, b, StringComparison.Ordinal) && string.Equals(second, a, StringComparison.Ordinal));
    }

    private static string? HusbandAgentId(DramaState state)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    /// <summary>
    /// D-130 / D-527 Phase 4: is anyone outside the beat's bound encounter principals (and active encounter
    /// participants) co-located with the scene? A scene-transforming condition that demands a witness is only true when
    /// an outsider (such as a non-participating husband or guest) is present at the destination.
    /// </summary>
    internal static bool WitnessInScene(
        DramaState state,
        string location,
        IReadOnlyDictionary<string, string> bindings,
        SceneSelectionContext? sceneContext,
        ScenarioSetup setup)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(setup);

        var excluded = new HashSet<string>(StringComparer.Ordinal);
        if (bindings.TryGetValue(DramaRoles.Wife, out var boundWife) && !string.IsNullOrWhiteSpace(boundWife))
        {
            excluded.Add(boundWife);
        }
        else if (WifeAgentId(state) is { Length: > 0 } stateWife)
        {
            excluded.Add(stateWife);
        }

        foreach (var pair in DramaRoles.OtherBindings(bindings))
        {
            if (!string.IsNullOrWhiteSpace(pair.Value))
            {
                excluded.Add(pair.Value);
            }
        }

        if (sceneContext is { IsOpen: true, Frame: { EncounterId: not null } openFrame }
            && setup.MaxOtherMen is { } maxOtherMen)
        {
            var members = EncounterPolicyContext.ParticipantsFor(openFrame, state.Facts, state, maxOtherMen);
            excluded.Add(members.WifeId);
            foreach (var manId in members.ActiveOtherManIds)
            {
                excluded.Add(manId);
            }

            foreach (var manId in members.FinishedOtherManIds)
            {
                excluded.Add(manId);
            }

            foreach (var thirdId in members.ThirdParticipantIds)
            {
                excluded.Add(thirdId);
            }

            if (openFrame.Axes?.HusbandRole == EncounterHusbandRole.Participant
                && !string.IsNullOrWhiteSpace(members.HusbandId))
            {
                excluded.Add(members.HusbandId);
            }
        }

        foreach (var agent in state.Agents.Values)
        {
            if (!string.Equals(agent.LocationId, location, StringComparison.Ordinal))
            {
                continue;
            }

            if (excluded.Contains(agent.AgentId))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static int CommittedActChainSceneNumber(
        DramaState state,
        IReadOnlyDictionary<string, string> bindings,
        int stepIndex)
    {
        var wifeId = WifeAgentId(state);
        if (wifeId is null)
        {
            return 0;
        }

        var boundOther = BoundOtherAgentId(bindings);
        if (boundOther is not null)
        {
            return SceneBoundary.PairState(state.Facts, wifeId, boundOther, stepIndex).SceneNumber;
        }

        var latestSceneNumber = 0;
        foreach (var agent in state.Agents.Values)
        {
            if (!DramaRoles.IsOtherMan(agent.Role))
            {
                continue;
            }

            var pair = SceneBoundary.PairState(state.Facts, wifeId, agent.AgentId, stepIndex);
            if (pair.IsOpen)
            {
                return pair.SceneNumber;
            }

            if (pair.SceneNumber > latestSceneNumber)
            {
                latestSceneNumber = pair.SceneNumber;
            }
        }

        return latestSceneNumber;
    }

    private static string? BoundOtherAgentId(IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        foreach (var role in bindings.Keys
                     .Where(DramaRoles.IsOtherMan)
                     .OrderBy(role => role, StringComparer.Ordinal))
        {
            if (!string.IsNullOrWhiteSpace(bindings[role]))
            {
                return bindings[role];
            }
        }

        return null;
    }

    internal static List<AgentRuntime> CastOrderedAgents(
        IReadOnlyList<CastMember> cast,
        IEnumerable<AgentRuntime> stateAgents)
        => RoleBinder.CastOrderedAgents(cast, stateAgents);

    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending the move catalog selects for this beat, or null when the beat
    /// is not the ending renderer. One read per step, shared by the contract and the fact.
    /// </summary>
    private async Task<FinishChoice?> FinishChoiceForAsync(
        DramaStepCatalog catalog,
        StoryletEntry storylet,
        DramaState state,
        ICelState celState,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyDictionary<string, string> bindings,
        StepAttempt journal,
        string sessionId,
        string sceneLocation,
        bool? firstTimeWithThisMan,
        bool? firstTimeCheating,
        bool finishInAct,
        CancellationToken cancellationToken)
    {
        // D-465: the finish is the wife's scene. The chooser reads the WIFE's heat (her RungContext at the recorded scene)
        // and chooses one key from the permitted, heat-filtered menu; the old D-219 tier-weighted draw is not the chooser
        // and there is no fallback to it. A finish-in-act ACT carries its own code; a finish renderer continues the open
        // act. The same FinishChoice feeds the contract and the finish fact.
        var isFinishRenderer = storylet.Payload.Tags.Contains("finish-renderer", StringComparer.Ordinal);
        if (!isFinishRenderer && !finishInAct)
        {
            return null;
        }

        var wife = bindings.TryGetValue(DramaRoles.Wife, out var boundWife) ? boundWife : null;
        var initiatorRole = storylet.Payload.Initiator?.Role;
        var other = initiatorRole is not null
            && DramaRoles.IsOtherMan(initiatorRole)
            && bindings.TryGetValue(initiatorRole, out var boundFinisher)
                ? boundFinisher
                : DramaRoles.OtherBinding(bindings)?.Value;
        if (wife is null || other is null)
        {
            return null;
        }

        var openCode = isFinishRenderer
            ? ActContinuity.Open(state.Facts, wife, other)?.Code
            : ActRungs.CodeOf(storylet.Payload);
        var ownerMoves = FinishMoveSelector.ForOwner(storylet.Id, catalog.FinishMoves);
        var request = FinishMoveSelector.ForState(agents, wife, other, openCode, ownerMoves);
        if (request is null)
        {
            return null;
        }

        var scenePrivacy = ScenePrivacyOf(catalog.Setup.Locations, sceneLocation)
            ?? throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                $"The finish scene '{sceneLocation}' has no authored privacy; the wife-heat gate has no default.");
        var wifeHeat = FinishSelectionPolicy.WifeHeat(celState, wife, other, scenePrivacy);
        var finishSettings = catalog.Engine.Finish
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish is required to evaluate the intense-finish menu; there is no code threshold.");
        var allowed = FinishSelectionPolicy.PermittedMoves(request, wifeHeat, finishSettings);
        if (allowed.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-002",
                $"The finish step '{storylet.Id}' has no permitted move after the act-family and wife-heat gates "
                + $"(act '{openCode ?? "(none)"}', wife heat {wifeHeat:0.####}). The finish beat cannot be planned.");
        }

        if (_finishChooser is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                "No finish-move chooser is configured. The finish beat has no tier-draw fallback; register "
                + "IFinishMoveChooser (the production registration is DramaFinishMoveChooser).");
        }

        var options = allowed.Select(move => new FinishMoveOption(
            move.Key,
            move.Description,
            move.Acts,
            move.Requires,
            move.Tier,
            move.Submission,
            move.Facial,
            move.Intense)).ToList();
        var choiceRequest = new FinishMoveChoiceRequest(
            sessionId,
            journal.StepId,
            storylet.Id,
            openCode,
            request.ActFamily,
            finishInAct,
            wifeHeat,
            request.HerArousal,
            request.HerThrill,
            request.HerSelfRegard,
            request.HerAssertiveness,
            request.HisAssertiveness,
            request.HisEjaculationIntensity,
            request.DominanceOverride,
            request.HerLimits.Select(limit => limit.Hard ? limit.Tag + " (hard)" : limit.Tag + " (soft)").ToList(),
            firstTimeWithThisMan,
            firstTimeCheating,
            FirstTimeNoteFor(firstTimeWithThisMan, firstTimeCheating),
            options,
            $"The wife is the scene's initiator. The open act is {request.ActFamily} ({openCode ?? "(none)"}); the finish "
            + "is staged on that act's release. The allowed menu already reflects her limits, the act-family progression and "
            + "her heat; choose exactly one key from it.");
        var result = await _finishChooser.ChooseAsync(choiceRequest, cancellationToken);
        journal.Calls.Add(result.Call);
        if (result.MoveKey is null || result.Error is { Length: > 0 })
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                $"The finish-move chooser returned no usable move for '{storylet.Id}' at step '{journal.StepId}': "
                + (result.Error ?? "no move key"));
        }

        return FinishSelectionPolicy.ChoiceFor(request, allowed, result.MoveKey, finishSettings);
    }

    internal static string? FirstTimeNoteFor(bool? firstTimeWithThisMan, bool? firstTimeCheating)
    {
        var parts = new List<string>();
        if (firstTimeWithThisMan is { } withMan)
        {
            parts.Add(withMan ? ContractBuilder.WifeFirstTimeWithThisManClause : ContractBuilder.WifeRepeatWithThisManClause);
        }

        if (firstTimeCheating is { } cheating)
        {
            parts.Add(cheating ? ContractBuilder.WifeFirstCheatingClause : ContractBuilder.WifeRepeatCheatingClause);
        }

        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    /// <summary>
    /// D-505: the staging position the previous committed page ended in (its plan's <c>stagingPosition</c>). Null when
    /// there is no previous plan or it records no staging; the caller then keeps the ordinary move-into-staging clause.
    /// </summary>
    internal static string? PreviousStagingPosition(IReadOnlyList<DramaStepRecord> committedSteps)
    {
        ArgumentNullException.ThrowIfNull(committedSteps);
        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            var previous = committedSteps[i];
            if (previous.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission)
            {
                continue;
            }

            if (previous.PlanJson is not { Length: > 0 } planJson)
            {
                return null;
            }

            var position = ReadPlanString(planJson, "stagingPosition");
            return string.IsNullOrWhiteSpace(position) ? null : position;
        }

        return null;
    }

    /// <summary>
    /// D-413: the open act's staging phrase, for a finish that stays inside her. Read from the act's committed plan at the
    /// step the act-in-progress record names. A plan written since D-413 carries <c>stagingPosition</c>; an older plan
    /// (a live retry or a pinned session) is read from the position's own <c>Staged:</c> clause. Null when there is no
    /// open act, no plan at its start, or no position on that plan — the finish then keeps its ordinary contract.
    /// </summary>
    internal static string? OpenActStagingHint(
        IReadOnlyList<DramaStepRecord> committedSteps,
        OpenAct? openAct)
    {
        ArgumentNullException.ThrowIfNull(committedSteps);

        if (openAct is null)
        {
            return null;
        }

        var opened = committedSteps.FirstOrDefault(step =>
            step.StepIndex == openAct.StartedStep
            && !string.IsNullOrWhiteSpace(step.PlanJson));
        if (opened?.PlanJson is not { Length: > 0 } planJson)
        {
            return null;
        }

        var position = ReadPlanString(planJson, "stagingPosition");
        if (!string.IsNullOrWhiteSpace(position))
        {
            var rule = FrameBands.Positions.FirstOrDefault(candidate =>
                string.Equals(candidate.Key, position, StringComparison.Ordinal));
            if (rule is not null)
            {
                return rule.Hint;
            }
        }

        return StagedHintFromPlan(planJson);
    }

    private static string? StagedHintFromPlan(string planJson)
    {
        using var document = JsonDocument.Parse(planJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("positions", out var positions)
            || positions.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var position in positions.EnumerateArray())
        {
            if (position.ValueKind != JsonValueKind.Object
                || !position.TryGetProperty("contract", out var contract)
                || contract.ValueKind != JsonValueKind.Object
                || !contract.TryGetProperty("mustInclude", out var mustInclude)
                || mustInclude.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var clause in mustInclude.EnumerateArray())
            {
                if (clause.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var text = clause.GetString();
                if (text is not null && text.StartsWith("Staged: ", StringComparison.Ordinal))
                {
                    var hint = text["Staged: ".Length..].Trim().TrimEnd('.');
                    if (hint.Length > 0)
                    {
                        return hint;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the engine writes the <c>finish</c> fact for the ending beat as an engine
    /// effect, from the move the catalog selected Ã¢â‚¬â€ the place (and its facial/swallow variants), the act family, his control,
    /// her register, and whether she willed it or he took it. The identifier, channel, scene stamp and journal entry come
    /// from the same path as any other effect.
    /// <para>
    /// Her ending writes <c>a: wife</c> and does NOT close the encounter (only his does); his writes <c>a: other</c>.
    /// </para>
    /// </summary>
    /// <summary>
    /// 2026-12-02 (the b27823f8 read): the diagnostic record of an act beat that did NOT earn its rung.
    /// D-379 S4 (2026-12-15): <c>intimacy-attempt</c> is DIAGNOSTICS ONLY. It writes no state (no rung, no
    /// arousal, no betrayal), it does not open or close an act, and the selector's ladder gate no longer reads it
    /// as a recorded code: attempts do not move ladder history. A wrong-act render that misses the selected
    /// act's defining clause is Rejected before commit instead of reaching this path.
    /// </summary>
    private static IReadOnlyList<string> AttemptEffectsFor(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        bool rungEarned,
        int sceneNumber)
    {
        if (rungEarned || ActRungs.CodeOf(storylet.Payload) is not { } code)
        {
            return [];
        }

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wife)
            || !bindings.TryGetValue(DramaRoles.Other, out var other))
        {
            return [];
        }

        return
        [
            $"fact('intimacy-attempt', {{a: '{wife}', b: '{other}', code: '{code}', scene: {sceneNumber}}}, "
                + "channel: 'Private')",
        ];
    }

    private static IReadOnlyList<string> FinishEffectsFor(
        StoryletEntry storylet,
        FinishChoice? choice)
    {
        if (choice is null)
        {
            return [];
        }

        var isHer = storylet.Payload.Tags.Contains("finish-her", StringComparer.Ordinal);
        var args = new List<string>
        {
            isHer ? "a: wife" : "a: other",
            isHer ? "b: other" : "b: wife",
            $"place: {Literal(choice.Move.Key)}",
            $"act: {Literal(choice.ActFamily)}",
            $"willingness: {Literal(choice.Willingness)}",
            $"control: {Literal(choice.Control)}",
            $"receptivity: {Literal(choice.Receptivity)}",
            "volume: agent(other).sex.ejaculationIntensity",
            "scene: world.scene.number",
        };
        if (choice.Facial is { Length: > 0 } facial)
        {
            args.Add($"face: {Literal(facial)}");
        }

        if (choice.Swallow)
        {
            args.Add("swallow: 'yes'");
        }

        return [$"fact('finish', {{{string.Join(", ", args)}}}, channel: 'Public')"];
    }

    /// <summary>A CEL single-quoted string literal, with the one escape CEL strings use.</summary>
    private static string Literal(string value) => "'" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal) + "'";

    /// <summary>
    /// THE ACT CHAIN (2026-11-29, operator request): which of the four stages failed on this beat.
    /// <list type="number">
    /// <item><b>select</b> Ã¢â‚¬â€ no act candidate was even drawable (eligible AND weighted): the blockers name why;</item>
    /// <item><b>draw</b> Ã¢â‚¬â€ acts were drawable but the weighted draw picked a non-act beat;</item>
    /// <item><b>verify</b> Ã¢â‚¬â€ an act was selected and the prose did not earn its rung;</item>
    /// <item><b>record</b> Ã¢â‚¬â€ reserved for a rung earned but no scene opened (a defect in the boundary, never observed).</item>
    /// </list>
    /// The blockers are the first `failed` reason of each ineligible act candidate, most common first, so
    /// <c>theme:reserved:Ã¢â‚¬Â¦</c>, <c>thread:Ã¢â‚¬Â¦</c>, <c>preconditions</c> and <c>finish:not-the-open-act</c> read directly.
    /// </summary>
    private static ActChainDiagnostic ActChainOf(
        DramaStepCatalog catalog,
        EligibilityReport? report,
        StoryletEntry storylet,
        SceneBrief brief,
        bool rungEarned,
        IReadOnlyList<VerificationRecord> attempts,
        int stepIndex,
        bool proseVerified,
        IReadOnlyList<string> ownClauses)
    {
        var candidates = 0;
        var eligible = 0;
        var drawable = 0;
        var blockers = new SortedDictionary<string, int>(StringComparer.Ordinal);
        if (report is not null)
        {
            foreach (var candidate in report.Candidates)
            {
                if (!catalog.TryStorylet(candidate.StoryletId, out var entry)
                    || !entry.Payload.Tags.Contains("ladder", StringComparer.Ordinal))
                {
                    continue;
                }

                candidates++;
                if (candidate.Eligible)
                {
                    eligible++;
                    if (candidate.Salience > 0m)
                    {
                        drawable++;
                    }

                    continue;
                }

                var reason = candidate.Failed.Count > 0 ? candidate.Failed[0] : "unknown";
                blockers[reason] = blockers.TryGetValue(reason, out var count) ? count + 1 : 1;
            }
        }

        var selectedIsAct = storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal);
        var isFinish = storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal);
        var withheld = rungEarned ? null : WithheldReason(attempts);

        var stage = ActChainDiagnostic.NoFailure;
        if (candidates > 0 && drawable == 0)
        {
            stage = ActChainDiagnostic.SelectStage;
        }
        else if (candidates > 0 && !selectedIsAct && !isFinish)
        {
            stage = ActChainDiagnostic.DrawStage;
        }
        else if (selectedIsAct && !rungEarned)
        {
            stage = ActChainDiagnostic.VerifyStage;
        }

        // Investigation (2026-12-09): the exact RungEarned input, journaled with the event. A withheld rung whose last
        // attempt is scene-only (the rule's exempt case) will now show whether the rule saw an empty attempt list, a
        // different last attempt, or a different own-clause list - the three ways the recorded contradiction can happen.
        var rungInput = "proseVerified=" + proseVerified
            + "; attempts=" + attempts.Count
            + (attempts.Count > 0
                ? "; lastPass=" + attempts[^1].Pass
                    + "; violations=" + string.Join(",", attempts[^1].Violations.Select(violation =>
                        violation.AgentId + "/" + violation.Class))
                : "; lastPass=none")
            + "; own=" + ownClauses.Count
            + (ownClauses.Count > 0
                ? ": " + string.Join(" | ", ownClauses.Take(3).Select(clause =>
                    clause.Length > 48 ? clause[..48] : clause))
                : string.Empty);

        return new ActChainDiagnostic(
            stepIndex,
            storylet.Id,
            brief.ActKind,
            brief.SceneNumber,
            candidates,
            eligible,
            drawable,
            blockers.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Take(4)
                .Select(pair => pair.Key + " x" + pair.Value)
                .ToList(),
            selectedIsAct,
            rungEarned,
            withheld,
            isFinish ? storylet.Id : null,
            stage,
            rungInput);
    }

    /// <summary>The named reason the rung was withheld, from the last verification attempt: class, position and the first
    /// 160 characters of the evidence. Null when no attempt was recorded (which itself withholds the rung).</summary>
    private static string? WithheldReason(IReadOnlyList<VerificationRecord> attempts)
    {
        if (attempts.Count == 0)
        {
            return "no verdict recorded";
        }

        foreach (var violation in attempts[^1].Violations)
        {
            var evidence = violation.Evidence.Length > 160 ? violation.Evidence[..160] : violation.Evidence;
            return violation.Class + " (" + violation.AgentId + "): " + evidence;
        }

        return "last attempt failed with no violation listed";
    }

    /// <summary>The committed belief updates as the rows the belief projection stores.</summary>
    private static IReadOnlyList<Belief> BeliefRows(IReadOnlyList<BeliefUpdate> updates)
    {
        var rows = new List<Belief>(updates.Count);
        foreach (var update in updates)
        {
            rows.Add(new Belief(
                update.HolderId,
                update.PropositionKey,
                update.BelievedValue,
                update.Confidence,
                update.Level,
                update.AboutAgentId,
                update.Pretence,
                update.SourceFactId,
                update.Evidence));
        }

        return rows;
    }

    /// <summary>The authored prose label of every declared place, by id: the verifier needs it to recognise a location
    /// the prose names, which is never the id itself ("living room" for <c>living-room</c>).</summary>
    private static IReadOnlyDictionary<string, string> LocationLabels(IReadOnlyList<LocationDefinition> locations)
    {
        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var location in locations)
        {
            labels[location.Id] = string.IsNullOrWhiteSpace(location.Label) ? location.Id : location.Label;
        }

        return labels;
    }

    /// <summary>
    /// The agents actually present at the scene location, with the role the render names. <paramref name="visibleOnly"/>
    /// is the SCENE's cast: the room as the room can see it, so an agent concealed from everyone outside their cover is
    /// not staged there and the shared scene cannot name the hidden watcher. A beat whose whole cast is under cover (the
    /// pair under the blanket is the beat) still needs its people on the page, so when nobody at all is visible the full
    /// present list is used: the scene must be able to stage the beat it was built for.
    /// <para>
    /// S4: <paramref name="stagedAgentIds"/> are the agents THIS beat stages (the plan's bound roles). A concealed agent
    /// who is one of them belongs in the scene's cast Ã¢â‚¬â€ the watcher's own beat is his, and the scene it renders must be
    /// able to show him watching. A concealed watcher who is NOT staged stays out, which is what keeps him out of the
    /// pair's unwatched scenes (and is the same rule the deterministic verifier already applies to a staged concealed
    /// agent).
    /// </para>
    /// </summary>
    private static IReadOnlyList<PresentAgent> PresentAgents(
        IReadOnlyList<AgentPresence> presence,
        DramaState state,
        string stepId,
        bool visibleOnly = false,
        IReadOnlyCollection<string>? stagedAgentIds = null)
    {
        var present = new List<PresentAgent>(presence.Count);
        var visible = new List<PresentAgent>(presence.Count);
        var staged = stagedAgentIds is null
            ? null
            : new HashSet<string>(stagedAgentIds, StringComparer.Ordinal);
        foreach (var agent in presence)
        {
            if (!agent.Present)
            {
                continue;
            }

            if (!state.Agents.TryGetValue(agent.AgentId, out var runtime))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Step '{stepId}' has present agent '{agent.AgentId}' with no runtime state; the render cannot name "
                    + "its role.");
            }

            var entry = new PresentAgent(agent.AgentId, agent.DisplayName, runtime.Role);
            present.Add(entry);
            if (!agent.Concealed || (staged is not null && staged.Contains(agent.AgentId)))
            {
                visible.Add(entry);
            }
        }

        if (!visibleOnly)
        {
            return present;
        }

        return visible.Count > 0 ? visible : present;
    }

    /// <summary>
    /// The most recent committed prose before this step, read from the already loaded committed rows' <c>RendersJson</c>
    /// (no extra query): the previous scene and its close, so the scene writer continues instead of opening cold. The
    /// first rendered step has none; a previous step with no payload, or an empty scene and no close, yields no block.
    /// </summary>
    /// <summary>
    /// D-174 (2026-12-04, operator: "how many should we include 5?"): the last 5 committed beats' prose BEFORE the
    /// previous scene (which SCENE MEMORY carries), oldest first. The finish/act is the payoff of this escalation; with
    /// only SCENE MEMORY the writer saw one scene of it. Null before there is anything to include.
    /// </summary>
    internal static string? BuildInteractionHistory(IReadOnlyList<DramaStepRecord> committedSteps, int stepIndex)
    {
        const int Count = 5;
        var previousScene = PreviousSceneStepIndex(committedSteps, stepIndex);
        var beats = new List<(int Step, string Text)>();
        for (var i = committedSteps.Count - 1; i >= 0 && beats.Count < Count; i--)
        {
            var step = committedSteps[i];
            if (step.StepIndex >= stepIndex
                || step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission
                || step.RendersJson is null)
            {
                continue;
            }

            // D-506 (2026-12-19): the history is strictly OLDER committed beats than the previous page. The old code
            // skipped only the newest row, so when that row carried no prose the row BuildSceneMemory actually used as
            // the previous page was repeated in INTERACTION HISTORY too. Skip every row at/after the previous page.
            if (previousScene >= 0 && step.StepIndex >= previousScene)
            {
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson, $"Committed step {step.StepIndex}");
            var text = string.IsNullOrWhiteSpace(prose.Summary)
                ? prose.Scene
                : $"{prose.Scene} {prose.Summary}";
            if (!string.IsNullOrWhiteSpace(text))
            {
                beats.Add((step.StepIndex, text.Trim()));
            }
        }

        beats.Reverse();
        return beats.Count > 0
            ? string.Join("\n\n", beats.Select(beat => $"[beat {beat.Step}] {beat.Text}"))
            : null;
    }

    internal static SceneMemory? BuildSceneMemory(IReadOnlyList<DramaStepRecord> committedSteps, int stepIndex)
    {
        if (stepIndex <= 1)
        {
            return null;
        }

        var previousScene = PreviousSceneStepIndex(committedSteps, stepIndex);
        if (previousScene < 0)
        {
            return null;
        }

        foreach (var step in committedSteps)
        {
            if (step.StepIndex != previousScene)
            {
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson!, $"Committed step {step.StepIndex}");
            // D-419: the previous step's concealed watcher(s), so a pair scene that follows one can anchor its
            // handoff on the pair's last shared action instead of the watcher's closing observation.
            return new SceneMemory(
                prose.Scene,
                prose.Summary,
                WatcherAgentIdsFromPlan(step.PlanJson, step.StepIndex));
        }

        return null;
    }

    /// <summary>
    /// D-506: the one definition of the "previous page" both the scene memory and the interaction history read, so the
    /// history can never contain the same committed beat as the previous page.
    /// </summary>
    private static int PreviousSceneStepIndex(IReadOnlyList<DramaStepRecord> committedSteps, int stepIndex)
    {
        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            var step = committedSteps[i];
            if (step.StepIndex >= stepIndex
                || step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission
                || step.RendersJson is null)
            {
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson, $"Committed step {step.StepIndex}");
            if (!string.IsNullOrWhiteSpace(prose.Scene) || !string.IsNullOrWhiteSpace(prose.Summary))
            {
                return step.StepIndex;
            }
        }

        return -1;
    }

    /// <summary>
    /// D-431 (session 8adaf99c steps 11-12, 2026-12-17): the previous committed beat's concealed watcher cover, per
    /// watcher. The watcher position prompt had no handoff of its own covert, so every beat after the first restarted
    /// "Through the gap"; pass the last cover so his hidden POV can continue across the finish and the resolve.
    /// </summary>
    private static IReadOnlyDictionary<string, string> BuildPreviousWatcherCovers(
        IReadOnlyList<DramaStepRecord> committedSteps,
        int stepIndex)
    {
        var covers = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            var step = committedSteps[i];
            if (step.StepIndex >= stepIndex
                || step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission
                || step.RendersJson is null)
            {
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson, $"Committed step {step.StepIndex}");
            foreach (var position in prose.Positions)
            {
                var covert = position.Covert.LastOrDefault(segment =>
                    string.Equals(segment.ActionId, ContractBuilder.WatcherPovCovertId, StringComparison.Ordinal));
                if (covert is not null && !string.IsNullOrWhiteSpace(covert.Text))
                {
                    covers[position.AgentId] = covert.Text;
                }
            }

            return covers;
        }

        return covers;
    }

    /// <summary>
    /// The present-but-isolated principals after a commit, or empty (ARCHITECTURE-V2 section 16.1 rule 7, proposed
    /// 2026-11-18). Two-phase on purpose: the threshold's worth of committed-beat history decides whether anyone is
    /// stranded at all, and only once a warning is due does the guard read the wider window so the report can say how long
    /// the strand really is. The current step's state is the newest beat; the snapshots are the committed beats before it
    /// (this step's snapshot is only written after the guard). Snapshots are the only journal row that records where every
    /// principal stood at each beat, which is what "consecutive" needs.
    /// <para>
    /// The diagnostic never changes the step's outcome. A journal whose snapshot cannot be read is a separate integrity
    /// failure (DRAMA-JRN-001), not an isolation decision.
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<IsolatedPrincipal>> FindIsolatedPrincipalsAsync(
        string sessionId,
        DramaState committed,
        DramaStepCatalog catalog,
        int stepIndex,
        CancellationToken cancellationToken)
    {
        var cast = catalog.Setup.Cast;
        var current = IsolationWatch.Capture(committed, cast);
        var isolatedNow = false;
        foreach (var member in cast)
        {
            if (member.Principal && IsolationWatch.IsIsolated(current, member.AgentId))
            {
                isolatedNow = true;
                break;
            }
        }

        if (!isolatedNow)
        {
            return [];
        }

        // The current step's snapshot does not exist yet; every committed beat before it does.
        if (stepIndex < 1)
        {
            return [];
        }

        var thresholdBeats = await LoadPresenceHistoryAsync(
            sessionId, cast, stepIndex - 1, IsolationWatch.DefaultThresholdBeats, cancellationToken);
        thresholdBeats.Add(current);
        if (IsolationWatch.Alerts(thresholdBeats, cast).Count == 0)
        {
            return [];
        }

        var windowBeats = await LoadPresenceHistoryAsync(
            sessionId, cast, stepIndex - 1, IsolationWatch.DefaultWindowBeats, cancellationToken);
        windowBeats.Add(current);
        return IsolationWatch.Alerts(windowBeats, cast);
    }

    /// <summary>
    /// Reads up to <paramref name="count"/> recent committed-beat snapshots and projects each to its principal presence.
    /// Oldest first, so the last entry is the beat immediately before the current step.
    /// </summary>
    private async Task<List<BeatPresence>> LoadPresenceHistoryAsync(
        string sessionId,
        IReadOnlyList<CastMember> cast,
        int maxStepIndex,
        int count,
        CancellationToken cancellationToken)
    {
        var snapshots = await _journal.LoadRecentSnapshotsAsync(sessionId, maxStepIndex, count, cancellationToken);
        var beats = new List<BeatPresence>(snapshots.Count);
        foreach (var snapshot in snapshots)
        {
            // Step 0 is the GENESIS state, not a played beat: the pre-story arrangement must not count toward "how many
            // consecutive beats" a principal has been stranded. The prologue (step 1) is the first beat.
            if (snapshot.StepIndex < 1)
            {
                continue;
            }

            var state = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
            if (state is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' has no state; the presence "
                    + "diagnostic cannot read where the cast stood (DRAMA-JRN-001).");
            }

            beats.Add(IsolationWatch.Capture(state, cast));
        }

        return beats;
    }

    private static IntensityRung RequireRung(DramaStepCatalog catalog, int rung)
    {
        foreach (var entry in catalog.IntensityRungs)
        {
            if (entry.Rung == rung)
            {
                return entry.Payload;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.IntensityRung}', EntryId='{rung}'.");
    }

    private static PositionPlan RequirePosition(IReadOnlyList<PositionPlan> positions, string agentId)
    {
        foreach (var position in positions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return position;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The step plan has no position for the view's agent '{agentId}'.");
    }

    /// <summary>
    /// The extraction inputs: one per rendered position, in render order. ARCHITECTURE-V2 12.1 lets a step render only
    /// the positions whose character is at the scene location, so a plan position that was skipped has no prose and is
    /// not extracted; a render that names no plan position is still a plan/render disagreement.
    /// <para>
    /// S1-2: the extractor sees reader-visible text only. An engine position's <c>&lt;public&gt;</c> is the shared scene
    /// (discarded here, carried once in <see cref="ExtractionRequest.SceneText"/>), so the position contributes its
    /// covert and private channels. An operator position's public text IS its own and remains reader-visible.
    /// </para>
    /// </summary>
    private static IReadOnlyList<ExtractionPosition> BuildExtractionPositions(
        IReadOnlyList<PositionPlan> positions,
        IReadOnlyList<RenderRecord> renders,
        DramaState state,
        string sceneText)
    {
        var plans = new SortedDictionary<string, PositionPlan>(StringComparer.Ordinal);
        foreach (var position in positions)
        {
            plans[position.AgentId] = position;
        }

        var result = new List<ExtractionPosition>(renders.Count);
        foreach (var render in renders)
        {
            if (!plans.TryGetValue(render.AgentId, out var position))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"The step has a render text for agent '{render.AgentId}', which is not a plan position; extraction "
                    + "needs the position's control.");
            }

            var displayName = state.Agents.TryGetValue(render.AgentId, out var agent) ? agent.DisplayName : render.AgentId;
            var ownPublic = position.Control == AgentControl.Operator || string.IsNullOrWhiteSpace(sceneText)
                ? render.Public
                : string.Empty;
            var covertPrivate = CovertPrivateText(render);
            var readerVisible = JoinVisible(ownPublic, covertPrivate);
            result.Add(new ExtractionPosition(
                render.AgentId,
                displayName,
                position.Control,
                readerVisible,
                ownPublic,
                covertPrivate));
        }

        return result;
    }

    /// <summary>The covert and private prose of one render, which is the material the reader saw from that position.</summary>
    private static string CovertPrivateText(RenderRecord render)
    {
        var parts = new List<string>(render.Covert.Count + 1);
        foreach (var segment in render.Covert)
        {
            if (!string.IsNullOrWhiteSpace(segment.Text))
            {
                parts.Add(segment.Text.Trim());
            }
        }

        if (!string.IsNullOrWhiteSpace(render.Private))
        {
            parts.Add(render.Private.Trim());
        }

        return string.Join("\n\n", parts);
    }

    private static string JoinVisible(params string[] parts)
    {
        var visible = new List<string>(parts.Length);
        foreach (var part in parts)
        {
            if (!string.IsNullOrWhiteSpace(part))
            {
                visible.Add(part.Trim());
            }
        }

        return string.Join("\n\n", visible);
    }

    /// <summary>
    /// Merges the close's accepted facts into the scene's, keeping the scene's order and adding only facts the scene did not
    /// already state (D-034/D-045). Identity is <c>fact type + args + agent</c>: the SAME claim stated in the scene and again
    /// in the close is one claim, and the evidence span is allowed to differ because the two documents are different
    /// paragraphs of one beat.
    /// </summary>
    private static IReadOnlyList<ExtractedFact> MergeExtractedFacts(
        IReadOnlyList<ExtractedFact> scene,
        IReadOnlyList<ExtractedFact> close)
    {
        if (close.Count == 0)
        {
            return scene;
        }

        var known = new HashSet<string>(scene.Count, StringComparer.Ordinal);
        foreach (var fact in scene)
        {
            known.Add(FactIdentity(fact));
        }

        var merged = new List<ExtractedFact>(scene.Count + close.Count);
        merged.AddRange(scene);
        foreach (var fact in close)
        {
            if (known.Add(FactIdentity(fact)))
            {
                merged.Add(fact);
            }
        }

        return merged;
    }

    private static string FactIdentity(ExtractedFact fact)
    {
        var key = new System.Text.StringBuilder(fact.FactTypeId).Append('|').Append(fact.AgentId);
        foreach (var pair in fact.Args)
        {
            key.Append('|').Append(pair.Key).Append('=').Append(
                Convert.ToString(pair.Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        return key.ToString();
    }

    private static IReadOnlyList<Fact> BuildCommittedFacts(
        IReadOnlyList<ExtractedFact> accepted,
        StepPlan plan,
        Func<string> nextFactId)
    {
        var facts = new List<Fact>();
        foreach (var fact in accepted)
        {
            if (fact.PlannedCheckId is not null)
            {
                // A confirmation of a planned outcome is verification evidence; the plan's own effects commit the facts.
                continue;
            }

            facts.Add(new Fact(
                nextFactId(),
                fact.FactTypeId,
                FactArgs.RequireAll(fact.Args, fact.FactTypeId, "extraction"),
                fact.Provenance,
                fact.Channel,
                true,
                plan.ClockEnd,
                plan.StepIndex,
                false,
                null,
                fact.EvidenceSpan));
        }

        return facts;
    }

    /// <summary>
    /// The journaled dimension delta: the drift pass's updates and the commit's effect updates compose into one merged
    /// update per path (the committer applies them in the same first-seen order, so replay reproduces the committed
    /// values exactly).
    /// </summary>
    internal static IReadOnlyList<DimensionUpdate> BuildDeltas(
        IReadOnlyList<DimensionUpdate> drift,
        IReadOnlyList<DimensionUpdate> effects)
    {
        var all = new List<DimensionUpdate>(drift.Count + effects.Count);
        all.AddRange(drift);
        all.AddRange(effects);

        var merged = DeltaPaths.Merge(all);

        // The journaled "after" must be the EXACT value the committer wrote to the state, not a re-derived one with a
        // different decimal scale. Merge accumulates deltas and rounds the sum, which can turn a value that was clamped
        // to an integer bound (100m) into 100.00m; the state hash serializes decimals with their scale, so replay then
        // recomputes a different hash even though the numeric value is equal. Effects are applied on top of the drift
        // state, so each effect update's After is the committed value; drift-only paths keep the drift value.
        var committed = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var update in drift)
        {
            committed[update.Path] = update.After;
        }

        foreach (var update in effects)
        {
            committed[update.Path] = update.After;
        }

        var result = new List<DimensionUpdate>(merged.Count);
        foreach (var update in merged)
        {
            result.Add(new DimensionUpdate(update.Path, update.Before, committed[update.Path]));
        }

        return result;
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): builds the committer's withheld set from the reconciliation.
    /// <list type="number">
    /// <item>Every unconfirmed planned check - always a <c>lands</c> branch, because a decided non-landing branch is
    /// confirmed by default - has already been journaled as a deviation by the reconciler
    /// (<c>unconfirmedWithheld</c>, or <c>extractionUnusable</c> when the answer was unreadable). Its check id joins the
    /// withheld set, so the branch's effects and its outcome-gated milestones are not applied: the step commits, the
    /// prose stands, and the planned state does not move.</item>
    /// <item>Every <c>Interpretive</c> prose claim the plan did not decide has also been accepted with a journaled
    /// deviation by the reconciler; its fact-type key joins the SAME set, so the committer withholds its effects exactly
    /// as it withholds an unconfirmed branch's (<see cref="WithheldOutcomeKeys"/>).</item>
    /// </list>
    /// One mechanism, one set, both kinds of withheld key. Shared by the first attempt and a retry so both commit the
    /// same way.
    /// </summary>
    private static ReconciliationResult WithholdUnconfirmedOutcomes(
        StepPlan plan,
        ReconciliationResult reconciliation,
        List<string> withheldOutcomes)
    {
        foreach (var checkId in reconciliation.UnconfirmedCheckIds)
        {
            // The validation is the one thing this method still needs the plan for: a reconciliation can only name a
            // check the plan carries, and a violation of that is a programming error rather than a step outcome.
            _ = RequireCheck(plan, checkId);
            if (!withheldOutcomes.Contains(checkId))
            {
                withheldOutcomes.Add(checkId);
            }
        }

        foreach (var fact in reconciliation.WithheldProseFacts)
        {
            var key = WithheldOutcomeKeys.Fact(fact.FactTypeId);
            if (!withheldOutcomes.Contains(key))
            {
                withheldOutcomes.Add(key);
            }
        }

        return reconciliation;
    }

    private static ResolvedCheck RequireCheck(StepPlan plan, string checkId)
    {
        foreach (var check in plan.Checks)
        {
            if (string.Equals(check.CheckId, checkId, StringComparison.Ordinal))
            {
                return check;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The reconciliation reported unconfirmed check '{checkId}', which the step plan does not contain.");
    }

    private static string BuildReconciliationMessage(int stepIndex, IReadOnlyList<VerificationViolation> violations)
    {
        var evidence = new List<string>(violations.Count);
        foreach (var violation in violations)
        {
            evidence.Add($"[{VerificationClasses.Name(violation.Class)}] {violation.AgentId}: {violation.Evidence}");
        }

        return $"Step {stepIndex} failed reconciliation with {violations.Count} step-blocking violation(s): "
            + string.Join(" | ", evidence);
    }

    private static SortedDictionary<string, AgentControl> ResolveControls(
        SortedDictionary<string, string> bindings,
        DramaState state,
        SessionSettings settings)
    {
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            if (!state.Agents.ContainsKey(pair.Value))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Role '{pair.Key}' is bound to agent '{pair.Value}', which is not in the cast.");
            }

            controls[pair.Value] = RequireSessionControl(settings, pair.Value);
        }

        return controls;
    }

    private static (string? WatcherId, AgentControl? WatcherControl, string? WatcherPovId, AgentControl? WatcherPovControl)
        ResolveWatcherPositions(IReadOnlyList<CastMember> cast, SessionSettings settings, string? watcherId, string? watcherPovId)
    {
        AgentControl? Resolve(string? id)
        {
            if (id is null)
            {
                return null;
            }

            if (!cast.Any(candidate => string.Equals(candidate.AgentId, id, StringComparison.Ordinal)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002", $"ScenarioSetup.cast has no watcher '{id}'.");
            }

            return RequireSessionControl(settings, id);
        }

        var watcherControl = Resolve(watcherId);
        var watcherPovControl = Resolve(watcherPovId);
        if (watcherPovId is not null && string.Equals(watcherPovId, watcherId, StringComparison.Ordinal))
        {
            watcherId = null;
            watcherControl = null;
        }

        // D-J: the operator-controlled hidden watcher has no covert POV.
        if (watcherPovControl == AgentControl.Operator)
        {
            watcherPovId = null;
            watcherPovControl = null;
        }

        return (watcherId, watcherControl, watcherPovId, watcherPovControl);
    }

    private static AgentControl RequireSessionControl(SessionSettings settings, string agentId)
    {
        if (settings.AgentControl is null || !settings.AgentControl.TryGetValue(agentId, out var control))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002", $"Session settings agentControl has no entry for agent '{agentId}'.");
        }

        return control switch
        {
            AgentControl.Engine or AgentControl.Operator => control,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002", $"Session settings agentControl for agent '{agentId}' is invalid: '{control}'."),
        };
    }

    /// <summary>
    /// The place a retried or replayed step records, or a named <c>DRAMA-CFG-002</c> diagnostic. The place is plan data
    /// (ARCHITECTURE-V2 section 16.1 rule 1); a plan journaled before the amendment has no value and the engine refuses
    /// to guess one from the current state, because guessing is exactly the render-time derivation the amendment
    /// removed.
    /// </summary>
    /// <summary>
    /// D-513: the one source of the target-response floors. Every path that resolves an advance verdict (selection
    /// eligibility, post-selection plan, retry) reads the same persisted <c>EngineSettings.advanceResponse</c> table.
    /// A missing block is a named configuration failure, never a code default.
    /// </summary>
    private static AdvanceResponseSettings RequireAdvanceResponsePolicy(EngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        return engine.AdvanceResponse ?? throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "Kind='EngineSettings', EntryId='engine' field 'advanceResponse': one authored verdict-floor row per "
            + "act band is required; there is no code default.");
    }

    private static string RequireSceneLocation(StepPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (string.IsNullOrWhiteSpace(plan.SceneLocationId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{plan.StepId}' (index {plan.StepIndex}) was journaled without a scene location. The plan records "
                + "the place its beat happens in (ARCHITECTURE-V2 section 16.1); a step recorded before that field "
                + "existed cannot be re-rendered or replayed, because the place must not be re-derived from live state.");
        }

        return plan.SceneLocationId;
    }

    private static string InitiatorDisplayName(
        StoryletEntry storylet,
        SortedDictionary<string, string> bindings,
        DramaState state)
    {
        var initiatorRole = storylet.Payload.Initiator.Role;
        if (initiatorRole is null)
        {
            return "World";
        }

        if (bindings.TryGetValue(initiatorRole, out var agentId) && state.Agents.TryGetValue(agentId, out var agent))
        {
            return agent.DisplayName;
        }

        return "World";
    }

    /// <summary>
    /// T-S2-41: every cast member's display name, so the compatibility projector writes the reader transcript's
    /// <c>ActorName</c> without re-reading the state snapshot.
    /// </summary>
    private static SortedDictionary<string, string> AgentDisplayNames(DramaState state)
    {
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in state.Agents)
        {
            names[pair.Key] = pair.Value.DisplayName;
        }

        return names;
    }

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the scenario's other men in pool order (<c>other</c>, <c>other2</c>, Ã¢â‚¬Â¦), for the
    /// contract builder's "which suitor this beat is about" clause. Two or more emits the clause; one leaves the contract
    /// exactly as it was.
    /// </summary>
    /// <summary>
    /// B2 (2026-11-28): every agent who already holds an <c>arrived</c> fact in this session. The arrival clause uses it to
    /// tell a first arrival from a move inside the house, so a beat cannot re-stage the party arrival the prologue already
    /// played.
    /// </summary>
    /// <summary>
    /// D-063: the state the claim-mode policy reads - her six required dimensions, the arrangement, the live theme flags
    /// and the husband's recorded stance.
    /// </summary>
    private static ClaimModeInput ClaimModeReadings(
        DramaState state,
        IReadOnlyDictionary<string, string> bindings,
        string? arrangement)
    {
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002", $"Claim-mode planning requires a '{DramaRoles.Wife}' role binding.");
        }

        if (!state.Agents.TryGetValue(wifeId, out var wife))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Claim-mode planning binds role '{DramaRoles.Wife}' to agent '{wifeId}', which is not in the seeded state.");
        }

        // D-124/D-090 (C3): one reader for the stance (newest-wins, unaware until something is recorded), shared with the
        // prompt's state line and the commit guard.
        var stance = HusbandStance.Current(state.Facts);

        // D-154 (2026-12-01): the live-theme flags read the journal's own vocabulary through the one reader
        // (ClaimModes.ThemeLive). The previous reading scanned fact ids for the prefix "theme." - with a dot - which the
        // engine's hyphenated "theme-ignited" can never match, so a live stag-vixen theme lifted the include mode by
        // nothing (session 882f9755, step 6: the sanctioned night planned her refusal).
        var facadeThemeLive = ClaimModes.ThemeLive(state.Facts, "public-facade");
        var stagThemeLive = ClaimModes.ThemeLive(state.Facts, "stag-vixen");
        var owner = $"Claim-mode planning for role '{DramaRoles.Wife}' agent '{wife.AgentId}'";
        return new ClaimModeInput(
            Conscience: RequiredDimension.Read(wife.Dims, "disposition.conscience", owner),
            BoundaryFirmness: RequiredDimension.Read(wife.Dims, "disposition.boundaryFirmness", owner),
            Attachment: RequiredDimension.Read(wife.Dims, "disposition.attachment", owner),
            Receptivity: RequiredDimension.Read(wife.Dims, "disposition.receptivity", owner),
            Exhibitionism: RequiredDimension.Read(wife.Dims, "disposition.exhibitionism", owner),
            Libido: RequiredDimension.Read(wife.Dims, "sex.libido", owner),
            Arrangement: arrangement,
            FacadeThemeLive: facadeThemeLive,
            StagThemeLive: stagThemeLive,
            HusbandWatches: string.Equals(stance, "watches", StringComparison.Ordinal),
            HusbandJoins: string.Equals(stance, "joins", StringComparison.Ordinal));
    }
    /// <summary>
    /// D-064 part 5: each bound principal's state in one NAMED line (AffectMood), for the prompt. D-137: the voice and the
    /// attribution are AffectMood's job, so this is only the bound-agent selection (the prompt never describes somebody the
    /// beat did not bind).
    /// </summary>
    private static IReadOnlyDictionary<string, string> AffectMoodNotes(
        DramaState state,
        IReadOnlyDictionary<string, string> bindings)
        => AffectMood.Notes(state, bindings);

    /// <summary>Each agent's committed location, for the place-agreement check.</summary>
    private static IReadOnlyDictionary<string, string?> CommittedLocations(DramaState state)
    {
        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var pair in state.Agents)
        {
            locations[pair.Key] = pair.Value.LocationId;
        }

        return locations;
    }

    /// <summary>Whether any role in the plan is bound to the agent.</summary>
    /// <summary>
    /// D-161 Ã‚Â§6 B3 (2026-12-02): the engine-authored settlement for a promise whose hour passed. It names the pair only Ã¢â‚¬â€
    /// the reader consumes the oldest open commitment of that pair Ã¢â‚¬â€ so the prose text never has to be re-quoted into CEL.
    /// </summary>
    private static string Settlement(OpenCommitment commitment, string outcome)
    {
        var aimed = commitment.AimedAtAgentId is null
            ? string.Empty
            : $", b: '{commitment.AimedAtAgentId}'";
        return $"fact('{OpenCommitments.SettledFactType}', {{a: '{commitment.AgentId}'{aimed}, outcome: '{outcome}'}}, channel: 'Covert')";
    }


    private static IReadOnlyCollection<string> AgentsAlreadyArrived(DramaState state)
    {
        var arrived = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, "arrived", StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var who) && who is string agentId && !string.IsNullOrWhiteSpace(agentId))
            {
                arrived.Add(agentId);
            }
        }

        return arrived;
    }

    private static IReadOnlyList<string> OtherManNames(DramaState state)
    {
        var others = new List<AgentRuntime>(2);
        foreach (var (_, agent) in state.Agents)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                others.Add(agent);
            }
        }

        others.Sort((left, right) => DramaRoles.PoolOrder(left.Role).CompareTo(DramaRoles.PoolOrder(right.Role)));
        return others.Select(agent => agent.DisplayName).ToList();
    }

    /// <summary>
    /// True when a CROSSING check in this step decided the escalation did not land (the resolved outcome is not the
    /// declared check's first, landing, branch). The relocation is the consequence of the escalation, so a refused
    /// crossing keeps the pair where they are (iteration 6).
    /// </summary>
    private static bool CrossedAndRefused(Storylet storylet, IReadOnlyList<ResolvedCheck> checks)
    {
        foreach (var check in checks)
        {
            if (check.Class != OutcomeClass.Crossing)
            {
                continue;
            }

            foreach (var declared in storylet.Checks)
            {
                if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal) || declared.Outcomes.Count == 0)
                {
                    continue;
                }

                if (!string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The authored privacy of the plan's recorded place, or null when the setup does not declare it. The rung reads
    /// this instead of the actor's current place: section 16.1 rule 1 makes the recorded place the value every
    /// downstream consumer reads (iteration 6 conformance fix).
    /// </summary>
    private static decimal? ScenePrivacyOf(IReadOnlyList<LocationDefinition> locations, string? locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            return null;
        }

        foreach (var location in locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal))
            {
                return location.Privacy;
            }
        }

        return null;
    }

    /// <summary>
    /// The authored label of the plan's recorded place, or null when the setup does not declare it (the id is then used
    /// by the prompt builders). Only the contract's relocation clause needs it: a beat that takes the pair somewhere
    /// private asks the writer to stage the walk to that place by name (ARCHITECTURE-V2 section 16.1 rule 3).
    /// </summary>
    private static string? SceneLocationLabelOf(IReadOnlyList<LocationDefinition> locations, string? locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            return null;
        }

        foreach (var location in locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal))
            {
                return location.Label;
            }
        }

        return null;
    }

    /// <summary>
    /// The resolved branch's contract clauses per planned check, for the extraction request. Only the subject's contract
    /// carries a <see cref="ContractOutcome"/>; the map lets the extractor see what the writer was asked to make
    /// realized without letting it treat that description as proof.
    /// </summary>
    private static SortedDictionary<string, IReadOnlyList<string>> ResolvedClauses(StepPlan plan)
    {
        var clauses = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var position in plan.Positions)
        {
            if (position.Contract.ResolvedOutcomes is null)
            {
                continue;
            }

            foreach (var outcome in position.Contract.ResolvedOutcomes)
            {
                if (outcome.Clauses is { Count: > 0 })
                {
                    clauses[outcome.CheckId] = outcome.Clauses;
                }
            }
        }

        return clauses;
    }

    /// <summary>
    /// D-039 (2026-11-26): the clause this beat's LANDED outcome owed the page, or null when the beat decided nothing that
    /// had to appear. "Landed" is the contract's own <see cref="ContractOutcome.Lands"/> Ã¢â‚¬â€ a refused or non-landing branch
    /// is silence by design ("the moment passes unremarked"), so an empty answer there is correct and must never be
    /// re-asked. The clause is the writer's instruction, which is exactly what the re-ask should name.
    /// </summary>
    private static string? LandedClause(StepPlan plan)
    {
        foreach (var position in plan.Positions)
        {
            if (position.Contract.ResolvedOutcomes is null)
            {
                continue;
            }

            foreach (var outcome in position.Contract.ResolvedOutcomes)
            {
                if (!outcome.Lands)
                {
                    continue;
                }

                if (outcome.Clauses is { Count: > 0 } clauses)
                {
                    return string.Join(" ", clauses);
                }

                return $"the beat landed its '{outcome.CheckId}' outcome '{outcome.OutcomeId}'";
            }
        }

        return null;
    }

    /// <summary>
    /// D-001 (2026-11-26): the correction a scene that ran PAST its beat's rung is given. It names both rungs, says what
    /// the beat's own act is, and asks for the one thing the writer can do Ã¢â‚¬â€ stop the escalation where the beat decided
    /// it. It deliberately does not ask for a shorter scene or a different beat: the prose before the outrun is the
    /// scene, and only the part past the rung has to go.
    /// </summary>
    public static string RungOutrunInstruction(string planned, string landed, string? act)
    {
        var actWords = string.IsNullOrWhiteSpace(act) ? "the act this beat names" : act;
        return "This scene goes further than the beat decided. It is staged as rung '" + planned + "' ("
            + actWords + "), but the page has gone on to rung '" + landed + "'. Rewrite the scene so the escalation STOPS "
            + "at rung '" + planned + "': keep everything that leads up to it, show " + actWords + " as the furthest "
            + "thing that happens, and pull back everything past that point. Do not replace it with a different act at the "
            + "same depth, and do not write a climax: the beat after this one carries the next step.";
    }

    /// <summary>
    /// D-001: true when the page went DEEPER than the beat decided Ã¢â‚¬â€ the landed rung ordinal is higher than the planned
    /// one. A same-rung difference (planned 4a, written 4b) is a different act at the same depth, not an escalation, and a
    /// shallower page is the writer being discreet rather than disobedient; neither is a reason to re-render.
    /// </summary>
    public static bool IsRungOutrun(string planned, string landed)
        => SceneSelectionContext.LadderRungOf(landed) > SceneSelectionContext.LadderRungOf(planned);

    /// <summary>The agent a landed outcome is about, so the empty-extraction deviation names who the page owed.</summary>
    private static string? LandedSubject(StepPlan plan)
    {
        foreach (var check in plan.Checks)
        {
            if (!string.IsNullOrWhiteSpace(check.SubjectAgentId))
            {
                return check.SubjectAgentId;
            }
        }

        return null;
    }

    /// <summary>
    /// D-527 Phase 4: resolves the explicit subject for an empty-extraction deviation on a landed beat (check subject,
    /// then the landed outcome's position, then the bound initiator, wife, or other participant) and fails fast with
    /// <c>DRAMA-CFG-003</c> if a landed act carries no subject position at all.
    /// </summary>
    internal static string RequireLandedSubject(StepPlan plan, StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(storylet);

        if (LandedSubject(plan) is { Length: > 0 } checkSubject)
        {
            return checkSubject;
        }

        foreach (var position in plan.Positions)
        {
            if (position.Contract.ResolvedOutcomes is { Count: > 0 } outcomes
                && outcomes.Any(outcome => outcome.Lands)
                && !string.IsNullOrWhiteSpace(position.AgentId))
            {
                return position.AgentId;
            }
        }

        if (storylet.Payload.Initiator?.Role is { Length: > 0 } initiatorRole
            && plan.RoleBindings.TryGetValue(initiatorRole, out var initiatorId)
            && !string.IsNullOrWhiteSpace(initiatorId))
        {
            return initiatorId;
        }

        if (plan.RoleBindings.TryGetValue(DramaRoles.Wife, out var wifeId)
            && !string.IsNullOrWhiteSpace(wifeId))
        {
            return wifeId;
        }

        if (BoundOtherAgentId(plan.RoleBindings) is { Length: > 0 } otherId)
        {
            return otherId;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"Step '{plan.StepId}' of storylet '{plan.StoryletId}' landed an outcome with no subject agent, landed "
            + "position, or bound initiator/participant.");
    }

    /// <summary>
    /// T-S2-38 amendment: the step's extraction + reconciliation as the repair loop's prose gate. It judges ONE rendered
    /// pass: it extracts the load-bearing facts from the pass's prose (the shared scene for the Public channel and each
    /// position's covert/private text), reconciles them against the plan, and turns every contradiction the reconciler
    /// refused into a repair instruction Ã¢â‚¬â€ "the scene showed this, the plan decided that". The loop then re-renders the
    /// scene with those instructions and shows the same attempt counter, so a contradiction costs exactly one of the
    /// configured <c>maxRepairs</c> attempts, like a verifier violation does.
    /// <para>
    /// The LAST pass the gate judged is the pass the step commits (or, when its contradictions survive the budget, the
    /// pass the original DRAMA-EXT-001 failure names), so the runner keeps the extraction and reconciliation it produced
    /// in <see cref="ProseGateState"/> instead of running a second extraction after the loop.
    /// </para>
    /// </summary>
    private async Task<ProseGateResult> RunProseGateAsync(
        string sessionId,
        string stepId,
        StepPlan plan,
        StoryletEntry storylet,
        DramaStepCatalog catalog,
        DramaState state,
        bool opening,
        ProseGateState gate,
        ProsePass pass,
        bool ignoreProsePresenceMoves,
        IReadOnlyList<string> injectedCommitmentClauses,
        CancellationToken cancellationToken)
    {
        var extractionPositions = BuildExtractionPositions(plan.Positions, pass.Renders, state, pass.Scene);
        var literaryPassages = pass.Verification.Violations
            .Where(ProseFirstAdvisory.IsMarked)
            .Select(violation => violation.RenderQuote)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        // D-135 section 3.3: the garment state the prose was written against (the committed facts), so the extractor
        // reports a garment change against the canonical slots the fold already knows.
        var wardrobeArticles = FlattenWardrobe(state, catalog.Setup);

        // Every agent in the session, so an agent argument the prose names by display name resolves to an id even when
        // that character has no rendering position in this beat (session 840bd051 step 17: a ladder beat staged for
        // Becky and Dean, narrated with Ken watching, threw DRAMA-CEL-003 on the name "Ken").
        var cast = new List<ExtractionPosition>(state.Agents.Count);
        foreach (var pair in state.Agents)
        {
            cast.Add(new ExtractionPosition(
                pair.Key,
                pair.Value.DisplayName,
                AgentControl.Engine,
                string.Empty,
                string.Empty,
                string.Empty));
        }

        // D-455: the fact type(s) the resolved branch of each planned check writes, so the extraction prompt can name
        // the confirmation target instead of letting the model guess from the check id (session 123e86c7 step 16: the
        // extractor returned a factTypeId of 'composure' — the check id, not a fact type — so the composure check stayed
        // unconfirmed and its alibi/returned-composed effects were withheld).
        var outcomeFactTypes = CheckOutcomeFacts.ForPlan(storylet, plan.Checks);

        var extraction = await _extraction.ExtractAsync(
            new ExtractionRequest(
                sessionId,
                stepId,
                plan.StepIndex,
                plan.ClockEnd,
                extractionPositions,
                plan.Checks,
                catalog.LoadBearingFactTypes,
                opening ? PrologueAspectProgress.Declared(catalog.Setup) : null,
                pass.Scene,
                ResolvedClauses(plan),
                catalog.Setup.Locations,
                cast,
                // The observation guard's state reference: the evidence spans of every fact already committed. An
                // incidental injury described in this beat is not in here, so a Perception claim cannot canonise it.
                EstablishedDetails: EstablishedFactDetails(state),
                // D-135 section 3.3: the recorded wardrobe the prose was written against.
                Wardrobe: wardrobeArticles,
                OutcomeFactTypes: outcomeFactTypes,
                ExcludedScenePassages: literaryPassages),
            cancellationToken);

        // EMPTY EXTRACTION IS A FAILURE, NOT A SILENCE (D-039, 2026-11-26). Session 12caf9d3 committed a
        // content-rich beat whose extraction was a readable `{"facts": []}` and nothing anywhere flagged it: the page had
        // staged an event, the plan had decided one, and the state recorded neither and said nothing. A READABLE empty
        // answer on a beat whose landed outcome owed the page an event is re-asked EXACTLY ONCE, with the clause the beat
        // was told to render named in the prompt (the client's own one-repair path is for an UNREADABLE answer and is
        // deliberately not reused here). If the second answer is empty too, the step still commits Ã¢â‚¬â€ the plan's effects
        // are the plan's Ã¢â‚¬â€ and the miss becomes a named, counted `extractionEmpty` deviation instead of a shrug.
        string? owedClause = LandedClause(plan);
        var extractionEmpty = false;
        if (owedClause is not null
            && extraction.Unusable is null
            && extraction.Facts.Count == 0
            && extraction.Discarded.Count == 0)
        {
            var first = extraction;
            extraction = await _extraction.ExtractAsync(
                new ExtractionRequest(
                    sessionId,
                    stepId,
                    plan.StepIndex,
                    plan.ClockEnd,
                    extractionPositions,
                    plan.Checks,
                    catalog.LoadBearingFactTypes,
                    opening ? PrologueAspectProgress.Declared(catalog.Setup) : null,
                    pass.Scene,
                    ResolvedClauses(plan),
                    catalog.Setup.Locations,
                    cast,
                    EstablishedDetails: EstablishedFactDetails(state),
                    EmptyRetryClause: owedClause,
                    Wardrobe: wardrobeArticles,
                    OutcomeFactTypes: outcomeFactTypes,
                    ExcludedScenePassages: literaryPassages),
                cancellationToken);

            // The re-ask's own call records are journaled with it, so a night's call budget is honest.
            extraction = extraction with
            {
                Calls = [.. first.Calls, .. extraction.Calls],
                Attempts = first.Attempts + extraction.Attempts,
                Discarded = [.. first.Discarded, .. extraction.Discarded],
            };

            extractionEmpty = extraction.Unusable is null
                && extraction.Facts.Count == 0
                && extraction.Discarded.Count == 0;
        }

        var discards = new List<ExtractionDiscard>(extraction.Discarded);
        var newFacts = LiteraryEvidence.KeepNewFacts(
            extraction.Facts, literaryPassages, discards,
            LiteraryEvidence.WithoutPassages(pass.Scene, literaryPassages));
        var facts = ExtractionFactArgs.Validate(newFacts, discards);
        var foldDeviationsToAdd = new List<ProseDeviation>();

        // 2026-12-11 (session 6b17084d step 5): the extractor wrote `husband-stance {a: Dean}`. The fact's subject is the
        // husband; a wrong-agent one would claim the husband watched/refused when the other man did. Discard by name.
        // D-621 G16: resolve the cast husband from state.Agents, so an unbound beat cannot smuggle a non-husband stance.
        var castHusbandId = state.Agents.Values
            .FirstOrDefault(agent => string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            ?.AgentId;
        facts = HusbandStanceBinding.KeepForTheBoundHusband(facts, plan.RoleBindings, discards, castHusbandId);

        // D-316 W7: the watcher's POV writes no fact. The extraction reads his covert text, so a `discovered`/
        // `found-out` authored from his position would turn an act that decided no discovery into a knowledge state
        // change (and flip the pair's scene kind with it). His sighting is the engine's own `watch-response`.
        facts = WatcherPovFacts.KeepKnowledgeOutOfTheWatch(facts, plan, discards);

        // BIND THE WRITER (D-001, 2026-11-26). When the prose runs AHEAD of the planned ladder rung, the claim is
        // already discarded below, so the STATE stays bound to the plan Ã¢â‚¬â€ but the PAGE still showed the deeper act, and
        // that is what D-001 is about: "the engine keeps 2d and throws the fact away" while the reader has already seen
        // intercourse. The repair loop owns a re-render with an instruction, so the outrun becomes one: the scene is
        // asked to stop at the rung the beat decided. On the last attempt it stands as the deviation it always was.
        ProseRepairInstruction? rungOutrun = null;

        if (extractionEmpty)
        {
            // The clause the beat owed, the two answers that carried it, and the consequence in one sentence: the
            // operator can see that this beat's state may be missing what its page staged, and the per-night tally
            // counts it (D-026/D-039).
            var subject = RequireLandedSubject(plan, storylet);
            foldDeviationsToAdd.Add(new ProseDeviation(
                subject,
                VerificationClass.Crossing,
                VerifierAction.AcceptWithDeviation,
                $"{ProseDeviationCodes.ExtractionEmpty} extractionEmpty: the extractor answered with an empty facts array "
                + $"on step '{plan.StepId}' of '{plan.StoryletId}', twice Ã¢â‚¬â€ the second time with the clause the beat owed "
                + $"named in the prompt (\"{owedClause}\"). The plan's own effects still commit; anything the page staged "
                + "beyond them is NOT in state, and this deviation is the record of that."));
        }

        // THE SCENE IS OBSERVED (D-029, 2026-11-28): the audit read a scene that moved the pair from the living room to
        // the garden while the plan kept the original place, and the next beat placed everyone from a stale map. The plan
        // keeps its place - it is the record - and the disagreement is journaled instead of being silent.
        var sceneRelocation = CloseRelocation.DetectScene(pass.Scene, plan.SceneLocationId, catalog.Setup.Locations);
        if (sceneRelocation is not null)
        {
            foldDeviationsToAdd.Add(new ProseDeviation(
                plan.Positions.Count > 0 ? plan.Positions[0].AgentId : plan.SceneLocationId,
                VerificationClass.Presence,
                VerifierAction.AcceptWithDeviation,
                CloseRelocation.SceneEvidence(sceneRelocation, plan.SceneLocationId, pass.Scene)));
        }

        // BOUNDARY-PROSE (2026-11-22): the EXTRACTION half of a hard boundary. A prose claim that records the act the
        // rule forbids (the evidence span matches the rule's lexicon between two men, or the recorded pair is two men) is
        // refused here, before reconciliation and before the escalation filter, and journaled as DRAMA-EXT-017. The claim
        // is a deviation, never a failed step: the plan's own facts still commit and the prose still stands. This is the
        // same survival rule as DRAMA-VER-002 / DRAMA-EXT-011.
        var boundaryGate = BoundaryFactGate.Reject(facts, catalog.BoundaryRules, state.Agents.Values);
        var boundaryBreaches = new List<ProseRepairInstruction>();
        if (boundaryGate.Rejected.Count > 0)
        {
            facts = boundaryGate.Kept;
            foreach (var rejection in boundaryGate.Rejected)
            {
                discards.Add(new ExtractionDiscard(
                    null,
                    rejection.Fact.AgentId,
                    rejection.Fact.FactTypeId,
                    rejection.Reason));
                foldDeviationsToAdd.Add(new ProseDeviation(
                    rejection.Fact.AgentId,
                    VerificationClass.Boundary,
                    VerifierAction.AcceptWithDeviation,
                    rejection.Reason));

                // B13 (2026-11-26, session f04216cc): dropping the claim was only half the job. The beat's prose still staged
                // the act - Becky and Dana, `forbidden-touch` recorded, rule `boundary.no-same-sex` in force - and the step
                // published. A breach is now a REPAIR the writer must make, and a breach that survives the repair budget is a
                // step failure (the gate's instructions are the loop's contradictions, so an unfixed one ends as
                // DRAMA-EXT-001 with no facts and no prose committed). Withholding is B13's own requirement: a beat that stages
                // a declared boundary breach does not get published.
                boundaryBreaches.Add(new ProseRepairInstruction(
                    new VerificationViolation(
                        rejection.Fact.AgentId,
                        VerificationClass.Boundary,
                        $"boundaryFactBreach: the prose recorded '{rejection.Fact.FactTypeId}' ({rejection.Fact.AgentId}) "
                        + $"under hard boundary rule '{rejection.RuleId}'. {rejection.Reason}"),
                    $"the scene stages '{rejection.Fact.FactTypeId}', which hard boundary rule '{rejection.RuleId}' forbids "
                    + "outright. SURGICAL FIX: remove the act itself - no line may show it, and the beat must be staged "
                    + "without it. Do not move it to another pair, do not make it a near miss, and keep every other line of "
                    + "the scene.")
                {
                    IsVerifierViolation = true,
                });
            }
        }

        // THE PROSE FINISH THE EXTRACTOR MISSED (2026-12-10, session 6b17084d step 12). `act.penetrative.lap` is a
        // stop-at-act beat; its committed scene says "He finished inside her", but the extraction returned no finish, so
        // the page had an orgasm the state never recorded and the next beat treated the act as still open. Ruling A
        // (2026-12-06) says the page is the record: the scan adds the non-terminal finish here, and the ladder path below
        // stamps it `in-act: 1` and journals the ladderClimax deviation. The scan reads only the shared scene and only the
        // penetrative family, so a hypothesis or a position private cannot create one.
        var scannedFinish = plan.StopPoint == StoryletStopPoints.StopAtAct
            && !IsFinishBeat(storylet)
            && !facts.Any(fact => string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal))
                ? ProseFinishScan.Scan(pass.Scene, plan.RoleBindings, ActRungs.CodeOf(storylet.Payload))
                : null;
        if (scannedFinish is not null)
        {
            facts = [.. facts, scannedFinish];
        }

        // ESCALATION IS THE LADDER/FINISH FAMILY'S DECISION (2026-11-20). The extraction may report a prose-originated
        // rung or finish on a beat whose storylet is not an escalation beat; committing it bypasses the ladder's
        // willingness gate and its state-driven propensity entirely. The measured consequence on the loyal controls was
        // that a devoted, low-libido wife's LADDER stalled at 1a (as designed) while prose on cover/agenda beats added
        // intimacy-step(a=Becky, b=Dean, code=2a/5a) and even intimacy-step(Becky, Ken) to the state. The rung's PLANNED
        // outcomes are unaffected: a ladder/finish beat still confirms and commits its own facts; only a non-escalation
        // beat's PROSE may no longer write escalation state. The prose itself stands.
        if (!IsEscalationBeat(storylet))
        {
            var kept = new List<ExtractedFact>(facts.Count);
            foreach (var fact in facts)
            {
                if (!IsEscalationFact(fact.FactTypeId))
                {
                    kept.Add(fact);
                    continue;
                }

                discards.Add(new ExtractionDiscard(
                    null,
                    fact.AgentId,
                    fact.FactTypeId,
                    $"escalation fact '{fact.FactTypeId}' for agent '{fact.AgentId}' was discarded: the beat "
                    + $"'{storylet.Id}' is not an escalation (ladder/finish) beat, so its prose may not add a rung or a "
                    + "finish to state. The description stays prose; the ladder and finish families own escalation."));
            }

            facts = kept;
        }
        else if (!IsFinishBeat(storylet))
        {
            // A LADDER BEAT (2026-11-21, defects 2(a) and 2(c)).
            //
            // 2(c): a prose-originated rung is a DEVIATION, not a chain jump. The measured night ran
            // `1a 1b 1c 1c 2b 2c 1d 1e 8b 8c 8d 1f 1g` because prose on a ladder.1c beat committed
            // intimacy-step(code: 2a) (and code: 1a, 8a, 6a, 8g...), which satisfied 2b's/8b's "the previous code"
            // precondition. The chain must advance only through the rung the beat itself planned, so any prose rung is
            // recorded as a deviation and does not reach the fact store: the next code stays the immediate successor.
            //
            // 2(a): a prose FINISH is KEPT and counted. The ladder contract now forbids the climax, but when the prose
            // shows it anyway the page wins the RECORD (the entry is in the text the reader saw), the finish is stamped
            // with the scene by the boundary and the refractory reads it. It is journaled as a contract violation so the
            // operator sees that the writer disobeyed; the beat does not hide it in prose only.
            var kept = new List<ExtractedFact>(facts.Count);
            foreach (var fact in facts)
            {
                if (string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal))
                {
                    if (string.Equals(plan.StopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal))
                    {
                        // RULING C (2026-12-06): a finish-in-act plan runs into the orgasm by design. The engine's finish
                        // model writes the record (place, control, Ã¢â‚¬Â¦) and the one-finish-per-beat pass drops this prose
                        // copy; this is not a ladderClimax deviation.
                        kept.Add(fact);
                        continue;
                    }

                    // RULING A (operator, 2026-12-06): the prose orgasm is RECORDED, but neither the act nor the
                    // encounter finishes on it. The fact carries `in-act: 1`; every terminal reader ignores it. It is
                    // still stamped by the boundary and still read by the refractory (he did come).
                    var withInAct = new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal)
                    {
                        [FinishTerminal.InActArgument] = 1m,
                    };
                    kept.Add(fact with { Args = withInAct });
                    foldDeviationsToAdd.Add(new ProseDeviation(
                        fact.AgentId,
                        VerificationClass.Crossing,
                        VerifierAction.AcceptWithDeviation,
                        $"DRAMA-EXT-014 ladderClimax: the prose showed a finish on '{storylet.Id}', a ladder rung whose "
                        + "contract forbids the climax (\"this beat does not end it; do not write him finishing\"). The "
                        + "prose wins the RECORD: the finish is committed, counted and subject to the refractory, so a "
                        + "disobedient beat cannot narrate climaxes that leave no trace. It is NON-TERMINAL (in-act): it "
                        + "does not finish the act or the encounter and does not open the resolve. The contract remains "
                        + "the instruction; this deviation is the violation (evidence: \"" + fact.EvidenceSpan + "\")."));
                    continue;
                }

                if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, "intimacy-attempt", StringComparison.Ordinal))
                {
                    var planned = PlannedRungCode(storylet.Payload);
                    var landed = fact.Args.TryGetValue("code", out var raw) && raw is string code ? code : "(none)";

                    // D-337 (2026-12-13, operator: "do what is needed for the engine to work the way I want it to"): THE
                    // PAGE IS THE RECORD, exactly as the finish ruling (DRAMA-EXT-014) already keeps a prose climax. The
                    // rung the page wrote is KEPT and the chain continues from it; the deviation journals that the writer
                    // ran ahead of the plan. The old DRAMA-EXT-015 discard is what left four staged acts in session
                    // 45e7a979 as `intimacy-attempt` / scene 0: the scene never opened, the ladder never advanced, and
                    // pre-encounter beats (a display) returned mid-encounter.
                    if (planned is not null && !string.Equals(landed, planned, StringComparison.Ordinal))
                    {
                        foldDeviationsToAdd.Add(new ProseDeviation(
                            fact.AgentId,
                            VerificationClass.Crossing,
                            VerifierAction.AcceptWithDeviation,
                            $"DRAMA-EXT-015 proseRung: the page landed rung '{landed}' on a beat whose own rung is "
                            + $"'{planned}'. The page is the record - the reader saw it - so the rung is KEPT and the chain "
                            + "continues from what the page wrote; the plan's own rung stays the instruction the beat was "
                            + "rendered under (evidence: \"" + fact.EvidenceSpan + "\")."));
                    }

                    kept.Add(fact);
                    continue;

                    continue;
                }

                kept.Add(fact);
            }

            facts = kept;
        }

        var presencePins = new List<ProseDeviation>();        // 2026-11-21, defect 3(b): a confession must be grounded in the committed encounter. The newest scene-open's
        // authored place is the record; a confession whose evidence names a different place ("on this table" when it was
        // the guest room) is refused, and the deviation names both the claim and the record.
        var grounding = ConfessionGrounding.LatestEncounter(state.Facts, catalog.Setup.Locations);
        {
            var kept = new List<ExtractedFact>(facts.Count);
            foreach (var fact in facts)
            {
                if (!string.Equals(fact.FactTypeId, "confessed", StringComparison.Ordinal)
                    || ConfessionGrounding.IsGrounded(fact.EvidenceSpan, grounding.LocationId, grounding.Label))
                {
                    kept.Add(fact);
                    continue;
                }

                var reason = $"{ConfessionGrounding.UngroundedCode} ungroundedConfession: the confession "
                    + $"\"{fact.EvidenceSpan}\" does not name the recorded encounter place "
                    + $"'{grounding.LocationId}' ({grounding.Label}); the committed scene is the record, so the claim is "
                    + "refused rather than allowed to move the affair to another room.";
                discards.Add(new ExtractionDiscard(null, fact.AgentId, fact.FactTypeId, reason));
                foldDeviationsToAdd.Add(new ProseDeviation(
                    fact.AgentId,
                    VerificationClass.Disclosure,
                    VerifierAction.AcceptWithDeviation,
                    reason));
            }

            facts = kept;
        }

        if (ignoreProsePresenceMoves)
        {
            // S3 validation control (harness only): hold the cast where the PLAN put them. A prose-originated presence
            // fact would otherwise move a principal and a controlled two-run frame comparison could not keep the same
            // place. Every dropped fact is journaled below, so the pin is visible, never silent.
            var kept = new List<ExtractedFact>(facts.Count);
            foreach (var fact in facts)
            {
                if (PresenceEffectOf(catalog, fact.FactTypeId) is null)
                {
                    kept.Add(fact);
                    continue;
                }

                var reason = $"presence-pinned: the prose's '{fact.FactTypeId}' for agent '{fact.AgentId}' is not applied "
                    + "(the validation run holds every agent where the plan put them)";
                discards.Add(new ExtractionDiscard(null, fact.AgentId, fact.FactTypeId, reason));
                presencePins.Add(new ProseDeviation(
                    fact.AgentId,
                    VerificationClass.Presence,
                    VerifierAction.AcceptWithDeviation,
                    reason));
            }

            facts = kept;
        }

        // FINISH-SYSTEM-DESIGN decision 8 / Ã‚Â§D.4 (S1b): the legacy event types are ALIASES, not events. The fold runs
        // before the reconciler, so no alias reaches the commit boundary; on a beat whose own effects write a finish the
        // storylet's fact wins and the extracted finish of that event is superseded (journaled). One release, one fact.
        var plannedPairs = PlannedFactPairs.Of(storylet.Payload, plan.RoleBindings);
        var committedOutcomeEffects = new List<string>();
        foreach (var check in plan.Checks)
        {
            foreach (var candidate in storylet.Payload.Checks)
            {
                if (!string.Equals(candidate.Id, check.CheckId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var outcome in candidate.Outcomes)
                {
                    if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                    {
                        committedOutcomeEffects.AddRange(outcome.Effects);
                    }
                }
            }
        }

        // B9 (2026-11-28, session 4b579265): a falls-flat outcome writes `advance-refused` whether or not the page staged an
        // attempt. The fold drops it when the prose shows no advance, so the arcs do not read a rebuff nobody saw.
        // D-063 Q3 (2026-11-26): her SECRET choice commits a pair-level secret-meeting, so discovery risk is computable from the
        // state instead of waiting for a later beat to stage the hiding. See SecretMeeting for why this is not `concealed`.
        var secretMeetings = SecretMeeting.Fold(
            facts,
            state.Facts,
            plan.ClockEnd,
            plan.AdvanceDeferralMinutes);
        if (secretMeetings.Count > 0)
        {
            facts = [.. facts, .. secretMeetings];
        }

        // D-299 (2026-12-10): an explicit approach (om.pursue / om.proposition) that took the non-landing branch leaves the
        // pair marker the rebuffed phase reads, so a refusal with no later appointment ends the approach.
        var rebuffs = Rebuff.Fold(plan);
        if (rebuffs.Count > 0)
        {
            facts = [.. facts, .. rebuffs];
        }

        // D-302 (2026-12-10): every jump visible. A declared skip/montage/clamp (or an over-band draw) commits a time-jump
        // fact, so the state records the passage the page states.
        var timeJumps = TimeJump.Fold(plan);
        if (timeJumps.Count > 0)
        {
            facts = [.. facts, .. timeJumps];
        }

        // D-076 (2026-11-26): a movement may not contradict the close that bound the pair. Beat 9 of a0be8977 ended with him
        // following her by the hand and the extraction recorded him moving to another room, so the next beat wrote her alone.
        var movement = MovementIntegrity.Fold(facts, state.Facts);
        foreach (var (droppedMovement, leader, reason) in movement.Dropped)
        {
            discards.Add(new ExtractionDiscard(
                null,
                droppedMovement.AgentId,
                droppedMovement.FactTypeId,
                MovementIntegrity.Code + " movedAgainstClose: " + reason + "."));
        }

        facts = movement.Facts;

        var advance = AdvanceCorroboration.Fold(facts, state.Facts);
        facts = advance.Facts;
        foldDeviationsToAdd.AddRange(advance.Deviations);
        foreach (var droppedAdvance in advance.Dropped)
        {
            discards.Add(new ExtractionDiscard(
                null,
                droppedAdvance.AgentId,
                droppedAdvance.FactTypeId,
                AdvanceCorroboration.Code + " advanceNotAttempted: dropped by the plan-effect corroboration."));
        }

        // RULING A (2026-12-06): an alias may only fold into a finish by the SAME finisher. Resolve the planned
        // finish's `a` role to an agent so the folder can keep a different finisher's release (the wife's orgasm on a
        // beat whose plan writes his finish) instead of erasing it.
        var plannedFinishSources = new List<string>(storylet.Payload.Effects);
        plannedFinishSources.AddRange(committedOutcomeEffects);
        var plannedFinishRole = FinishAliasFolder.PlannedFinisherRole(plannedFinishSources);
        var plannedFinisher = plannedFinishRole is not null
            && plan.RoleBindings.TryGetValue(plannedFinishRole, out var plannedFinisherId)
                ? plannedFinisherId
                : null;

        var fold = FinishAliasFolder.Fold(
            facts,
            FinishAliasFolder.PlansFinish(storylet.Payload.Effects, committedOutcomeEffects),
            // FINISH-VARIATION: the plan evaluates the rotating place once; this is the same value the commit will record,
            // so the prose/fact note compares against the plan's own answer and not a re-derivation.
            plan.FinishPlace,
            FinishAliasFolder.ContractLocationClause(storylet.Payload.Contract),
            plannedFinisher);
        facts = fold.Facts;
        var foldDeviations = new List<ProseDeviation>(fold.Folded.Count + fold.Superseded.Count + presencePins.Count);
        foldDeviations.AddRange(foldDeviationsToAdd);
        foldDeviations.AddRange(presencePins);
        if (fold.Kept is { } keptAliases)
        {
            foreach (var keptAlias in keptAliases)
            {
                foldDeviations.Add(new ProseDeviation(
                    keptAlias.AgentId,
                    VerificationClass.Crossing,
                    VerifierAction.AcceptWithDeviation,
                    keptAlias.Detail));
            }
        }

        foreach (var foldedAlias in fold.Folded)
        {
            discards.Add(new ExtractionDiscard(
                null,
                foldedAlias.AgentId,
                foldedAlias.AliasFactTypeId,
                foldedAlias.Detail));
            foldDeviations.Add(new ProseDeviation(
                foldedAlias.AgentId,
                VerificationClass.Crossing,
                VerifierAction.AcceptWithDeviation,
                foldedAlias.Detail));
        }

        foreach (var superseded in fold.Superseded)
        {
            discards.Add(new ExtractionDiscard(
                null,
                superseded.Fact.AgentId,
                superseded.Fact.FactTypeId,
                superseded.Reason));
            foldDeviations.Add(new ProseDeviation(
                superseded.Fact.AgentId,
                VerificationClass.Crossing,
                VerifierAction.AcceptWithDeviation,
                superseded.Reason));
        }

        // D-614 (operator, 2026-12-30, session 2c011991 steps 6-7): the appointment is once-only per pair per night
        // (SecretMeeting's invariant). A prose-originated secret-meeting/planned that restates an appointment already
        // committed for the same pair is dropped here, not re-committed - the restated beat must not duplicate it.
        var droppedAppointments = new List<ExtractedFact>();
        facts = AppointmentOnceOnly.FilterDuplicates(facts, state.Facts, droppedAppointments);
        foreach (var dropped in droppedAppointments)
        {
            discards.Add(new ExtractionDiscard(
                null,
                dropped.AgentId,
                dropped.FactTypeId,
                "the appointment is already committed for this pair; a restated one is not re-committed (one meeting per pair per night)."));
        }

        var withheld = new List<string>();
        var reconciliation = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            facts,
            // D-565 (2026-12-25, session f476c460): the FULL pinned fact types, not only the load-bearing list. The
            // engine-folded facts in `facts` include two Texture types - `time-jump` (TimeJump.Fold, D-302) and
            // `advance-refused` (Rebuff.Fold, D-299). With the load-bearing-only list the reconciler could not even
            // look them up and threw DRAMA-CFG-001 ("not in the pinned catalog") on every beat with a time jump or an
            // engine refusal, so the next beat could not run. RequireFactType still rejects PROSE Texture facts with
            // DRAMA-CFG-002; only engine-provenance facts are allowed outside LoadBearing.
            catalog.FactTypes,
            // The pass's verifier-only record: the extraction-vs-verifier contradiction check reads it (a confirmed
            // outcome plus a mustIncludeMissing for the same class is DRAMA-EXT-001, thrown from the reconciler).
            pass.Verification,
            catalog.Policy,
            extraction.Unusable,
            // The pairs this beat's own effects write (iteration 6): a prose fact of the same type for another pair is a
            // contradiction, so the rung's fact cannot be written for the wrong man.
            plannedPairs,
            // D-574: the D-161 open-commitment clauses this beat injected (the same list D-367 excludes from the rung
            // gate). A verifier miss of one of them is a missed reminder, not proof the beat was not rendered.
            InjectedCommitmentClauses: injectedCommitmentClauses,
            // D-619: engine-owned/mispaired prose claims the reconciler refuses are journaled in the extraction discards.
            Discards: discards));
        reconciliation = WithholdUnconfirmedOutcomes(plan, reconciliation, withheld);

        if (foldDeviations.Count > 0)
        {
            var deviations = new List<ProseDeviation>(reconciliation.Deviations.Count + foldDeviations.Count);
            deviations.AddRange(foldDeviations);
            deviations.AddRange(reconciliation.Deviations);
            reconciliation = reconciliation with { Deviations = deviations };
        }

        gate.Extraction = extraction;
        gate.Discards = discards;
        gate.Facts = facts;
        gate.Reconciliation = reconciliation;
        gate.Withheld = withheld;
        gate.Contradictions = reconciliation.Contradictions;

        var instructions = new List<ProseRepairInstruction>(reconciliation.Contradictions.Count);
        foreach (var contradiction in reconciliation.Contradictions)
        {
            instructions.Add(new ProseRepairInstruction(
                contradiction.Violation,
                ContradictionInstruction(contradiction, state, storylet.Payload)));
        }

        // B13: a boundary breach is a contradiction like any other - the writer is told to remove the act, and an unfixed
        // breach ends the step rather than publishing it.
        instructions.AddRange(boundaryBreaches);

        // D-001: the outrun is a repair like any other contradiction, and it goes LAST so the plan's own decided
        // contradictions are answered first on the same re-render.
        if (rungOutrun is not null)
        {
            instructions.Add(rungOutrun);
        }

        return new ProseGateResult(instructions, extraction.Calls);
    }

    /// <summary>
    /// The presence effect a fact type declares (the committer moves agents for it), or null. The S3 harness pin uses it
    /// to drop prose-originated moves for a controlled run.
    /// </summary>
    private static PresenceEffect? PresenceEffectOf(DramaStepCatalog catalog, string factTypeId)
    {
        foreach (var entry in catalog.FactTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload.PresenceEffect;
            }
        }

        return null;
    }

    /// <summary>
    /// Turns one reconciliation contradiction into the sentence the scene re-render is given. It names the character by
    /// display name (not the agent id), quotes the prose the reader saw, and states the plan's decision in the plan's own
    /// terms, so the writer is told exactly what to rewrite instead of receiving the reconciler's journal evidence
    /// (which names check ids and agent GUIDs).
    /// <para>
    /// ITERATION 11, stage 1: for a refused branch the instruction is SURGICAL and names the refused fact and the branch's
    /// own clause verbatim. The old sentence ("the scene showed X doing this ... rewrite the moment so the attempt does
    /// not land") invited a full rewrite, and the rewrite reproduced the same violation in four measured sessions. The
    /// instruction now says which fact type is the offender, quotes the beat's refusal clause for that branch, and asks
    /// for the specific sentences to be deleted or inverted while everything else stays.
    /// </para>
    /// </summary>
    private static string ContradictionInstruction(ProseContradiction contradiction, DramaState state, Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(contradiction);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(storylet);

        var name = state.Agents.TryGetValue(contradiction.Fact.AgentId, out var agent)
            ? agent.DisplayName
            : contradiction.Fact.AgentId;
        var shown = contradiction.Fact.EvidenceSpan.Trim();

        switch (contradiction.Shape)
        {
            case ProseContradictionShape.RefusedOutcome when contradiction.CheckId is not null:
            {
                var clause = RefusedClause(storylet, contradiction.CheckId, contradiction.RefusedOutcomeId);
                var clauseText = clause is null ? string.Empty : $" The beat's words for that branch: \"{clause}\"";
                return $"the scene showed '{contradiction.Fact.FactTypeId}' - {name}: \"{shown}\" - but the plan REFUSED "
                    + $"it (check '{contradiction.CheckId}', refused branch '{contradiction.RefusedOutcomeId}')."
                    + $"{clauseText} SURGICAL FIX, not a rewrite: delete or invert exactly the sentence(s) that show "
                    + $"'{contradiction.Fact.FactTypeId}' - what that quote shows does not happen in this beat. Keep the "
                    + "attempt and its failure on the page, keep every other line of the scene, and change nothing else.";
            }

            case ProseContradictionShape.MustNotClause:
                return $"the scene carries \"{shown}\", which the beat's must-not clause "
                    + $"'{contradiction.MustNotClause}' forbids (matched words: "
                    + $"\"{contradiction.MatchedWords ?? shown}\"). SURGICAL FIX, not a rewrite: delete exactly the "
                    + "sentence(s) that state it; do not replace it with another way of showing the same thing; keep "
                    + "every other line of the scene, and change nothing else.";

            case ProseContradictionShape.CheckSubjectBinding:
                return $"the scene showed '{contradiction.Fact.FactTypeId}' - {name}: \"{shown}\" - but the plan decided "
                    + $"check '{contradiction.CheckId}' for its bound subject "
                    + $"'{contradiction.PlannedSubjectAgentId}' (branch '{contradiction.RefusedOutcomeId}'): the prose "
                    + $"showed the REVERSE author, '{contradiction.Fact.AgentId}', doing it. SURGICAL FIX, not a rewrite: "
                    + $"rewrite exactly the sentence(s) so '{contradiction.PlannedSubjectAgentId}' is the one who acts and "
                    + "the fact is theirs; keep every other line of the scene, and change nothing else.";

            case ProseContradictionShape.ConfessionCarrier:
                return $"the scene showed '{contradiction.Fact.FactTypeId}' - {name}: \"{shown}\" - but this beat does "
                    + "not carry a wife's confession: 'wife.confess' is the beat that does. SURGICAL FIX, not a rewrite: "
                    + "delete exactly the sentence(s) that confess; do not move the confession into another line; keep "
                    + "every other line of the scene, and change nothing else.";

            case ProseContradictionShape.PairRule:
            {
                var prosePair = string.Join(", ", PlannedFactPairs.PairAgents(contradiction.Fact));
                // Naming the people matters: "rewrite the lines that move the fact to the wrong pair" leaves the writer guessing
                // whether to delete the move or re-aim it. The measured failure (session f04216cc, step 3) staged the beat's
                // desire-spoken on a background guest while the beat is between the bound pair, and two repair attempts did not
                // settle it. So the instruction says who the beat is between, that the other person is not a party to it, and
                // that the move is RE-AIMED rather than removed.
                return $"the scene showed '{contradiction.Fact.FactTypeId}' for {prosePair}, but this beat's own "
                    + $"'{contradiction.Fact.FactTypeId}' is between {contradiction.PlannedPair}: the beat's fact cannot "
                    + "be written for another pair. SURGICAL FIX, not a rewrite: this beat is between "
                    + $"{contradiction.PlannedPair}. If anyone else is in the scene, they are present and nobody's - the move "
                    + $"is aimed at {contradiction.PlannedPair} and it is them who answers, so re-aim the sentence(s) that "
                    + $"carry '{contradiction.Fact.FactTypeId}' at that person instead of deleting the moment. Keep everything "
                    + "they do not mention, and change nothing else.";
            }

            default:
                return $"the scene showed \"{shown}\", which the beat forbids ('{contradiction.MustNotClause}'). Rewrite "
                    + "the moment so that is not on the page and the plan's contract holds.";
        }
    }

    /// <summary>
    /// The beat's own clause for the refused branch the plan took (its must-include), so the repair instruction quotes the
    /// contract the scene was written from rather than a paraphrase (iteration 11).
    /// </summary>
    private static string? RefusedClause(Storylet storylet, string checkId, string? outcomeId)
    {
        foreach (var check in storylet.Checks)
        {
            if (!string.Equals(check.Id, checkId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in check.Outcomes)
            {
                if (outcomeId is not null && !string.Equals(outcome.Id, outcomeId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var clause in outcome.Contract.MustInclude)
                {
                    if (!string.IsNullOrWhiteSpace(clause))
                    {
                        return clause;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The prose gate's last pass: the extraction, its validated facts and discards, the reconciliation (violations,
    /// deviations, rejected facts, contradictions), and the committer's withheld keys. The orchestrator journals and
    /// commits from this state; it never re-extracts after the loop.
    /// </summary>
    private sealed class ProseGateState
    {
        internal ExtractionCallResult Extraction { get; set; } = null!;

        internal IReadOnlyList<ExtractedFact> Facts { get; set; } = [];

        internal IReadOnlyList<ExtractionDiscard> Discards { get; set; } = [];

        internal ReconciliationResult Reconciliation { get; set; } = null!;

        internal IReadOnlyList<string> Withheld { get; set; } = [];

        internal IReadOnlyList<ProseContradiction> Contradictions { get; set; } = [];
    }

    /// <summary>
    /// Granularity narrows the beat's scope; it never changes the story time it consumes (TIME-TEMPO-GRANULARITY section 5).
    /// PlayOut halves the word target so the beat carries one smaller turning point; Collapse compresses the beat's prose.
    /// The clock divisor for PlayOut lives in <see cref="ResolveAdvanceDuration"/>.
    /// </summary>
    /// <summary>
    /// PlayOut cuts the scene into three beats, so one beat advances the clock by a third of the scene. The total story
    /// time for the scene is unchanged - only how it is spread across turns (TIME-TEMPO-GRANULARITY section 5).
    /// </summary>
    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange SliceForGranularity(
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange scene,
        DramaGranularity granularity)
    {
        if (granularity != DramaGranularity.PlayOut)
        {
            return scene;
        }

        var min = scene.Min / 3 < 1 ? 1 : scene.Min / 3;
        var max = scene.Max / 3 < min ? min : scene.Max / 3;
        return new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange(min, max);
    }

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.TempoBounds ApplyGranularity(
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.TempoBounds tempo,
        DramaGranularity granularity)
    {
        switch (granularity)
        {
            case DramaGranularity.PlayOut:
                var target = tempo.WordTarget;
                var min = target.Min / 2 < 1 ? 1 : target.Min / 2;
                var max = target.Max / 2 < min ? min : target.Max / 2;
                return tempo with { WordTarget = new DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.WordRange(min, max) };

            case DramaGranularity.Collapse:
                return tempo with { Mode = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.TempoMode.Summary };

            default:
                return tempo;
        }
    }

    /// <summary>
    /// The scene duration and gap for this beat's clock advance. The clock has to move before storylet selection,
    /// because a world storylet's eligibility reads world.clock.*, so the advance uses the shape of the beat that just
    /// played - exactly as the advance tempo already did - and the setup's opening storylet for the first step.
    /// </summary>
    private static (DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange Scene,
        DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.MinuteRange Gap) ResolveAdvanceDuration(
        IReadOnlyList<DramaStepRecord> committed,
        DramaStepCatalog catalog,
        DramaGranularity granularity)
    {
        for (var i = committed.Count - 1; i >= 0; i--)
        {
            var step = committed[i];
            if (step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission || step.PlanJson is null)
            {
                continue;
            }

            var storyletId = ReadPlanString(step.PlanJson, "storyletId");
            if (storyletId is not null && catalog.TryStorylet(storyletId, out var played))
            {
                return (SliceForGranularity(played.Payload.Duration, granularity), played.Payload.Gap);
            }
        }

        foreach (var id in catalog.Setup.OpeningStoryletIds)
        {
            if (catalog.TryStorylet(id, out var opening))
            {
                return (SliceForGranularity(opening.Payload.Duration, granularity), opening.Payload.Gap);
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "The first step has no previous beat and the scenario setup declares no opening storylet to take a duration "
            + "from; the world advance needs a scene duration.");
    }

    /// <summary>
    /// LIVENESS (2026-11-22): the per-session theme counters as of the last committed beat that journaled them. A refused
    /// ignition writes no fact (it is not a state change), so the refusal count cannot be re-derived from committed state;
    /// it is carried in the ignition report instead, and this reads the most recent report's <c>ignition.counters</c>
    /// subtree. The walk skips a beat with no report (a prologue, or an operator-pinned beat, which never rolls ignition)
    /// and answers <see cref="ThemeCounters.None"/> for a journal written before the counters existed.
    /// </summary>
    private static ThemeCounters ReadPreviousThemeCounters(IReadOnlyList<DramaStepRecord> committed)
    {
        for (var i = committed.Count - 1; i >= 0; i--)
        {
            if (committed[i].Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission)
            {
                continue;
            }

            if (ThemeCounters.ReadFromPlan(committed[i].PlanJson) is { } counters)
            {
                return counters;
            }
        }

        return ThemeCounters.None;
    }

    private static string ResolveAdvanceTempo(IReadOnlyList<DramaStepRecord> committed, DramaStepCatalog catalog)
    {
        for (var i = committed.Count - 1; i >= 0; i--)
        {
            var step = committed[i];
            if (step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission || step.PlanJson is null)
            {
                continue;
            }

            var tempoId = ReadPlanString(step.PlanJson, "tempoId");
            if (tempoId is not null)
            {
                return tempoId;
            }
        }

        foreach (var id in catalog.Setup.OpeningStoryletIds)
        {
            if (catalog.TryStorylet(id, out var storylet))
            {
                return storylet.Payload.Tempo;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            "The first step has no previous beat tempo and the scenario setup declares no opening storylet to take it "
            + "from; the world advance needs a TempoBounds.");
    }

    /// <summary>
    /// T-S2-43: true when an arc instance is new or its described state changed, so <c>DramaArcRecognized</c> reports
    /// recognition rather than repeating every known arc on every step.
    /// </summary>
    private static bool ArcChanged(IReadOnlyList<ArcInstance> previous, ArcInstance current)
    {
        foreach (var old in previous)
        {
            if (!string.Equals(old.InstanceId, current.InstanceId, StringComparison.Ordinal))
            {
                continue;
            }

            if (old.Episode != current.Episode
                || !string.Equals(old.Basin, current.Basin, StringComparison.Ordinal)
                || !SameMap(old.Bindings, current.Bindings)
                || !SameMap(old.Milestones, current.Milestones))
            {
                return true;
            }

            return false;
        }

        return true;
    }

    private static bool SameMap(
        IReadOnlyDictionary<string, string> left,
        IReadOnlyDictionary<string, string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !string.Equals(pair.Value, value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-185 (2026-12-04): the storylets the manager filtered out before any proposal, distinct and in journal order.
    /// These are the exclusion set a re-selection must carry, so a beat the manager blocked can never be drawn by the
    /// fallback (session `3027399c` step 5 committed `act.hold` while journaling `act.hold@privacy`).
    /// </summary>
    internal static IReadOnlyList<string> ManagerBlockedIds(AgentTurn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (turn.Blocked is not { Count: > 0 } blocked)
        {
            return [];
        }

        var ids = new List<string>(blocked.Count);
        foreach (var entry in blocked)
        {
            if (!ids.Contains(entry.StoryletId, StringComparer.Ordinal))
            {
                ids.Add(entry.StoryletId);
            }
        }

        return ids;
    }

    /// <summary>
    /// D-168 (2026-12-04, operator: "journal the full ignition report on every beat"): a re-selection (the director's
    /// pick or a veto exclusion) builds a fresh result and can drop the ignition report the first pass computed for the
    /// SAME state. The theme model is state-based, not candidate-based, so the baseline's report is the beat's report;
    /// the resolved result keeps its own when it has one, and inherits the baseline's otherwise.
    /// </summary>
    internal static SelectionResult WithIgnition(SelectionResult resolved, SelectionResult baseline) =>
        resolved with
        {
            Ignition = resolved.Ignition ?? baseline.Ignition,
            // D-184 (2026-12-04, session 3027399c steps 3/4/7): a re-selection is PINNED, and a pinned pass does not roll
            // ignition (StoryletSelector.ApplyThemes returns IgnitionOutcome.None), so it returns an EMPTY effects list Ã¢â‚¬â€
            // never null. The `??` therefore kept the empty list and dropped the baseline's `theme-ignited` and
            // `theme-window` effects: the step journaled a theme as ignited while its fact never committed, so the theme
            // was never live (exhibitionism at step 3, fling at step 4, exhibitionism again at step 7). The baseline's
            // effects ARE this beat's effects whenever the resolved pass produced none.
            IgnitionEffects = resolved.IgnitionEffects is { Count: > 0 }
                ? resolved.IgnitionEffects
                : baseline.IgnitionEffects,
            SceneCondition = resolved.SceneCondition ?? baseline.SceneCondition,
            // D-142 §10.10 (2026-12-13, session 52e13422 steps 12-15): a manager pick is a re-selection with a fresh
            // SelectionResult. A pinned pass has no budget of its own, so carrying only ignition/effects/condition left
            // every re-selected act plan with `budget: null`; the brief's act budget could then not promote its finish
            // or own the beat. The baseline computed the same beat's budget from the SAME committed state, so preserve
            // it when the re-selection produced none. A re-selection that computed its own record still wins.
            Budget = resolved.Budget ?? baseline.Budget,
            // D-444: a manager re-selection is pinned and skips the thread pass; the baseline's pass is the one that
            // shaped the manager's pool, so it is the report the plan and inspect page need.
            Thread = resolved.Thread ?? baseline.Thread,
        };

    /// <summary>
    /// THE BEATS JUST PLAYED (D-048/D-049, 2026-11-26): each committed beat's act kind and the role names it bound,
    /// oldest first, over the timeframe's history window. This is the run the alternation cap and the husband rotation
    /// read; before it existed, selection received only a bag of tags and a tension number, so "eight ladder beats in a
    /// row" and "the husband has not been on the page for twenty beats" were invisible to the director.
    /// </summary>
    private static IReadOnlyList<RecentBeat> BuildRecentBeats(
        IReadOnlyList<DramaStepRecord> committed,
        DramaStepCatalog catalog)
    {
        var recent = new List<RecentBeat>();
        var limit = catalog.Timeframe.HistoryWindow.Steps;
        for (var i = committed.Count - 1; i >= 0 && recent.Count < limit; i--)
        {
            var step = committed[i];
            if (step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission || step.PlanJson is null)
            {
                continue;
            }

            var storyletId = ReadPlanString(step.PlanJson, "storyletId");
            if (storyletId is null)
            {
                continue;
            }

            string? kind = null;
            string? initiatorRole = null;
            if (catalog.TryStorylet(storyletId, out var storylet))
            {
                kind = SceneThread.KindOf(storylet);
                initiatorRole = storylet.Payload.Initiator?.Role;
            }

            recent.Add(new RecentBeat(
                storyletId,
                kind,
                ReadPlanBindingRoles(step.PlanJson),
                step.StepIndex,
                initiatorRole));
        }

        // Collected newest-first for the walk; the passes read the TAIL as the most recent beat.
        recent.Reverse();
        return recent;
    }

    /// <summary>The role names a committed plan bound (<c>roleBindings</c>' keys), or empty when it bound none.</summary>
    private static IReadOnlyList<string> ReadPlanBindingRoles(string planJson)
    {
        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("roleBindings", out var bindings)
            || bindings.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        var roles = new List<string>();
        foreach (var binding in bindings.EnumerateObject())
        {
            if (binding.Value.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(binding.Value.GetString()))
            {
                roles.Add(binding.Name);
            }
        }

        return roles;
    }

    /// <summary>
    /// D-168 (2026-12-07, session efa0d961): the agents who already had a turn in the current round. The round is the
    /// run of committed beats since the last ENCOUNTER (the scheduler's own rule); it resets when every principal has
    /// acted. A world beat (no agent direction) ends the round.
    /// <para>
    /// D-223 (2026-12-07, session 4b3599b7): the round is keyed to the <see cref="EncounterIdentity.Epoch"/> the plan
    /// records, never to the BOUND pair's <c>brief.sceneNumber</c>. Before this, a closed pair's plan carried the last
    /// encounter's number (1) while the live context carried 0, so the first walk-back step after a close was always
    /// "another scene" and the round emptied itself: one agent's approach then played every beat for 22 beats. A plan
    /// written before the identity existed carries no epoch: it does not break the run, and its agent still counts for
    /// the current round, so a legacy beat can never let an agent repeat Ã¢â‚¬â€ the pre-D-223 journals keep a workable round.
    /// </para>
    /// </summary>
    internal static IReadOnlySet<string> RoundActedAgents(
        IReadOnlyList<DramaStepRecord> committed,
        EncounterIdentity? encounter)
    {
        var encounterEpoch = encounter is null ? 0 : encounter.Epoch;

        var acted = new HashSet<string>(StringComparer.Ordinal);
        for (var i = committed.Count - 1; i >= 0; i--)
        {
            var step = committed[i];
            if (step.Kind == DramaStepKind.CastAdmission)
            {
                continue;
            }

            if (step.Kind == DramaStepKind.Genesis || step.PlanJson is null)
            {
                break;
            }

            var plannedEpoch = ReadPlanEncounterEpoch(step.PlanJson);
            if (plannedEpoch is { } epoch && epoch != encounterEpoch)
            {
                break;
            }

            var chosen = ReadPlanNestedString(step.PlanJson, "agentDirection", "chosenAgentId");
            if (string.IsNullOrWhiteSpace(chosen))
            {
                break;
            }

            if (!acted.Add(chosen))
            {
                break;
            }

            if (acted.Count >= 3)
            {
                acted.Clear();
                break;
            }
        }

        return acted;
    }

    /// <summary>D-223: the encounter epoch a committed plan recorded, or null for a plan written before the identity.</summary>
    private static int? ReadPlanEncounterEpoch(string planJson)
    {
        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("encounter", out var node)
            || node.ValueKind != JsonValueKind.Object
            || !node.TryGetProperty("epoch", out var epoch)
            || epoch.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return epoch.GetInt32();
    }

    /// <summary>
    /// 2026-12-07 (session efa0d961) narrowed by D-260 (2026-12-08, operator ruling): the display FAMILIES the wife has
    /// already shown since the last scene close. The display is the invitation (ENCOUNTER-MODEL-ONE-PAGE: WarmUp = the
    /// cover/seduction, Open = the acts); the per-`what` fact stops a family repeating, and a different family may show
    /// again in the same encounter. The reading is one place (<see cref="DisplayFamilies.ConsumedThisEncounter"/>) so the
    /// selector, the director and this orchestrator cannot disagree about what "already displayed" means.
    /// </summary>
    internal static IReadOnlySet<string> DisplayConsumedThisEncounter(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents)
    {
        var wife = agents.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoleNames.Wife, StringComparison.Ordinal));

        return DisplayFamilies.ConsumedThisEncounter(facts, wife?.AgentId);
    }

    private static string? ReadPlanNestedString(string planJson, string parent, string property)
    {
        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty(parent, out var node)
            || node.ValueKind != JsonValueKind.Object
            || !node.TryGetProperty(property, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }

    private static int? ReadPlanNestedInt(string planJson, string parent, string property)
    {
        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty(parent, out var node)
            || node.ValueKind != JsonValueKind.Object
            || !node.TryGetProperty(property, out var value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetInt32(out var number))
        {
            return null;
        }

        return number;
    }

    private static RecentBeatWindow BuildRecentWindow(IReadOnlyList<DramaStepRecord> committed, DramaStepCatalog catalog)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);
        var tension = 0m;
        var considered = 0;
        var limit = catalog.Timeframe.HistoryWindow.Steps;

        for (var i = committed.Count - 1; i >= 0 && considered < limit; i--)
        {
            var step = committed[i];
            if (step.Kind is DramaStepKind.Genesis or DramaStepKind.CastAdmission || step.PlanJson is null)
            {
                continue;
            }

            considered++;
            var storyletId = ReadPlanString(step.PlanJson, "storyletId");
            if (storyletId is not null && catalog.TryStorylet(storyletId, out var storylet))
            {
                foreach (var tag in storylet.Payload.Tags)
                {
                    tags.Add(tag);
                }
            }

            tension += ReadDrawnSalience(step.EligibilityJson);
        }

        return new RecentBeatWindow(tension, tags);
    }

    private static string? ReadPlanString(string planJson, string property)
    {
        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (document.RootElement.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    private static decimal ReadDrawnSalience(string? eligibilityJson)
    {
        if (eligibilityJson is null)
        {
            return 0m;
        }

        using var document = JsonDocument.Parse(eligibilityJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return 0m;
        }

        if (!root.TryGetProperty("drawn", out var drawn) || drawn.ValueKind != JsonValueKind.String)
        {
            return 0m;
        }

        var drawnId = drawn.GetString();
        if (drawnId is null || !root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array)
        {
            return 0m;
        }

        foreach (var candidate in candidates.EnumerateArray())
        {
            if (candidate.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (!candidate.TryGetProperty("storyletId", out var storyletId) || storyletId.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            if (!string.Equals(storyletId.GetString(), drawnId, StringComparison.Ordinal))
            {
                continue;
            }

            if (candidate.TryGetProperty("salience", out var salience) && salience.ValueKind == JsonValueKind.Number)
            {
                return salience.GetDecimal();
            }

            return 0m;
        }

        return 0m;
    }

    private static long NextIndex(DramaState state, string stream)
    {
        if (state.Rng.TryGetValue(stream, out var next))
        {
            return next;
        }

        return 0;
    }

    private static Func<string> CreateFactIdSequence(int stepIndex)
    {
        var next = 0;
        return () =>
        {
            next++;
            return $"f{stepIndex}:{next}";
        };
    }

    /// <summary>
    /// STEP 11: the families of the themes that are live at this beat, read from the committed facts exactly as the
    /// selector's ignition pass reads them. The chooser never opens the catalog itself: it receives this list and the
    /// per-family role set below, which is what "does a live theme have something to do here" is answered from.
    /// </summary>
    private static IReadOnlyList<string> LiveThemeFamilies(DramaState state, int stepIndex)
    {
        var families = new List<string>();
        var themeState = ThemeIgnition.Read(state.Facts, stepIndex, []);
        foreach (var live in themeState.Live)
        {
            families.Add(live.Theme);
        }

        return families;
    }

    /// <summary>
    /// STEP 11: for each theme family the pack authors acts for, the role names those acts bind Ã¢â‚¬â€ the union, so "the
    /// exhibitionism family needs wife, other and husband" is read from the content the family's acts declare rather
    /// than from a table in code. One read per beat; a family with no act is simply absent.
    /// </summary>
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ThemeActRoles(DramaStepCatalog catalog)
    {
        var roles = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        var seen = new SortedDictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var entry in catalog.Storylets)
        {
            var payload = entry.Payload;
            if (payload.ThemeClass is null)
            {
                continue;
            }

            foreach (var tag in payload.Tags)
            {
                if (!tag.StartsWith(ThemeArc.FamilyTagPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var family = tag[ThemeArc.FamilyTagPrefix.Length..];
                if (!roles.TryGetValue(family, out var familyRoles))
                {
                    familyRoles = [];
                    roles[family] = familyRoles;
                    seen[family] = new HashSet<string>(StringComparer.Ordinal);
                }

                foreach (var role in payload.Roles)
                {
                    if (seen[family].Add(role.Name))
                    {
                        familyRoles.Add(role.Name);
                    }
                }
            }
        }

        var mapped = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var pair in roles)
        {
            mapped[pair.Key] = pair.Value;
        }

        return mapped;
    }

    /// <summary>
    /// STEP 11: each activity's last chooser verdict this session, read from the committed plans. It is what novelty is
    /// scored from Ã¢â‚¬â€ a read of what the journal already decided, never a second derivation Ã¢â‚¬â€ and it is also what tells a
    /// skip whether it is the first one (only the first writes a fact).
    /// </summary>
    private static IReadOnlyDictionary<string, ArenaVerdict> PriorArenaVerdicts(IReadOnlyList<DramaStepRecord> steps)
    {
        var prior = new SortedDictionary<string, ArenaVerdict>(StringComparer.Ordinal);
        foreach (var step in steps)
        {
            if (string.IsNullOrWhiteSpace(step.PlanJson))
            {
                continue;
            }

            using var document = JsonDocument.Parse(step.PlanJson);
            if (!document.RootElement.TryGetProperty("arenaChoice", out var choice)
                || choice.ValueKind != JsonValueKind.Object
                || !choice.TryGetProperty("card", out var card)
                || card.ValueKind != JsonValueKind.Object
                || !card.TryGetProperty("activityId", out var activityId)
                || !card.TryGetProperty("verdict", out var verdict)
                || activityId.ValueKind != JsonValueKind.String
                || verdict.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            if (activityId.GetString() is { Length: > 0 } id
                && Enum.TryParse<ArenaVerdict>(verdict.GetString(), ignoreCase: false, out var parsed))
            {
                prior[id] = parsed;
            }
        }

        return prior;
    }

    private async Task JournalFailureAsync(
        DramaSessionRecord session,
        StepAttempt journal,
        string code,
        string message,
        CancellationToken cancellationToken)
    {
        if (journal.Journaled)
        {
            return;
        }

        journal.Journaled = true;

        // B12.4 (2026-11-26, session f04216cc): A FAILED STEP STORES NO PROSE. The measured failure wrote 5,304 characters into
        // RendersJson with an empty FactsJson, so the transcript carried a beat that never happened - and the operator's log
        // calls it out as a trap for anything that reads the transcript. The guarantee is enforced here, at the one place every
        // failure path passes through, rather than trusted to each caller.
        journal.RendersJson = null;

        var step = new DramaStepRecord(
            journal.StepId,
            session.SessionId,
            journal.StepIndex,
            journal.Attempt,
            DramaStepStatus.Failed,
            journal.Kind,
            null,
            journal.InputJson,
            journal.Plan is null ? null : Serialize(journal.Plan),
            journal.IntentionsJson,
            journal.EligibilityJson,
            Serialize(journal.Draws),
            journal.RendersJson,
            journal.VerificationJson,
            journal.FactsJson,
            journal.DeltasJson,
            journal.ClockStart,
            journal.ClockEnd,
            journal.StateHashBefore,
            null,
            Serialize(new { code, message, stage = journal.Stage }),
            null,
            DateTime.UtcNow);

        if (journal.Calls.Count > 0)
        {
            await _journal.AppendLlmCallsAsync(session.SessionId, journal.Calls, cancellationToken);
        }

        await _journal.AppendStepAsync(step, [], cancellationToken);

        await _debugEvents.WriteAsync(
            DramaDebugEvents.StepFailedEvent(
                session.SessionId,
                journal.StepId,
                journal.StepIndex,
                code,
                message,
                journal.Stage),
            cancellationToken);
    }

    private async Task<DramaSessionRecord> RequireSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        }

        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{sessionId}' does not exist; create the session header and accept genesis first.");
        }

        return session;
    }

    private static DramaStepRecord? LastNonAdmissionStep(IReadOnlyList<DramaStepRecord> committedSteps)
    {
        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            if (committedSteps[i].Kind != DramaStepKind.CastAdmission)
            {
                return committedSteps[i];
            }
        }

        return null;
    }

    /// <summary>
    /// B-193 section 8.2 / D-527 Slice 6C: the selected preset lines for every agent, from the accepted genesis seed
    /// plus any committed <see cref="DramaStepKind.CastAdmission"/> steps at or before
    /// <paramref name="targetStepIndex"/>, resolved through the pinned <c>CharacterPreset</c> descriptions. A session
    /// takes no step without an accepted seed (I-19), and a missing preset description is <c>DRAMA-CFG-001</c>.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> LoadPresetNotesAsync(
        DramaSessionRecord session,
        DramaStepCatalog catalog,
        IReadOnlyList<DramaStepRecord> committedSteps,
        int targetStepIndex,
        CancellationToken cancellationToken)
    {
        var baseNotes = GenesisPresetNotes.Build(
            await RequireAcceptedSeedAsync(session, cancellationToken),
            catalog.PresetDescriptions);
        var admissions = DramaStepCatalogBuilder.ExtractCastAdmissions(committedSteps);
        if (admissions.Count == 0)
        {
            return baseNotes;
        }

        var notes = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var pair in baseNotes)
        {
            notes[pair.Key] = pair.Value;
        }

        var applicable = new List<(int StepIndex, CastAdmissionDelta Admission)>();
        foreach (var entry in admissions)
        {
            if (entry.StepIndex <= targetStepIndex)
            {
                applicable.Add(entry);
            }
        }

        applicable.Sort((left, right) => left.StepIndex.CompareTo(right.StepIndex));
        foreach (var entry in applicable)
        {
            foreach (var pair in entry.Admission.AddedPresetRefs)
            {
                var lines = new List<string>(3)
                {
                    FormatPresetNoteLine("Personality", pair.Value.Personality, catalog.PresetDescriptions),
                    FormatPresetNoteLine("Sexual self", pair.Value.SexualSelf, catalog.PresetDescriptions),
                };
                if (pair.Value.Circumstance is { } circumstanceId)
                {
                    lines.Add(FormatPresetNoteLine("Circumstance", circumstanceId, catalog.PresetDescriptions));
                }

                notes[pair.Key] = lines;
            }
        }

        return notes;
    }

    private static string FormatPresetNoteLine(
        string label,
        string presetId,
        IReadOnlyDictionary<string, string> presetDescriptions)
    {
        if (!presetDescriptions.TryGetValue(presetId, out var description))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.CharacterPreset}', EntryId='{presetId}'. The "
                + "SELF and scene prompts state the selected preset and need its pinned description (B-193 section 8.2).");
        }

        var text = description.Trim();
        return text.Length == 0
            ? label + " (" + presetId + ")"
            : label + " (" + presetId + "): " + text;
    }

    /// <summary>
    /// D-437 (§0 ruling 11, amended 2026-12-18) / D-527 Slice 6C: the per-agent speech session — the effective profile
    /// and the operator's per-axis baseline pins — folded across the accepted genesis seed and every committed
    /// <see cref="DramaStepKind.CastAdmission"/> step at or before <paramref name="targetStepIndex"/>.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, SpeechSessionPin>> LoadSpeechSessionAsync(
        DramaSessionRecord session,
        IReadOnlyList<DramaStepRecord> committedSteps,
        int targetStepIndex,
        CancellationToken cancellationToken)
    {
        var basePins = SpeechSessionOf(await RequireAcceptedSeedAsync(session, cancellationToken));
        var admissions = DramaStepCatalogBuilder.ExtractCastAdmissions(committedSteps);
        if (admissions.Count == 0)
        {
            return basePins;
        }

        var pins = new SortedDictionary<string, SpeechSessionPin>(StringComparer.Ordinal);
        foreach (var pair in basePins)
        {
            pins[pair.Key] = pair.Value;
        }

        var applicable = new List<(int StepIndex, CastAdmissionDelta Admission)>();
        foreach (var entry in admissions)
        {
            if (entry.StepIndex <= targetStepIndex)
            {
                applicable.Add(entry);
            }
        }

        applicable.Sort((left, right) => left.StepIndex.CompareTo(right.StepIndex));
        foreach (var entry in applicable)
        {
            var admission = entry.Admission;
            var agentIds = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var key in admission.AddedSpeechProfiles.Keys)
            {
                agentIds.Add(key);
            }

            if (admission.AddedSpeechPins is not null)
            {
                foreach (var key in admission.AddedSpeechPins.Keys)
                {
                    agentIds.Add(key);
                }
            }

            foreach (var agentId in agentIds)
            {
                admission.AddedSpeechProfiles.TryGetValue(agentId, out var profile);
                CastAdmissionSpeechPin? speechPin = null;
                if (admission.AddedSpeechPins is not null)
                {
                    admission.AddedSpeechPins.TryGetValue(agentId, out speechPin);
                }

                SpeechAdoration? adoration = null;
                if (speechPin is not null && !string.IsNullOrWhiteSpace(speechPin.Adoration))
                {
                    if (!Enum.TryParse<SpeechAdoration>(speechPin.Adoration, ignoreCase: false, out var parsedAdoration))
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-JRN-001",
                            $"CastAdmission step {entry.StepIndex} records invalid SpeechAdoration pin "
                            + $"'{speechPin.Adoration}' for agent '{agentId}' (DRAMA-JRN-001).");
                    }

                    adoration = parsedAdoration;
                }

                SpeechHusbandReference? husbandReference = null;
                if (speechPin is not null && !string.IsNullOrWhiteSpace(speechPin.HusbandReference))
                {
                    if (!Enum.TryParse<SpeechHusbandReference>(
                        speechPin.HusbandReference,
                        ignoreCase: false,
                        out var parsedHusbandRef))
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-JRN-001",
                            $"CastAdmission step {entry.StepIndex} records invalid SpeechHusbandReference pin "
                            + $"'{speechPin.HusbandReference}' for agent '{agentId}' (DRAMA-JRN-001).");
                    }

                    husbandReference = parsedHusbandRef;
                }

                pins[agentId] = new SpeechSessionPin(
                    profile,
                    speechPin?.Vocal,
                    speechPin?.Explicit,
                    adoration,
                    husbandReference);
            }
        }

        return pins;
    }

    private static IReadOnlyDictionary<string, SpeechSessionPin> SpeechSessionOf(GenesisSeed seed)
    {
        var pins = new SortedDictionary<string, SpeechSessionPin>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            if (agent.SpeechProfile is { } profile
                || agent.SpeechVocal is not null
                || agent.SpeechExplicit is not null
                || agent.SpeechAdoration is not null
                || agent.SpeechHusbandReference is not null)
            {
                pins[agent.AgentId] = new SpeechSessionPin(
                    agent.SpeechProfile,
                    agent.SpeechVocal,
                    agent.SpeechExplicit,
                    agent.SpeechAdoration,
                    agent.SpeechHusbandReference);
            }
        }

        return pins;
    }

    /// <summary>One agent's per-session speech truth: the effective profile and the operator's per-axis baseline pins.</summary>
    internal sealed record SpeechSessionPin(
        SpeechProfile? Profile,
        int? Vocal,
        int? Explicit,
        SpeechAdoration? Adoration,
        SpeechHusbandReference? HusbandReference);

    private async Task<GenesisSeed> RequireAcceptedSeedAsync(
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        var record = await _sessions.GetSeedAsync(session.SessionId, cancellationToken);
        if (record is null)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{session.SessionId}' has no genesis seed; the step prompt states the seed's preset selection "
                + "(B-193 section 8.2, I-19).");
        }

        if (record.Status != GenesisSeedStatus.Accepted)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Session '{session.SessionId}' has a genesis seed in status {record.Status}; a step needs an accepted seed "
                + "(I-19).");
        }

        var seed = JsonSerializer.Deserialize<GenesisSeed>(record.SeedJson, DramaJson.Options);
        if (seed is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has an unreadable GenesisSeed JSON.");
        }

        return seed;
    }

    private static void RequirePlayable(DramaSessionRecord session)
    {
        switch (session.Status)
        {
            case DramaSessionStatus.Ready:
            case DramaSessionStatus.Running:
                return;
            case DramaSessionStatus.Genesis:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' is still in Genesis; no step can play before its genesis seed is accepted (I-19).");
            case DramaSessionStatus.Completed:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' is Completed; there is no next step.");
            case DramaSessionStatus.Failed:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' is Failed; it cannot play a step.");
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has unknown status '{session.Status}'.");
        }
    }

    private async Task<DramaState> LoadHeadAsync(DramaSessionRecord session, CancellationToken cancellationToken)
    {
        if (session.HeadStepIndex < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no committed head step; accept genesis before playing a step (I-19).");
        }

        var head = await _journal.LoadHeadAsync(session.SessionId, cancellationToken);
        if (head is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no state snapshot; step 0 must commit one before any step plays.");
        }

        DramaState state;
        if (head.Snapshot.StepIndex == session.HeadStepIndex && head.DeltasSinceSnapshot.Count == 0)
        {
            var snapshotState = JsonSerializer.Deserialize<DramaState>(head.Snapshot.StateJson, DramaJson.Options);
            if (snapshotState is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has an unreadable head state snapshot.");
            }

            state = snapshotState.NormaliseFactArgs();
        }
        else
        {
            // T-S2-40: the snapshot is behind the head (snapshotEveryK > 1), so replay rebuilds the head from the deltas.
            var replay = await _replayer.ReplayToAsync(session.SessionId, session.HeadStepIndex, cancellationToken);
            state = replay.State;
        }

        if (!string.Equals(state.SessionId, session.SessionId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' loaded a head state belonging to session '{state.SessionId}'.");
        }

        var headHash = StateHasher.Compute(state);
        if (session.HeadStateHash is not null
            && !string.Equals(headHash, session.HeadStateHash, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{session.SessionId}' records head state hash {session.HeadStateHash} at step "
                + $"{session.HeadStepIndex} but its journal recomputes {headHash}; the journal was tampered with "
                + "(DRAMA-JRN-001).");
        }

        return state;
    }

    private async Task<int> NextAttemptAsync(string sessionId, int stepIndex, CancellationToken cancellationToken)
    {
        var steps = await _journal.LoadStepsAsync(sessionId, cancellationToken);
        var attempt = 0;
        foreach (var step in steps)
        {
            if (step.StepIndex == stepIndex && step.Attempt > attempt)
            {
                attempt = step.Attempt;
            }
        }

        return attempt + 1;
    }

    private static SessionSettings ParseSettings(DramaSessionRecord session)
    {
        SessionSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
        }
        catch (JsonException ex) when (ex.Path is { } path
            && (path == "$.agentControl" || path.StartsWith("$.agentControl.", StringComparison.Ordinal)
                || path.StartsWith("$.agentControl[", StringComparison.Ordinal)))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002", $"Session '{session.SessionId}' has invalid SessionSettings {ex.Path}: {ex.Message}");
        }

        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no valid SessionSettings JSON.");
        }

        return settings;
    }

    private static string BuildStepId(string sessionId, int stepIndex, int attempt)
        => $"{sessionId}:step:{stepIndex}:{attempt}";

    private static string BuildInputJson(DramaStepRequest request, DramaGranularity granularity)
        => JsonSerializer.Serialize(new
        {
            kind = InputKind(request),
            operatorPositions = request.OperatorPositions,
            pickedStoryletId = request.PickedStoryletId,
            granularity = granularity.ToString(),
            // ENDINGS ARE OFFERED, NOT FORCED: durable evidence that this step was the operator taking the ending, so
            // the transcript/analyser never has to infer it from a closing's position alone.
            endSession = request.EndSession,
        }, DramaJson.Options);

    private static string InputKind(DramaStepRequest request)
    {
        if (request.EndSession)
        {
            return "EndSession";
        }

        if (request.PickedStoryletId is not null)
        {
            return "PickedStorylet";
        }

        if (request.OperatorPositions.Count > 0)
        {
            return "OperatorAgentAction";
        }

        return "Continue";
    }

    private static string? CompletionJson(Completion? completion)
    {
        if (completion is null)
        {
            return null;
        }

        return JsonSerializer.Serialize(completion, DramaJson.Options);
    }

    private static bool IsStepFailureCode(string code)
        => code is "DRAMA-SEL-001" or "DRAMA-BUD-001" or "DRAMA-FMT-001" or "DRAMA-VER-001" or "DRAMA-EXT-001"
            or "DRAMA-BND-001" or "DRAMA-CEL-003" or "DRAMA-PRO-001";

    /// <summary>The Opening beats already committed: the prologue's run, used only for its safety diagnostic.</summary>
    private static int CountOpeningBeats(IReadOnlyList<DramaStepRecord> committedSteps)
    {
        var beats = 0;
        foreach (var step in committedSteps)
        {
            if (step.Kind == DramaStepKind.Opening)
            {
                beats++;
            }
        }

        return beats;
    }

    /// <summary>
    /// A normal step selects only situations; a storylet that declares <c>closesBasins</c> is a closing storylet and is
    /// played only when completion scheduled it (stage 2 passes the scheduled id). This is the one eligibility rule the
    /// selector cannot express itself, because it keeps no completion state. The derived prologue is excluded too: it is
    /// scheduled as step 1 and is never a candidate for ordinary play.
    /// </summary>
    /// <summary>
    /// Adds an explicitly picked closing storylet to a Moment step's candidates: a resolved arc's closing beat may be
    /// played narratively while the session continues, and playing it as a Moment never schedules story completion.
    /// Closed storylets that were NOT picked stay out, so ordinary play can never drift into an ending.
    /// </summary>
    private static IReadOnlyList<StoryletEntry> IncludePickedClosing(
        DramaStepCatalog catalog,
        IReadOnlyList<StoryletEntry> candidates,
        string picked)
    {
        foreach (var entry in catalog.Storylets)
        {
            if (string.Equals(entry.Id, picked, StringComparison.Ordinal)
                && entry.Payload.ClosesBasins is { Count: > 0 })
            {
                foreach (var existing in candidates)
                {
                    if (string.Equals(existing.Id, picked, StringComparison.Ordinal))
                    {
                        return candidates;
                    }
                }

                var extended = new List<StoryletEntry>(candidates) { entry };
                return extended;
            }
        }

        return candidates;
    }

    private static IReadOnlyList<StoryletEntry> SelectableStorylets(
        IReadOnlyList<StoryletEntry> storylets,
        string prologueStoryletId)
    {
        var result = new List<StoryletEntry>(storylets.Count);
        foreach (var entry in storylets)
        {
            if (string.Equals(entry.Id, prologueStoryletId, StringComparison.Ordinal))
            {
                continue;
            }

            if (entry.Payload.ClosesBasins is null || entry.Payload.ClosesBasins.Count == 0)
            {
                result.Add(entry);
            }
        }

        return result;
    }

    private async Task EmitAsync(
        string sessionId,
        string stepId,
        string eventKind,
        string severity,
        string summary,
        object metadata,
        CancellationToken cancellationToken)
    {
        await _debugEvents.WriteAsync(
            new RolePlayDebugEventRecord
            {
                SessionId = sessionId,
                CorrelationId = stepId,
                EventKind = eventKind,
                Severity = severity,
                Summary = summary,
                MetadataJson = JsonSerializer.Serialize(metadata, DramaJson.Options),
            },
            cancellationToken);
    }

    /// <summary>
    /// D-276 (2026-12-09): the modifier/mode facts for this beat. One <c>modifier-live</c> per live modifier and one
    /// <c>mode</c> when the reawakening has armed - the same readings <see cref="SituationModifiers"/> and
    /// <see cref="SituationModes"/> define, never a second copy. The wife's landed rungs are the session's committed
    /// <c>intimacy-step</c> count.
    /// </summary>
    /// <summary>
    /// D-315 (2026-12-11, session 52b3225c step 17): the places the plan's arriving agents came FROM before this beat.
    /// A movement beat's page may open at its departure (the follow opened in the den before the walk out to the garden);
    /// the verifier uses this to tell a movement's origin from a location drift.
    /// </summary>
    private static IReadOnlyList<string> DepartureLocationIds(StepPlan plan, StoryletEntry storylet, DramaState state)
    {
        // D-346 (2026-12-13, session fd688454 step 10): a MOVEMENT BEAT is not judged by where its page opens. The follow beat
        // moves the husband through the hall to the pair, and its page named the hot tub in passing; the opening-place check
        // called that a drift and killed the step three passes. The departure list now includes the agents the storylet's own
        // move effects move, so the verifier knows the beat is a move and does not judge its opening place.
        var movers = new List<string>(plan.ArrivedAgentIds);
        foreach (var effect in storylet.Payload.Effects)
        {
            foreach (var marker in new[] { "move_to('", "move('" })
            {
                var from = effect.IndexOf(marker, StringComparison.Ordinal);
                if (from < 0)
                {
                    continue;
                }

                var start = from + marker.Length;
                var end = effect.IndexOf('\'', start);
                if (end > start)
                {
                    var agentId = effect.Substring(start, end - start);
                    if (!movers.Contains(agentId, StringComparer.Ordinal))
                    {
                        movers.Add(agentId);
                    }
                }
            }
        }

        if (movers.Count == 0)
        {
            return [];
        }

        var result = new List<string>(movers.Count);
        foreach (var agentId in movers)
        {
            if (state.Agents.TryGetValue(agentId, out var agent)
                && !string.IsNullOrWhiteSpace(agent.LocationId)
                && !result.Contains(agent.LocationId, StringComparer.Ordinal))
            {
                result.Add(agent.LocationId);
            }
        }

        return result;
    }

    private static IReadOnlyList<string> SituationEffectsFor(
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<Fact> facts)
    {
        var wife = agents.FirstOrDefault(agent => string.Equals(agent.Role, DramaRoleNames.Wife, StringComparison.Ordinal));
        var husband = agents.FirstOrDefault(agent => string.Equals(agent.Role, DramaRoleNames.Husband, StringComparison.Ordinal));
        var effects = new List<string>();

        if (wife is not null
            && SituationModifiers.Exhibitionism(Dimension(wife, "disposition.exhibitionism"), Dimension(wife, "affect.thrill")))
        {
            effects.Add("fact('modifier-live', {family: 'exhibitionism'}, channel: 'Private')");
        }

        if (husband is not null)
        {
            var frame = SituationModifiers.Consent(
                Dimension(husband, "disposition.compersion"),
                Dimension(husband, "disposition.humiliation"));
            if (frame == ConsentFrame.Stag)
            {
                effects.Add("fact('modifier-live', {family: 'stag'}, channel: 'Private')");
            }
            else if (frame == ConsentFrame.Cuckold)
            {
                effects.Add("fact('modifier-live', {family: 'cuckold'}, channel: 'Private')");
            }
        }

        if (wife is not null)
        {
            var landed = 0;
            foreach (var fact in facts)
            {
                if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal))
                {
                    landed++;
                }
            }

            if (SituationModes.WifeReawakening(
                Dimension(wife, "affect.arousal"),
                Dimension(wife, "affect.thrill"),
                Dimension(wife, "disposition.standards"),
                landed))
            {
                effects.Add("fact('mode', {name: 'wife-reawakening'}, channel: 'Private')");
            }
        }

        return effects;
    }

    /// <summary>Read a required seeded dimension on an agent.</summary>
    private static decimal Dimension(AgentRuntime agent, string path)
        => RequiredDimension.Read(agent.Dims, path, $"Situation state for role '{agent.Role}' agent '{agent.AgentId}'");
    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, DramaJson.Options);

    /// <summary>
    /// The step's verification record: the attempts, the extraction (its discards and an unusable answer), the
    /// reconciliation (violations, deviations, rejected facts, withheld outcomes), the named presence rejections
    /// (ARCHITECTURE-V2 section 16.1 rule 4) and any guard deviation the commit produced (rule 6). One shape for both the
    /// failure path (no commit, so no rejections) and the committed path, so a reader never has to guess which record it
    /// holds.
    /// </summary>
    private static string SerializeReconciliation(
        IReadOnlyList<VerificationRecord> attempts,
        ExtractionCallResult extraction,
        IReadOnlyList<ExtractionDiscard> discards,
        ReconciliationResult reconciliation,
        IReadOnlyList<string> withheldOutcomes,
        IReadOnlyList<PresenceRejection>? presenceRejections,
        IReadOnlyList<ProseDeviation>? extraDeviations = null,
        string? verificationProfile = null,
        int settingsRevision = 0)
    {
        var deviations = new List<ProseDeviation>(reconciliation.Deviations);
        if (extraDeviations is not null)
        {
            deviations.AddRange(extraDeviations);
        }

        return Serialize(new
        {
            attempts,
            // GROK-PROSE-FIRST (2026-12-28): the effective verification profile and the session-settings revision this
            // step captured, so journal/replay can name which policy accepted or rejected the beat.
            verificationProfile,
            settingsRevision,
            extraction = new
            {
                discarded = discards,
                unusable = extraction.Unusable,
            },
            reconciliation = new
            {
                violations = reconciliation.Violations,
                deviations,
                rejected = reconciliation.Rejected,
                withheldOutcomes,
            },
            presenceRejections,
        });
    }

    /// <summary>The mutable journal row a step fills in as its stages execute, so a failure can journal what it has.</summary>
    private sealed class StepAttempt
    {
        public StepAttempt(
            string stepId,
            int stepIndex,
            int attempt,
            DramaStepKind kind,
            string inputJson,
            string stateHashBefore)
        {
            StepId = stepId;
            StepIndex = stepIndex;
            Attempt = attempt;
            Kind = kind;
            InputJson = inputJson;
            StateHashBefore = stateHashBefore;
        }

        public string StepId { get; }

        public int StepIndex { get; }

        public int Attempt { get; }

        public DramaStepKind Kind { get; set; }

        public string InputJson { get; }

        public string StateHashBefore { get; }

        /// <summary>
        /// ENDINGS ARE OFFERED, NOT FORCED: a TAKEN ending's chosen closing id (null on every other step). Stage 2
        /// forces this storylet; stage 12 commits <see cref="TakenCompletion"/> as the step's completion record.
        /// </summary>
        public string? ClosingStoryletId { get; set; }

        /// <summary>The completion record resolved at take time, or null when this step is not a taken ending.</summary>
        public Completion? TakenCompletion { get; set; }

        public Stopwatch Clock { get; } = Stopwatch.StartNew();

        public string Stage { get; set; } = "load";

        public StepPlan? Plan { get; set; }

        /// <summary>D-168: the agent director's decision for this step, carried to the plan.</summary>
        public AgentTurnJournal? AgentDirection { get; set; }

        public List<RngDraw> Draws { get; } = [];

        public List<DramaLlmCallRecord> Calls { get; } = [];

        public List<VerificationRecord> Attempts { get; } = [];

        public string? IntentionsJson { get; set; }

        public string? EligibilityJson { get; set; }

        public string? RendersJson { get; set; }

        public string? VerificationJson { get; set; }

        public string? FactsJson { get; set; }

        public string? DeltasJson { get; set; }

        public int? ClockStart { get; set; }

        public int? ClockEnd { get; set; }

        public bool Journaled { get; set; }
    }
    /// <summary>
    /// D-123 A3 (2026-11-28, operator ruling): THE ACT PERMITS, THE PLAN CHOOSES. An act that declares <c>finish-in-act</c> only
    /// says it CAN finish; the plan picks finish-in-act when this scene has not finished yet (D-121 one-finish rule read at plan
    /// time) and she is at the top of the encounter. Otherwise the same act plays as stop-at-act, so a second or a mid-encounter
    /// pounding beat is not automatically a climax.
    /// </summary>
    private static string DecideStopPoint(
        StoryletEntry storylet,
        DramaState state,
        IReadOnlyDictionary<string, string> bindings)
    {
        if (!string.Equals(storylet.Payload.StopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal))
        {
            return StoryletStopPoints.StopAtAct;
        }

        // world.scene.number is count(fact('scene-open')) at read time (DimensionRegistry), so a finish is "this scene" when its
        // stamped scene equals that count.
        var sceneNumber = state.Facts.Count(fact => string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal));
        var finishedThisScene = state.Facts.Any(fact =>
            string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
            && fact.Args.TryGetValue("scene", out var scene)
            && Convert.ToDecimal(scene, System.Globalization.CultureInfo.InvariantCulture) == sceneNumber);
        if (finishedThisScene)
        {
            return StoryletStopPoints.StopAtAct;
        }

        if (!bindings.TryGetValue("wife", out var wifeId)
            || !state.Agents.TryGetValue(wifeId, out var wife))
        {
            return StoryletStopPoints.StopAtAct;
        }

        decimal? arousal = wife.Dims.TryGetValue("affect.arousal", out var value) ? value : null;
        return StopPointPolicy.Decide(storylet.Payload.StopPoint, finishedThisScene, arousal);
    }
}

