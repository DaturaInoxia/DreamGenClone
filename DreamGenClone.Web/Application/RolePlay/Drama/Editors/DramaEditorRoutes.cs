namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// The routes the catalog browser links to (B-170 EDITORS-S2 section 2). The pages that own them are T-S2-53; keeping the
/// paths here means the browser and the editor cannot disagree about a link.
/// </summary>
public static class DramaEditorRoutes
{
    /// <summary>The catalog page.</summary>
    public const string Catalog = "/drama/catalog";

    /// <summary>
    /// The entry id segment the browser uses for "new from template". The entry page owns it as a route value, so the
    /// new-entry document is deep-linkable exactly like an existing entry.
    /// </summary>
    public const string NewEntrySegment = "new";

    /// <summary>The catalog page filtered to one kind.</summary>
    public static string CatalogForKind(string kind)
        => Catalog + "/" + Uri.EscapeDataString(kind);

    /// <summary>One entry in the guided editor.</summary>
    public static string Entry(string kind, string entryId)
        => CatalogForKind(kind) + "/" + Uri.EscapeDataString(entryId);

    /// <summary>A new entry started from a seeded template.</summary>
    public static string NewFromTemplate(string kind, string templateEntryId)
        => CatalogForKind(kind) + "/" + NewEntrySegment + "?template=" + Uri.EscapeDataString(templateEntryId);
}
