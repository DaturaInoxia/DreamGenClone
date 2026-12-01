using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.SessionHarness;

/// <summary>
/// Rebuilds a content pack's <c>pack.json</c> manifest from the entry files actually on disk. The pack directory is the
/// union of the deterministic converter output (<c>convert</c>) and authored entries past sessions added directly (the
/// act chain, the act situations, the engine fact types) — the converter's own manifest only counts what it wrote, so a
/// pack whose authored half grew needs its manifest rebuilt from the directory. Every entry file is read through
/// <see cref="ContentPackFormat.ReadEntry"/> (which validates the file format), every payload through
/// <see cref="PayloadSchemaValidator.Validate"/>, duplicate kind+entryId pairs are a named failure, and the manifest is
/// written with the same count/hash recipe <c>convert</c> uses: the ordinal-sorted entry payload hashes, concatenated,
/// SHA-256, lowercase hex. Generated output stays generated: the manifest is never hand-edited.
/// </summary>
internal static class PackManifest
{
    internal static async Task<int> RunAsync(string packDir, string version, string? packId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            throw new HarnessUsageException("--version must be a non-empty pack version.");
        }

        var manifestPath = Path.Combine(packDir, "pack.json");
        string resolvedPackId;
        if (string.IsNullOrWhiteSpace(packId))
        {
            if (!File.Exists(manifestPath))
            {
                throw new HarnessUsageException(
                    $"'{packDir}' has no pack.json to read the pack id from; pass --pack-id explicitly.");
            }

            var existing = ContentPackFormat.ReadManifest(await File.ReadAllTextAsync(manifestPath, ct));
            resolvedPackId = existing.PackId;
        }
        else
        {
            resolvedPackId = packId;
        }

        var separator = Path.DirectorySeparatorChar.ToString();
        var files = Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}working{separator}", StringComparison.Ordinal))
            .ToList();

        if (files.Count == 0)
        {
            throw new HarnessUsageException($"'{packDir}' contains no entry files; nothing to manifest.");
        }

        var entries = new List<ContentPackEntry>(files.Count);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(await File.ReadAllTextAsync(file, ct));
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(entry);
        }

        var duplicates = entries
            .GroupBy(entry => (entry.Kind, entry.EntryId))
            .Where(group => group.Count() > 1)
            .ToList();
        if (duplicates.Count > 0)
        {
            var names = string.Join(", ", duplicates.Select(group => $"'{group.Key.Kind}/{group.Key.EntryId}'"));
            throw new InvalidOperationException(
                $"The pack directory carries duplicate entries: {names}. Two files claim the same kind and id; no "
                + "manifest was written.");
        }

        var ordered = entries
            .OrderBy(entry => entry.Kind, StringComparer.Ordinal)
            .ThenBy(entry => entry.EntryId, StringComparer.Ordinal)
            .ToList();

        var payloadHashes = ordered.Select(entry => ContentPackFormat.Sha256Hex(entry.PayloadJson)).ToList();
        var packHash = ContentPackFormat.ComputePackHash(payloadHashes);
        var manifest = new ContentPackManifest(
            resolvedPackId,
            version,
            DateTime.UtcNow.ToString("O"),
            ordered.Count,
            packHash);
        await File.WriteAllTextAsync(manifestPath, ContentPackFormat.WriteManifest(manifest), ct);

        Console.WriteLine($"pack-manifest: {ordered.Count} entries, pack {resolvedPackId}@{version}, hash {packHash}");
        foreach (var group in ordered.GroupBy(entry => entry.Kind, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        return 0;
    }
}
