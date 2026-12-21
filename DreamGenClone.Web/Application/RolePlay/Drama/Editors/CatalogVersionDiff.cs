using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Domain.RolePlay.Drama;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>B-170 T-S2-49: what happened to one payload field between two versions.</summary>
public enum CatalogChangeKind
{
    /// <summary>The field exists only in the newer document.</summary>
    Added,

    /// <summary>The field exists only in the older document.</summary>
    Removed,

    /// <summary>The field exists in both documents with a different value.</summary>
    Changed,
}

/// <summary>
/// B-170 T-S2-49: one per-field difference between two payload documents. <see cref="Path"/> uses the same dotted,
/// zero-based syntax as the editor descriptors (<c>cast[0].role</c>); <see cref="Before"/> and <see cref="After"/> hold
/// the canonical JSON text of the value, and are <c>null</c> when the field is absent from that document.
/// </summary>
public sealed record CatalogFieldChange(string Path, CatalogChangeKind Kind, string? Before, string? After);

/// <summary>
/// B-170 T-S2-49: a pure, deterministic diff of two catalog payload JSON documents. The documents are flattened to their
/// scalar leaves (empty objects and arrays are leaves too), so a change is reported per field rather than per row; a
/// field that only one document contains is <see cref="CatalogChangeKind.Added"/> or
/// <see cref="CatalogChangeKind.Removed"/>. Both documents must be JSON objects, because every catalog payload is one.
/// </summary>
public static class CatalogVersionDiff
{
    /// <summary>Compares <paramref name="beforeJson"/> with <paramref name="afterJson"/>, oldest path first.</summary>
    public static IReadOnlyList<CatalogFieldChange> Compare(string beforeJson, string afterJson)
    {
        ArgumentNullException.ThrowIfNull(beforeJson);
        ArgumentNullException.ThrowIfNull(afterJson);

        var before = Flatten(beforeJson, "before");
        var after = Flatten(afterJson, "after");

        var paths = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var path in before.Keys)
        {
            paths.Add(path);
        }

        foreach (var path in after.Keys)
        {
            paths.Add(path);
        }

        var changes = new List<CatalogFieldChange>();
        foreach (var path in paths)
        {
            var hadBefore = before.TryGetValue(path, out var oldValue);
            var hasAfter = after.TryGetValue(path, out var newValue);

            if (hadBefore && hasAfter)
            {
                if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                {
                    changes.Add(new CatalogFieldChange(path, CatalogChangeKind.Changed, oldValue, newValue));
                }

                continue;
            }

            if (hadBefore)
            {
                changes.Add(new CatalogFieldChange(path, CatalogChangeKind.Removed, oldValue, null));
            }
            else
            {
                changes.Add(new CatalogFieldChange(path, CatalogChangeKind.Added, null, newValue));
            }
        }

        return changes;
    }

    private static SortedDictionary<string, string> Flatten(string json, string document)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw Invalid(document, $"is not valid JSON: {ex.Message}");
        }

        if (root is not JsonObject payload)
        {
            throw Invalid(document, "must be a JSON object because every catalog payload is one.");
        }

        var leaves = new SortedDictionary<string, string>(StringComparer.Ordinal);
        FlattenObject(payload, string.Empty, leaves);
        return leaves;
    }

    private static void FlattenObject(JsonObject payload, string prefix, IDictionary<string, string> leaves)
    {
        foreach (var property in payload)
        {
            var path = prefix.Length == 0 ? property.Key : prefix + "." + property.Key;
            FlattenNode(property.Value, path, leaves);
        }
    }

    private static void FlattenNode(JsonNode? node, string path, IDictionary<string, string> leaves)
    {
        switch (node)
        {
            case null:
                leaves[path] = "null";
                return;
            case JsonObject nested when nested.Count > 0:
                FlattenObject(nested, path, leaves);
                return;
            case JsonArray array when array.Count > 0:
                for (var index = 0; index < array.Count; index++)
                {
                    var rowPath = path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                    FlattenNode(array[index], rowPath, leaves);
                }

                return;
            default:
                leaves[path] = node!.ToJsonString();
                return;
        }
    }

    private static DramaConfigurationException Invalid(string document, string reason)
        => new("DRAMA-CFG-002", $"Field='payload', Document='{document}': {reason}");
}
