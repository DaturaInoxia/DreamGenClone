using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-49 markdown import / export: the export is the content-pack layout and round-trips, the import validates through
/// the payload schema and the catalog validator, diffs against the current version, and only then appends a version.
/// </summary>
public sealed class MarkdownPackIoTests
{
    private const string Kind = CatalogKinds.DimensionDefinition;
    private const string EntryId = "need.attention";
    private const string Global = "Global";

    [Fact]
    public void Export_WritesTheContentPackLayout_AndRoundTrips()
    {
        var store = new FakeDramaCatalogStore();
        var entry = store.AddCurrent(Kind, EntryId, Global, DimensionPayload("Attention need", 100m));

        var markdown = MarkdownPackIo.Export(entry);
        var parsed = ContentPackFormat.ReadEntry(markdown);

        Assert.Equal(Kind, parsed.Kind);
        Assert.Equal(EntryId, parsed.EntryId);
        Assert.Equal(Global, parsed.Scope);
        Assert.Equal(entry.Title, parsed.Title);
        Assert.Equal(entry.Description, parsed.Description);
        Assert.Equal(entry.PayloadJson, parsed.PayloadJson);
        Assert.Contains("- generated: editor-test", markdown, StringComparison.Ordinal);
        Assert.Contains("## Description", markdown, StringComparison.Ordinal);
        Assert.Contains("## Source", markdown, StringComparison.Ordinal);
        Assert.Contains("## Payload", markdown, StringComparison.Ordinal);
        Assert.Contains("kind: DimensionDefinition", markdown, StringComparison.Ordinal);
        Assert.Contains("entryId: need.attention", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_Validates_AndDiffsAgainstTheCurrentVersion()
    {
        var store = new FakeDramaCatalogStore();
        var current = store.AddCurrent(Kind, EntryId, Global, DimensionPayload("Attention need", 100m));
        var markdown = Markdown(Kind, EntryId, Global, DimensionPayload("Attention", 100m));

        var plan = await MarkdownPackIo.ReadAsync(store, Kind, EntryId, Global, markdown);

        Assert.False(plan.IsNewEntry);
        Assert.NotNull(plan.Current);
        Assert.Equal(current.Version, plan.Current!.Version);
        var change = Assert.Single(plan.Changes);
        Assert.Equal("label", change.Path);
        Assert.Equal(CatalogChangeKind.Changed, change.Kind);
        Assert.Equal("\"Attention need\"", change.Before);
        Assert.Equal("\"Attention\"", change.After);
        Assert.Equal(DramaCatalogOrigin.Operator, plan.Candidate.Origin);
        Assert.Equal(Kind, plan.Candidate.Kind);
        Assert.Equal(EntryId, plan.Candidate.EntryId);
        Assert.Equal(Global, plan.Candidate.Scope);
        Assert.False(string.IsNullOrWhiteSpace(plan.Candidate.PayloadHash));

        // Reading a plan never writes.
        var untouched = await store.GetHistoryAsync(Kind, EntryId);
        Assert.Single(untouched);
    }

    [Fact]
    public async Task ApplyAsync_AppendsANewVersion_AndKeepsTheCurrentOne()
    {
        var store = new FakeDramaCatalogStore();
        var current = store.AddCurrent(Kind, EntryId, Global, DimensionPayload("Attention need", 100m));
        var markdown = Markdown(Kind, EntryId, Global, DimensionPayload("Attention", 90m));
        var plan = await MarkdownPackIo.ReadAsync(store, Kind, EntryId, Global, markdown);

        var saved = await MarkdownPackIo.ApplyAsync(store, plan);

        Assert.Equal(current.Version + 1, saved.Version);
        Assert.Equal(DramaCatalogOrigin.Operator, saved.Origin);
        Assert.Equal(plan.Candidate.PayloadJson, saved.PayloadJson);

        var history = await store.GetHistoryAsync(Kind, EntryId);
        Assert.Equal(2, history.Count);
        Assert.Equal(current.PayloadJson, history[0].PayloadJson);
        Assert.Equal(saved.PayloadJson, history[1].PayloadJson);
        Assert.Equal("Attention", Assert.IsType<DimensionDefinition>(
            PayloadSchemaValidator.Validate(Kind, EntryId, history[1].PayloadJson)).Label);
    }

    [Fact]
    public async Task ReadAsync_BadPayload_ThrowsTheNamedSchemaDiagnostic_AndWritesNothing()
    {
        var store = new FakeDramaCatalogStore();
        store.AddCurrent(Kind, EntryId, Global, DimensionPayload("Attention need", 100m));
        var brokenPayload = """
            {"path":"need.attention","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"overflow":"Clamp","writableBy":["Effect"],"help":"Help.","example":"Example."}
            """;
        var markdown = Markdown(Kind, EntryId, Global, brokenPayload);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => MarkdownPackIo.ReadAsync(store, Kind, EntryId, Global, markdown));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("label", ex.Message, StringComparison.Ordinal);
        Assert.Single(await store.GetHistoryAsync(Kind, EntryId));
    }

    [Fact]
    public async Task ReadAsync_CatalogValidatorRejectsACrossEntryProblem_AndWritesNothing()
    {
        const string setupKind = CatalogKinds.ScenarioSetup;
        const string setupId = "the-party";
        const string setupScope = "Scenario:the-party";
        var store = new FakeDramaCatalogStore();
        var setupPayload = """
            {"timeframeId":"timeframe.the-party","writingStyleId":"style.sultry","settingAnchor":"The party has just begun.","cast":[],"pairs":[],"couples":[],"locations":[],"startPresence":[],"openingStoryletIds":[],"tendencies":[],"boundaryRuleIds":[],"environments":[{"id":"party","label":"The party","traffic":"high","discretion":"critical","opportunity":"long","when":"true"}],"defaultEnvironmentId":"party"}
            """;
        var markdown = Markdown(setupKind, setupId, setupScope, setupPayload);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => MarkdownPackIo.ReadAsync(store, setupKind, setupId, setupScope, markdown));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("V-007", ex.Message, StringComparison.Ordinal);
        Assert.Contains("timeframeId", ex.Message, StringComparison.Ordinal);
        Assert.Empty(await store.GetHistoryAsync(setupKind, setupId));
    }

    [Fact]
    public async Task ReadAsync_NewEntry_ShowsEveryFieldAsAdded_AndApplyWritesVersionOne()
    {
        var store = new FakeDramaCatalogStore();
        var markdown = Markdown(Kind, EntryId, Global, DimensionPayload("Attention need", 100m));

        var plan = await MarkdownPackIo.ReadAsync(store, Kind, EntryId, Global, markdown);

        Assert.True(plan.IsNewEntry);
        Assert.Null(plan.Current);
        Assert.NotEmpty(plan.Changes);
        Assert.All(plan.Changes, change => Assert.Equal(CatalogChangeKind.Added, change.Kind));

        var saved = await MarkdownPackIo.ApplyAsync(store, plan);
        Assert.Equal(1, saved.Version);
        Assert.Single(await store.GetHistoryAsync(Kind, EntryId));
    }

    [Fact]
    public async Task ReadAsync_IdentityMismatch_ThrowsTheNamedIdentityDiagnostic()
    {
        var store = new FakeDramaCatalogStore();
        var markdown = Markdown(Kind, "need.intimacy", Global, DimensionPayload("Attention need", 100m));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => MarkdownPackIo.ReadAsync(store, Kind, EntryId, Global, markdown));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("entryId", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Export_EntryWithoutProvenance_ThrowsTheNamedDiagnostic()
    {
        var entry = new DramaCatalogEntry(
            Kind,
            EntryId,
            1,
            Global,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "Attention need",
            "How much attention a character needs.",
            string.Empty,
            DimensionPayload("Attention need", 100m),
            "hash",
            new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
            "operator");

        var ex = Assert.Throws<DramaConfigurationException>(() => MarkdownPackIo.Export(entry));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("sourceJson", ex.Message, StringComparison.Ordinal);
    }

    private static string Markdown(string kind, string entryId, string scope, string payloadJson)
        => ContentPackFormat.WriteEntry(new ContentPackEntry(
            kind,
            entryId,
            scope,
            "Attention need",
            "How much attention a character needs.",
            "- generated: editor-test",
            payloadJson));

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
