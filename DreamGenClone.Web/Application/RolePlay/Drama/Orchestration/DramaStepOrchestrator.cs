using System.Diagnostics;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// B-170 T-S2-39 / ARCHITECTURE-V2 section 7: the 13-stage step orchestrator. It runs stages 0-12 in order — advance the
/// clock, drift and derive intentions, select, bind, intensify and build contracts, build views and prompts, render,
/// verify and repair (RepairLoop), close, extract, reconcile, commit, project, and completion — and owns the atomic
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
/// failure is a value: the step stays committed, <c>ProjectionStepIndex</c> stays behind <c>HeadStepIndex</c>, and the
/// next step is blocked with <c>DRAMA-PRJ-001</c> (DATA-MODEL 9.4).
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
    private const string StepCommittedEvent = DramaDebugEvents.StepCommitted;
    private const string StepFailedEvent = DramaDebugEvents.StepFailed;
    private const string ProjectionFailedEvent = DramaDebugEvents.ProjectionFailed;

    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly DramaReplayer _replayer;
    private readonly DramaStepCatalogBuilder _catalogBuilder;
    private readonly IDramaCloseClient _close;
    private readonly IDramaExtractionClient _extraction;
    private readonly RepairLoop _repairLoop;
    private readonly IDramaStepProjector _projector;
    private readonly IRolePlayDebugEventSink _debugEvents;

    public DramaStepOrchestrator(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        DramaReplayer replayer,
        DramaStepCatalogBuilder catalogBuilder,
        IDramaCloseClient close,
        IDramaExtractionClient extraction,
        RepairLoop repairLoop,
        IDramaStepProjector projector,
        IRolePlayDebugEventSink debugEvents)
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
    }

    /// <summary>Plays one plain Continue step (the session service's entry point).</summary>
    public Task<DramaStepResult> PlayStepAsync(string sessionId, CancellationToken cancellationToken = default)
        => PlayStepAsync(DramaStepRequest.Continue(sessionId), cancellationToken);

    /// <summary>
    /// Plays one step with an explicit input (operator positions and/or a picked storylet). The session must be
    /// <c>Ready</c> or <c>Running</c>, its genesis seed accepted, and its projection caught up.
    /// </summary>
    public async Task<DramaStepResult> PlayStepAsync(
        DramaStepRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);

        var session = await RequireSessionAsync(request.SessionId, cancellationToken);
        RequirePlayable(session);

        var settings = ParseSettings(session);
        // The request carries an override for this beat only; the session settings carry the standing choice.
        var granularity = request.Granularity is { } requested ? requested : settings.Granularity;
        var catalog = await _catalogBuilder.LoadAsync(session, settings, cancellationToken);
        var head = await LoadHeadAsync(session, cancellationToken);

        if (session.ProjectionStepIndex < session.HeadStepIndex)
        {
            throw new DramaConfigurationException(
                "DRAMA-PRJ-001",
                $"Session '{session.SessionId}' has head step {session.HeadStepIndex} but its transcript projection is at "
                + $"{session.ProjectionStepIndex}; the next step is blocked until the projection catches up (DATA-MODEL 9.4).");
        }

        var committedSteps = await _journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken);
        var stepIndex = session.HeadStepIndex + 1;
        var attempt = await NextAttemptAsync(session.SessionId, stepIndex, cancellationToken);
        var stepId = BuildStepId(session.SessionId, stepIndex, attempt);
        var kind = DramaStepKind.Moment;
        if (head.Completion?.ClosingStoryletId is not null)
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
    public async Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default)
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

        return await PlayLoopAsync(sessionId, catalog.Engine.AutoPlay.MaxSteps, cancellationToken);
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

        return await PlayLoopAsync(sessionId, maxSteps, cancellationToken);
    }

    private Task<DramaAutoPlayResult> PlayLoopAsync(string sessionId, int maxSteps, CancellationToken cancellationToken)
        => DramaAutoPlay.RunAsync(
            token => PlayStepAsync(sessionId, token),
            maxSteps,
            cancellationToken);

    private async Task<DramaStepResult> RunStagesAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        DramaStepCatalog catalog,
        DramaState head,
        IReadOnlyList<DramaStepRecord> committedSteps,
        DramaStepRequest request,
        StepAttempt journal,
        CancellationToken cancellationToken)
    {
        var sessionId = session.SessionId;
        // The session's standing choice, overridden by this beat's request (TIME-TEMPO-GRANULARITY section 5).
        // The request carries an override for this beat only; the session settings carry the standing choice.
        var granularity = request.Granularity is { } requested ? requested : settings.Granularity;
        // T-S2-40: a retried attempt draws on a seed that mixes in its attempt number, so "retry step" draws new values
        // on the same session seed while attempt 1 stays exactly the session's seeded stream.
        var seed = RandomStreams.AttemptSeed((ulong)session.SeedValue, journal.Attempt);
        var clockStart = head.Clock.Minute;
        var closing = journal.Kind == DramaStepKind.Closing;
        var recent = BuildRecentWindow(committedSteps, catalog);
        int clockEnd;

        // --- Stage 0: advance the clock (WorldAdvancer). A closing step is an epilogue: it does not advance it. ---
        if (closing)
        {
            clockEnd = clockStart;
        }
        else
        {
            var advanceTempoId = ResolveAdvanceTempo(committedSteps, catalog);
            var advanceDuration = ResolveAdvanceDuration(committedSteps, catalog, granularity);
            var advance = WorldAdvancer.Advance(
                head.Clock,
                advanceTempoId,
                advanceDuration.Scene,
                advanceDuration.Gap,
                catalog.Timeframe,
                seed,
                NextIndex(head, WorldAdvancer.JitterStream),
                $"advance:{journal.StepIndex}");

            journal.Draws.Add(advance.Draw);
            clockEnd = advance.ClockEnd.Minute;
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

        // --- Stage 1: drift, then derived intentions from each agent's own state. ---
        journal.Stage = "drift";
        var advancedState = head with { Clock = new WorldClock(clockEnd) };
        var agents = new List<AgentRuntime>(advancedState.Agents.Values);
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
            advancedState.Arcs,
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

        // --- Stage 2: select (a closing step forces the storylet completion scheduled). ---
        journal.Stage = "select";
        string? picked = request.PickedStoryletId;
        if (closing)
        {
            var scheduledCompletion = head.Completion;
            if (scheduledCompletion is null || scheduledCompletion.ClosingStoryletId is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{sessionId}' is playing a closing step without a scheduled closing storylet.");
            }

            picked = scheduledCompletion.ClosingStoryletId;
        }

        var intensityWindow = IntensityExecutor.PermittedWindow(catalog.Timeframe, clockEnd, settings.Intensity);
        var candidates = closing ? catalog.Storylets : NonClosingStorylets(catalog.Storylets);
        var selection = StoryletSelector.Select(new SelectionRequest(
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
            NextIndex(driftState, StoryletSelector.TiebreakStream)));

        journal.Draws.AddRange(selection.Draws);
        journal.EligibilityJson = Serialize(selection.Report);

        await _debugEvents.WriteAsync(
            DramaDebugEvents.StoryletSelectedEvent(sessionId, journal.StepId, selection.Report),
            cancellationToken);

        // --- Stage 3: bind (the selector's binding is validated against the cast and the session's controls). ---
        journal.Stage = "bind";
        var storylet = selection.Storylet;
        var bindings = selection.Bindings;
        var controls = ResolveControls(bindings, driftState, settings);

        // --- Stage 4: intensity and contracts, then the plan (the plan records every draw). ---
        journal.Stage = "intensify";
        var tempo = ApplyGranularity(catalog.RequireTempo(storylet.Payload.Tempo), granularity);
        var intensity = IntensityExecutor.Resolve(
            catalog.Timeframe,
            clockEnd,
            settings.Intensity,
            storylet.Payload.IntensityBand,
            catalog.IntensityRungs);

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

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            checks.Checks,
            checks.Noticing,
            tempo,
            storylet.Payload.Tempo,
            intensity.Rung,
            selection.BoundaryRuleIds,
            controls));

        var plan = new StepPlan(
            journal.StepId,
            journal.StepIndex,
            clockStart,
            clockEnd,
            storylet.Id,
            storylet.Version,
            bindings,
            checks.Checks,
            contracts.Positions,
            intensity.Rung,
            storylet.Payload.Tempo,
            new List<RngDraw>(journal.Draws));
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
        var sceneLocation = ResolveSceneLocation(storylet, bindings, driftState);
        var presence = AgentPresence.ForState(driftState, sceneLocation);
        var format = ChannelFormat.FromSettings(catalog.Engine.ChannelFormat);
        var views = ViewBuilder.Build(new ViewRequest(
            driftState,
            plan.Positions,
            [],
            checks.Noticing,
            bindings,
            storylet.Payload.Contract.CovertActions,
            intentions,
            sceneLocation,
            catalog.Timeframe.HistoryWindow,
            catalog.Voices));

        journal.Stage = "prompts";
        var repairPositions = BuildRepairPositions(
            sessionId,
            journal.StepId,
            catalog,
            views,
            plan.Positions,
            request,
            format);

        // --- Stages 6-7: render, verify, and repair (RepairLoop); then the reader close. ---
        IReadOnlyList<RenderRecord> renders = [];
        IReadOnlyList<PositionRender> renderTexts = [];
        string? closeText = null;
        string? closeCallId = null;
        var positions = repairPositions;

        if (positions.Count > 0)
        {
            journal.Stage = "render-verify";
            var outcome = await _repairLoop.RunAsync(
                new RepairRequest(
                    sessionId,
                    plan,
                    positions,
                    presence,
                    catalog.BoundaryRules,
                    catalog.Policy,
                    format),
                cancellationToken);

            journal.Attempts.AddRange(outcome.Attempts);
            journal.Calls.AddRange(outcome.Calls);
            journal.VerificationJson = Serialize(new { attempts = journal.Attempts });

            if (outcome is RepairOutcome.Rejected rejected)
            {
                await JournalFailureAsync(session, journal, rejected.Code, rejected.Message, cancellationToken);
                return DramaStepResult.Failed(
                    journal.StepId,
                    journal.StepIndex,
                    journal.Kind,
                    rejected.Code,
                    rejected.Message);
            }

            renders = outcome.Renders;
            renderTexts = outcome.RenderTexts;

            journal.Stage = "close";
            var close = await CloseAsync(sessionId, journal.StepId, plan, storylet, intensity, catalog, renders, cancellationToken);
            journal.Calls.Add(close.Call);
            closeText = close.Text;
            closeCallId = close.Call.CallId;
            journal.RendersJson = Serialize(new { renders, close = closeText });
            EnsureCloseObeysBoundaries(closeText, catalog.BoundaryRules);
        }
        else
        {
            journal.Kind = closing ? DramaStepKind.Closing : DramaStepKind.TimeSkip;
        }

        // --- Stages 8-9: extraction and reconciliation. ---
        var acceptedProseFacts = new List<Fact>();
        if (positions.Count > 0)
        {
            journal.Stage = "extraction";
            var extractionPositions = BuildExtractionPositions(plan.Positions, renderTexts, driftState);
            var extraction = await _extraction.ExtractAsync(
                new ExtractionRequest(
                    sessionId,
                    journal.StepId,
                    journal.StepIndex,
                    clockEnd,
                    extractionPositions,
                    plan.Checks,
                    catalog.LoadBearingFactTypes),
                cancellationToken);
            journal.Calls.AddRange(extraction.Calls);

            journal.Stage = "reconcile";
            var verificationRecord = journal.Attempts[journal.Attempts.Count - 1];
            var reconciliation = FactReconciler.Reconcile(new ReconciliationRequest(
                plan,
                extraction.Facts,
                catalog.LoadBearingFactTypes,
                verificationRecord,
                catalog.Policy));

            await _debugEvents.WriteAsync(
                DramaDebugEvents.ExtractionResultEvent(sessionId, journal.StepId, extraction.Facts, reconciliation),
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

            var rejecting = new List<VerificationViolation>();
            foreach (var violation in reconciliation.Violations)
            {
                if (VerificationClasses.ActionFor(catalog.Policy, violation.Class) == VerifierAction.RejectStep)
                {
                    rejecting.Add(violation);
                }
            }

            journal.VerificationJson = Serialize(new
            {
                attempts = journal.Attempts,
                reconciliation = new
                {
                    violations = reconciliation.Violations,
                    deviations = reconciliation.Deviations,
                    rejected = reconciliation.Rejected,
                },
            });

            if (rejecting.Count > 0)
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

            acceptedProseFacts.AddRange(BuildCommittedFacts(reconciliation.Accepted, plan, factIds));
        }

        // --- Stage 10: commit (effects, perception, milestones, arc recognition, cooldowns). ---
        journal.Stage = "commit";
        var commit = StateCommitter.Commit(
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
                recent,
                sceneLocation,
                factIds),
            acceptedProseFacts);

        // --- Stage 12: completion (scheduling is folded into the committed state; the closing step completes it). ---
        journal.Stage = "completion";
        var completion = CompletionCheck.Evaluate(new CompletionInput(
            commit.State,
            catalog.Timeframe,
            catalog.Storylets,
            closing));

        var finalState = commit.State;
        var completed = false;
        if (completion.Decision != CompletionDecision.None)
        {
            finalState = finalState with { Completion = completion.Completion };
            completed = completion.Decision == CompletionDecision.Completed;
        }

        var stateHash = StateHasher.Compute(finalState);
        journal.FactsJson = Serialize(commit.NewFacts);
        journal.DeltasJson = DramaJournalDelta.Serialize(DramaJournalDelta.Create(
            BuildDeltas(drift.DimensionUpdates, commit.DimensionUpdates),
            commit.BeliefUpdates,
            commit.Cooldowns,
            commit.Moves,
            commit.Arcs,
            finalState.Completion));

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

        var updatedSession = session with
        {
            // Running means the session is in play, not that a step is in flight: Ready is genesis accepted with nothing
            // played yet. The workspace badge showing Running after a commit is correct.
            Status = completed ? DramaSessionStatus.Completed : DramaSessionStatus.Running,
            HeadStepIndex = journal.StepIndex,
            HeadStateHash = stateHash,
            CompletionJson = CompletionJson(finalState.Completion),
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

        foreach (var arc in commit.Arcs)
        {
            if (!ArcChanged(driftState.Arcs, arc))
            {
                continue;
            }

            await _debugEvents.WriteAsync(
                DramaDebugEvents.ArcRecognizedEvent(sessionId, journal.StepId, arc),
                cancellationToken);
        }

        // --- Stage 11: project (the T-S2-41 seam). A failure is a value and blocks the next step. ---
        var projection = await _projector.ProjectAsync(
            new DramaProjectionRequest(
                sessionId,
                journal.StepId,
                journal.StepIndex,
                journal.Kind,
                renders,
                closeText,
                sceneLocation,
                InitiatorDisplayName(storylet, bindings, driftState),
                InputKind(request),
                AgentDisplayNames(driftState),
                closeCallId),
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
            projection.FailureCode);
    }

    private async Task<(string Text, DramaLlmCallRecord Call)> CloseAsync(
        string sessionId,
        string stepId,
        StepPlan plan,
        StoryletEntry storylet,
        IntensityDecision intensity,
        DramaStepCatalog catalog,
        IReadOnlyList<RenderRecord> renders,
        CancellationToken cancellationToken)
    {
        var prompt = DramaPromptBuilder.BuildClose(new DramaPromptBuilder.ClosePromptRequest(
            plan.StepIndex,
            plan.TempoId,
            storylet.Payload.Contract.StopCondition,
            catalog.Style,
            intensity.Definition,
            renders));

        var result = await _close.CloseAsync(
            new CloseRequest(sessionId, stepId, prompt.SystemText, prompt.Text),
            cancellationToken);
        return (result.Text, result.Call);
    }

    private static IReadOnlyList<RepairPosition> BuildRepairPositions(
        string sessionId,
        string stepId,
        DramaStepCatalog catalog,
        IReadOnlyList<ActorView> views,
        IReadOnlyList<PositionPlan> positions,
        DramaStepRequest request,
        ChannelFormat format)
    {
        var result = new List<RepairPosition>(views.Count);
        var operatorPositions = new SortedSet<string>(StringComparer.Ordinal);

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
            var prompt = DramaPromptBuilder.Build(new RenderPromptRequest(
                view,
                position.Contract,
                catalog.Engine,
                catalog.Style,
                RequireRung(catalog, position.Contract.IntensityCeiling),
                voice));

            result.Add(new RepairPosition.Engine(
                position,
                new RenderRequest(
                    sessionId,
                    stepId,
                    view.AgentId,
                    prompt.SystemText,
                    prompt.Text,
                    DramaPromptBuilder.ViewSummary(prompt),
                    format)));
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

    private static IReadOnlyList<ExtractionPosition> BuildExtractionPositions(
        IReadOnlyList<PositionPlan> positions,
        IReadOnlyList<PositionRender> renderTexts,
        DramaState state)
    {
        var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var render in renderTexts)
        {
            texts[render.AgentId] = render.RawText;
        }

        var result = new List<ExtractionPosition>(positions.Count);
        foreach (var position in positions)
        {
            if (!texts.TryGetValue(position.AgentId, out var text))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"The step has no render text for position '{position.AgentId}'; extraction needs every position.");
            }

            var displayName = state.Agents.TryGetValue(position.AgentId, out var agent) ? agent.DisplayName : position.AgentId;
            result.Add(new ExtractionPosition(position.AgentId, displayName, position.Control, text));
        }

        return result;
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
                new SortedDictionary<string, object>(fact.Args, StringComparer.Ordinal),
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
    private static IReadOnlyList<DimensionUpdate> BuildDeltas(
        IReadOnlyList<DimensionUpdate> drift,
        IReadOnlyList<DimensionUpdate> effects)
    {
        var all = new List<DimensionUpdate>(drift.Count + effects.Count);
        all.AddRange(drift);
        all.AddRange(effects);

        return DeltaPaths.Merge(all);
    }

    private static void EnsureCloseObeysBoundaries(string closeText, IReadOnlyList<BoundaryRuleEntry> boundaries)
    {
        foreach (var rule in boundaries)
        {
            if (rule.Payload.Kind != BoundaryKind.Lexicon || rule.Payload.Lexicon is null)
            {
                continue;
            }

            foreach (var term in rule.Payload.Lexicon)
            {
                if (string.IsNullOrWhiteSpace(term))
                {
                    continue;
                }

                if (closeText.Contains(term, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-BND-001",
                        $"The reader close hit hard boundary rule '{rule.Id}' (the term '{term}'); hard boundaries filter "
                        + "the close too (I-06).");
                }
            }
        }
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

            if (!settings.AgentControl.TryGetValue(pair.Value, out var control))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session settings agentControl has no entry for bound agent '{pair.Value}'.");
            }

            controls[pair.Value] = control;
        }

        return controls;
    }

    private static string ResolveSceneLocation(
        StoryletEntry storylet,
        SortedDictionary<string, string> bindings,
        DramaState state)
    {
        var initiatorRole = storylet.Payload.Initiator.Role;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var initiator))
        {
            var location = LocationOf(state, initiator);
            if (location is not null)
            {
                return location;
            }

            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The initiator '{initiator}' of storylet '{storylet.Id}' is off stage; a step needs an on-stage scene.");
        }

        foreach (var pair in bindings)
        {
            var location = LocationOf(state, pair.Value);
            if (location is not null)
            {
                return location;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Storylet '{storylet.Id}' has no on-stage bound agent, so the step has no scene location.");
    }

    private static string? LocationOf(DramaState state, string agentId)
    {
        if (state.Agents.TryGetValue(agentId, out var agent))
        {
            return agent.LocationId;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Agent '{agentId}' is bound by the step but is not in the cast.");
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
            if (step.Kind == DramaStepKind.Genesis || step.PlanJson is null)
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

    private static string ResolveAdvanceTempo(IReadOnlyList<DramaStepRecord> committed, DramaStepCatalog catalog)
    {
        for (var i = committed.Count - 1; i >= 0; i--)
        {
            var step = committed[i];
            if (step.Kind == DramaStepKind.Genesis || step.PlanJson is null)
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

    private static RecentBeatWindow BuildRecentWindow(IReadOnlyList<DramaStepRecord> committed, DramaStepCatalog catalog)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);
        var tension = 0m;
        var considered = 0;
        var limit = catalog.Timeframe.HistoryWindow.Steps;

        for (var i = committed.Count - 1; i >= 0 && considered < limit; i--)
        {
            var step = committed[i];
            if (step.Kind == DramaStepKind.Genesis || step.PlanJson is null)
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

            state = snapshotState;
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
        var settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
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
        }, DramaJson.Options);

    private static string InputKind(DramaStepRequest request)
    {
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
            or "DRAMA-BND-001" or "DRAMA-CEL-003";

    /// <summary>
    /// A normal step selects only situations; a storylet that declares <c>closesBasins</c> is a closing storylet and is
    /// played only when completion scheduled it (stage 2 passes the scheduled id). This is the one eligibility rule the
    /// selector cannot express itself, because it keeps no completion state.
    /// </summary>
    private static IReadOnlyList<StoryletEntry> NonClosingStorylets(IReadOnlyList<StoryletEntry> storylets)
    {
        var result = new List<StoryletEntry>(storylets.Count);
        foreach (var entry in storylets)
        {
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

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, DramaJson.Options);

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

        public Stopwatch Clock { get; } = Stopwatch.StartNew();

        public string Stage { get; set; } = "load";

        public StepPlan? Plan { get; set; }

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
}
