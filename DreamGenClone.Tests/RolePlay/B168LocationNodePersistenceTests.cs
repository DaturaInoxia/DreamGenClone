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
                dramaOwnerRole: "husband-wife",
                dramaGarmentHints: "Sleepwear");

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
            // D-135: the place's garment expectations round-trip on the same asset row.
            Assert.Equal("Sleepwear", saved.DramaGarmentHints);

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

    /// <summary>
    /// D-239 (2026-12-08): the room graph (cover zones, vantages, sightlines) is stored as three JSON columns on the same
    /// asset row and must survive an ordinary upsert exactly like the affordances.
    /// </summary>
    [Fact]
    public async Task DramaRoomGraph_RoundTrips_AndSurvivesAnOrdinaryUpsert()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            const string cover = """[{"id":"game-room.card-table","label":"the card table","kind":"table","height":"waist","opacity":"opaque","fixed":"fixed","covers":["lap"],"position":"by the window"}]""";
            const string vantages = """[{"id":"game-room.card-chair","label":"the chair","kind":"chair","height":"seated","occupiedBy":["husband"],"facing":"the table","position":"east"}]""";
            const string sightlines = """[{"id":"game-room.card-chair->card-table","from":"game-room.card-chair","to":"game-room.card-table","blockedBy":["game-room.card-table"],"state":"partial","reveals":"faces above the table","note":"seated"}]""";

            await repository.SetDramaRoomGraphAsync(NodeId, cover, vantages, sightlines);

            var saved = await repository.GetAsync(NodeId);
            Assert.NotNull(saved);
            Assert.Equal(cover, saved!.DramaCoverJson);
            Assert.Equal(vantages, saved.DramaVantagesJson);
            Assert.Equal(sightlines, saved.DramaSightlinesJson);

            saved.Name = "Game room (renamed)";
            await repository.UpsertAsync(saved);

            var after = await repository.GetAsync(NodeId);
            Assert.Equal("Game room (renamed)", after!.Name);
            Assert.Equal(cover, after.DramaCoverJson);
            Assert.Equal(vantages, after.DramaVantagesJson);
            Assert.Equal(sightlines, after.DramaSightlinesJson);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>A half-authored room graph is refused at the writer, not stored and left for the projection to fail.</summary>
    [Fact]
    public async Task DramaRoomGraph_HalfAGraph_IsRefusedByName()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.SetDramaRoomGraphAsync(NodeId, "[]", null, null));

            Assert.Contains("three parts", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>D-263: the encounter risk and its reason ride on the row and survive an ordinary upsert.</summary>
    [Fact]
    public async Task EncounterRisk_RoundTrips_AndSurvivesAnOrdinaryUpsert()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            await repository.SetEncounterRiskAsync(NodeId, 95, "another man in their room");
            var saved = await repository.GetAsync(NodeId);
            Assert.Equal(95, saved!.DramaEncounterRisk);
            Assert.Equal("another man in their room", saved.DramaRiskNote);

            saved.Name = "Guest room (renamed)";
            await repository.UpsertAsync(saved);

            var after = await repository.GetAsync(NodeId);
            Assert.Equal(95, after!.DramaEncounterRisk);
            Assert.Equal("another man in their room", after.DramaRiskNote);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    /// <summary>D-263: a risk outside 0..100 is refused by name, never stored.</summary>
    [Fact]
    public async Task EncounterRisk_OutsideRange_IsRefusedByName()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await SeedNodeAsync(repository);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.SetEncounterRiskAsync(NodeId, 101, "too much"));

            Assert.Contains("between 0 and 100", exception.Message, StringComparison.Ordinal);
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
                repository.SetDramaLocationMetadataAsync(NodeId, true, "room", 101, null, null, null, null, null, null, null, null, null));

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
