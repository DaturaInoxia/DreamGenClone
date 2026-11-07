using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// The CEL field resolved-value previews evaluate: the source, the field's context, and the role bindings in scope
/// (EDITORS-S2 section 3 row 6). A kind with no CEL field passes <c>null</c> and only the resolved scope is shown.
/// </summary>
public sealed record ResolvedCelField(
    DramaCelContext Context,
    string Source,
    IReadOnlyDictionary<string, string> Bindings);

/// <summary>The catalog entry the preview resolved, and the scope that won (A-20: <c>Scenario:&lt;id&gt;</c> over <c>Global</c>).</summary>
public sealed record ResolvedValueEntry(string Kind, string EntryId, string Label, string Scope, int Version);

/// <summary>One CEL field evaluated over the snapshot's state, with its plain-language rendering and typed value.</summary>
public sealed record ResolvedCelValue(string Source, string PlainLanguage, string Value, string Type);

/// <summary>
/// The resolved value: which version/scope wins for the entry, and (when a CEL field is supplied) the value that field
/// evaluates to over the snapshot.
/// </summary>
public sealed record ResolvedValueResult(ResolvedValueEntry Entry, ResolvedCelValue? Cel);

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 6: "for settings kinds: the value a session of a chosen scenario would
/// resolve and from which scope". The scope rule is A-20's inheritance: a <c>Scenario:&lt;id&gt;</c> override wins over
/// <c>Global</c>, and the winning scope is reported with the entry. When the caller supplies one of the entry's CEL
/// fields, the preview validates it in the field's context and evaluates it over the snapshot state, so an operator sees
/// the value a session would actually read.
/// <para>
/// A kind without a CEL field is a normal result (the entry alone). An entry that is not in the snapshot is
/// <c>DRAMA-CFG-001</c>; two entries in the same winning scope are <c>DRAMA-CFG-002</c>; an invalid CEL field is the
/// validator's own diagnostic; a value with no display form is <c>DRAMA-CEL-003</c>.
/// </para>
/// </summary>
public sealed class ResolvedValuePreview
{
    private readonly CelPlainLanguage _plainLanguage;

    public ResolvedValuePreview(CelPlainLanguage plainLanguage)
    {
        ArgumentNullException.ThrowIfNull(plainLanguage);
        _plainLanguage = plainLanguage;
    }

    public ResolvedValueResult Run(
        DramaPreviewSnapshot snapshot,
        string kind,
        string entryId,
        ResolvedCelField? cel)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);

        var entry = Resolve(snapshot, kind, entryId);
        var resolved = new ResolvedValueEntry(kind, entryId, entry.Title, entry.Scope, entry.Version);

        return cel is null
            ? new ResolvedValueResult(resolved, null)
            : new ResolvedValueResult(resolved, Evaluate(snapshot, cel));
    }

    /// <summary>
    /// A-20 scope inheritance over the snapshot: the scenario override wins, then the global entry. No entry is a
    /// <c>DRAMA-CFG-001</c>; two entries in the winning scope are a <c>DRAMA-CFG-002</c>.
    /// </summary>
    private static DramaPreviewEntry Resolve(DramaPreviewSnapshot snapshot, string kind, string entryId)
    {
        var scenarioScope = "Scenario:" + snapshot.ScenarioId;
        DramaPreviewEntry? global = null;
        DramaPreviewEntry? scenario = null;

        foreach (var entry in snapshot.Entries)
        {
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(entry.Scope, scenarioScope, StringComparison.Ordinal))
            {
                if (scenario is not null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='{kind}', EntryId='{entryId}', Scope='{scenarioScope}': more than one active entry holds this id.");
                }

                scenario = entry;
                continue;
            }

            if (string.Equals(entry.Scope, "Global", StringComparison.Ordinal))
            {
                if (global is not null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='{kind}', EntryId='{entryId}', Scope='Global': more than one active entry holds this id.");
                }

                global = entry;
            }
        }

        if (scenario is not null)
        {
            return scenario;
        }

        if (global is not null)
        {
            return global;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{kind}', EntryId='{entryId}' (neither '{scenarioScope}' nor 'Global' holds it).");
    }

    private ResolvedCelValue Evaluate(DramaPreviewSnapshot snapshot, ResolvedCelField field)
    {
        var bindingNames = new List<string>(field.Bindings.Keys);
        bindingNames.Sort(StringComparer.Ordinal);

        var validation = CelEditorValidator.Validate(field.Source, field.Context, bindingNames);
        if (!validation.IsValid)
        {
            throw new DramaConfigurationException(validation.Code, validation.Detail);
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in field.Bindings)
        {
            bindings[pair.Key] = pair.Value;
        }

        var value = CelEvaluator.Evaluate(CelParser.Parse(field.Source), snapshot.View(), bindings);
        var (text, type) = Format(value);

        return new ResolvedCelValue(
            field.Source,
            _plainLanguage.Render(field.Source).Text,
            text,
            type);
    }

    /// <summary>The display form of an evaluated CEL value, with the type name the editor shows beside it.</summary>
    private static (string Value, string Type) Format(object value)
    {
        switch (value)
        {
            case decimal number:
                return (number.ToString(CultureInfo.InvariantCulture), "number");

            case bool flag:
                return (flag ? "true" : "false", "boolean");

            case string text:
                return ("'" + text + "'", "text");

            case FactPattern pattern:
                return (CelFunctions.PropositionKey(pattern.FactTypeId, pattern.Args), "fact pattern");

            case IReadOnlyList<object> list:
            {
                var parts = new List<string>(list.Count);
                foreach (var item in list)
                {
                    parts.Add(Format(item).Value);
                }

                return (string.Join(", ", parts), "list");
            }

            case SortedDictionary<string, object> set:
            {
                var parts = new List<string>(set.Count);
                foreach (var pair in set)
                {
                    parts.Add(pair.Key + " = " + Format(pair.Value).Value);
                }

                return (string.Join(", ", parts), "set");
            }

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"a value of type '{value.GetType().Name}' has no display form.");
        }
    }
}
