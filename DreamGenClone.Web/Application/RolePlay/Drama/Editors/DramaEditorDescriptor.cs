namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 section 1: the editor a descriptor field renders with. There is no hand-written per-field form —
/// the framework picks the renderer from this value, so a reference cannot fall back to a free-text id box.
/// </summary>
public enum DramaFieldEditor
{
    /// <summary>A single-line string.</summary>
    Text,

    /// <summary>A decimal number.</summary>
    Number,

    /// <summary>A boolean toggle.</summary>
    Bool,

    /// <summary>A closed set of string values (<see cref="DramaFieldDescriptor.EnumValues"/>).</summary>
    Enum,

    /// <summary>An ordered list of plain strings.</summary>
    Tags,

    /// <summary>An ordered list of CEL source strings (<see cref="DramaFieldDescriptor.CelContext"/>).</summary>
    CelList,

    /// <summary>One catalog entry of <see cref="DramaFieldDescriptor.ReferenceKind"/>, chosen by label.</summary>
    Picker,

    /// <summary>
    /// One of the scenario's places, chosen by label. Unlike <see cref="Picker"/> the options are not catalog entries:
    /// the Asset Manager is the single author of a Drama place, so the list is projected from the scenario's linked
    /// location assets (plus the drama-only places the document authors) and the stored value is the Drama place id.
    /// </summary>
    Location,

    /// <summary>An ordered list of catalog entries of <see cref="DramaFieldDescriptor.ReferenceKind"/>.</summary>
    PickerList,

    /// <summary>One CEL source string in <see cref="DramaFieldDescriptor.CelContext"/>.</summary>
    Cel,

    /// <summary>
    /// A dynamic JSON object map (fact arguments). The purpose-built editors replace this with one control per declared
    /// argument; the framework keeps it editable rather than dropping the field.
    /// </summary>
    Json,

    /// <summary>An ordered list of objects, rendered from <see cref="DramaFieldDescriptor.Fields"/>.</summary>
    List,
}

/// <summary>B-170 DATA-MODEL section 5.3: the CEL context a field is authored in.</summary>
public enum DramaCelContext
{
    Storylet,
    ArcRecognizer,
    Reason,
    DriftRule,
    CompatibilityRule,
    GenesisRule,
    FactTypeEffects,
}

/// <summary>
/// B-170 EDITORS-S2 section 1: one editable field. <see cref="JsonPath"/> is relative to its parent (the payload root for
/// a section field, the row object for a list field) and uses the payload's camelCase JSON names. Dotted segments
/// address nested objects; a <c>List</c> field names the array and its <see cref="Fields"/> name the row properties.
/// </summary>
public sealed record DramaFieldDescriptor(
    string JsonPath,
    string Label,
    string Help,
    string Example,
    DramaFieldEditor Editor,
    bool Required = false,
    string? ReferenceKind = null,
    IReadOnlyList<string>? EnumValues = null,
    IReadOnlyList<DramaFieldDescriptor>? Fields = null,
    DramaCelContext? CelContext = null,
    decimal? Min = null,
    decimal? Max = null,
    string? ItemLabel = null,
    bool IsInteger = false)
{
    /// <summary>True when the field resolves an entry of <see cref="ReferenceKind"/> (one value or a list).</summary>
    public bool IsReference => Editor is DramaFieldEditor.Picker or DramaFieldEditor.PickerList;

    /// <summary>True when the field holds CEL source (one expression or a list of effects).</summary>
    public bool IsCel => Editor is DramaFieldEditor.Cel or DramaFieldEditor.CelList;
}

/// <summary>B-170 EDITORS-S2 section 1: one collapsible editor section.</summary>
public sealed record DramaSectionDescriptor(string Title, string Help, IReadOnlyList<DramaFieldDescriptor> Fields);

/// <summary>B-170 EDITORS-S2 section 1: the previews a kind names (the panel itself is a later task).</summary>
public static class DramaPreviewKinds
{
    public const string EligibleNow = "eligible-now";
    public const string SelectionSimulator = "selection-simulator";
    public const string Propensity = "propensity";
    public const string HeadlessWhatIf = "headless-what-if";
    public const string UsedBy = "used-by";
    public const string ResolvedValue = "resolved-value";
    public const string SampleCharacters = "sample-characters";
    public const string ClickMatrix = "click-matrix";
    public const string GenesisDraft = "genesis-draft";
}

/// <summary>
/// B-170 EDITORS-S2 section 1: everything the guided editor needs for one catalog kind — the payload type it edits, the
/// sections and fields to render, the previews to host, and the seeded entries a new entry starts from.
/// </summary>
public sealed record DramaKindDescriptor(
    string Kind,
    string DisplayName,
    string Description,
    Type PayloadType,
    IReadOnlyList<DramaSectionDescriptor> Sections,
    IReadOnlyList<string> Previews,
    IReadOnlyList<string> TemplateEntryIds);

/// <summary>
/// Path arithmetic shared by the descriptor renderers. Paths are built from a parent path plus a list index plus a
/// relative descriptor path, e.g. <c>checks</c> + 0 + <c>outcomes</c> becomes <c>checks[0].outcomes</c>.
/// </summary>
public static class DramaFieldPath
{
    /// <summary>The row object at <paramref name="index"/> inside the array at <paramref name="arrayPath"/>.</summary>
    public static string Row(string arrayPath, int index)
        => arrayPath + "[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";

    /// <summary>A row object plus one of its relative descriptor paths (an empty path addresses the row itself).</summary>
    public static string Child(string arrayPath, int index, string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var row = Row(arrayPath, index);
        return relativePath.Length == 0 ? row : row + "." + relativePath;
    }

    /// <summary>The first path segment, i.e. the payload property a (possibly nested) field belongs to.</summary>
    public static string Root(string jsonPath)
    {
        ArgumentNullException.ThrowIfNull(jsonPath);
        var dot = jsonPath.IndexOf('.');
        return dot < 0 ? jsonPath : jsonPath[..dot];
    }
}
