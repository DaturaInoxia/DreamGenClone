using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>What a storylet's declared movement does: move a role to a place, or to another role's place.</summary>
public enum DeclaredMovementKind
{
    /// <summary><c>move(role, 'location')</c>: the role goes to that declared place.</summary>
    ToLocation,

    /// <summary><c>move_to(role, targetRole)</c>: the role goes to wherever the target role's agent is.</summary>
    ToRole,
}

/// <summary>
/// One movement a storylet DECLARES through its own effects (ARCHITECTURE-V2 section 16.1 rule 3, amended 2026-11-10).
/// It is read from the storylet's effect source text - the top-level effects and every check outcome's effects - so the
/// director can tell whether a role that is elsewhere is brought into the beat by the beat itself, or would have to be
/// teleported in. That is the difference between an eligible gather beat and an ineligible one.
/// </summary>
public sealed record DeclaredMovement(string Role, DeclaredMovementKind Kind, string Target);

/// <summary>
/// Reads a storylet's declared movements and answers the two questions selection asks about them: where the beat gathers
/// (so the recorded scene is the place everyone meets) and which roles the beat itself brings there.
/// <para>
/// Only literal role and location names are read: content writes <c>move('other', 'hot-tub')</c> and
/// <c>move_to('other', 'wife')</c>. An effect that names its arguments some other way is not a declared movement, so a
/// beat that gathers through one is simply ineligible - never silently treated as if it had gathered.
/// </para>
/// </summary>
public static class DeclaredMovements
{
    /// <summary>Every movement the storylet declares, in effect order, top-level effects before outcome effects.</summary>
    public static IReadOnlyList<DeclaredMovement> Of(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var movements = new List<DeclaredMovement>();
        foreach (var source in storylet.Effects)
        {
            Read(source, movements);
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var source in outcome.Effects)
                {
                    Read(source, movements);
                }
            }
        }

        return movements;
    }

    /// <summary>
    /// The role the declared movements gather everyone TO, or <c>null</c> when they do not agree on one role. A beat whose
    /// movements all bring someone to the same role happens where that role is, which is what makes a world gather beat
    /// playable at the place the party actually is.
    /// </summary>
    public static string? GatherTarget(IReadOnlyList<DeclaredMovement> movements)
    {
        ArgumentNullException.ThrowIfNull(movements);

        string? target = null;
        foreach (var movement in movements)
        {
            if (movement.Kind != DeclaredMovementKind.ToRole)
            {
                continue;
            }

            if (target is null)
            {
                target = movement.Target;
                continue;
            }

            if (!string.Equals(target, movement.Target, StringComparison.Ordinal))
            {
                return null;
            }
        }

        return target;
    }

    /// <summary>
    /// The roles the beat itself brings into the scene at <paramref name="sceneLocationId"/>, in movement order. A role is
    /// brought when a declared <see cref="DeclaredMovementKind.ToLocation"/> names the scene, or a declared
    /// <see cref="DeclaredMovementKind.ToRole"/> targets a role that is already co-present (the fixpoint walks the
    /// declarations, so a chain that ends at the scene still counts).
    /// </summary>
    public static IReadOnlyList<string> BroughtInto(
        IReadOnlyList<DeclaredMovement> movements,
        IReadOnlyDictionary<string, string> bindings,
        Func<string, string?> roleLocation,
        string sceneLocationId)
    {
        ArgumentNullException.ThrowIfNull(movements);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(roleLocation);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var present = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            if (string.Equals(roleLocation(pair.Value), sceneLocationId, StringComparison.Ordinal))
            {
                present.Add(pair.Key);
            }
        }

        var arrived = new SortedSet<string>(StringComparer.Ordinal);
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var movement in movements)
            {
                // Only a BOUND role can be brought into the scene. An effect may name a literal agent id instead of a
                // role (ResolveAgentReference supports it), and that movement is already applied by the committer; it
                // says nothing about the roles this beat stages, and there is no binding to project it onto.
                if (!bindings.ContainsKey(movement.Role))
                {
                    continue;
                }

                if (present.Contains(movement.Role))
                {
                    continue;
                }

                var brings = movement.Kind switch
                {
                    DeclaredMovementKind.ToLocation => string.Equals(movement.Target, sceneLocationId, StringComparison.Ordinal),
                    DeclaredMovementKind.ToRole => present.Contains(movement.Target),
                    _ => false,
                };

                if (!brings)
                {
                    continue;
                }

                present.Add(movement.Role);
                arrived.Add(movement.Role);
                changed = true;
            }
        }

        arrived.RemoveWhere(role => string.Equals(roleLocation(bindings[role]), sceneLocationId, StringComparison.Ordinal));
        return new List<string>(arrived);
    }

    private static void Read(string source, List<DeclaredMovement> movements)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        // A CEL source that does not parse is a catalog error the validator reports with the entry id; reading declared
        // movements simply has nothing to add until it does. Parsing is the same parser the executor uses, so a movement
        // read here is the movement that will commit.
        var expression = CelParser.Parse(source);
        if (expression is not CelCall call || call.Target is not CelIdentifier name)
        {
            return;
        }

        var effect = name.Name;
        if (!string.Equals(effect, "move", StringComparison.Ordinal)
            && !string.Equals(effect, "move_to", StringComparison.Ordinal))
        {
            return;
        }

        if (call.Arguments.Count < 2
            || call.Arguments[0].Value is not CelString role
            || call.Arguments[1].Value is not CelString target
            || string.IsNullOrWhiteSpace(role.Value)
            || string.IsNullOrWhiteSpace(target.Value))
        {
            return;
        }

        movements.Add(new DeclaredMovement(
            role.Value,
            string.Equals(effect, "move", StringComparison.Ordinal)
                ? DeclaredMovementKind.ToLocation
                : DeclaredMovementKind.ToRole,
            target.Value));
    }
}
