using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// The scenario's declared places, as the world model reads them (ARCHITECTURE-V2 section 16, 16.1 rules 2-4): which
/// ids exist, what is adjacent to what, and whether a move between two places is possible at all.
/// <para>
/// It is built once from the pinned <see cref="ScenarioSetup.Locations"/> and passed to the director, the committer and
/// the step's scene resolution, so existence and adjacency are one answer for the whole step instead of three
/// (DATA-MODEL 3.2 <c>locations.adjacent</c>; W-8). Pure: no I/O, no clock, no randomness.
/// </para>
/// <para>
/// <see cref="Path"/> is a breadth-first search over the declared adjacency graph, visiting neighbours in the authored
/// order, so the returned route (and therefore any journaled path) is deterministic for a given setup.
/// </para>
/// </summary>
public sealed class LocationMap
{
    private readonly SortedDictionary<string, LocationDefinition> _byId;

    private LocationMap(SortedDictionary<string, LocationDefinition> byId)
    {
        _byId = byId;
    }

    /// <summary>Builds the map from a scenario's declared locations. Duplicate ids are a configuration failure.</summary>
    public static LocationMap From(IReadOnlyList<LocationDefinition> locations)
    {
        ArgumentNullException.ThrowIfNull(locations);

        var byId = new SortedDictionary<string, LocationDefinition>(StringComparer.Ordinal);
        foreach (var location in locations)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(location.Id);

            if (!byId.TryAdd(location.Id, location))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ScenarioSetup' field 'locations': the location id '{location.Id}' is declared more than once.");
            }
        }

        return new LocationMap(byId);
    }

    /// <summary>Every declared place, in ordinal id order.</summary>
    public IReadOnlyCollection<LocationDefinition> Locations => _byId.Values;

    /// <summary>True when the scenario declares the place.</summary>
    public bool Exists(string? locationId)
        => !string.IsNullOrWhiteSpace(locationId) && _byId.ContainsKey(locationId);

    /// <summary>
    /// Resolves a place written as prose ("the garden", "Garden", "garden") to the declared id. An unknown place is
    /// <c>DRAMA-PRES-002</c>; a place that matches more than one declared location is <c>DRAMA-PRES-005</c>. It never
    /// throws for an unknown place: the caller decides whether that is a rejection or a configuration failure.
    /// </summary>
    public LocationResolution Resolve(string? written)
        => LocationVocabulary.Resolve(written, _byId.Values);

    /// <summary>
    /// The declared place, or a <c>DRAMA-CFG-002</c> diagnostic naming the id and the context that asked for it. There is
    /// no fallback: an id the scenario does not define is a configuration failure (ARCHITECTURE-V2 section 16.1 rule 2).
    /// </summary>
    public LocationDefinition Require(string locationId, string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(locationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);

        if (_byId.TryGetValue(locationId, out var location))
        {
            return location;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The location '{locationId}' named by {context} is not declared by the scenario's setup "
            + $"(declared: {string.Join(", ", _byId.Keys)}).");
    }

    /// <summary>The declared neighbours of a place, in authored order; an unknown id is a configuration failure.</summary>
    public IReadOnlyList<string> Adjacent(string locationId, string context)
        => Require(locationId, context).Adjacent;

    /// <summary>
    /// The route from <paramref name="from"/> to <paramref name="to"/> through declared adjacencies, both ends included,
    /// or an empty list when no route exists. The place itself is a one-step route; either id not being declared is a
    /// configuration failure naming it.
    /// </summary>
    public IReadOnlyList<string> Path(string from, string to, string context)
    {
        Require(from, context);
        Require(to, context);

        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return [from];
        }

        // Deterministic BFS: neighbours are visited in the authored order of each place, and the first route found to a
        // place is the shortest one by construction.
        var previous = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var visited = new SortedSet<string>(StringComparer.Ordinal) { from };
        var queue = new Queue<string>();
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var neighbour in _byId[current].Adjacent)
            {
                if (!_byId.ContainsKey(neighbour))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"The location '{current}' declares adjacent place '{neighbour}', which the scenario's setup "
                        + "does not define.");
                }

                if (!visited.Add(neighbour))
                {
                    continue;
                }

                previous[neighbour] = current;
                if (string.Equals(neighbour, to, StringComparison.Ordinal))
                {
                    return Route(from, to, previous);
                }

                queue.Enqueue(neighbour);
            }
        }

        return [];
    }

    private static IReadOnlyList<string> Route(
        string from,
        string to,
        SortedDictionary<string, string> previous)
    {
        var reversed = new List<string> { to };
        var cursor = to;
        while (!string.Equals(cursor, from, StringComparison.Ordinal))
        {
            cursor = previous[cursor];
            reversed.Add(cursor);
        }

        reversed.Reverse();
        return reversed;
    }
}

/// <summary>
/// The one place a beat can happen (ARCHITECTURE-V2 section 16.1 rules 2-3): the storylet's declared <c>location</c> when
/// it names one, otherwise the initiator's current place, and for a <c>World</c> beat the first bound agent's place.
/// <para>
/// Resolution happens ONCE per step, inside selection, so the plan, the prompts, the verifier and the journal cannot
/// disagree about where the beat is. A declared location the scenario does not define throws <c>DRAMA-CFG-002</c> naming
/// the storylet and the id; there is no fallback to the initiator's place.
/// </para>
/// </summary>
public static class ScenePlacement
{
    /// <summary>
    /// The beat's place, or <c>null</c> when it has none (the initiator is off stage and the storylet declares nothing).
    /// A declared location that does not exist always throws, even when the bindings are empty: configuration is checked
    /// before availability.
    /// </summary>
    public static string? TryResolve(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        LocationMap locations,
        string storyletId)
    {
        ArgumentNullException.ThrowIfNull(state);
        return TryResolve(storylet, bindings, state.Agents.Values, locations, storyletId);
    }

    /// <summary>
    /// The same resolution over a cast list (selection holds the agents, the committer holds the state): the declared
    /// location when the storylet names one, else the initiator's place, else the first bound agent's place.
    /// </summary>
    public static string? TryResolve(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        LocationMap locations,
        string storyletId)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        if (storylet.Location is not null)
        {
            locations.Require(
                storylet.Location,
                $"Kind='Storylet', EntryId='{storyletId}' field 'location'");

            return storylet.Location;
        }

        // A beat that declares movements gathers where they gather: when every declared move_to targets the same bound
        // role (world.gather brings the other man and the husband to the wife), the scene is that role's place. Without
        // this the world's own gather beat would be ineligible at the room everyone is meant to meet in.
        var gatherTarget = DeclaredMovements.GatherTarget(DeclaredMovements.Of(storylet));
        if (gatherTarget is not null && bindings.TryGetValue(gatherTarget, out var hosting))
        {
            return LocationOf(agents, hosting);
        }

        var initiatorRole = storylet.Initiator?.Role;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var initiator))
        {
            return LocationOf(agents, initiator);
        }

        foreach (var pair in bindings)
        {
            var location = LocationOf(agents, pair.Value);
            if (location is not null)
            {
                return location;
            }
        }

        return null;
    }

    /// <summary>
    /// The bound roles that are NOT at the beat's recorded place and are NOT brought there by the beat's own declared
    /// movement, in role order. Empty means every bound role is co-present for the beat (some already there, some
    /// arriving through a declared <c>move</c>/<c>move_to</c>). An agent with no location (off stage) is never co-present.
    /// </summary>
    public static IReadOnlyList<string> MissingRoles(
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        string sceneLocationId,
        IReadOnlyList<DeclaredMovement> movements)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(movements);
        return MissingRoles(bindings, state.Agents.Values, sceneLocationId, movements);
    }

    /// <summary>The same co-presence check over a cast list (selection's view of the world).</summary>
    public static IReadOnlyList<string> MissingRoles(
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        string sceneLocationId,
        IReadOnlyList<DeclaredMovement> movements)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(movements);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var arrived = ArrivedRoles(movements, bindings, agents, sceneLocationId);
        var missing = new List<string>();
        foreach (var pair in bindings)
        {
            var location = LocationOf(agents, pair.Value);
            if (string.Equals(location, sceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            if (arrived.Contains(pair.Key, StringComparer.Ordinal))
            {
                continue;
            }

            missing.Add(pair.Key);
        }

        return missing;
    }

    /// <summary>
    /// The bound roles the beat itself brings into the scene through a declared movement, in role order. The recorded
    /// scene's cast includes them: a beat that says "he comes to her" stages him there, and the movement commits with the
    /// beat (ARCHITECTURE-V2 section 16.1 rule 3, amended 2026-11-10).
    /// </summary>
    public static IReadOnlyList<string> ArrivedRoles(
        IReadOnlyList<DeclaredMovement> movements,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        string sceneLocationId)
        => DeclaredMovements.BroughtInto(
            movements,
            bindings,
            agentId => LocationOf(agents, agentId),
            sceneLocationId);

    /// <summary>The agent ids the beat brings into the scene through a declared movement, in role order.</summary>
    public static IReadOnlyList<string> ArrivedAgentIds(
        IReadOnlyList<string> arrivedRoles,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(arrivedRoles);
        ArgumentNullException.ThrowIfNull(bindings);

        var result = new List<string>(arrivedRoles.Count);
        foreach (var role in arrivedRoles)
        {
            if (bindings.TryGetValue(role, out var agentId))
            {
                result.Add(agentId);
            }
        }

        return result;
    }

    /// <summary>The agent's current place, or <c>null</c> when the agent is off stage or not in the cast.</summary>
    public static string? LocationOf(IReadOnlyCollection<AgentRuntime> agents, string agentId)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                return agent.LocationId;
            }
        }

        return null;
    }

    /// <summary>The agent's current place, or <c>null</c> when the agent is off stage or not in the cast.</summary>
    public static string? LocationOf(DramaState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.Agents.TryGetValue(agentId, out var agent))
        {
            return null;
        }

        return agent.LocationId;
    }
}
