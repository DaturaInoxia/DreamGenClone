using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-521: THE FACADE ENCOUNTER'S ROOM COVER IS STATE. A facade contact act is allowed by the room-cover reading
/// (<see cref="RoomGraph.ReadFacadeForAudience"/>), but that reading is a description of the room, not a committed
/// cover fact. The facade-only beats (publicfacade.*, facade.almost-seen, ...) read <c>cover</c>/<c>cover-change</c> and
/// were therefore blocked even while the act was legal. When the act OPENS the facade encounter, this writes the cover
/// it used into the same journal: the room cover kind, the cover-change, and the pair's concealment. It runs once, only
/// on the opening beat, only after the act landed, and only when the pair is not already under a cover. It never
/// reclassifies the encounter: the encounter kind is still the one the frame resolved.
/// </summary>
public static class FacadeCover
{
    public const string CoverFactType = "cover";

    public const string CoverChangeFactType = "cover-change";

    public const string TakenHow = "taken";

    /// <summary>
    /// D-523: a room cover used by a facade act is NOT the pair's brief cover. The normal <c>cover</c> fact is the
    /// Brief-scene marker (<c>ActSituationDerivation</c> derives Brief from any cover in force); the facade bridge marks
    /// its cover with this scope so the scene-kind derivation keeps the open encounter's kind, while concealment and the
    /// facade beats still read the cover. The ordinary pair-cover beats write no scope and keep their Brief meaning.
    /// </summary>
    public const string ScopeArg = "scope";

    public const string FacadeScope = "facade";

    /// <summary>The concealment the authored cover-taking beats set for a lap/lower-body cover.</summary>
    public const decimal ConcealmentOnTake = 50m;

    /// <summary>
    /// The engine effects the opening facade beat commits. Empty when this beat does not open a facade contact
    /// encounter, did not land, has no authored facade sightline, or the pair already has a cover in force.
    /// </summary>
    public static IReadOnlyList<string> Effects(
        IReadOnlyDictionary<string, string> bindings,
        RoomSightline? sightline,
        int sceneNumber,
        bool opensScene,
        bool actLanded,
        bool facadeContactAct,
        IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(facts);

        if (!opensScene || !actLanded || !facadeContactAct || sightline is null)
        {
            return [];
        }

        if (sceneNumber < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The opening facade beat has no scene number (got {sceneNumber}); the cover-change cannot be recorded.");
        }

        if (string.IsNullOrWhiteSpace(sightline.ZoneKind))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "The facade sightline has no cover-zone kind; the opening facade act cannot record the cover it used.");
        }

        if (!TryPair(bindings, out var wife, out var other))
        {
            return [];
        }

        if (HasCoverInForce(facts, wife, other))
        {
            return [];
        }

        var kind = Escape(sightline.ZoneKind);
        return
        [
            $"fact('{CoverFactType}', {{a: wife, b: other, kind: '{kind}', {ScopeArg}: '{FacadeScope}'}}, channel: 'Private')",
            $"fact('{CoverChangeFactType}', {{a: wife, b: other, to: '{kind}', how: '{TakenHow}', scene: {sceneNumber}, {ScopeArg}: '{FacadeScope}'}}, channel: 'Public')",
            $"set(dyad(wife, other).concealment, {ConcealmentOnTake.ToString(CultureInfo.InvariantCulture)})",
        ];
    }

    /// <summary>
    /// D-523: true when the newest cover in force for the pair is a facade-scoped room cover. The scene-kind derivation
    /// must ignore that cover for the Brief precedence; the concealment and the facade-only beats still read it.
    /// </summary>
    public static bool IsFacadeScopedCover(IReadOnlyList<Fact> facts, string wife, string other)
    {
        ArgumentNullException.ThrowIfNull(facts);

        for (var index = facts.Count - 1; index >= 0; index--)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, CoverFactType, StringComparison.Ordinal)
                || !TryPairArgs(fact, wife, other))
            {
                continue;
            }

            if (fact.Args.TryGetValue("kind", out var kind)
                && kind is string kindText
                && string.Equals(kindText, ConcealmentState.NoCover, StringComparison.Ordinal))
            {
                return false;
            }

            return fact.Args.TryGetValue(ScopeArg, out var scope)
                && scope is string scopeText
                && string.Equals(scopeText, FacadeScope, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool TryPairArgs(Fact fact, string wife, string other)
        => fact.Args.TryGetValue("a", out var a) && a is string first
            && fact.Args.TryGetValue("b", out var b) && b is string second
            && ((string.Equals(first, wife, StringComparison.Ordinal) && string.Equals(second, other, StringComparison.Ordinal))
                || (string.Equals(first, other, StringComparison.Ordinal) && string.Equals(second, wife, StringComparison.Ordinal)));

    private static bool HasCoverInForce(IReadOnlyList<Fact> facts, string wife, string other)
    {
        var concealment = ConcealmentState.InForce(facts);
        foreach (var record in concealment.Records)
        {
            if (!string.Equals(record.FactTypeId, CoverFactType, StringComparison.Ordinal)
                || string.Equals(record.Cover, ConcealmentState.NoCover, StringComparison.Ordinal))
            {
                continue;
            }

            if (record.Agents.Contains(wife, StringComparer.Ordinal)
                && record.Agents.Contains(other, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryPair(
        IReadOnlyDictionary<string, string> bindings,
        out string wife,
        out string other)
    {
        wife = string.Empty;
        other = string.Empty;

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId) || string.IsNullOrWhiteSpace(wifeId))
        {
            return false;
        }

        var others = DramaRoles.OtherBindings(bindings);
        if (others.Count == 0)
        {
            return false;
        }

        wife = wifeId;
        other = others[0].Value;
        return true;
    }

    /// <summary>
    /// The CEL effect strings carry the cover kind as a single-quoted literal. The lexer has no escapes, so an
    /// apostrophe would silently truncate the effect; the authored zone kind must not contain one. This is a
    /// configuration failure, never a guessed replacement.
    /// </summary>
    private static string Escape(string value)
    {
        if (value.IndexOf('\'') >= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The facade cover kind \"{value}\" contains a single quote, which the CEL effect syntax cannot carry.");
        }

        return value;
    }
}
