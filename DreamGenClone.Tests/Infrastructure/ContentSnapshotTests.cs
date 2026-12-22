using Microsoft.Data.Sqlite;

namespace DreamGenClone.Tests.Infrastructure;

/// <summary>
/// The portable content snapshot: content rows survive, session/runtime rows are emptied, API keys are removed,
/// and the verify command fails when a key, a session row, or a referenced asset is missing.
/// </summary>
public sealed class ContentSnapshotTests
{
    [Fact]
    public async Task Export_CopiesContent_ClearsKeys_AndEmptiesSessionTables()
    {
        var root = Path.Combine(Path.GetTempPath(), $"dgc-content-snapshot-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var sourcePath = Path.Combine(root, "source.db");
            var outPath = Path.Combine(root, "snapshot.db");
            await using (var source = new SqliteConnection($"Data Source={sourcePath};Pooling=False"))
            {
                await source.OpenAsync();
                await ExecuteAsync(source, "CREATE TABLE Templates (Id TEXT PRIMARY KEY, PayloadJson TEXT NOT NULL);");
                await ExecuteAsync(source, "CREATE TABLE Providers (Id TEXT PRIMARY KEY, Name TEXT, ApiKeyEncrypted TEXT);");
                await ExecuteAsync(source, "CREATE TABLE Sessions (Id TEXT PRIMARY KEY, PayloadJson TEXT);");
                await ExecuteAsync(source, "CREATE TABLE RolePlayV2Turns (Id TEXT PRIMARY KEY, SessionId TEXT);");
                await ExecuteAsync(source, "CREATE TABLE SceneImages (Id TEXT PRIMARY KEY, SessionId TEXT);");
                await ExecuteAsync(source, "CREATE INDEX IX_Sessions_Payload ON Sessions (PayloadJson);");
                await ExecuteAsync(source, "INSERT INTO Templates VALUES ('t1', '{}');");
                await ExecuteAsync(source, "INSERT INTO Providers VALUES ('p1', 'Provider', 'enc-key');");
                await ExecuteAsync(source, "INSERT INTO Sessions VALUES ('s1', '{}');");
                await ExecuteAsync(source, "INSERT INTO RolePlayV2Turns VALUES ('u1', 's1');");
                await ExecuteAsync(source, "INSERT INTO SceneImages VALUES ('i1', 's1');");

                var exitCode = await ContentSnapshot.ExportAsync(source, outPath, refreshModelManagerExport: false);
                Assert.Equal(0, exitCode);
            }

            await using var output = new SqliteConnection($"Data Source={outPath};Mode=ReadOnly;Pooling=False");
            await output.OpenAsync();
            Assert.Equal(1L, await ScalarAsync(output, "SELECT COUNT(*) FROM Templates;"));
            Assert.Equal(1L, await ScalarAsync(output, "SELECT COUNT(*) FROM Providers;"));
            Assert.Equal(0L, await ScalarAsync(output,
                "SELECT COUNT(*) FROM Providers WHERE ApiKeyEncrypted IS NOT NULL AND TRIM(ApiKeyEncrypted) <> '';"));
            Assert.Equal(0L, await ScalarAsync(output, "SELECT COUNT(*) FROM Sessions;"));
            Assert.Equal(0L, await ScalarAsync(output, "SELECT COUNT(*) FROM RolePlayV2Turns;"));
            Assert.Equal(0L, await ScalarAsync(output, "SELECT COUNT(*) FROM SceneImages;"));
            Assert.Equal(1L, await ScalarAsync(output,
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'IX_Sessions_Payload';"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Verify_AcceptsCleanSnapshot_AndRejectsKeysSessionRowsAndMissingAssets()
    {
        var root = Path.Combine(Path.GetTempPath(), $"dgc-content-verify-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var sceneRoot = Path.Combine(root, "scene-images");
        var poseRoot = Path.Combine(root, "pose-library");
        Directory.CreateDirectory(Path.Combine(sceneRoot, "assets"));
        Directory.CreateDirectory(poseRoot);
        try
        {
            var dbPath = Path.Combine(root, "snapshot.db");
            await using var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
            await connection.OpenAsync();
            await CreateRequiredContentAsync(connection);

            // A clean snapshot: no keys, no session rows, no unresolved asset reference.
            Assert.Equal(0, await ContentSnapshot.VerifyAsync(dbPath, sceneRoot, poseRoot));

            // Add one provider key, one session row, and one missing asset reference; verify must fail.
            await ExecuteAsync(connection, "INSERT INTO Providers (Id, ApiKeyEncrypted) VALUES ('p-key', 'encrypted');");
            await ExecuteAsync(connection, "CREATE TABLE Sessions (Id TEXT PRIMARY KEY); INSERT INTO Sessions VALUES ('s1');");
            await ExecuteAsync(connection,
                "INSERT INTO SceneAssets (Id, FileRelativePath) VALUES ('a-missing', 'assets/missing-file.png');");

            Assert.Equal(1, await ContentSnapshot.VerifyAsync(dbPath, sceneRoot, poseRoot));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task CreateRequiredContentAsync(SqliteConnection connection)
    {
        var tables = ContentSnapshot.RequiredContentTables
            .Concat(ContentSnapshot.RequiredNonEmptyContentTables)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal);

        foreach (var table in tables)
        {
            var extraColumns = table switch
            {
                "Providers" => ", ApiKeyEncrypted TEXT",
                "SceneAssets" => ", FileRelativePath TEXT",
                "SceneAssetImages" => ", FileRelativePath TEXT, SourceProvenanceJson TEXT",
                "SceneImageReferenceAssets" => ", FileRelativePath TEXT",
                "PosePresets" => ", SkeletonPngPath TEXT, ThumbnailPath TEXT",
                _ => string.Empty,
            };
            await ExecuteAsync(connection, $"CREATE TABLE \"{table}\" (Id TEXT{extraColumns});");
            await ExecuteAsync(connection, $"INSERT INTO \"{table}\" (Id) VALUES ('seed');");
        }
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }
}
