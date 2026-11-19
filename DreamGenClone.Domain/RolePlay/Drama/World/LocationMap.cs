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
    /// The scenario's most private declared place (added 2026-11-19): the destination a storylet that declares
    /// <c>relocation: "private"</c> stages.
    /// <para>
    /// The order is: <b>highest authored privacy</b>, then <b>shortest route from <paramref name="fromLocationId"/></b>
    /// through the declared adjacency graph, then ordinal id. Privacy is the signal the engine already converts into heat
    /// (ARCHITECTURE-V2 section 11 item 9 / A-41), so "somewhere private" is read from the same authored number instead of
    /// a second flag that could disagree with it; the distance breaks a privacy tie in favour of the place the pair can
    /// actually walk to (the alternative is an arbitrary id), and the ordinal id makes the pick deterministic.
    /// </para>
    /// <para>
    /// The rule is scenario-relative by construction: the escalation ladder is <c>Global</c> content and cannot name a
    /// place id, because a scenario that has no guest room would then fail with <c>DRAMA-CFG-002</c>.
    /// </para>
    /// </summary>
    /// <param name="fromLocationId">
    /// Where the beat starts, used only to break a privacy tie; null or an undeclared id simply skips that tie-break.
    /// </param>
    public LocationDefinition MostPrivate(string? fromLocationId, string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);

        // Ordinal iteration: on a full tie the first place seen wins, which is the ordinal-first id.
        LocationDefinition? best = null;
        var bestDistance = int.MaxValue;
        foreach (var location in _byId.Values)
        {
            var distance = Distance(fromLocationId, location.Id);
            if (best is null
                || location.Privacy > best.Privacy
                || (location.Privacy == best.Privacy && distance < bestDistance))
            {
                best = location;
                bestDistance = distance;
            }
        }

        if (best is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scenario's setup declares no locations, so {context} cannot resolve a private place for its beat.");
        }

        return best;
    }

    /// <summary>How many declared steps separate two places; <see cref="int.MaxValue"/> when either is unusable.</summary>
    private int Distance(string? fromLocationId, string toLocationId)
    {
        if (string.IsNullOrWhiteSpace(fromLocationId) || !_byId.ContainsKey(fromLocationId))
        {
            return int.MaxValue;
        }

        if (string.Equals(fromLocationId, toLocationId, StringComparison.Ordinal))
        {
            return 0;
        }

        var path = Path(fromLocationId, toLocationId, "relocation");
        return path.Count == 0 ? int.MaxValue : path.Count - 1;
    }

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
    /// location when the storylet names one, else the initiator's place, else the first bound agent's place. A place
    /// derived from an agent but NOT declared by the scenario resolves to <c>null</c> (see
    /// <see cref="DeclaredPlace(string?, LocationMap)"/>), which makes the candidate ineligible instead of staging it at
    /// an address the world model does not know.
    /// </summary>
    public static string? TryResolve(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        LocationMap locations,
        string storyletId,
        bool allowRelocation = true)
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

        // The scenario-relative declaration (added 2026-11-19): a relocation policy resolves to the scenario's most
        // private place, reached from where the beat starts. It comes before the gather rule because a relocation IS the
        // beat's destination: the gather would otherwise resolve to the place the pair are leaving.
        //
        // <paramref name="allowRelocation"/> is false when the step has already drawn a REFUSED crossing: the walk is the
        // consequence of the escalation, so a refused first kiss keeps the couple where they are (iteration 6). The beat
        // then resolves by the ordinary rules - the gather target's place, else the initiator's.
        if (allowRelocation
            && string.Equals(storylet.Relocation, StoryletRelocations.Private, StringComparison.Ordinal))
        {
            return locations
                .MostPrivate(
                    Origin(storylet, bindings, agents),
                    $"Kind='Storylet', EntryId='{storyletId}' field 'relocation'")
                .Id;
        }

        // A beat that declares movements gathers where they gather: when every declared move_to targets the same bound
        // role (world.gather brings the other man and the husband to the wife), the scene is that role's place. Without
        // this the world's own gather beat would be ineligible at the room everyone is meant to meet in.
        var gatherTarget = DeclaredMovements.GatherTarget(DeclaredMovements.Of(storylet));
        if (gatherTarget is not null && bindings.TryGetValue(gatherTarget, out var hosting))
        {
            return DeclaredPlace(LocationOf(agents, hosting), locations);
        }

        var initiatorRole = storylet.Initiator?.Role;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var initiator))
        {
            return DeclaredPlace(LocationOf(agents, initiator), locations);
        }

        foreach (var pair in bindings)
        {
            var location = LocationOf(agents, pair.Value);
            if (location is not null)
            {
                return DeclaredPlace(location, locations);
            }
        }

        return null;
    }

    /// <summary>
    /// Where a beat starts for the purpose of a destination tie-break: the initiator's place, else the first bound
    /// role's place, else null (an off-stage cast has no origin and the tie-break is simply skipped).
    /// </summary>
    private static string? Origin(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents)
    {
        var initiatorRole = storylet.Initiator?.Role;
        if (initiatorRole is not null
            && bindings.TryGetValue(initiatorRole, out var initiator)
            && LocationOf(agents, initiator) is { } initiatorPlace)
        {
            return initiatorPlace;
        }

        foreach (var pair in bindings)
        {
            if (LocationOf(agents, pair.Value) is { } place)
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>
    /// A resolved place is only usable when the scenario DECLARES it. An agent whose recorded location is off the map
    /// (a stale or corrupt snapshot, an address a scenario edit retired) cannot host a beat: the candidate is ineligible
    /// with <c>presence:scene</c> instead of being rendered in a room the prompt builders and the committer would reject.
    /// </summary>
    private static string? DeclaredPlace(string? locationId, LocationMap locations)
    {
        if (locationId is null)
        {
            return null;
        }

        return locations.Exists(locationId) ? locationId : null;
    }

    /// <summary>
    /// Every movement the beat declares against its recorded scene: the storylet's own literal <c>move</c>/<c>move_to</c>
    /// effects plus, for a storylet that declares a relocation, one movement of each of its roles to the recorded place
    /// (added 2026-11-19).
    /// <para>
    /// The relocation is expressed as the SAME <see cref="DeclaredMovementKind.ToLocation"/> movement the world model
    /// already understands, so <see cref="ArrivedRoles"/>, <see cref="MissingRoles"/>, the plan's
    /// <c>ArrivedAgentIds</c> and the contract's arrival staging all see it through one code path: a role already at the
    /// place is not "arrived", a role the beat takes there is, and the beat is never a silent teleport.
    /// </para>
    /// </summary>
    public static IReadOnlyList<DeclaredMovement> Movements(Storylet storylet, string? sceneLocationId)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var movements = new List<DeclaredMovement>(DeclaredMovements.Of(storylet));
        if (!string.Equals(storylet.Relocation, StoryletRelocations.Private, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(sceneLocationId))
        {
            return movements;
        }

        foreach (var role in storylet.Roles)
        {
            var already = false;
            foreach (var movement in movements)
            {
                if (string.Equals(movement.Role, role.Name, StringComparison.Ordinal)
                    && movement.Kind == DeclaredMovementKind.ToLocation
                    && string.Equals(movement.Target, sceneLocationId, StringComparison.Ordinal))
                {
                    already = true;
                    break;
                }
            }

            if (!already)
            {
                movements.Add(new DeclaredMovement(role.Name, DeclaredMovementKind.ToLocation, sceneLocationId));
            }
        }

        return movements;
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
