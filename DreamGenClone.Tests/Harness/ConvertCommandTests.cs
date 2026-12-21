using System.Security.Cryptography;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.SessionHarness.Convert;
using DreamGenClone.Tests.RolePlay.Drama.Migration;

namespace DreamGenClone.Tests.Harness;

public sealed class ConvertCommandTests
{
    [Fact]
    public async Task ConvertRunner_CopiesTheDatabase_AndWritesValidEntriesWithProvenance()
    {
        var db = await MigrationTestDb.CreateAsync();
        var outDir = Path.Combine(Path.GetTempPath(), $"drama-convert-{Guid.NewGuid():N}");
        try
        {
            await db.SeedAsync();
            // S1 (FINISH-SYSTEM-DESIGN): the finish vocabulary's legacy rows, seeded through the app's own services. The
            // converter refuses a database without them, so the whole-pack fixture has to carry them.
            await db.SeedFinishVocabularyAsync();
            // The agenda converter derives each beat's propensity from its semantic event's stat rows, so the
            // whole-pack fixture needs one row per enacted event (the per-converter tests still seed only near-discovery).
            await db.SeedAgendaSemanticMappingsAsync();
            var sourceHashBefore = HashFile(db.DbPath);

            var result = await ConvertRunner.RunAsync(db.DbPath, outDir, CancellationToken.None);

            // The source database is copied (not written): it is byte-identical after the run.
            Assert.Equal(sourceHashBefore, HashFile(db.DbPath));
            Assert.True(File.Exists(Path.Combine(outDir, "working", "session.db")));

            Assert.True(result.EntryCount > 0);
            Assert.True(File.Exists(Path.Combine(outDir, "pack.json")));
            Assert.True(Directory.Exists(Path.Combine(outDir, "IntensityRung")));
            Assert.True(Directory.Exists(Path.Combine(outDir, "FactType")));

            var manifest = ContentPackFormat.ReadManifest(await File.ReadAllTextAsync(Path.Combine(outDir, "pack.json")));
            Assert.Equal(result.EntryCount, manifest.EntryCount);

            // Every written entry file re-parses byte-for-byte, validates, and carries provenance.
            foreach (var entry in result.Entries)
            {
                var file = Path.Combine(outDir, entry.Kind, $"{entry.EntryId}.md");
                var text = await File.ReadAllTextAsync(file);
                var reparsed = ContentPackFormat.ReadEntry(text);
                Assert.Equal(ContentPackFormat.WriteEntry(entry), text);
                Assert.Equal(entry, reparsed);

                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
                Assert.False(string.IsNullOrWhiteSpace(entry.SourceJson));
            }
        }
        finally
        {
            await db.DisposeAsync();
            DeleteDirectory(outDir);
        }
    }

    private static string HashFile(string path)
    {
        // FileShare.ReadWrite: SQLite may still hold a handle to the temp database when another test in the same
        // collection runs concurrently, and File.ReadAllBytes (share=Read) fails on it.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void DeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
        }
    }
}
