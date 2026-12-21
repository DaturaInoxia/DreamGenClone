using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// GROUP SCENES (2026-11-23, THEME-MODEL §2 "Group is not a theme — it is a scene shape"): the one reader of a
/// <c>groupScene</c> beat's participant declaration and of its per-pair acts.
/// <para>
/// <b>What "three principals" means here.</b> A group beat declares <see cref="Storylet.GroupParticipants"/>: the roles
/// that are IN THE ROOM, in the order the contract names them (the wife first). The declaration is deliberately explicit
/// rather than inferred from "the beat has three rendering roles", because a beat can render three people without putting
/// them in one room (the cuckold exclusion renders the husband in the hall). A role that is bound and rendered but
/// deliberately outside the room is NOT a participant; it is a witness, and the beat's own must-include says where it is.
/// </para>
/// <para>
/// <b>The per-pair acts.</b> The pairs a group beat stages are read from its own <c>intimacy-step</c> effects — the
/// existing per-pair contact record. That is what makes "handle the positions and acts per participant pair" a
/// declaration the engine can read rather than a second authoring table: a pair whose contact the beat stages has an
/// <c>intimacy-step{a: roleA, b: roleB}</c>, and a pair it does not stage has none. The reader is shared by the contract
/// builder (which names every pair in the contract) and by the tests, so the two cannot drift.
/// </para>
/// </summary>
public static class GroupSceneRules
{
    /// <summary>The fact type whose per-pair instances declare the beat's pairwise acts.</summary>
    public const string PairFactType = "intimacy-step";

    /// <summary>True when the storylet declares a group beat.</summary>
    public static bool IsDeclared(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.GroupScene is true;
    }

    /// <summary>The declared participant roles, in declaration order (empty when the entry is not a group beat).</summary>
    public static IReadOnlyList<string> Participants(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (!IsDeclared(storylet) || storylet.GroupParticipants is not { Count: > 0 } participants)
        {
            return [];
        }

        return participants;
    }

    /// <summary>
    /// Every role-level fact expression the beat writes (its own effects and every outcome branch's effects).
    /// </summary>
    public static IEnumerable<string> Effects(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        foreach (var effect in storylet.Effects)
        {
            yield return effect;
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    yield return effect;
                }
            }
        }
    }

    /// <summary>
    /// The participant PAIRS whose act the beat stages, in first-appearance order, read from the beat's own
    /// <c>intimacy-step</c> effects. A pair is returned as the two role names in the order the effect wrote them. A
    /// group beat that stages a contact between three people (or none) still returns exactly the pairs its effects name;
    /// the contract's per-pair clauses are those pairs, never a cartesian product invented by the engine.
    /// </summary>
    public static IReadOnlyList<(string A, string B)> Pairs(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var pairs = new List<(string A, string B)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in Effects(storylet))
        {
            if (!TryPair(effect, out var a, out var b))
            {
                continue;
            }

            var key = string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
            if (seen.Add(key))
            {
                pairs.Add((a, b));
            }
        }

        return pairs;
    }

    private static bool TryPair(string effect, out string a, out string b)
    {
        a = string.Empty;
        b = string.Empty;
        if (string.IsNullOrWhiteSpace(effect)
            || CelParser.Parse(effect) is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
            || call.Arguments.Count < 2
            || call.Arguments[0].Value is not CelString type
            || !string.Equals(type.Value, PairFactType, StringComparison.Ordinal)
            || call.Arguments[1].Value is not CelObject args)
        {
            return false;
        }

        string? first = null;
        string? second = null;
        foreach (var field in args.Fields)
        {
            if (field.Value is not CelIdentifier role)
            {
                continue;
            }

            if (string.Equals(field.Name, "a", StringComparison.Ordinal))
            {
                first = role.Name;
            }
            else if (string.Equals(field.Name, "b", StringComparison.Ordinal))
            {
                second = role.Name;
            }
        }

        if (first is null || second is null || string.Equals(first, second, StringComparison.Ordinal))
        {
            return false;
        }

        a = first;
        b = second;
        return true;
    }
}
