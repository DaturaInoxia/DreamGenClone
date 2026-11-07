using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama.Catalog;

namespace DreamGenClone.Tests.RolePlay.Drama.Catalog;

public sealed class DramaCatalogResolverTests
{
    [Fact]
    public async Task Resolve_ScenarioOverrideWins_AndReportsScenarioSource()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await db.Catalog.SeedAsync(PackEntry("Storylet", "ladder.1c.first-kiss", "global-hash", "Global"));
            await db.Catalog.SeedAsync(PackEntry("Storylet", "ladder.1c.first-kiss", "scenario-hash", "Scenario:sc-1"));

            var sink = new CapturingDebugEventSink();
            var resolver = new DramaCatalogResolver(db.Catalog, sink);

            var resolved = await resolver.ResolveAsync("Storylet", "ladder.1c.first-kiss", "sc-1");

            Assert.Equal(DramaCatalogSource.Scenario, resolved.Source);
            Assert.Equal("Scenario:sc-1", resolved.Entry.Scope);
            Assert.Equal("scenario-hash", resolved.Entry.PayloadHash);

            var evt = Assert.Single(sink.Events);
            Assert.Equal("DramaConfigResolved", evt.EventKind);
            using var document = JsonDocument.Parse(evt.MetadataJson);
            Assert.Equal("Scenario", document.RootElement.GetProperty("source").GetString());
            Assert.Equal("Scenario:sc-1", document.RootElement.GetProperty("scope").GetString());
            Assert.Equal("ladder.1c.first-kiss", document.RootElement.GetProperty("entryId").GetString());
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Resolve_GlobalOnly_ReportsGlobalSource()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            await db.Catalog.SeedAsync(PackEntry("Storylet", "entry-a", "global-hash", "Global"));

            var resolver = new DramaCatalogResolver(db.Catalog, new CapturingDebugEventSink());
            var resolved = await resolver.ResolveAsync("Storylet", "entry-a", "sc-1");

            Assert.Equal(DramaCatalogSource.Global, resolved.Source);
            Assert.Equal("Global", resolved.Entry.Scope);
            Assert.Equal("global-hash", resolved.Entry.PayloadHash);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Resolve_MissingInBothScopes_ThrowsDrCfg001()
    {
        var db = await DramaTestDb.CreateAsync();
        try
        {
            var resolver = new DramaCatalogResolver(db.Catalog, new CapturingDebugEventSink());

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => resolver.ResolveAsync("Storylet", "does.not.exist", "sc-1"));

            Assert.Equal("DRAMA-CFG-001", ex.Code);
            Assert.Contains("Storylet", ex.Message, StringComparison.Ordinal);
            Assert.Contains("does.not.exist", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static DramaCatalogEntry PackEntry(string kind, string entryId, string payloadHash, string scope) => new(
        kind, entryId, 0, scope, DramaCatalogStatus.Active, DramaCatalogOrigin.ContentPack, "1.0",
        "Title", "Description", "{\"source\":[]}", "{\"payload\":{}}", payloadHash, DateTime.UtcNow, "seeder:1.0");

    private sealed class CapturingDebugEventSink : IRolePlayDebugEventSink
    {
        public List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }
}
