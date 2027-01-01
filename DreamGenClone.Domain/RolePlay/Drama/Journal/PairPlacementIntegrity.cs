using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-338 (2026-12-13, session `45e7a979` steps 12-18): A PROSE MOVEMENT MAY NOT WALK A PRINCIPAL OUT OF THE PLACE THE BEAT
/// STAGED unless the beat's own plan moved them.
/// <para>
/// The measured night: the display beat in the den had her "leave" to the hallway (a prose <c>left</c> fact), a discovery
/// beat walked her on to the kitchen, the other man followed her there, and the act opened in the kitchen - the whole
/// encounter moved house because three prose sentences said so. The plan for each of those beats was a place, and it did
/// not move anyone.
/// </para>
/// <para>
/// The rule is the D-331 shape applied to the pair: the plan is the authority for where they are. A beat that declares a
/// move - its own <c>move_to</c>/<c>move</c> effect, a relocation or arena, or the world's own movement family - is
/// untouched; a prose movement is refused only for a PRINCIPAL, out of the staged place in a beat that moved nobody
/// (D-338), or back into the staged place or the pair's room after an authored move out (D-621g / R2-06).
/// </para>
/// <para>
/// D-621 R2-06 (2026-12-31): the authored-move rule also protects the pair's room. When the plan moves a principal out
/// (the husband's <c>withdraw</c> on a give-the-room/retire-early beat) while the pair is in another room, a prose move
/// returning him to a bound partner's (<c>wife</c>/<c>other</c>) current room is refused even when that room is not the
/// beat's staged place.
/// </para>
/// </summary>
public static class PairPlacementIntegrity
{
    /// <summary>The deviation code journaled when a prose pair movement is dropped.</summary>
    public const string Code = "DRAMA-PLACE-002";

    /// <summary>The presence movements that survive, the ones dropped, and the one-line reasons.</summary>
    public sealed record Result(
        IReadOnlyList<MoveUpdate> Kept,
        IReadOnlyList<MoveUpdate> Dropped,
        IReadOnlyList<string> Notes);

    /// <summary>
    /// D-347 (2026-12-13, session fd688454 step 17): the agents the BEAT ITSELF moves - the ones named in its own
    /// <c>move_to</c>/<c>move</c> effects. A follow moves the husband, not the pair; treating the whole beat as a move let
    /// the prose walk the pair out to the garden on a beat whose plan was the hallway.
    /// </summary>
    public static IReadOnlySet<string> MoversOf(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var movers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in storylet.Payload.Effects)
        {
            foreach (var marker in new[] { "move_to('", "move('" })
            {
                var from = effect.IndexOf(marker, StringComparison.Ordinal);
                if (from < 0)
                {
                    continue;
                }

                var start = from + marker.Length;
                var end = effect.IndexOf('\'', start);
                if (end > start)
                {
                    movers.Add(effect.Substring(start, end - start));
                }
            }
        }

        if (storylet.Payload.Relocation is not null || storylet.Payload.Arena is not null)
        {
            movers.Add("*");
        }

        return movers;
    }

    /// <summary>
    /// D-621 R3: agents named by authored <c>withdraw('agent')</c> effects. This is deliberately separate from
    /// <see cref="MoversOf"/>, whose result is also the StateCommitter prose-move guard; widening MoversOf to withdrawals
    /// would bypass R2-06 by treating the withdrawal as an authored mover.
    /// </summary>
    public static IReadOnlySet<string> WithdrawersOf(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var withdrawers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in storylet.Payload.Effects)
        {
            const string marker = "withdraw('";
            var from = 0;
            while ((from = effect.IndexOf(marker, from, StringComparison.Ordinal)) >= 0)
            {
                var start = from + marker.Length;
                var end = effect.IndexOf('\'', start);
                if (end > start)
                {
                    withdrawers.Add(effect.Substring(start, end - start));
                }

                from = start;
            }
        }

        return withdrawers;
    }

    /// <summary>D-347: the world family moves whoever its beat moves; a world beat may walk anyone.</summary>
    public static bool IsWorldMovement(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Id.StartsWith("world.", StringComparison.Ordinal);
    }

    /// <summary>
    /// Splits this step's remaining presence movements into the ones the beat is entitled to make and the ones a prose
    /// sentence made for a principal in a beat that moved nobody. <paramref name="placedLocations"/> is the location map
    /// as the beat's own effects and placement left it (the reference the staged place is read from);
    /// <paramref name="roleBindings"/> is the plan's role-to-agent table, which names the bound pair for the authored-move
    /// check (D-621 R2-06).
    /// </summary>
    public static Result Filter(
        IReadOnlyList<MoveUpdate> presenceMoves,
        IReadOnlyDictionary<string, string?> placedLocations,
        IReadOnlyDictionary<string, string> roleBindings,
        string sceneLocationId,
        IReadOnlySet<string> plannedMoverIds,
        IReadOnlySet<string> principalIds,
        IReadOnlySet<string> beatMovers,
        bool worldMovement)
    {
        ArgumentNullException.ThrowIfNull(presenceMoves);
        ArgumentNullException.ThrowIfNull(placedLocations);
        ArgumentNullException.ThrowIfNull(roleBindings);
        ArgumentNullException.ThrowIfNull(plannedMoverIds);
        ArgumentNullException.ThrowIfNull(principalIds);

        var kept = new List<MoveUpdate>(presenceMoves.Count);
        var dropped = new List<MoveUpdate>();
        var notes = new List<string>();
        foreach (var move in presenceMoves)
        {
            if (worldMovement
                || beatMovers.Contains(move.AgentId)
                || beatMovers.Contains("*")
                || !principalIds.Contains(move.AgentId))
            {
                kept.Add(move);
                continue;
            }

            // D-621g: an authored move (withdraw / relocation) out of the staged place is authority; a prose presence
            // move may not put the principal back into the room the plan just moved him/her out of. R2-06 extends the
            // same rule to the bound pair's room when the pair is elsewhere (the scene is then the withdrawn agent's
            // own room, not the pair's).
            if (plannedMoverIds.Contains(move.AgentId)
                && placedLocations.TryGetValue(move.AgentId, out var placed)
                && !string.Equals(placed, sceneLocationId, StringComparison.Ordinal)
                && move.LocationId is { } target)
            {
                if (string.Equals(target, sceneLocationId, StringComparison.Ordinal))
                {
                    dropped.Add(move);
                    notes.Add(
                        $"{move.AgentId}:{target} returns to the staged place "
                        + $"'{sceneLocationId}' after an authored move out ({Code})");
                    continue;
                }

                var partnerRoom = BoundPartnerRoomOf(move.AgentId, target, placed, roleBindings, placedLocations);
                if (partnerRoom is not null)
                {
                    dropped.Add(move);
                    notes.Add(
                        $"{move.AgentId}:{target} returns to a bound partner's room "
                        + $"'{partnerRoom}' after an authored move out ({Code})");
                    continue;
                }
            }

            if (plannedMoverIds.Contains(move.AgentId))
            {
                kept.Add(move);
                continue;
            }

            // An OFF-STAGE departure is not this guard's business: the presence rules already own it (a principal leaves only
            // through the explicit off-stage destination or an operator move), and a test pins both.
            if (move.LocationId is null)
            {
                kept.Add(move);
                continue;
            }

            if (placedLocations.TryGetValue(move.AgentId, out var here)
                && string.Equals(here, sceneLocationId, StringComparison.Ordinal)
                && !string.Equals(move.LocationId, sceneLocationId, StringComparison.Ordinal))
            {
                dropped.Add(move);
                notes.Add(
                    $"{move.AgentId}:{move.LocationId} leaves the staged place "
                    + $"'{sceneLocationId}' in a beat that moved nobody ({Code})");
                continue;
            }

            kept.Add(move);
        }

        return new Result(kept, dropped, notes);
    }

    /// <summary>
    /// D-621 R2-06: the bound pair partner's current room when <paramref name="target"/> is one and the authored move
    /// placed the principal elsewhere. The pair partners are the bound wife and every bound other man; the moving
    /// agent's own room never counts.
    /// </summary>
    private static string? BoundPartnerRoomOf(
        string moverId,
        string target,
        string placed,
        IReadOnlyDictionary<string, string> roleBindings,
        IReadOnlyDictionary<string, string?> placedLocations)
    {
        if (roleBindings.TryGetValue(DramaRoles.Wife, out var wifeId) && IsPartnerRoom(wifeId))
        {
            return target;
        }

        foreach (var other in DramaRoles.OtherBindings(roleBindings))
        {
            if (IsPartnerRoom(other.Value))
            {
                return target;
            }
        }

        return null;

        bool IsPartnerRoom(string partnerId)
            => !string.Equals(partnerId, moverId, StringComparison.Ordinal)
               && placedLocations.TryGetValue(partnerId, out var room)
               && !string.IsNullOrWhiteSpace(room)
               && !string.Equals(room, placed, StringComparison.Ordinal)
               && string.Equals(room, target, StringComparison.Ordinal);
    }
}
