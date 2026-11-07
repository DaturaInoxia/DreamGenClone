using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.SessionHarness;

/// <summary>
/// B-177 (S1): makes a consistent working copy of a database via SQLite's online backup. The source is opened
/// read-only and is never written. Returns the working-copy connection string.
/// </summary>
internal static class WorkingDatabase
{
    internal static async Task<string> CreateAsync(string sourcePath, string targetPath, CancellationToken ct)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException($"Source database not found: {sourcePath}", sourcePath);
        }

        if (File.Exists(targetPath))
        {
            throw new InvalidOperationException($"Target database already exists: {targetPath}");
        }

        var targetDir = Path.GetDirectoryName(Path.GetFullPath(targetPath));
        if (!string.IsNullOrEmpty(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        await using (var source = new SqliteConnection($"Data Source={sourcePath};Mode=ReadOnly;Pooling=False"))
        {
            await source.OpenAsync(ct).ConfigureAwait(false);
            await using (var target = new SqliteConnection($"Data Source={targetPath};Pooling=False"))
            {
                await target.OpenAsync(ct).ConfigureAwait(false);
                source.BackupDatabase(target);
            }
        }

        return $"Data Source={targetPath}";
    }

    internal static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return System.Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
