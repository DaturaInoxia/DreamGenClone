namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// The agent-to-spouse view of the session's couples, for readers that need the person a character is married to
/// without a full state view. The contract builder uses it to name the husband or wife who might notice a withdrawal
/// (<c>wife.keep-distance</c>): the marriage is the dramatic relation the perception belongs to, while the storylet's
/// other principal is only the person the action is directed at.
/// </summary>
public static class Spouses
{
    /// <summary>One entry per couple member, mapping each spouse to the other. The first couple wins if an agent is
    /// (invalidly) in more than one, so the map stays deterministic instead of throwing inside a render.</summary>
    public static IReadOnlyDictionary<string, string> Map(IEnumerable<CoupleRuntime> couples)
    {
        ArgumentNullException.ThrowIfNull(couples);
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var couple in couples)
        {
            map.TryAdd(couple.A, couple.B);
            map.TryAdd(couple.B, couple.A);
        }

        return map;
    }

    /// <summary>The same view over the state's keyed couples.</summary>
    public static IReadOnlyDictionary<string, string> Map(IReadOnlyDictionary<string, CoupleRuntime> couples)
    {
        ArgumentNullException.ThrowIfNull(couples);
        return Map(couples.Values);
    }
}
