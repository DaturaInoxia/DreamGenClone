using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-46 smoke tests for the descriptor-driven editor. The Razor renderers are thin wrappers around
/// <see cref="DramaEditorModel"/> and the catalog services, so the model's path-bound reads/writes, list row editing,
/// validate-before-save, and save-as-new-version are what the components actually drive.
/// </summary>
public sealed class DramaEditorModelTests
{
    private const string DimensionPayload = """
        {"path":"need.attention","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Attention need","help":"How much attention this character needs from a partner.","example":"agent(becky).need.attention is 72 after a day of being ignored."}
        """;

    private const string VocabularyPayload = """
        {"listId":"sexual-tags","entries":[{"key":"slow-kiss","label":"Slow kiss","description":"A kiss that lingers and is deliberately unhurried."}]}
        """;

    [Fact]
    public void ForExisting_ReadsAndWritesValuesByDescriptorPath()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var model = DramaEditorModel.ForExisting(descriptor, Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload));

        Assert.Equal("need.attention", model.GetText("path"));
        Assert.Equal("Attention need", model.GetText("label"));
        Assert.Equal("0", model.GetNumberText("min"));
        Assert.Equal("100", model.GetNumberText("max"));
        Assert.Empty(model.GetRowIndexes("enumValues"));

        model.SetText("label", "Attention");
        model.SetNumber("max", 90m);
        model.SetTags("writableBy", "Effect, Drift");

        Assert.Equal("Attention", model.GetText("label"));
        Assert.Equal("90", model.GetNumberText("max"));
        Assert.Equal(new[] { "Effect", "Drift" }, model.GetTags("writableBy"));
        Assert.Contains("\"label\":\"Attention\"", model.PayloadJson, StringComparison.Ordinal);
        Assert.Contains("\"max\":90", model.PayloadJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveAsync_ValidatesFirst_AndWritesANewOperatorVersion()
    {
        var store = new FakeCatalogStore();
        var original = Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload, version: 1);
        store.Add(original);

        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var model = DramaEditorModel.ForExisting(descriptor, original);
        model.SetText("label", "Attention");

        var saved = await model.SaveAsync(store);

        Assert.Equal(2, saved.Version);
        Assert.Equal(DramaCatalogOrigin.Operator, saved.Origin);
        Assert.Equal(DramaCatalogStatus.Active, saved.Status);
        Assert.False(string.IsNullOrWhiteSpace(saved.PayloadHash));
        Assert.Contains("\"label\":\"Attention\"", saved.PayloadJson, StringComparison.Ordinal);
        Assert.False(model.IsNew);
        Assert.Equal(2, model.CurrentVersion);

        var current = await store.GetCurrentAsync(CatalogKinds.DimensionDefinition, "need.attention");
        Assert.NotNull(current);
        Assert.Equal(2, current!.Version);
    }

    [Fact]
    public async Task SaveAsync_InvalidPayload_ThrowsSeedDiagnostic_AndWritesNothing()
    {
        var store = new FakeCatalogStore();
        var original = Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload, version: 1);
        store.Add(original);

        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var model = DramaEditorModel.ForExisting(descriptor, original);
        model.SetText("label", "");

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.SaveAsync(store));

        Assert.Equal("DRAMA-SEED-001", ex.Code);
        var history = await store.GetHistoryAsync(CatalogKinds.DimensionDefinition, "need.attention");
        Assert.Single(history);
        Assert.Equal(1, history[0].Version);
    }

    [Fact]
    public async Task ForNew_CopiesTheTemplate_AndSavesVersionOne()
    {
        var store = new FakeCatalogStore();
        store.Add(Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload, version: 3));

        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var template = await store.GetCurrentAsync(CatalogKinds.DimensionDefinition, "need.attention");
        Assert.NotNull(template);

        var model = DramaEditorModel.ForNew(descriptor, template!, "Global");

        Assert.True(model.IsNew);
        Assert.Equal(string.Empty, model.EntryId);
        Assert.Null(model.CurrentVersion);
        Assert.Equal("Attention need", model.GetText("label"));

        model.EntryId = "need.intimacy";
        model.SetText("path", "need.intimacy");
        model.SetText("label", "Intimacy need");
        var saved = await model.SaveAsync(store);

        Assert.Equal(1, saved.Version);
        Assert.Equal("need.intimacy", saved.EntryId);
        Assert.Equal(DramaCatalogOrigin.Operator, saved.Origin);
        Assert.Equal("Intimacy need", model.GetText("label"));
        Assert.False(model.IsNew);
        Assert.Equal(1, model.CurrentVersion);
    }

    [Fact]
    public void ListRows_CanBeAddedEditedAndRemoved()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.Vocabulary);
        var model = DramaEditorModel.ForExisting(descriptor, Entry(CatalogKinds.Vocabulary, "sexual-tags", VocabularyPayload));

        Assert.Single(model.GetRowIndexes("entries"));

        model.AddRow("entries");
        Assert.Equal(2, model.GetRowIndexes("entries").Count);
        model.SetText("entries[1].key", "kiss");
        model.SetText("entries[1].label", "Kiss");
        model.SetText("entries[1].description", "A kiss.");

        Assert.Equal("kiss", model.GetText("entries[1].key"));

        model.RemoveRow("entries", 0);
        Assert.Single(model.GetRowIndexes("entries"));
        Assert.Equal("kiss", model.GetText("entries[0].key"));

        var payload = Assert.IsType<Vocabulary>(model.Validate());
        Assert.Equal("sexual-tags", payload.ListId);
        Assert.Single(payload.Entries);
        Assert.Equal("kiss", payload.Entries[0].Key);
    }

    [Fact]
    public void Clear_RemovesTheField_SoRequiredFieldValidationNamesIt()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var model = DramaEditorModel.ForExisting(descriptor, Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload));

        model.Clear("label");

        Assert.Equal(string.Empty, model.GetText("label"));
        var ex = Assert.Throws<DramaConfigurationException>(() => model.Validate());
        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("label", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SetJson_StoresAnObjectMap_AndRejectsNonObjects()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.DimensionDefinition);
        var model = DramaEditorModel.ForExisting(descriptor, Entry(CatalogKinds.DimensionDefinition, "need.attention", DimensionPayload));

        model.SetJson("enumValues", "{\"a\":\"becky\"}");

        Assert.True(model.TryGetNode("enumValues", out var node));
        Assert.IsType<JsonObject>(node);
        Assert.Contains("\"a\":\"becky\"", model.GetJsonText("enumValues"), StringComparison.Ordinal);

        var ex = Assert.Throws<DramaConfigurationException>(() => model.SetJson("enumValues", "[]"));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void UnknownKind_ThrowsConfigurationDiagnostic()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => DramaKindDescriptors.Get("NotAKind"));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("NotAKind", ex.Message, StringComparison.Ordinal);
    }

    private static DramaCatalogEntry Entry(
        string kind,
        string entryId,
        string payloadJson,
        int version = 1,
        string scope = "Global",
        string title = "Attention need",
        string description = "How much attention a character needs.")
        => new(
            kind,
            entryId,
            version,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "1.0",
            title,
            description,
            "{\"source\":[{\"type\":\"generated\",\"ref\":\"editor-test\"}]}",
            payloadJson,
            "payload-hash-" + version.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            "seeder:1.0");

    private sealed class FakeCatalogStore : IDramaCatalogStore
    {
        private readonly List<DramaCatalogEntry> _entries = [];

        public void Add(DramaCatalogEntry entry) => _entries.Add(entry);

        public Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        {
            var current = _entries
                .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                    && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
                .OrderByDescending(entry => entry.Version)
                .FirstOrDefault();
            return Task.FromResult(current);
        }

        public Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<DramaCatalogEntry> history = _entries
                .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                    && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
                .OrderBy(entry => entry.Version)
                .ToList();
            return Task.FromResult(history);
        }

        public Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
        {
            var current = _entries
                .Where(entry => string.Equals(entry.Kind, newContent.Kind, StringComparison.Ordinal)
                    && string.Equals(entry.EntryId, newContent.EntryId, StringComparison.Ordinal)
                    && string.Equals(entry.Scope, newContent.Scope, StringComparison.Ordinal))
                .OrderByDescending(entry => entry.Version)
                .FirstOrDefault();

            var saved = newContent with
            {
                Version = current is null ? 1 : current.Version + 1,
                Status = DramaCatalogStatus.Active,
                Origin = DramaCatalogOrigin.Operator,
                PackVersion = null,
                CreatedUtc = new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy = "operator",
            };

            _entries.Add(saved);
            return Task.FromResult(saved);
        }

        public Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
        {
            var current = _entries
                .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                    && string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
                .OrderByDescending(entry => entry.Version)
                .FirstOrDefault()
                ?? throw new DramaConfigurationException("DRAMA-CFG-001", $"Kind='{kind}', EntryId='{entryId}': no entry to retire.");

            var retired = current with
            {
                Version = current.Version + 1,
                Status = DramaCatalogStatus.Retired,
                Origin = DramaCatalogOrigin.Operator,
                CreatedUtc = new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy = "operator",
            };

            _entries.Add(retired);
            return Task.FromResult(retired);
        }

        public Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
            string kind,
            string scope,
            DramaCatalogStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<DramaCatalogEntry> results = _entries
                .Where(entry => string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                    && string.Equals(entry.Scope, scope, StringComparison.Ordinal))
                .GroupBy(entry => entry.EntryId, StringComparer.Ordinal)
                .Select(group => group.OrderByDescending(entry => entry.Version).First())
                .Where(entry => status is null || entry.Status == status)
                .OrderBy(entry => entry.EntryId, StringComparer.Ordinal)
                .ToList();
            return Task.FromResult(results);
        }

        public Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The editor model does not seed.");
    }
}
