using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The complete role bindings one binding search found, plus the roles that could not be filled at all (V-013: every
/// bound role must be filled by the cast).
/// </summary>
internal sealed record BindingSearchResult(
    IReadOnlyList<SortedDictionary<string, string>> Bindings,
    IReadOnlyList<string> BlockedRoles);

/// <summary>
/// The shared role-binding search (ARCHITECTURE-V2 section 11 item 3): assigns one distinct cast agent to every role
/// slot, in the slot order the caller supplies, checking each slot's eligibility CEL against the bindings made so far —
/// so a later role may read an earlier one but never a later one. Deterministic: agents are visited in ordinal id order,
/// and the results come back in that order. Pure; the caller breaks ties on its own stream.
/// </summary>
internal static class RoleBinder
{
    internal static BindingSearchResult Enumerate(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(state);

        var sortedAgents = new List<AgentRuntime>(agents);
        sortedAgents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var blocked = new HashSet<string>(StringComparer.Ordinal);
        var current = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in seed)
        {
            current[pair.Key] = pair.Value;
        }

        var remaining = new List<(string Name, string Eligibility)>();
        foreach (var slot in slots)
        {
            if (current.ContainsKey(slot.Name))
            {
                if (!Eligible(slot, current, state))
                {
                    blocked.Add(slot.Name);
                    return new BindingSearchResult([], Blocked(blocked));
                }

                continue;
            }

            remaining.Add(slot);
        }

        var results = new List<SortedDictionary<string, string>>();
        Walk(remaining, 0, current, results, blocked, state, sortedAgents);

        return new BindingSearchResult(results, Blocked(blocked));
    }

    private static void Walk(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        int index,
        SortedDictionary<string, string> current,
        List<SortedDictionary<string, string>> results,
        HashSet<string> blocked,
        ICelState state,
        IReadOnlyList<AgentRuntime> agents)
    {
        if (index == slots.Count)
        {
            results.Add(new SortedDictionary<string, string>(current, StringComparer.Ordinal));
            return;
        }

        var slot = slots[index];
        var any = false;
        foreach (var agent in agents)
        {
            if (!string.Equals(agent.Role, slot.Name, StringComparison.Ordinal))
            {
                continue;
            }

            if (current.ContainsValue(agent.AgentId))
            {
                continue;
            }

            current[slot.Name] = agent.AgentId;
            if (Eligible(slot, current, state))
            {
                any = true;
                Walk(slots, index + 1, current, results, blocked, state, agents);
            }

            current.Remove(slot.Name);
        }

        if (!any)
        {
            blocked.Add(slot.Name);
        }
    }

    private static bool Eligible(
        (string Name, string Eligibility) slot,
        SortedDictionary<string, string> current,
        ICelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in current)
        {
            bindings[pair.Key] = pair.Value;
        }

        var value = CelEvaluator.Evaluate(CelParser.Parse(slot.Eligibility), state, bindings);
        if (value is bool eligible)
        {
            return eligible;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"role '{slot.Name}' field 'eligibility': expected Bool, got {value.GetType().Name}.");
    }

    private static IReadOnlyList<string> Blocked(HashSet<string> blocked)
    {
        var names = new List<string>(blocked);
        names.Sort(StringComparer.Ordinal);
        return names;
    }
}
