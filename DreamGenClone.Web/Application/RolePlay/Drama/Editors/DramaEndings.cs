namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>One O-15 ending: the id a basin stores and the operator-facing label.</summary>
public sealed record DramaEndingChoice(string Id, string Label);

/// <summary>
/// B-170 EDITORS-S2 section 3.2 / ARCHITECTURE-V2 A-42 and O-15: the ending repertoire a basin maps to. It is a closed
/// operator repertoire, not catalog data, so the purpose-built ArcRecognizer editor names it here; the O-15 "surprise me"
/// outcome is the unnamed basin, not an entry in this list.
/// <para>
/// A stored ending outside this repertoire stays selectable (shown with its stored value) so an operator edit never
/// silently drops a value the payload already holds.
/// </para>
/// </summary>
public static class DramaEndings
{
    private static readonly IReadOnlyList<DramaEndingChoice> Endings =
    [
        new("ending.fling-ended", "The fling ends"),
        new("ending.caught-feelings", "He catches feelings"),
        new("ending.taken-away", "He tries to take her away"),
        new("ending.left-husband", "She leaves her husband for him"),
        new("ending.hidden-affair", "The affair stays hidden and ongoing"),
        new("ending.recommitted", "She recommits to the marriage"),
        new("ending.discovered", "Discovered and confronted"),
        new("ending.husband-pretends", "The husband discovers and pretends not to know"),
        new("ending.open-arrangement", "An open arrangement or hotwife marriage"),
        new("ending.husband-joins", "The husband joins in"),
        new("ending.revenge-affair", "The husband has a revenge affair"),
        new("ending.marriage-ended", "The marriage ends"),
    ];

    /// <summary>The O-15 endings in repertoire order.</summary>
    public static IReadOnlyList<DramaEndingChoice> All => Endings;

    /// <summary>The label of a known ending id, or <c>null</c> when the id is outside the repertoire.</summary>
    public static string? KnownLabel(string? endingId)
    {
        if (endingId is null)
        {
            return null;
        }

        foreach (var ending in Endings)
        {
            if (string.Equals(ending.Id, endingId, StringComparison.Ordinal))
            {
                return ending.Label;
            }
        }

        return null;
    }
}
