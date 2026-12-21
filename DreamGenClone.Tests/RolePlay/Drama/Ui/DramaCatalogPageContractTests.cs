using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-53: the catalog pages and the nav link. The project has no bUnit harness, so the page contracts are pinned in
/// source: both catalog routes resolve, the kind list is the four groups, the five purpose-built kinds open their own
/// editors and every other kind opens the generic descriptor editor, the browser's entry and template links resolve to
/// the entry route, and no page renders a raw catalog id.
/// </summary>
public sealed class DramaCatalogPageContractTests
{
    private static readonly (string Kind, string EditorComponent)[] PurposeBuiltEditors =
    [
        (CatalogKinds.Storylet, "<StoryletEditor"),
        (CatalogKinds.ArcRecognizer, "<ArcRecognizerEditor"),
        (CatalogKinds.TendencyBundle, "<TendencyEditor"),
        (CatalogKinds.CharacterPreset, "<PresetEditor"),
        (CatalogKinds.CharacterDefinition, "<CharacterDefinitionEditor"),
    ];

    /// <summary>Element text that is a catalog id property (an allowed attribute value is not text).</summary>
    private static readonly Regex RawIdText = new(
        @">\s*@[A-Za-z_][A-Za-z0-9_]*\.(EntryId|Id|PresetId|TendencyId|FactTypeId|RecognizerId|MilestoneId|BasinId|Key|Path)\s*<",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    [Fact]
    public void DramaCatalog_HasBothRoutes()
    {
        var source = ReadPage("DramaCatalog.razor");

        Assert.Contains("@page \"/drama/catalog\"", source, StringComparison.Ordinal);
        Assert.Contains("@page \"/drama/catalog/{Kind}\"", source, StringComparison.Ordinal);
        Assert.Contains("@rendermode InteractiveServer", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCatalogEntry_HasTheEntryRouteAndTheTemplateQuery()
    {
        var source = ReadPage("DramaCatalogEntry.razor");

        Assert.Contains("@page \"/drama/catalog/{Kind}/{EntryId}\"", source, StringComparison.Ordinal);
        Assert.Contains("@rendermode InteractiveServer", source, StringComparison.Ordinal);
        Assert.Contains("DramaEditorRoutes.NewEntrySegment", source, StringComparison.Ordinal);
        Assert.Contains("[SupplyParameterFromQuery(Name = \"template\")]", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCatalogEntry_DispatchesTheFivePurposeBuiltKindsAndTheGenericEditor()
    {
        var source = ReadPage("DramaCatalogEntry.razor");

        foreach (var (kind, component) in PurposeBuiltEditors)
        {
            Assert.Contains("Kind == CatalogKinds." + ConstantName(kind), source, StringComparison.Ordinal);
            Assert.Contains(component, source, StringComparison.Ordinal);
        }

        Assert.Contains("<DramaEntryEditor", source, StringComparison.Ordinal);
        Assert.Contains("Kind=\"@_descriptor.Kind\"", source, StringComparison.Ordinal);
        Assert.Contains("EntryId=\"@_editorEntryId\"", source, StringComparison.Ordinal);
        Assert.Contains("TemplateEntryId=\"@_templateEntryId\"", source, StringComparison.Ordinal);
        Assert.Contains("Scope=\"@Scope\"", source, StringComparison.Ordinal);

        // Exactly the five purpose-built kinds take their own screen; the chain's last branch is the generic editor.
        var dispatched = PurposeBuiltEditors.Select(editor => editor.Kind).OrderBy(kind => kind, StringComparer.Ordinal).ToList();
        var purposeBuilt = DreamGenClone.Web.Application.RolePlay.Drama.Editors.PurposeBuiltEditors.All.Keys.OrderBy(kind => kind, StringComparer.Ordinal).ToList();
        Assert.Equal(purposeBuilt, dispatched);
    }

    [Fact]
    public void CatalogGroups_ListEveryGuidedKindExactlyOnceAndExcludeTheScenarioSetup()
    {
        var expected = DramaKindDescriptors.All.Keys
            .Where(kind => !string.Equals(kind, CatalogKinds.ScenarioSetup, StringComparison.Ordinal))
            .OrderBy(kind => kind, StringComparer.Ordinal)
            .ToList();
        var grouped = DramaCatalogGroups.Kinds().OrderBy(kind => kind, StringComparer.Ordinal).ToList();

        Assert.Equal(expected, grouped);
        Assert.Equal(grouped.Count, grouped.Distinct(StringComparer.Ordinal).Count());

        // A scenario's setup is edited by the scenario editor's Drama card, not from the catalog.
        Assert.False(DramaCatalogGroups.ContainsKind(CatalogKinds.ScenarioSetup));
        var ex = Assert.Throws<DramaConfigurationException>(() => DramaCatalogGroups.ForKind(CatalogKinds.ScenarioSetup));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void CatalogGroups_AreTheFourDocumentedGroupsInOrder()
    {
        Assert.Equal(
            new[] { "Story", "People", "World", "Rules" },
            DramaCatalogGroups.All.Select(group => group.Title).ToArray());

        Assert.Equal(DramaCatalogGroups.Story, DramaCatalogGroups.ForKind(CatalogKinds.Storylet).Id);
        Assert.Equal(DramaCatalogGroups.People, DramaCatalogGroups.ForKind(CatalogKinds.CharacterDefinition).Id);
        Assert.Equal(DramaCatalogGroups.World, DramaCatalogGroups.ForKind(CatalogKinds.IntensityRung).Id);
        Assert.Equal(DramaCatalogGroups.Rules, DramaCatalogGroups.ForKind(CatalogKinds.EngineSettings).Id);
        Assert.Equal(DramaCatalogGroups.FirstKind, DramaCatalogGroups.All[0].Kinds[0]);
    }

    [Fact]
    public void DramaCatalog_RendersTheGroupsAndTheSharedBrowser()
    {
        var source = ReadPage("DramaCatalog.razor");

        Assert.Contains("DramaCatalogGroups.All", source, StringComparison.Ordinal);
        Assert.Contains("DramaEditorRoutes.CatalogForKind(group.Kinds[0])", source, StringComparison.Ordinal);
        Assert.Contains("<DramaCatalogBrowser", source, StringComparison.Ordinal);
        Assert.Contains("Scope=\"@Scope\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCatalogEntry_RoutesResolveToTheirPaths()
    {
        Assert.Equal("/drama/catalog", DramaEditorRoutes.Catalog);
        Assert.Equal("/drama/catalog/Storylet", DramaEditorRoutes.CatalogForKind(CatalogKinds.Storylet));
        Assert.Equal("/drama/catalog/Storylet/wedding-reception", DramaEditorRoutes.Entry(CatalogKinds.Storylet, "wedding-reception"));
        Assert.Equal(
            "/drama/catalog/Storylet/new?template=ladder-rung",
            DramaEditorRoutes.NewFromTemplate(CatalogKinds.Storylet, "ladder-rung"));
    }

    [Fact]
    public void DramaCatalogBrowser_LinksToTheEntryAndTemplateRoutes()
    {
        var source = ReadShared("DramaCatalogBrowser.razor");

        Assert.Contains("DramaEditorRoutes.Entry(Descriptor.Kind, entry.EntryId)", source, StringComparison.Ordinal);
        Assert.Contains("DramaEditorRoutes.NewFromTemplate(Descriptor.Kind, entry.EntryId)", source, StringComparison.Ordinal);
        Assert.Contains("DramaEditorRoutes.NewFromTemplate(Descriptor.Kind, Descriptor.TemplateEntryIds[0])", source, StringComparison.Ordinal);
    }

    [Fact]
    public void NavMenu_HasTheDramaCatalogLink()
    {
        var source = ReadNavMenu();

        Assert.Contains("href=\"drama/catalog\"", source, StringComparison.Ordinal);
        Assert.Contains("Drama catalog", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CatalogPages_RenderNoRawCatalogIds()
    {
        foreach (var page in new[] { "DramaCatalog.razor", "DramaCatalogEntry.razor" })
        {
            var markup = Markup(ReadPage(page));
            Assert.DoesNotMatch(RawIdText, markup);
            Assert.DoesNotContain(">@entry.EntryId<", markup, StringComparison.Ordinal);
            Assert.DoesNotContain(">@_model.EntryId<", markup, StringComparison.Ordinal);
            Assert.DoesNotContain(">@_descriptor.Kind<", markup, StringComparison.Ordinal);
        }
    }

    private static string ConstantName(string kind) => kind switch
    {
        CatalogKinds.Storylet => nameof(CatalogKinds.Storylet),
        CatalogKinds.ArcRecognizer => nameof(CatalogKinds.ArcRecognizer),
        CatalogKinds.TendencyBundle => nameof(CatalogKinds.TendencyBundle),
        CatalogKinds.CharacterPreset => nameof(CatalogKinds.CharacterPreset),
        CatalogKinds.CharacterDefinition => nameof(CatalogKinds.CharacterDefinition),
        _ => throw new InvalidOperationException($"No purpose-built editor mapping for kind '{kind}'."),
    };

    private static string Markup(string source)
    {
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0, "The catalog pages must keep their logic in an @code block (razor style reference).");
        return source[..codeStart];
    }

    private static string ReadPage(string fileName)
        => File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", fileName));

    private static string ReadShared(string fileName)
        => File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", fileName));

    private static string ReadNavMenu()
        => File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Layout", "NavMenu.razor"));
}
