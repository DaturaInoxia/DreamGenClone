using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.Storage;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-200: the service layer owns validation and canonical serialization for the room graph and the encounter risk.
/// A valid graph writes the canonical JSON and returns the reloaded asset; clearing writes three NULLs; an authored
/// empty part writes <c>[]</c>; every invalid input is refused by name with nothing written. The risk accepts 0 and
/// 100, refuses out-of-range by name, trims the note, and a null risk clears the note too.
/// </summary>
public sealed class SceneAssetServiceDramaAuthoringTests
{
    private const string AssetId = "loc-drama-authoring";

    private static readonly CoverZone Zone = new(
        "room.table", "the table", "table", "waist", "opaque", "fixed", ["lap"], "by the window", null, 3, 25m);

    private static readonly Vantage Vantage = new(
        "room.chair", "the chair", "chair", "seated", ["husband"], "the table", "east", null);

    private static readonly Sightline Sightline = new(
        "room.line", "room.chair", "room.table", ["room.table"], "partial", "faces above the table", null);

    [Fact]
    public async Task SetDramaRoomGraph_WritesCanonicalJson_AndReturnsTheReloadedAsset()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var saved = await service.SetDramaRoomGraphAsync(
                AssetId, [Zone], [Vantage], [Sightline]);

            Assert.Equal(
                """[{"id":"room.table","label":"the table","kind":"table","height":"waist","opacity":"opaque","fixed":"fixed","covers":["lap"],"position":"by the window","maxCoveredParticipants":3,"discoverRisk":25}]""",
                saved.DramaCoverJson);
            Assert.StartsWith("""[{"id":"room.chair",""", saved.DramaVantagesJson!, StringComparison.Ordinal);
            Assert.DoesNotContain("\"note\"", saved.DramaVantagesJson!, StringComparison.Ordinal);
            Assert.StartsWith("""[{"id":"room.line",""", saved.DramaSightlinesJson!, StringComparison.Ordinal);

            var loaded = await repository.GetAsync(AssetId);
            Assert.Equal(saved.DramaCoverJson, loaded!.DramaCoverJson);
            Assert.Equal(saved.DramaVantagesJson, loaded.DramaVantagesJson);
            Assert.Equal(saved.DramaSightlinesJson, loaded.DramaSightlinesJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetDramaRoomGraph_ClearingWritesThreeNulls()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);
            await service.SetDramaRoomGraphAsync(AssetId, [Zone], [Vantage], [Sightline]);

            var cleared = await service.SetDramaRoomGraphAsync(AssetId, null, null, null);

            Assert.Null(cleared.DramaCoverJson);
            Assert.Null(cleared.DramaVantagesJson);
            Assert.Null(cleared.DramaSightlinesJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetDramaRoomGraph_AnAuthoredEmptyPartWritesTheEmptyArray()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var saved = await service.SetDramaRoomGraphAsync(AssetId, [], [], []);

            Assert.Equal("[]", saved.DramaCoverJson);
            Assert.Equal("[]", saved.DramaVantagesJson);
            Assert.Equal("[]", saved.DramaSightlinesJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetDramaRoomGraph_APartialGraphIsRefusedByName_AndWritesNothing()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var error = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                service.SetDramaRoomGraphAsync(AssetId, [Zone], null, null));

            Assert.Contains("three parts", error.Message, StringComparison.Ordinal);
            var stored = await repository.GetAsync(AssetId);
            Assert.Null(stored!.DramaCoverJson);
            Assert.Null(stored.DramaVantagesJson);
            Assert.Null(stored.DramaSightlinesJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetDramaRoomGraph_AnUnknownVocabularyAndADanglingReferenceAreRefusedByName()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var vocabulary = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                service.SetDramaRoomGraphAsync(
                    AssetId, [Zone with { Height = "knee" }], [Vantage], [Sightline]));
            Assert.Contains("coverZones[0].height", vocabulary.Message, StringComparison.Ordinal);

            var dangling = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
                service.SetDramaRoomGraphAsync(
                    AssetId, [Zone], [Vantage], [Sightline with { From = "room.nowhere" }]));
            Assert.Contains("sightlines[0].from", dangling.Message, StringComparison.Ordinal);

            var stored = await repository.GetAsync(AssetId);
            Assert.Null(stored!.DramaCoverJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetEncounterRisk_AcceptsZeroAndHundred_RefusesOutOfRangeByName()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var zero = await service.SetEncounterRiskAsync(AssetId, 0, "totally explainable");
            Assert.Equal(0, zero.DramaEncounterRisk);
            Assert.Equal("totally explainable", zero.DramaRiskNote);

            var hundred = await service.SetEncounterRiskAsync(AssetId, 100, null);
            Assert.Equal(100, hundred.DramaEncounterRisk);
            Assert.Null(hundred.DramaRiskNote);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SetEncounterRiskAsync(AssetId, 101, "too much"));
            Assert.Contains("between 0 and 100", error.Message, StringComparison.Ordinal);

            var negative = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SetEncounterRiskAsync(AssetId, -1, "too little"));
            Assert.Contains("between 0 and 100", negative.Message, StringComparison.Ordinal);

            var stored = await repository.GetAsync(AssetId);
            Assert.Equal(100, stored!.DramaEncounterRisk);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetEncounterRisk_BlankNoteWritesNull_AndANullRiskClearsBothColumns()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);

            var saved = await service.SetEncounterRiskAsync(AssetId, 40, "   ");
            Assert.Equal(40, saved.DramaEncounterRisk);
            Assert.Null(saved.DramaRiskNote);

            var trimmed = await service.SetEncounterRiskAsync(AssetId, 40, "  his own room  ");
            Assert.Equal("his own room", trimmed.DramaRiskNote);

            var cleared = await service.SetEncounterRiskAsync(AssetId, null, "his own room");
            Assert.Null(cleared.DramaEncounterRisk);
            Assert.Null(cleared.DramaRiskNote);

            var stored = await repository.GetAsync(AssetId);
            Assert.Null(stored!.DramaEncounterRisk);
            Assert.Null(stored.DramaRiskNote);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task SetEncounterRisk_LeavesUnrelatedAssetFieldsUntouched()
    {
        var (service, repository, dbPath) = Build();
        try
        {
            await SeedAsync(repository);
            await service.SetDramaRoomGraphAsync(AssetId, [Zone], [Vantage], [Sightline]);
            await service.SetDramaLocationMetadataAsync(
                AssetId, true, "drama-room", 75, null, "[\"floor\"]", "none", "[]", "quiet", true, "brief", "shared", null);

            await service.SetEncounterRiskAsync(AssetId, 55, "the cost of being seen");

            var stored = await repository.GetAsync(AssetId);
            Assert.Equal("drama-room", stored!.DramaLocationId);
            Assert.Equal(75, stored.DramaPrivacy);
            Assert.Equal("[\"floor\"]", stored.DramaSurfacesJson);
            Assert.NotNull(stored.DramaCoverJson);
            Assert.Equal(55, stored.DramaEncounterRisk);
            Assert.Equal("the cost of being seen", stored.DramaRiskNote);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    private static (SceneAssetService Service, SceneAssetRepository Repository, string DbPath) Build()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"scene-asset-drama-{Guid.NewGuid():N}.db");
        var root = Path.Combine(Path.GetTempPath(), $"scene-asset-drama-files-{Guid.NewGuid():N}");
        var persistenceOptions = Options.Create(
            new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False", SceneImageRoot = root });
        var repository = new SceneAssetRepository(persistenceOptions);
        var storage = new SceneAssetStorageService(persistenceOptions, NullLogger<SceneAssetStorageService>.Instance);
        var service = new SceneAssetService(
            repository,
            storage,
            new StubQueue(),
            new StubResolver(),
            TimeProvider.System,
            NullLogger<SceneAssetService>.Instance);
        return (service, repository, dbPath);
    }

    private static async Task SeedAsync(SceneAssetRepository? repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        await repository.UpsertAsync(new SceneAsset
        {
            Id = AssetId,
            Name = "Drama Authoring Room",
            Type = SceneAssetType.Location,
            IsContainerOnly = true,
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Pending,
        });
    }

    private static void DeleteDatabaseFiles(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(dbPath + suffix); } catch { }
        }
    }

    private sealed class StubQueue : IDurableBackgroundJobQueue
    {
        public Task<bool> TryEnqueueAsync(DurableBackgroundJob job, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<DurableBackgroundJob?> GetAsync(string jobId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<bool> TryActivateAsync(string jobId, DateTime activatedUtc, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task<bool> TryCancelAsync(string jobId, DateTime activatedUtc, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
        public Task WaitForWorkAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubResolver : ISceneBeatAnalyzerResolver
    {
        public Task<ResolvedSceneBeatAnalyzer> ResolveAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}