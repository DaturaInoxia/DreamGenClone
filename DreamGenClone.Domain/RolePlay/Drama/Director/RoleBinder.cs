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
/// so a later role may read an earlier one but never a later one. Deterministic: ordinary callers visit agents in ordinal
/// id order; scenario-aware callers may preserve the supplied cast order. Pure; the caller breaks ties on its own stream.
/// </summary>
internal static class RoleBinder
{
    internal static BindingSearchResult Enumerate(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state,
        bool preserveInputOrder = false)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(state);

        var sortedAgents = new List<AgentRuntime>(agents);
        if (!preserveInputOrder)
        {
            sortedAgents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));
        }

        // OPERATOR CORRECTION (2026-11-24): the other men are a POOL OF SCENARIO CHARACTERS, bound BY SLOT INDEX in
        // cast order. `other` is OtherMan 1, `other2` is OtherMan 2, ...; the Nth slot binds the Nth scenario other-man
        // character and nothing else. A one-other-man scenario therefore leaves `other2` unbound (the beat is
        // ineligible), it does not fail the cast and it does not let the first man silently fill the second slot.
        var poolMen = new List<AgentRuntime>(agents.Count);
        foreach (var agent in agents)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                poolMen.Add(agent);
            }
        }

        var blocked = new HashSet<string>(StringComparer.Ordinal);
        var current = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in seed)
        {
            if (DramaRoles.IsOtherMan(pair.Key))
            {
                var seedIndex = DramaRoles.PoolOrder(pair.Key);
                if (seedIndex > poolMen.Count
                    || !string.Equals(poolMen[seedIndex - 1].AgentId, pair.Value, StringComparison.Ordinal))
                {
                    blocked.Add(pair.Key);
                    return new BindingSearchResult([], Blocked(blocked));
                }
            }

            if (current.ContainsValue(pair.Value))
            {
                blocked.Add(pair.Key);
                return new BindingSearchResult([], Blocked(blocked));
            }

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
        Walk(remaining, 0, current, results, blocked, state, sortedAgents, poolMen);

        return new BindingSearchResult(results, Blocked(blocked));
    }

    private static void Walk(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        int index,
        SortedDictionary<string, string> current,
        List<SortedDictionary<string, string>> results,
        HashSet<string> blocked,
        ICelState state,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<AgentRuntime> poolMen)
    {
        if (index == slots.Count)
        {
            results.Add(new SortedDictionary<string, string>(current, StringComparer.Ordinal));
            return;
        }

        var slot = slots[index];
        var any = false;
        var poolIndex = DramaRoles.PoolOrder(slot.Name);
        if (poolIndex != int.MaxValue)
        {
            // The slot is an index into the scenario's own other-man cast, not a role the first available man may fill.
            if (poolIndex > poolMen.Count)
            {
                blocked.Add(slot.Name);
                return;
            }

            var agent = poolMen[poolIndex - 1];
            if (!current.ContainsValue(agent.AgentId))
            {
                current[slot.Name] = agent.AgentId;
                if (Eligible(slot, current, state))
                {
                    any = true;
                    Walk(slots, index + 1, current, results, blocked, state, agents, poolMen);
                }

                current.Remove(slot.Name);
            }

            if (!any)
            {
                blocked.Add(slot.Name);
            }

            return;
        }

        foreach (var agent in agents)
        {
            if (!DramaRoles.SlotMatches(slot.Name, agent.Role))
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
                Walk(slots, index + 1, current, results, blocked, state, agents, poolMen);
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
