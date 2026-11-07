using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-46 component contract. The project has no bUnit harness, so the rendered contract is pinned in source: the
/// dispatcher switches on the descriptor's editor, the entry editor iterates the descriptor's sections (never a
/// hand-written per-kind form), the picker resolves through <c>IDramaCatalogStore</c> and shows titles rather than ids,
/// and no component uses the Blazor form components this project deliberately does not use.
/// </summary>
public sealed class DramaEditorComponentContractTests
{
    private static readonly string DramaFolder = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama");

    private static string Read(string fileName) => File.ReadAllText(Path.Combine(DramaFolder, fileName));

    [Fact]
    public void DramaField_RendersEveryDescriptorEditor()
    {
        var source = Read("DramaField.razor");

        Assert.Contains("switch (Field.Editor)", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldText", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldNumber", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldBool", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldEnum", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldTags", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldCel", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldCelList", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldJson", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldList", source, StringComparison.Ordinal);
        Assert.Contains("DramaFieldPickerList", source, StringComparison.Ordinal);
        Assert.Contains("<DramaPicker", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaEntryEditor_IteratesTheDescriptorsSections()
    {
        var source = Read("DramaEntryEditor.razor");

        Assert.Contains("foreach (var descriptorSection in _model.Descriptor.Sections)", source, StringComparison.Ordinal);
        Assert.Contains("<DramaField", source, StringComparison.Ordinal);
        Assert.Contains("_model.SaveAsync(Store)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("JsonSerializer.Deserialize", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaPicker_ResolvesThroughTheCatalogStore_AndShowsTitles()
    {
        var source = Read("DramaPicker.razor");

        Assert.Contains("@inject IDramaCatalogStore Store", source, StringComparison.Ordinal);
        Assert.Contains("Store.QueryAsync", source, StringComparison.Ordinal);
        Assert.Contains("<select", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<input", source, StringComparison.Ordinal);
        Assert.Contains("value=\"@entry.EntryId\">@entry.Title</option>", source, StringComparison.Ordinal);
        Assert.DoesNotContain(">@entry.EntryId<", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaCatalogBrowser_LinksToTheEntryEditorAndUsesTheSharedFilter()
    {
        var source = Read("DramaCatalogBrowser.razor");

        Assert.Contains("@inject IDramaCatalogStore Store", source, StringComparison.Ordinal);
        Assert.Contains("DramaEditorRoutes.Entry", source, StringComparison.Ordinal);
        Assert.Contains("DramaCatalogFilter.Apply", source, StringComparison.Ordinal);
        Assert.Contains("entry.Origin", source, StringComparison.Ordinal);
        Assert.DoesNotContain(">@entry.EntryId<", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaComponents_DoNotUseBlazorFormComponents()
    {
        var sources = Directory.EnumerateFiles(DramaFolder, "*.razor").ToList();
        Assert.NotEmpty(sources);
        foreach (var file in sources)
        {
            var source = File.ReadAllText(file);
            Assert.DoesNotContain("EditForm", source, StringComparison.Ordinal);
            Assert.DoesNotContain("<InputText", source, StringComparison.Ordinal);
            Assert.DoesNotContain("<InputSelect", source, StringComparison.Ordinal);
            Assert.DoesNotContain("<InputNumber", source, StringComparison.Ordinal);
        }
    }
}
