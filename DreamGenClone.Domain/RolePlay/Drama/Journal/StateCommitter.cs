using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using ArcRecognizerPass = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// The inputs of one commit (ARCHITECTURE-V2 section 7 stage 10). <paramref name="WithheldOutcomeCheckIds"/> is the
/// step's withheld set in the vocabulary of <see cref="WithheldOutcomeKeys"/>: a planned check id whose branch the
/// extraction did not confirm, or a fact-type key whose prose-originated claim is <c>Interpretive</c> and plan-less
/// (ARCHITECTURE-V2 section 14, amended 2026-11-10). Either way the named effects are not applied.
/// </summary>
public sealed record CommitInput(
    DramaState State,
    StepPlan Plan,
    StoryletEntry Storylet,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ResolvedNoticing> Noticing,
    TimeframeProfile Timeframe,
    SessionSettings Settings,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    LocationMap Locations,
    RecentBeatWindow Recent,
    string SceneLocationId,
    Func<string> NextFactId,
    IReadOnlyList<string>? WithheldOutcomeCheckIds = null,

    string? SceneSatiety = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): engine effects the director adds to the beat (the <c>theme-ignited</c> fact). They are
    /// evaluated with the storylet's own effects, so they receive ids, channels, the scene stamp and the journal entry by
    /// the same path, and replay reproduces them without a second writer.
    /// </summary>
    IReadOnlyList<string>? ExtraEffects = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the scenario's activity arenas LIVE at the beat's clock, read by the
    /// caller through <see cref="ArenaSchedule.LiveAt"/>. The commit's <see cref="ArenaPass"/> writes
    /// <c>both-absent(wife, husband)</c> from them; null/empty means the scenario declares no schedule (the campground,
    /// a fixture), which writes nothing and leaves the rest of the commit untouched.
    /// </summary>
    IReadOnlyList<ActivityArena>? LiveArenas = null,
    /// <summary>
    /// STEP 10 (TIME-AND-OCCASIONS Ã‚Â§3.1): the night's sleep this beat's world advance applied because the previous
    /// committed beat ended the day with a <c>dayEnd</c> world beat. It is the same number the caller passed to
    /// <see cref="WorldAdvancer.Advance"/> (the plan's ClockStart..ClockEnd already contains it), carried here only so the
    /// day boundary's journal line can say WHY the day ended (<c>night</c> versus the clock's own end).
    /// </summary>
    int NightSkipMinutes = 0,
    /// <summary>
    /// D-122 change 4 (2026-11-28): THE LAST ATTEMPT VERIFIED. Threaded from the repair loop's final verification record rather
    /// than inferred, because the rung is written by the generic effect executor from the storylet's own effects and the committer
    /// never mentions <c>intimacy-step</c> itself. When false the executor skips <c>fact('intimacy-step', ...)</c> - the page
    /// happened, the rung was not earned - and every other effect still applies. Default true keeps every older caller identical.
    /// </summary>
    bool Verified = true,
    EncounterPolicyContext? EncounterPolicyContext = null,
    AwarenessSettings? Awareness = null,
    /// <summary>
    /// D-621 R2-04 (Option 3): the authored husband response thresholds. Required when this commit's watcher pass
    /// resolves a watch-response; a missing policy fails DRAMA-CFG-002 rather than using code thresholds. Null is
    /// legal for callers whose beat has no watcher witness.
    /// </summary>
    HusbandResponseSettings? HusbandResponse = null,
    /// <summary>
    /// D-618 (A2-02): the pinned reason definitions the commit evaluates after its facts land (entry/exit activation,
    /// progress rules, drift). Null means no reason definitions were supplied and no reason evaluation runs; a pack with
    /// no reasons passes an empty list. The update list rides <see cref="CommitResult.ReasonUpdates"/> so the journal can
    /// replay it without re-evaluating.
    /// </summary>
    IReadOnlyList<ReasonDefinitionEntry>? Reasons = null);

/// <summary>One entry of the ordered commit log, so the fixed ARCH-7 order is observable and testable.</summary>
public sealed record CommitStep(string Stage, string Detail);

/// <summary>
/// A committed extraction fact the commit boundary refused, by name. It is a rejection of a CLAIM, never of the step:
/// the prose stands, the fact does not enter state, and every other fact of the step still commits (ARCHITECTURE-V2
/// section 14's per-fact-claim rule). <see cref="Code"/> is <see cref="StateCommitter.UnknownAgentArgumentCode"/> today.
/// </summary>
public sealed record FactRejection(
    string Code,
    string FactId,
    string FactTypeId,
    string Argument,
    string Value,
    string Reason);

/// <summary>The committed state plus every delta the journal records.</summary>
public sealed record CommitResult(
    DramaState State,
    IReadOnlyList<CommitStep> Steps,
    IReadOnlyList<Fact> NewFacts,
    IReadOnlyList<DimensionUpdate> DimensionUpdates,
    IReadOnlyList<BeliefUpdate> BeliefUpdates,
    IReadOnlyList<MilestoneUpdate> Milestones,
    IReadOnlyList<CooldownUpdate> Cooldowns,
    IReadOnlyList<MoveUpdate> Moves,
    IReadOnlyList<ArcInstance> Arcs,
    Completion? Completion,
    IReadOnlyList<PresenceRejection> PresenceRejections,
    IReadOnlyList<FactRejection> FactRejections,
    IReadOnlyList<ReasonTrackUpdate>? ReasonUpdates = null);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 7 stage 10: the state committer. It applies a step in the fixed order ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â
/// <b>effects</b> (storylet effects then the committed outcome branches), <b>perception</b> (a perceiver's belief updates
/// before any influence on that perceiver), <b>milestones</b> (the storylet's declared milestone facts), <b>arc
/// recognition</b>, and <b>cooldowns</b> ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â and returns a new <see cref="DramaState"/> plus every delta. A reached basin
/// closes that arc; the session's closing is scheduled only at the timeline's end. Pure: it reads the pre-step state for
/// every effect (the deltas compose), never mutates the input state, never reads a wall clock, and never generates an id
/// (the caller supplies the id sequence).
/// </summary>
public static class StateCommitter
{
    private static bool IsWillingSlipFact(Fact fact)
    {
        if (!string.Equals(fact.FactTypeId, SceneBoundary.RouteOpenerFactType, StringComparison.Ordinal))
        {
            return false;
        }
        return !fact.Args.TryGetValue("how", out var how)
            || how is not string text
            || !string.Equals(text, "talk", StringComparison.Ordinal);
    }

    /// <summary>The provenance recorded on every fact and dimension this committer commits.</summary>
    public const string Provenance = "Engine";

    /// <summary>The fact type a <c>milestone()</c> effect records (DATA-MODEL 5.5).</summary>
    public const string MilestoneFactType = "milestone";

    /// <summary>
    /// The code a fact is refused with when one of its Agent-typed arguments names nobody in the session. The fact is
    /// dropped by name; the step commits (see <see cref="FactRejection"/>).
    /// </summary>
    public const string UnknownAgentArgumentCode = "DRAMA-EXT-002";

    /// <summary>The perceiver binding a fact type's <c>influence</c> effects read (DATA-MODEL 3.2 <c>influence.perceiver</c>).</summary>
    public const string PerceiverBinding = "perceiver";

    /// <summary>The observer value that means every perceiver (DATA-MODEL 3.2).</summary>
    public const string AnyPerceiver = "AnyPerceiver";

    public static CommitResult Commit(CommitInput input) => Commit(input, []);

    /// <summary>
    /// T-S2-39 / ARCHITECTURE-V2 section 14: commits the extracted load-bearing facts the reconciliation accepted in the
    /// same fixed order as the engine's own effects. They join the fact list before the fact-type effect and perception
    /// passes, so their declared effects and their perceiver-scoped influence apply exactly like an engine fact's.
    /// </summary>
    public static CommitResult Commit(CommitInput input, IReadOnlyList<Fact> committedFacts)
    {
        ArgumentNullException.ThrowIfNull(committedFacts);
        return CommitCore(input, committedFacts);
    }

    private static CommitResult CommitCore(CommitInput input, IReadOnlyList<Fact> committedFacts)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.State);
        ArgumentNullException.ThrowIfNull(input.Plan);
        ArgumentNullException.ThrowIfNull(input.Storylet);
        ArgumentNullException.ThrowIfNull(input.FactTypes);
        if (input.Recognizers is null)
        {
            throw ConfigError("CommitInput.Recognizers is required; arc recognition has no code default.");
        }

        ArgumentNullException.ThrowIfNull(input.Storylets);
        ArgumentNullException.ThrowIfNull(input.Noticing);
        ArgumentNullException.ThrowIfNull(input.Timeframe);
        ArgumentNullException.ThrowIfNull(input.Settings);
        ArgumentNullException.ThrowIfNull(input.LocationPrivacy);
        ArgumentNullException.ThrowIfNull(input.Locations);
        ArgumentNullException.ThrowIfNull(input.Recent);
        ArgumentNullException.ThrowIfNull(input.NextFactId);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.SceneLocationId);

        var ctx = new CommitContext(input);

        // Pass 1: extraction claim identity & contextual gate (DRAMA-EXT-001/002/003, withheld keys, stance guard).
        var gated = ExtractionClaimGate.Evaluate(input, committedFacts, ctx.Withheld);
        ctx.RejectedFacts.AddRange(gated.Rejections);
        ctx.Steps.AddRange(gated.Steps);

        // Pass 2: Stage 0 relocation/arena, Stage 1 storylet/outcome/extra effects, Stage 1b extraction claims.
        ComposeEffects(ctx, gated);

        // Pass 3: Stage 1c/1d presence resolution and gathered/pair placement integrity.
        ApplyPresenceIntegrity(ctx);

        // Pass 4: Stage 2a FactType effects and Stage 2b perceiver beliefs (with D-514 concrete evidence) & influence.
        ApplyPerceptionAndBeliefs(ctx);

        // Pass 5: Stage 2b-ter/bis post-crossing & betrayal, Stage 2c sightings, Stage 2d watcher pass, Stage 2e suspicion & acceptance.
        ApplyWatcherAndKnowledge(ctx);

        // Pass 6: Stage 2f/2g arenas & group, Stage 3 milestones, beat bookkeeping & anticipation, Stage 4 DQ-11 ArcRecognizer, Stage 5 cooldowns.
        ApplyWorldProjections(ctx);

        // Pass 7: Stage 6 scene boundary lifecycle (over post-bookkeeping state/view) and concealed watcher return.
        ApplySceneLifecycle(ctx);

        // Pass 8: Stage 6a-6d post-encounter release, unfinished, awakening drift, dyad history, day cycle.
        ApplyPostEncounterAndDayCycle(ctx);

        // Pass 9: single final state composition.
        return ComposeNextState(ctx);
    }

    private sealed class CommitContext
    {
        public CommitInput Input { get; }
        public HashSet<string>? Withheld { get; }
        public EffectContext EffectContext { get; }
        public StateCelView View { get; }
        public List<CommitStep> Steps { get; } = [];
        public List<DimensionUpdate> DimensionUpdates { get; } = [];
        public List<Fact> NewFacts { get; } = [];
        public List<BeliefUpdate> BeliefUpdates { get; } = [];
        public List<MilestoneUpdate> MilestoneUpdates { get; } = [];
        public List<CooldownUpdate> CooldownUpdates { get; } = [];
        public List<MoveUpdate> Moves { get; } = [];
        public List<PresenceRejection> PresenceRejections { get; } = [];
        public List<FactRejection> RejectedFacts { get; } = [];
        public SortedDictionary<string, string?> WorkingLocations { get; }
        public SortedDictionary<string, string?> PostBoundaryLocations { get; set; }
        public DramaState IntermediateState { get; set; }
        public StateCelView ArcView { get; set; }
        public IReadOnlyList<ArcInstance> RecognizedArcs { get; set; } = [];
        public IReadOnlyList<ArcInstance>? NextArcs { get; set; }

        public CommitContext(CommitInput input)
        {
            Input = input;
            if (input.WithheldOutcomeCheckIds is { Count: > 0 })
            {
                Withheld = new HashSet<string>(input.WithheldOutcomeCheckIds, StringComparer.Ordinal);
            }

            WorkingLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
            foreach (var pair in input.State.Agents)
            {
                WorkingLocations[pair.Key] = pair.Value.LocationId;
            }

            PostBoundaryLocations = new SortedDictionary<string, string?>(WorkingLocations, StringComparer.Ordinal);
            EffectContext = new EffectContext(input.Plan.StepIndex, input.Plan.ClockEnd, Provenance, input.NextFactId)
            {
                SceneLocationId = input.Plan.SceneLocationId,
                Locations = input.Locations,
            };
            View = new StateCelView(input.State, input.Settings, input.LocationPrivacy, input.Recent);
            IntermediateState = input.State;
            ArcView = View;
        }

        public void Absorb(StateDelta delta)
        {
            DimensionUpdates.AddRange(delta.DimensionUpdates);
            foreach (var fact in delta.NewFacts)
            {
                NewFacts.Add(fact with { Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "an engine effect") });
            }

            BeliefUpdates.AddRange(delta.BeliefUpdates);
            MilestoneUpdates.AddRange(delta.MilestoneUpdates);
            CooldownUpdates.AddRange(delta.CooldownUpdates);
            Moves.AddRange(delta.Moves);

            // A declared effect's movement is AUTHORITY for this beat; updating WorkingLocations here keeps it current
            // before Pass 3 placement snapshots run (session 6064da8e steps 7/9).
            foreach (var move in delta.Moves)
            {
                WorkingLocations[move.AgentId] = move.LocationId;
            }
        }
    }

    // --- Pass 2: Stage 0 relocation/arena, Stage 1 storylet/outcome/extra effects, Stage 1b extraction claims. ---
    private static void ComposeEffects(CommitContext ctx, ExtractionClaimGateResult gated)
    {
        var input = ctx.Input;

        // Stage 0: declared relocation / arena arrival.
        var relocatedTo = input.Plan.SceneLocationId;
        if ((input.Storylet.Payload.Relocation is not null || input.Storylet.Payload.Arena is not null)
            && !string.IsNullOrWhiteSpace(relocatedTo))
        {
            foreach (var agentId in input.Plan.ArrivedAgentIds)
            {
                if (ctx.WorkingLocations.TryGetValue(agentId, out var current)
                    && string.Equals(current, relocatedTo, StringComparison.Ordinal))
                {
                    continue;
                }

                ctx.WorkingLocations[agentId] = relocatedTo;
                ctx.Moves.Add(new MoveUpdate(agentId, relocatedTo));
                ctx.Steps.Add(new CommitStep("relocation", $"{agentId}:{relocatedTo}"));
            }
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in input.Plan.RoleBindings)
        {
            bindings[pair.Key] = pair.Value;
        }

        // Stage 1: storylet effects, confirmed outcome branch effects, and engine extra effects.
        var effects = new List<CelExpression>();
        foreach (var source in input.Storylet.Payload.Effects)
        {
            if (!input.Verified && source.Contains("intimacy-step", StringComparison.Ordinal))
            {
                ctx.Steps.Add(new CommitStep("effects", "rung-not-verified"));
                continue;
            }

            effects.Add(CelParser.Parse(source));
        }

        foreach (var check in input.Plan.Checks)
        {
            if (ctx.Withheld is not null && ctx.Withheld.Contains(check.CheckId))
            {
                ctx.Steps.Add(new CommitStep("effects", $"outcome-withheld:{check.CheckId}"));
                continue;
            }

            var outcome = FindOutcome(input.Storylet, check);
            foreach (var source in outcome.Effects)
            {
                if (!input.Verified && source.Contains("intimacy-step", StringComparison.Ordinal))
                {
                    ctx.Steps.Add(new CommitStep("effects", $"rung-not-verified:{check.CheckId}"));
                    continue;
                }

                effects.Add(CelParser.Parse(source));
            }

            ctx.Steps.Add(new CommitStep("effects", $"outcome:{check.CheckId}={check.OutcomeId}"));
        }

        if (input.ExtraEffects is { Count: > 0 } extraEffects)
        {
            foreach (var source in extraEffects)
            {
                if (gated.LandedAct
                    && (source.Contains("fact('advance-refused'", StringComparison.Ordinal)
                        || source.Contains("fact('boundary-asserted'", StringComparison.Ordinal)))
                {
                    ctx.Steps.Add(new CommitStep("effects", "engine:contradictory-refusal-suppressed"));
                    continue;
                }

                effects.Add(CelParser.Parse(source));
                ctx.Steps.Add(new CommitStep("effects", "engine:" + source));
            }
        }

        ctx.Absorb(CelEffects.Apply(effects, ctx.View, bindings, ctx.EffectContext, DimensionRegistry.ResolveNumericSpec));

        // D-592: stamp the plan's verified observation link onto the engine-written discovery `noticed` fact.
        if (input.Plan.DiscoveryGround is { } discoveryGround)
        {
            for (var i = 0; i < ctx.NewFacts.Count; i++)
            {
                var candidate = ctx.NewFacts[i];
                if (string.Equals(candidate.FactTypeId, "noticed", StringComparison.Ordinal)
                    && string.Equals(candidate.Provenance, Provenance, StringComparison.Ordinal)
                    && candidate.Args.TryGetValue("source", out var rawSource)
                    && string.Equals(rawSource as string, DiscoveryGround.DiscoverySourceValue, StringComparison.Ordinal))
                {
                    var linkedArgs = new SortedDictionary<string, object>(candidate.Args, StringComparer.Ordinal)
                    {
                        ["observationId"] = discoveryGround.ObservationFactId,
                        ["other"] = discoveryGround.OtherAgentId,
                    };
                    ctx.NewFacts[i] = candidate with { Args = linkedArgs };
                    ctx.Steps.Add(new CommitStep(
                        "discovery-ground",
                        $"{candidate.FactId}:{discoveryGround.ObservationFactId}:{discoveryGround.OtherAgentId}"));
                }
            }
        }

        // D-601: stamp the engine-resolved cover zone id and kind onto cover-taking facts so committed cover state
        // matches the actual room-graph CoverZone instead of a hardcoded storylet literal ('table').
        if (input.Plan.Brief?.FacadeSightline is { } coverSightline
            && FacadeCover.IsCoverTakeBeat(input.Storylet))
        {
            var isFacadeBrief = string.Equals(input.Plan.Brief.ActKind, "facade", StringComparison.Ordinal);
            for (var i = 0; i < ctx.NewFacts.Count; i++)
            {
                var candidate = ctx.NewFacts[i];
                if (!string.Equals(candidate.Provenance, Provenance, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(candidate.FactTypeId, FacadeCover.CoverFactType, StringComparison.Ordinal)
                    && candidate.Args.TryGetValue("kind", out var rawKind)
                    && rawKind is string kindText
                    && !string.Equals(kindText, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase))
                {
                    var stampedArgs = new SortedDictionary<string, object>(candidate.Args, StringComparer.Ordinal)
                    {
                        ["kind"] = coverSightline.ZoneKind,
                        [FacadeCover.ZoneIdArg] = coverSightline.ZoneId,
                    };
                    if (isFacadeBrief)
                    {
                        stampedArgs[FacadeCover.ScopeArg] = FacadeCover.FacadeScope;
                    }

                    ctx.NewFacts[i] = candidate with { Args = stampedArgs };
                    ctx.Steps.Add(new CommitStep(
                        "facade-cover-zone",
                        $"{candidate.FactId}:{coverSightline.ZoneId}:{coverSightline.ZoneKind}"));
                }
                else if (string.Equals(candidate.FactTypeId, FacadeCover.CoverChangeFactType, StringComparison.Ordinal)
                    && candidate.Args.TryGetValue("how", out var rawHow)
                    && string.Equals(rawHow as string, FacadeCover.TakenHow, StringComparison.Ordinal))
                {
                    var stampedArgs = new SortedDictionary<string, object>(candidate.Args, StringComparer.Ordinal)
                    {
                        ["to"] = coverSightline.ZoneKind,
                        [FacadeCover.ZoneIdArg] = coverSightline.ZoneId,
                    };
                    if (isFacadeBrief)
                    {
                        stampedArgs[FacadeCover.ScopeArg] = FacadeCover.FacadeScope;
                    }

                    ctx.NewFacts[i] = candidate with { Args = stampedArgs };
                    ctx.Steps.Add(new CommitStep(
                        "facade-cover-zone",
                        $"{candidate.FactId}:{coverSightline.ZoneId}:{coverSightline.ZoneKind}"));
                }
            }
        }

        // Stage 1b: append gated extraction claims (after checking against any same-step engine stance advance).
        var (keptExtract, sameStepRejections, sameStepSteps) =
            ExtractionClaimGate.FilterSameStepStanceRegressions(gated.AcceptedFacts, input.State, ctx.NewFacts);
        ctx.RejectedFacts.AddRange(sameStepRejections);
        ctx.Steps.AddRange(sameStepSteps);
        foreach (var typed in keptExtract)
        {
            ctx.NewFacts.Add(typed);
            ctx.Steps.Add(new CommitStep("extract", typed.FactId));
        }
    }

    // --- Pass 3: presence resolution and gathered/pair placement integrity. ---
    private static void ApplyPresenceIntegrity(CommitContext ctx)
    {
        var input = ctx.Input;

        var placedLocations = new SortedDictionary<string, string?>(ctx.WorkingLocations, StringComparer.Ordinal);
        var presence = PresenceResolver.Apply(
            ctx.NewFacts,
            ctx.WorkingLocations,
            input.SceneLocationId,
            input.Locations,
            (factTypeId, _) => FindFactTypeOrNull(input.FactTypes, factTypeId),
            agentId => input.State.Agents.TryGetValue(agentId, out var agent) && agent.Principal);

        var gathered = GatheredIntegrity.Filter(
            ctx.NewFacts,
            placedLocations,
            presence.Moves,
            input.Plan.ArrivedAgentIds,
            input.SceneLocationId);
        var pairPlaced = PairPlacementIntegrity.Filter(
            gathered.Kept,
            placedLocations,
            input.Plan.RoleBindings,
            input.SceneLocationId,
            PlannedMoverIds(input.Plan, ctx.Moves),
            PrincipalIds(input.State),
            PairPlacementIntegrity.MoversOf(input.Storylet),
            PairPlacementIntegrity.IsWorldMovement(input.Storylet));
        var keptPresence = pairPlaced.Kept;

        if (gathered.Dropped.Count > 0 || pairPlaced.Dropped.Count > 0)
        {
            ctx.WorkingLocations.Clear();
            foreach (var pair in placedLocations)
            {
                ctx.WorkingLocations[pair.Key] = pair.Value;
            }

            foreach (var move in keptPresence)
            {
                ctx.WorkingLocations[move.AgentId] = move.LocationId;
            }
        }

        if (keptPresence.Count > 0)
        {
            ctx.Moves.AddRange(keptPresence);
            foreach (var move in keptPresence)
            {
                ctx.Steps.Add(new CommitStep("presence", move.LocationId is null ? $"{move.AgentId}:off-stage" : $"{move.AgentId}:{move.LocationId}"));
            }
        }

        foreach (var move in gathered.Dropped)
        {
            ctx.Steps.Add(new CommitStep("presence-rejected", $"{GatheredIntegrity.Code}:{move.AgentId}"));
        }

        foreach (var move in pairPlaced.Dropped)
        {
            ctx.Steps.Add(new CommitStep("presence-rejected", $"{PairPlacementIntegrity.Code}:{move.AgentId}"));
        }

        if (presence.Rejections.Count > 0)
        {
            ctx.PresenceRejections.AddRange(presence.Rejections);
            foreach (var rejection in presence.Rejections)
            {
                ctx.Steps.Add(new CommitStep("presence-rejected", rejection.Code));
            }
        }
    }

    // --- Pass 4: Stage 2a FactType effects and Stage 2b perception beliefs (with D-514 concrete evidence) & influence. ---
    private static void ApplyPerceptionAndBeliefs(CommitContext ctx)
    {
        var input = ctx.Input;

        // Stage 2a: the fact types' own effects, read with each primary fact's args bound.
        var primaryFacts = new List<Fact>(ctx.NewFacts);
        foreach (var fact in primaryFacts)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal)
                || SceneThread.IsThreadFactType(fact.FactTypeId)
                || DayCycle.IsDayFactType(fact.FactTypeId))
            {
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Effects.Count == 0)
            {
                continue;
            }

            var factEffects = new List<CelExpression>(factType.Effects.Count);
            foreach (var source in factType.Effects)
            {
                factEffects.Add(CelParser.Parse(source));
            }

            ctx.Absorb(CelEffects.Apply(factEffects, ctx.View, FactBindings(fact), ctx.EffectContext, DimensionRegistry.ResolveNumericSpec));
            ctx.Steps.Add(new CommitStep("effects", $"fact-type:{fact.FactTypeId}"));
        }

        // Stage 2b: perceiver beliefs and influence effects.
        var perceivable = new List<Fact>(ctx.NewFacts);
        foreach (var fact in perceivable)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal)
                || SceneThread.IsThreadFactType(fact.FactTypeId)
                || DayCycle.IsDayFactType(fact.FactTypeId))
            {
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Influence.Count == 0 || fact.Channel == FactChannels.Backstory)
            {
                continue;
            }

            var perceivers = Perceivers(input, fact, ctx.WorkingLocations);
            foreach (var perceiver in perceivers)
            {
                foreach (var influence in factType.Influence)
                {
                    if (!Influences(influence, fact, perceiver, input.Storylet.Id))
                    {
                        continue;
                    }

                    var influenceBindings = FactBindings(fact);
                    influenceBindings[PerceiverBinding] = perceiver;

                    var beliefs = new List<CelExpression>();
                    var others = new List<CelExpression>();
                    foreach (var source in influence.Effects)
                    {
                        var effect = CelParser.Parse(source);
                        if (IsBelieve(effect))
                        {
                            beliefs.Add(effect);
                        }
                        else
                        {
                            others.Add(effect);
                        }
                    }

                    if (beliefs.Count > 0)
                    {
                        var delta = CelEffects.Apply(beliefs, ctx.View, influenceBindings, ctx.EffectContext, DimensionRegistry.ResolveNumericSpec);
                        ctx.Absorb(WithEvidence(delta, fact, perceiver, input));
                        ctx.Steps.Add(new CommitStep("perception", $"{fact.FactId}:{perceiver}"));
                    }

                    if (others.Count > 0)
                    {
                        ctx.Absorb(CelEffects.Apply(others, ctx.View, influenceBindings, ctx.EffectContext, DimensionRegistry.ResolveNumericSpec));
                        ctx.Steps.Add(new CommitStep("influence", $"{fact.FactId}:{perceiver}"));
                    }
                }
            }
        }
    }

    // --- Pass 5: post-crossing, betrayal gradient, sightings, watcher pass (with D-514 watched-act evidence), suspicion, acceptance. ---
    private static void ApplyWatcherAndKnowledge(CommitContext ctx)
    {
        var input = ctx.Input;

        // Stage 2b-ter: post-crossing (must precede SightingWriter to preserve NextFactId() sequence and Facts order).
        foreach (var crossing in PostCrossing.Apply(
                     input.State,
                     ctx.NewFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            ctx.NewFacts.Add(crossing.ContactFact);
            ctx.NewFacts.Add(crossing.CrossedFact);
            ctx.Steps.Add(new CommitStep("crossing", crossing.Detail));
        }

        // Stage 2b-bis: betrayal gradient (must precede SightingWriter to preserve NextFactId() sequence and Facts order).
        var betrayal = BetrayalPass.Apply(
            input.State,
            input.Storylet.Payload,
            input.Plan,
            ctx.NewFacts,
            input.NextFactId,
            input.Storylets);
        if (betrayal is not null)
        {
            ctx.NewFacts.Clear();
            ctx.NewFacts.AddRange(betrayal.StepFacts);
            ctx.NewFacts.AddRange(betrayal.Facts);
            ctx.DimensionUpdates.AddRange(betrayal.Updates);
            ctx.Steps.Add(new CommitStep("betrayal", betrayal.Detail));
        }

        // Stage 2c: deterministic sightings (presence beliefs carry null Evidence; LOCATION owns that surface).
        if (input.Plan.Positions.Count > 0)
        {
            var concealmentFacts = new List<Fact>(input.State.Facts.Count + ctx.NewFacts.Count);
            concealmentFacts.AddRange(input.State.Facts);
            concealmentFacts.AddRange(ctx.NewFacts);
            var concealment = ConcealmentState.InForce(concealmentFacts, input.Plan.StepIndex);
            var sightings = SightingWriter.Write(
                input.State.Facts,
                ctx.NewFacts,
                ctx.WorkingLocations,
                concealment,
                input.SceneLocationId,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId,
                BeliefMap(input.State.Beliefs, ctx.BeliefUpdates));
            foreach (var sighting in sightings.Facts)
            {
                ctx.NewFacts.Add(sighting);
                ctx.Steps.Add(new CommitStep("sighting", SightingDetail(sighting)));
            }

            ctx.BeliefUpdates.AddRange(sightings.Beliefs);
        }

        if (input.Plan.Positions.Count > 0)
        {
            var watchFacts = new List<Fact>(input.State.Facts.Count + ctx.NewFacts.Count);
            watchFacts.AddRange(input.State.Facts);
            watchFacts.AddRange(ctx.NewFacts);
            var watchConcealment = ConcealmentState.InForce(watchFacts, input.Plan.StepIndex);
            var watcherWitnesses = WatcherPass.Witnesses(ctx.NewFacts, ctx.WorkingLocations, watchConcealment);
            if (watcherWitnesses.Count > 0 && input.HusbandResponse is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "EngineSettings.husbandResponse is required for the watcher response; response thresholds have no code defaults.");
            }

            foreach (var witness in watcherWitnesses)
            {
                if (!input.State.Agents.TryGetValue(witness.WatcherId, out var watcher))
                {
                    continue;
                }

                var verdict = WatcherPass.Decide(
                    witness,
                    WatcherPass.WatcherReadings.Of(watcher),
                    WatcherPass.WillingnessPermits(watchFacts, witness),
                    input.HusbandResponse!);

                var responseFactId = input.NextFactId();
                ctx.NewFacts.Add(new Fact(
                    responseFactId,
                    WatcherPass.ResponseFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = witness.WatcherId,
                        ["b"] = witness.WatchedAgentId,
                        ["response"] = verdict.Response,
                        ["drive"] = verdict.Drive,
                        ["reading"] = verdict.Reading,
                    },
                    Provenance,
                    FactChannels.Backstory,
                    true,
                    input.Plan.ClockEnd,
                    input.Plan.StepIndex,
                    false,
                    null,
                    null));

                if (verdict.Effects.Count > 0)
                {
                    var watchBindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["watcher"] = witness.WatcherId,
                    };
                    var watchEffects = new List<CelExpression>(verdict.Effects.Count);
                    foreach (var source in verdict.Effects)
                    {
                        watchEffects.Add(CelParser.Parse(source));
                    }

                    ctx.Absorb(CelEffects.Apply(watchEffects, ctx.View, watchBindings, ctx.EffectContext, DimensionRegistry.ResolveNumericSpec));
                }

                ctx.Steps.Add(new CommitStep(
                    "watch",
                    $"{witness.WatcherId}:{verdict.Response}:{verdict.Drive}=" + verdict.Reading.ToString(
                        System.Globalization.CultureInfo.InvariantCulture)));

                if (string.Equals(verdict.Response, "watch", StringComparison.Ordinal)
                    || string.Equals(verdict.Response, "pretend", StringComparison.Ordinal))
                {
                    var alreadyHidesIt = false;
                    foreach (var fact in ctx.NewFacts)
                    {
                        if (string.Equals(fact.FactTypeId, SituationKnowledge.HidesKnows, StringComparison.Ordinal)
                            && fact.Args.TryGetValue("a", out var first) && first is string holder
                            && string.Equals(holder, witness.WatcherId, StringComparison.Ordinal)
                            && fact.Args.TryGetValue("b", out var second) && second is string learned
                            && string.Equals(learned, witness.WatchedAgentId, StringComparison.Ordinal))
                        {
                            alreadyHidesIt = true;
                            break;
                        }
                    }

                    if (!alreadyHidesIt)
                    {
                        ctx.NewFacts.Add(new Fact(
                            input.NextFactId(),
                            SituationKnowledge.HidesKnows,
                            new SortedDictionary<string, object>(StringComparer.Ordinal)
                            {
                                ["a"] = witness.WatcherId,
                                ["b"] = witness.WatchedAgentId,
                            },
                            Provenance,
                            FactChannels.Private,
                            true,
                            input.Plan.ClockEnd,
                            input.Plan.StepIndex,
                            false,
                            null,
                            null));
                        ctx.Steps.Add(new CommitStep("watch-knows", $"{witness.WatcherId}:hides-what-he-knows"));
                    }
                }

                if (verdict.Pretence is not null)
                {
                    // D-514: derive concrete evidence strictly from the watched act/finish fact the watcher perceived
                    // (never from Backstory watch-response and never copying verdict.Pretence).
                    var proposition = $"discovered(a={witness.WatcherId},b={witness.WatchedAgentId})";
                    var watchedFact = FindFactById(ctx.NewFacts, witness.EvidenceFactId);
                    string? watchedEvidence = null;
                    if (watchedFact is not null)
                    {
                        var perceivedByWatcher = new HashSet<string>(StringComparer.Ordinal) { watchedFact.FactId };
                        watchedEvidence = BeliefEvidence.ExtractFromPerceivedFact(
                            watchedFact,
                            witness.WatcherId,
                            perceivedByWatcher,
                            input.State.Agents,
                            input.Locations.Locations);
                    }

                    ctx.BeliefUpdates.Add(new BeliefUpdate(
                        witness.WatcherId,
                        proposition,
                        true,
                        EvidenceScale.Observed,
                        2,
                        verdict.Pretence,
                        witness.WatchedAgentId,
                        responseFactId,
                        watchedEvidence));
                    ctx.Steps.Add(new CommitStep("watch-belief", $"{witness.WatcherId}:{verdict.Pretence}"));
                }
            }
        }

        // Stage 2d-bis (D-592): record an observed wife–other-man interaction when this beat committed a Public,
        // non-Genesis interaction with an authored spatial witness path (sightline or sound path).
        {
            var obsFacts = new List<Fact>(input.State.Facts.Count + ctx.NewFacts.Count);
            obsFacts.AddRange(input.State.Facts);
            obsFacts.AddRange(ctx.NewFacts);
            var obsConcealment = ConcealmentState.InForce(obsFacts, input.Plan.StepIndex);
            var observed = DiscoveryObservation.Apply(
                input.State,
                ctx.NewFacts,
                input.Plan,
                input.Storylet.Payload,
                input.Locations,
                ctx.WorkingLocations,
                obsConcealment,
                input.NextFactId);
            foreach (var obs in observed)
            {
                ctx.NewFacts.Add(obs);
                ctx.Steps.Add(new CommitStep(
                    "discovery-observation",
                    $"{obs.Args["a"]}:{obs.Args["how"]}:{obs.Args["kind"]}:{obs.Args["source"]}"));
            }
        }

        if (AffairSuspicion.Apply(
                input.State,
                ctx.NewFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } affair)
        {
            ctx.NewFacts.AddRange(affair.Facts);
            ctx.Steps.Add(new CommitStep("affair", affair.Detail));
        }

        if (HusbandAcceptancePass.Apply(
                input.State,
                ctx.NewFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } ladder)
        {
            ctx.DimensionUpdates.AddRange(ladder.Updates);
            ctx.NewFacts.AddRange(ladder.Facts);
            if (ladder.Updates.Count > 0 || ladder.Facts.Count > 0)
            {
                ctx.Steps.Add(new CommitStep(
                    "acceptance",
                    $"{ladder.Reading.BeforeBand}->{ladder.Reading.AfterBand}:"
                    + $"{ladder.Reading.After.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                    + $" cap={ladder.Reading.Cap.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                    + (ladder.Reading.FactsWritten.Count == 0
                        ? string.Empty
                        : " wrote=" + string.Join(",", ladder.Reading.FactsWritten))));
            }
        }

        // Stage 2d-ter (D-592): deterministic husband awareness gain pass (noticed + near-discovery, per-step capped).
        if (input.Awareness is { } awarenessPolicy)
        {
            if (AwarenessPass.Apply(input.State, ctx.NewFacts, input.Plan, awarenessPolicy) is { } awareness)
            {
                ctx.DimensionUpdates.AddRange(awareness.Updates);
                ctx.Steps.Add(new CommitStep("awareness", awareness.Detail));
            }
        }
        else if (AwarenessPass.HasQualifyingTrigger(input.State, ctx.NewFacts, input.Plan))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.awareness is required; husband awareness gain policy has no code defaults.");
        }

        // D-565: the camera's footage is an engine fact, never a storylet effect. A planted camera catches the intimate
        // acts performed at its recorded place; the view beat is a later, separate decision.
        foreach (var footage in CameraRecordingPass.Capture(
                     input.State.Facts,
                     ctx.NewFacts,
                     input.SceneLocationId,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            ctx.NewFacts.Add(footage);
            var source = (string)footage.Args[CameraRecordingFacts.SourceArg];
            var pair = (string)footage.Args[CameraRecordingFacts.PairFirstArg]
                + "|"
                + (string)footage.Args[CameraRecordingFacts.PairSecondArg];
            ctx.Steps.Add(new CommitStep("camera", $"{footage.FactId}:{source}:{pair}"));
        }
    }

    // --- Pass 6: arenas, group scene, milestones, beat bookkeeping & anticipation, DQ-11 ArcRecognizer, and cooldowns. ---
    private static void ApplyWorldProjections(CommitContext ctx)
    {
        var input = ctx.Input;

        if (ArenaPass.Apply(
                input.State,
                ctx.NewFacts,
                input.Plan,
                input.LiveArenas,
                ctx.Moves,
                input.NextFactId) is { } arena)
        {
            ctx.NewFacts.AddRange(arena.Facts);
            ctx.Steps.Add(new CommitStep("arena", arena.Detail));
        }

        if (GroupPass.Apply(input.State, input.Storylet.Payload, input.Plan, ctx.Moves, input.NextFactId) is { } group)
        {
            ctx.NewFacts.Add(group.Fact);
            ctx.Steps.Add(new CommitStep("group", group.Detail));
        }

        // Stage 3: storylet milestones.
        var committedOutcomes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var check in input.Plan.Checks)
        {
            if (ctx.Withheld is not null && ctx.Withheld.Contains(check.CheckId))
            {
                continue;
            }

            committedOutcomes.Add(check.OutcomeId);
        }

        foreach (var milestone in input.Storylet.Payload.Milestones)
        {
            if (milestone.OnOutcome is not null && !committedOutcomes.Contains(milestone.OnOutcome))
            {
                continue;
            }

            var factId = input.NextFactId();
            ctx.NewFacts.Add(new Fact(
                factId,
                MilestoneFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal),
                Provenance,
                FactChannels.Public,
                true,
                input.Plan.ClockEnd,
                input.Plan.StepIndex,
                true,
                null,
                null));

            ctx.MilestoneUpdates.Add(new MilestoneUpdate(milestone.RecognizerId, milestone.MilestoneId, factId));
            ctx.Steps.Add(new CommitStep("milestone", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // Beat bookkeeping & anticipation (must precede ArcRecognizer and SceneBoundary so sceneSatiety and recognizers
        // observe post-bookkeeping dimensions, matching pre-Phase-5 order).
        var bookkeepingState = BuildState(
            input,
            DeltaPaths.Merge(ctx.DimensionUpdates),
            ctx.NewFacts,
            ctx.BeliefUpdates,
            ctx.CooldownUpdates,
            ctx.Moves,
            input.State.Completion,
            input.State.Arcs);
        var bookkeeping = BeatBookkeeping.Apply(new BeatBookkeepingInput(
            bookkeepingState,
            input.Plan,
            input.Storylet,
            input.WithheldOutcomeCheckIds));
        ctx.DimensionUpdates.AddRange(bookkeeping.DimensionUpdates);
        if (bookkeeping.Refused)
        {
            ctx.Steps.Add(new CommitStep(
                "bookkeeping",
                $"refused:{bookkeeping.RefusedCheckId}:wear={bookkeeping.WearAfter.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
        }

        if (bookkeeping.NeglectAccrued || bookkeeping.HusbandAttended)
        {
            ctx.Steps.Add(new CommitStep(
                "bookkeeping",
                $"neglect:{(bookkeeping.NeglectAccrued ? "accrued" : "attended")}:deficit="
                + bookkeeping.DeficitAfter.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        if (input.Plan.Time is { Source: TimeSource.Skip, SkipMinutes: > 0 })
        {
            var anticipationState = BuildState(
                input,
                DeltaPaths.Merge(ctx.DimensionUpdates),
                ctx.NewFacts,
                ctx.BeliefUpdates,
                ctx.CooldownUpdates,
                ctx.Moves,
                input.State.Completion,
                input.State.Arcs);
            ctx.DimensionUpdates.AddRange(Anticipation.Apply(input.Plan, anticipationState));
        }

        // Stage 4: DQ-11 restored ArcRecognizer over the post-bookkeeping state and prior durable DramaState.Arcs.
        var intermediate = BuildState(
            input,
            DeltaPaths.Merge(ctx.DimensionUpdates),
            ctx.NewFacts,
            ctx.BeliefUpdates,
            ctx.CooldownUpdates,
            ctx.Moves,
            input.State.Completion,
            input.State.Arcs);

        var arcView = new StateCelView(intermediate, input.Settings, input.LocationPrivacy, input.Recent);
        var timelineEnded = input.Plan.ClockEnd >= WorldAdvancer.EndMinute(input.Timeframe);
        IReadOnlyList<ArcInstance> priorArcs;
        if (input.State.Arcs is not null)
        {
            priorArcs = input.State.Arcs;
        }
        else
        {
            priorArcs = [];
        }

        var recognition = ArcRecognizerPass.Recognize(
            priorArcs,
            input.Recognizers,
            new List<AgentRuntime>(input.State.Agents.Values),
            intermediate.Facts,
            arcView,
            ctx.MilestoneUpdates,
            timelineEnded);

        ctx.IntermediateState = intermediate;
        ctx.ArcView = arcView;
        ctx.RecognizedArcs = recognition.Arcs;
        if (recognition.Arcs.Count > 0 || input.State.Arcs is not null)
        {
            ctx.NextArcs = recognition.Arcs;
        }

        foreach (var milestone in recognition.Milestones)
        {
            ctx.Steps.Add(new CommitStep("arc", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // Stage 5: cooldowns.
        var declared = input.Storylet.Payload.Cooldown;
        if (declared is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{input.Storylet.Id}' field 'cooldown': required.");
        }

        if (declared.Minutes is null && declared.Steps is null)
        {
            throw ConfigError(
                $"Kind='Storylet', EntryId='{input.Storylet.Id}' field 'cooldown': at least one of 'minutes' or 'steps' is required.");
        }

        string? initiatorAgentId = null;
        var initiatorRole = input.Storylet.Payload.Initiator.Role;
        if (initiatorRole is not null && input.Plan.RoleBindings.TryGetValue(initiatorRole, out var initiator))
        {
            initiatorAgentId = initiator;
        }

        int? untilMinute = null;
        if (declared.Minutes is not null)
        {
            untilMinute = input.Plan.ClockEnd + declared.Minutes.Value;
        }

        int? untilStep = null;
        if (declared.Steps is not null)
        {
            untilStep = input.Plan.StepIndex + declared.Steps.Value + 1;
        }

        foreach (var key in CooldownKeys.For(declared, input.Storylet.Id, initiatorAgentId))
        {
            ctx.CooldownUpdates.Add(new CooldownUpdate(key, untilMinute, untilStep));
            ctx.Steps.Add(new CommitStep("cooldown", key));
        }
    }

    // --- Pass 7: scene boundary lifecycle and concealed watcher return. ---
    private static void ApplySceneLifecycle(CommitContext ctx)
    {
        var input = ctx.Input;
        var intermediate = ctx.IntermediateState;
        var arcView = ctx.ArcView;

        var boundaryLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var agent in intermediate.Agents)
        {
            boundaryLocations[agent.Key] = agent.Value.LocationId;
        }

        var endsEncounter = Director.StoryletSelector.IsEncounterEnd(input.Storylet);
        foreach (var check in input.Plan.Checks)
        {
            if (ctx.Withheld is not null && ctx.Withheld.Contains(check.CheckId))
            {
                continue;
            }

            if (FindOutcome(input.Storylet, check).EndsEncounter)
            {
                endsEncounter = true;
                break;
            }
        }

        if (!endsEncounter
            && string.Equals(input.Plan.StopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal)
            && ctx.NewFacts.Any(fact => string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)))
        {
            endsEncounter = true;
        }

        var openingTriggered = ctx.NewFacts.Any(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, SceneBoundary.GroupFactType, StringComparison.Ordinal)
            // D-590 (amended by D-628): encounter-opening facts.
            || string.Equals(fact.FactTypeId, "private-room-committed", StringComparison.Ordinal)
            || IsWillingSlipFact(fact)
            || (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && input.Plan.RoleBindings.TryGetValue(DramaRoles.Wife, out var wifeId)
                && DramaRoles.OtherBindings(input.Plan.RoleBindings).Any(other =>
                    SceneBoundary.HasActiveIndependentRoutePosition(
                        input.State.Facts.Concat(ctx.NewFacts).ToList(),
                        wifeId,
                        other.Value))));
        var boundaryEncounterId = input.Plan.EncounterId is { } plannedEncounterId
            && plannedEncounterId.IsOpenedAtStep(input.Plan.StepIndex)
            && !openingTriggered
            ? null
            : input.Plan.EncounterId;

        var boundary = SceneBoundary.Apply(new SceneBoundaryRequest(
            input.State.Facts,
            ctx.NewFacts,
            boundaryLocations,
            ctx.Moves,
            input.Plan.RoleBindings,
            input.SceneSatiety,
            arcView,
            endsEncounter,
            input.Plan.StepIndex,
            input.Plan.ClockEnd,
            input.NextFactId,
            input.Plan.SceneLocationId,
            input.Locations.Locations.FirstOrDefault(location =>
                string.Equals(location.Id, input.Plan.SceneLocationId, StringComparison.Ordinal)),
            input.State.Agents.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.Role,
                StringComparer.Ordinal),
            input.Plan.EncounterFrame,
            input.Plan.RouteRelocation,
            input.Plan.RouteApplied,
            input.Plan.SpeechModes,
            MaterialChangeFrames: input.Plan.MaterialChangeFrames,
            EncounterId: boundaryEncounterId,
            AgentRuntimes: intermediate.Agents,
            MaxOtherMen: input.Plan.MaxOtherMen,
            PolicyContext: input.EncounterPolicyContext is { } policyContext
                ? policyContext with { State = intermediate with { Agents = new SortedDictionary<string, AgentRuntime>(intermediate.Agents.ToDictionary(
                    pair => pair.Key,
                    pair => boundaryLocations.TryGetValue(pair.Key, out var location)
                        ? pair.Value with { LocationId = location } : pair.Value,
                    StringComparer.Ordinal), StringComparer.Ordinal) } }
                : null,
            Storylet: input.Storylet));

        ctx.NewFacts.Clear();
        ctx.NewFacts.AddRange(boundary.StepFacts);
        foreach (var fact in boundary.NewFacts)
        {
            ctx.NewFacts.Add(fact);
        }

        foreach (var sceneEvent in boundary.Events)
        {
            ctx.Steps.Add(new CommitStep(
                string.Equals(sceneEvent.Kind, "scene-stamp", StringComparison.Ordinal) ? "scene-stamp" : "scene",
                sceneEvent.Detail));
        }

        ctx.PostBoundaryLocations = new SortedDictionary<string, string?>(ctx.WorkingLocations, StringComparer.Ordinal);
        if (WatcherReturn.Decide(
                input.State,
                ctx.NewFacts,
                input.NextFactId,
                input.Plan.ClockEnd,
                input.Plan.StepIndex) is { } watcherReturn)
        {
            if (watcherReturn.Release is { } releaseFact && watcherReturn.Place is { } returnPlace)
            {
                ctx.NewFacts.Add(releaseFact);
                if (!ctx.WorkingLocations.TryGetValue(watcherReturn.HusbandId, out var currentLocation)
                    || !string.Equals(currentLocation, returnPlace, StringComparison.Ordinal))
                {
                    ctx.WorkingLocations[watcherReturn.HusbandId] = returnPlace;
                    ctx.Moves.Add(new MoveUpdate(watcherReturn.HusbandId, returnPlace));
                }

                ctx.Steps.Add(new CommitStep(WatcherReturn.CommitStep, watcherReturn.Detail));
            }
            else
            {
                ctx.Steps.Add(new CommitStep("watcher-return-skipped", watcherReturn.Detail));
            }
        }

        // D-621 G15: stale concealment release. A watcher who is no longer watching (an encounter closed without a
        // terminal finish, or the husband plays an open non-concealed beat) must not stay hidden for the rest of the
        // night: concealed=true silently disables witness/frames and blocks follow/trail.
        ReleaseStaleHusbandConcealment(ctx);
    }

    private static void ReleaseStaleHusbandConcealment(CommitContext ctx)
    {
        var input = ctx.Input;
        var husband = input.State.Agents.Values.FirstOrDefault(agent =>
            string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal));
        if (husband is null)
        {
            return;
        }

        if (!ConcealmentState.InForce(input.State.Facts, input.Plan.StepIndex).IsConcealed(husband.AgentId))
        {
            return;
        }

        if (ctx.NewFacts.Any(fact =>
                string.Equals(fact.FactTypeId, ConcealmentState.AgentConcealmentFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("agent", out var releasedAgent)
                && releasedAgent is string releasedId
                && string.Equals(releasedId, husband.AgentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("cover", out var releasedCover)
                && releasedCover is string cover
                && string.Equals(cover, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var isOpenHusbandBeat = IsOpenHusbandBeat(input.Storylet);
        var closedWithoutFinish = ctx.NewFacts.Any(fact =>
                string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            && !ctx.NewFacts.Any(fact =>
                string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                && fact.Truth);
        if (closedWithoutFinish && !isOpenHusbandBeat)
        {
            var allFacts = input.State.Facts.Concat(ctx.NewFacts).ToList();
            var wife = input.State.Agents.Values.FirstOrDefault(agent =>
                string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal));
            if (wife is not null)
            {
                if (WatcherReturn.AwaitingReturn(allFacts, husband.AgentId, wife.AgentId, input.Plan.StepIndex))
                {
                    return;
                }
                if (WatcherReturn.BelievedPlace(allFacts, wife.AgentId, husband.AgentId) is { } believedPlace)
                {
                    ctx.WorkingLocations[husband.AgentId] = believedPlace;
                    ctx.Moves.Add(new MoveUpdate(husband.AgentId, believedPlace));
                }
            }
        }
        if (!isOpenHusbandBeat && !closedWithoutFinish)
        {
            return;
        }

        ctx.NewFacts.Add(new Fact(
            input.NextFactId(),
            ConcealmentState.AgentConcealmentFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["agent"] = husband.AgentId,
                ["cover"] = ConcealmentState.NoCover,
            },
            Provenance,
            FactChannels.Private,
            true,
            input.Plan.ClockEnd,
            input.Plan.StepIndex,
            false,
            null,
            null));
        ctx.Steps.Add(new CommitStep(
            "concealment-release",
            $"released stale concealment for husband '{husband.AgentId}' ({input.Storylet.Id})."));
    }

    private static bool IsOpenHusbandBeat(StoryletEntry storylet)
    {
        // D-621 IG-12: structural, not a stale id list. A husband-initiated open beat releases his stale concealment;
        // the watcher/watch/covert-facilitator lanes are not open beats and keep their concealment.
        if (!string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal))
        {
            return false;
        }

        return !storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
            && !storylet.Id.StartsWith("watch.", StringComparison.Ordinal)
            && !HusbandWitness.IsPassiveObservation(storylet)
            && !storylet.Id.StartsWith("facilitate.arrange-to-watch", StringComparison.Ordinal);
    }

    // --- Pass 8: post-encounter release, unfinished, awakening drift, dyad history, and day cycle. ---
    private static void ApplyPostEncounterAndDayCycle(CommitContext ctx)
    {
        var input = ctx.Input;

        foreach (var otherMan in input.State.Agents.Values
                     .Where(agent => DramaRoles.IsOtherMan(agent.Role))
                     .OrderBy(agent => agent.AgentId, StringComparer.Ordinal))
        {
            ApplyRelease(ctx, PostCrossing.ReleaseFinisher(
                input.State,
                ctx.NewFacts,
                otherMan.AgentId));
        }

        ApplyRelease(ctx, PostCrossing.ReleaseEncounterEnd(
            input.State,
            ctx.NewFacts,
            ctx.PostBoundaryLocations));

        foreach (var unfinished in PostCrossing.MarkUnfinished(
                     input.State,
                     ctx.NewFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            ctx.NewFacts.Add(unfinished.Fact);
            ctx.Steps.Add(new CommitStep("unfinished", unfinished.Detail));
        }

        if (AwakeningDrift.Apply(
                input.State,
                ctx.NewFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } awakening)
        {
            ctx.DimensionUpdates.AddRange(awakening.Updates);
            ctx.NewFacts.AddRange(awakening.Facts);
            ctx.Steps.Add(new CommitStep("awakening", AwakeningDrift.Detail(awakening.Reading)));
        }

        foreach (var history in DyadHistory.Apply(
                     input.State,
                     ctx.NewFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            ctx.NewFacts.Add(history.Fact);
            ctx.Steps.Add(new CommitStep("dyad-history", history.Detail));
        }

        var dayCycle = DayCycle.Apply(
            input.State,
            ctx.NewFacts,
            input.Plan,
            input.Timeframe,
            input.NightSkipMinutes,
            input.NextFactId,
            input.Storylet.Payload.DayEnd is true);
        if (dayCycle.Facts.Count > 0)
        {
            ctx.NewFacts.AddRange(dayCycle.Facts);
            ctx.Steps.Add(new CommitStep("day", DayCycle.Detail(dayCycle)));
        }
    }

    private static void ApplyRelease(CommitContext ctx, PostCrossing.ReleaseResult release)
    {
        if (release.Moves.Count == 0 || release.WifeId is null)
        {
            return;
        }

        var releaseEffects = release.Moves
            .Select(move => CelParser.Parse(PostCrossing.EffectSource(move)))
            .ToList();
        ctx.Absorb(CelEffects.Apply(
            releaseEffects,
            ctx.View,
            PostCrossing.ReleaseBindings(
                release.WifeId,
                release.OtherId,
                PostCrossing.AgentForRole(ctx.Input.State, DramaRoles.Husband)),
            ctx.EffectContext,
            DimensionRegistry.ResolveNumericSpec));
        foreach (var detail in release.Details)
        {
            ctx.Steps.Add(new CommitStep("release", detail));
        }
    }

    // --- Pass 9: single final state composition. ---
    private static CommitResult ComposeNextState(CommitContext ctx)
    {
        var input = ctx.Input;
        var mergedDimensions = DeltaPaths.Merge(ctx.DimensionUpdates);
        var completion = input.State.Completion;

        var committed = BuildState(
            input,
            mergedDimensions,
            ctx.NewFacts,
            ctx.BeliefUpdates,
            ctx.CooldownUpdates,
            ctx.Moves,
            completion,
            ctx.NextArcs);

        // D-618 (A2-02): evaluate the pinned reasons against the committed facts (entry/exit hysteresis, progress rules,
        // drift). The updates ride the commit result and the journal delta; replay applies them without re-evaluating.
        IReadOnlyList<ReasonTrackUpdate>? reasonUpdates = null;
        if (input.Reasons is { } reasonDefinitions)
        {
            var reasonView = new StateCelView(committed, input.Settings, input.LocationPrivacy, input.Recent);
            var elapsedHours = (decimal)(input.Plan.ClockEnd - input.Plan.ClockStart) / 60m;
            var evaluation = ReasonEvaluation.Apply(
                committed,
                ctx.NewFacts,
                reasonDefinitions,
                reasonView,
                elapsedHours);
            if (evaluation.Updates.Count > 0)
            {
                reasonUpdates = evaluation.Updates;
                committed = ApplyReasonUpdates(committed, evaluation.Updates);
            }
        }

        return new CommitResult(
            committed,
            ctx.Steps,
            ctx.NewFacts,
            mergedDimensions,
            ctx.BeliefUpdates,
            ctx.MilestoneUpdates,
            ctx.CooldownUpdates,
            ctx.Moves,
            ctx.RecognizedArcs,
            completion,
            ctx.PresenceRejections,
            ctx.RejectedFacts,
            reasonUpdates);
    }

    private static DramaState ApplyReasonUpdates(DramaState state, IReadOnlyList<ReasonTrackUpdate> updates)
    {
        var reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal);
        foreach (var update in updates)
        {
            var key = update.AgentId + "|" + update.ReasonId;
            if (!reasons.TryGetValue(key, out var track))
            {
                throw RuntimeError($"reason track '{key}' does not exist.");
            }

            reasons[key] = track with { Progress = update.Progress, Active = update.Active };
        }

        return state with { Reasons = reasons };
    }

    /// <summary>
    /// Applies one journaled <see cref="StateDelta"/> to a state and returns the new state. It is the same composition
    /// path <see cref="Commit"/> uses, exposed for replay and inspection tools; it never mutates
    /// <paramref name="state"/>.
    /// </summary>
    public static DramaState ApplyDelta(
        DramaState state,
        StateDelta delta,
        int stepIndex,
        int clockMinute,
        Completion? completion,
        IReadOnlyList<RngDraw> draws)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(delta);
        ArgumentNullException.ThrowIfNull(draws);

        return Compose(
            state,
            delta.DimensionUpdates,
            delta.NewFacts,
            delta.BeliefUpdates,
            delta.CooldownUpdates,
            delta.Moves,
            completion,
            stepIndex,
            clockMinute,
            draws,
            delta.Arcs,
            delta.CastAdmission,
            delta.ReasonUpdates);
    }

    private static DramaState BuildState(
        CommitInput input,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        Completion? completion,
        IReadOnlyList<ArcInstance>? arcs)
        => Compose(
            input.State,
            updates,
            newFacts,
            beliefs,
            cooldowns,
            moves,
            completion,
            input.Plan.StepIndex,
            input.Plan.ClockEnd,
            input.Plan.Draws,
            arcs,
            castAdmission: null,
            reasonUpdates: null);

    private static DramaState Compose(
        DramaState state,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        Completion? completion,
        int stepIndex,
        int clockMinute,
        IReadOnlyList<RngDraw> draws,
        IReadOnlyList<ArcInstance>? arcs,
        CastAdmissionDelta? castAdmission,
        IReadOnlyList<ReasonTrackUpdate>? reasonUpdates)
    {
        var agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal);
        var dyads = new SortedDictionary<string, DyadRuntime>(state.Dyads, StringComparer.Ordinal);
        var couples = new SortedDictionary<string, CoupleRuntime>(state.Couples, StringComparer.Ordinal);
        var reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal);

        if (castAdmission is { } admission)
        {
            ApplyCastAdmission(admission, agents, dyads, reasons);
        }

        if (reasonUpdates is not null)
        {
            foreach (var update in reasonUpdates)
            {
                var key = update.AgentId + "|" + update.ReasonId;
                if (!reasons.TryGetValue(key, out var track))
                {
                    throw RuntimeError($"reason track '{key}' does not exist.");
                }

                reasons[key] = track with { Progress = update.Progress, Active = update.Active };
            }
        }

        foreach (var update in updates)
        {
            var path = DeltaPaths.Parse(update.Path);
            switch (path.Root)
            {
                case "agent":
                {
                    var agent = RequireAgent(agents, path.Owner);
                    var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                    {
                        [path.Member] = update.After,
                    };
                    agents[path.Owner] = agent with { Dims = dims };
                    break;
                }

                case "dyad":
                {
                    var (a, b) = SplitPair(path.Owner);
                    var key = $"{a}|{b}";
                    if (!dyads.ContainsKey(key))
                    {
                        key = $"{b}|{a}";
                    }

                    if (!dyads.TryGetValue(key, out var dyad))
                    {
                        throw RuntimeError($"dyad '{path.Owner}' does not exist.");
                    }

                    var dims = new SortedDictionary<string, decimal>(dyad.Dims, StringComparer.Ordinal)
                    {
                        [path.Member] = update.After,
                    };
                    dyads[key] = dyad with { Dims = dims };
                    break;
                }

                case "couple":
                {
                    var (a, b) = SplitPair(path.Owner);
                    var key = StateCelView.CoupleKey(a, b);
                    if (!couples.TryGetValue(key, out var couple))
                    {
                        throw RuntimeError($"couple '{path.Owner}' does not exist.");
                    }

                    couples[key] = ApplyCouple(couple, path, update.After);
                    break;
                }

                case "reason":
                {
                    var (agentId, reasonId) = SplitPair(path.Owner);
                    var key = $"{agentId}|{reasonId}";
                    if (!reasons.TryGetValue(key, out var track))
                    {
                        throw RuntimeError($"reason track '{key}' does not exist.");
                    }

                    reasons[key] = track with { Progress = update.After };
                    break;
                }

                case "location":
                    throw RuntimeError(
                        $"'{update.Path}' cannot be committed: location privacy is authored scenario data, not runtime state.");

                default:
                    throw RuntimeError($"delta path '{update.Path}' has no committer for root '{path.Root}'.");
            }
        }

        foreach (var move in moves)
        {
            var agent = RequireAgent(agents, move.AgentId);
            agents[move.AgentId] = agent with { LocationId = move.LocationId };
        }

        var facts = new List<Fact>(state.Facts);
        facts.AddRange(newFacts);

        var beliefMap = new SortedDictionary<string, Belief>(state.Beliefs, StringComparer.Ordinal);
        foreach (var belief in beliefs)
        {
            beliefMap[$"{belief.HolderId}|{belief.PropositionKey}"] = new Belief(
                belief.HolderId,
                belief.PropositionKey,
                belief.BelievedValue,
                belief.Confidence,
                belief.Level,
                belief.AboutAgentId,
                belief.Pretence,
                belief.SourceFactId,
                belief.Evidence);
        }

        var cooldownMap = new SortedDictionary<string, Cooldown>(state.Cooldowns, StringComparer.Ordinal);
        foreach (var cooldown in cooldowns)
        {
            cooldownMap[cooldown.Key] = new Cooldown(cooldown.UntilMinute, cooldown.UntilStep);
        }

        var rng = new SortedDictionary<string, long>(state.Rng, StringComparer.Ordinal);
        foreach (var draw in draws)
        {
            var next = draw.Index + 1;
            if (!rng.TryGetValue(draw.StreamName, out var current) || current < next)
            {
                rng[draw.StreamName] = next;
            }
        }

        var nextArcs = state.Arcs;
        if (arcs is not null)
        {
            nextArcs = arcs;
        }

        return state with
        {
            StepIndex = stepIndex,
            Clock = new WorldClock(clockMinute),
            Agents = agents,
            Dyads = dyads,
            Couples = couples,
            Reasons = reasons,
            Beliefs = beliefMap,
            Facts = facts,
            Cooldowns = cooldownMap,
            Rng = rng,
            Completion = completion,
            Arcs = nextArcs,
        };
    }

    private static void ApplyCastAdmission(
        CastAdmissionDelta admission,
        SortedDictionary<string, AgentRuntime> agents,
        SortedDictionary<string, DyadRuntime> dyads,
        SortedDictionary<string, ReasonTrack> reasons)
    {
        if (admission.AddedAgents is null || admission.AddedDyads is null || admission.AddedReasons is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                "Cast admission delta is missing required agent, dyad, or reason collections (DRAMA-JRN-001).");
        }

        foreach (var agent in admission.AddedAgents)
        {
            if (agent is null || string.IsNullOrWhiteSpace(agent.AgentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    "Cast admission delta carries a null or blank agent id (DRAMA-JRN-001).");
            }

            if (agents.ContainsKey(agent.AgentId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Cast admission delta attempts to add duplicate agent '{agent.AgentId}' (DRAMA-JRN-001).");
            }

            agents[agent.AgentId] = agent;
        }

        foreach (var dyad in admission.AddedDyads)
        {
            if (dyad is null
                || string.IsNullOrWhiteSpace(dyad.A)
                || string.IsNullOrWhiteSpace(dyad.B)
                || string.Equals(dyad.A, dyad.B, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    "Cast admission delta carries a dyad with blank or identical endpoints (DRAMA-JRN-001).");
            }

            var key = $"{dyad.A}|{dyad.B}";
            if (dyads.ContainsKey(key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Cast admission delta attempts to add duplicate dyad '{key}' (DRAMA-JRN-001).");
            }

            dyads[key] = dyad;
        }

        foreach (var reason in admission.AddedReasons)
        {
            if (reason is null
                || string.IsNullOrWhiteSpace(reason.AgentId)
                || string.IsNullOrWhiteSpace(reason.ReasonId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    "Cast admission delta carries a reason track with a blank agent or reason id (DRAMA-JRN-001).");
            }

            var key = $"{reason.AgentId}|{reason.ReasonId}";
            if (reasons.ContainsKey(key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Cast admission delta attempts to add duplicate reason track '{key}' (DRAMA-JRN-001).");
            }

            reasons[key] = reason;
        }
    }

    private static CoupleRuntime ApplyCouple(CoupleRuntime couple, DeltaPath path, decimal after)
    {
        switch (path.Member)
        {
            case "intimacy.frequency":
                return couple with { Frequency = after };
            case "intimacy.variety":
                return couple with { Variety = after };
            case "intimacy.initiativeBalance":
                return couple with { InitiativeBalance = after };
            case "intimacy.satisfaction":
            {
                if (path.Partner is null)
                {
                    throw RuntimeError($"'{path.Root}.{path.Owner}.{path.Member}' has no satisfaction partner.");
                }

                var satisfaction = new SortedDictionary<string, decimal>(couple.Satisfaction, StringComparer.Ordinal)
                {
                    [path.Partner] = after,
                };
                return couple with { Satisfaction = satisfaction };
            }

            default:
                throw RuntimeError($"couple item '{path.Member}' cannot be committed.");
        }
    }

    private static IReadOnlyList<string> Perceivers(
        CommitInput input,
        Fact fact,
        IReadOnlyDictionary<string, string?> workingLocations)
    {
        switch (fact.Channel)
        {
            case FactChannels.Public:
            {
                var present = new List<string>();
                foreach (var pair in workingLocations)
                {
                    if (string.Equals(pair.Value, input.SceneLocationId, StringComparison.Ordinal))
                    {
                        present.Add(pair.Key);
                    }
                }

                return present;
            }

            case FactChannels.Covert:
            {
                var covert = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var action in input.Storylet.Payload.Contract.CovertActions)
                {
                    if (input.Plan.RoleBindings.TryGetValue(action.ActorRole, out var actor))
                    {
                        covert.Add(actor);
                    }
                }

                foreach (var noticing in input.Noticing)
                {
                    if (noticing.Noticed)
                    {
                        covert.Add(noticing.ObserverAgentId);
                    }
                }

                return new List<string>(covert);
            }

            case FactChannels.Private:
                return NamedAgents(input, fact);

            case FactChannels.Backstory:
                return [];

            default:
                throw ConfigError($"Kind='FactType', EntryId='{fact.FactTypeId}' field 'channel': unknown channel '{fact.Channel}'.");
        }
    }

    /// <summary>
    /// The agents a fact's args name, in ordinal id order: every string arg equal to a known agent id names that agent.
    /// It is the committer's counterpart of the view builder's private-fact rule, so perception there and a belief holder
    /// here cannot disagree. Args naming no agent yield no perceivers; an unknown id is not a holder.
    /// </summary>
    private static List<string> NamedAgents(CommitInput input, Fact fact)
    {
        var named = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && input.State.Agents.ContainsKey(value))
            {
                named.Add(value);
            }
        }

        return new List<string>(named);
    }

    private static bool Influences(FactInfluence influence, Fact fact, string perceiver, string storyletId)
    {
        if (string.Equals(influence.Perceiver, AnyPerceiver, StringComparison.Ordinal))
        {
            return true;
        }

        if (!fact.Args.TryGetValue(influence.Perceiver, out var value))
        {
            throw ConfigError(
                $"Kind='Storylet', EntryId='{storyletId}': fact type '{fact.FactTypeId}' influence names perceiver arg '{influence.Perceiver}', which the fact does not carry.");
        }

        if (value is not string agentId)
        {
            throw ConfigError(
                $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'influence.perceiver': '{influence.Perceiver}' must be an agent arg.");
        }

        return string.Equals(agentId, perceiver, StringComparison.Ordinal);
    }

    private static SortedDictionary<string, object> FactBindings(Fact fact)
        => new(fact.Args, StringComparer.Ordinal);

    /// <summary>
    /// The belief head as it stands before this step's sightings: the pre-step map plus the updates this commit has
    /// already produced. It is what the sighting writer de-duplicates against, so an observer who already holds "I saw
    /// Ken in the living room" does not write the identical belief row every beat.
    /// </summary>
    private static Dictionary<string, Belief> BeliefMap(
        SortedDictionary<string, Belief> before,
        IReadOnlyList<BeliefUpdate> updates)
    {
        var map = new Dictionary<string, Belief>(StringComparer.Ordinal);
        foreach (var pair in before)
        {
            map[pair.Key] = pair.Value;
        }

        foreach (var update in updates)
        {
            map[$"{update.HolderId}|{update.PropositionKey}"] = new Belief(
                update.HolderId,
                update.PropositionKey,
                update.BelievedValue,
                update.Confidence,
                update.Level,
                update.AboutAgentId,
                update.Pretence,
                update.SourceFactId,
                update.Evidence);
        }

        return map;
    }

    /// <summary>
    /// Stamps the evidence a perception belief was formed from (D-514 concrete evidence + source fact id + about agent),
    /// and scores the belief from that evidence. Only the fact <paramref name="perceiver"/> actually perceived supplies
    /// <see cref="BeliefUpdate.Evidence"/>.
    /// </summary>
    private static StateDelta WithEvidence(StateDelta delta, Fact fact, string perceiver, CommitInput input)
    {
        if (delta.BeliefUpdates.Count == 0)
        {
            return delta;
        }

        var observability = FindFactTypeOrNull(input.FactTypes, fact.FactTypeId)?.Observability;
        var (confidence, level, _) = EvidenceScale.Score(fact, observability);
        var perceivedSet = new HashSet<string>(StringComparer.Ordinal) { fact.FactId };
        var extractedEvidence = BeliefEvidence.ExtractFromPerceivedFact(
            fact,
            perceiver,
            perceivedSet,
            input.State.Agents,
            input.Locations.Locations);

        var stamped = new List<BeliefUpdate>(delta.BeliefUpdates.Count);
        foreach (var update in delta.BeliefUpdates)
        {
            var about = update.AboutAgentId;
            if (about is null)
            {
                about = OtherAgent(fact, perceiver, input);
            }

            var source = update.SourceFactId;
            if (source is null)
            {
                source = fact.FactId;
            }

            var evidence = update.Evidence;
            if (evidence is null)
            {
                evidence = extractedEvidence;
            }

            stamped.Add(update with
            {
                Confidence = confidence,
                Level = level,
                AboutAgentId = about,
                SourceFactId = source,
                Evidence = evidence,
            });
        }

        return delta with { BeliefUpdates = stamped };
    }

    private static Fact? FindFactById(IReadOnlyList<Fact> facts, string factId)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactId, factId, StringComparison.Ordinal))
            {
                return fact;
            }
        }

        return null;
    }

    /// <summary>
    /// The agent a fact is ABOUT, from the perceiver's side: the first Agent-typed argument naming a known agent other
    /// than the perceiver, in ordinal argument order. Null when the fact names nobody else (a world event).
    /// </summary>
    private static string? OtherAgent(Fact fact, string perceiver, CommitInput input)
    {
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value
                && !string.Equals(value, perceiver, StringComparison.Ordinal)
                && input.State.Agents.ContainsKey(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string SightingDetail(Fact sighting)
    {
        var observer = sighting.Args.TryGetValue(SightingWriter.ObserverArg, out var rawObserver)
            ? rawObserver as string
            : null;
        if (observer is null)
        {
            observer = "?";
        }

        var target = sighting.Args.TryGetValue(SightingWriter.TargetArg, out var rawTarget)
            ? rawTarget as string
            : null;
        if (target is null)
        {
            target = "?";
        }

        return observer + ":" + target + ":" + sighting.FactId;
    }

    private static bool IsBelieve(CelExpression effect)
        => effect is CelCall call && call.Target is CelIdentifier identifier && identifier.Name == "believe";

    private static StoryletOutcome FindOutcome(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in declared.Outcomes)
            {
                if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            throw ConfigError(
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks.{check.CheckId}.outcomes': no branch '{check.OutcomeId}'.");
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    private static FactType FindFactType(IReadOnlyList<FactTypeEntry> factTypes, string factTypeId)
    {
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='FactType', EntryId='{factTypeId}': the committed fact type is not in the pinned catalog.");
    }

    /// <summary>
    /// The catalog payload for a fact type, or <c>null</c> when the id is not a catalog fact type. The engine's own
    /// types (<see cref="MilestoneFactType"/>, the prologue-aspect coverage fact) are deliberately not catalog entries,
    /// and presence resolution must skip them rather than fail a step on its own bookkeeping.
    /// </summary>
    private static FactType? FindFactTypeOrNull(IReadOnlyList<FactTypeEntry> factTypes, string factTypeId)
    {
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload;
            }
        }

        return null;
    }

    private static AgentRuntime RequireAgent(SortedDictionary<string, AgentRuntime> agents, string agentId)
    {
        if (!agents.TryGetValue(agentId, out var agent))
        {
            throw RuntimeError($"agent '{agentId}' does not exist.");
        }

        return agent;
    }

    private static (string A, string B) SplitPair(string owner)
    {
        var parts = owner.Split('|');
        if (parts.Length != 2)
        {
            throw RuntimeError($"'{owner}' is not an 'a|b' owner key.");
        }

        return (parts[0], parts[1]);
    }

    private static DramaConfigurationException RuntimeError(string message) => new("DRAMA-CEL-003", message);

    private static DramaConfigurationException ConfigError(string reason) => new("DRAMA-CFG-002", reason);

/// <summary>D-338: the agents the beat's own plan moves (its arrivals plus the relocation/arrival updates already queued).</summary>
    private static IReadOnlySet<string> PlannedMoverIds(StepPlan plan, IReadOnlyList<MoveUpdate> moves)
    {
        var ids = new HashSet<string>(plan.ArrivedAgentIds, StringComparer.Ordinal);
        foreach (var move in moves)
        {
            ids.Add(move.AgentId);
        }

        return ids;
    }

    /// <summary>D-338: the cast's principals (the pair and the other man), the only agents a prose move may not displace.</summary>
    private static IReadOnlySet<string> PrincipalIds(DramaState state)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in state.Agents.Values)
        {
            if (agent.Principal)
            {
                ids.Add(agent.AgentId);
            }
        }

        return ids;
    }
}

/// <summary>DATA-MODEL 12.1: the fact channels a committed fact may carry.</summary>
public static class FactChannels
{
    public const string Public = "Public";

    public const string Covert = "Covert";

    public const string Private = "Private";

    public const string Backstory = "Backstory";

}
