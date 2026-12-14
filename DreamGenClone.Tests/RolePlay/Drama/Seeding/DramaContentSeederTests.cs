using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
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

    /// <summary>
    /// D-077 (2026-11-26): THE SEEDER MUST NOT WRITE WHAT IT CANNOT READ BACK. One bad enum value used to seed clean and take the
    /// whole pack down at the next load, with nothing naming the file. This pack carries a valid entry and an invalid one; the seed
    /// must refuse the whole pack, name the entry, and store nothing - not the good entry either.
    /// </summary>
    [Fact]
    public async Task AnInvalidPayload_IsRefusedAtSeedTime_AndNothingIsWritten()
    {
        var db = await DramaTestDb.CreateAsync();
        var dir = CreateContentPack();
        try
        {
            await InsertRolePlayGenerationAsync(db);
            Directory.CreateDirectory(Path.Combine(dir, "FactType"));
            File.WriteAllText(
                Path.Combine(dir, "FactType", "bad.enum.md"),
                ContentPackFormat.WriteEntry(new ContentPackEntry(
                    "FactType",
                    "bad.enum",
                    "Global",
                    "Bad enum",
                    "A fact type whose outcome class does not exist",
                    "- generated: test",
                    """
                    {"category":"LoadBearing","observability":"Observable","outcomeClass":"Movement","args":[],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"never"}
                    """)));

            var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => CreateSeeder(db).SeedAsync(dir));

            Assert.Equal("DRAMA-SEED-004", exception.Code);
            Assert.Contains("bad.enum", exception.Message, StringComparison.Ordinal);
            Assert.Contains("outcomeClass", exception.Message, StringComparison.Ordinal);

            // Nothing stored: not the invalid entry, and not the two valid ones that came before it in the directory.
            Assert.Empty(await db.Catalog.GetHistoryAsync("FactType", "bad.enum"));
            Assert.Empty(await db.Catalog.GetHistoryAsync("Storylet", "s.one"));
            Assert.Empty(await db.Catalog.GetHistoryAsync("Storylet", "s.two"));
            Assert.Null(await db.PackState.GetAsync(PackId));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>
    /// D-077 (2026-11-26): PRUNE WHAT CANNOT BE READ. A row seeded before a schema tightened - or a retired row left behind - is
    /// invisible until the next load and then takes the pack down. Re-seeding must remove it, not leave it for the loader.
    /// </summary>
    [Fact]
    public async Task ARowWhosePayloadNoLongerValidates_IsPrunedOnTheNextSeed()
    {
        var db = await DramaTestDb.CreateAsync();
        var dir = CreateContentPack();
        try
        {
            await InsertRolePlayGenerationAsync(db);
            var seeder = CreateSeeder(db);
            await seeder.SeedAsync(dir);

            // Corrupt the stored row the way a tightened schema would: the file is fine, the row is not.
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    UPDATE DramaCatalogEntries
                    SET PayloadJson = '{"category":"LoadBearing","observability":"Observable","outcomeClass":"Nonsense"}'
                    WHERE Kind = 'Storylet' AND EntryId = 's.two';
                    """;
                await command.ExecuteNonQueryAsync();
            }

            await seeder.SeedAsync(dir);

            Assert.Empty(await db.Catalog.GetHistoryAsync("Storylet", "s.two"));
            Assert.NotEmpty(await db.Catalog.GetHistoryAsync("Storylet", "s.one"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>
    /// 2026-12-03 incident (pack 1.9.27): a content change wrote a NEW version of an entry while the previous version
    /// became unreadable under the current validator (a new required class in `perClass`). The prune judged the RETIRED
    /// row stale and then deleted every version of that entry id - including the valid version the seed had just
    /// written - so the kind had no row at all and every Drama step failed with DRAMA-CFG-001 "Required catalog entry is
    /// missing". Only the active row can take a load down, and only that row may be pruned.
    /// </summary>
    [Fact]
    public async Task AnUnreadableRetiredVersion_DoesNotTakeTheActiveEntryDown()
    {
        var db = await DramaTestDb.CreateAsync();
        var dir = CreateContentPack();
        try
        {
            await InsertRolePlayGenerationAsync(db);
            var seeder = CreateSeeder(db);
            await seeder.SeedAsync(dir);

            // A content change: s.two gets a different (valid) payload, so the seed writes version 2 and retires version 1.
            File.WriteAllText(
                Path.Combine(dir, "Storylet", "s.two.md"),
                ContentPackFormat.WriteEntry(new ContentPackEntry(
                    "Storylet", "s.two", "Global", "Two (updated)", "Description two", "- generated: test",
                    PayloadOf("act.grind.bare"))));
            var upgrade = await seeder.SeedAsync(dir);
            Assert.Equal(new[] { "s.two" }, upgrade.Upgraded);
            Assert.Equal(2, (await db.Catalog.GetCurrentAsync("Storylet", "s.two"))!.Version);

            // The retired version 1 is now unreadable under the current validator - the shape a tightened schema leaves.
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    UPDATE DramaCatalogEntries
                    SET PayloadJson = '{"category":"LoadBearing","observability":"Observable","outcomeClass":"Nonsense"}'
                    WHERE Kind = 'Storylet' AND EntryId = 's.two' AND Version = 1;
                    """;
                await command.ExecuteNonQueryAsync();
            }

            await seeder.SeedAsync(dir);

            // The active row survives: the entry is still resolvable, which is what DRAMA-CFG-001 depends on.
            var current = await db.Catalog.GetCurrentAsync("Storylet", "s.two");
            Assert.NotNull(current);
            Assert.Equal(DramaCatalogStatus.Active, current!.Status);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>D-077: a payload from the shipped pack, so a fixture seeds something the engine can read back.</summary>
    private static string PayloadOf(string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        return ContentPackFormat.ReadEntry(File.ReadAllText(file)).PayloadJson;
    }

    private static string CreateContentPack()
    {
        var dir = Path.Combine(Path.GetTempPath(), "drama-content-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "Storylet"));

        File.WriteAllText(
            Path.Combine(dir, "pack.json"),
            ContentPackFormat.WriteManifest(new ContentPackManifest(PackId, "1.0.0", "2026-11-03T00:00:00Z", 2, "ignored")));

        // D-077 (2026-11-26): these fixtures used to write `{"payload":1}` - payloads the engine cannot read back, which is
        // exactly what the seeder now refuses. A seeding fixture must carry a payload that could actually be seeded, so these
        // two entries reuse a shipped storylet's payload verbatim.
        var storyletPayload = PayloadOf("world.gather");
        File.WriteAllText(
            Path.Combine(dir, "Storylet", "s.one.md"),
            ContentPackFormat.WriteEntry(new ContentPackEntry(
                "Storylet", "s.one", "Global", "One", "Description one", "- generated: test", storyletPayload)));

        File.WriteAllText(
            Path.Combine(dir, "Storylet", "s.two.md"),
            ContentPackFormat.WriteEntry(new ContentPackEntry(
                "Storylet", "s.two", "Global", "Two", "Description two", "- generated: test", storyletPayload)));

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
