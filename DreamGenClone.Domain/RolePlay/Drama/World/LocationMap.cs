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
    /// The privacy at and above which a place is "already private enough" for a <c>relocation: private-if-needed</c>
    /// beat (S4b, 2026-11-20). It is the engine's own three-band partition's HIGH edge (<c>&gt;= 67</c> is private), the
    /// same edge <c>FrameBands</c> uses for the concealment/sound bands and the one the S2 brief reads for "no privacy to
    /// clean up after" — not a new number. The Party's guest room (75), garden (90), hot tub (85), den (80) and bunkies
    /// (85) are private enough; the living room (20), kitchen (15), game room (25) and hallway (10) are not.
    /// </summary>
    public const decimal PrivateEnoughPrivacy = 67m;

    /// <summary>
    /// True when the declared place is at or above <see cref="PrivateEnoughPrivacy"/>; an absent or undeclared place is
    /// never private enough (the caller then falls back to the policy's destination as before).
    /// </summary>
    public bool IsPrivateEnough(string? locationId)
        => locationId is not null
            && _byId.TryGetValue(locationId, out var place)
            && place.Privacy >= PrivateEnoughPrivacy;

    /// <summary>
    /// The suitability of a declared place for the affair (2026-11-21), or null when the id is absent or undeclared.
    /// Public so the selector, the committer and the tests all read the same score the relocation ranks by.
    /// </summary>
    public PlaceSuitability? TryScore(string? locationId, AffairContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (locationId is null || !_byId.TryGetValue(locationId, out var place))
        {
            return null;
        }

        return AffairPlacement.Score(place, context, this);
    }

    /// <summary>The declared walking distance between two places; <see cref="int.MaxValue"/> when either is unusable.</summary>
    public int DistanceFrom(string? fromLocationId, string toLocationId) => Distance(fromLocationId, toLocationId);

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
        string storyletId,
        AffairContext? affair = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return TryResolve(storylet, bindings, state.Agents.Values, locations, storyletId, affair: affair);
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
        bool allowRelocation = true,
        AffairContext? affair = null,
        /// <summary>
        /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the place the storylet's declared arena names at the current
        /// minute, or null when that arena is not live. It is the CALLER's read of the timetable (the selector holds the
        /// live set), so this method stays a pure resolver: a declared arena resolves to this place and nowhere else —
        /// a closed arena never falls back to the initiator's room, which would stage the beat in the wrong place.
        /// </summary>
        string? arenaLocationId = null,
        string? believedPlace = null,
        string? anticipatedPlace = null,
        Func<LocationDefinition, bool>? hasViableCover = null)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        // The scenario-relative ARENA declaration comes first: it is an authored destination exactly like a declared
        // location, but expressed against the timetable instead of against a place id. Null (the arena is not live) is
        // returned as "nowhere": the selector reports it ineligible rather than resolving some other room.
        if (storylet.Arena is not null)
        {
            return arenaLocationId;
        }

        // D-378: the watcher-return destination is the place she last saw him, which is the only place he can return to
        // without inventing an alibi. No sighting means no destination and no fallback to the hiding place.
        if (string.Equals(storylet.Relocation, StoryletRelocations.BelievedPlace, StringComparison.Ordinal))
        {
            return !string.IsNullOrWhiteSpace(believedPlace) && locations.Exists(believedPlace)
                ? believedPlace
                : null;
        }

        // D-570: the camera goes to the place the husband expects the encounter (evidence plan, else a guess). The
        // computed target is the whole placement; a refused relocation cannot fall back to the initiator's room, because
        // that would silently turn the anticipation into "wherever he already stands".
        if (string.Equals(storylet.Relocation, StoryletRelocations.AnticipatedPlace, StringComparison.Ordinal))
        {
            return allowRelocation && !string.IsNullOrWhiteSpace(anticipatedPlace) && locations.Exists(anticipatedPlace)
                ? anticipatedPlace
                : null;
        }

        if (storylet.Location is not null)
        {
            locations.Require(
                storylet.Location,
                $"Kind='Storylet', EntryId='{storyletId}' field 'location'");

            return storylet.Location;
        }

        // The scenario-relative declaration (added 2026-11-19; conditional form added 2026-11-20). It comes before the
        // gather rule because a relocation IS the beat's destination: the gather would otherwise resolve to the place the
        // pair are leaving.
        //
        // 'private-if-needed' first asks whether the place the beat starts in is already private enough
        // (LocationMap.PrivateEnoughPrivacy). If it is, the policy does NOT fire: the beat stays where it is and falls
        // through to the ordinary resolution below, which is the initiator's place (or a declared gather target); the
        // selector then gathers the other bound roles there through ScenePlacement.Movements, so co-presence is preserved
        // without a walk. 'private' is unconditional and always resolves to the most private place.
        //
        // <paramref name="allowRelocation"/> is false when the step has already drawn a REFUSED crossing: the walk is the
        // consequence of the escalation, so a refused first kiss keeps the couple where they are (iteration 6). The beat
        // then resolves by the ordinary rules - the gather target's place, else the initiator's.
        if (allowRelocation && string.Equals(storylet.Relocation, StoryletRelocations.Covered, StringComparison.Ordinal))
        {
            // D-588b / D-601: a COVERED area, not a private one. The beat hides the pair behind a viable cover zone
            // (passing discover-risk and audience occlusion when the caller supplies the room-graph check). Stay in the
            // current room if it has viable cover; otherwise relocate to another room with viable cover (preferring an
            // occupied room so a facade stays public when possible; moving to an empty room naturally becomes Private
            // via EncounterAxesDerivation).
            bool IsViable(LocationDefinition candidate)
                => hasViableCover is not null
                    ? hasViableCover(candidate)
                    : candidate.CoverZones is { Count: > 0 };

            var coveredOrigin = Origin(storylet, bindings, agents);
            if (locations.Exists(coveredOrigin)
                && IsViable(locations.Require(coveredOrigin, $"Kind='Storylet', EntryId='{storyletId}' field 'relocation'")))
            {
                return coveredOrigin;
            }

            var boundIds = new HashSet<string>(bindings.Values, StringComparer.Ordinal);
            LocationDefinition? bestOccupied = null;
            LocationDefinition? bestAny = null;
            foreach (var place in locations.Locations)
            {
                if (!IsViable(place))
                {
                    continue;
                }

                var hasOutsiders = agents.Any(agent =>
                    !boundIds.Contains(agent.AgentId)
                    && string.Equals(agent.LocationId, place.Id, StringComparison.Ordinal));
                if (hasOutsiders && (bestOccupied is null || place.Privacy > bestOccupied.Privacy))
                {
                    bestOccupied = place;
                }

                if (bestAny is null || place.Privacy > bestAny.Privacy)
                {
                    bestAny = place;
                }
            }

            var chosen = bestOccupied is not null ? bestOccupied : bestAny;
            return chosen?.Id;
        }

        if (allowRelocation && StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
        {
            var origin = Origin(storylet, bindings, agents);

            // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the COMMITMENT room. 'private-room' always takes the pair to
            // the best private ROOM (the ranking prefers the other man's own room); it never stays because an outdoor
            // place happens to be private enough.
            if (string.Equals(storylet.Relocation, StoryletRelocations.PrivateRoom, StringComparison.Ordinal))
            {
                return AffairPlacement.ChooseRoom(
                    locations,
                    origin,
                    RequireAffairContext(affair, storyletId),
                    $"Kind='Storylet', EntryId='{storyletId}' field 'relocation'")?.LocationId;
            }

            var unconditional = string.Equals(storylet.Relocation, StoryletRelocations.Private, StringComparison.Ordinal);
            if (unconditional)
            {
                return locations
                    .MostPrivate(
                        origin,
                        $"Kind='Storylet', EntryId='{storyletId}' field 'relocation'")
                    .Id;
            }

            // 'private-if-needed' (2026-11-21): the destination is ranked by SUITABILITY for the affair, not by privacy
            // alone, and the beat stays where it is only when that place already scores at least the engine's private
            // edge. The measured defect this fixes: the pair stayed in the guest room (the room they were staying in)
            // because 75 privacy passed the old test, while the scenario authored the Den (the other man's own room)
            // and three private bunkies. A marital room with her husband one door away scores 50 and is left; his own
            // room scores 98 and is taken.
            var choice = AffairPlacement.Choose(
                locations,
                origin,
                RequireAffairContext(affair, storyletId),
                $"Kind='Storylet', EntryId='{storyletId}' field 'relocation'");
            if (choice is null)
            {
                // D-179: every private place holds her husband, so this beat has nowhere it may go. Nowhere is the
                // honest answer; the selector refuses the candidate by name instead of staging it in his room.
                return null;
            }

            if (choice.Relocates)
            {
                return choice.LocationId;
            }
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
    /// Whether a storylet's private-relocation policy ACTUALLY relocated: true for an unconditional <c>private</c>
    /// storylet, and for <c>private-if-needed</c> only when the recorded scene is the scenario's most private place
    /// (S4b, 2026-11-20). The selector uses it to decide which movements the beat declares; the contract uses it to
    /// choose between the relocation-walk clause and the plain arrival clause. A suppressed policy is an ordinary beat in
    /// the room the pair are already in, not a walk.
    /// </summary>
    public static bool RelocationApplied(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        LocationMap locations,
        string? sceneLocationId,
        bool allowRelocation = true,
        AffairContext? affair = null)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(locations);

        if (!allowRelocation || sceneLocationId is null)
        {
            return false;
        }

        // D-378: the watcher's return destination is the sighting. The selector only reaches this for the returned
        // storylet and has already resolved the exact believed place, so a non-null scene location is the relocation.
        if (string.Equals(storylet.Relocation, StoryletRelocations.BelievedPlace, StringComparison.Ordinal))
        {
            return true;
        }

        // D-570: the camera target can be the room he is already in. That is a placement, not a walk; only a target away
        // from the holder is the relocation the contract must stage.
        if (string.Equals(storylet.Relocation, StoryletRelocations.AnticipatedPlace, StringComparison.Ordinal))
        {
            if (!bindings.TryGetValue(DramaRoles.Husband, out var holder))
            {
                return false;
            }

            var holderPlace = LocationOf(agents, holder);
            return holderPlace is not null
                && !string.Equals(holderPlace, sceneLocationId, StringComparison.Ordinal);
        }

        // D-601: covered relocation stays put when the origin room has viable cover, and walks when it moves rooms.
        if (string.Equals(storylet.Relocation, StoryletRelocations.Covered, StringComparison.Ordinal))
        {
            var origin = Origin(storylet, bindings, agents);
            return !string.IsNullOrWhiteSpace(origin)
                && !string.Equals(origin, sceneLocationId, StringComparison.Ordinal);
        }

        if (!StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
        {
            return false;
        }

        if (string.Equals(storylet.Relocation, StoryletRelocations.Private, StringComparison.Ordinal))
        {
            return true;
        }

        // The commitment room ALWAYS relocates: the beat it belongs to is the decision to go somewhere private together.
        if (string.Equals(storylet.Relocation, StoryletRelocations.PrivateRoom, StringComparison.Ordinal))
        {
            var room = AffairPlacement.ChooseRoom(
                locations,
                Origin(storylet, bindings, agents),
                RequireAffairContext(affair, "relocation"),
                "a storylet's 'relocation' destination");
            return room is not null && string.Equals(sceneLocationId, room.LocationId, StringComparison.Ordinal);
        }

        var choice = AffairPlacement.Choose(
            locations,
            Origin(storylet, bindings, agents),
            RequireAffairContext(affair, "relocation"),
            "a storylet's 'relocation' destination");
        return choice is { Relocates: true }
            && string.Equals(sceneLocationId, choice.LocationId, StringComparison.Ordinal);
    }

    private static AffairContext RequireAffairContext(AffairContext? affair, string context)
    {
        if (affair is null || affair.Placement is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ScenePlacement for '{context}' requires an AffairContext with EngineSettings.placement; "
                + "quiet/normal house multipliers have no code defaults.");
        }

        return affair;
    }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): true when the beat's recorded place came from its declared arena.
    /// The orchestrator and the headless run read it exactly as they read <see cref="RelocationApplied"/>: an arena beat
    /// takes its bound roles somewhere, so the contract stages the walk to the place by name rather than a plain arrival.
    /// </summary>
    public static bool ArenaArrival(Storylet storylet, string? sceneLocationId)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Arena is not null && !string.IsNullOrWhiteSpace(sceneLocationId);
    }

    /// <summary>
    /// Every movement the beat declares against its recorded scene: the storylet's own literal <c>move</c>/<c>move_to</c>
    /// effects plus, when a private-relocation policy actually relocated, one movement of each of its roles to the
    /// recorded place (added 2026-11-19; conditional form S4b 2026-11-20).
    /// <para>
    /// The relocation is expressed as the SAME <see cref="DeclaredMovementKind.ToLocation"/> movement the world model
    /// already understands, so <see cref="ArrivedRoles"/>, <see cref="MissingRoles"/>, the plan's
    /// <c>ArrivedAgentIds</c> and the contract's arrival staging all see it through one code path: a role already at the
    /// place is not "arrived", a role the beat takes there is, and the beat is never a silent teleport.
    /// </para>
    /// <para>
    /// When a <c>private-if-needed</c> policy is SUPPRESSED (the pair are already somewhere private enough), the beat stays
    /// where its initiator is and the relocation's co-presence obligation is met the same way a gather meets it: one
    /// <see cref="DeclaredMovementKind.ToRole"/> movement of every other bound role to the initiator. The committer then
    /// moves them through the plan's <c>ArrivedAgentIds</c>, so a pair who were apart are still brought together without
    /// inventing a walk, and the contract gets the plain arrival clause rather than the relocation one.
    /// </para>
    /// </summary>
    public static IReadOnlyList<DeclaredMovement> Movements(
        Storylet storylet,
        string? sceneLocationId,
        bool relocationApplied,
        /// <summary>
        /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): true when the beat's place is its declared arena. Every bound role
        /// not already there is moved there, on the same <see cref="DeclaredMovementKind.ToLocation"/> path a relocation
        /// uses, so the plan's <c>ArrivedAgentIds</c>, the contract's walk clause and the commit's moves are one story.
        /// </summary>
        bool arenaApplied = false)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (arenaApplied && storylet.Arena is not null && !string.IsNullOrWhiteSpace(sceneLocationId))
        {
            var arenaMovements = new List<DeclaredMovement>();
            foreach (var role in storylet.Roles)
            {
                arenaMovements.Add(new DeclaredMovement(role.Name, DeclaredMovementKind.ToLocation, sceneLocationId));
            }

            return arenaMovements;
        }

        var movements = new List<DeclaredMovement>(DeclaredMovements.Of(storylet));
        if (string.IsNullOrWhiteSpace(sceneLocationId))
        {
            return movements;
        }

        // D-378: the watcher returns alone. The wife and the other man are bound only as references for preconditions;
        // they must not be walked to his alibi. One explicit ToLocation movement for the husband lets the existing
        // arrival pipeline stage and commit the walk.
        if (string.Equals(storylet.Relocation, StoryletRelocations.BelievedPlace, StringComparison.Ordinal))
        {
            movements.Add(new DeclaredMovement(DramaRoles.Husband, DeclaredMovementKind.ToLocation, sceneLocationId));
            return movements;
        }

        // D-570: the camera plant moves the husband to the anticipated place, and only when that place is not where he
        // already is. The wife/other are footage references; the camera does not walk them to the target.
        if (string.Equals(storylet.Relocation, StoryletRelocations.AnticipatedPlace, StringComparison.Ordinal))
        {
            if (relocationApplied)
            {
                movements.Add(new DeclaredMovement(DramaRoles.Husband, DeclaredMovementKind.ToLocation, sceneLocationId));
            }

            return movements;
        }

        if (!StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
        {
            return movements;
        }

        if (relocationApplied)
        {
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

        // Suppressed: the beat happens where the initiator is. Gather every other bound role to her, unless the beat
        // already declares a movement for that role (a content-authored gather wins; two movements would journal two
        // walks for one arrival).
        var initiator = storylet.Initiator?.Role;
        if (initiator is null)
        {
            return movements;
        }

        foreach (var role in storylet.Roles)
        {
            if (string.Equals(role.Name, initiator, StringComparison.Ordinal))
            {
                continue;
            }

            var already = false;
            foreach (var movement in movements)
            {
                if (string.Equals(movement.Role, role.Name, StringComparison.Ordinal))
                {
                    already = true;
                    break;
                }
            }

            if (!already)
            {
                movements.Add(new DeclaredMovement(role.Name, DeclaredMovementKind.ToRole, initiator));
            }
        }

        return movements;
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): does the beat's resolved place declare <paramref name="surface"/> in its
    /// <c>locations[].surfaces</c> affordances? A place the scenario does not declare, or a beat with no place, has no
    /// surface — the caller reports the beat ineligible by name (<c>surface:&lt;name&gt;</c>) rather than staging it in a
    /// room that cannot hold the furniture the beat assumes.
    /// </summary>
    public static bool HasSurface(LocationMap locations, string? locationId, string surface)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(surface);

        if (string.IsNullOrWhiteSpace(locationId) || !locations.Exists(locationId))
        {
            return false;
        }

        var place = locations.Require(locationId, "storylet requiresSurface");
        return place.Surfaces is { } surfaces && surfaces.Contains(surface, StringComparer.Ordinal);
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
    /// <param name="renderedRoles">
    /// TABLEAU-REACH (2026-11-23): the roles the beat STAGES (its payload's <c>renders: true</c> roles). A role the beat
    /// binds but does not render is REFERENCED, not staged — it must exist and be on stage (a precondition like
    /// <c>present(husband)</c> says so), but it does not have to be in the beat's room. Measured: the adjacent-space facade
    /// acts (<c>publicfacade.slip-aside</c>) bind the husband precisely because he is one room away, and the old rule
    /// required every bound role to be in the scene, so a beat whose whole point was <c>not together(wife, husband)</c>
    /// could never be eligible. Null keeps the strict rule (every bound role must be there).
    /// </param>
    public static IReadOnlyList<string> MissingRoles(
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        string sceneLocationId,
        IReadOnlyList<DeclaredMovement> movements,
        IReadOnlyList<string>? renderedRoles = null)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(movements);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var arrived = ArrivedRoles(movements, bindings, agents, sceneLocationId);
        var missing = new List<string>();
        foreach (var pair in bindings)
        {
            if (renderedRoles is not null && !renderedRoles.Contains(pair.Key, StringComparer.Ordinal))
            {
                continue;
            }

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
