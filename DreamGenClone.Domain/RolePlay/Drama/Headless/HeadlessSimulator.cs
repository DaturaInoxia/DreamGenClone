using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Headless;

/// <summary>How a headless run stopped.</summary>
public enum HeadlessTermination
{
    /// <summary>The closing step was committed: the session reached <c>Completed</c>.</summary>
    Completed,

    /// <summary>The configured maximum number of steps was reached before completion.</summary>
    MaxSteps,

    /// <summary>No storylet was selectable at this step; the run stopped; the eligibility report is recorded.</summary>
    Stall,
}

/// <summary>One milestone committed during a headless step, in commit order.</summary>
public sealed record HeadlessMilestone(string RecognizerId, string MilestoneId, string FactId);

/// <summary>Everything one headless step produced: the storylet, the place the beat happens in, the clocks, every draw, milestones, basins, and the state hash.</summary>
public sealed record HeadlessStep(
    int StepIndex,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    string SceneLocationId,
    int Rung,
    bool ClosingStep,
    IReadOnlyList<RngDraw> Draws,
    IReadOnlyList<HeadlessMilestone> Milestones,
    IReadOnlyList<string> BasinKeys,
    string StateHash,
    /// <summary>THEMES-IGNITE: the beat's ignition journal (sparks tested, rolls, caught theme, advances, decay).</summary>
    ThemeIgnitionReport? Ignition = null,
    EncounterId? EncounterId = null,
    EncounterFrame? EncounterFrame = null,
    FinishChoice? Finish = null);

/// <summary>A step where nothing was selectable: the step index, its clock, and the selector's full eligibility report.</summary>
public sealed record HeadlessStall(int StepIndex, int ClockMinute, EligibilityReport Report);

/// <summary>
/// B-170 T-S2-44 / A-44: the report of one headless run. It lists each step's storylet, clock, drawn values, and state
/// hash; the recognised milestone order; the basins reached; every stall with its eligibility report; and the storylets
/// no step selected. The same session seed over the same inputs produces a byte-identical report.
/// </summary>
public sealed record HeadlessRunReport(
    string SessionId,
    string ScenarioId,
    ulong SessionSeed,
    int MaxSteps,
    HeadlessTermination Termination,
    bool Completed,
    IReadOnlyList<HeadlessStep> Steps,
    IReadOnlyList<HeadlessStall> Stalls,
    IReadOnlyList<string> MilestoneOrder,
    IReadOnlyList<string> BasinsReached,
    IReadOnlyList<string> NeverReachedStorylets,
    IReadOnlyList<string> StateHashSequence,
    string FinalStateHash,
    int FinalStepIndex,
    int FinalClockMinute,
    IReadOnlyList<string> AgentIds);

/// <summary>One distinct milestone order seen across a batch, with how many runs produced it.</summary>
public sealed record HeadlessMilestoneOrder(IReadOnlyList<string> Milestones, int RunCount);

/// <summary>
/// B-170 T-S2-44 / A-44: the report of a batch of headless runs. <see cref="Reports"/> carries every run's own
/// <see cref="HeadlessRunReport"/>; the fields below aggregate the no-script metrics.
/// </summary>
public sealed record HeadlessBatchReport(
    string ScenarioId,
    ulong BaseSeed,
    int Runs,
    int MaxSteps,
    IReadOnlyList<HeadlessRunReport> Reports,
    IReadOnlyList<HeadlessMilestoneOrder> MilestoneOrders,
    IReadOnlyList<string> BasinsReached,
    IReadOnlyList<string> NeverReachedStorylets,
    int CompletedRuns,
    int StalledRuns);

/// <summary>The resolved inputs of one headless run: the genesis-equivalent state plus the pinned catalog.</summary>
public sealed record HeadlessRunConfig(
    string SessionId,
    string ScenarioId,
    ulong SessionSeed,
    int MaxSteps,
    DramaState InitialState,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    IReadOnlyList<IntensityRungEntry> Rungs,
    IReadOnlyList<DriftRuleEntry> DriftRules,
    TimeframeProfile Timeframe,
    IReadOnlyDictionary<string, TempoBounds> Tempos,
    string OpeningTempoId,
    SessionSettings Settings,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    IReadOnlyList<LocationDefinition> Locations,
    ScenarioSetup Setup,
    decimal TendencyInfluenceCap,
    /// <summary>
    /// D-513: the engine's per-band advance-response policy. The headless run uses the same table as the live
    /// selection path; a missing block fails <c>DRAMA-CFG-002</c> rather than selecting on a different rule.
    /// </summary>
    AdvanceResponseSettings AdvanceResponsePolicy,
    EncounterPolicyResolver EncounterPolicies,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the scenario's activity schedule, or null for a scenario that
    /// declares none. The run then reads the same live arenas the real orchestrator reads — the bias, the per-step
    /// journal and the commit's room pass are all the same code — so a headless night is not a different schedule.
    /// </summary>
    IReadOnlyList<ActivityArena>? Activities = null,
    ActSituationTable? ActSituations = null,
    ActBudgetPolicyTable? ActBudgetPolicies = null,
    DirectorPolicySettings? DirectorPolicy = null,
    PlacementSettings? PlacementPolicy = null,
    FinishSettings? FinishPolicy = null,
    PostEncounterSettings? PostEncounterPolicy = null,
    PrivateTargetSettings? PrivateTarget = null,
    IReadOnlyList<FinishMove>? FinishMoves = null,
    AwarenessSettings? AwarenessPolicy = null,
    HusbandResponseSettings? HusbandResponsePolicy = null,
    HusbandInterruptSettings? HusbandInterruptPolicy = null,
    ExposureRiskSettings? ExposureRiskPolicy = null,
    RouteSettings? RoutePolicy = null,
    /// <summary>D-618 (A2-02): the pinned reason definitions the commit evaluates; optional for configs that pin none.</summary>
    IReadOnlyList<ReasonDefinitionEntry>? Reasons = null);

/// <summary>
/// B-170 T-S2-44 / A-44: the headless simulator. It runs Layers 1-2 of the Drama Engine (world advance, drift,
/// intentions, selection, checks, intensity, contracts) and treats every plan as rendered: the plan's planned outcomes
/// and the storylet's milestones are committed through <see cref="StateCommitter"/> as if the prose had produced them.
/// No LLM, no I/O, no wall clock, no ambient randomness: every draw is on a named seeded stream and recorded in the
/// step. The same session seed over the same inputs yields a byte-identical run.
/// <para>
/// The loop follows ARCHITECTURE-V2 section 7 stages 2-4, 10 and 12. A closing storylet scheduled by completion is
/// played as the next step without advancing the clock; its commit is the step that makes the session
/// <c>Completed</c>. Nothing here may read an arc recognizer for selection, checks, or intensity (I-18): recognition is
/// run only inside the commit and its result is reported, never fed back.
/// </para>
/// </summary>
public static class HeadlessSimulator
{
    /// <summary>The deterministic step-id prefix; a headless run never generates an id.</summary>
    public const string StepIdPrefix = "headless-step";

    public static HeadlessBatchReport RunBatch(HeadlessRunConfig template, int runs)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (runs <= 0)
        {
            throw ConfigError($"batch runs {runs} must be positive.");
        }

        var reports = new List<HeadlessRunReport>(runs);
        for (var index = 0; index < runs; index++)
        {
            var seed = unchecked(template.SessionSeed + (ulong)index);
            reports.Add(Run(template with { SessionSeed = seed }));
        }

        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var basins = new SortedSet<string>(StringComparer.Ordinal);
        var orderCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var orderValues = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var completed = 0;
        var stalled = 0;

        foreach (var report in reports)
        {
            foreach (var step in report.Steps)
            {
                selectedIds.Add(step.StoryletId);
            }

            foreach (var basin in report.BasinsReached)
            {
                basins.Add(basin);
            }

            var key = string.Join(" > ", report.MilestoneOrder);
            if (!orderCounts.TryGetValue(key, out var count))
            {
                count = 0;
            }

            orderCounts[key] = count + 1;
            orderValues[key] = report.MilestoneOrder;

            if (report.Completed)
            {
                completed++;
            }

            if (report.Termination == HeadlessTermination.Stall)
            {
                stalled++;
            }
        }

        var orders = new List<HeadlessMilestoneOrder>();
        foreach (var pair in orderCounts)
        {
            orders.Add(new HeadlessMilestoneOrder(orderValues[pair.Key], pair.Value));
        }

        orders.Sort((left, right) =>
        {
            var count = right.RunCount.CompareTo(left.RunCount);
            if (count != 0)
            {
                return count;
            }

            return string.CompareOrdinal(string.Join(" > ", left.Milestones), string.Join(" > ", right.Milestones));
        });

        var neverReached = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var storylet in template.Storylets)
        {
            if (!selectedIds.Contains(storylet.Id))
            {
                neverReached.Add(storylet.Id);
            }
        }

        return new HeadlessBatchReport(
            template.ScenarioId,
            template.SessionSeed,
            runs,
            template.MaxSteps,
            reports,
            orders,
            new List<string>(basins),
            new List<string>(neverReached),
            completed,
            stalled);
    }

    public static HeadlessRunReport Run(HeadlessRunConfig config)
    {
        Validate(config);
        SceneBoundary.RequireV2Lifecycle(config.InitialState.Facts, config.InitialState.StepIndex);

        var sessionId = config.SessionId;
        var state = config.InitialState;
        var steps = new List<HeadlessStep>();
        var stalls = new List<HeadlessStall>();
        var milestoneOrder = new List<string>();
        var basinsReached = new SortedSet<string>(StringComparer.Ordinal);
        var stateHashes = new List<string>();
        var recent = new List<RecentBeat>();
        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var advanceTempoId = config.OpeningTempoId;
        var agentsActedThisRound = new HashSet<string>(StringComparer.Ordinal);
        var reactionRoundEpoch = (int?)null;
        var principalCount = config.Setup.Cast.Count(member => member.Principal);
        // LIVENESS (2026-11-22): the running theme counters. The simulator owns its whole beat sequence in one loop, so it
        // carries them in a local instead of re-reading a journal; a real session continues them from its last committed
        // plan (<see cref="ThemeCounters.ReadFromPlan"/>).
        var themeCounters = ThemeCounters.None;

        var factOrdinal = 0;
        Func<string> nextFactId = () =>
        {
            factOrdinal++;
            return $"fact:{sessionId}:{factOrdinal}";
        };

        var termination = HeadlessTermination.MaxSteps;
        var locations = LocationMap.From(config.Locations);
        for (var iteration = 0; iteration < config.MaxSteps; iteration++)
        {
            var stepStartState = state;
            var isClosingStep = state.Completion is not null && state.Completion.ClosingStoryletId is not null;
            var stepIndex = state.StepIndex + 1;
            var clockStart = state.Clock.Minute;
            var clockEnd = clockStart;
            // TIME-SYSTEM-DESIGN section 4.1 (D-006 Phase A): the band and source of this beat's elapsed, journaled with the
            // plan. NOTE the measured divergence this record exists to expose: the headless run draws from a FIXED 10-30
            // minute band, while the live orchestrator draws from the played storylet's own duration+gap (11-36 minutes in
            // the measured night a0be8977). A headless night's clock is therefore not the live night's clock, and the record
            // now says so on every beat instead of leaving it to be inferred.
            var advanceBandMin = 0;
            var advanceBandMax = 0;
            var timeSource = TimeSource.None;
            // STEP 10: the declared night skip this beat's advance applies (0 for every ordinary beat).
            var nightSkip = 0;
            var draws = new List<RngDraw>();

            if (isClosingStep)
            {
                // The closing step plays at the moment its basins were reached; the clock already advanced for it.
                state = WithClock(state, clockEnd);
            }
            else
            {
                // STEP 10: the night's sleep after a `world.*` bedtime beat is a declared skip on this beat's advance —
                // the same rule and the same number the live orchestrator applies, so a headless night and a played night
                // cross the day boundary at the same clock and journal the same facts.
                var nightSkipForAdvance = DayCycle.NightSkipMinutes(config.Timeframe, state);
                advanceBandMin = 10;
                advanceBandMax = 30;
                var advance = WorldAdvancer.Advance(
                    state.Clock,
                    advanceTempoId,
                    new MinuteRange(10, 30),
                    new MinuteRange(0, 0),
                    config.Timeframe,
                    config.SessionSeed,
                    StreamIndex(state, WorldAdvancer.JitterStream),
                    "headless:world-advance",
                    nightSkipForAdvance);

                nightSkip = nightSkipForAdvance;
                clockEnd = advance.ClockEnd.Minute;
                draws.Add(advance.Draw);
                timeSource = nightSkipForAdvance > 0 ? TimeSource.Skip : TimeSource.Draw;
                state = WithClock(state, clockEnd);
            }

            var window = RecentWindow(recent, config.Timeframe);
            var view = new StateCelView(state, config.Settings, config.LocationPrivacy, window);

            var elapsedMinutes = clockEnd - clockStart;
            if (elapsedMinutes > 0 && config.DriftRules.Count > 0)
            {
                var driftBindings = DriftApplier.BindingsFor(
                    config.DriftRules,
                    new List<AgentRuntime>(state.Agents.Values),
                    new List<DyadRuntime>(state.Dyads.Values),
                    new List<CoupleRuntime>(state.Couples.Values));
                var drift = DriftApplier.Apply(
                    (decimal)elapsedMinutes / 60m,
                    config.DriftRules,
                    driftBindings,
                    view,
                    stepIndex,
                    clockEnd,
                    nextFactId);

                if (drift.DimensionUpdates.Count > 0)
                {
                    state = StateCommitter.ApplyDelta(
                        state,
                        new StateDelta(drift.DimensionUpdates, [], [], [], [], []),
                        state.StepIndex,
                        clockEnd,
                        state.Completion,
                        []);
                    view = new StateCelView(state, config.Settings, config.LocationPrivacy, window);
                }
            }

            var agents = DramaStepPlanner.OrderParticipants(config.Setup, state.Agents.Values.ToList());
            var intentions = IntentionCalculator.Compute(agents, config.Storylets, view);
            var intensityWindow = IntensityExecutor.PermittedWindow(config.Timeframe, clockEnd, config.Settings.Intensity);

            var picked = state.Completion is null ? null : state.Completion.ClosingStoryletId;
            var candidates = ClosingCandidates(config.Storylets, picked);
            // 2026-11-21: the headless run has no environment table, so the window/traffic half of the affair reading is
            // absent; the husband's presence and the owner still rank the places exactly as the real path does.
            // D-379 S2b: the husband's visibility comes from the same concealment read the real path passes, so the
            // headless route scoring cannot disagree with the engine's.
            var affairAmbient = AffairPlacement.Ambient(
                agents,
                null,
                null,
                concealment: ConcealmentState.InForce(state),
                placement: config.PlacementPolicy);
            // COHESION STAGE 1: the same thread read the real orchestrator performs, from committed facts only.
            var threadState = SceneThread.Read(state.Facts, stepIndex);
            // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the headless run reads the same timetable as the real
            // orchestrator, so it biases, journals and commits exactly as a played night does.
            var liveArenas = ArenaSchedule.LiveAt(
                config.Activities,
                ArenaSchedule.MinuteOfDay(config.Timeframe, clockEnd));
            var scene = SceneSelectionContext.For(state.Facts, agents, stepIndex, config.PostEncounterPolicy);
            if (scene is { IsOpen: true })
            {
                var situations = config.ActSituations ?? throw ConfigError(
                    "A v2 headless run with an open encounter requires its pinned ActSituation table.");
                scene = DramaStepPlanner.SceneBudget(scene, state, config.Setup, situations);
            }
            var selectionRequest = new SelectionRequest(
                candidates,
                agents,
                intentions,
                view,
                state.Cooldowns,
                config.BoundaryRules,
                config.Tendencies,
                config.Settings,
                config.TendencyInfluenceCap,
                intensityWindow,
                config.ScenarioId,
                picked,
                stepIndex,
                config.SessionSeed,
                StreamIndex(state, StoryletSelector.SelectStream),
                StreamIndex(state, StoryletSelector.TiebreakStream),
                config.Locations,
                scene,
                affairAmbient,
                // THEMES-IGNITE (2026-11-21): the live slots and cooldown heads are a pure read of committed facts, so
                // the headless run ignites, releases and decays exactly as the real orchestrator does. THEME-ARC adds the
                // committed arcs, which is what paces theme life now. LIVENESS adds the dud deadline and the running
                // counters, which this loop carries forward from the previous beat's report.
                ThemeIgnition.Read(state.Facts, stepIndex, []) with { Counters = themeCounters },
                threadState,
                liveArenas,
                AdvanceResponsePolicy: config.AdvanceResponsePolicy,
                FinishMoves: config.FinishMoves,
                FinishPolicy: config.FinishPolicy,
                WatcherTrailPending: WatcherTrailCue.Pending(state.Facts, agents, stepIndex, config.PostEncounterPolicy),
                Setup: config.Setup,
                HusbandInterruptPolicy: config.HusbandInterruptPolicy,
                HusbandInterruptDrawIndex: StreamIndex(state, StoryletSelector.HusbandInterruptStream),
                AgentTiebreakDrawIndex: StreamIndex(state, AgentPolicy.TiebreakStream),
                DisplayConsumedFamilies: DramaStepPlanner.DisplayFamiliesConsumedThisEncounter(state.Facts, agents),
                RoutePolicy: config.RoutePolicy);
            var encounterEpoch = selectionRequest.Scene?.Encounter.Epoch;
            if (encounterEpoch is { } currentEpoch && reactionRoundEpoch != currentEpoch)
            {
                agentsActedThisRound.Clear();
                reactionRoundEpoch = currentEpoch;
            }

            var stepPlan = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
                selectionRequest,
                config.Storylets,
                config.Setup,
                AgentDirected: true,
                AgentsActedThisRound: agentsActedThisRound,
                DisplayConsumedFamilies: selectionRequest.DisplayConsumedFamilies,
                DirectorPolicy: config.DirectorPolicy));
            var selection = stepPlan.Selection;

            if (selection.Result is null)
            {
                // A failed step leaves the committed state unchanged (ARCHITECTURE-V2 section 7): undo the clock advance
                // and any drift this attempt applied before the stall.
                state = stepStartState;
                stalls.Add(new HeadlessStall(stepIndex, clockEnd, selection.Report));
                termination = HeadlessTermination.Stall;
                break;
            }

            var chosen = selection.Result;
            if (chosen.AgentDirection?.ChosenAgentId is { } chosenAgentId)
            {
                agentsActedThisRound.Add(chosenAgentId);
                if (agentsActedThisRound.Count >= principalCount)
                {
                    agentsActedThisRound.Clear();
                }
            }
            else
            {
                agentsActedThisRound.Clear();
            }
            selectedIds.Add(chosen.Storylet.Id);
            // LIVENESS: the counters the beat's report journaled become the next beat's starting totals. A beat whose
            // report is null (a pinned closing) carries no theme model reading, so the totals stay where they were.
            if (chosen.Ignition is { } ignitionReport)
            {
                themeCounters = ignitionReport.Counters;
            }

            var checks = CheckResolver.Resolve(new CheckRequest(
                chosen.Storylet,
                chosen.Bindings,
                view,
                config.Settings.CrossingPropensityScale,
                config.SessionSeed,
                StreamIndex(state, CheckResolver.ChecksStream),
                StreamIndex(state, CheckResolver.NoticingStream)));

            // COHESION STAGE 1: the thread facts this beat commits, computed after the checks because a landed ladder rung
            // changes the thread kind (pressure -> intimacy). A pinned closing beat writes none (an override is not the
            // scene's thread).
            var threadEffects = picked is null
                ? SceneThread.Effects(threadState, chosen.Storylet, chosen.Bindings, checks.Checks)
                : [];

            // The walk is the consequence of the escalation (iteration 6): a refused crossing keeps the pair where they
            // are - the recorded scene stops being the relocation destination and nobody is recorded as arrived.
            var sceneLocationId = chosen.SceneLocationId;
            var arrivedAgentIds = chosen.ArrivedAgentIds;
            if (chosen.Storylet.Payload.Relocation is not null && CrossedAndRefused(chosen.Storylet.Payload, checks.Checks))
            {
                sceneLocationId = ScenePlacement.TryResolve(
                    chosen.Storylet.Payload,
                    chosen.Bindings,
                    state.Agents.Values,
                    locations,
                    chosen.Storylet.Id,
                    allowRelocation: false,
                    affair: AffairPlacement.ForBeat(affairAmbient, chosen.Bindings));
                arrivedAgentIds = [];
            }

            // S4b: a 'private-if-needed' policy that the place already satisfied is not a walk.
            var relocationApplied = ScenePlacement.RelocationApplied(
                chosen.Storylet.Payload,
                chosen.Bindings,
                state.Agents.Values,
                locations,
                sceneLocationId,
                allowRelocation: !(chosen.Storylet.Payload.Relocation is not null
                    && CrossedAndRefused(chosen.Storylet.Payload, checks.Checks)),
                affair: AffairPlacement.ForBeat(affairAmbient, chosen.Bindings))
                // THE PARTY AS CONCURRENT ARENAS: an arena beat's walk to the arena is staged like a relocation's.
                || ScenePlacement.ArenaArrival(chosen.Storylet.Payload, sceneLocationId);
            var maritalRoomScore = locations.TryScore(
                sceneLocationId,
                AffairPlacement.ForBeat(affairAmbient, chosen.Bindings));
            var maritalRoomRisk = maritalRoomScore is not null && maritalRoomScore.MaritalRisk;

            var intensity = IntensityExecutor.Resolve(
                config.Timeframe,
                clockEnd,
                config.Settings.Intensity,
                chosen.Storylet.Payload.IntensityBand,
                config.Rungs,
                // The rung reads the RECORDED SCENE's privacy (section 16.1 rule 1), not the actor's current place.
                IntensityExecutor.ReadContext(
                    view,
                    chosen.Storylet.Payload,
                    chosen.Bindings,
                    PrivacyOf(config.Locations, sceneLocationId)));

            var planTempoId = chosen.Storylet.Payload.Tempo;
            var planTempo = RequireTempo(config.Tempos, planTempoId);
            var displayNames = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in state.Agents)
            {
                displayNames[pair.Key] = pair.Value.DisplayName;
            }

            var (finishChoice, finishEffects, finishDraw) = ResolveFinishForStep(
                chosen.Storylet,
                chosen.Bindings,
                state.Facts,
                agents,
                view,
                config.Locations,
                sceneLocationId,
                config.FinishMoves,
                config.FinishPolicy,
                config.SessionSeed,
                stepIndex);
            if (finishDraw is not null)
            {
                draws.Add(finishDraw);
            }

            var discoveryGround = DiscoveryGround.Resolve(
                chosen.Storylet,
                chosen.Bindings,
                state,
                displayNames);

            RouteReadinessResult? privateRoomReadiness = null;
            if (string.Equals(chosen.Storylet.Id, "world.commit.a-private-room", StringComparison.Ordinal))
            {
                privateRoomReadiness = RouteReadiness.Evaluate(
                    chosen.Storylet,
                    chosen.Bindings,
                    sceneLocationId,
                    selectionRequest,
                    selectionRequest.RoutePolicy!.PrivateRoomMinAdmittedBand);
            }

            var contracts = ContractBuilder.Build(new ContractRequest(
                chosen.Storylet,
                chosen.Bindings,
                checks.Checks,
                checks.Noticing,
                planTempo,
                planTempoId,
                intensity.Rung,
                chosen.BoundaryRuleIds,
                config.Settings.AgentControl,
                displayNames,
                Spouses.Map(state.Couples),
                arrivedAgentIds,
                LabelOf(config.Locations, sceneLocationId),
                RelocationApplied: relocationApplied,
                MaritalRoomRisk: maritalRoomRisk,
                EncounterPlaceLabel: ConfessionGrounding.LatestEncounter(state.Facts, config.Locations).Label,
                Finish: finishChoice,
                // MULTIPLE OTHER MEN (2026-11-23): a two-suitor cast gets the pool binding clause; a single-other night
                // passes one name and its contract is unchanged.
                OtherManNames: OtherManNames(state),
                // THE CHEATING GRADIENT (2026-11-23): her highest betrayal weight and the act, so a confession or a
                // discovery beat names what happened instead of the binary "cheated".
                Betrayal: BetrayalHistory.Of(state, chosen.Bindings),
                PrivateTarget: config.PrivateTarget,
                DiscoveryGround: discoveryGround,
                PrivateRoomAdmittedFamilies: privateRoomReadiness?.AdmittedActFamilies,
                PrivateRoomFinishPermitted: privateRoomReadiness?.FinishPermitted));

            draws.AddRange(chosen.Draws);
            draws.AddRange(checks.Draws);

            var policyContext = new EncounterPolicyContext(config.EncounterPolicies, config.Setup, state,
                config.Settings, config.LocationPrivacy, window,
                config.ExposureRiskPolicy?.HardCeilings?.RequireMaxCoverDiscoverRisk());
            var opensEncounter = selectionRequest.Scene?.IsOpen != true
                && DramaStepPlanner.MayOpenEncounter(
                    chosen.Storylet.Payload,
                    state.Facts,
                    chosen.Bindings);
            var encounter = opensEncounter
                ? (selectionRequest.Scene?.Encounter
                    ?? throw ConfigError($"Storylet '{chosen.Storylet.Id}' opens an encounter without a selection identity.")).Opening()
                : selectionRequest.Scene?.Encounter;
            var encounterId = opensEncounter
                ? EncounterId.ForOpening(stepIndex, encounter!.Number)
                : selectionRequest.Scene?.EncounterId;
            var pendingFrame = opensEncounter
                ? DramaStepPlanner.ResolvePendingFrame(chosen.Storylet, chosen.Bindings, selectionRequest.Scene,
                    policyContext, encounter!.Number, sceneLocationId,
                    chosen.Storylet.Payload.GroupParticipants?.Contains(DramaRoles.Husband, StringComparer.Ordinal) == true)
                : null;
            var routeRelocation = (opensEncounter || selectionRequest.Scene?.IsOpen == true)
                && StoryletRelocations.IsPrivatePolicy(chosen.Storylet.Payload.Relocation)
                    ? chosen.Storylet.Payload.Relocation : null;
            var encounterTransition = DramaStepPlanner.PlanEncounterTransition(
                chosen.Storylet,
                selectionRequest.Scene,
                encounter,
                encounterId,
                pendingFrame,
                routeRelocation,
                routeRelocation is not null
                    && relocationApplied
                    && !StoryletRelocations.IsActThatNeverMoves(chosen.Storylet.Payload));
            pendingFrame = encounterTransition.PendingFrame;
            routeRelocation = encounterTransition.RouteRelocation;

            var plan = new StepPlan(
                $"{StepIdPrefix}:{sessionId}:{stepIndex}",
                stepIndex,
                clockStart,
                clockEnd,
                chosen.Storylet.Id,
                chosen.Storylet.Version,
                sceneLocationId,
                arrivedAgentIds,
                chosen.Bindings,
                checks.Checks,
                contracts.Positions,
                intensity.Rung,
                planTempoId,
                draws,
                // COHESION STAGE 1: a scheduled closing beat is a pin, not a drawn thread beat.
                Picked: picked is not null,
                AgentDirection: chosen.AgentDirection,
                Encounter: encounterTransition.Encounter,
                // THE PARTY AS CONCURRENT ARENAS: the live timetable, journaled with the plan (the same reading the
                // orchestrator records).
                Arenas: ArenaSchedule.Read(liveArenas, agents),
                // TIME-SYSTEM-DESIGN (D-006 Phase A): the beat's time record, in the same shape the live orchestrator writes.
                Time: new BeatTime(clockEnd - clockStart, advanceBandMin, advanceBandMax, timeSource, null, nightSkip),
                EncounterFrame: pendingFrame,
                // D-379 S2: the committed route's plan record, the same decision the live orchestrator journals — the
                // beat's private relocation policy and whether it fired, W6b's act rule included (an act never moves
                // the pair, so an act's declared policy is never a route). The boundary writes the successor frame from it.
                RouteRelocation: routeRelocation,
                RouteApplied: encounterTransition.RouteApplied,
                EncounterId: encounterTransition.EncounterId,
                MaxOtherMen: encounterId is null ? null : config.Setup.MaxOtherMen,
                DiscoveryGround: discoveryGround);

            var commit = DramaStepPlanner.PrepareCommit(stepPlan.CommitPreparation, new CommitInput(
                state,
                plan,
                chosen.Storylet,
                config.FactTypes,
                config.Recognizers,
                config.Storylets,
                checks.Noticing,
                config.Timeframe,
                config.Settings,
                config.LocationPrivacy,
                locations,
                window,
                sceneLocationId,
                nextFactId,
                ExtraEffects: [.. chosen.IgnitionEffects, .. threadEffects, .. finishEffects],
                LiveArenas: liveArenas,
                NightSkipMinutes: nightSkip,
                EncounterPolicyContext: policyContext,
                Awareness: config.AwarenessPolicy,
                HusbandResponse: config.HusbandResponsePolicy,
                Reasons: config.Reasons));

            var milestones = new List<HeadlessMilestone>(commit.Milestones.Count);
            foreach (var milestone in commit.Milestones)
            {
                milestones.Add(new HeadlessMilestone(milestone.RecognizerId, milestone.MilestoneId, milestone.FactId));
                var key = $"{milestone.RecognizerId}:{milestone.MilestoneId}";
                if (!milestoneOrder.Contains(key, StringComparer.Ordinal))
                {
                    milestoneOrder.Add(key);
                }
            }

            var basinKeys = CompletionCheck.BasinKeys(commit.Arcs);
            foreach (var basin in basinKeys)
            {
                basinsReached.Add(basin);
            }

            state = commit.State;
            SceneBoundary.RequireV2Lifecycle(state.Facts, state.StepIndex);

            var completion = CompletionCheck.Evaluate(new CompletionInput(
                state,
                config.Timeframe,
                config.Storylets,
                isClosingStep,
                config.Recognizers,
                CompletionCheck.HorizonMinuteOf(config.Timeframe, config.Activities)));

            // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a terminal basin only OFFERS the ending; the headless run has
            // no operator to take it, so it keeps playing (exactly like an operator who continues). Only the span end
            // schedules the closing into the state, and the next iteration plays it.
            var scheduled = completion.Decision == CompletionDecision.ClosingScheduled
                ? completion.Completion
                : null;
            if (scheduled is not null)
            {
                state = state with { Completion = scheduled };
            }

            // ARCHITECTURE-V2 section 7 stage 2: the next step advances on this beat's tempo (the plan's), and the
            // recent-beat window is the last HistoryWindow.Steps beats with the drawn salience as its tension.
            advanceTempoId = planTempoId;
            recent.Add(new RecentBeat(chosen.Storylet.Payload.Tags, DrawnSalience(chosen)));

            var stateHash = StateHasher.Compute(state);
            stateHashes.Add(stateHash);
            steps.Add(new HeadlessStep(
                stepIndex,
                clockStart,
                clockEnd,
                chosen.Storylet.Id,
                sceneLocationId,
                intensity.Rung,
                isClosingStep,
                new List<RngDraw>(draws),
                milestones,
                basinKeys,
                stateHash,
                chosen.Ignition,
                plan.EncounterId,
                plan.EncounterId is { } recordedEncounter ? EncounterFrame.LatestFor(state.Facts, recordedEncounter) : null,
                finishChoice));

            if (completion.Decision == CompletionDecision.Completed)
            {
                termination = HeadlessTermination.Completed;
                break;
            }
        }

        var neverReached = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var storylet in config.Storylets)
        {
            if (!selectedIds.Contains(storylet.Id))
            {
                neverReached.Add(storylet.Id);
            }
        }

        var finalStateHash = StateHasher.Compute(state);
        var agentIds = new List<string>(state.Agents.Keys);
        return new HeadlessRunReport(
            sessionId,
            config.ScenarioId,
            config.SessionSeed,
            config.MaxSteps,
            termination,
            termination == HeadlessTermination.Completed,
            steps,
            stalls,
            milestoneOrder,
            new List<string>(basinsReached),
            new List<string>(neverReached),
            stateHashes,
            finalStateHash,
            state.StepIndex,
            state.Clock.Minute,
            agentIds);
    }

    private static void Validate(HeadlessRunConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.EncounterPolicies is null)
            throw ConfigError("A v2 headless run requires its pinned EncounterPolicy resolver.");
        if (config.DirectorPolicy is null)
            throw ConfigError("EngineSettings.director is required for headless simulation; director utility and urgency bounds have no code defaults.");
        if (config.PlacementPolicy is null)
            throw ConfigError("EngineSettings.placement is required for headless simulation; affair placement house multipliers have no code defaults.");
        if (config.FinishPolicy is null)
            throw ConfigError("EngineSettings.finish is required for headless simulation; finish heat and refractory policy has no code defaults.");
        if (config.PostEncounterPolicy is null)
            throw ConfigError("EngineSettings.postEncounter is required for headless simulation; post-encounter window bounds have no code defaults.");
        if (config.PrivateTarget is null)
            throw ConfigError("EngineSettings.privateTarget is required for headless simulation; private-channel word and sentence bounds have no code defaults.");
        if (config.AwarenessPolicy is null)
            throw ConfigError("EngineSettings.awareness is required for headless simulation; husband awareness gain policy has no code defaults.");
        ArgumentException.ThrowIfNullOrWhiteSpace(config.SessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.ScenarioId);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.OpeningTempoId);
        ArgumentNullException.ThrowIfNull(config.Locations);
        ArgumentNullException.ThrowIfNull(config.InitialState);
        ArgumentNullException.ThrowIfNull(config.Storylets);
        ArgumentNullException.ThrowIfNull(config.Recognizers);
        ArgumentNullException.ThrowIfNull(config.FactTypes);
        ArgumentNullException.ThrowIfNull(config.BoundaryRules);
        ArgumentNullException.ThrowIfNull(config.Tendencies);
        ArgumentNullException.ThrowIfNull(config.Rungs);
        ArgumentNullException.ThrowIfNull(config.DriftRules);
        ArgumentNullException.ThrowIfNull(config.Timeframe);
        ArgumentNullException.ThrowIfNull(config.Tempos);
        ArgumentNullException.ThrowIfNull(config.Settings);
        ArgumentNullException.ThrowIfNull(config.LocationPrivacy);
        ArgumentNullException.ThrowIfNull(config.Setup);

        if (config.MaxSteps <= 0)
        {
            throw ConfigError($"session '{config.SessionId}' max steps {config.MaxSteps} must be positive.");
        }

        if (config.InitialState.Agents.Count == 0)
        {
            throw ConfigError(
                $"session '{config.SessionId}' has no genesis cast: a headless run needs the accepted genesis state and never fabricates an agent (I-19).");
        }

        if (!string.Equals(config.InitialState.SessionId, config.SessionId, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"session '{config.SessionId}' initial state belongs to session '{config.InitialState.SessionId}'.");
        }

        if (config.InitialState.StepIndex < 0)
        {
            throw ConfigError($"session '{config.SessionId}' initial step index {config.InitialState.StepIndex} is negative.");
        }

        if (config.InitialState.Clock.Minute < 0)
        {
            throw ConfigError($"session '{config.SessionId}' initial clock minute {config.InitialState.Clock.Minute} is negative.");
        }

        if (config.Storylets.Count == 0)
        {
            throw ConfigError($"session '{config.SessionId}' has no resolved storylets.");
        }

        if (config.Rungs.Count == 0)
        {
            throw ConfigError($"session '{config.SessionId}' has no resolved intensity rungs.");
        }

        if (!config.Tempos.ContainsKey(config.OpeningTempoId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.TempoBounds}', EntryId='{config.OpeningTempoId}'.");
        }

        if (config.Timeframe.SpanMinutes <= 0)
        {
            throw ConfigError($"session '{config.SessionId}' timeframe span {config.Timeframe.SpanMinutes} must be positive.");
        }

        var places = LocationMap.From(config.Locations);
        if (config.Locations.Count == 0)
        {
            throw ConfigError($"session '{config.SessionId}' declares no locations; a beat always happens somewhere.");
        }

        if (config.InitialState.Agents.Count == 0)
        {
            throw ConfigError(
                $"session '{config.SessionId}' has no genesis cast: a headless run needs the accepted genesis state and never fabricates an agent (I-19).");
        }

        foreach (var agent in config.InitialState.Agents.Values)
        {
            if (agent.LocationId is not null && !places.Exists(agent.LocationId))
            {
                throw ConfigError(
                    $"session '{config.SessionId}' agent '{agent.AgentId}' starts at '{agent.LocationId}', which the "
                    + "declared locations do not contain.");
            }
        }

        if (config.TendencyInfluenceCap < 0m || config.TendencyInfluenceCap > 1m)
        {
            throw ConfigError(
                $"session '{config.SessionId}' tendency influence cap {config.TendencyInfluenceCap} is outside 0..1.");
        }
    }

    /// <summary>
    /// A storylet that declares <c>closesBasins</c> is a closing, not a situation: completion schedules it, and it is
    /// only ever evaluated when it was picked. Ordinary selection therefore never sees it (A-42: the basins pick the
    /// closing), which keeps a closing from surfacing as an unrelated world event.
    /// </summary>
    private static IReadOnlyList<StoryletEntry> ClosingCandidates(IReadOnlyList<StoryletEntry> storylets, string? picked)
    {
        if (picked is not null)
        {
            return storylets;
        }

        var candidates = new List<StoryletEntry>(storylets.Count);
        foreach (var storylet in storylets)
        {
            if (storylet.Payload.ClosesBasins is null || storylet.Payload.ClosesBasins.Count == 0)
            {
                candidates.Add(storylet);
            }
        }

        return candidates;
    }

    private static DramaState WithClock(DramaState state, int clockMinute)
        => state with { Clock = new WorldClock(clockMinute) };

    private static long StreamIndex(DramaState state, string stream)
    {
        if (state.Rng.TryGetValue(stream, out var index))
        {
            return index;
        }

        return 0L;
    }

    private static RecentBeatWindow RecentWindow(IReadOnlyList<RecentBeat> beats, TimeframeProfile timeframe)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);
        var tension = 0m;
        var considered = 0;

        for (var index = beats.Count - 1; index >= 0 && considered < timeframe.HistoryWindow.Steps; index--)
        {
            considered++;
            foreach (var tag in beats[index].Tags)
            {
                tags.Add(tag);
            }

            tension += beats[index].Salience;
        }

        return new RecentBeatWindow(tension, tags);
    }

    private static decimal DrawnSalience(SelectionResult chosen)
    {
        var report = chosen.Report;
        if (report.Drawn is null)
        {
            throw ConfigError("a successful selection report has no drawn storylet.");
        }

        EligibilityCandidate? firstMatch = null;
        foreach (var candidate in report.Candidates)
        {
            if (!string.Equals(candidate.StoryletId, report.Drawn, StringComparison.Ordinal))
            {
                continue;
            }

            if (firstMatch is null)
            {
                firstMatch = candidate;
            }

            if (BindingsMatch(candidate.Bindings, chosen.Bindings))
            {
                return candidate.Salience;
            }
        }

        if (firstMatch is not null)
        {
            return firstMatch.Salience;
        }

        throw ConfigError($"the drawn storylet '{report.Drawn}' is not among the eligibility candidates.");
    }

    private static bool BindingsMatch(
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

    public static (FinishChoice? Choice, IReadOnlyList<string> Effects, RngDraw? Draw) ResolveFinishForStep(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        ICelState view,
        IReadOnlyList<LocationDefinition> locations,
        string? sceneLocationId,
        IReadOnlyList<FinishMove>? finishMoves,
        FinishSettings? finishPolicy,
        ulong sessionSeed,
        int stepIndex)
    {
        var isFinishRenderer = storylet.Payload.Tags.Contains("finish-renderer", StringComparer.Ordinal);
        var isHerFinish = storylet.Payload.Tags.Contains("finish-her", StringComparer.Ordinal);
        var isFinishBeat = isFinishRenderer
            || (storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal)
                && !storylet.Payload.Effects.Any(effect => effect.Contains("fact('finish'", StringComparison.Ordinal)));
        if (!isFinishBeat || finishMoves is not { Count: > 0 })
        {
            return (null, [], null);
        }

        var wifeId = bindings.TryGetValue(DramaRoles.Wife, out var boundWife) ? boundWife : null;
        var initiatorRole = storylet.Payload.Initiator.Role;
        string? finishingManId = null;
        if (initiatorRole is not null
            && DramaRoles.IsOtherMan(initiatorRole)
            && bindings.TryGetValue(initiatorRole, out var boundFinisher))
        {
            finishingManId = boundFinisher;
        }
        else if (DramaRoles.OtherBinding(bindings) is { } otherBinding)
        {
            finishingManId = otherBinding.Value;
        }

        if (wifeId is null || finishingManId is null)
        {
            if (isFinishRenderer && !isHerFinish)
            {
                var wifeLabel = wifeId is null ? "(missing)" : wifeId;
                var manLabel = finishingManId is null ? "(missing)" : finishingManId;
                throw new DramaConfigurationException(
                    "DRAMA-CFG-004",
                    $"Selected finish renderer '{storylet.Id}' at step {stepIndex} has incomplete role bindings "
                    + $"(wife='{wifeLabel}', finishingMan='{manLabel}'); refusing to commit a finish beat without a finish fact.");
            }

            return (null, [], null);
        }

        var openCode = ActContinuity.Open(facts, wifeId, finishingManId)?.Code;
        var ownerMoves = FinishMoveSelector.ForOwner(storylet.Id, finishMoves);
        var finishRequest = ownerMoves.Count > 0
            ? FinishMoveSelector.ForState(agents, wifeId, finishingManId, openCode, ownerMoves)
            : null;
        if (finishRequest is null)
        {
            if (isFinishRenderer && !isHerFinish)
            {
                var openCodeLabel = openCode is null ? "(none)" : openCode;
                throw new DramaConfigurationException(
                    "DRAMA-CFG-004",
                    $"Selected finish renderer '{storylet.Id}' at step {stepIndex} resolved no finish move request "
                    + $"for wife '{wifeId}' and finishing man '{finishingManId}' "
                    + $"(openActCode='{openCodeLabel}', ownerMoves={ownerMoves.Count}); refusing to commit a finish beat without a finish fact.");
            }

            return (null, [], null);
        }

        var scenePrivacy = PrivacyOf(locations, sceneLocationId);
        if (scenePrivacy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-FINISH-001",
                $"The finish scene '{sceneLocationId}' has no authored privacy; the wife-heat gate has no default.");
        }

        var wifeHeat = FinishSelectionPolicy.WifeHeat(view, wifeId, finishingManId, scenePrivacy.Value);
        var permitted = DramaStepPlanner.PermittedFinishes(finishRequest, wifeHeat, finishPolicy!);
        var finishChoice = DramaStepPlanner.ChooseFinishMoveDeterministically(
            finishRequest,
            permitted,
            finishPolicy!,
            unchecked((long)sessionSeed),
            stepIndex,
            out var finishDraw);
        return (finishChoice, FinishEffectsFor(storylet, finishChoice), finishDraw);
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
        var initiatorRole = storylet.Payload.Initiator.Role;
        var otherRole = initiatorRole is not null && DramaRoles.IsOtherMan(initiatorRole)
            ? initiatorRole
            : DramaRoles.Other;
        var args = new List<string>
        {
            isHer ? "a: wife" : $"a: {otherRole}",
            isHer ? $"b: {otherRole}" : "b: wife",
            $"place: {CelLiteral(choice.Move.Key)}",
            $"act: {CelLiteral(choice.ActFamily)}",
            $"willingness: {CelLiteral(choice.Willingness)}",
            $"control: {CelLiteral(choice.Control)}",
            $"receptivity: {CelLiteral(choice.Receptivity)}",
            $"volume: agent({otherRole}).sex.ejaculationIntensity",
            "scene: world.scene.number",
        };
        if (choice.Facial is { Length: > 0 } facial)
        {
            args.Add($"face: {CelLiteral(facial)}");
        }

        if (choice.Swallow)
        {
            args.Add("swallow: 'yes'");
        }

        return [$"fact('finish', {{{string.Join(", ", args)}}}, channel: 'Public')"];
    }

    private static string CelLiteral(string value)
        => "'" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal) + "'";

    /// <summary>
    /// True when a CROSSING check decided the escalation did not land (the resolved outcome is not the declared check's
    /// first, landing, branch). A refused crossing keeps the pair where they are (iteration 6).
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

    /// <summary>The authored privacy of the plan's recorded place; null when the setup does not declare it.</summary>
    private static decimal? PrivacyOf(IReadOnlyList<LocationDefinition> locations, string? locationId)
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

    private static string? LabelOf(IReadOnlyList<LocationDefinition> locations, string? locationId)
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

    private static TempoBounds RequireTempo(IReadOnlyDictionary<string, TempoBounds> tempos, string tempoId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tempoId);
        if (tempos.TryGetValue(tempoId, out var tempo))
        {
            return tempo;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.TempoBounds}', EntryId='{tempoId}'.");
    }

    private sealed record RecentBeat(
        IReadOnlyList<string> Tags,
        decimal Salience);

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the scenario's other men in pool order, for the contract builder's binding clause.
    /// The clause is emitted only when there are two or more, so a single-other cast keeps its exact contract.
    /// </summary>
    private static IReadOnlyList<string> OtherManNames(DramaState state)
    {
        var others = new List<AgentRuntime>(2);
        foreach (var agent in state.Agents.Values)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                others.Add(agent);
            }
        }

        others.Sort((left, right) => DramaRoles.PoolOrder(left.Role).CompareTo(DramaRoles.PoolOrder(right.Role)));
        return others.Select(agent => agent.DisplayName).ToList();
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
