using DreamGenClone.Application.RolePlay.Drama;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// The search and ordering the catalog browser applies after the store's kind/scope/status query. Kept pure so the
/// browser component has no untested filtering logic and the order is deterministic (ordinal title, then entry id).
/// </summary>
public static class DramaCatalogFilter
{
    /// <summary>
    /// Filters by title or description (case-insensitive substring) and orders by title then entry id, both ordinal.
    /// </summary>
    public static IReadOnlyList<DramaCatalogEntry> Apply(IReadOnlyList<DramaCatalogEntry> entries, string search)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(search);

        var needle = search.Trim();
        var results = new List<DramaCatalogEntry>(entries.Count);
        foreach (var entry in entries)
        {
            if (needle.Length > 0 && !Matches(entry, needle))
            {
                continue;
            }

            results.Add(entry);
        }

        results.Sort(Compare);
        return results;
    }

    private static bool Matches(DramaCatalogEntry entry, string needle)
        => entry.Title.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
            || entry.Description.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    private static int Compare(DramaCatalogEntry left, DramaCatalogEntry right)
    {
        var byTitle = string.Compare(left.Title, right.Title, StringComparison.Ordinal);
        if (byTitle != 0)
        {
            return byTitle;
        }

        return string.Compare(left.EntryId, right.EntryId, StringComparison.Ordinal);
    }
}
