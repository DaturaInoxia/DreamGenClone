using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-168: the location-node columns (kind, RP narrative, path-hint bitmask, voyeur text) and the per-image voyeur
/// mark persist, survive an ordinary asset upsert, and refuse an unknown hint bit.
/// </summary>
public sealed class B168LocationNodePersistenceTests
{
    private const string NodeId = "loc-node";

    [Fact]
    public async Task LocationNode_KindNarrativeAndPathHints_RoundTrip()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var saved = await repository.SetLocationNodeAsync(
                NodeId,
                LocationNodeKind.Location,
                "A single-wide on the near side of the grass, opposite a matching trailer.",
                LocationPathHint.VoyeurOpportunity | LocationPathHint.OpenSightline);

            Assert.Equal(LocationNodeKind.Location, saved.LocationNodeKind);
            Assert.Equal(
                "A single-wide on the near side of the grass, opposite a matching trailer.",
                saved.NarrativeDescription);
            Assert.Equal(
                LocationPathHint.VoyeurOpportunity | LocationPathHint.OpenSightline,
                saved.PathHints);

            var loaded = await repository.GetAsync(NodeId);
            Assert.NotNull(loaded);
            Assert.Equal(LocationNodeKind.Location, loaded!.LocationNodeKind);
            Assert.Equal(
                LocationPathHint.VoyeurOpportunity | LocationPathHint.OpenSightline,
                loaded.PathHints);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task DramaMetadata_RoundTrips_AndSurvivesAnOrdinaryUpsert()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            await repository.SetDramaLocationMetadataAsync(
                NodeId,
                dramaInclude: true,
                "guest-room",
                75,
                "[\"hallway\"]",
                // OPERATOR RULING B (2026-11-30): the six place affordances + the owner role are part of the asset
                // row's Drama metadata and round-trip exactly like id/privacy/adjacency; an ordinary upsert must not
                // erase them.
                dramaSurfacesJson: "[\"bed\", \"wall\", \"floor\", \"seat\"]",
                dramaUndressLimit: "full",
                dramaFacilitiesJson: "[\"mirror\", \"lock\"]",
                dramaSound: "muffled",
                dramaWalkIn: true,
                dramaOpportunity: "long",
                dramaOwnerRole: "husband-wife");

            var saved = await repository.GetAsync(NodeId);
            Assert.NotNull(saved);
            Assert.True(saved!.DramaInclude);
            Assert.Equal("guest-room", saved.DramaLocationId);
            Assert.Equal(75, saved.DramaPrivacy);
            Assert.Equal("[\"hallway\"]", saved.DramaAdjacentJson);
            Assert.Equal("[\"bed\", \"wall\", \"floor\", \"seat\"]", saved.DramaSurfacesJson);
            Assert.Equal("full", saved.DramaUndressLimit);
            Assert.Equal("[\"mirror\", \"lock\"]", saved.DramaFacilitiesJson);
            Assert.Equal("muffled", saved.DramaSound);
            Assert.True(saved.DramaWalkIn!.Value);
            Assert.Equal("long", saved.DramaOpportunity);
            Assert.Equal("husband-wife", saved.DramaOwnerRole);

            var loaded = await repository.GetAsync(NodeId);
            loaded!.Name = "Guest room (renamed)";
            await repository.UpsertAsync(loaded);

            var after = await repository.GetAsync(NodeId);
            Assert.Equal("Guest room (renamed)", after!.Name);
            Assert.True(after.DramaInclude);
            Assert.Equal("guest-room", after.DramaLocationId);
            Assert.Equal(75, after.DramaPrivacy);
            Assert.Equal("[\"hallway\"]", after.DramaAdjacentJson);
            Assert.Equal("[\"bed\", \"wall\", \"floor\", \"seat\"]", after.DramaSurfacesJson);
            Assert.Equal("full", after.DramaUndressLimit);
            Assert.Equal("[\"mirror\", \"lock\"]", after.DramaFacilitiesJson);
            Assert.Equal("muffled", after.DramaSound);
            Assert.True(after.DramaWalkIn!.Value);
            Assert.Equal("long", after.DramaOpportunity);
            Assert.Equal("husband-wife", after.DramaOwnerRole);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task DramaPrivacyOutsideZeroToHundred_IsRefusedByName()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.SetDramaLocationMetadataAsync(NodeId, true, "room", 101, null, null, null, null, null, null, null, null));

            Assert.Contains("between 0 and 100", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task VoyeurVariantText_RoundTrips_AndClearsWhenBothBlank()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var saved = await repository.SetVoyeurVariantAsync(
                NodeId,
                "From the tree line behind the shelter, a gap in the planks reveals the interior.",
                "photographic brief from the game trail looking through the gap");

            Assert.Equal(
                "From the tree line behind the shelter, a gap in the planks reveals the interior.",
                saved.VoyeurNarrativeDescription);
            Assert.Equal(
                "photographic brief from the game trail looking through the gap",
                saved.VoyeurImagePrompt);

            var cleared = await repository.SetVoyeurVariantAsync(NodeId, null, null);
            Assert.Null(cleared.VoyeurNarrativeDescription);
            Assert.Null(cleared.VoyeurImagePrompt);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task AnOrdinaryUpsert_PreservesTheLocationNodeColumns()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);
            await repository.SetLocationNodeAsync(
                NodeId,
                LocationNodeKind.SubSpace,
                "A bedroom at the rear of the single-wide.",
                LocationPathHint.FullySecludedPrivate);

            // The load-modify-save shape every rename uses: if UpsertAsync dropped the node columns, this would lose them.
            var loaded = await repository.GetAsync(NodeId);
            loaded!.Name = "Bedroom (renamed)";
            await repository.UpsertAsync(loaded);

            var after = await repository.GetAsync(NodeId);
            Assert.Equal("Bedroom (renamed)", after!.Name);
            Assert.Equal(LocationNodeKind.SubSpace, after.LocationNodeKind);
            Assert.Equal("A bedroom at the rear of the single-wide.", after.NarrativeDescription);
            Assert.Equal(LocationPathHint.FullySecludedPrivate, after.PathHints);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task AnUnknownPathHintBit_IsRefusedByName()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.SetLocationNodeAsync(
                    NodeId,
                    LocationNodeKind.Location,
                    "somewhere",
                    (LocationPathHint)1024));

            Assert.Contains("unknown flag", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    private static (SceneAssetRepository Repository, string DbPath) CreateRepository()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"scene-asset-b168-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        return (new SceneAssetRepository(options), dbPath);
    }

    private static async Task SeedNodeAsync(SceneAssetRepository repository)
    {
        await repository.UpsertAsync(new SceneAsset
        {
            Id = NodeId,
            Name = "Husband and Wife Trailer",
            Type = SceneAssetType.Location,
            IsContainerOnly = true,
            Kind = SceneAssetKind.Uploaded,
            Status = SceneAssetStatus.Pending
        });
    }

    private static void DeleteDatabaseFiles(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(dbPath + suffix); } catch { }
        }
    }
}
