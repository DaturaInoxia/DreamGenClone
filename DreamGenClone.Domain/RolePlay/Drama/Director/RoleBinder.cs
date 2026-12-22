using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The complete role bindings one binding search found, plus the roles that could not be filled at all (V-013: every
/// bound role must be filled by the cast).
/// </summary>
public sealed record BindingSearchResult(
    IReadOnlyList<SortedDictionary<string, string>> Bindings,
    IReadOnlyList<string> BlockedRoles);

/// <summary>
/// The shared role-binding search (ARCHITECTURE-V2 section 11 item 3): assigns one distinct cast agent to every role
/// slot, in the slot order the caller supplies, checking each slot's eligibility CEL against the bindings made so far —
/// so a later role may read an earlier one but never a later one. Other-man slots draw from the ordered scenario cast
/// pool; ordinary roles are visited in ordinal id order unless the caller preserves the supplied cast order. Pure; the
/// caller breaks ties on its own stream.
/// </summary>
public static class RoleBinder
{
    public static List<AgentRuntime> CastOrderedAgents(
        IReadOnlyList<CastMember> cast,
        IEnumerable<AgentRuntime> stateAgents)
    {
        ArgumentNullException.ThrowIfNull(cast);
        ArgumentNullException.ThrowIfNull(stateAgents);

        var byId = stateAgents.ToDictionary(
            agent => agent.AgentId,
            StringComparer.Ordinal);
        var ordered = new List<AgentRuntime>(byId.Count);
        foreach (var member in cast)
        {
            if (byId.Remove(member.AgentId, out var agent))
            {
                ordered.Add(agent);
            }
        }

        foreach (var agent in byId.Values.OrderBy(agent => agent.AgentId, StringComparer.Ordinal))
        {
            ordered.Add(agent);
        }

        return ordered;
    }

    public static BindingSearchResult Enumerate(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state,
        bool preserveInputOrder = false)
        => EnumerateCore(slots, seed, agents, state, preserveInputOrder, orderedPoolSlots: true);

    /// <summary>
    /// Enumerates role-ordered distinct other-man tuples, traversing each slot's candidates in scenario-cast order.
    /// Unlike <see cref="Enumerate"/>, it does not canonicalize the tuple by cast index.
    /// </summary>
    internal static BindingSearchResult EnumerateOrdered(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state)
        => EnumerateCore(slots, seed, agents, state, preserveInputOrder: true, orderedPoolSlots: true);

    private static BindingSearchResult EnumerateCore(
        IReadOnlyList<(string Name, string Eligibility)> slots,
        IReadOnlyDictionary<string, string> seed,
        IReadOnlyList<AgentRuntime> agents,
        ICelState state,
        bool preserveInputOrder,
        bool orderedPoolSlots)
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

        // Other-man role names are semantic slots, not fixed cast-member ordinals. Use the ordered scenario cast as
        // the authority for pool identity and slot ordering; do not derive that order from GUIDs.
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
            if (DramaRoles.IsOtherMan(pair.Key)
                && !poolMen.Any(agent => string.Equals(agent.AgentId, pair.Value, StringComparison.Ordinal)))
            {
                blocked.Add(pair.Key);
                return new BindingSearchResult([], Blocked(blocked));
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
        Walk(slots, remaining, 0, -1, current, results, blocked, state, sortedAgents, poolMen, orderedPoolSlots);

        return new BindingSearchResult(results, Blocked(blocked));
    }

    private static void Walk(
        IReadOnlyList<(string Name, string Eligibility)> originalSlots,
        IReadOnlyList<(string Name, string Eligibility)> slots,
        int index,
        int lastPoolIndex,
        SortedDictionary<string, string> current,
        List<SortedDictionary<string, string>> results,
        HashSet<string> blocked,
        ICelState state,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<AgentRuntime> poolMen,
        bool orderedPoolSlots)
    {
        if (index == slots.Count)
        {
            results.Add(new SortedDictionary<string, string>(current, StringComparer.Ordinal));
            return;
        }

        var slot = slots[index];
        var any = false;
        if (DramaRoles.IsOtherMan(slot.Name))
        {
            if (current.TryGetValue(slot.Name, out var seededAgentId))
            {
                var seededPoolIndex = IndexOfAgent(poolMen, seededAgentId);
                if (seededPoolIndex < 0
                    || (!orderedPoolSlots && seededPoolIndex <= lastPoolIndex)
                    || !Eligible(slot, current, state))
                {
                    blocked.Add(slot.Name);
                    return;
                }

                Walk(
                    originalSlots,
                    slots,
                    index + 1,
                    seededPoolIndex,
                    current,
                    results,
                    blocked,
                    state,
                    agents,
                    poolMen,
                    orderedPoolSlots);
                return;
            }

            if (orderedPoolSlots)
            {
                for (var poolIndex = 0; poolIndex < poolMen.Count; poolIndex++)
                {
                    var agent = poolMen[poolIndex];
                    if (current.ContainsValue(agent.AgentId))
                    {
                        continue;
                    }

                    current[slot.Name] = agent.AgentId;
                    if (Eligible(slot, current, state))
                    {
                        any = true;
                        Walk(
                            originalSlots,
                            slots,
                            index + 1,
                            lastPoolIndex,
                            current,
                            results,
                            blocked,
                            state,
                            agents,
                            poolMen,
                            orderedPoolSlots);
                    }

                    current.Remove(slot.Name);
                }

                if (!any)
                {
                    blocked.Add(slot.Name);
                }

                return;
            }

            // Enumerate increasing cast-order combinations, not permutations. The first eligible man can fill `other`
            // even when he is not the first other man in the scenario; `other2` is the next bound slot, not cast member 2.
            var firstAllowed = lastPoolIndex + 1;
            var lastAllowed = poolMen.Count - 1;
            for (var seedIndex = 0; seedIndex < originalSlots.Count; seedIndex++)
            {
                var seedSlot = originalSlots[seedIndex];
                if (!DramaRoles.IsOtherMan(seedSlot.Name)
                    || !current.TryGetValue(seedSlot.Name, out var boundSeedAgentId))
                {
                    continue;
                }

                var currentSlotIndex = originalSlots
                    .Take(originalSlots.Count)
                    .ToList()
                    .FindIndex(candidate => string.Equals(candidate.Name, slot.Name, StringComparison.Ordinal));
                var seededPoolIndex = IndexOfAgent(poolMen, boundSeedAgentId);
                if (seedIndex < currentSlotIndex)
                {
                    firstAllowed = Math.Max(firstAllowed, seededPoolIndex + 1);
                }
                else if (seedIndex > currentSlotIndex)
                {
                    lastAllowed = Math.Min(lastAllowed, seededPoolIndex - 1);
                }
            }

            for (var poolIndex = firstAllowed; poolIndex <= lastAllowed; poolIndex++)
            {
                var agent = poolMen[poolIndex];
                if (current.ContainsValue(agent.AgentId))
                {
                    continue;
                }

                current[slot.Name] = agent.AgentId;
                if (Eligible(slot, current, state))
                {
                    any = true;
                    Walk(
                        originalSlots,
                        slots,
                        index + 1,
                        poolIndex,
                        current,
                        results,
                        blocked,
                        state,
                        agents,
                        poolMen,
                        orderedPoolSlots);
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
                Walk(
                    originalSlots,
                    slots,
                    index + 1,
                    lastPoolIndex,
                    current,
                    results,
                    blocked,
                    state,
                    agents,
                    poolMen,
                    orderedPoolSlots);
            }

            current.Remove(slot.Name);
        }

        if (!any)
        {
            blocked.Add(slot.Name);
        }
    }

    private static int IndexOfAgent(IReadOnlyList<AgentRuntime> agents, string agentId)
    {
        for (var index = 0; index < agents.Count; index++)
        {
            if (string.Equals(agents[index].AgentId, agentId, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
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
