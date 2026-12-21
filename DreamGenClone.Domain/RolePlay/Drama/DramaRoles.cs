using System.Globalization;

namespace DreamGenClone.Domain.RolePlay.Drama;

/// <summary>
/// MULTIPLE OTHER MEN (2026-11-23, THEME-MODEL §4): the one place that knows the <b>other-man pool</b>.
/// <para>
/// <b>Why a helper and not a cast flag.</b> Before this slice a scenario had exactly one <c>other</c>-roled principal, so
/// every role comparison in the engine could be an exact string compare. The multiple-other model makes the other men a
/// POOL OF SCENARIO CHARACTERS, and the storylet slots are INDEXED: <c>other</c> is OtherMan 1, <c>other2</c> is OtherMan
/// 2, and so on in the scenario setup's cast order. The rule is:
/// <list type="bullet">
/// <item>a cast member whose role is <c>other</c> or <c>other&lt;n&gt;</c> belongs to the pool;</item>
/// <item>the binder assigns the Nth scenario other-man character to the Nth slot (<c>other</c>, <c>other2</c>, …) in cast
/// order — it does not let the first available suitor fill <c>other2</c>;</item>
/// <item>a one-other-man scenario leaves every <c>other2</c>+ slot unbound, so those beats are ineligible, not errors;</item>
/// <item><c>other2</c> is a SECOND DISTINCT pool slot: the binder never assigns one agent to two slots.</item>
/// </list>
/// A beat remains bound to the agents the binder chose (the plan's role bindings, the contract's display names and every
/// committed fact name those ids), so a fact staged for one suitor can never be read as the other's.
/// </para>
/// </summary>
public static class DramaRoles
{
    public const string Wife = "wife";
    public const string Husband = "husband";
    public const string Other = "other";

    /// <summary>
    /// The sex the ROLE declares: male for the husband and every other man (the pool), female for the wife, and
    /// <c>null</c> for a role that says nothing (a background extra). This is the ONE mapping: the verification surface
    /// (<see cref="Verification.BoundarySexes.OfRole"/>) and the prompt voice (<see cref="Director.AffectMood"/>) both
    /// read it, so a man can never be verified male and rendered female.
    /// <para>
    /// The meaning is pack data, not a guess: <c>role.husband</c> is "Primary husband or male partner role",
    /// <c>role.other-man</c> is "Third-party male role", <c>role.wife</c> is the wife role. A background extra's sex is
    /// deliberately unknown.
    /// </para>
    /// </summary>
    public static bool? SexOf(string? role)
        => role?.Trim().ToLowerInvariant() switch
        {
            Husband => true,
            Wife => false,
            _ => IsOtherMan(role?.Trim().ToLowerInvariant()) ? true : null,
        };

    /// <summary>The cast roles that belong to the pool: <c>other</c>, <c>other2</c>, <c>other3</c>, …</summary>
    public static bool IsOtherMan(string? role)
    {
        if (role is null || !role.StartsWith(Other, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = role[Other.Length..];
        if (suffix.Length == 0)
        {
            return true;
        }

        // The suffix must be a positive integer written without leading zeros: `other2` is a slot, `otherman` is not.
        if (suffix[0] == '0')
        {
            return false;
        }

        foreach (var character in suffix)
        {
            if (!char.IsAsciiDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when the slot and the cast role name the same pool (or the same exact role).</summary>
    public static bool SlotMatches(string? slot, string? castRole)
    {
        if (string.Equals(slot, castRole, StringComparison.Ordinal))
        {
            return true;
        }

        return IsOtherMan(slot) && IsOtherMan(castRole);
    }

    /// <summary>True when a cast can fill a storylet slot: an exact role or the other-man pool.</summary>
    public static bool CastFills(string? castRole, string? slot) => SlotMatches(slot, castRole);

    /// <summary>
    /// The first pool binding in a plan's role bindings (by pool slot order: <c>other</c>, <c>other2</c>, …), or null.
    /// The lookup form for the engine passes that only need "the other man of this beat": a beat bound to <c>other2</c>
    /// alone is still a beat with an other man, and no pass may silently read the wrong man's id.
    /// </summary>
    public static KeyValuePair<string, string>? OtherBinding(IReadOnlyDictionary<string, string>? bindings)
    {
        if (bindings is null || bindings.Count == 0)
        {
            return null;
        }

        KeyValuePair<string, string>? best = null;
        foreach (var pair in bindings)
        {
            if (!IsOtherMan(pair.Key))
            {
                continue;
            }

            if (best is null || PoolOrder(pair.Key) < PoolOrder(best.Value.Key))
            {
                best = pair;
            }
        }

        return best;
    }

    /// <summary>The other men a plan bound, in pool slot order (one entry per bound pool role).</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> OtherBindings(
        IReadOnlyDictionary<string, string>? bindings)
    {
        var result = new List<KeyValuePair<string, string>>(2);
        if (bindings is null)
        {
            return result;
        }

        foreach (var pair in bindings)
        {
            if (IsOtherMan(pair.Key))
            {
                result.Add(pair);
            }
        }

        result.Sort((left, right) => PoolOrder(left.Key).CompareTo(PoolOrder(right.Key)));
        return result;
    }

    /// <summary>The pool slot's ordinal: <c>other</c> = 1, <c>other2</c> = 2, <c>other3</c> = 3.</summary>
    public static int PoolOrder(string role)
    {
        if (string.Equals(role, Other, StringComparison.Ordinal))
        {
            return 1;
        }

        if (IsOtherMan(role)
            && int.TryParse(role[Other.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index;
        }

        return int.MaxValue;
    }

    /// <summary>
    /// The three pool slots a cast of three other men declares. The engine reads no fixed count; content may name
    /// <c>other3</c> the moment a scenario casts one.
    /// </summary>
    public static IReadOnlyList<string> PoolSlots(int castCount)
    {
        var truth = castCount < 1 ? 1 : castCount;
        var result = new List<string>(truth);
        for (var index = 1; index <= truth; index++)
        {
            result.Add(index == 1 ? Other : Other + index.ToString(CultureInfo.InvariantCulture));
        }

        return result;
    }
}
