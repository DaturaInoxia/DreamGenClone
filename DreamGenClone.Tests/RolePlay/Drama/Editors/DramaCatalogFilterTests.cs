using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

public sealed class DramaCatalogFilterTests
{
    [Fact]
    public void Apply_MatchesTitleOrDescription_AndOrdersByTitleThenEntryId()
    {
        var entries = new[]
        {
            Entry("b", "Beta entry", "Nothing here."),
            Entry("c", "alpha entry", "A lower-case title."),
            Entry("a", "Alpha entry", "The first upper-case title."),
            Entry("d", "Gamma entry", "Mentions an alpha in the description."),
        };

        var filtered = DramaCatalogFilter.Apply(entries, "alpha");

        Assert.Equal(new[] { "a", "d", "c" }, filtered.Select(entry => entry.EntryId));
    }

    [Fact]
    public void Apply_EmptySearch_ReturnsEveryEntryInOrdinalOrder()
    {
        var entries = new[]
        {
            Entry("b", "Beta", "Second."),
            Entry("a", "Alpha", "First."),
        };

        var filtered = DramaCatalogFilter.Apply(entries, "  ");

        Assert.Equal(new[] { "a", "b" }, filtered.Select(entry => entry.EntryId));
    }

    [Fact]
    public void Routes_PointAtTheCatalogEntryEditor()
    {
        Assert.Equal("/drama/catalog", DramaEditorRoutes.Catalog);
        Assert.Equal("/drama/catalog/Storylet", DramaEditorRoutes.CatalogForKind("Storylet"));
        Assert.Equal("/drama/catalog/Storylet/ladder.1a", DramaEditorRoutes.Entry("Storylet", "ladder.1a"));
        Assert.Equal(
            "/drama/catalog/Storylet/new?template=world.arrival",
            DramaEditorRoutes.NewFromTemplate("Storylet", "world.arrival"));
    }

    private static DramaCatalogEntry Entry(string entryId, string title, string description) => new(
        "Storylet",
        entryId,
        1,
        "Global",
        DramaCatalogStatus.Active,
        DramaCatalogOrigin.ContentPack,
        "1.0",
        title,
        description,
        "{\"source\":[]}",
        "{\"payload\":{}}",
        "hash",
        new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
        "seeder:1.0");
}
