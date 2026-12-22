using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// The mutable document a guided editor renders. Values are read and written through descriptor paths against the
/// payload's JSON tree, so a component never knows a kind's shape: the descriptor decides which renderer a field gets.
/// Saving validates the payload first and writes a new immutable version through <see cref="IDramaCatalogStore"/>.
/// </summary>
public sealed class DramaEditorModel
{
    private DramaCatalogEntry _baseEntry;
    private readonly JsonObject _payload;
    private readonly Dictionary<string, string> _invalidIntegerInputs = new(StringComparer.Ordinal);

    private DramaEditorModel(
        DramaKindDescriptor descriptor,
        DramaCatalogEntry baseEntry,
        JsonObject payload,
        string entryId,
        string scope,
        string title,
        string description)
    {
        Descriptor = descriptor;
        _baseEntry = baseEntry;
        _payload = payload;
        EntryId = entryId;
        Scope = scope;
        Title = title;
        Description = description;
        OriginalEntry = baseEntry;
    }

    /// <summary>The kind descriptor this document is edited through.</summary>
    public DramaKindDescriptor Descriptor { get; }

    /// <summary>The catalog kind being edited.</summary>
    public string Kind => Descriptor.Kind;

    /// <summary>The entry id being edited, or the id typed for a new entry.</summary>
    public string EntryId { get; set; }

    /// <summary>The scope the saved version belongs to (<c>Global</c> or <c>Scenario:&lt;id&gt;</c>).</summary>
    public string Scope { get; set; }

    /// <summary>The entry's title, shown in the browser and pickers.</summary>
    public string Title { get; set; }

    /// <summary>The entry's plain-language runtime effect (I-17).</summary>
    public string Description { get; set; }

    /// <summary>The provenance of the underlying content, carried across operator edits unchanged.</summary>
    public string SourceJson => _baseEntry.SourceJson;

    /// <summary>The loaded entry, or the template a new entry was started from.</summary>
    public DramaCatalogEntry OriginalEntry { get; private set; }

    /// <summary>True when this document has never been saved (it was started from a template).</summary>
    public bool IsNew { get; private set; }

    /// <summary>The current version; a new entry has no version yet.</summary>
    public int? CurrentVersion => IsNew ? null : _baseEntry.Version;

    /// <summary>The payload as the editor currently holds it.</summary>
    public string PayloadJson => _payload.ToJsonString(DramaJson.Options);

    /// <summary>Starts editing the current version of an existing catalog entry.</summary>
    public static DramaEditorModel ForExisting(DramaKindDescriptor descriptor, DramaCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(entry);
        RequireKind(descriptor, entry.Kind);
        var payload = ParsePayload(entry.PayloadJson, descriptor.Kind, entry.EntryId);
        return new DramaEditorModel(descriptor, entry, payload, entry.EntryId, entry.Scope, entry.Title, entry.Description);
    }

    /// <summary>
    /// Starts a new entry from a seeded template. The template must be Active and belong to the descriptor's kind; its
    /// payload and provenance are copied, the entry id starts empty, and saving writes version 1 through the store.
    /// </summary>
    public static DramaEditorModel ForNew(DramaKindDescriptor descriptor, DramaCatalogEntry template, string scope)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(template);
        RequireKind(descriptor, template.Kind);
        if (template.Status != DramaCatalogStatus.Active)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{descriptor.Kind}', EntryId='{template.EntryId}': the template entry is {template.Status} and cannot start a new entry.");
        }

        var payload = ParsePayload(template.PayloadJson, descriptor.Kind, template.EntryId);
        return new DramaEditorModel(descriptor, template, payload, string.Empty, scope, template.Title, template.Description)
        {
            IsNew = true,
        };
    }

    /// <summary>Validates the entry metadata and the payload, returning the typed payload.</summary>
    public object Validate()
    {
        RequireMetadata();
        foreach (var field in Descriptor.Sections.SelectMany(section => section.Fields).Where(field => field.IsInteger))
        {
            if (!_invalidIntegerInputs.ContainsKey(field.JsonPath)
                && !TryGetNode(DramaFieldPath.Root(field.JsonPath), out _))
                continue;

            var error = IntegerError(field, field.JsonPath);
            if (error is not null)
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002", $"Kind='{Kind}', EntryId='{EntryId}', Field='{field.JsonPath}': {error}");
        }
        return PayloadSchemaValidator.Validate(Kind, EntryId, PayloadJson);
    }

    /// <summary>
    /// Validates first, then writes a new immutable version (the store recomputes every versioning column and records
    /// the edit as <see cref="DramaCatalogOrigin.Operator"/>). Source provenance is preserved.
    /// </summary>
    public async Task<DramaCatalogEntry> SaveAsync(IDramaCatalogStore store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var validated = Validate();
        var canonical = JsonSerializer.Serialize(validated, validated.GetType(), DramaJson.Options);
        var candidate = _baseEntry with
        {
            Kind = Kind,
            EntryId = EntryId,
            Scope = Scope,
            Title = Title,
            Description = Description,
            PayloadJson = canonical,
            PayloadHash = ContentPackFormat.Sha256Hex(canonical),
        };

        var saved = await store.EditAsync(candidate, cancellationToken);
        _baseEntry = saved;
        OriginalEntry = saved;
        IsNew = false;
        return saved;
    }

    /// <summary>Reads a scalar as text. Objects and arrays render as their JSON so a union-shaped value stays editable.</summary>
    public string GetText(string path)
    {
        if (!TryGetNode(path, out var node))
        {
            return string.Empty;
        }

        if (node is JsonValue value)
        {
            if (value.TryGetValue<string>(out var text) && text is not null)
            {
                return text;
            }

            return node.ToJsonString();
        }

        return node!.ToJsonString();
    }

    /// <summary>Writes a scalar. An empty value removes the field, so required-field validation names it.</summary>
    public void SetText(string path, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0)
        {
            Clear(path);
            return;
        }

        SetValue(path, JsonValue.Create(value)!);
    }

    /// <summary>Reads a number for display in invariant form, or an empty string when the field is absent.</summary>
    public string GetNumberText(string path)
    {
        if (_invalidIntegerInputs.TryGetValue(path, out var input))
            return input;

        if (!TryGetNode(path, out var node))
        {
            return string.Empty;
        }

        return node!.ToJsonString();
    }

    /// <summary>Writes a decimal number.</summary>
    public void SetNumber(string path, decimal value)
    {
        _invalidIntegerInputs.Remove(path);
        SetValue(path, JsonValue.Create(value)!);
    }

    /// <summary>Retains invalid integer input so it cannot silently save the previous value.</summary>
    public void SetIntegerInput(string path, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Clear(path);
            return;
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            _invalidIntegerInputs.Remove(path);
            SetValue(path, JsonValue.Create(value)!);
        }
        else
        {
            _invalidIntegerInputs[path] = text;
        }
    }

    public string? IntegerError(DramaFieldDescriptor field, string path)
    {
        if (_invalidIntegerInputs.ContainsKey(path))
            return "must be a 32-bit integer.";
        if (!TryGetNode(path, out var node))
            return field.Required ? "is required." : null;
        if (!int.TryParse(node!.ToJsonString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            return "must be a 32-bit integer.";
        if (value < field.Min || value > field.Max)
            return $"must be between {field.Min} and {field.Max}.";
        return null;
    }

    /// <summary>Reads a boolean; an absent toggle reads as off.</summary>
    public bool GetBool(string path)
    {
        if (!TryGetNode(path, out var node))
        {
            return false;
        }

        if (node is JsonValue value && value.TryGetValue<bool>(out var flag))
        {
            return flag;
        }

        throw Invalid(path, "expected a boolean.");
    }

    /// <summary>Writes a boolean.</summary>
    public void SetBool(string path, bool value)
        => SetValue(path, JsonValue.Create(value)!);

    /// <summary>Reads a string list.</summary>
    public IReadOnlyList<string> GetTags(string path)
    {
        if (!TryGetNode(path, out var node))
        {
            return Array.Empty<string>();
        }

        if (node is not JsonArray array)
        {
            throw Invalid(path, "expected an array of strings.");
        }

        var values = new List<string>(array.Count);
        foreach (var item in array)
        {
            if (item is not JsonValue value || !value.TryGetValue<string>(out var text) || text is null)
            {
                throw Invalid(path, "expected an array of strings.");
            }

            values.Add(text);
        }

        return values;
    }

    /// <summary>The string list as one comma-separated value for a text control.</summary>
    public string GetTagsCsv(string path) => string.Join(", ", GetTags(path));

    /// <summary>Writes a string list from a comma-separated value; empty entries are ignored.</summary>
    public void SetTags(string path, string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);
        var array = new JsonArray();
        foreach (var raw in csv.Split(','))
        {
            var trimmed = raw.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            array.Add(JsonValue.Create(trimmed)!);
        }

        SetValue(path, array);
    }

    /// <summary>Reads a dynamic JSON object map as text.</summary>
    public string GetJsonText(string path) => GetText(path);

    /// <summary>Writes a dynamic JSON object map from its text form.</summary>
    public void SetJson(string path, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Trim().Length == 0)
        {
            Clear(path);
            return;
        }

        var node = JsonNode.Parse(text);
        if (node is not JsonObject obj)
        {
            throw Invalid(path, "expected a JSON object.");
        }

        SetValue(path, obj);
    }

    /// <summary>The row indexes of the array at <paramref name="path"/>, or none when the array is absent.</summary>
    public IReadOnlyList<int> GetRowIndexes(string path)
    {
        if (!TryGetNode(path, out var node))
        {
            return Array.Empty<int>();
        }

        if (node is not JsonArray array)
        {
            throw Invalid(path, "expected an array.");
        }

        var indexes = new List<int>(array.Count);
        for (var index = 0; index < array.Count; index++)
        {
            indexes.Add(index);
        }

        return indexes;
    }

    /// <summary>Appends an empty object row.</summary>
    public void AddRow(string path) => GetOrCreateArray(path).Add(new JsonObject());

    /// <summary>Appends an empty scalar row (a reference or a CEL expression list item).</summary>
    public void AddStringRow(string path) => GetOrCreateArray(path).Add(JsonValue.Create(string.Empty)!);

    /// <summary>Removes one row.</summary>
    public void RemoveRow(string path, int index)
    {
        if (!TryGetNode(path, out var node))
        {
            throw Invalid(path, "the array does not exist.");
        }

        if (node is not JsonArray array)
        {
            throw Invalid(path, "expected an array.");
        }

        if (index < 0 || index >= array.Count)
        {
            throw Invalid(path, $"row {index} does not exist.");
        }

        array.RemoveAt(index);
    }

    /// <summary>Removes a field so required-field validation reports it instead of accepting a blank value.</summary>
    public void Clear(string path)
    {
        _invalidIntegerInputs.Remove(path);
        var segments = ParsePath(path);
        JsonNode? node = _payload;
        for (var index = 0; index < segments.Count - 1; index++)
        {
            if (!TryDescend(node, segments[index], out node))
            {
                return;
            }
        }

        if (node is not JsonObject parent)
        {
            return;
        }

        var last = segments[segments.Count - 1];
        if (last.Index is int arrayIndex)
        {
            if (!parent.TryGetPropertyValue(last.Name, out var child) || child is not JsonArray array)
            {
                return;
            }

            if (arrayIndex >= 0 && arrayIndex < array.Count)
            {
                array.RemoveAt(arrayIndex);
            }

            return;
        }

        parent.Remove(last.Name);
    }

    /// <summary>Finds the node at a descriptor path.</summary>
    public bool TryGetNode(string path, out JsonNode? node)
    {
        node = _payload;
        foreach (var segment in ParsePath(path))
        {
            if (node is not JsonObject obj)
            {
                node = null;
                return false;
            }

            if (!obj.TryGetPropertyValue(segment.Name, out var child) || child is null)
            {
                node = null;
                return false;
            }

            node = child;
            if (segment.Index is int index)
            {
                if (node is not JsonArray array || index < 0 || index >= array.Count)
                {
                    node = null;
                    return false;
                }

                node = array[index];
                if (node is null)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void SetValue(string path, JsonNode value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var segments = ParsePath(path);
        JsonNode? node = _payload;
        for (var index = 0; index < segments.Count - 1; index++)
        {
            node = GetOrCreateChild(node, segments[index], path);
        }

        if (node is not JsonObject parent)
        {
            throw Invalid(path, "expected an object.");
        }

        var last = segments[segments.Count - 1];
        if (last.Index is int arrayIndex)
        {
            if (!parent.TryGetPropertyValue(last.Name, out var child) || child is null)
            {
                child = new JsonArray();
                parent[last.Name] = child;
            }

            if (child is not JsonArray array)
            {
                throw Invalid(path, "expected an array.");
            }

            while (array.Count <= arrayIndex)
            {
                array.Add(new JsonObject());
            }

            array[arrayIndex] = value;
            return;
        }

        parent[last.Name] = value;
    }

    private static JsonNode GetOrCreateChild(JsonNode? parent, PathSegment segment, string path)
    {
        if (parent is not JsonObject obj)
        {
            throw Invalid(path, "expected an object.");
        }

        if (!obj.TryGetPropertyValue(segment.Name, out var child) || child is null)
        {
            child = new JsonObject();
            obj[segment.Name] = child;
        }

        if (segment.Index is int index)
        {
            if (child is not JsonArray array)
            {
                throw Invalid(path, "expected an array.");
            }

            while (array.Count <= index)
            {
                array.Add(new JsonObject());
            }

            var element = array[index];
            if (element is null)
            {
                element = new JsonObject();
                array[index] = element;
            }

            return element;
        }

        return child;
    }

    private static bool TryDescend(JsonNode? parent, PathSegment segment, out JsonNode? node)
    {
        node = null;
        if (parent is not JsonObject obj)
        {
            return false;
        }

        if (!obj.TryGetPropertyValue(segment.Name, out var child) || child is null)
        {
            return false;
        }

        if (segment.Index is int index)
        {
            if (child is not JsonArray array || index < 0 || index >= array.Count)
            {
                return false;
            }

            child = array[index];
        }

        node = child;
        return true;
    }

    private JsonArray GetOrCreateArray(string path)
    {
        if (TryGetNode(path, out var node))
        {
            if (node is JsonArray array)
            {
                return array;
            }

            throw Invalid(path, "expected an array.");
        }

        var created = new JsonArray();
        SetValue(path, created);
        return created;
    }

    private static IReadOnlyList<PathSegment> ParsePath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length == 0)
        {
            throw Invalid(path, "path must not be empty.");
        }

        var segments = new List<PathSegment>();
        foreach (var raw in path.Split('.'))
        {
            if (raw.Length == 0)
            {
                throw Invalid(path, "path has an empty segment.");
            }

            var bracket = raw.IndexOf('[');
            if (bracket < 0)
            {
                segments.Add(new PathSegment(raw, null));
                continue;
            }

            if (!raw.EndsWith(']'))
            {
                throw Invalid(path, $"segment '{raw}' is missing its closing bracket.");
            }

            var name = raw[..bracket];
            var indexText = raw[(bracket + 1)..^1];
            if (!int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                throw Invalid(path, $"segment '{raw}' does not contain a valid row index.");
            }

            segments.Add(new PathSegment(name, index));
        }

        return segments;
    }

    private void RequireMetadata()
    {
        if (string.IsNullOrWhiteSpace(EntryId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{Kind}', Field='entryId': an entry id is required before the entry can be saved.");
        }

        if (string.IsNullOrWhiteSpace(Scope))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{Kind}', EntryId='{EntryId}', Field='scope': a scope is required before the entry can be saved.");
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{Kind}', EntryId='{EntryId}', Field='title': a title is required before the entry can be saved.");
        }
    }

    private static void RequireKind(DramaKindDescriptor descriptor, string actualKind)
    {
        if (!string.Equals(descriptor.Kind, actualKind, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{descriptor.Kind}': the editor received an entry of kind '{actualKind}'.");
        }
    }

    private static JsonObject ParsePayload(string payloadJson, string kind, string entryId)
    {
        var node = JsonNode.Parse(payloadJson);
        if (node is not JsonObject obj)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{kind}', EntryId='{entryId}', Field='payload': the payload must be a JSON object.");
        }

        return obj;
    }

    private static DramaConfigurationException Invalid(string path, string reason)
        => new("DRAMA-CFG-002", $"Field='{path}': {reason}");

    private readonly record struct PathSegment(string Name, int? Index);
}
