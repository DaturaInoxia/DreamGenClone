using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// One prose-originated movement the world model refused (ARCHITECTURE-V2 section 16.1 rule 4): the fact is DISCARDED for
/// the map's purposes and nobody moves, with a code and a reason the step journals as a deviation. <see cref="Code"/> is
/// one of <see cref="PresenceCodes"/>; the fact itself still commits as an event, because the prose showed it - only its
/// address is refused.
/// </summary>
public sealed record PresenceRejection(string AgentId, string FactTypeId, string Code, string Reason);

/// <summary>The named reasons a presence fact can be refused (ARCHITECTURE-V2 section 16.1 rule 4).</summary>
public static class PresenceCodes
{
    /// <summary>The fact names an agent that is not in the session's cast.</summary>
    public const string UnknownAgent = "DRAMA-PRES-001";

    /// <summary>The fact names a place the scenario's setup does not declare.</summary>
    public const string UnknownLocation = LocationVocabulary.UnknownCode;

    /// <summary>
    /// The written place matches more than one declared location. The world model never guesses between candidates;
    /// the fact commits as an event and nobody moves.
    /// </summary>
    public const string AmbiguousLocation = LocationVocabulary.AmbiguousCode;

    /// <summary>A <c>Move</c> fact names no destination.</summary>
    public const string MissingDestination = "DRAMA-PRES-003";

    /// <summary>The place is declared but no route through the declared adjacencies reaches it.</summary>
    public const string UnreachableLocation = "DRAMA-PRES-004";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 4, third amendment (2026-11-10): a <c>Depart</c> fact names no destination. The
    /// prose meant "left the room", not "left the story": nobody moves and the character stays where they are. Going off
    /// stage requires the explicit <see cref="LocationVocabulary.OffStageId"/> destination.
    /// </summary>
    public const string DepartureWithoutDestination = "DRAMA-PRES-006";

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 4, fourth amendment (2026-11-17): a PROSE-originated presence fact takes a
    /// PRINCIPAL character off stage. Prose may move a principal between declared places, never out of the story; an
    /// engine/effect-authored exit (a storylet declaring the departure) still works, and a background character may
    /// still leave the page. Nobody moves, the fact still commits, and the step journals the deviation.
    /// </summary>
    public const string ProsePrincipalOffStage = "DRAMA-PRES-007";
}

/// <summary>The moves one beat's presence facts produced and the movements they refused, in fact order.</summary>
public sealed record PresenceResolution(
    IReadOnlyList<MoveUpdate> Moves,
    IReadOnlyList<PresenceRejection> Rejections);

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4, third amendment (2026-11-10): turns a beat's committed presence facts into
/// <see cref="MoveUpdate"/>s on the same path the storylet's own <c>move</c>/<c>move_to</c> effects use, so the journaled
/// <c>moves</c> delta is the one record of who went where and replay reproduces it.
/// <para>
/// A movement is applied only when its destination is a place the scenario declares AND (for a relocation) reachable
/// through the declared adjacency graph, or when it is the explicit off-stage signal. Anything else is refused with a
/// <see cref="PresenceRejection"/>: the prose stands, the state's map refuses to guess, and nobody moves. It never fails
/// the step - a writer naming a place the world does not have is a deviation, not a contradiction of the plan.
/// </para>
/// <para>
/// Semantics per declared <see cref="PresenceEffect"/>:
/// <list type="bullet">
/// <item><see cref="PresenceEffect.Move"/>: <c>loc</c> is the destination and is required; the reserved
/// <c>off-stage</c> value is the only way it can take the character off the page.</item>
/// <item><see cref="PresenceEffect.Arrive"/>: <c>loc</c> is the place entered, defaulting to the beat's recorded
/// location (the character joins the scene the beat happens in). An entrance needs no route: the character came from off
/// the beat's page.</item>
/// <item><see cref="PresenceEffect.Depart"/>: <c>loc</c> is where the character went. With no destination - or one that
/// does not resolve to a declared place - NOBODY moves (<c>DRAMA-PRES-006</c> for the missing destination) and the
/// character stays where they are. A departure moves off stage only when it names the reserved off-stage destination
/// explicitly; inference is forbidden because the prose means "left the room", not "left the story".</item>
/// </list>
/// </para>
/// <para>Pure: it mutates only the caller's working location map and appends to the caller's move list.</para>
/// </summary>
public static class PresenceResolver
{
    /// <summary>
    /// Applies every presence fact in <paramref name="facts"/> order. <paramref name="isPrincipal"/> is the runtime
    /// principal flag (the setup's <c>cast[].principal</c>): when it is supplied, a PROSE-originated off-stage
    /// destination for a principal is refused with <see cref="PresenceCodes.ProsePrincipalOffStage"/>. Engine/effect
    /// facts and background characters are unaffected, and a null predicate keeps the resolver's pure movement job.
    /// </summary>
    public static PresenceResolution Apply(
        IReadOnlyList<Fact> facts,
        IDictionary<string, string?> workingLocations,
        string sceneLocationId,
        LocationMap locations,
        Func<string, string, FactType?> factType,
        Func<string, bool>? isPrincipal = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(workingLocations);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(factType);

        var moves = new List<MoveUpdate>();
        var rejections = new List<PresenceRejection>();

        foreach (var fact in facts)
        {
            var declared = factType(fact.FactTypeId, fact.FactId);
            if (declared?.PresenceEffect is not { } effect)
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var rawAgent) || rawAgent is not string agentId || agentId.Length == 0)
            {
                rejections.Add(new PresenceRejection(
                    "fact:" + fact.FactId,
                    fact.FactTypeId,
                    PresenceCodes.UnknownAgent,
                    $"the presence fact '{fact.FactId}' of type '{fact.FactTypeId}' names no agent in its 'a' argument."));
                continue;
            }

            if (!workingLocations.ContainsKey(agentId))
            {
                rejections.Add(new PresenceRejection(
                    agentId,
                    fact.FactTypeId,
                    PresenceCodes.UnknownAgent,
                    $"the presence fact '{fact.FactId}' of type '{fact.FactTypeId}' names '{agentId}', which is not in the "
                    + "session's cast."));
                continue;
            }

            workingLocations.TryGetValue(agentId, out var from);
            string destination;
            var offStage = false;
            var context = $"Kind='FactType', EntryId='{fact.FactTypeId}' fact '{fact.FactId}'";
            switch (effect)
            {
                case PresenceEffect.Move:
                {
                    if (!TryLoc(fact, out var loc))
                    {
                        rejections.Add(new PresenceRejection(
                            agentId,
                            fact.FactTypeId,
                            PresenceCodes.MissingDestination,
                            $"the 'moved' fact '{fact.FactId}' names no destination in 'loc', so the world model cannot "
                            + "place the character anywhere and nobody moved."));
                        continue;
                    }

                    if (LocationVocabulary.IsOffStage(loc))
                    {
                        offStage = true;
                        destination = loc;
                        break;
                    }

                    destination = loc;
                    break;
                }

                case PresenceEffect.Arrive:
                    destination = TryLoc(fact, out var arriveAt) ? arriveAt : sceneLocationId;
                    break;

                case PresenceEffect.Depart:
                {
                    if (!TryLoc(fact, out var departTo))
                    {
                        // ARCHITECTURE-V2 section 16.1 rule 4, third amendment: the prose said "left the room", not
                        // "left the story". A destination-less departure moves NOBODY; taking the character off stage
                        // needs the explicit off-stage destination, never an inference from the absence of one.
                        rejections.Add(new PresenceRejection(
                            agentId,
                            fact.FactTypeId,
                            PresenceCodes.DepartureWithoutDestination,
                            $"the departure fact '{fact.FactId}' of type '{fact.FactTypeId}' names no destination in "
                            + "'loc', so it is a departure from the scene's room, not from the story: nobody moved and "
                            + "the character stays where they are. To take them off stage, name the reserved "
                            + $"destination '\"{LocationVocabulary.OffStageId}\"'; to move them elsewhere, name a "
                            + "declared place."));
                        continue;
                    }

                    if (LocationVocabulary.IsOffStage(departTo))
                    {
                        offStage = true;
                        destination = departTo;
                        break;
                    }

                    destination = departTo;
                    break;
                }

                default:
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'presenceEffect': unknown value "
                        + $"'{fact.FactTypeId}'.");
            }

            if (offStage)
            {
                // ARCHITECTURE-V2 section 16.1 rule 4, fourth amendment (2026-11-17): prose may not take a PRINCIPAL out
                // of the story. The extractor used the reserved value for a real exit and emptied the stage; an
                // engine/effect-authored exit (a storylet declaring the departure) and a background character's exit
                // remain allowed, so the refusal is scoped to the prose provenance and the principal flag.
                if (isPrincipal is not null
                    && isPrincipal(agentId)
                    && string.Equals(fact.Provenance, FactProvenance.Prose, StringComparison.Ordinal))
                {
                    rejections.Add(new PresenceRejection(
                        agentId,
                        fact.FactTypeId,
                        PresenceCodes.ProsePrincipalOffStage,
                        $"the prose-originated presence fact '{fact.FactId}' of type '{fact.FactTypeId}' takes the "
                        + $"principal character '{agentId}' off stage; prose may not take a principal off stage (an "
                        + "engine effect or an operator may), so the movement was discarded and nobody moved."));
                    continue;
                }

                // The ONLY way a presence fact takes a character off stage: an explicit destination the vocabulary
                // defines as off stage. It needs no route: an exit is reachable from wherever the character is.
                if (from is not null)
                {
                    workingLocations[agentId] = null;
                    moves.Add(new MoveUpdate(agentId, null));
                }

                continue;
            }

            if (!locations.Exists(destination))
            {
                // A writer names a place the way prose does ("the garden"); the state stores the authored id ("garden").
                // Resolve the written place against the pinned vocabulary exactly once, here, where the location map
                // exists. Replay never repeats this: it applies the journaled moves, so a label and an id produce the
                // same state by construction.
                var resolution = locations.Resolve(destination);
                if (!resolution.Resolved)
                {
                    var code = resolution.Code;
                    if (code is null)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"The location resolution for '{destination}' refused it without a named code; a presence "
                            + "rejection must name its reason (ARCHITECTURE-V2 section 16.1 rule 4).");
                    }

                    rejections.Add(new PresenceRejection(
                        agentId,
                        fact.FactTypeId,
                        code,
                        $"the presence fact '{fact.FactId}' of type '{fact.FactTypeId}' names '{destination}': "
                        + $"{resolution.Reason} ({code}); the movement was discarded and nobody moved."));
                    continue;
                }

                destination = resolution.LocationId!;
            }

            if (string.Equals(from, destination, StringComparison.Ordinal))
            {
                continue;
            }

            if (effect != PresenceEffect.Arrive && from is not null)
            {
                var route = locations.Path(from, destination, context);
                if (route.Count == 0)
                {
                    rejections.Add(new PresenceRejection(
                        agentId,
                        fact.FactTypeId,
                        PresenceCodes.UnreachableLocation,
                        $"the presence fact '{fact.FactId}' of type '{fact.FactTypeId}' moves '{agentId}' from "
                        + $"'{from}' to '{destination}', and the scenario's declared adjacencies do not connect them; "
                        + "the movement was discarded and nobody moved."));
                    continue;
                }
            }

            workingLocations[agentId] = destination;
            moves.Add(new MoveUpdate(agentId, destination));
        }

        return new PresenceResolution(moves, rejections);
    }

    private static bool TryLoc(Fact fact, out string location)
    {
        if (fact.Args.TryGetValue("loc", out var raw) && raw is string value && !string.IsNullOrWhiteSpace(value))
        {
            location = value;
            return true;
        }

        location = string.Empty;
        return false;
    }
}
