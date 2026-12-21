using DreamGenClone.SessionHarness;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Tests.Harness;

public sealed class WorkingDatabaseTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"wd-{Guid.NewGuid():N}");
    private string SourcePath => Path.Combine(_dir, "source.db");

    public WorkingDatabaseTests() => Directory.CreateDirectory(_dir);

    [Fact]
    public async Task CreateAsync_CopiesSchemaAndRows()
    {
        CreateSource(3);

        var target = Path.Combine(_dir, "target.db");
        var connectionString = await WorkingDatabase.CreateAsync(SourcePath, target, CancellationToken.None);

        Assert.Equal($"Data Source={target}", connectionString);
        Assert.Equal(3, CountRows(target));
    }

    [Fact]
    public async Task CreateAsync_RefusesMissingSource()
    {
        var missing = Path.Combine(_dir, "nope.db");
        var ex = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            WorkingDatabase.CreateAsync(missing, Path.Combine(_dir, "target.db"), CancellationToken.None));

        Assert.Contains("nope.db", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateAsync_RefusesExistingTarget()
    {
        CreateSource(1);
        var target = Path.Combine(_dir, "target.db");
        File.WriteAllText(target, "x");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            WorkingDatabase.CreateAsync(SourcePath, target, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_DoesNotMutateSource()
    {
        CreateSource(2);
        var before = WorkingDatabase.HashFile(SourcePath);
        var target = Path.Combine(_dir, "target.db");

        await WorkingDatabase.CreateAsync(SourcePath, target, CancellationToken.None);

        Assert.Equal(before, WorkingDatabase.HashFile(SourcePath));
    }

    [Fact]
    public void HashFile_ReturnsLowercaseSha256Hex()
    {
        var path = Path.Combine(_dir, "h.bin");
        File.WriteAllText(path, "abc");

        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            WorkingDatabase.HashFile(path));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch
        {
            // Best-effort cleanup of a temp directory.
        }
    }

    private void CreateSource(int rows)
    {
        using var connection = new SqliteConnection($"Data Source={SourcePath};Pooling=False");
        connection.Open();
        using (var create = connection.CreateCommand())
        {
            create.CommandText = "CREATE TABLE t (id INTEGER PRIMARY KEY, name TEXT NOT NULL);";
            create.ExecuteNonQuery();
        }

        for (var i = 1; i <= rows; i++)
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = "INSERT INTO t (id, name) VALUES ($id, $name);";
            insert.Parameters.AddWithValue("$id", i);
            insert.Parameters.AddWithValue("$name", $"row{i}");
            insert.ExecuteNonQuery();
        }
    }

    private static int CountRows(string path)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM t;";
        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
