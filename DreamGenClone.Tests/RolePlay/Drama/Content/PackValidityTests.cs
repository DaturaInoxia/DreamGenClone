using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// T-S2-25: the committed content pack must be internally consistent. Every entry file re-parses to the same entry the
/// manifest describes, its payload passes <see cref="PayloadSchemaValidator"/>, and every entry carries provenance. The
/// pack is a deliverable (the seeder reads it), so a broken pack must fail the default suite rather than a runtime.
/// </summary>
public sealed class PackValidityTests
{
    private const string PackRelativePath = "content/drama";

    [Fact]
    public void Pack_ManifestAndEntryFiles_Agree()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var manifestPath = Path.Combine(packDir, "pack.json");
        Assert.True(File.Exists(manifestPath), $"The content pack is missing: {manifestPath}");

        var manifest = ContentPackFormat.ReadManifest(File.ReadAllText(manifestPath));
        Assert.False(string.IsNullOrWhiteSpace(manifest.PackId));
        Assert.False(string.IsNullOrWhiteSpace(manifest.PackVersion));

        var files = Directory
            .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(manifest.EntryCount, files.Count);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var entry = ContentPackFormat.ReadEntry(text);

            // The file round-trips: re-serializing the parsed entry reproduces the file text (R-5).
            Assert.Equal(ContentPackFormat.WriteEntry(entry), text);

            // The entry is schema-valid for its kind.
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);

            // Provenance is mandatory: an entry with no source cannot be reviewed.
            Assert.False(
                string.IsNullOrWhiteSpace(entry.SourceJson),
                $"Entry {entry.Kind}/{entry.EntryId} has no provenance.");

            // The file lives under its kind directory and is named by its entry id.
            var expected = Path.Combine(packDir, entry.Kind, entry.EntryId + ".md");
            Assert.Equal(Path.GetFullPath(expected), Path.GetFullPath(file), ignoreCase: true);
        }
    }

    [Fact]
    public void Pack_ManifestHash_MatchesTheEntryPayloads()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var manifest = ContentPackFormat.ReadManifest(File.ReadAllText(Path.Combine(packDir, "pack.json")));

        var payloadHashes = Directory
            .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Select(file => ContentPackFormat.Sha256Hex(
                ContentPackFormat.ReadEntry(File.ReadAllText(file)).PayloadJson));

        Assert.Equal(manifest.PackHash, ContentPackFormat.ComputePackHash(payloadHashes));
    }

    [Fact]
    public void Pack_HasDistinctEntryIdsPerKind()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var files = Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories).ToList();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.True(
                seen.Add(entry.Kind + "/" + entry.EntryId),
                $"Duplicate content pack entry: {entry.Kind}/{entry.EntryId}.");
        }
    }

    [Fact]
    public void Pack_Provenance_NamesASourceForEveryEntry()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            using var document = JsonDocument.Parse(entry.SourceJson);
            Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
            Assert.True(
                document.RootElement.GetArrayLength() > 0,
                $"Entry {entry.Kind}/{entry.EntryId} has an empty provenance list.");
        }
    }
}
