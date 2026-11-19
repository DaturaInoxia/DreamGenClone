using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one storylet selection (stage 4, ARCHITECTURE-V2 section 11 items 1-3).</summary>
/// <param name="Locations">
/// The scenario's declared places (ARCHITECTURE-V2 section 16.1). Selection resolves the beat's place once from the
/// chosen binding and the storylet's optional declared <c>location</c>, and rejects a candidate whose bound roles are not
/// co-present there (<c>presence:&lt;role&gt;</c>) instead of teleporting them into the scene.
/// </param>
public sealed record SelectionRequest(
    IReadOnlyList<StoryletEntry> Candidates,
    IReadOnlyList<AgentRuntime> Agents,
    IntentionsSnapshot Intentions,
    ICelState State,
    IReadOnlyDictionary<string, Cooldown> Cooldowns,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    SessionSettings Settings,
    decimal TendencyInfluenceCap,
    IntensityWindow IntensityWindow,
    string ScenarioId,
    string? PickedStoryletId,
    int StepIndex,
    ulong SessionSeed,
    long SelectDrawIndex,
    long TiebreakDrawIndex,
    IReadOnlyList<LocationDefinition> Locations)
{
    /// <summary>The scenario's declared places, the one answer existence and adjacency come from.</summary>
    public LocationMap Places { get; } = LocationMap.From(Locations);
}

/// <summary>The chosen storylet, its role binding, the place its beat happens in, and the full eligibility report
/// (journaled, DATA-MODEL 8). <see cref="ArrivedAgentIds"/> names the bound agents the beat itself brings into the scene
/// through a declared <c>move</c>/<c>move_to</c> effect (ARCHITECTURE-V2 section 16.1 rule 3): the scene's cast includes
/// them because the movement commits with the beat.</summary>
public sealed record SelectionResult(
    StoryletEntry Storylet,
    SortedDictionary<string, string> Bindings,
    decimal IntentionStrength,
    IReadOnlyList<string> BoundaryRuleIds,
    EligibilityReport Report,
    IReadOnlyList<RngDraw> Draws,
    string SceneLocationId,
    IReadOnlyList<string> ArrivedAgentIds);

/// <summary>
/// The outcome of one selection attempt: the chosen storylet and its report, or <c>null</c> plus the eligibility
/// report when nothing was selectable. The headless simulator records the report as a stall instead of throwing;
/// <see cref="StoryletSelector.Select"/> turns <c>null</c> back into <c>DRAMA-SEL-001</c>.
/// </summary>
public sealed record SelectionOutcome(SelectionResult? Result, EligibilityReport Report);

/// <summary>
/// B-170 T-S2-31 / ARCHITECTURE-V2 section 11 items 1-3, 5, 8: the storylet selector. It gathers the candidates, binds
/// their roles, evaluates eligibility (role binding, the initiator's own intention, preconditions, hard boundaries,
/// hard limits, cooldowns), scores salience (the exact five-term product of ARCHITECTURE-V2 section 11.2: intention
/// strength x interest x intensity-envelope fit x tendency bias), and draws a WEIGHTED candidate on
/// <c>director.select</c>.
/// The weighted draw is the design's variety mechanism (ARCHITECTURE-V2 line 320); salience sets the weights, it does not
/// veto. It never reads an arc recognizer, a step count, or a turn count (I-18). When nothing is eligible — or nothing
/// eligible has positive salience — it throws <c>DRAMA-SEL-001</c> with the eligibility report.
/// </summary>
public static class StoryletSelector
{
    /// <summary>B-170 DATA-MODEL 6.2: the weighted selection stream.</summary>
    public const string SelectStream = "director.select";

    /// <summary>B-170 DATA-MODEL 6.2: the role-binding tie-break stream.</summary>
    public const string TiebreakStream = "director.tiebreak";

    /// <summary>The intention strength a <c>World</c>-initiated storylet carries: the world needs no character's intention.</summary>
    public const decimal WorldIntentionStrength = 1m;

    public static SelectionResult Select(SelectionRequest request)
    {
        var outcome = TrySelect(request);
        if (outcome.Result is null)
        {
            throw new DramaConfigurationException("DRAMA-SEL-001", Describe(outcome.Report.Candidates));
        }

        return outcome.Result;
    }

    /// <summary>
    /// The non-throwing selection path: identical evaluation and draws, but a request with nothing selectable returns
    /// <c>null</c> plus the eligibility report instead of <c>DRAMA-SEL-001</c>. Invalid catalog configuration and CEL
    /// errors still throw, because those are bugs, not an expected empty moment.
    /// </summary>
    public static SelectionOutcome TrySelect(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Candidates);
        ArgumentNullException.ThrowIfNull(request.Agents);
        ArgumentNullException.ThrowIfNull(request.Intentions);
        ArgumentNullException.ThrowIfNull(request.State);
        ArgumentNullException.ThrowIfNull(request.Cooldowns);
        ArgumentNullException.ThrowIfNull(request.BoundaryRules);
        ArgumentNullException.ThrowIfNull(request.Tendencies);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.IntensityWindow);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ScenarioId);

        var agents = new List<AgentRuntime>(request.Agents);
        agents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var byId = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var candidate in request.Candidates)
        {
            if (!byId.TryAdd(candidate.Id, candidate))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{candidate.Id}': duplicate candidate.");
            }
        }

        var draws = new List<RngDraw>();
        var tiebreakIndex = request.TiebreakDrawIndex;
        var evaluations = new List<Evaluation>();

        if (request.PickedStoryletId is not null)
        {
            if (!byId.TryGetValue(request.PickedStoryletId, out var picked))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='Storylet', EntryId='{request.PickedStoryletId}': the picked storylet is not in the pinned catalog.");
            }

            evaluations.Add(Evaluate(picked, request, agents, ref tiebreakIndex, draws));
        }
        else
        {
            foreach (var entry in byId.Values)
            {
                evaluations.Add(Evaluate(entry, request, agents, ref tiebreakIndex, draws));
            }
        }

        var report = new List<EligibilityCandidate>(evaluations.Count);
        foreach (var evaluation in evaluations)
        {
            report.Add(evaluation.Report);
        }

        var selectable = new List<Evaluation>();
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                selectable.Add(evaluation);
            }
        }

        if (selectable.Count == 0)
        {
            return new SelectionOutcome(null, new EligibilityReport(report, null));
        }

        var chosen = selectable[0];
        if (request.PickedStoryletId is null)
        {
            // ARCHITECTURE-V2 line 320: a WEIGHTED DRAW over the eligible candidates, with salience as the weight. The
            // seeded director.select draw is journaled; equal weights therefore give every tied candidate its share and
            // different seeds produce different sessions. Salience sets the weights; it does not veto.
            var draw = NextDraw(SelectStream, request.SelectDrawIndex, request.SessionSeed, "select");
            draws.Add(draw);

            var total = 0m;
            foreach (var evaluation in selectable)
            {
                total += evaluation.Report.Salience;
            }

            var target = draw.Value * total;
            var cumulative = 0m;
            foreach (var evaluation in selectable)
            {
                cumulative += evaluation.Report.Salience;
                if (target < cumulative)
                {
                    chosen = evaluation;
                    break;
                }
            }
        }

        var finalReport = new EligibilityReport(report, chosen.Report.StoryletId);
        return new SelectionOutcome(
            new SelectionResult(
                chosen.Storylet,
                chosen.Bindings,
                chosen.Report.IntentionStrength,
                chosen.BoundaryRuleIds,
                finalReport,
                draws,
                chosen.SceneLocationId
                    ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Storylet '{chosen.Storylet.Id}' was drawn with no scene location; a beat always happens "
                        + "somewhere (ARCHITECTURE-V2 section 16.1)."),
                chosen.ArrivedAgentIds),
            finalReport);
    }

    private sealed record Evaluation(
        StoryletEntry Storylet,
        EligibilityCandidate Report,
        SortedDictionary<string, string> Bindings,
        IReadOnlyList<string> BoundaryRuleIds,
        string? SceneLocationId,
        IReadOnlyList<string> ArrivedAgentIds);

    private static Evaluation Evaluate(
        StoryletEntry entry,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws)
    {
        var storylet = entry.Payload;
        if (storylet.Initiator is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': required.");
        }

        var initiatorRole = storylet.Initiator.Role;
        var world = storylet.Initiator.World == true;
        if (initiatorRole is not null && world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is allowed.");
        }

        if (initiatorRole is null && !world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is required.");
        }

        var failed = new List<string>();
        var boundaryIds = new List<string>();
        var intentionStrength = WorldIntentionStrength;
        string? sceneLocationId = null;
        IReadOnlyList<string> arrivedAgentIds = [];
        var initiatorAgents = new List<(AgentRuntime Agent, decimal Strength)>();

        if (initiatorRole is not null)
        {
            foreach (var agent in agents)
            {
                if (!string.Equals(agent.Role, initiatorRole, StringComparison.Ordinal))
                {
                    continue;
                }

                if (request.Intentions.TryGetStrength(agent.AgentId, entry.Id, out var strength))
                {
                    initiatorAgents.Add((agent, strength));
                }
            }

            if (initiatorAgents.Count == 0)
            {
                failed.Add("intention");
                intentionStrength = 0m;
            }
            else
            {
                initiatorAgents.Sort(CompareInitiatorCandidates);
                intentionStrength = initiatorAgents[0].Strength;
            }
        }

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (failed.Count == 0)
        {
            var chosen = ChooseBinding(entry, initiatorRole, initiatorAgents, request, agents, ref tiebreakIndex, draws, failed);
            if (chosen is null)
            {
                if (initiatorRole is not null)
                {
                    intentionStrength = 0m;
                }

                return new Evaluation(entry, 
                    new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m),
                    bindings,
                    boundaryIds,
                    SceneLocationId: null,
                    ArrivedAgentIds: []);
            }

            bindings = chosen;

            if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var chosenInitiator))
            {
                foreach (var candidate in initiatorAgents)
                {
                    if (string.Equals(candidate.Agent.AgentId, chosenInitiator, StringComparison.Ordinal))
                    {
                        intentionStrength = candidate.Strength;
                    }
                }
            }

            var preconditions = CelEvaluator.Evaluate(
                CelParser.Parse(storylet.Preconditions),
                request.State,
                AsBindings(bindings));

            if (preconditions is not bool holds)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{entry.Id}' field 'preconditions': expected Bool, got {preconditions.GetType().Name}.");
            }

            if (!holds)
            {
                failed.Add("preconditions");
            }

            boundaryIds.AddRange(EvaluateBoundaries(entry, bindings, agents, request, failed));
            EvaluateHardLimits(entry, bindings, agents, failed);
            EvaluateCooldowns(entry, bindings, initiatorRole, request, failed);

            // ARCHITECTURE-V2 section 16.1 rule 3: the beat's place is resolved from the declared location, a declared
            // relocation policy (the scenario's most private place), the role the beat's own movements gather everyone
            // to, or the initiator; and every bound role must be there OR be brought there by a movement the storylet
            // itself declares (move/move_to, or the relocation's movement of its own roles). A role that would have to be
            // teleported makes the candidate INELIGIBLE instead; that movement is not silent, it commits with the beat.
            sceneLocationId = ScenePlacement.TryResolve(storylet, bindings, agents, request.Places, entry.Id);
            var movements = ScenePlacement.Movements(storylet, sceneLocationId);
            if (sceneLocationId is null)
            {
                failed.Add("presence:scene");
            }
            else
            {
                foreach (var missing in ScenePlacement.MissingRoles(bindings, agents, sceneLocationId, movements))
                {
                    failed.Add($"presence:{missing}");
                }

                arrivedAgentIds = ScenePlacement.ArrivedAgentIds(
                    ScenePlacement.ArrivedRoles(movements, bindings, agents, sceneLocationId),
                    bindings);
            }
        }

        if (failed.Count > 0)
        {
            return new Evaluation(entry, 
                new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m),
                bindings,
                boundaryIds,
                sceneLocationId,
                arrivedAgentIds);
        }

        // Interest is evaluated PER CANDIDATE under the candidate's own role bindings, which is what makes a
        // state-scaled rung weight possible: the same storylet expression resolves differently depending on whom the
        // roles bind and what their needs are. A constant payload ("10") is simply a literal expression.
        var interestValue = CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Interest),
            request.State,
            AsBindings(bindings));

        if (interestValue is not decimal interest)
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"Kind='Storylet', EntryId='{entry.Id}' field 'interest': expected Number, got {interestValue.GetType().Name}.");
        }

        // Interest may be authored as a function of live state (W7 Option A), so a candidate's expression can evaluate
        // below zero for some bindings even though the catalog is valid. Clamp to zero instead of rejecting the whole
        // selection: salience already treats zero as "not drawable", and the clamp keeps the expression total over the
        // whole legal state range. It is never negative and the clamped value is what the journal reports.
        if (interest < 0m)
        {
            interest = 0m;
        }

        var envelopeFit = IntensityExecutor.EnvelopeFit(storylet.IntensityBand, request.IntensityWindow);
        var tendencyBias = TendencyBias(entry, request);
        // ARCHITECTURE-V2 section 11.2: exactly the five-term product. A sixth term is a design change, not a bug fix.
        var salience = intentionStrength * interest * envelopeFit * tendencyBias;

        return new Evaluation(entry, 
            new EligibilityCandidate(
                entry.Id,
                bindings,
                true,
                [],
                intentionStrength,
                interest,
                envelopeFit,
                tendencyBias,
                salience),
            bindings,
            boundaryIds,
            sceneLocationId
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{entry.Id}' is eligible with no scene location; a beat always happens somewhere "
                    + "(ARCHITECTURE-V2 section 16.1)."),
            arrivedAgentIds);
    }

    private static SortedDictionary<string, string>? ChooseBinding(
        StoryletEntry entry,
        string? initiatorRole,
        IReadOnlyList<(AgentRuntime Agent, decimal Strength)> initiatorAgents,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws,
        List<string> failed)
    {
        var orderedRoles = new List<StoryletRole>(entry.Payload.Roles);
        orderedRoles.Sort(CompareRoles);

        var slots = new List<(string Name, string Eligibility)>(orderedRoles.Count);
        foreach (var role in orderedRoles)
        {
            slots.Add((role.Name, role.Eligibility));
        }

        var seeds = new List<SortedDictionary<string, string>>();
        if (initiatorRole is null)
        {
            seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal));
        }
        else
        {
            foreach (var candidate in initiatorAgents)
            {
                seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal)
                {
                    [initiatorRole] = candidate.Agent.AgentId,
                });
            }
        }

        var results = new List<SortedDictionary<string, string>>();
        var blocked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var seed in seeds)
        {
            var search = RoleBinder.Enumerate(slots, seed, agents, request.State);
            results.AddRange(search.Bindings);
            foreach (var role in search.BlockedRoles)
            {
                blocked.Add(role);
            }
        }

        if (results.Count == 0)
        {
            if (blocked.Count == 0)
            {
                failed.Add("binding");
                return null;
            }

            var names = new List<string>(blocked);
            names.Sort(StringComparer.Ordinal);
            foreach (var name in names)
            {
                failed.Add($"role:{name}");
            }

            return null;
        }

        if (results.Count == 1)
        {
            return results[0];
        }

        var draw = NextDraw(TiebreakStream, tiebreakIndex, request.SessionSeed, "binding-tiebreak");
        draws.Add(draw);
        tiebreakIndex++;

        var index = (int)(draw.Value * results.Count);
        if (index >= results.Count)
        {
            index = results.Count - 1;
        }

        return results[index];
    }

    private static IReadOnlyList<string> EvaluateBoundaries(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        SelectionRequest request,
        List<string> failed)
    {
        var rules = new List<BoundaryRuleEntry>(request.BoundaryRules);
        rules.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var applied = new List<string>();
        foreach (var rule in rules)
        {
            if (!ScopeMatches(rule, bindings, agents, request.ScenarioId))
            {
                continue;
            }

            applied.Add(rule.Id);
            if (Blocks(rule, entry, bindings, request))
            {
                failed.Add($"boundary:{rule.Id}");
                return applied;
            }
        }

        return applied;
    }

    private static bool ScopeMatches(
        BoundaryRuleEntry rule,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        string scenarioId)
    {
        switch (rule.Payload.Scope)
        {
            case GlobalBoundaryScope:
                return true;

            case ScenarioBoundaryScope scenario:
                return string.Equals(scenario.Scenario, scenarioId, StringComparison.Ordinal);

            case CharacterBoundaryScope character:
                foreach (var pair in bindings)
                {
                    var agent = FindAgent(agents, pair.Value);
                    if (string.Equals(agent.AgentId, character.Character, StringComparison.Ordinal)
                        || (agent.CharacterDefinitionId is not null
                            && string.Equals(agent.CharacterDefinitionId, character.Character, StringComparison.Ordinal)))
                    {
                        return true;
                    }
                }

                return false;

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'scope': unknown scope '{rule.Payload.Scope.GetType().Name}'.");
        }
    }

    private static bool Blocks(
        BoundaryRuleEntry rule,
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        SelectionRequest request)
    {
        switch (rule.Payload.Kind)
        {
            case BoundaryKind.Tag:
            {
                var tags = rule.Payload.Tags;
                if (tags is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'tags': required for a Tag boundary.");
                }

                foreach (var tag in tags)
                {
                    if (entry.Payload.Tags.Contains(tag, StringComparer.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            case BoundaryKind.Predicate:
            {
                var source = rule.Payload.Predicate;
                if (source is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': required for a Predicate boundary.");
                }

                var value = CelEvaluator.Evaluate(CelParser.Parse(source), request.State, AsBindings(bindings));
                if (value is bool blocked)
                {
                    return blocked;
                }

                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': expected Bool, got {value.GetType().Name}.");
            }

            case BoundaryKind.Lexicon:
            {
                var lexicon = rule.Payload.Lexicon;
                if (lexicon is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'lexicon': required for a Lexicon boundary.");
                }

                foreach (var term in lexicon)
                {
                    if (ContractMentions(entry, term))
                    {
                        return true;
                    }
                }

                return false;
            }

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'kind': unknown kind '{rule.Payload.Kind}'.");
        }
    }

    private static bool ContractMentions(StoryletEntry entry, string term)
    {
        var contract = entry.Payload.Contract;
        if (Mentions(contract.MustInclude, term)
            || Mentions(contract.MustNot, term)
            || contract.StopCondition.Contains(term, StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var action in contract.CovertActions)
        {
            if (action.Description.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var check in entry.Payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                if (Mentions(outcome.Contract.MustInclude, term) || Mentions(outcome.Contract.MustNot, term))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Mentions(IReadOnlyList<string> clauses, string term)
    {
        foreach (var clause in clauses)
        {
            if (clause.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void EvaluateHardLimits(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        List<string> failed)
    {
        foreach (var pair in bindings)
        {
            var agent = FindAgent(agents, pair.Value);
            foreach (var limit in agent.Limits)
            {
                if (limit.Hard && entry.Payload.Tags.Contains(limit.Tag, StringComparer.Ordinal))
                {
                    failed.Add($"hard-limit:{limit.Tag}");
                }
            }
        }
    }

    private static void EvaluateCooldowns(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        string? initiatorRole,
        SelectionRequest request,
        List<string> failed)
    {
        var cooldown = entry.Payload.Cooldown;
        if (cooldown is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'cooldown': required.");
        }

        string? initiatorAgentId = null;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var bound))
        {
            initiatorAgentId = bound;
        }

        foreach (var key in CooldownKeys.For(cooldown, entry.Id, initiatorAgentId))
        {
            if (!request.Cooldowns.TryGetValue(key, out var active))
            {
                continue;
            }

            if (active.UntilMinute is not null && request.State.ClockMinute < active.UntilMinute.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }

            if (active.UntilStep is not null && request.StepIndex < active.UntilStep.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }
        }
    }

    private static decimal TendencyBias(StoryletEntry entry, SelectionRequest request)
    {
        var influence = request.Settings.TendencyInfluence < request.TendencyInfluenceCap
            ? request.Settings.TendencyInfluence
            : request.TendencyInfluenceCap;

        if (influence < 0m || influence > 1m)
        {
            throw ConfigError($"session tendency influence {influence} is outside 0..1.");
        }

        var bundles = new SortedDictionary<string, TendencyBundleEntry>(StringComparer.Ordinal);
        foreach (var bundle in request.Tendencies)
        {
            if (!bundles.TryAdd(bundle.Id, bundle))
            {
                throw ConfigError($"Kind='TendencyBundle', EntryId='{bundle.Id}': duplicate entry.");
            }
        }

        var raw = 0m;
        foreach (var setting in request.Settings.Tendencies)
        {
            if (!bundles.TryGetValue(setting.TendencyId, out var bundle))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='TendencyBundle', EntryId='{setting.TendencyId}': no resolved tendency bundle.");
            }

            var weight = 0m;
            foreach (var tagWeight in bundle.Payload.TagWeights)
            {
                if (entry.Payload.Tags.Contains(tagWeight.Tag, StringComparer.Ordinal))
                {
                    weight += tagWeight.Weight;
                }
            }

            raw += setting.Weight * weight;
        }

        if (raw > influence)
        {
            raw = influence;
        }

        if (raw < -influence)
        {
            raw = -influence;
        }

        return 1m + raw;
    }

    private static RngDraw NextDraw(string stream, long index, ulong sessionSeed, string purpose)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"stream '{stream}': negative draw index {index}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, stream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        return new RngDraw(stream, index, value, purpose);
    }

    private static SortedDictionary<string, object> AsBindings(IReadOnlyDictionary<string, string> bindings)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        return values;
    }

    private static AgentRuntime FindAgent(IReadOnlyList<AgentRuntime> agents, string agentId)
    {
        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        throw new DramaConfigurationException("DRAMA-CFG-002", $"agent '{agentId}' is not in the cast.");
    }

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static int CompareInitiatorCandidates((AgentRuntime Agent, decimal Strength) left, (AgentRuntime Agent, decimal Strength) right)
    {
        var strength = right.Strength.CompareTo(left.Strength);
        return strength != 0 ? strength : string.CompareOrdinal(left.Agent.AgentId, right.Agent.AgentId);
    }

    private static string Describe(IReadOnlyList<EligibilityCandidate> candidates)
    {
        var parts = new List<string>(candidates.Count);
        foreach (var candidate in candidates)
        {
            parts.Add($"'{candidate.StoryletId}' failed [{string.Join(", ", candidate.Failed)}]");
        }

        if (parts.Count == 0)
        {
            return "no eligible storylet: no candidate storylets were supplied.";
        }

        return "no eligible storylet: " + string.Join("; ", parts);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
