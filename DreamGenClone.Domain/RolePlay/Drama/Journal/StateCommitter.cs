using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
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
    IReadOnlyList<string>? WithheldOutcomeCheckIds = null);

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
    IReadOnlyList<FactRejection> FactRejections);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 7 stage 10: the state committer. It applies a step in the fixed order â€”
/// <b>effects</b> (storylet effects then the committed outcome branches), <b>perception</b> (a perceiver's belief updates
/// before any influence on that perceiver), <b>milestones</b> (the storylet's declared milestone facts), <b>arc
/// recognition</b>, and <b>cooldowns</b> â€” and returns a new <see cref="DramaState"/> plus every delta. A reached basin
/// closes that arc; the session's closing is scheduled only at the timeline's end. Pure: it reads the pre-step state for
/// every effect (the deltas compose), never mutates the input state, never reads a wall clock, and never generates an id
/// (the caller supplies the id sequence).
/// </summary>
public static class StateCommitter
{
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
        ArgumentNullException.ThrowIfNull(input.Recognizers);
        ArgumentNullException.ThrowIfNull(input.Storylets);
        ArgumentNullException.ThrowIfNull(input.Noticing);
        ArgumentNullException.ThrowIfNull(input.Timeframe);
        ArgumentNullException.ThrowIfNull(input.Settings);
        ArgumentNullException.ThrowIfNull(input.LocationPrivacy);
        ArgumentNullException.ThrowIfNull(input.Locations);
        ArgumentNullException.ThrowIfNull(input.Recent);
        ArgumentNullException.ThrowIfNull(input.NextFactId);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.SceneLocationId);

        var steps = new List<CommitStep>();
        var dimensionUpdates = new List<DimensionUpdate>();
        var newFacts = new List<Fact>();
        var beliefUpdates = new List<BeliefUpdate>();
        var milestoneUpdates = new List<MilestoneUpdate>();
        var cooldownUpdates = new List<CooldownUpdate>();
        var moves = new List<MoveUpdate>();
        var presenceRejections = new List<PresenceRejection>();

        // The map as this commit changes it. Presence facts move agents before perception runs, so a character who walks
        // out mid-beat is no longer a perceiver of what happens after they left (ARCHITECTURE-V2 section 16.1 rule 4);
        // the moves themselves still reach the state through the journaled delta like every effect move.
        var workingLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var pair in input.State.Agents)
        {
            workingLocations[pair.Key] = pair.Value.LocationId;
        }

        var context = new EffectContext(input.Plan.StepIndex, input.Plan.ClockEnd, Provenance, input.NextFactId);
        var view = new StateCelView(input.State, input.Settings, input.LocationPrivacy, input.Recent);

        // --- Stage 0: the beat's declared relocation (added 2026-11-19; ARCHITECTURE-V2 section 16.1 rules 2-3). ---
        // A storylet that declares 'relocation: private' happens in the scenario's most private place and the beat
        // ITSELF takes its bound roles there: selection recorded them in the plan's ArrivedAgentIds, and the committer
        // applies that movement with the beat on the same path a move(...) effect takes, so the journaled moves delta is
        // the one record of who went where. It is applied before the beat's effects and before presence/perception, so
        // every later stage sees the pair where the scene says they are. The destination is the PLAN's recorded place
        // (rule 1: everything downstream reads the plan's value, never a re-derived one).
        var relocatedTo = input.Plan.SceneLocationId;
        if (input.Storylet.Payload.Relocation is not null && !string.IsNullOrWhiteSpace(relocatedTo))
        {
            foreach (var agentId in input.Plan.ArrivedAgentIds)
            {
                if (workingLocations.TryGetValue(agentId, out var current)
                    && string.Equals(current, relocatedTo, StringComparison.Ordinal))
                {
                    continue;
                }

                workingLocations[agentId] = relocatedTo;
                moves.Add(new MoveUpdate(agentId, relocatedTo));
                steps.Add(new CommitStep("relocation", $"{agentId}:{relocatedTo}"));
            }
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in input.Plan.RoleBindings)
        {
            bindings[pair.Key] = pair.Value;
        }

        // A8-01: a check the extraction did not confirm has no prose behind it, so its branch's effects and its
        // outcome-gated milestones are not applied. The step's own effects, its confirmed branches and its accepted
        // prose facts still commit. The orchestrator journals the withheld decision as a deviation.
        HashSet<string>? withheld = null;
        if (input.WithheldOutcomeCheckIds is { Count: > 0 })
        {
            withheld = new HashSet<string>(input.WithheldOutcomeCheckIds, StringComparer.Ordinal);
        }

        // A fact read back through the journal carries its args as JsonElement nodes; the rest of the engine treats an
        // argument as a string or a decimal (DATA-MODEL 6.3). That mismatch silently broke fact matching: a replayed
        // fact's arg is a JSON node, a pattern variable is a string, so exists(fact('desire-spoken', {a: wife})) compared
        // two different types and answered false. Normalising keeps one shape for the whole state. The serialised form is
        // unchanged, so the canonical hash is unaffected. FactArgs rejects anything the data model cannot carry (a
        // boolean or null) instead of letting an untyped node reach the next prompt.
        static Fact NormaliseFact(Fact fact)
            => fact with { Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "an engine effect") };

    void Absorb(StateDelta delta)
        {
            dimensionUpdates.AddRange(delta.DimensionUpdates);
            newFacts.AddRange(delta.NewFacts.Select(NormaliseFact));
            beliefUpdates.AddRange(delta.BeliefUpdates);
            milestoneUpdates.AddRange(delta.MilestoneUpdates);
            cooldownUpdates.AddRange(delta.CooldownUpdates);
            moves.AddRange(delta.Moves);
        }

        // --- Stage 1: effects (the storylet's effects, then each committed outcome branch's effects). ---
        var effects = new List<CelExpression>();
        foreach (var source in input.Storylet.Payload.Effects)
        {
            effects.Add(CelParser.Parse(source));
        }

        foreach (var check in input.Plan.Checks)
        {
            if (withheld is not null && withheld.Contains(check.CheckId))
            {
                steps.Add(new CommitStep("effects", $"outcome-withheld:{check.CheckId}"));
                continue;
            }

            var outcome = FindOutcome(input.Storylet, check);
            foreach (var source in outcome.Effects)
            {
                effects.Add(CelParser.Parse(source));
            }

            steps.Add(new CommitStep("effects", $"outcome:{check.CheckId}={check.OutcomeId}"));
        }

        Absorb(CelEffects.Apply(effects, view, bindings, context, DimensionRegistry.ResolveNumericSpec));

        // --- Stage 1b: the reconciled extraction facts accepted for this step (prose- or operator-originated). ---
        var rejectedFacts = new List<FactRejection>();
        foreach (var fact in committedFacts)
        {
            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated claim of an Interpretive type that the
            // plan did not decide is withheld - the same withheld set an unconfirmed outcome uses, keyed by fact type.
            // The claim itself does not enter state, so none of its declared effects, its perceiver influence, or its
            // milestone/arc eligibility can move the state: the prose stands and the state does not move. The
            // orchestrator journals the key and the deviation.
            if (withheld is not null && withheld.Contains(WithheldOutcomeKeys.Fact(fact.FactTypeId)))
            {
                steps.Add(new CommitStep("extract", $"fact-withheld:{fact.FactTypeId}"));
                continue;
            }

            // An agent argument that names nobody in the session would reach this fact type's own effects, where
            // agent(a) throws DRAMA-CEL-003 and the STEP dies. Session 840bd051 step 17 did exactly that: a ladder beat
            // staged for Becky and Dean, the prose named Ken watching it, and extraction wrote forbidden-touch(a="Ken").
            // A claim about an agent who does not exist is a bad FACT, not a failed beat: it is refused by name here,
            // journaled, and the rest of the step commits (ARCHITECTURE-V2 section 14's "never a step failure" rule for a
            // malformed per-fact claim).
            var unknown = UnknownAgentArgument(fact, input);
            if (unknown is not null)
            {
                rejectedFacts.Add(unknown);
                steps.Add(new CommitStep("extract-rejected", unknown.Code));
                continue;
            }

            // The orchestrator has already discarded malformed extraction facts; this is the commit-boundary assertion
            // that keeps one from ever entering state as an untyped JsonElement (DATA-MODEL 6.3), with a message that
            // still names the fact type and argument if an implementation slips one through.
            var typed = fact with
            {
                Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "extraction"),
            };
            newFacts.Add(typed);
            steps.Add(new CommitStep("extract", typed.FactId));
        }

        // --- Stage 1c: presence (ARCHITECTURE-V2 section 16.1 rule 4, amended 2026-11-10; third amendment
        // 2026-11-10; fourth amendment 2026-11-17). Every committed presence fact - engine-authored or
        // prose-originated - is applied to the working agent locations on the same path a MoveUpdate effect takes, so
        // the journaled moves delta is the one record of who went where. A destination the scenario does not declare, a
        // place the adjacency graph does not reach, a departure with no destination, or a PROSE-originated off-stage
        // destination for a PRINCIPAL refuses THAT movement with a named code: the prose stands, nobody moves, and the
        // step continues. A character goes off stage only through the explicit off-stage destination; nothing sets
        // LocationId null by omission, and prose may not take a principal out of the story even explicitly. This is the
        // defect cause (a) of session 2922374f, where moved/arrived/left carried no effects and the committer only moved
        // agents for MoveUpdate, so the prose relocated everyone and the state never did. ---
        var presence = PresenceResolver.Apply(
            newFacts,
            workingLocations,
            input.SceneLocationId,
            input.Locations,
            (factTypeId, _) => FindFactTypeOrNull(input.FactTypes, factTypeId),
            // The runtime agent carries the setup's cast[].principal flag (GenesisStateBuilder copies it), so the
            // commit boundary can answer "is this principal?" without reaching back into the scenario setup.
            agentId => input.State.Agents.TryGetValue(agentId, out var agent) && agent.Principal);
        if (presence.Moves.Count > 0)
        {
            moves.AddRange(presence.Moves);
            foreach (var move in presence.Moves)
            {
                steps.Add(new CommitStep("presence", move.LocationId is null ? $"{move.AgentId}:off-stage" : $"{move.AgentId}:{move.LocationId}"));
            }
        }

        if (presence.Rejections.Count > 0)
        {
            presenceRejections.AddRange(presence.Rejections);
            foreach (var rejection in presence.Rejections)
            {
                steps.Add(new CommitStep("presence-rejected", rejection.Code));
            }
        }

        // --- Stage 2a: the fact types' own effects, read with the fact's args bound. ---
        var primaryFacts = new List<Fact>(newFacts);
        foreach (var fact in primaryFacts)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal))
            {
                // The engine's own milestone fact is not a catalog fact type; the milestone stage records it.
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

            Absorb(CelEffects.Apply(factEffects, view, FactBindings(fact), context, DimensionRegistry.ResolveNumericSpec));
            steps.Add(new CommitStep("effects", $"fact-type:{fact.FactTypeId}"));
        }

        // --- Stage 2b: perception. For each perceiver, belief updates run before that perceiver's influence effects. A
        // Private fact's perceivers are the agents its args name (the same resolution the view builder uses for a private
        // fact), so its holder can form a belief from it and nobody else perceives it. A Covert fact keeps its actor and
        // noticers; a Public fact keeps the scene-location rule; a Backstory fact stays unperceived. ---
        var perceivable = new List<Fact>(newFacts);
        foreach (var fact in perceivable)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Influence.Count == 0 || fact.Channel == FactChannels.Backstory)
            {
                continue;
            }

            var perceivers = Perceivers(input, fact, workingLocations);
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
                        Absorb(CelEffects.Apply(beliefs, view, influenceBindings, context, DimensionRegistry.ResolveNumericSpec));
                        steps.Add(new CommitStep("perception", $"{fact.FactId}:{perceiver}"));
                    }

                    if (others.Count > 0)
                    {
                        Absorb(CelEffects.Apply(others, view, influenceBindings, context, DimensionRegistry.ResolveNumericSpec));
                        steps.Add(new CommitStep("influence", $"{fact.FactId}:{perceiver}"));
                    }
                }
            }
        }

        // --- Stage 3: milestones (the storylet's declared milestone facts). ---
        var committedOutcomes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var check in input.Plan.Checks)
        {
            if (withheld is not null && withheld.Contains(check.CheckId))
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
            newFacts.Add(new Fact(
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

            milestoneUpdates.Add(new MilestoneUpdate(milestone.RecognizerId, milestone.MilestoneId, factId));
            steps.Add(new CommitStep("milestone", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // --- Stage 4: arc recognition over the post-effects facts. ---
        var mergedDimensions = DeltaPaths.Merge(dimensionUpdates);
        var intermediate = BuildState(
            input,
            mergedDimensions,
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            input.State.Arcs,
            input.State.Completion);

        var arcView = new StateCelView(intermediate, input.Settings, input.LocationPrivacy, input.Recent);
        var timelineEnded = input.Plan.ClockEnd >= WorldAdvancer.EndMinute(input.Timeframe);
        var recognition = ArcRecognizerPass.Recognize(
            input.State.Arcs,
            input.Recognizers,
            new List<AgentRuntime>(input.State.Agents.Values),
            intermediate.Facts,
            arcView,
            milestoneUpdates,
            timelineEnded);

        foreach (var milestone in recognition.Milestones)
        {
            steps.Add(new CommitStep("arc", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // --- Stage 5: cooldowns (the storylet's declared cooldown). ---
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
            // N steps must block the N steps AFTER the committing one. Eligibility rejects while
            // StepIndex < UntilStep (StoryletSelector), so UntilStep is the first ALLOWED step: commit at S with
            // steps: N writes S + N + 1, blocking S+1..S+N. Without the +1 a 1-step cooldown blocked nothing (the very
            // next step matched S+1 < S+1 = false). The minutes side already reads the same way, because UntilMinute is
            // the first allowed clock minute (ClockMinute < UntilMinute).
            untilStep = input.Plan.StepIndex + declared.Steps.Value + 1;
        }

        foreach (var key in CooldownKeys.For(declared, input.Storylet.Id, initiatorAgentId))
        {
            cooldownUpdates.Add(new CooldownUpdate(key, untilMinute, untilStep));
            steps.Add(new CommitStep("cooldown", key));
        }

        // --- Completion: an arc reaching a basin closes THAT ARC, not the story. Session completion is scheduled only by
        // the completion check at the timeline's end (or an explicit scenario completion), so a resolved arc leaves the
        // night running with ordinary play. ---
        var completion = input.State.Completion;

        var committed = BuildState(
            input,
            mergedDimensions,
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            recognition.Arcs,
            completion);

        return new CommitResult(
            committed,
            steps,
            newFacts,
            mergedDimensions,
            beliefUpdates,
            milestoneUpdates,
            cooldownUpdates,
            moves,
            recognition.Arcs,
            completion,
            presenceRejections,
            rejectedFacts);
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
        IReadOnlyList<ArcInstance> arcs,
        Completion? completion,
        IReadOnlyList<RngDraw> draws)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(delta);
        ArgumentNullException.ThrowIfNull(arcs);
        ArgumentNullException.ThrowIfNull(draws);

        return Compose(
            state,
            delta.DimensionUpdates,
            delta.NewFacts,
            delta.BeliefUpdates,
            delta.CooldownUpdates,
            delta.Moves,
            arcs,
            completion,
            stepIndex,
            clockMinute,
            draws);
    }

    private static DramaState BuildState(
        CommitInput input,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        IReadOnlyList<ArcInstance> arcs,
        Completion? completion)
        => Compose(
            input.State,
            updates,
            newFacts,
            beliefs,
            cooldowns,
            moves,
            arcs,
            completion,
            input.Plan.StepIndex,
            input.Plan.ClockEnd,
            input.Plan.Draws);

    private static DramaState Compose(
        DramaState state,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        IReadOnlyList<ArcInstance> arcs,
        Completion? completion,
        int stepIndex,
        int clockMinute,
        IReadOnlyList<RngDraw> draws)
    {
        var agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal);
        var dyads = new SortedDictionary<string, DyadRuntime>(state.Dyads, StringComparer.Ordinal);
        var couples = new SortedDictionary<string, CoupleRuntime>(state.Couples, StringComparer.Ordinal);
        var reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal);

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
                null,
                belief.Pretence,
                null);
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
            Arcs = arcs,
            Cooldowns = cooldownMap,
            Rng = rng,
            Completion = completion,
        };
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

    /// <summary>
    /// The first Agent-typed argument of <paramref name="fact"/> that names an agent the session does not contain, or null
    /// when every agent argument resolves. Reading the fact type's own schema is what makes this precise: a Text argument
    /// that happens to look like a name is not touched, and a fact type with no agent arguments can never fail it. This is
    /// the commit boundary's guarantee that an extraction claim about a character who does not exist is a refused FACT,
    /// never a dead step (session 840bd051 step 17).
    /// </summary>
    private static FactRejection? UnknownAgentArgument(Fact fact, CommitInput input)
    {
        for (var i = 0; i < input.FactTypes.Count; i++)
        {
            var declared = input.FactTypes[i];
            if (!string.Equals(declared.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var argument in declared.Payload.Args)
            {
                if (argument.Type != FactArgType.Agent)
                {
                    continue;
                }

                if (!fact.Args.TryGetValue(argument.Name, out var raw)
                    || raw is not string agentId
                    || agentId.Length == 0
                    || input.State.Agents.ContainsKey(agentId))
                {
                    continue;
                }

                return new FactRejection(
                    UnknownAgentArgumentCode,
                    fact.FactId,
                    fact.FactTypeId,
                    argument.Name,
                    agentId,
                    $"the {fact.Provenance}-originated fact '{fact.FactId}' of type '{fact.FactTypeId}' names "
                    + $"'{agentId}' in its '{argument.Name}' argument, and no agent of that id or name is in the session's "
                    + $"cast ({input.State.Agents.Count} agents). The fact was refused and nothing moved; the step commits.");
            }

            return null;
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
}

/// <summary>DATA-MODEL 12.1: the fact channels a committed fact may carry.</summary>
public static class FactChannels
{
    public const string Public = "Public";

    public const string Covert = "Covert";

    public const string Private = "Private";

    public const string Backstory = "Backstory";
}
