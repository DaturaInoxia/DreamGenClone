using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Seeding;

public sealed class DramaContentSeederTests
{
    private const string PackId = "drama-core";

    [Fact]
    public async Task Seed_Idempotent_SecondRunChangesNothing()
    {
        var db = await DramaTestDb.CreateAsync();
        var contentDir = CreateContentPack();
        try
        {
            await InsertRolePlayGenerationAsync(db);
            var seeder = CreateSeeder(db);

            var first = await seeder.SeedAsync(contentDir);
            Assert.Equal(new[] { "s.one", "s.two" }, first.Inserted);
            Assert.Empty(first.Upgraded);
            Assert.Empty(first.SkippedOperatorEdited);
            Assert.Equal(0, first.Unchanged);

            var stateAfterFirst = await db.PackState.GetAsync(PackId);
            Assert.NotNull(stateAfterFirst);
            Assert.Equal(PackId, stateAfterFirst!.PackId);
            Assert.Equal("1.0.0", stateAfterFirst.PackVersion);

            // Running twice is a no-op: no new versions, nothing overwritten.
            var second = await seeder.SeedAsync(contentDir);
            Assert.Empty(second.Inserted);
            Assert.Empty(second.Upgraded);
            Assert.Empty(second.SkippedOperatorEdited);
            Assert.Equal(2, second.Unchanged);

            var history = await db.Catalog.GetHistoryAsync("Storylet", "s.one");
            Assert.Single(history);
            Assert.Equal(1, history[0].Version);

            var stateAfterSecond = await db.PackState.GetAsync(PackId);
            Assert.NotNull(stateAfterSecond);
            Assert.Equal(stateAfterFirst!.PackHash, stateAfterSecond!.PackHash);

            // The six Drama Model Manager rows exist exactly once.
            Assert.Equal(6, await CountDramaFunctionRowsAsync(db));
        }
        finally
        {
            Cleanup(contentDir);
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Seed_OperatorEditedEntry_IsSkippedAndReported()
    {
        var db = await DramaTestDb.CreateAsync();
        var contentDir = CreateContentPack();
        try
        {
            await InsertRolePlayGenerationAsync(db);
            var seeder = CreateSeeder(db);

            await seeder.SeedAsync(contentDir);

            await db.Catalog.EditAsync(new DramaCatalogEntry(
                "Storylet", "s.one", 0, "Global", DramaCatalogStatus.Active, DramaCatalogOrigin.Operator,
                null, "Operator title", "Operator description", "{\"source\":[]}", "{\"op\":true}", "op-hash",
                DateTime.UtcNow, "operator"));

            var second = await seeder.SeedAsync(contentDir);
            Assert.Empty(second.Inserted);
            Assert.Empty(second.Upgraded);
            Assert.Equal(new[] { "s.one" }, second.SkippedOperatorEdited);
            Assert.Equal(1, second.Unchanged); // s.two is untouched

            var current = await db.Catalog.GetCurrentAsync("Storylet", "s.one");
            Assert.NotNull(current);
            Assert.Equal(DramaCatalogOrigin.Operator, current!.Origin);
            Assert.Equal("op-hash", current.PayloadHash);
        }
        finally
        {
            Cleanup(contentDir);
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task Seed_MissingRolePlayGeneration_ThrowsDrSeed002()
    {
        var db = await DramaTestDb.CreateAsync();
        var contentDir = CreateContentPack();
        try
        {
            // Deliberately no RolePlayGeneration row (InitializeAsync seeds one; remove it).
            await DeleteRolePlayGenerationAsync(db);
            var seeder = CreateSeeder(db);

            var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => seeder.SeedAsync(contentDir));

            Assert.Equal("DRAMA-SEED-002", ex.Code);
            Assert.Contains("RolePlayGeneration", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(contentDir);
            await db.DisposeAsync();
        }
    }

    private static DramaContentSeeder CreateSeeder(DramaTestDb db)
        => new(db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);

    private static string CreateContentPack()
    {
        var dir = Path.Combine(Path.GetTempPath(), "drama-content-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "Storylet"));

        File.WriteAllText(
            Path.Combine(dir, "pack.json"),
            ContentPackFormat.WriteManifest(new ContentPackManifest(PackId, "1.0.0", "2026-11-03T00:00:00Z", 2, "ignored")));

        File.WriteAllText(
            Path.Combine(dir, "Storylet", "s.one.md"),
            ContentPackFormat.WriteEntry(new ContentPackEntry(
                "Storylet", "s.one", "Global", "One", "Description one", "- generated: test", "{\"payload\":1}")));

        File.WriteAllText(
            Path.Combine(dir, "Storylet", "s.two.md"),
            ContentPackFormat.WriteEntry(new ContentPackEntry(
                "Storylet", "s.two", "Global", "Two", "Description two", "- generated: test", "{\"payload\":2}")));

        return dir;
    }

    private static async Task InsertRolePlayGenerationAsync(DramaTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO FunctionModelDefaults (Id, FunctionName, ModelId, Temperature, TopP, MaxTokens, ThinkingMode, UpdatedUtc)
            VALUES ('rpg-id', 'RolePlayGeneration', 'model-1', 0.7, 0.9, 4000, 2, '2026-11-03T00:00:00.0000000Z');
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteRolePlayGenerationAsync(DramaTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM FunctionModelDefaults WHERE FunctionName = 'RolePlayGeneration';";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> CountDramaFunctionRowsAsync(DramaTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM FunctionModelDefaults
            WHERE FunctionName IN ('DramaRender','DramaNarrativeClose','DramaVerifier','DramaExtraction','DramaGenesis','DramaContentConversion');
            """;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static void Cleanup(string dir)
    {
        if (Directory.Exists(dir))
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
