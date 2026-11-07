using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-49 diff service: one change kind per test (added, removed, changed), dotted/array paths for nested payloads, and
/// a named diagnostic for a document that is not a payload object.
/// </summary>
public sealed class CatalogVersionDiffTests
{
    [Fact]
    public void AddedField_IsReportedWithOnlyTheNewValue()
    {
        var changes = CatalogVersionDiff.Compare("""{"a":1}""", """{"a":1,"b":"x"}""");

        var change = Assert.Single(changes);
        Assert.Equal("b", change.Path);
        Assert.Equal(CatalogChangeKind.Added, change.Kind);
        Assert.Null(change.Before);
        Assert.Equal("\"x\"", change.After);
    }

    [Fact]
    public void RemovedField_IsReportedWithOnlyTheOldValue()
    {
        var changes = CatalogVersionDiff.Compare("""{"a":1,"b":2}""", """{"a":1}""");

        var change = Assert.Single(changes);
        Assert.Equal("b", change.Path);
        Assert.Equal(CatalogChangeKind.Removed, change.Kind);
        Assert.Equal("2", change.Before);
        Assert.Null(change.After);
    }

    [Fact]
    public void ChangedField_IsReportedWithBothValues()
    {
        var changes = CatalogVersionDiff.Compare(
            """{"timeframeId":"timeframe.the-party","writingStyleId":"style.sultry"}""",
            """{"timeframeId":"timeframe.the-party","writingStyleId":"style.blunt"}""");

        var change = Assert.Single(changes);
        Assert.Equal("writingStyleId", change.Path);
        Assert.Equal(CatalogChangeKind.Changed, change.Kind);
        Assert.Equal("\"style.sultry\"", change.Before);
        Assert.Equal("\"style.blunt\"", change.After);
    }

    [Fact]
    public void NestedObjectsAndArrayRows_UseDescriptorPaths()
    {
        var before = """{"cast":[{"role":"wife","principal":true}],"pairs":[]}""";
        var after = """{"cast":[{"role":"husband","principal":true},{"role":"other-man","principal":false}],"pairs":[]}""";

        var changes = CatalogVersionDiff.Compare(before, after);

        Assert.Equal(3, changes.Count);
        Assert.Equal("cast[0].role", changes[0].Path);
        Assert.Equal(CatalogChangeKind.Changed, changes[0].Kind);
        Assert.Equal("\"wife\"", changes[0].Before);
        Assert.Equal("\"husband\"", changes[0].After);
        Assert.Equal("cast[1].principal", changes[1].Path);
        Assert.Equal(CatalogChangeKind.Added, changes[1].Kind);
        Assert.Equal("false", changes[1].After);
        Assert.Equal("cast[1].role", changes[2].Path);
        Assert.Equal(CatalogChangeKind.Added, changes[2].Kind);
        Assert.Equal("\"other-man\"", changes[2].After);
    }

    [Fact]
    public void IdenticalDocuments_ProduceNoChanges()
    {
        var payload = """{"cast":[{"agentId":"becky","principal":true}],"tendencies":[]}""";

        Assert.Empty(CatalogVersionDiff.Compare(payload, payload));
    }

    [Fact]
    public void EmptyObjectsAndArrays_AreLeaves()
    {
        var changes = CatalogVersionDiff.Compare("""{"pairs":[]}""", """{"pairs":[{"a":"becky","b":"dean"}]}""");

        Assert.Equal(3, changes.Count);
        Assert.Equal("pairs", changes[0].Path);
        Assert.Equal(CatalogChangeKind.Removed, changes[0].Kind);
        Assert.Equal("[]", changes[0].Before);
        Assert.Equal("pairs[0].a", changes[1].Path);
        Assert.Equal("pairs[0].b", changes[2].Path);
    }

    [Fact]
    public void InvalidJson_ThrowsTheNamedPayloadDiagnostic()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => CatalogVersionDiff.Compare("""{"a":1}""", "not json"));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("after", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NonObjectDocument_ThrowsTheNamedPayloadDiagnostic()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => CatalogVersionDiff.Compare("[]", "{}"));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("before", ex.Message, StringComparison.Ordinal);
    }
}
