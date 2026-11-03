using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 FR-1/FR-2 persistence: real SQLite, additive schema, idempotent import that bumps the plan version, prose the
/// sheet never silently replaces, the single-primary rule, and the <c>(SessionId, CharacterId)</c> actor row.
/// </summary>
public sealed class SpatialRepositoryTests
{
    [Fact]
    public async Task EnsureSchemaCreatesEverySpatialTable()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            await repository.EnsureSchemaAsync();

            await using var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN
                ('SpatialPlans','SpatialRooms','SpatialOpenings','SpatialAnchors','SpatialVantages',
                 'SpatialExteriorZones','SpatialPaths','SpatialPathStops','ActorVantages');
                """;
            Assert.Equal(9, Convert.ToInt32(await command.ExecuteScalarAsync()));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task AnImportIsIdempotent_AndReimportBumpsThePlanVersion()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var sheet = SpatialSheetFixture.Load();

            var first = await repository.ImportLayoutAsync(sheet);
            Assert.Equal(1, first.PlanVersion);

            var second = await repository.ImportLayoutAsync(sheet);
            Assert.Equal(2, second.PlanVersion);

            var layout = await repository.GetLayoutAsync(sheet.Plan.Id);
            Assert.NotNull(layout);
            Assert.Equal(5, layout!.Rooms.Count);
            Assert.Equal(11, layout.Openings.Count);
            Assert.Equal(9, layout.Vantages.Count);
            Assert.Single(layout.Paths);
            Assert.Equal(2, layout.PathStops.Count);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ReimportUpdatesGeometry_ButNeverSilentlyOverwritesAuthoredProse()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            await repository.ImportLayoutAsync(sheet);

            var vantage = await repository.GetVantageAsync("hw-kitchen-sliders-out");
            await repository.UpsertVantageAsync(vantage! with { ViewContext = "Operator-edited prose that must survive." });

            var reimport = await repository.ImportLayoutAsync(sheet);

            var after = await repository.GetVantageAsync("hw-kitchen-sliders-out");
            Assert.Equal("Operator-edited prose that must survive.", after!.ViewContext);
            Assert.Contains("hw-kitchen-sliders-out", reimport.ProsePreservedVantageIds);

            // Geometry and frame ids ARE the sheet's to update.
            var anchor = sheet.AnchorById("bbq")!;
            var moved = sheet with
            {
                Anchors = sheet.Anchors.Select(candidate =>
                    candidate.Id == "bbq" ? candidate with { X = 0.81 } : candidate).ToList()
            };
            Assert.Equal(0.86, anchor.X);
            await repository.ImportLayoutAsync(moved);
            var loaded = await repository.GetLayoutAsync(sheet.Plan.Id);
            Assert.Equal(0.81, loaded!.AnchorById("bbq")!.X);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task TheSinglePrimaryRuleHolds_ForTheRepositoryWriter()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            await repository.ImportLayoutAsync(sheet);

            var vantages = await repository.ListVantagesAsync(SpatialSheetFixture.Room(sheet, "kitchen").LocationNodeId);
            var primary = Assert.Single(vantages, vantage => vantage.IsPrimary);
            Assert.Equal("hw-kitchen-archway", primary.Id);

            await repository.SetVantagePrimaryAsync("hw-kitchen-sliders-out", true);

            vantages = await repository.ListVantagesAsync(SpatialSheetFixture.Room(sheet, "kitchen").LocationNodeId);
            primary = Assert.Single(vantages, vantage => vantage.IsPrimary);
            Assert.Equal("hw-kitchen-sliders-out", primary.Id);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ASecondRoomForOneNode_IsRefusedByTheSchema()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            await repository.ImportLayoutAsync(sheet);
            var existing = await repository.GetRoomForNodeAsync(SpatialSheetFixture.Room(sheet, "bedroom").LocationNodeId);

            await Assert.ThrowsAsync<SqliteException>(() => repository.UpsertRoomAsync(
                existing! with { Id = "second-bedroom", Name = "Second Bedroom" }));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ActorVantages_AreKeyedBySessionAndCharacter_AndClear()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var setUtc = new DateTime(2026, 10, 31, 20, 0, 0, DateTimeKind.Utc);
            await repository.SetActorVantageAsync(new ActorVantage(
                "session-1", "character-1", "bedroom-node", "hw-bedroom-door", "operator", setUtc));
            await repository.SetActorVantageAsync(new ActorVantage(
                "session-1", "character-2", "kitchen-node", "hw-kitchen-archway", "operator", setUtc));

            var first = await repository.GetActorVantageAsync("session-1", "character-1");
            Assert.NotNull(first);
            Assert.Equal("hw-bedroom-door", first!.VantageId);
            Assert.Equal(setUtc, first.SetUtc);

            // Same key replaces, it never duplicates.
            await repository.SetActorVantageAsync(new ActorVantage(
                "session-1", "character-1", "kitchen-node", "hw-kitchen-sliders-out", "operator", setUtc.AddMinutes(1)));
            Assert.Equal(2, (await repository.ListActorVantagesAsync("session-1")).Count);
            Assert.Equal("hw-kitchen-sliders-out", (await repository.GetActorVantageAsync("session-1", "character-1"))!.VantageId);

            await repository.ClearActorVantageAsync("session-1", "character-1");
            Assert.Null(await repository.GetActorVantageAsync("session-1", "character-1"));
            Assert.Single(await repository.ListActorVantagesAsync("session-1"));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task VantageFrameLists_RoundTripThroughTheJsonColumns()
    {
        var (repository, dbPath) = CreateRepository();
        try
        {
            var sheet = SpatialSheetFixture.Load();
            await repository.ImportLayoutAsync(sheet);

            var vantage = await repository.GetVantageAsync("hw-kitchen-sliders-out");
            Assert.NotNull(vantage);
            Assert.Contains("bbq", vantage!.InFrameAnchorIds);
            Assert.Contains("sink", vantage.BehindCameraAnchorIds);
            Assert.NotEmpty(vantage.OffFrameAnchorIds);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    private static (SpatialRepository Repository, string DbPath) CreateRepository()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"spatial-b169-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        return (new SpatialRepository(options), dbPath);
    }

    private static void Cleanup(string dbPath)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(dbPath + suffix); } catch { }
        }
    }
}
