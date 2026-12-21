using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;

/// <summary>
/// B-170 DATA-MODEL section 2.2: the seeder's outcome report. The changed/skipped sets list entry ids; the common
/// <c>unchanged</c> case is a count, matching the <c>DramaContentPackState.ReportJson</c> shape.
/// </summary>
public sealed record DramaSeedReport(
    IReadOnlyList<string> Inserted,
    IReadOnlyList<string> Upgraded,
    IReadOnlyList<string> SkippedOperatorEdited,
    int Unchanged);

/// <summary>
/// B-170 T-S2-15 (DATA-MODEL sections 2.1, 2.2, 10, 11): the idempotent Drama content seeder. It seeds the six Drama
/// <see cref="AppFunction"/> Model Manager rows (copying the <see cref="AppFunction.RolePlayGeneration"/> model; fails
/// with <c>DRAMA-SEED-002</c> when that row is missing) and then seeds every entry of the versioned content pack
/// (<c>content/drama/</c>) through <see cref="IDramaCatalogStore.SeedAsync"/> (R-5: operator edits are never
/// overwritten). Pack bookkeeping is recorded through <see cref="DramaContentPackStateRepository"/>. Running twice is a
/// no-op: the store leaves unchanged entries alone and existing Model Manager rows are never changed.
/// </summary>
public sealed class DramaContentSeeder
{
    // A reasoning model can spend an 8000-token budget entirely on reasoning_content and emit no content at all.
    private const int JudgingRoleMinimumMaxTokens = 16000;

    private static readonly AppFunction[] DramaFunctions =
    {
        AppFunction.DramaRender,
        AppFunction.DramaNarrativeClose,
        AppFunction.DramaVerifier,
        AppFunction.DramaExtraction,
        AppFunction.DramaGenesis,
        AppFunction.DramaContentConversion,
    };

    private readonly IDramaCatalogStore _catalog;
    private readonly DramaContentPackStateRepository _packState;
    private readonly string _connectionString;
    private readonly ILogger<DramaContentSeeder> _logger;

    public DramaContentSeeder(
        IDramaCatalogStore catalog,
        DramaContentPackStateRepository packState,
        IOptions<PersistenceOptions> options,
        ILogger<DramaContentSeeder> logger)
    {
        _catalog = catalog;
        _packState = packState;
        _connectionString = options.Value.ConnectionString;
        _logger = logger;
    }

    public async Task<DramaSeedReport> SeedAsync(string dramaContentDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dramaContentDirectory))
            throw new ArgumentException("Content directory is required.", nameof(dramaContentDirectory));

        await SeedModelManagerRowsAsync(cancellationToken);

        var manifestPath = Path.Combine(dramaContentDirectory, "pack.json");
        if (!File.Exists(manifestPath))
        {
            _logger.LogInformation("No Drama content pack found at {ContentDirectory}; nothing to seed.", dramaContentDirectory);
            return new DramaSeedReport([], [], [], 0);
        }

        var manifest = ContentPackFormat.ReadManifest(await File.ReadAllTextAsync(manifestPath, cancellationToken));

        var entries = ReadEntries(dramaContentDirectory);

        // D-077 (2026-11-26): VALIDATE BEFORE WRITING. The seeder used to store whatever JSON it found, including payloads the
        // engine cannot deserialise - one bad enum value (`outcomeClass: "Movement"`) was written to the row, the pack seeded
        // "clean", and the failure surfaced at the next load instead, where it took the whole pack down. A payload that cannot
        // be read back is not content: it is refused here, before any row is touched, with the file and the field named.
        ValidateEntries(dramaContentDirectory, entries);

        var payloadHashes = new List<string>(entries.Count);
        foreach (var entry in entries)
        {
            payloadHashes.Add(ContentPackFormat.Sha256Hex(entry.PayloadJson));
        }

        var packHash = ContentPackFormat.ComputePackHash(payloadHashes);

        var inserted = new List<string>();
        var upgraded = new List<string>();
        var skippedOperatorEdited = new List<string>();
        var unchanged = 0;

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var packEntry = new DramaCatalogEntry(
                entry.Kind,
                entry.EntryId,
                0,
                entry.Scope,
                DramaCatalogStatus.Active,
                DramaCatalogOrigin.ContentPack,
                manifest.PackVersion,
                entry.Title,
                entry.Description,
                entry.SourceJson,
                entry.PayloadJson,
                payloadHashes[i],
                DateTime.UtcNow,
                "seeder:" + manifest.PackVersion);

            var result = await _catalog.SeedAsync(packEntry, cancellationToken);
            switch (result.Outcome)
            {
                case DramaSeedOutcome.Inserted:
                    inserted.Add(entry.EntryId);
                    break;
                case DramaSeedOutcome.Upgraded:
                    upgraded.Add(entry.EntryId);
                    break;
                case DramaSeedOutcome.SkippedOperatorEdited:
                    skippedOperatorEdited.Add(entry.EntryId);
                    break;
                case DramaSeedOutcome.Unchanged:
                    unchanged++;
                    break;
            }
        }

        // PRUNE (2026-11-24): a pack entry that has been DELETED from the content does not disappear from a
        // database that was seeded before the deletion — the seed only inserts and upgrades. A stale engine row
        // (the removed char.party-other2, whose old payload no longer validated) then killed every genesis with
        // DRAMA-SEED-001. Any ContentPack-origin row of a kind the pack still emits, whose EntryId is no longer
        // in the pack, is removed here; operator-edited rows are left alone.
        var pruned = await PruneRemovedEntriesAsync(entries, cancellationToken);

        var report = new DramaSeedReport(inserted, upgraded, skippedOperatorEdited, unchanged);
        await _packState.SaveAsync(new DramaContentPackState(
            manifest.PackId,
            manifest.PackVersion,
            packHash,
            DateTime.UtcNow,
            JsonSerializer.Serialize(report, DramaJson.Options)),
            cancellationToken);

        _logger.LogInformation(
            "Drama content seed complete: inserted={Inserted} upgraded={Upgraded} skippedOperatorEdited={Skipped} unchanged={Unchanged} pruned={Pruned} pack={PackId}@{PackVersion} hash={PackHash}.",
            inserted.Count, upgraded.Count, skippedOperatorEdited.Count, unchanged, pruned.Count, manifest.PackId, manifest.PackVersion, packHash);

        return report;
    }

    private async Task SeedModelManagerRowsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);

        string modelId;
        double temperature;
        double topP;
        int maxTokens;
        int thinkingMode;

        await using (var select = connection.CreateCommand())
        {
            select.CommandText = """
                SELECT ModelId, Temperature, TopP, MaxTokens, ThinkingMode
                FROM FunctionModelDefaults
                WHERE FunctionName = 'RolePlayGeneration';
                """;
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-002",
                    "The 'RolePlayGeneration' Model Manager row is missing, so there is no model to copy to the Drama functions.");
            }

            modelId = reader.GetString(0);
            temperature = reader.GetDouble(1);
            topP = reader.GetDouble(2);
            maxTokens = reader.GetInt32(3);
            thinkingMode = reader.GetInt32(4);
        }

        foreach (var function in DramaFunctions)
        {
            var functionName = function.ToString();

            // Judging and extraction are deterministic tasks. A thinking model asked for bare JSON can answer with empty
            // content - which the verifier reports as DRAMA-VER-001 and the step cannot commit. Copying the
            // generation role's temperature and thinking mode onto them was wrong.
            var deterministic = function is AppFunction.DramaVerifier or AppFunction.DramaExtraction;
            var functionTemperature = deterministic ? 0d : temperature;
            var functionThinkingMode = deterministic ? (int)ThinkingMode.Disabled : thinkingMode;

            // A reasoning model spends its output budget on reasoning_content BEFORE emitting content, and an empty
            // content with finishReason=length fails the step (DRAMA-VER-001). The judging roles see the largest
            // prompts, so they get headroom above the generation role's budget.
            var functionMaxTokens = maxTokens;
            if (deterministic && functionMaxTokens < JudgingRoleMinimumMaxTokens)
            {
                functionMaxTokens = JudgingRoleMinimumMaxTokens;
            }

            if (await FunctionRowExistsAsync(connection, functionName, cancellationToken))
            {
                continue;
            }

            await using var insert = connection.CreateCommand();
            insert.CommandText = """
                INSERT INTO FunctionModelDefaults (
                    Id, FunctionName, ModelId, Temperature, TopP, MaxTokens, ThinkingMode, UpdatedUtc)
                VALUES ($id, $functionName, $modelId, $temperature, $topP, $maxTokens, $thinkingMode, $updatedUtc);
                """;
            insert.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
            insert.Parameters.AddWithValue("$functionName", functionName);
            insert.Parameters.AddWithValue("$modelId", modelId);
            insert.Parameters.AddWithValue("$temperature", functionTemperature);
            insert.Parameters.AddWithValue("$topP", topP);
            insert.Parameters.AddWithValue("$maxTokens", functionMaxTokens);
            insert.Parameters.AddWithValue("$thinkingMode", functionThinkingMode);
            insert.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
            await insert.ExecuteNonQueryAsync(cancellationToken);

            _logger.LogInformation("Seeded Drama Model Manager row: {FunctionName} -> {ModelId}.", functionName, modelId);
        }
    }

    private static async Task<bool> FunctionRowExistsAsync(SqliteConnection connection, string functionName, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM FunctionModelDefaults WHERE FunctionName = $functionName;";
        command.Parameters.AddWithValue("$functionName", functionName);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    /// <summary>
    /// D-077: schema-check every payload in the pack before a single row is written. The validator names the kind, the entry and
    /// the offending FIELD; this adds the file, because the person who has to fix it is looking at a directory of markdown.
    /// </summary>
    private static void ValidateEntries(string dramaContentDirectory, IReadOnlyList<ContentPackEntry> entries)
    {
        var problems = new List<string>();
        foreach (var entry in entries)
        {
            try
            {
                DreamGenClone.Domain.RolePlay.Drama.Catalog.PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            }
            catch (DramaConfigurationException exception)
            {
                var file = Path.Combine(dramaContentDirectory, entry.Kind, entry.EntryId + ".md");
                problems.Add($"{file}: {exception.Message}");
            }
        }

        if (problems.Count > 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-004",
                "the content pack contains " + problems.Count + " payload(s) that cannot be read back, so nothing was seeded:"
                + Environment.NewLine + string.Join(Environment.NewLine, problems));
        }
    }

    private static IReadOnlyList<ContentPackEntry> ReadEntries(string dramaContentDirectory)
    {
        var results = new List<ContentPackEntry>();
        foreach (var file in Directory.EnumerateFiles(dramaContentDirectory, "*.md", SearchOption.AllDirectories))
        {
            if (string.Equals(Path.GetFileName(file), "README.md", StringComparison.Ordinal))
            {
                continue;
            }

            results.Add(ContentPackFormat.ReadEntry(File.ReadAllText(file)));
        }

        return results
            .OrderBy(e => e.Kind, StringComparer.Ordinal)
            .ThenBy(e => e.EntryId, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<IReadOnlyList<string>> PruneRemovedEntriesAsync(
        IReadOnlyList<ContentPackEntry> entries,
        CancellationToken cancellationToken)
    {
        var pruned = new List<string>();
        await using var connection = await OpenConnectionAsync(cancellationToken);
        foreach (var group in entries.GroupBy(entry => entry.Kind))
        {
            var keep = group.Select(entry => entry.EntryId).ToHashSet(StringComparer.Ordinal);
            var stale = new List<string>();
            await using (var select = connection.CreateCommand())
            {
                select.CommandText =
                    "SELECT DISTINCT EntryId FROM DramaCatalogEntries WHERE Kind = $kind AND Origin = $origin;";
                select.Parameters.AddWithValue("$kind", group.Key);
                select.Parameters.AddWithValue("$origin", DramaCatalogOrigin.ContentPack.ToString());
                await using var reader = await select.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var entryId = reader.GetString(0);
                    if (!keep.Contains(entryId))
                    {
                        stale.Add(entryId);
                    }
                }
            }

            // D-077 (2026-11-26): PRUNE WHAT CANNOT BE READ, not only what is gone. A row seeded before a schema tightened
            // is invisible until the next load, and then it takes the whole pack down. "No longer in the pack" and "no
            // longer valid" are the same kind of stale: both must go, or the versioning that makes retiring safe also
            // makes the damage permanent.
            //
            // 2026-12-03: ONLY THE ACTIVE ROW IS JUDGED, and it is deleted BY VERSION. A load reads Status='Active'
            // (DramaStepCatalog.LoadScopedAsync), so a retired row can never take a load down - but judging one could: the
            // first content change that made an older payload unreadable under the current validator (VerifierPolicy
            // verifier.default, pack 1.9.27, where the validator had begun requiring a policy for a new class) marked the
            // entry stale and the delete below removed EVERY version of that entry id, including the valid version the
            // same seed had just written. The whole kind then had no row and every Drama step failed with
            // DRAMA-CFG-001 "Required catalog entry is missing".
            var unreadable = new List<(string EntryId, string Scope, int Version)>();
            await using (var invalid = connection.CreateCommand())
            {
                invalid.CommandText =
                    "SELECT EntryId, Scope, Version, PayloadJson FROM DramaCatalogEntries "
                    + "WHERE Kind = $kind AND Origin = $origin AND Status = $status;";
                invalid.Parameters.AddWithValue("$kind", group.Key);
                invalid.Parameters.AddWithValue("$origin", DramaCatalogOrigin.ContentPack.ToString());
                invalid.Parameters.AddWithValue("$status", DramaCatalogStatus.Active.ToString());
                await using var reader = await invalid.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var entryId = reader.GetString(0);
                    if (stale.Contains(entryId))
                    {
                        continue;
                    }

                    try
                    {
                        DreamGenClone.Domain.RolePlay.Drama.Catalog.PayloadSchemaValidator.Validate(
                            group.Key,
                            entryId,
                            reader.GetString(3));
                    }
                    catch (DramaConfigurationException)
                    {
                        unreadable.Add((entryId, reader.GetString(1), reader.GetInt32(2)));
                    }
                }
            }

            foreach (var (entryId, scope, version) in unreadable)
            {
                await using var delete = connection.CreateCommand();
                delete.CommandText =
                    "DELETE FROM DramaCatalogEntries WHERE Kind = $kind AND EntryId = $entryId AND Scope = $scope AND Version = $version;";
                delete.Parameters.AddWithValue("$kind", group.Key);
                delete.Parameters.AddWithValue("$entryId", entryId);
                delete.Parameters.AddWithValue("$scope", scope);
                delete.Parameters.AddWithValue("$version", version);
                await delete.ExecuteNonQueryAsync(cancellationToken);
                pruned.Add($"{group.Key}:{entryId}@{version}");
            }

            foreach (var entryId in stale)
            {
                await using var delete = connection.CreateCommand();
                delete.CommandText = "DELETE FROM DramaCatalogEntries WHERE Kind = $kind AND EntryId = $entryId;";
                delete.Parameters.AddWithValue("$kind", group.Key);
                delete.Parameters.AddWithValue("$entryId", entryId);
                await delete.ExecuteNonQueryAsync(cancellationToken);
                pruned.Add(group.Key + ":" + entryId);
            }
        }

        foreach (var entry in pruned)
        {
            _logger.LogWarning("Drama content seed pruned a removed pack entry: {Entry}", entry);
        }

        return pruned;
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
