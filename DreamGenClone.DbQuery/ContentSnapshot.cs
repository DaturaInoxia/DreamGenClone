// Portable content snapshot: exports the working database's CONTENT — everything the app needs to run on a
// fresh host, except session/runtime history and API keys — into the git-tracked sanitized snapshot DB.
//
// Commands (wired into the permanent DbQuery dispatcher in Program.cs):
//   content-export [outFile]   -> build the snapshot from the live dev DB (default path below) and refresh
//                                 the tracked model-manager.export.json in the same run.
//   content-verify [dbFile]    -> verify a snapshot: no API keys, no session rows, required content tables
//                                 present, and every referenced asset file exists.
//
// How the export works:
//   * The COMPLETE schema (every table + index) is copied from the live database first, so the snapshot
//     carries the current schema and the app's startup migrations behave exactly as they do for any other
//     snapshot.
//   * Rows are copied only for CONTENT tables. Session/runtime tables exist in the output but stay empty.
//   * Providers.ApiKeyEncrypted is never copied (cleared to NULL). Provider/model configuration still lives
//     in the database keyless; the tracked model-manager.export.json is refreshed in the same run so the two
//     can never drift.
//
// What is excluded (and why) — everything else is content and is copied:
//   * Session history: Sessions, RolePlayV2*, SceneImages/SceneImagePrompts/SceneImageProductionGroups,
//     SceneVideos/SceneVideoCoveragePlans, the SceneBeat* and SceneMoment* pipeline tables, the scene-image
//     edit sessions, MediaEdit* sessions, CompiledMediaBriefs/Requests, ProducedImages, the Production*
//     pipeline tables, and ActorVantages (session-keyed).
//   * Drama session journal: DramaSessions, DramaSteps, DramaStateSnapshots, DramaBeliefs, DramaFacts,
//     DramaLlmCalls, DramaGenesisSeeds. The authored pack is content/drama (git) plus DramaCatalogEntries /
//     DramaContentPackState in the snapshot (which keeps operator-edited catalog rows).
//   * Transient runtime: DurableBackgroundJobs (a queue must never travel to a new host), HealthCheckResults,
//     PromptTestRuns, DatabaseBackups, and the _*-prefixed internal backup tables.
//
// The asset library itself (scene-images/assets + scene-images/identity + wwwroot/pose-library) is tracked
// with git/LFS, not inside the DB. content-verify reports referenced-but-missing asset files.

using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

internal static class ContentSnapshot
{
    public const string DefaultSnapshotPath = "DreamGenClone.Web/data/dreamgenclone.snapshot.db";
    public const string DefaultSceneImageRoot = "DreamGenClone.Web/data/scene-images";
    public const string DefaultPoseLibraryRoot = "DreamGenClone.Web/wwwroot/pose-library";

    // Tables whose ROWS are session/runtime data. They are still created in the snapshot (schema only).
    private static readonly HashSet<string> ExcludedTables = new(StringComparer.Ordinal)
    {
        // RP / Drama session history
        "Sessions",
        "ActorVantages",
        "RolePlayDebugEvents",
        "RolePlaySemanticInteractionAnalysisState",
        "SteeringGenerationRecords",
        "DramaSessions",
        "DramaSteps",
        "DramaStateSnapshots",
        "DramaBeliefs",
        "DramaFacts",
        "DramaLlmCalls",
        "DramaGenesisSeeds",

        // Scene-image / studio session outputs and their edit sessions
        "SceneImages",
        "SceneImagePrompts",
        "SceneImageProductionGroups",
        "SceneVideos",
        "SceneVideoCoveragePlans",
        "SceneImageBeatAnalyses",
        "MediaEditSessions",
        "MediaEditCompilationAttempts",
        "MediaEditPromptRevisions",
        "SceneImageEditSessions",
        "SceneImageEditCompilationAttempts",
        "SceneImageEditPromptRevisions",

        // Scene-beat / scene-moment pipeline (derived per session)
        "SceneBeatCatalogues",
        "SceneBeatCatalogueEntries",
        "SceneBeatDialogueCues",
        "SceneBeatSoundCues",
        "SceneBeatAnalysisAttempts",
        "SceneBeatProductionAttempts",
        "SceneBeatProductionPlans",
        "SceneMomentSets",
        "SceneMoments",
        "SceneMomentEnrichments",
        "SceneMomentEnrichmentAttempts",
        "SceneMomentDiscoveryAttempts",
        "SceneMomentLocationLinks",

        // Studio production pipeline / produced outputs
        "ProducedImages",
        "ProductionAttempts",
        "ProductionDerivatives",
        "ProductionIntentSnapshots",
        "ProductionReviewDecisions",
        "ProductionWorkloadItems",
        "ProductionWorkloads",
        "CompiledMediaBriefs",
        "CompiledMediaRequests",

        // Transient runtime / operational
        "DurableBackgroundJobs",
        "HealthCheckResults",
        "PromptTestRuns",
        "DatabaseBackups",
    };

    // Required content tables (must exist in every snapshot) and the ones that must also be non-empty
    // for a fresh host to have the authored content.
    internal static readonly string[] RequiredContentTables =
    {
        "Templates", "Scenarios", "CharacterProfiles", "RoleDefinitions", "ThemeCatalog", "RPThemes",
        "ThemeProfiles", "StyleProfiles", "ToneProfiles", "Providers", "RegisteredModels", "FunctionModelDefaults",
        "RPPositions", "RPFinishLocations", "RPFinishFacialTypes", "RPFinishReceptivityLevels",
        "RPFinishHisControlLevels", "RPFinishTransitionActions", "RPFinishingMoveMatrixRows",
        "RolePlayStatKeywordCategories", "RolePlayStatKeywordRules", "PhaseRuleOfThumb", "ClimaxBeatEntries",
        "PoseLibraries", "PosePresets", "SceneLoras", "CharacterImageIdentityPacks", "SceneAssets",
        "SceneAssetImages", "SceneImageReferenceAssets", "ImageCompilerProfiles", "ImageStagingProfiles",
        "ImageWorkflowPromptTemplates", "ReferenceWorkflowSettings", "DramaCatalogEntries",
        "DramaContentPackState", "CharacterBodyCards", "CharacterIdentityAngles", "CharacterIdentityBodyViews",
    };

    internal static readonly string[] RequiredNonEmptyContentTables =
    {
        "Templates", "Scenarios", "CharacterProfiles", "RoleDefinitions", "RPThemes", "ThemeProfiles",
        "StyleProfiles", "ToneProfiles", "Providers", "RegisteredModels", "FunctionModelDefaults", "RPPositions",
        "PoseLibraries", "PosePresets", "SceneLoras", "CharacterImageIdentityPacks", "SceneAssets",
        "SceneAssetImages", "SceneImageReferenceAssets", "ImageCompilerProfiles", "ImageWorkflowPromptTemplates",
        "ReferenceWorkflowSettings", "DramaCatalogEntries",
    };

    // Asset file references in every text column of the content tables: assets/<id>.<ext> or identity/<...>.<ext>.
    private static readonly Regex AssetReferencePattern = new(
        @"(?<path>(?:assets|identity)/[A-Za-z0-9_\-./]+?\.(?:png|jpe?g|webp|gif|bmp|mp4))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool IsExcludedTable(string table)
        => table.StartsWith("sqlite_", StringComparison.Ordinal)
           || table.StartsWith("_", StringComparison.Ordinal)
           || table.StartsWith("RolePlayV2", StringComparison.Ordinal)
           || ExcludedTables.Contains(table);

    // ---------------------------------------------------------------------
    // Export
    // ---------------------------------------------------------------------

    public static async Task<int> ExportAsync(SqliteConnection source, string outFile, bool refreshModelManagerExport)
    {
        var sourcePath = Path.GetFullPath(source.DataSource
            ?? throw new InvalidOperationException("The source database connection has no data source."));
        var outPath = Path.GetFullPath(outFile);
        var outDirectory = Path.GetDirectoryName(outPath);
        if (!string.IsNullOrEmpty(outDirectory))
        {
            Directory.CreateDirectory(outDirectory);
        }

        var tempPath = outPath + ".tmp-" + Guid.NewGuid().ToString("N");
        var copiedTables = new List<string>();
        var excludedTables = new List<string>();
        long rowsCopied = 0;
        long keysCleared = 0;

        try
        {
            await using (var target = new SqliteConnection($"Data Source={tempPath};Mode=ReadWriteCreate;Pooling=False"))
            {
                await target.OpenAsync();
                await CreateSchemaAsync(source, target);

                var tables = await ListTablesAsync(source);
                copiedTables = tables.Where(table => !IsExcludedTable(table)).ToList();
                excludedTables = tables.Where(IsExcludedTable).ToList();

                if (copiedTables.Contains("Providers", StringComparer.Ordinal))
                {
                    keysCleared = await ScalarLongAsync(source,
                        "SELECT COUNT(*) FROM \"Providers\" WHERE \"ApiKeyEncrypted\" IS NOT NULL AND TRIM(\"ApiKeyEncrypted\") <> '';");
                }

                await ExecuteAsync(target, "PRAGMA foreign_keys = OFF;");
                await ExecuteAsync(target,
                    "ATTACH DATABASE '" + EscapeSqlString(sourcePath) + "' AS src;");

                await using (var transaction = (SqliteTransaction)await target.BeginTransactionAsync())
                {
                    foreach (var table in copiedTables)
                    {
                        var quoted = QuoteIdentifier(table);
                        await ExecuteAsync(target,
                            $"INSERT INTO main.{quoted} SELECT * FROM src.{quoted};", transaction);
                        rowsCopied += await ScalarLongAsync(target,
                            $"SELECT COUNT(*) FROM main.{quoted};", transaction);
                    }

                    if (copiedTables.Contains("Providers", StringComparer.Ordinal))
                    {
                        // API keys are DPAPI-encrypted and host/user bound; they must never travel in git.
                        await ExecuteAsync(target,
                            "UPDATE main.\"Providers\" SET \"ApiKeyEncrypted\" = NULL;", transaction);
                    }

                    await transaction.CommitAsync();
                }

                await ExecuteAsync(target, "DETACH DATABASE src;");
                await ExecuteAsync(target, "VACUUM;");

                // Fail-fast security/sanitization checks on the written database.
                var keysInOutput = copiedTables.Contains("Providers", StringComparer.Ordinal)
                    ? await ScalarLongAsync(target,
                        "SELECT COUNT(*) FROM \"Providers\" WHERE \"ApiKeyEncrypted\" IS NOT NULL AND TRIM(\"ApiKeyEncrypted\") <> '';")
                    : 0;
                if (keysInOutput != 0)
                {
                    throw new InvalidOperationException(
                        $"Content snapshot still holds {keysInOutput} provider API key(s); refusing to write it.");
                }

                foreach (var table in excludedTables)
                {
                    var remaining = await ScalarLongAsync(target, $"SELECT COUNT(*) FROM {QuoteIdentifier(table)};");
                    if (remaining != 0)
                    {
                        throw new InvalidOperationException(
                            $"Content snapshot still holds {remaining} row(s) in session/runtime table '{table}'; refusing to write it.");
                    }
                }

                var integrity = await ScalarTextAsync(target, "PRAGMA integrity_check;");
                if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Content snapshot failed SQLite integrity_check: {integrity}");
                }
            }

            if (File.Exists(outPath))
            {
                File.Delete(outPath);
            }

            File.Move(tempPath, outPath);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }

            throw;
        }

        if (refreshModelManagerExport)
        {
            // Provider/model configuration is tracked separately (and key-free); refresh it from the same source.
            await ModelManagerTransfer.ExportAsync(source, ModelManagerTransfer.DefaultExportPath);
        }

        var sizeMegabytes = new FileInfo(outPath).Length / 1024d / 1024d;
        Console.WriteLine($"Content snapshot written: {outPath} ({sizeMegabytes:F2} MB)");
        Console.WriteLine(
            $"  tables: {copiedTables.Count} content copied, {excludedTables.Count} session/runtime emptied; rows copied: {rowsCopied}");
        Console.WriteLine($"  provider API keys removed: {keysCleared}");
        if (refreshModelManagerExport)
        {
            Console.WriteLine($"  refreshed model manager export: {ModelManagerTransfer.DefaultExportPath}");
        }

        return 0;
    }

    // ---------------------------------------------------------------------
    // Verify
    // ---------------------------------------------------------------------

    public static async Task<int> VerifyAsync(string dbFile, string sceneImageRoot, string poseLibraryRoot)
    {
        var fullDbPath = Path.GetFullPath(dbFile);
        if (!File.Exists(fullDbPath))
        {
            Console.Error.WriteLine($"Content snapshot not found: {fullDbPath}");
            return 1;
        }

        await using var connection = new SqliteConnection($"Data Source={fullDbPath};Mode=ReadOnly;Pooling=False");
        await connection.OpenAsync();

        var problems = new List<string>();
        var integrity = await ScalarTextAsync(connection, "PRAGMA integrity_check;");
        if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"SQLite integrity_check failed: {integrity}");
        }

        var tables = await ListTablesAsync(connection);
        var tableSet = new HashSet<string>(tables, StringComparer.Ordinal);

        if (!tableSet.Contains("Providers"))
        {
            problems.Add("Required table 'Providers' is missing.");
        }
        else
        {
            var keyCount = await ScalarLongAsync(connection,
                "SELECT COUNT(*) FROM \"Providers\" WHERE \"ApiKeyEncrypted\" IS NOT NULL AND TRIM(\"ApiKeyEncrypted\") <> '';");
            if (keyCount != 0)
            {
                problems.Add($"API keys present in snapshot: {keyCount} provider key(s) (must be 0).");
            }
        }

        foreach (var table in tables.Where(IsExcludedTable))
        {
            var remaining = await ScalarLongAsync(connection, $"SELECT COUNT(*) FROM {QuoteIdentifier(table)};");
            if (remaining != 0)
            {
                problems.Add($"Session/runtime table '{table}' holds {remaining} row(s) (must be 0).");
            }
        }

        foreach (var table in RequiredContentTables)
        {
            if (!tableSet.Contains(table))
            {
                problems.Add($"Required content table '{table}' is missing.");
            }
        }

        foreach (var table in RequiredNonEmptyContentTables)
        {
            if (!tableSet.Contains(table))
            {
                continue;
            }

            var count = await ScalarLongAsync(connection, $"SELECT COUNT(*) FROM {QuoteIdentifier(table)};");
            if (count == 0)
            {
                problems.Add($"Required content table '{table}' is empty.");
            }
        }

        // Every file reference in the content tables must resolve under the scene-image root.
        var sceneRoot = Path.GetFullPath(sceneImageRoot);
        var referencedAssetFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long contentTableRows = 0;

        foreach (var table in tables)
        {
            if (IsExcludedTable(table))
            {
                continue;
            }

            var rowCount = await ScalarLongAsync(connection, $"SELECT COUNT(*) FROM {QuoteIdentifier(table)};");
            if (rowCount == 0)
            {
                continue;
            }

            contentTableRows += rowCount;
            foreach (var (column, declaredType) in await ListColumnsAsync(connection, table))
            {
                if (declaredType.Length > 0
                    && !declaredType.Contains("TEXT", StringComparison.OrdinalIgnoreCase)
                    && !declaredType.Contains("CHAR", StringComparison.OrdinalIgnoreCase)
                    && !declaredType.Contains("CLOB", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var quotedColumn = QuoteIdentifier(column);
                await using var command = connection.CreateCommand();
                command.CommandText =
                    $"SELECT DISTINCT {quotedColumn} FROM {QuoteIdentifier(table)} " +
                    $"WHERE typeof({quotedColumn}) = 'text' " +
                    $"AND ({quotedColumn} LIKE '%assets/%' OR {quotedColumn} LIKE '%identity/%');";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var value = reader.GetString(0);
                    foreach (Match match in AssetReferencePattern.Matches(value))
                    {
                        referencedAssetFiles.Add(match.Groups["path"].Value);
                    }
                }
            }
        }

        var missingAssetFiles = referencedAssetFiles
            .Where(relativePath => !File.Exists(
                Path.Combine(sceneRoot, relativePath.Replace('/', Path.DirectorySeparatorChar))))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
        if (missingAssetFiles.Count > 0)
        {
            problems.Add(
                $"{missingAssetFiles.Count} referenced asset file(s) are missing under {sceneRoot} " +
                $"(first: {missingAssetFiles[0]}).");
        }

        // Pose skeletons are referenced relative to wwwroot/pose-library (library/...).
        var poseRoot = Path.GetFullPath(poseLibraryRoot);
        var posePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (tableSet.Contains("PosePresets"))
        {
            foreach (var column in new[] { "SkeletonPngPath", "ThumbnailPath" })
            {
                await using var command = connection.CreateCommand();
                command.CommandText =
                    $"SELECT DISTINCT {QuoteIdentifier(column)} FROM \"PosePresets\" WHERE {QuoteIdentifier(column)} IS NOT NULL;";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var value = reader.IsDBNull(0) ? null : reader.GetString(0);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        posePaths.Add(value);
                    }
                }
            }
        }

        var missingPoseFiles = posePaths
            .Where(relativePath => !File.Exists(
                Path.Combine(poseRoot, relativePath.Replace('/', Path.DirectorySeparatorChar))))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
        if (missingPoseFiles.Count > 0)
        {
            problems.Add(
                $"{missingPoseFiles.Count} referenced pose skeleton file(s) are missing under {poseRoot} " +
                $"(first: {missingPoseFiles[0]}).");
        }

        // Informational: the asset library is tracked wholesale, so unreferenced files are still fine to keep.
        var diskAssetFiles = EnumerateFilesRelative(sceneRoot, "assets")
            .Concat(EnumerateFilesRelative(sceneRoot, "identity"))
            .ToList();
        var unreferencedAssetFiles = diskAssetFiles
            .Where(relativePath => !referencedAssetFiles.Contains(relativePath))
            .ToList();

        Console.WriteLine($"Content snapshot verified: {fullDbPath}");
        Console.WriteLine(
            $"  tables: {tables.Count}; content rows scanned: {contentTableRows}; " +
            $"referenced asset files: {referencedAssetFiles.Count}; pose skeleton files: {posePaths.Count}");
        Console.WriteLine(
            $"  asset library files on disk: {diskAssetFiles.Count} " +
            $"({diskAssetFiles.Count - unreferencedAssetFiles.Count} referenced, {unreferencedAssetFiles.Count} unreferenced)");

        if (problems.Count > 0)
        {
            Console.Error.WriteLine($"Content verification FAILED ({problems.Count} problem(s)):");
            foreach (var problem in problems)
            {
                Console.Error.WriteLine("  - " + problem);
            }

            return 1;
        }

        Console.WriteLine("  no API keys, no session/runtime rows, required content present, all referenced assets found.");
        return 0;
    }

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    private static async Task CreateSchemaAsync(SqliteConnection source, SqliteConnection target)
    {
        var statements = new List<string>();
        await using (var command = source.CreateCommand())
        {
            command.CommandText =
                "SELECT sql FROM sqlite_master " +
                "WHERE sql IS NOT NULL AND name NOT LIKE 'sqlite_%' " +
                "ORDER BY CASE type WHEN 'table' THEN 0 WHEN 'index' THEN 1 WHEN 'view' THEN 2 ELSE 3 END, name;";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                statements.Add(reader.GetString(0));
            }
        }

        await using var transaction = (SqliteTransaction)await target.BeginTransactionAsync();
        foreach (var statement in statements)
        {
            await ExecuteAsync(target, statement, transaction);
        }

        await transaction.CommitAsync();
    }

    private static async Task<List<string>> ListTablesAsync(SqliteConnection connection)
    {
        var tables = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private static async Task<List<(string Name, string DeclaredType)>> ListColumnsAsync(
        SqliteConnection connection, string table)
    {
        var columns = new List<(string, string)>();
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({QuoteIdentifier(table)});";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add((reader.GetString(1), reader.IsDBNull(2) ? string.Empty : reader.GetString(2)));
        }

        return columns;
    }

    private static IEnumerable<string> EnumerateFilesRelative(string root, string subdirectory)
    {
        var directory = Path.Combine(root, subdirectory);
        if (!Directory.Exists(directory))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            yield return Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
        }
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarLongAsync(
        SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static async Task<string> ScalarTextAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return value?.ToString() ?? string.Empty;
    }

    private static string QuoteIdentifier(string identifier)
        => $"\"{identifier.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static string EscapeSqlString(string value)
        => value.Replace("'", "''", StringComparison.Ordinal);
}
