using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The four states of what the husband knows about the wife's encounter (operator, 2026-12-03 — the knowledge coupling).
/// <list type="bullet">
/// <item><c>unaware</c> — he does not know; the scene is discovery risk.</item>
/// <item><c>secret</c> — he knows and she does not know he knows; the scene is dramatic irony.</item>
/// <item><c>mutual</c> — both know and both pretend; the scene is the performance.</item>
/// <item><c>open</c> — both know and it is acknowledged; the scene is what it means.</item>
/// </list>
/// </summary>
public enum KnowledgeState
{
    Unaware,
    Secret,
    Mutual,
    Open,
}

/// <summary>
/// RULING 1C (operator, 2026-12-03): the knowledge state is DERIVED from the facts the pack already writes, plus one new
/// fact for <c>mutual</c>. There is no knowledge state store, no default and no guessing: a fact set always resolves to
/// exactly one of the four.
/// <para>
/// Precedence is the design's: <c>open</c> (an acknowledged arrangement) outranks <c>mutual</c> (both pretending),
/// which outranks <c>secret</c> (he knows, she does not know he knows), which outranks <c>unaware</c>. A contradictory
/// journal (<c>accepted</c> beside <c>hides-knows</c>) therefore resolves to the acknowledged state — the later, larger
/// fact wins — and the precedence table is what the test pins.
/// </para>
/// </summary>
public static class SituationKnowledge
{
    /// <summary>The acknowledgment facts the pack already writes (the acceptance ladder's end).</summary>
    public const string Accepted = "accepted";

    /// <summary>The wife knows he knows and wants it (written by <c>humiliate.admit-it</c>).</summary>
    public const string EncouragementKnown = "encouragement-known";

    /// <summary>The one fact the derivation needs that does not exist yet: both know, both pretend.</summary>
    public const string MutualPretense = "mutual-pretense";

    /// <summary>He knows, she has no way to know he knows (engine-written by the acceptance ladder).</summary>
    public const string KnowsSheDoesNot = "knows-she-does-not";

    /// <summary>He knows and conceals it from her (the pretence fact, with its own influence belief).</summary>
    public const string HidesKnows = "hides-knows";

    /// <summary>The knowledge state for the pair, by the precedence table.</summary>
    /// <param name="facts">The committed facts to read; null is a programming error, not "unaware".</param>
    /// <param name="husbandId">The husband's agent id.</param>
    /// <param name="wifeId">The wife's agent id.</param>
    public static KnowledgeState Of(IReadOnlyList<Fact> facts, string husbandId, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);

        if (HasPair(facts, Accepted, husbandId, wifeId)
            || HasPair(facts, EncouragementKnown, husbandId, wifeId))
        {
            return KnowledgeState.Open;
        }

        if (HasPair(facts, MutualPretense, husbandId, wifeId))
        {
            return KnowledgeState.Mutual;
        }

        if (HasPair(facts, KnowsSheDoesNot, husbandId, wifeId)
            || HasPair(facts, HidesKnows, husbandId, wifeId))
        {
            return KnowledgeState.Secret;
        }

        return KnowledgeState.Unaware;
    }

    /// <summary>True when a fact of this type names the pair in either argument order and is true.</summary>
    private static bool HasPair(IReadOnlyList<Fact> facts, string factType, string husbandId, string wifeId)
    {
        foreach (var fact in facts)
        {
            if (!fact.Truth || !string.Equals(fact.FactTypeId, factType, StringComparison.Ordinal))
            {
                continue;
            }

            var a = Text(fact, "a");
            var b = Text(fact, "b");
            if ((string.Equals(a, husbandId, StringComparison.Ordinal) && string.Equals(b, wifeId, StringComparison.Ordinal))
                || (string.Equals(a, wifeId, StringComparison.Ordinal) && string.Equals(b, husbandId, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static string? Text(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) ? value as string : null;
}
