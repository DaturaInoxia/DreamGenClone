using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-49: the validated outcome of reading one markdown entry file. <see cref="Current"/> is the version the
/// file was diffed against (<c>null</c> when the entry does not exist yet); <see cref="Candidate"/> is the entry that
/// <see cref="MarkdownPackIo.ApplyAsync"/> writes as a new version; <see cref="Changes"/> is the field-level diff the
/// operator sees before confirming. Nothing is written until <see cref="MarkdownPackIo.ApplyAsync"/> runs.
/// </summary>
public sealed record CatalogImportPlan(
    DramaCatalogEntry? Current,
    DramaCatalogEntry Candidate,
    IReadOnlyList<CatalogFieldChange> Changes)
{
    /// <summary>True when the scope has no version of this entry yet, so saving creates version 1.</summary>
    public bool IsNewEntry => Current is null;
}

/// <summary>
/// B-170 T-S2-49 / DATA-MODEL section 10: export and import of one catalog entry in the content-pack markdown format.
/// Export writes the canonical file layout through <see cref="ContentPackFormat.WriteEntry"/>. Import parses through
/// <see cref="ContentPackFormat.ReadEntry"/>, then validates the payload twice — the per-kind
/// <see cref="PayloadSchemaValidator"/> and the cross-entry <see cref="CatalogValidator"/> over the catalog visible in the
/// import scope — and returns the per-field diff against the current version. Saving appends a new version; the current
/// version is never overwritten.
/// </summary>
public static class MarkdownPackIo
{
    private const string GlobalScope = "Global";

    /// <summary>Renders one catalog entry as a content-pack markdown file (front matter + description + source + payload).</summary>
    public static string Export(DramaCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var source = SourceText(entry.SourceJson);
        var packEntry = new ContentPackEntry(
            entry.Kind,
            entry.EntryId,
            entry.Scope,
            entry.Title,
            entry.Description,
            source,
            entry.PayloadJson);
        return ContentPackFormat.WriteEntry(packEntry);
    }

    /// <summary>
    /// Parses and validates <paramref name="markdownText"/> for the catalog entry this editor owns
    /// (<paramref name="kind"/>, <paramref name="entryId"/>, <paramref name="scope"/>), and diffs the payload against
    /// that entry's current version. Every failure is a named <see cref="DramaConfigurationException"/> and writes
    /// nothing.
    /// </summary>
    public static async Task<CatalogImportPlan> ReadAsync(
        IDramaCatalogStore store,
        string kind,
        string entryId,
        string scope,
        string markdownText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(markdownText);
        RequireNonEmpty(kind, "kind");
        RequireNonEmpty(entryId, "entryId");
        RequireNonEmpty(scope, "scope");

        var parsed = ContentPackFormat.ReadEntry(markdownText);
        RequireIdentity(parsed, kind, entryId, scope);

        var current = await FindCurrentAsync(store, kind, entryId, scope, cancellationToken);

        var typed = PayloadSchemaValidator.Validate(parsed.Kind, parsed.EntryId, parsed.PayloadJson);
        var canonicalJson = JsonSerializer.Serialize(typed, typed.GetType(), DramaJson.Options);
        var sourceJson = parsed.SourceJson;

        var catalog = await LoadCatalogAsync(store, scope, cancellationToken);
        var validationEntries = new List<CatalogEntryPayload>(catalog.Count + 1);
        foreach (var entry in catalog)
        {
            var sameEntry = string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal);
            if (!sameEntry)
            {
                validationEntries.Add(entry);
            }
        }

        validationEntries.Add(new CatalogEntryPayload(kind, entryId, sourceJson, typed));
        CatalogValidator.Validate(validationEntries);

        // EditAsync recomputes the version; the candidate carries the current version purely as its base (0 = unsaved).
        var baseVersion = 0;
        if (current is not null)
        {
            baseVersion = current.Version;
        }

        var candidate = new DramaCatalogEntry(
            kind,
            entryId,
            baseVersion,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            parsed.Title,
            parsed.Description,
            sourceJson,
            canonicalJson,
            ContentPackFormat.Sha256Hex(canonicalJson),
            DateTime.UtcNow,
            "operator");

        var beforeJson = "{}";
        if (current is not null)
        {
            beforeJson = current.PayloadJson;
        }

        var changes = CatalogVersionDiff.Compare(beforeJson, canonicalJson);
        return new CatalogImportPlan(current, candidate, changes);
    }

    /// <summary>
    /// Writes a validated import plan as a new immutable version through <see cref="IDramaCatalogStore.EditAsync"/>.
    /// The store computes the next version number and records origin <c>Operator</c>; nothing is deleted.
    /// </summary>
    public static async Task<DramaCatalogEntry> ApplyAsync(
        IDramaCatalogStore store,
        CatalogImportPlan plan,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(plan);

        return await store.EditAsync(plan.Candidate, cancellationToken);
    }

    private static async Task<DramaCatalogEntry?> FindCurrentAsync(
        IDramaCatalogStore store,
        string kind,
        string entryId,
        string scope,
        CancellationToken cancellationToken)
    {
        var entries = await store.QueryAsync(kind, scope, null, cancellationToken);
        foreach (var entry in entries)
        {
            if (string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>
    /// The active entries visible in <paramref name="scope"/> for every Drama kind: the global entry of an id unless the
    /// scenario scope overrides it (A-20), exactly as the resolver chooses one entry at runtime.
    /// </summary>
    private static async Task<List<CatalogEntryPayload>> LoadCatalogAsync(
        IDramaCatalogStore store,
        string scope,
        CancellationToken cancellationToken)
    {
        var entries = new List<CatalogEntryPayload>();
        foreach (var kind in DramaKindDescriptors.All.Keys)
        {
            var visible = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
            foreach (var entry in await store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken))
            {
                visible[entry.EntryId] = entry;
            }

            if (!string.Equals(scope, GlobalScope, StringComparison.Ordinal))
            {
                foreach (var entry in await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
                {
                    visible[entry.EntryId] = entry;
                }
            }

            foreach (var entry in visible.Values)
            {
                var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
                entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
            }
        }

        return entries;
    }

    private static string SourceText(string sourceJson)
    {
        if (string.IsNullOrWhiteSpace(sourceJson))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='sourceJson': the entry has no provenance and cannot be exported in the content-pack format.");
        }

        List<SourceItem>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<SourceItem>>(sourceJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='sourceJson': is not a provenance array: {ex.Message}");
        }

        if (items is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='sourceJson': must be a JSON array of provenance items.");
        }

        return ContentPackFormat.FormatSourceList(items);
    }

    private static void RequireIdentity(ContentPackEntry parsed, string kind, string entryId, string scope)
    {
        if (!string.Equals(parsed.Kind, kind, StringComparison.Ordinal))
        {
            throw Mismatch("kind", parsed.Kind, kind);
        }

        if (!string.Equals(parsed.EntryId, entryId, StringComparison.Ordinal))
        {
            throw Mismatch("entryId", parsed.EntryId, entryId);
        }

        if (!string.Equals(parsed.Scope, scope, StringComparison.Ordinal))
        {
            throw Mismatch("scope", parsed.Scope, scope);
        }
    }

    private static DramaConfigurationException Mismatch(string field, string imported, string edited)
        => new(
            "DRAMA-CFG-002",
            $"Field='{field}': the imported entry declares '{imported}' but this editor edits '{edited}'.");

    private static void RequireNonEmpty(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='{field}': a non-empty value is required to import a markdown entry.");
        }
    }
}
