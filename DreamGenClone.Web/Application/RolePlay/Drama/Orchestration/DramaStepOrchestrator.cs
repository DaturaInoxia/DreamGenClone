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
            DramaProjectionPolicy.Default)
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
        DramaProjectionPolicy projectionPolicy)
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
        var committedSteps = await _journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken);

        // DATA-MODEL 9.4: no step may be played past an unprojected one. That invariant is enforced by CATCHING the
        // transcript up here, under a bounded budget with a retry per step, instead of refusing the step: a projection
        // that lagged (a failed write, a process that stopped between commit and projection, a session restored from a
        // backup) is repaired before the next beat, and only a projection that genuinely keeps failing is an error - one
        // that names the step and the cause and says the journal is intact.
        if (session.ProjectionStepIndex < session.HeadStepIndex)
        {
            session = await DrainProjectionAsync(session, head, committedSteps, catalog, cancellationToken);
        }

        var stepIndex = session.HeadStepIndex + 1;
        var attempt = await NextAttemptAsync(session.SessionId, stepIndex, cancellationToken);
        var stepId = BuildStepId(session.SessionId, stepIndex, attempt);
        // Step 1 of every session is the scenario's prologue: it is SCHEDULED, never drawn (the selector is never asked
        // to choose it). The prologue RE-ISSUES as another Opening step while any of its declared aspects is still
        // unestablished; that decision is made from committed facts, never from a step counter. Once the last committed
        // step is not the prologue, the prologue is never drawn again: ordinary play has begun and the selector excludes
        // its storylet. A session whose completion is already scheduled still opens with its prologue first.
        var prologueMissing = PrologueAspectProgress.Missing(catalog.Setup, head);
        var lastStepWasOpening = committedSteps.Count > 0
            && committedSteps[^1].Kind == DramaStepKind.Opening;
        var kind = DramaStepKind.Moment;
        if (head.StepIndex == 0 || (lastStepWasOpening && prologueMissing.Count > 0))
        {
            kind = DramaStepKind.Opening;
        }
        else if (head.Completion?.ClosingStoryletId is not null)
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

        // --- Stage 2: select (a closing step forces the storylet completion scheduled; an opening step is scheduled too). ---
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

        StoryletEntry storylet;
        SortedDictionary<string, string> bindings;
        IReadOnlyList<string> boundaryRuleIds;
        string sceneLocation;
        IReadOnlyList<string> arrivedAgentIds = [];
        if (opening)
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

            boundaryRuleIds = catalog.Setup.BoundaryRuleIds;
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
                NextIndex(driftState, StoryletSelector.TiebreakStream),
                catalog.Setup.Locations));

            journal.Draws.AddRange(selection.Draws);
            journal.EligibilityJson = Serialize(selection.Report);

            var eligibleCount = 0;
            var blocked = new List<string>();
            foreach (var candidate in selection.Report.Candidates)
            {
                if (candidate.Eligible)
                {
                    eligibleCount++;
                }
                else
                {
                    blocked.Add(candidate.StoryletId);
                }
            }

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
            arrivedAgentIds = selection.ArrivedAgentIds;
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

        // --- The walk is the CONSEQUENCE of the escalation (iteration 6, ARCHITECTURE-V2 section 16.1 rule 3). ---
        // A storylet that declares a relocation takes the pair somewhere private because the moment landed. When a
        // crossing check decided that it did NOT land, the pair do not leave the party: the recorded scene stays where
        // they are and nobody is recorded as arrived, so the contract cannot demand a walk the refused branch forbids
        // (the measured DRAMA-EXT-001 shape: "her lips came to his" AND "Becky leaves where this beat started", both on
        // the same pass). The refusal is the beat's content; the chain still advances through intimacy-attempt.
        if (storylet.Payload.Relocation is not null
            && CrossedAndRefused(storylet.Payload, checks.Checks))
        {
            sceneLocation = ScenePlacement.TryResolve(
                storylet.Payload,
                bindings,
                driftState.Agents.Values,
                DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(catalog.Setup.Locations),
                storylet.Id,
                allowRelocation: false);
            arrivedAgentIds = [];
        }

        var intensity = IntensityExecutor.Resolve(
            catalog.Timeframe,
            clockEnd,
            settings.Intensity,
            storylet.Payload.IntensityBand,
            catalog.IntensityRungs,
            // A-41: the rung the situation supports - the place's privacy, the actor's arousal, the pair's intimacy
            // history and their inhibiting affect - inside the storylet's band, capped by the envelope. The privacy is
            // the RECORDED SCENE's (section 16.1 rule 1), i.e. the place the beat commits in after any relocation.
            IntensityExecutor.ReadContext(
                driftCel,
                storylet.Payload,
                bindings,
                ScenePrivacyOf(catalog.Setup.Locations, sceneLocation)));

        // The recorded place's authored label, for the contract's relocation clause (a beat that takes the pair
        // somewhere private stages the walk to that place by name; ARCHITECTURE-V2 section 16.1 rule 3).
        var sceneLocationLabel = SceneLocationLabelOf(catalog.Setup.Locations, sceneLocation);

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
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
            sceneLocationLabel));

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
        // The place comes from the plan and nowhere else: the render-time derivation from the initiator's current
        // location (the pre-amendment ResolveSceneLocation) is what let a beat be written in a room the state never
        // recorded (ARCHITECTURE-V2 section 16.1 rule 1).
        var presence = AgentPresence.ForState(driftState, sceneLocation, arrivedAgentIds);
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
            catalog.Voices,
            catalog.FactTypes,
            catalog.Setup,
            arrivedAgentIds));

        journal.Stage = "prompts";
        var repairPositions = BuildRepairPositions(
            sessionId,
            journal.StepId,
            catalog,
            views,
            plan.Positions,
            request,
            format,
            opening,
            // The state clock this moment happens at: the advanced clock the plan commits (the same value the reader
            // transcript stamps the step with), never a clock the render is asked to advance itself (A5-01).
            plan.ClockEnd);

        // --- Stages 6-7: render, verify, and repair (RepairLoop); then the reader close. ---
        IReadOnlyList<RenderRecord> renders = [];
        string sceneText = string.Empty;
        string? closeText = null;
        string? closeCallId = null;
        var positions = repairPositions;
        // T-S2-38 amendment: extraction and reconciliation run INSIDE the repair loop, as its prose gate. A contradiction
        // therefore spends one repair attempt (a scene re-render with the violation feedback) before the class policy
        // can fail the step; this state is the LAST pass the gate judged, which is the pass that commits (or the pass
        // the original DRAMA-EXT-001 failure names).
        ProseGateState? gate = null;

        if (positions.Count > 0)
        {
            journal.Stage = "render-verify";
            var sceneMemory = BuildSceneMemory(committedSteps, journal.StepIndex);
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
                    BuildScenePrompt(catalog, plan, presence, driftState, sceneLocation, opening, sceneMemory, closing),
                    Gate: (pass, ct) => RunProseGateAsync(
                        sessionId,
                        journal.StepId,
                        plan,
                        storylet,
                        catalog,
                        driftState,
                        opening,
                        gateState,
                        pass,
                        ct)),
                cancellationToken);

            journal.Attempts.AddRange(outcome.Attempts);
            journal.Calls.AddRange(outcome.Calls);

            if (outcome is RepairOutcome.Rejected rejected)
            {
                journal.VerificationJson = Serialize(new { attempts = journal.Attempts });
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
            journal.Calls.Add(close.Call);
            closeText = close.Text;
            closeCallId = close.Call.CallId;
            journal.RendersJson = Serialize(StepProse.From(outcome.Scene, plan.Positions, renders, closeText));
            EnsureCloseObeysBoundaries(closeText, catalog.BoundaryRules);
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
                presenceRejections: null);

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

                foreach (var contradiction in committable)
                {
                    await _debugEvents.WriteAsync(
                        DramaDebugEvents.ProseDeviationEvent(
                            sessionId,
                            journal.StepId,
                            contradiction.Fact.AgentId,
                            contradiction.Violation.Class,
                            VerifierAction.AcceptWithDeviation,
                            ProseDeviations.Evidence(contradiction)),
                        cancellationToken);
                }

                // The deviation is also durable in the step's own journal: the committed row carries it in the
                // reconciliation section, so the Director panel and any replay see WHY the prose and the state disagree.
                var committedDeviations = new List<ProseDeviation>();
                foreach (var contradiction in committable)
                {
                    committedDeviations.Add(new ProseDeviation(
                        contradiction.Fact.AgentId,
                        contradiction.Violation.Class,
                        VerifierAction.AcceptWithDeviation,
                        ProseDeviations.Evidence(contradiction)));
                }

                journal.VerificationJson = SerializeReconciliation(
                    journal.Attempts,
                    extraction,
                    extractionDiscards,
                    reconciliation,
                    withheldOutcomes,
                    presenceRejections: null,
                    extraDeviations: committedDeviations);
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
                catalog.Locations,
                recent,
                sceneLocation,
                factIds,
                withheldOutcomes),
            acceptedProseFacts);

        // ARCHITECTURE-V2 section 16.1 rule 6 (added 2026-11-10, widened 2026-11-17): a committed state must never leave
        // the principal cast off stage silently. The original defect (session 3b52193b) left EVERY principal
        // LocationId null and the engine kept committing ambient/world beats. Session a227cf3b showed that the extreme
        // shape is not the dangerous one: only Becky and Ken left, Dean stayed, and "all principals off" never held -
        // ten beats of world/background activity followed. The guard now also names any off-stage principal bound to an
        // ACTIVE arc (the characters the story currently depends on), and keeps the all-principals case.
        // This is a WARNING, never a step failure (a story's very end may legitimately empty the stage); it names the
        // agents and, when the seeded Presence policy accepts deviations, journals it as one.
        var everyPrincipal = CastPresence.AllPrincipalsOffStage(commit.State, catalog.Setup.Cast);
        var castOffStage = CastPresence.PrincipalsOffStage(commit.State, catalog.Setup.Cast, commit.State.Arcs);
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
                    guardDeviations);
            }
        }

        // --- Stage 12: completion (scheduling is folded into the committed state; the closing step completes it). ---
        journal.Stage = "completion";
        var completion = CompletionCheck.Evaluate(new CompletionInput(
            commit.State,
            catalog.Timeframe,
            catalog.Storylets,
            closing,
            catalog.Recognizers));

        if (completion.Decision == CompletionDecision.None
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
                closeText,
                sceneLocation,
                InitiatorDisplayName(storylet, bindings, driftState),
                InputKind(request),
                AgentDisplayNames(driftState),
                closeCallId),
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
        string sceneText,
        string sceneLocation,
        IReadOnlyList<AgentPresence> presence,
        DramaState state,
        CancellationToken cancellationToken)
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
            storylet.Payload.Contract.StopCondition,
            catalog.Style,
            intensity.Definition,
            renders,
            sceneText,
            sceneLocation,
            description,
            PresentAgents(presence, state, plan.StepId),
            label,
            plan.Positions.Count > 0 ? plan.Positions[0].Contract.ResolvedOutcomes : null));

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
        ChannelFormat format,
        bool isPrologue,
        int clockMinute)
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
                voice,
                isPrologue,
                catalog.Timeframe,
                clockMinute));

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
        bool isClosing)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(presence);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocation);

        if (plan.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{plan.StepId}' has no position; the scene render needs the plan's beat contract.");
        }

        var present = PresentAgents(presence, state, plan.StepId);

        // The prompt states the band the verifier enforces: the sum of the rendering positions plus the close allowance,
        // already widened by the configured tolerance (see ContractBuilder.SceneWordBand's design-gap note). The live
        // failure wrote against "Words: 200-400" while the verifier rejected 662 against 170-460.
        var sceneBand = ContractBuilder.SceneWordBand(
            plan.Positions,
            catalog.Policy.Deterministic.WordBandTolerancePercent);
        var sceneContract = plan.Positions[0].Contract with { WordTarget = sceneBand };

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
            isClosing));
    }

    /// <summary>The agents actually present at the scene location, with the role the render names.</summary>
    private static IReadOnlyList<PresentAgent> PresentAgents(
        IReadOnlyList<AgentPresence> presence,
        DramaState state,
        string stepId)
    {
        var present = new List<PresentAgent>(presence.Count);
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

            present.Add(new PresentAgent(agent.AgentId, agent.DisplayName, runtime.Role));
        }

        return present;
    }

    /// <summary>
    /// The most recent committed prose before this step, read from the already loaded committed rows' <c>RendersJson</c>
    /// (no extra query): the previous scene and its close, so the scene writer continues instead of opening cold. The
    /// first rendered step has none; a previous step with no payload, or an empty scene and no close, yields no block.
    /// </summary>
    private static SceneMemory? BuildSceneMemory(IReadOnlyList<DramaStepRecord> committedSteps, int stepIndex)
    {
        if (stepIndex <= 1)
        {
            return null;
        }

        for (var i = committedSteps.Count - 1; i >= 0; i--)
        {
            var step = committedSteps[i];
            if (step.StepIndex >= stepIndex || step.Kind == DramaStepKind.Genesis || step.RendersJson is null)
            {
                continue;
            }

            var prose = StepProse.Parse(step.RendersJson, $"Committed step {step.StepIndex}");
            if (!string.IsNullOrWhiteSpace(prose.Scene) || !string.IsNullOrWhiteSpace(prose.Close))
            {
                return new SceneMemory(prose.Scene, prose.Close);
            }
        }

        return null;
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

    /// <summary>
    /// The place a retried or replayed step records, or a named <c>DRAMA-CFG-002</c> diagnostic. The place is plan data
    /// (ARCHITECTURE-V2 section 16.1 rule 1); a plan journaled before the amendment has no value and the engine refuses
    /// to guess one from the current state, because guessing is exactly the render-time derivation the amendment
    /// removed.
    /// </summary>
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
    /// T-S2-38 amendment: the step's extraction + reconciliation as the repair loop's prose gate. It judges ONE rendered
    /// pass: it extracts the load-bearing facts from the pass's prose (the shared scene for the Public channel and each
    /// position's covert/private text), reconciles them against the plan, and turns every contradiction the reconciler
    /// refused into a repair instruction — "the scene showed this, the plan decided that". The loop then re-renders the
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
        CancellationToken cancellationToken)
    {
        var extractionPositions = BuildExtractionPositions(plan.Positions, pass.Renders, state, pass.Scene);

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
                cast),
            cancellationToken);

        var discards = new List<ExtractionDiscard>(extraction.Discarded);
        var facts = ExtractionFactArgs.Validate(extraction.Facts, discards);

        var withheld = new List<string>();
        var reconciliation = FactReconciler.Reconcile(new ReconciliationRequest(
            plan,
            facts,
            catalog.LoadBearingFactTypes,
            // The pass's verifier-only record: the extraction-vs-verifier contradiction check reads it (a confirmed
            // outcome plus a mustIncludeMissing for the same class is DRAMA-EXT-001, thrown from the reconciler).
            pass.Verification,
            catalog.Policy,
            extraction.Unusable,
            // The pairs this beat's own effects write (iteration 6): a prose fact of the same type for another pair is a
            // contradiction, so the rung's fact cannot be written for the wrong man.
            PlannedFactPairs.Of(storylet.Payload, plan.RoleBindings)));
        reconciliation = WithholdUnconfirmedOutcomes(plan, reconciliation, withheld);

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

        return new ProseGateResult(instructions, extraction.Calls);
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

        if (contradiction.CheckId is not null)
        {
            var clause = RefusedClause(storylet, contradiction.CheckId, contradiction.RefusedOutcomeId);
            var clauseText = clause is null ? string.Empty : $" The beat's words for that branch: \"{clause}\"";
            return $"the scene showed '{contradiction.Fact.FactTypeId}' - {name}: \"{shown}\" - but the plan REFUSED it "
                + $"(check '{contradiction.CheckId}', refused branch '{contradiction.RefusedOutcomeId}').{clauseText} "
                + "SURGICAL FIX, not a rewrite: delete or invert exactly the sentence(s) that show "
                + $"'{contradiction.Fact.FactTypeId}' - what that quote shows does not happen in this beat. Keep the "
                + "attempt and its failure on the page, keep every other line of the scene, and change nothing else.";
        }

        return $"the scene showed \"{shown}\", which the beat forbids ('{contradiction.MustNotClause}'). Rewrite the "
            + "moment so that is not on the page and the plan's contract holds.";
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
        IReadOnlyList<ProseDeviation>? extraDeviations = null)
    {
        var deviations = new List<ProseDeviation>(reconciliation.Deviations);
        if (extraDeviations is not null)
        {
            deviations.AddRange(extraDeviations);
        }

        return Serialize(new
        {
            attempts,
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
