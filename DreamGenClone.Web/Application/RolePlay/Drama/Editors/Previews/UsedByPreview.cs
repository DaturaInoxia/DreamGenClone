using System.Text.Json.Nodes;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// One entry that references the target, and the field of that entry which references it (EDITORS-S2 section 3 row 5).
/// <see cref="Label"/> is the referencing entry's title, never its id.
/// </summary>
public sealed record UsedByReference(
    string Kind,
    string EntryId,
    string Label,
    string Scope,
    string Field,
    string MatchedTerm);

/// <summary>
/// Every entry of the snapshot that references the target entry or path. An empty list is a normal result (nothing
/// references it yet).
/// </summary>
public sealed record UsedByResult(
    string TargetKind,
    string TargetEntryId,
    string TargetLabel,
    IReadOnlyList<UsedByReference> References);

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 5: "every entry that references this entry or path (for dimensions, fact
/// types, tags, presets)". It scans the snapshot's stored payloads, so what it reports is exactly what the catalog holds.
/// <para>
/// A reference is either an exact stored value (a picker writes the entry id: <c>tempo</c>, <c>recognizerId</c>,
/// <c>presetId</c>, <c>factTypeId</c>, a picker list, a dimension <c>path</c>) or, for the kinds whose references live
/// inside CEL and text (dimensions, fact types, role definitions, vocabulary tags), a whole-word mention of the path,
/// fact type, role, or vocabulary key. The search is not fuzzy: a substring inside a longer identifier is not a
/// reference. A target that is not in the snapshot is a <c>DRAMA-CFG-001</c>; an ambiguous one is
/// <c>DRAMA-CFG-002</c>.
/// </para>
/// </summary>
public sealed class UsedByPreview
{
    /// <summary>The kinds whose references are author-written text (CEL source, prose, tags) rather than a picker id.</summary>
    private static readonly IReadOnlySet<string> TextuallyReferencedKinds = new HashSet<string>(StringComparer.Ordinal)
    {
        CatalogKinds.DimensionDefinition,
        CatalogKinds.FactType,
        CatalogKinds.RoleDefinition,
        CatalogKinds.Vocabulary,
    };

    public UsedByResult Run(DramaPreviewSnapshot snapshot, string kind, string entryId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);

        var target = RequireEntry(snapshot, kind, entryId);
        var terms = TargetTerms(target);
        var scanText = TextuallyReferencedKinds.Contains(kind);

        var references = new List<UsedByReference>();
        foreach (var entry in snapshot.Entries)
        {
            if (string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            var node = JsonNode.Parse(entry.PayloadJson);
            if (node is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{entry.Kind}', EntryId='{entry.EntryId}': the stored payload is not readable JSON.");
            }

            var matches = new List<(string Field, string Term)>();
            Scan(node, string.Empty, terms, scanText, matches);

            foreach (var match in matches)
            {
                references.Add(new UsedByReference(
                    entry.Kind,
                    entry.EntryId,
                    entry.Title,
                    entry.Scope,
                    match.Field,
                    match.Term));
            }
        }

        references.Sort((left, right) =>
        {
            var kindOrder = string.CompareOrdinal(left.Kind, right.Kind);
            if (kindOrder != 0)
            {
                return kindOrder;
            }

            var labelOrder = string.CompareOrdinal(left.Label, right.Label);
            return labelOrder != 0 ? labelOrder : string.CompareOrdinal(left.Field, right.Field);
        });

        return new UsedByResult(kind, entryId, target.Title, references);
    }

    private static DramaPreviewEntry RequireEntry(DramaPreviewSnapshot snapshot, string kind, string entryId)
    {
        DramaPreviewEntry? found = null;
        foreach (var entry in snapshot.Entries)
        {
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            if (found is not null && !string.Equals(found.Scope, entry.Scope, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{kind}', EntryId='{entryId}': the snapshot holds more than one entry for it; choose a scope first.");
            }

            found = entry;
        }

        if (found is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{kind}', EntryId='{entryId}'.");
        }

        return found;
    }

    /// <summary>
    /// The values that count as a reference to the target: its entry id, plus the payload property other entries actually
    /// name for the textual kinds (a dimension path, a role id, every vocabulary key).
    /// </summary>
    private static IReadOnlyList<string> TargetTerms(DramaPreviewEntry target)
    {
        var terms = new SortedSet<string>(StringComparer.Ordinal) { target.EntryId };

        switch (target.Kind)
        {
            case CatalogKinds.DimensionDefinition:
            {
                var payload = Parse<DimensionDefinition>(target);
                terms.Add(payload.Path);
                break;
            }

            case CatalogKinds.RoleDefinition:
            {
                var payload = Parse<RoleDefinition>(target);
                terms.Add(payload.RoleId);
                break;
            }

            case CatalogKinds.Vocabulary:
            {
                var payload = Parse<Vocabulary>(target);
                foreach (var entry in payload.Entries)
                {
                    terms.Add(entry.Key);
                }

                break;
            }
        }

        return new List<string>(terms);
    }

    private static T Parse<T>(DramaPreviewEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{entry.Kind}', EntryId='{entry.EntryId}': the payload is not a {typeof(T).Name}.");
    }

    private static void Scan(
        JsonNode? node,
        string path,
        IReadOnlyList<string> terms,
        bool scanText,
        List<(string Field, string Term)> matches)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var pair in obj)
                {
                    Scan(pair.Value, path.Length == 0 ? pair.Key : path + "." + pair.Key, terms, scanText, matches);
                }

                break;

            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    Scan(array[index], path + "[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]", terms, scanText, matches);
                }

                break;

            case JsonValue value:
                if (!value.TryGetValue<string>(out var text) || text is null)
                {
                    return;
                }

                foreach (var term in terms)
                {
                    if (string.Equals(text, term, StringComparison.Ordinal))
                    {
                        matches.Add((path, term));
                        return;
                    }

                    if (scanText && Mentions(text, term))
                    {
                        matches.Add((path, term));
                        return;
                    }
                }

                break;
        }
    }

    /// <summary>
    /// A whole-token mention: the term must not be glued to a longer identifier on either side, so
    /// <c>need.attention</c> matches <c>agent(wife).need.attention</c> but not <c>need.attentionSpan</c>.
    /// </summary>
    private static bool Mentions(string text, string term)
    {
        var index = text.IndexOf(term, StringComparison.Ordinal);
        while (index >= 0)
        {
            var before = index == 0 ? ' ' : text[index - 1];
            var afterIndex = index + term.Length;
            var after = afterIndex >= text.Length ? ' ' : text[afterIndex];
            if (!IsIdentifierChar(before) && !IsIdentifierChar(after))
            {
                return true;
            }

            index = text.IndexOf(term, index + 1, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsIdentifierChar(char character)
        => char.IsLetterOrDigit(character) || character is '_' or '.' or '-';
}
