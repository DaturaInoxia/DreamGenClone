using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

/// <summary>In-memory <see cref="ICelState"/> for table-driven evaluator/effects tests.</summary>
public sealed class FakeCelState : ICelState
{
    private readonly Dictionary<string, decimal> _agent = new(StringComparer.Ordinal);
    private readonly Dictionary<string, decimal> _dyad = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object> _couple = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object> _reason = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object> _belief = new(StringComparer.Ordinal);
    private readonly Dictionary<string, decimal> _location = new(StringComparer.Ordinal);
    private readonly Dictionary<string, decimal> _session = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _presence = new(StringComparer.Ordinal);
    private readonly HashSet<string> _knownAgents = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _spouse = new(StringComparer.Ordinal);
    private readonly HashSet<string> _recentTags = new(StringComparer.Ordinal);
    private readonly HashSet<string> _achieved = new(StringComparer.Ordinal);
    private readonly List<Fact> _facts = new();

    public int ClockMinute { get; set; }

    public int StepIndex { get; set; }

    public decimal RecentTensionValue { get; set; }

    public void SetAgentDimension(string agentId, string dimension, decimal value)
        => _agent[$"{agentId}|{dimension}"] = value;

    public void SetDyadDimension(string a, string b, string dimension, decimal value)
        => _dyad[$"{a}|{b}|{dimension}"] = value;

    public void SetCoupleItem(string a, string b, string item, string? partner, object value)
        => _couple[$"{a}|{b}|{item}|{partner}"] = value;

    public void SetReason(string agentId, string reasonId, string member, object value)
        => _reason[$"{agentId}|{reasonId}|{member}"] = value;

    public void SetBelief(string holderId, string propositionKey, string member, object value)
        => _belief[$"{holderId}|{propositionKey}|{member}"] = value;

    public void SetLocationPrivacy(string agentId, decimal value)
        => _location[agentId] = value;

    public void SetSession(string name, decimal value)
        => _session[name] = value;

    public void AddRecentTag(string tag) => _recentTags.Add(tag);

    public void AddAchieved(string binding, string milestoneId) => _achieved.Add($"{binding}|{milestoneId}");

    public void SetPresence(string agentId, string locationId) => _presence[agentId] = locationId;

    /// <summary>An agent the state knows but that is not on stage (no location).</summary>
    public void AddAgent(string agentId) => _knownAgents.Add(agentId);

    public void RemovePresence(string agentId) => _presence.Remove(agentId);

    public void SetSpouse(string a, string b)
    {
        _spouse[a] = b;
        _spouse[b] = a;
    }

    public void AddFact(string factTypeId, SortedDictionary<string, object> args, int clockMinute)
        => _facts.Add(new Fact($"f{_facts.Count + 1}", factTypeId, args, "Engine", "Public", true, clockMinute, 0, false, null, null));

    /// <summary>Adds a fact committed at a specific step, for the beats-since / refractory tests.</summary>
    public void AddFactAtStep(string factTypeId, SortedDictionary<string, object> args, int clockMinute, int stepIndex)
        => _facts.Add(new Fact($"f{_facts.Count + 1}", factTypeId, args, "Engine", "Public", true, clockMinute, stepIndex, false, null, null));

    public decimal AgentDimension(string agentId, string dimension)
        => _agent[$"{agentId}|{dimension}"];

    public decimal DyadDimension(string a, string b, string dimension)
        => _dyad[$"{a}|{b}|{dimension}"];

    /// <summary>MULTIPLE OTHER MEN: the non-throwing dyad read for the selector's binding preference.</summary>
    public bool TryDyadDimension(string a, string b, string dimension, out decimal value)
    {
        if (_dyad.TryGetValue($"{a}|{b}|{dimension}", out value))
        {
            return true;
        }

        if (_dyad.TryGetValue($"{b}|{a}|{dimension}", out value))
        {
            return true;
        }

        value = 0m;
        return false;
    }

    public object CoupleItem(string a, string b, string item, string? partner)
        => _couple[$"{a}|{b}|{item}|{partner}"];

    public object ReasonValue(string agentId, string reasonId, string member)
        => _reason[$"{agentId}|{reasonId}|{member}"];

    public object BeliefValue(string holderId, string propositionKey, string member)
        => _belief[$"{holderId}|{propositionKey}|{member}"];

    public decimal LocationPrivacy(string agentId)
        => _location[agentId];

    public bool LocationWater(string agentId)
        => _presence.TryGetValue(agentId, out var location) && WaterLocations.IsWater(location);

    public decimal SessionNumber(string name)
        => _session[name];

    public decimal RecentTension() => RecentTensionValue;

    public bool HasRecentTag(string tag) => _recentTags.Contains(tag);

    public bool ArcMilestoneAchieved(string binding, string milestoneId) => _achieved.Contains($"{binding}|{milestoneId}");

    public IReadOnlyList<Fact> QueryFacts(FactPattern pattern)
    {
        var result = new List<Fact>();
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
                result.Add(fact);
            }
        }

        return result;
    }

    public bool IsPresent(string agentId) => _presence.ContainsKey(agentId);

    public IReadOnlyList<Fact> AllFacts() => _facts;

    public bool HasAgent(string agentId)
        => _knownAgents.Contains(agentId) || _presence.ContainsKey(agentId) || _spouse.ContainsKey(agentId);

    public string? LocationOf(string agentId) => _presence.TryGetValue(agentId, out var location) ? location : null;

    public IReadOnlyList<string> PresentAt(string locationId)
    {
        var result = new List<string>();
        foreach (var pair in _presence)
        {
            if (string.Equals(pair.Value, locationId, StringComparison.Ordinal))
            {
                result.Add(pair.Key);
            }
        }

        return result;
    }

    public string? SpouseOf(string agentId) => _spouse.TryGetValue(agentId, out var spouse) ? spouse : null;

    public bool HasCouple(string a, string b)
        => string.Equals(SpouseOf(a), b, StringComparison.Ordinal)
            || string.Equals(SpouseOf(b), a, StringComparison.Ordinal);
}
