using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-49 revert: restoring a historical payload appends version N+1 through the store and leaves every existing
/// version untouched — never an update and never a delete.
/// </summary>
public sealed class CatalogVersionRevertTests
{
    private const string Kind = CatalogKinds.DimensionDefinition;
    private const string EntryId = "need.attention";

    [Fact]
    public async Task RevertAsync_WritesVersionNPlusOne_AndLeavesTheRestoredVersionIntact()
    {
        var store = new FakeDramaCatalogStore();
        var first = store.AddCurrent(Kind, EntryId, "Global", DimensionPayload("Attention need", 100m));
        var second = store.AddCurrent(Kind, EntryId, "Global", DimensionPayload("Attention", 90m));

        var reverted = await CatalogVersionRevert.RevertAsync(store, first);

        Assert.Equal(3, reverted.Version);
        Assert.Equal(DramaCatalogOrigin.Operator, reverted.Origin);
        Assert.Equal(DramaCatalogStatus.Active, reverted.Status);
        Assert.Equal(first.PayloadJson, reverted.PayloadJson);
        Assert.Equal(first.EntryId, reverted.EntryId);
        Assert.Equal(first.Scope, reverted.Scope);
        Assert.False(string.IsNullOrWhiteSpace(reverted.PayloadHash));
        Assert.NotEqual(first.PayloadHash, second.PayloadHash);

        var history = await store.GetHistoryAsync(Kind, EntryId);
        Assert.Equal(3, history.Count);
        Assert.Equal(1, history[0].Version);
        Assert.Equal(first.PayloadJson, history[0].PayloadJson);
        Assert.Equal(DramaCatalogOrigin.ContentPack, history[0].Origin);
        Assert.Equal(2, history[1].Version);
        Assert.Equal(second.PayloadJson, history[1].PayloadJson);
        Assert.Equal(3, history[2].Version);
        Assert.Equal(first.PayloadJson, history[2].PayloadJson);

        var current = await store.GetCurrentAsync(Kind, EntryId);
        Assert.NotNull(current);
        Assert.Equal(3, current!.Version);
        Assert.Equal(first.PayloadJson, current.PayloadJson);
    }

    [Fact]
    public async Task RevertAsync_RejectsAPayloadThatNoLongerValidates_AndWritesNothing()
    {
        var store = new FakeDramaCatalogStore();
        var broken = store.AddCurrent(Kind, EntryId, "Global", """{"path":"need.attention"}""");

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => CatalogVersionRevert.RevertAsync(store, broken));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        var history = await store.GetHistoryAsync(Kind, EntryId);
        Assert.Single(history);
        Assert.Equal(1, history[0].Version);
    }

    private static string DimensionPayload(string label, decimal max)
    {
        var payload = new DimensionDefinition(
            "need.attention",
            DimensionOwner.Agent,
            DimensionType.Number,
            0m,
            max,
            2,
            null,
            null,
            Overflow.Clamp,
            [WriteContext.Effect, WriteContext.Drift, WriteContext.Genesis],
            label,
            "How much attention this character needs from a partner.",
            "agent(becky).need.attention is 72 after a day of being ignored.");

        return JsonSerializer.Serialize(payload, DramaJson.Options);
    }
}
