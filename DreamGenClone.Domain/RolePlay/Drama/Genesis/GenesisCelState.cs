using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// A pure <see cref="ICelState"/> over a genesis draft. It is built incrementally by
/// <see cref="GenesisDraftBuilder"/> so the need/affect seed rules, contradiction rules, and compatibility rules can
/// all read the values sampled so far. Missing sampled values throw <c>GEN-007</c>; values that have a defined start
/// state at genesis (reason progress 0, no belief, no recent tag) return that start state.
/// </summary>
public sealed class GenesisCelState : ICelState
{
    private readonly SortedDictionary<string, string> _presence = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, LocationDefinition> _locations = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, ReasonSeed> _reasons = new(StringComparer.Ordinal);
    private readonly List<Fact> _facts = new();

    public GenesisCelState(ScenarioSetup setup, SessionSettings session)
    {
        Setup = setup;
        Session = session;

        foreach (var presence in setup.StartPresence)
        {
            _presence[presence.AgentId] = presence.LocationId;
        }

        foreach (var location in setup.Locations)
        {
            _locations[location.Id] = location;
        }
    }

    public ScenarioSetup Setup { get; }

    public SessionSettings Session { get; }

    public SortedDictionary<string, AgentSeed> Agents { get; } = new(StringComparer.Ordinal);

    public SortedDictionary<string, DyadSeed> Dyads { get; } = new(StringComparer.Ordinal);

    public SortedDictionary<string, CoupleSeed> Couples { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<Fact> Facts => _facts;

    public IReadOnlyList<Fact> AllFacts() => _facts;

    public int ClockMinute => 0;

    /// <summary>Genesis runs before any step is committed; beats-since reads are not meaningful here and answer zero.</summary>
    public int StepIndex => 0;

    public void AddFact(Fact fact) => _facts.Add(fact);

    public void SetFacts(IReadOnlyList<Fact> facts)
    {
        _facts.Clear();
        _facts.AddRange(facts);
    }

    public void SetReasons(IReadOnlyList<ReasonSeed> reasons)
    {
        _reasons.Clear();
        foreach (var reason in reasons)
        {
            _reasons[reason.AgentId + "|" + reason.ReasonId] = reason;
        }
    }

    public decimal AgentDimension(string agentId, string dimension)
    {
        if (Agents.TryGetValue(agentId, out var agent))
        {
            if (agent.Dimensions.TryGetValue(dimension, out var value))
            {
                return value;
            }

            throw new DramaConfigurationException(
                "GEN-007",
                $"Agent '{agentId}' has no seeded value for '{dimension}'.");
        }

        throw new DramaConfigurationException("GEN-007", $"Unknown agent '{agentId}' in a genesis CEL expression.");
    }

    public decimal DyadDimension(string a, string b, string dimension)
    {
        var key = GenesisDimensions.IsSymmetricDyadDimension(dimension)
            ? GenesisCollections.OrderedKey(a, b)
            : GenesisCollections.DirectedKey(a, b);

        if (Dyads.TryGetValue(key, out var dyad) && dyad.Vector.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "GEN-007",
            $"Dyad '{a}' -> '{b}' has no seeded value for '{dimension}'.");
    }

    /// <summary>MULTIPLE OTHER MEN: the non-throwing dyad read for the selector's binding preference.</summary>
    public bool TryDyadDimension(string a, string b, string dimension, out decimal value)
    {
        var key = GenesisDimensions.IsSymmetricDyadDimension(dimension)
            ? GenesisCollections.OrderedKey(a, b)
            : GenesisCollections.DirectedKey(a, b);

        if (Dyads.TryGetValue(key, out var dyad) && dyad.Vector.TryGetValue(dimension, out value))
        {
            return true;
        }

        value = 0m;
        return false;
    }

    public object CoupleItem(string a, string b, string item, string? partner)
    {
        if (!Couples.TryGetValue(GenesisCollections.OrderedKey(a, b), out var couple))
        {
            throw new DramaConfigurationException("GEN-007", $"Unknown couple '{a}' + '{b}' in a genesis CEL expression.");
        }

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
                    throw new DramaConfigurationException("GEN-007", "couple(...).satisfaction requires a partner argument.");
                }

                if (couple.Satisfaction.TryGetValue(partner, out var satisfaction))
                {
                    return satisfaction;
                }

                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{a}' + '{b}' has no satisfaction value for '{partner}'.");
            default:
                throw new DramaConfigurationException("GEN-007", $"Unknown couple item '{item}'.");
        }
    }

    public object ReasonValue(string agentId, string reasonId, string member)
    {
        var key = agentId + "|" + reasonId;
        if (_reasons.TryGetValue(key, out var reason))
        {
            if (member == "active")
            {
                return reason.Active;
            }

            if (member == "progress")
            {
                return reason.Progress;
            }

            throw new DramaConfigurationException("GEN-007", $"Unknown reason member '{member}'.");
        }

        // DATA-MODEL 4.3: a reason track starts at progress 0 and inactive at genesis when no seed entry raises it.
        if (member == "active")
        {
            return false;
        }

        if (member == "progress")
        {
            return 0m;
        }

        throw new DramaConfigurationException("GEN-007", $"Unknown reason member '{member}'.");
    }

    public object BeliefValue(string holderId, string propositionKey, string member)
    {
        // DATA-MODEL 6.1: genesis starts with no beliefs; a belief query therefore reads the initial false / 0 state.
        return member switch
        {
            "value" => false,
            "level" => 0m,
            "confidence" => 0m,
            _ => throw new DramaConfigurationException("GEN-007", $"Unknown belief member '{member}'."),
        };
    }

    public decimal LocationPrivacy(string agentId)
    {
        if (!_presence.TryGetValue(agentId, out var locationId))
        {
            throw new DramaConfigurationException("GEN-007", $"Agent '{agentId}' has no start presence, so location(...) cannot be read.");
        }

        if (_locations.TryGetValue(locationId, out var location))
        {
            return location.Privacy;
        }

        throw new DramaConfigurationException("GEN-007", $"Start location '{locationId}' is not declared by the scenario setup.");
    }

    public bool LocationWater(string agentId)
    {
        if (!_presence.TryGetValue(agentId, out var locationId))
        {
            throw new DramaConfigurationException("GEN-007", $"Agent '{agentId}' has no start presence, so location(...) cannot be read.");
        }

        return WaterLocations.IsWater(locationId);
    }

    public decimal SessionNumber(string name)
    {
        return name switch
        {
            "crossingPropensityScale" => Session.CrossingPropensityScale,
            "tendencyInfluence" => Session.TendencyInfluence,
            _ => throw new DramaConfigurationException("GEN-007", $"Unknown session number '{name}'."),
        };
    }

    public decimal RecentTension() => 0m;

    public bool HasRecentTag(string tag) => false;

    public bool ArcMilestoneAchieved(string binding, string milestoneId) => false;

    public IReadOnlyList<Fact> QueryFacts(FactPattern pattern)
    {
        var results = new List<Fact>();
        foreach (var fact in _facts)
        {
            if (!string.Equals(fact.FactTypeId, pattern.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            var matches = true;
            foreach (var arg in pattern.Args)
            {
                if (!fact.Args.TryGetValue(arg.Key, out var value) || !Equals(value, arg.Value))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                results.Add(fact);
            }
        }

        return results;
    }

    public bool IsPresent(string agentId) => _presence.ContainsKey(agentId);

    public bool HasAgent(string agentId) => Agents.ContainsKey(agentId) || _presence.ContainsKey(agentId);

    public string? LocationOf(string agentId)
    {
        if (_presence.TryGetValue(agentId, out var locationId))
        {
            return locationId;
        }

        return null;
    }

    public IReadOnlyList<string> PresentAt(string locationId)
    {
        var results = new List<string>();
        foreach (var pair in _presence)
        {
            if (string.Equals(pair.Value, locationId, StringComparison.Ordinal))
            {
                results.Add(pair.Key);
            }
        }

        return results;
    }

    public string? SpouseOf(string agentId)
    {
        foreach (var couple in Couples.Values)
        {
            if (string.Equals(couple.A, agentId, StringComparison.Ordinal))
            {
                return couple.B;
            }

            if (string.Equals(couple.B, agentId, StringComparison.Ordinal))
            {
                return couple.A;
            }
        }

        return null;
    }

    public bool HasCouple(string a, string b)
        => Couples.Values.Any(couple =>
            (string.Equals(couple.A, a, StringComparison.Ordinal) && string.Equals(couple.B, b, StringComparison.Ordinal))
            || (string.Equals(couple.A, b, StringComparison.Ordinal) && string.Equals(couple.B, a, StringComparison.Ordinal)));
}

/// <summary>
/// DATA-MODEL 5.3: genesis-rule predicates are written against the <c>cast</c> binding
/// (<c>cast.role('wife')</c>) while the CEL evaluator resolves values through the canonical path roots. This helper
/// rewrites each <c>cast.role('&lt;role&gt;')</c> reference to an opaque binding bound to the cast member's agent id,
/// so the existing parser/type-checker/evaluator can evaluate genesis rules unchanged (for example
/// <c>agent(cast.role('husband')).disposition.attentiveness &lt; 30</c>).
/// </summary>
public static class GenesisCelPredicate
{
    private const string CastRolePattern = @"cast\.role\('([^']+)'\)";

    private static readonly Regex CastRoleRegex = new(CastRolePattern, RegexOptions.Compiled);

    /// <summary>Evaluates a predicate with the named bindings already in scope (for example <c>self</c>).</summary>
    public static bool Evaluate(
        string expression,
        string field,
        GenesisCelState state,
        IReadOnlyDictionary<string, object> bindings)
    {
        var value = EvaluateValue(expression, field, state, bindings);
        if (value is bool result)
        {
            return result;
        }

        throw new DramaConfigurationException("GEN-008", $"Genesis rule field '{field}' did not evaluate to a Bool.");
    }

    /// <summary>Evaluates a value expression (for example a numeric amount) with the named bindings already in scope.</summary>
    public static object EvaluateValue(
        string expression,
        string field,
        GenesisCelState state,
        IReadOnlyDictionary<string, object> bindings)
    {
        var parsed = CelParser.Parse(expression);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in bindings.Keys)
        {
            names.Add(name);
        }

        CelTypeChecker.Check(parsed, new CelContext(CelContextKind.GenesisRule, names));
        return CelEvaluator.Evaluate(parsed, state, bindings);
    }

    /// <summary>
    /// Evaluates a contradiction / requirement predicate, rewriting <c>cast.role('&lt;role&gt;')</c> references to
    /// bindings for the scenario's cast.
    /// </summary>
    public static bool EvaluateCastPredicate(string expression, string field, GenesisCelState state)
    {
        var roleToAgent = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in state.Setup.Cast)
        {
            if (!roleToAgent.ContainsKey(member.Role))
            {
                roleToAgent[member.Role] = member.AgentId;
            }
        }

        // MULTIPLE OTHER MEN (2026-11-23): `cast.role('other')` names the other-man POOL. It binds a pool member — the
        // exact `other` role when the cast has one, else the first `other<n>` — so a genesis rule about "the other man"
        // still evaluates on a cast that numbers its suitors.
        string? PoolAgent(string role)
        {
            if (roleToAgent.TryGetValue(role, out var exact))
            {
                return exact;
            }

            if (!DramaRoles.IsOtherMan(role))
            {
                return null;
            }

            foreach (var member in state.Setup.Cast)
            {
                if (DramaRoles.IsOtherMan(member.Role))
                {
                    return member.AgentId;
                }
            }

            return null;
        }

        var index = 0;
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        var rewritten = CastRoleRegex.Replace(expression, match =>
        {
            var role = match.Groups[1].Value;
            if (PoolAgent(role) is not { } agentId)
            {
                throw new DramaConfigurationException(
                    "GEN-008",
                    $"Genesis rule field '{field}' references cast role '{role}', which the scenario does not fill.");
            }

            var binding = "castRole" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            index++;
            bindings[binding] = agentId;
            return binding;
        });

        return Evaluate(rewritten, field, state, bindings);
    }
}
