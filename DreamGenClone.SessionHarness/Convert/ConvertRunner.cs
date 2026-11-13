using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.SessionHarness.Convert;

/// <summary>Result of a <c>convert</c> run: the written pack plus the working database copy the converters read.</summary>
internal sealed record ConvertResult(
    string OutDir,
    string WorkingDb,
    int EntryCount,
    IReadOnlyList<ContentPackEntry> Entries);

/// <summary>
/// B-170 T-S2-17: runs the deterministic CP-1 converters over a database copy and writes the Drama content pack.
/// The source database is never written; the copy follows <see cref="WorkingDatabase.CreateAsync"/> (SQLite online backup).
/// </summary>
internal static class ConvertRunner
{
    private const string PackId = "drama-core";
    // Kept in step with the committed pack.json (the previous regeneration shipped 1.2.2 without updating this
    // constant). W7 changes content, not the pack identity, so the version stays and the payload hashes carry the change.
    private const string PackVersion = "1.2.2";

    internal static async Task<ConvertResult> RunAsync(string sourceDb, string outDir, CancellationToken ct)
    {
        Directory.CreateDirectory(outDir);

        var workingDb = Path.Combine(outDir, "working", "session.db");
        var connectionString = await WorkingDatabase.CreateAsync(sourceDb, workingDb, ct).ConfigureAwait(false);

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);

        var entries = new List<ContentPackEntry>();
        entries.AddRange(await ToneProfileConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await StyleProfileConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await RoleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await BoundaryConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await EventTypeConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(EngineContentConverter.Convert());
        entries.AddRange(OriginTypeConverter.Convert());
        entries.AddRange(DriftRuleConverter.Convert());
        entries.AddRange(VocabularyConverter.Convert());
        entries.AddRange(await CharacterPresetConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await CharacterDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await KnowledgeFactTypeConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ArcRecognizerConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await LadderConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ClosingStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await WorldStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(AmbientStoryletConverter.Convert());
        entries.AddRange(CampgroundStoryletConverter.Convert());
        entries.AddRange(await TendencyBundleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ThemeStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ScenarioSetupConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await AgendaStoryletConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await ReasonDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await DimensionDefinitionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        
        entries.AddRange(await GenesisRuleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await CompatibilityRuleConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await GenesisContradictionConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(await GenesisRequirementConverter.ConvertAsync(connection, ct).ConfigureAwait(false));
        entries.AddRange(PrologueContentConverter.Convert());

        // Validate every payload before a single file is written.
        foreach (var entry in entries)
        {
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        var ordered = entries
            .OrderBy(e => e.Kind, StringComparer.Ordinal)
            .ThenBy(e => e.EntryId, StringComparer.Ordinal)
            .ToList();

        foreach (var entry in ordered)
        {
            var kindDir = Path.Combine(outDir, entry.Kind);
            Directory.CreateDirectory(kindDir);
            var file = Path.Combine(kindDir, $"{entry.EntryId}.md");
            await File.WriteAllTextAsync(file, ContentPackFormat.WriteEntry(entry), ct).ConfigureAwait(false);
        }

        var payloadHashes = ordered.Select(e => ContentPackFormat.Sha256Hex(e.PayloadJson)).ToList();
        var packHash = ContentPackFormat.ComputePackHash(payloadHashes);
        var manifest = new ContentPackManifest(PackId, PackVersion, DateTime.UtcNow.ToString("O"), ordered.Count, packHash);
        await File.WriteAllTextAsync(Path.Combine(outDir, "pack.json"), ContentPackFormat.WriteManifest(manifest), ct).ConfigureAwait(false);

        Console.WriteLine($"convert: {ordered.Count} entry(s) written to {outDir}");
        foreach (var group in ordered.GroupBy(e => e.Kind, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        Console.WriteLine($"  pack.json: {ordered.Count} entries, pack hash {packHash}");

        return new ConvertResult(outDir, workingDb, ordered.Count, ordered);
    }
}
