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
/// untouched; only a prose movement in a beat that moved nobody is refused, and only for a PRINCIPAL and only out of the
/// staged place.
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

    /// <summary>D-347: the world family moves whoever its beat moves; a world beat may walk anyone.</summary>
    public static bool IsWorldMovement(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Id.StartsWith("world.", StringComparison.Ordinal);
    }

    /// <summary>
    /// Splits this step's remaining presence movements into the ones the beat is entitled to make and the ones a prose
    /// sentence made for a principal in a beat that moved nobody. <paramref name="placedLocations"/> is the location map
    /// as the beat's own effects and placement left it (the reference the staged place is read from).
    /// </summary>
    public static Result Filter(
        IReadOnlyList<MoveUpdate> presenceMoves,
        IReadOnlyDictionary<string, string?> placedLocations,
        string sceneLocationId,
        IReadOnlySet<string> plannedMoverIds,
        IReadOnlySet<string> principalIds,
        IReadOnlySet<string> beatMovers,
        bool worldMovement)
    {
        ArgumentNullException.ThrowIfNull(presenceMoves);
        ArgumentNullException.ThrowIfNull(placedLocations);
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
                || !principalIds.Contains(move.AgentId)
                || plannedMoverIds.Contains(move.AgentId))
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
}
