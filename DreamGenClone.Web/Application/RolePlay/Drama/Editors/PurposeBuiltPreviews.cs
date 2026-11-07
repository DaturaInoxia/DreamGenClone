using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>One preview input set for a purpose-built editor: what the panel mounts and what it can compare.</summary>
public sealed record PurposeBuiltPreviewWiring(
    IReadOnlyList<string> Previews,
    string EntryLabel,
    DramaPreviewEntry? EditedEntry,
    ResolvedCelField? ResolvedCel);

/// <summary>
/// B-170 T-S2-51/52 / EDITORS-S2 sections 3.1-3.4: the preview wiring of a purpose-built editor. The layouts name the
/// previews; this service pins what each preview needs, so a component never guesses which entry a what-if compares or
/// which label a result carries.
/// <para>
/// The previews named by these five kinds are the ones <c>DramaPreviewPanel</c> renders. The sample-characters and
/// genesis-draft previews the kind descriptors also name are not panel previews yet, so no purpose-built editor asks for
/// them (the used-by preview covers the "who references this" question until those services exist).
/// </para>
/// </summary>
public static class PurposeBuiltPreviews
{
    private static readonly IReadOnlySet<string> PanelPreviews = new HashSet<string>(StringComparer.Ordinal)
    {
        DramaPreviewKinds.EligibleNow,
        DramaPreviewKinds.SelectionSimulator,
        DramaPreviewKinds.Propensity,
        DramaPreviewKinds.HeadlessWhatIf,
        DramaPreviewKinds.UsedBy,
        DramaPreviewKinds.ResolvedValue,
    };

    /// <summary>True when <c>DramaPreviewPanel</c> has a card for <paramref name="preview"/>.</summary>
    public static bool PanelRenders(string preview) => PanelPreviews.Contains(preview);

    /// <summary>
    /// The panel inputs for <paramref name="model"/>. A new entry has no catalog id yet, so it has no edited entry to
    /// compare (the panel reports that need) and no resolved CEL field: none of these five kinds names the resolved-value
    /// preview.
    /// </summary>
    public static PurposeBuiltPreviewWiring For(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var layout = PurposeBuiltEditors.Get(model.Kind);
        foreach (var preview in layout.PreviewKinds)
        {
            if (!PanelRenders(preview))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{model.Kind}', Field='previews': the preview panel has no card for '{preview}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(model.Title))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{model.Kind}', EntryId='{model.EntryId}', Field='title': previews need the entry's title to label their results.");
        }

        DramaPreviewEntry? edited = null;
        if (!model.IsNew && string.Equals(model.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
        {
            if (model.CurrentVersion is not int version)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{model.Kind}', EntryId='{model.EntryId}', Field='version': the saved entry has no version to compare against.");
            }

            edited = new DramaPreviewEntry(model.Kind, model.EntryId, model.Scope, version, model.Title, model.PayloadJson);
        }

        return new PurposeBuiltPreviewWiring(layout.PreviewKinds, model.Title, edited, ResolvedCel: null);
    }
}
