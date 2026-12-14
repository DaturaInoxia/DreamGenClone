using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// A PROSE MOVEMENT MAY NOT UNDO THE GATHER THE BEAT DECLARED (2026-11-30, session 2ba96e0f beat 15).
/// <para>
/// <c>world.gather-back</c> is authored to bring the wife, the other man and the husband back into one room: its
/// description is "the room comes back together with the three of them in it", its contract's must-include says the three
/// end up in the same room, and its payload writes <c>gathered(wife, other, husband)</c>. On the measured beat the beat's
/// own placement did its part -- the plan's <c>ArrivedAgentIds</c> moved the other man into the scene's room -- and then
/// the PROSE moved the wife, the husband and two guests somewhere else. The other man was left behind, so the journal
/// asserted a gather the location map denied: <c>together(wife, other)</c> is location equality, all 30 act storylets are
/// gated on it, and the ladder was refused <c>preconditions</c> for 13 beats and never fired again all night.
/// </para>
/// <para>
/// The rule is this file's established shape, not a new policy: <see cref="MovementIntegrity"/> drops a prose movement
/// that contradicts the close that bound the pair, and the presence guard refuses a prose movement that takes a principal
/// off stage. Here the contradicting movement is dropped and the beat's own placement stands.
/// </para>
/// <para>
/// The guard is deliberately narrow. It only arms when the beat GATHERED the agents first -- the reference room is the
/// map as the beat's own effects and placement left it, so a beat whose authored moves already split them (the stranded
/// shapes, <c>world.gather-back</c>'s own <c>not together(...)</c> precondition, a fixture that gathers and then walks one
/// of them out) has no reference and nothing is dropped. Only agents the <c>gathered</c> fact names are protected, and
/// only a PRESENCE move is ever dropped: an authored <c>move()</c> effect is the beat's intent, not the prose's.
/// </para>
/// </summary>
public static class GatheredIntegrity
{
    /// <summary>The fact that asserts the named agents are in one room.</summary>
    public const string GatheredFactType = "gathered";

    /// <summary>The deviation code journaled when a prose movement is dropped.</summary>
    public const string Code = "DRAMA-GATH-001";

    /// <summary>The presence movements that survive, the ones dropped, and the one-line reasons.</summary>
    public sealed record Result(
        IReadOnlyList<MoveUpdate> Kept,
        IReadOnlyList<MoveUpdate> Dropped,
        IReadOnlyList<string> Notes);

    /// <summary>
    /// Splits this step's presence movements into the ones that leave every same-step <c>gathered</c> fact true and the
    /// ones that contradict it. <paramref name="placedLocations"/> is the location map as the beat's own effects and
    /// placement left it (the snapshot taken before the presence stage), which is the reference the gather is held to.
    /// </summary>
    public static Result Filter(
        IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, string?> placedLocations,
        IReadOnlyList<MoveUpdate> presenceMoves,
        IReadOnlyList<string>? placedAtScene = null,
        string? sceneLocationId = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(placedLocations);
        ArgumentNullException.ThrowIfNull(presenceMoves);

        // One reference room per gathered agent set. An agent may appear in more than one fact; every room it is held to
        // must agree, and a fact whose agents did not share a room before the prose moved them arms nothing.
        var reference = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, GatheredFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var named = NamedAgents(fact, placedLocations);
            if (named.Count < 2 || SharedRoom(named, placedLocations) is not { } room)
            {
                continue;
            }

            foreach (var agentId in named)
            {
                // Conflicting gathers cannot both be honoured; the first one to name the agent is not allowed to win by
                // accident either, so a conflict disarms that agent rather than silently picking a room.
                if (reference.TryGetValue(agentId, out var existing))
                {
                    if (!string.Equals(existing, room, StringComparison.Ordinal))
                    {
                        reference.Remove(agentId);
                    }

                    continue;
                }

                reference[agentId] = room;
            }
        }

        // D-331 (2026-12-13, session 1af48d4a beat 7): the beat's own PLACEMENT is protected the same way. The trail
        // plan arrived the husband at the den (ArrivedAgentIds + SceneLocationId); the prose walked him down "the back
        // hall" and the extraction's `moved {hallway}` took the state out of the scene. The next beat's WatcherPov needs
        // him co-located with the pair, so the watcher silently vanished from the act and the scene drifted. An agent the
        // plan itself placed at the scene cannot be walked out by a PRESENCE move; an authored effect still can (this
        // filter only sees presence moves).
        if (placedAtScene is { Count: > 0 } placed && !string.IsNullOrWhiteSpace(sceneLocationId))
        {
            foreach (var agentId in placed)
            {
                if (!placedLocations.TryGetValue(agentId, out var here)
                    || !string.Equals(here, sceneLocationId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (reference.TryGetValue(agentId, out var existing)
                    && !string.Equals(existing, sceneLocationId, StringComparison.Ordinal))
                {
                    reference.Remove(agentId);
                    continue;
                }

                reference[agentId] = sceneLocationId;
            }
        }

        if (reference.Count == 0)
        {
            return new Result(presenceMoves, [], []);
        }

        var kept = new List<MoveUpdate>(presenceMoves.Count);
        var dropped = new List<MoveUpdate>();
        var notes = new List<string>();
        foreach (var move in presenceMoves)
        {
            if (reference.TryGetValue(move.AgentId, out var room)
                && !string.Equals(move.LocationId, room, StringComparison.Ordinal))
            {
                dropped.Add(move);
                notes.Add(
                    $"{move.AgentId}:{(move.LocationId is null ? "off-stage" : move.LocationId)} contradicts the same "
                    + $"beat's gather at '{room}' ({Code})");
                continue;
            }

            kept.Add(move);
        }

        return new Result(kept, dropped, notes);
    }

    /// <summary>The agents a <c>gathered</c> fact names: every string argument that is a character in this commit's cast.</summary>
    private static List<string> NamedAgents(Fact fact, IReadOnlyDictionary<string, string?> placedLocations)
    {
        var named = new List<string>(3);
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string agentId
                && placedLocations.ContainsKey(agentId)
                && !named.Contains(agentId, StringComparer.Ordinal))
            {
                named.Add(agentId);
            }
        }

        return named;
    }

    /// <summary>
    /// The room every named agent already shared before the prose moved any of them, or null when they did not share one.
    /// An off-stage agent has no room, so a gather that names one is not a reference this guard can hold anything to.
    /// </summary>
    private static string? SharedRoom(IReadOnlyList<string> named, IReadOnlyDictionary<string, string?> placedLocations)
    {
        string? room = null;
        foreach (var agentId in named)
        {
            if (!placedLocations.TryGetValue(agentId, out var here) || here is null)
            {
                return null;
            }

            if (room is null)
            {
                room = here;
                continue;
            }

            if (!string.Equals(room, here, StringComparison.Ordinal))
            {
                return null;
            }
        }

        return room;
    }
}
