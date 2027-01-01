using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// The recent-beat window a storylet's <c>Interest</c> may read (<c>recent.tension</c>, <c>recent.tag('t')</c>;
/// DATA-MODEL 5.3 — those paths are legal in <c>Storylet.interest</c> only). The window is derived from the journal by
/// the caller; the domain never keeps a counter of its own for it (I-18).
/// </summary>
public sealed record RecentBeatWindow(decimal Tension, IReadOnlySet<string> Tags);

/// <summary>
/// The pure read adapter the CEL evaluator, the effects executor, and every director component run against: an
/// <see cref="ICelState"/> over one committed <see cref="DramaState"/> plus the two things the state does not store —
/// the scenario's authored location privacy and the recent-beat window. It never mutates the state and it never
/// invents a value: a read of an agent, dimension, dyad, couple, reason, belief, or location the state does not hold
/// fails with <c>DRAMA-CEL-003</c> (ARCHITECTURE-V2 section 7 stage 3: "CEL runtime error: abort with path diagnostic").
/// </summary>
public sealed class StateCelView : ICelState
{
    private readonly DramaState _state;
    private readonly SessionSettings _settings;
    private readonly IReadOnlyDictionary<string, decimal> _locationPrivacy;
    private readonly RecentBeatWindow _recent;

    public StateCelView(
        DramaState state,
        SessionSettings settings,
        IReadOnlyDictionary<string, decimal> locationPrivacy,
        RecentBeatWindow recent)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(locationPrivacy);
        ArgumentNullException.ThrowIfNull(recent);

        _state = state;
        _settings = settings;
        _locationPrivacy = locationPrivacy;
        _recent = recent;
    }

    /// <summary>The committed state behind the view (read-only use; the view never mutates it).</summary>
    public DramaState State => _state;

    /// <summary>
    /// A read-only projection with the named agents moved to a destination. The exposure route planner uses this to
    /// judge the DESTINATION's live gate without committing the move; the original state is untouched.
    /// </summary>
    public StateCelView WithAgentsAt(IReadOnlyDictionary<string, string> locations)
    {
        ArgumentNullException.ThrowIfNull(locations);
        var agents = new SortedDictionary<string, AgentRuntime>(_state.Agents, StringComparer.Ordinal);
        foreach (var pair in locations)
        {
            if (!agents.TryGetValue(pair.Key, out var agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"StateCelView.WithAgentsAt: agent '{pair.Key}' is not in the state; a destination projection cannot "
                    + "invent an agent.");
            }

            agents[pair.Key] = agent with { LocationId = pair.Value };
        }

        return new StateCelView(_state with { Agents = agents }, _settings, _locationPrivacy, _recent);
    }

    public int ClockMinute => _state.Clock.Minute;

    public int StepIndex => _state.StepIndex;

    public decimal AgentDimension(string agentId, string dimension)
    {
        var agent = RequireAgent(agentId);
        if (!agent.Dims.TryGetValue(dimension, out var value))
        {
            throw RuntimeError($"agent '{agentId}' has no dimension '{dimension}'.");
        }

        return value;
    }

    public decimal DyadDimension(string a, string b, string dimension)
    {
        var dyad = RequireDyad(a, b, dimension);
        if (!dyad.Dims.TryGetValue(dimension, out var value))
        {
            throw RuntimeError($"dyad '{a}|{b}' has no dimension '{dimension}'.");
        }

        return value;
    }

    /// <summary>MULTIPLE OTHER MEN: the non-throwing dyad read for the selector's binding preference.</summary>
    public bool TryDyadDimension(string a, string b, string dimension, out decimal value)
    {
        if (DimensionRegistry.IsSymmetricDyadDimension(dimension)
            && _state.Dyads.TryGetValue(CoupleKey(a, b), out var ordered)
            && ordered.Dims.TryGetValue(dimension, out value))
        {
            return true;
        }

        if (_state.Dyads.TryGetValue($"{a}|{b}", out var directed)
            && directed.Dims.TryGetValue(dimension, out value))
        {
            return true;
        }

        if (_state.Dyads.TryGetValue($"{b}|{a}", out var reversed)
            && reversed.Dims.TryGetValue(dimension, out value))
        {
            return true;
        }

        value = 0m;
        return false;
    }

    public object CoupleItem(string a, string b, string item, string? partner)
    {
        var couple = RequireCouple(a, b);
        switch (item)
        {
            case "type":
                return couple.Type;
            case "frequency":
                return couple.Frequency;
            case "variety":
                return couple.Variety;
            case "initiativeBalance":
                return couple.InitiativeBalance;
            case "satisfaction":
                if (partner is null)
                {
                    throw RuntimeError($"couple '{a}|{b}'.satisfaction requires a partner.");
                }

                if (!couple.Satisfaction.TryGetValue(partner, out var satisfaction))
                {
                    throw RuntimeError($"couple '{a}|{b}' has no satisfaction for '{partner}'.");
                }

                return satisfaction;
            default:
                throw RuntimeError($"couple item '{item}' is not readable.");
        }
    }

    public object ReasonValue(string agentId, string reasonId, string member)
    {
        if (!_state.Reasons.TryGetValue($"{agentId}|{reasonId}", out var track))
        {
            // D-621 IG-05 (operator veto of D-621d): restore the no-fallback failure. A missing reason track is a state
            // config error, never a silent zero; CatalogValidator also validates literal reason ids in storylet CEL.
            throw RuntimeError($"agent '{agentId}' has no reason track '{reasonId}'.");
        }

        return member switch
        {
            "progress" => track.Progress,
            "active" => track.Active,
            _ => throw RuntimeError($"reason member '{member}' is not readable."),
        };
    }

    public object BeliefValue(string holderId, string propositionKey, string member)
    {
        if (!_state.Beliefs.TryGetValue($"{holderId}|{propositionKey}", out var belief))
        {
            throw RuntimeError($"holder '{holderId}' has no belief '{propositionKey}'.");
        }

        return member switch
        {
            "confidence" => belief.Confidence,
            "level" => (decimal)belief.Level,
            "value" => belief.BelievedValue,
            _ => throw RuntimeError($"belief member '{member}' is not readable."),
        };
    }

    public decimal LocationPrivacy(string agentId)
    {
        var agent = RequireAgent(agentId);
        if (agent.LocationId is null)
        {
            throw RuntimeError($"agent '{agentId}' is off stage and has no location.");
        }

        if (!_locationPrivacy.TryGetValue(agent.LocationId, out var privacy))
        {
            throw RuntimeError($"location '{agent.LocationId}' has no authored privacy.");
        }

        return privacy;
    }

    public bool LocationWater(string agentId)
    {
        var agent = RequireAgent(agentId);
        if (agent.LocationId is null)
        {
            throw RuntimeError($"agent '{agentId}' is off stage and has no location.");
        }

        return WaterLocations.IsWater(agent.LocationId);
    }

    public decimal SessionNumber(string name)
    {
        return name switch
        {
            "crossingPropensityScale" => _settings.CrossingPropensityScale,
            "tendencyInfluence" => _settings.TendencyInfluence,
            _ => throw RuntimeError($"session field '{name}' is not readable."),
        };
    }

    public decimal RecentTension() => _recent.Tension;

    public bool HasRecentTag(string tag) => _recent.Tags.Contains(tag);

    /// <summary>
    /// <c>arc(x).milestone('id').achieved</c> — only legal inside arc recognizers and closing storylets (V-003). The
    /// binding value is the agent id the engine bound to the role, and the answer is whether a recognized instance bound
    /// to that agent recorded the milestone.
    /// </summary>
    public bool ArcMilestoneAchieved(string binding, string milestoneId)
    {
        // NO ARC RECOGNIZER (operator, 2026-12-04): the recognizer is removed, so no arc milestone can be achieved.
        _ = binding;
        _ = milestoneId;
        return false;
    }

    public IReadOnlyList<Fact> QueryFacts(FactPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);

        var matches = new List<Fact>();
        foreach (var fact in _state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, pattern.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            var all = true;
            foreach (var arg in pattern.Args)
            {
                if (!fact.Args.TryGetValue(arg.Key, out var value) || !Equals(value, arg.Value))
                {
                    all = false;
                    break;
                }
            }

            if (all)
            {
                matches.Add(fact);
            }
        }

        return matches;
    }

    public IReadOnlyList<Fact> AllFacts() => _state.Facts;

    public bool IsPresent(string agentId) => _state.Agents.TryGetValue(agentId, out var agent) && agent.LocationId is not null;

    public bool HasAgent(string agentId) => _state.Agents.ContainsKey(agentId);

    public string? LocationOf(string agentId)
    {
        if (!_state.Agents.TryGetValue(agentId, out var agent))
        {
            throw RuntimeError($"agent '{agentId}' does not exist.");
        }

        return agent.LocationId;
    }

    public IReadOnlyList<string> PresentAt(string locationId)
    {
        var present = new List<string>();
        foreach (var pair in _state.Agents)
        {
            if (string.Equals(pair.Value.LocationId, locationId, StringComparison.Ordinal))
            {
                present.Add(pair.Key);
            }
        }

        return present;
    }

    /// <summary>
    /// The agent married to <paramref name="agentId"/> (from <c>CoupleRuntime</c>), or <c>null</c> when the agent is in
    /// no couple. An agent in more than one couple is ambiguous and fails fast rather than picking one.
    /// </summary>
    public string? SpouseOf(string agentId)
    {
        string? spouse = null;
        foreach (var pair in _state.Couples)
        {
            var couple = pair.Value;
            string? other = null;
            if (string.Equals(couple.A, agentId, StringComparison.Ordinal))
            {
                other = couple.B;
            }
            else if (string.Equals(couple.B, agentId, StringComparison.Ordinal))
            {
                other = couple.A;
            }

            if (other is null)
            {
                continue;
            }

            if (spouse is not null && !string.Equals(spouse, other, StringComparison.Ordinal))
            {
                throw RuntimeError($"agent '{agentId}' is in more than one couple; spouse() is ambiguous.");
            }

            spouse = other;
        }

        return spouse;
    }

    public bool HasCouple(string a, string b)
        => _state.Couples.Values.Any(couple =>
            (string.Equals(couple.A, a, StringComparison.Ordinal) && string.Equals(couple.B, b, StringComparison.Ordinal))
            || (string.Equals(couple.A, b, StringComparison.Ordinal) && string.Equals(couple.B, a, StringComparison.Ordinal)));

    /// <summary>DATA-MODEL 4.2: the couple key is the ordinal-sorted <c>a|b</c>.</summary>
    public static string CoupleKey(string a, string b)
        => string.CompareOrdinal(a, b) <= 0 ? $"{a}|{b}" : $"{b}|{a}";

    private AgentRuntime RequireAgent(string agentId)
    {
        if (!_state.Agents.TryGetValue(agentId, out var agent))
        {
            throw RuntimeError($"agent '{agentId}' does not exist.");
        }

        return agent;
    }

    private DyadRuntime RequireDyad(string a, string b, string dimension)
    {
        // DATA-MODEL 4.2: a symmetric dimension has one value, stored under the ordinal-sorted pair key. Resolving the
        // exact direction first would return the other direction's directed-only stub and throw "no dimension" for
        // every caller whose first id sorts after the second (the defect recorded in FINISH-SYSTEM-DESIGN H.8.1).
        if (DimensionRegistry.IsSymmetricDyadDimension(dimension))
        {
            var orderedKey = CoupleKey(a, b);
            if (_state.Dyads.TryGetValue(orderedKey, out var ordered) && ordered.Dims.ContainsKey(dimension))
            {
                return ordered;
            }
        }

        if (_state.Dyads.TryGetValue($"{a}|{b}", out var directed))
        {
            return directed;
        }

        // Directed dimensions keep the exact-first reading; the reverse is the fallback for a legacy single-direction
        // entry (DATA-MODEL 4.2). The exact direction wins when both entries exist.
        if (_state.Dyads.TryGetValue($"{b}|{a}", out var reversed))
        {
            return reversed;
        }

        throw RuntimeError($"dyad '{a}|{b}' does not exist.");
    }

    private CoupleRuntime RequireCouple(string a, string b)
    {
        if (!_state.Couples.TryGetValue(CoupleKey(a, b), out var couple))
        {
            throw RuntimeError($"couple '{a}|{b}' does not exist.");
        }

        return couple;
    }

    private static DramaConfigurationException RuntimeError(string message)
        => new("DRAMA-CEL-003", message);
}
