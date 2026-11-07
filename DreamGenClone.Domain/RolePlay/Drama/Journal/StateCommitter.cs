using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using ArcRecognizerPass = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>The inputs of one commit (ARCHITECTURE-V2 section 7 stage 10).</summary>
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
    RecentBeatWindow Recent,
    string SceneLocationId,
    Func<string> NextFactId);

/// <summary>One entry of the ordered commit log, so the fixed ARCH-7 order is observable and testable.</summary>
public sealed record CommitStep(string Stage, string Detail);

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
    Completion? Completion);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 7 stage 10: the state committer. It applies a step in the fixed order —
/// <b>effects</b> (storylet effects then the committed outcome branches), <b>perception</b> (a perceiver's belief updates
/// before any influence on that perceiver), <b>milestones</b> (the storylet's declared milestone facts), <b>arc
/// recognition</b>, and <b>cooldowns</b> — and returns a new <see cref="DramaState"/> plus every delta. A reached basin
/// schedules the closing storylet. Pure: it reads the pre-step state for every effect (the deltas compose), never mutates
/// the input state, never reads a wall clock, and never generates an id (the caller supplies the id sequence).
/// </summary>
public static class StateCommitter
{
    /// <summary>The provenance recorded on every fact and dimension this committer commits.</summary>
    public const string Provenance = "Engine";

    /// <summary>The fact type a <c>milestone()</c> effect records (DATA-MODEL 5.5).</summary>
    public const string MilestoneFactType = "milestone";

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

        var context = new EffectContext(input.Plan.StepIndex, input.Plan.ClockEnd, Provenance, input.NextFactId);
        var view = new StateCelView(input.State, input.Settings, input.LocationPrivacy, input.Recent);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in input.Plan.RoleBindings)
        {
            bindings[pair.Key] = pair.Value;
        }

        // A fact read back through the journal carries its args as JsonElement nodes; the rest of the engine treats an
        // argument as a string or a decimal (DATA-MODEL 6.3). That mismatch silently broke fact matching: a replayed
        // fact's arg is a JSON node, a pattern variable is a string, so exists(fact('desire-spoken', {a: wife})) compared
        // two different types and answered false. Normalising keeps one shape for the whole state. The serialised form is
        // unchanged, so the canonical hash is unaffected.
        static Fact NormaliseFact(Fact fact)
    {
        var normalised = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            normalised[pair.Key] = pair.Value switch
            {
                System.Text.Json.JsonElement element when element.ValueKind == System.Text.Json.JsonValueKind.String
                    => element.GetString()!,
                System.Text.Json.JsonElement element when element.ValueKind == System.Text.Json.JsonValueKind.Number
                    => element.GetDecimal(),
                _ => pair.Value,
            };
        }

        return fact with { Args = normalised };
    }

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
            var outcome = FindOutcome(input.Storylet, check);
            foreach (var source in outcome.Effects)
            {
                effects.Add(CelParser.Parse(source));
            }

            steps.Add(new CommitStep("effects", $"outcome:{check.CheckId}={check.OutcomeId}"));
        }

        Absorb(CelEffects.Apply(effects, view, bindings, context, DimensionRegistry.ResolveNumericSpec));

        // --- Stage 1b: the reconciled extraction facts accepted for this step (prose- or operator-originated). ---
        foreach (var fact in committedFacts)
        {
            newFacts.Add(fact);
            steps.Add(new CommitStep("extract", fact.FactId));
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

        // --- Stage 2b: perception. For each perceiver, belief updates run before that perceiver's influence effects. ---
        var perceivable = new List<Fact>(newFacts);
        foreach (var fact in perceivable)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Influence.Count == 0 || fact.Channel == FactChannels.Private || fact.Channel == FactChannels.Backstory)
            {
                continue;
            }

            var perceivers = Perceivers(input, fact);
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
            untilStep = input.Plan.StepIndex + declared.Steps.Value;
        }

        foreach (var key in CooldownKeys.For(declared, input.Storylet.Id, initiatorAgentId))
        {
            cooldownUpdates.Add(new CooldownUpdate(key, untilMinute, untilStep));
            steps.Add(new CommitStep("cooldown", key));
        }

        // --- Completion: a basin that every active arc instance rests in schedules the closing storylet. ---
        Completion? completion = input.State.Completion;
        if (recognition.AllInBasins)
        {
            completion = CompletionCheck.ScheduleClosing(recognition.Arcs, input.Storylets);
            var closingDetail = "closing";
            if (completion.ClosingStoryletId is not null)
            {
                closingDetail = completion.ClosingStoryletId;
            }

            steps.Add(new CommitStep("completion", closingDetail));
        }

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
            completion);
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

    private static IReadOnlyList<string> Perceivers(CommitInput input, Fact fact)
    {
        switch (fact.Channel)
        {
            case FactChannels.Public:
            {
                var present = new List<string>();
                foreach (var pair in input.State.Agents)
                {
                    if (string.Equals(pair.Value.LocationId, input.SceneLocationId, StringComparison.Ordinal))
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
            case FactChannels.Backstory:
                return [];

            default:
                throw ConfigError($"Kind='FactType', EntryId='{fact.FactTypeId}' field 'channel': unknown channel '{fact.Channel}'.");
        }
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
