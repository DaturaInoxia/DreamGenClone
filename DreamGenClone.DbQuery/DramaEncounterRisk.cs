using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.World;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.DbQuery;

/// <summary>
/// D-263 (2026-12-08): applies the authored encounter-risk values to the Asset Manager location rows. The data is
/// authored in <c>content/drama/location-risk/&lt;scenario&gt;.json</c> â€” one entry per location asset, keyed by asset id
/// and Drama location id â€” and this command is the portable applier: validate, then write the two columns in one
/// transaction.
/// <para>
/// The risk is the cost of the wife and the other man being found in the place together (0 = completely explainable,
/// 100 = unexplainable). It is NOT privacy; the private relocation ranks by privacy minus the risk, scaled by the pair's
/// tolerance and the husband/environment context. A private-enough place must author it (the projection refuses one that
/// does not), so this command is the only way a shipped place reaches a session without that failure.
/// </para>
/// <para>
/// Idempotent: re-running writes the same value and reports each row as unchanged when it already matches. A row that
/// already carries a DIFFERENT operator value is reported rather than silently overwritten â€” pass <c>--force</c> to
/// overwrite. A timestamped backup is taken first. A stale asset id, a place whose Drama id disagrees, or a value outside
/// 0..100 aborts the whole run before anything is written.
/// </para>
/// </summary>
internal static class DramaEncounterRisk
{
    public static async Task<int> RunAsync(SqliteConnection connection, string? filePath, bool force)
    {
        if (filePath is not null && filePath.StartsWith("--", StringComparison.Ordinal))
        {
            filePath = null;
        }

        var path = ResolveFile(filePath);
        var data = JsonSerializer.Deserialize<RiskFile>(
            await File.ReadAllTextAsync(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"The encounter-risk file '{path}' is empty or unreadable.");
        if (data.Rooms is null || data.Rooms.Count == 0)
        {
            throw new InvalidOperationException($"The encounter-risk file '{path}' declares no rooms.");
        }

        foreach (var room in data.Rooms)
        {
            if (room.EncounterRisk is < 0 or > 100)
            {
                throw new InvalidOperationException(
                    $"{path}: room '{room.DramaId}' has encounterRisk {room.EncounterRisk}, outside the required 0..100.");
            }
        }

        Directory.CreateDirectory(Path.Combine("artifacts", "tmp"));
        var backupPath = Path.Combine(
            "artifacts", "tmp", $"db-backup-encounter-risk-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db");
        await using (var backup = new SqliteConnection($"Data Source={backupPath};Mode=ReadWriteCreate"))
        {
            await backup.OpenAsync();
            connection.BackupDatabase(backup);
        }

        Console.WriteLine($"File: {path}");
        Console.WriteLine($"Backup written: {backupPath}");

        // The columns are added by SceneAssetRepository.EnsureSchemaAsync on the app's first connection. This command may
        // run against a database the new build has not opened yet, so it adds them itself (idempotent, the same DDL).
        foreach (var (name, sql) in new[]
                 {
                     ("DramaEncounterRisk", "ALTER TABLE SceneAssets ADD COLUMN DramaEncounterRisk INTEGER NULL"),
                     ("DramaRiskNote", "ALTER TABLE SceneAssets ADD COLUMN DramaRiskNote TEXT NULL"),
                 })
        {
            await using var check = connection.CreateCommand();
            check.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('SceneAssets') WHERE name = '{name}'";
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
            {
                continue;
            }

            await using var alter = connection.CreateCommand();
            alter.CommandText = sql;
            await alter.ExecuteNonQueryAsync();
        }

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        try
        {
            var updated = 0;
            var unchanged = 0;
            var conflicts = 0;
            foreach (var room in data.Rooms)
            {
                string currentDramaId;
                int? currentRisk;
                string? currentNote;
                int? privacy;
                await using (var select = connection.CreateCommand())
                {
                    select.Transaction = transaction;
                    select.CommandText = """
                        SELECT DramaLocationId, DramaEncounterRisk, DramaRiskNote, DramaPrivacy
                        FROM SceneAssets
                        WHERE Id = $assetId AND Type = 'Location';
                        """;
                    select.Parameters.AddWithValue("$assetId", room.AssetId);
                    await using var reader = await select.ExecuteReaderAsync();
                    if (!await reader.ReadAsync())
                    {
                        throw new InvalidOperationException(
                            $"Asset '{room.AssetId}' ('{room.DramaId}') is not a location asset in this tree; "
                            + "nothing was written.");
                    }

                    currentDramaId = reader.GetString(0);
                    currentRisk = reader.IsDBNull(1) ? null : reader.GetInt32(1);
                    currentNote = reader.IsDBNull(2) ? null : reader.GetString(2);
                    privacy = reader.IsDBNull(3) ? null : reader.GetInt32(3);
                }

                if (!string.Equals(currentDramaId, room.DramaId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Asset '{room.AssetId}' carries Drama id '{currentDramaId}', but the file says "
                        + $"'{room.DramaId}'; nothing was written.");
                }

                // The same rule the projection enforces: a private-enough place must author its risk. The projection
                // derives privacy from path hints when the column is null, so this pre-check is only a fast fail for the
                // explicit case; the data file authors every row anyway.
                if (privacy is int explicitPrivacy
                    && explicitPrivacy >= LocationMap.PrivateEnoughPrivacy
                    && room.EncounterRisk is null)
                {
                    throw new InvalidOperationException(
                        $"{path}: room '{room.DramaId}' has privacy {explicitPrivacy} and no encounterRisk; a private "
                        + "place must author it.");
                }

                var note = string.IsNullOrWhiteSpace(room.RiskNote) ? null : room.RiskNote.Trim();
                var matches = currentRisk == room.EncounterRisk
                    && string.Equals(currentNote, note, StringComparison.Ordinal);
                if (matches)
                {
                    unchanged++;
                    Console.WriteLine($"{room.DramaId}: already current; left untouched.");
                    continue;
                }

                if (currentRisk is not null && room.EncounterRisk is not null && !force)
                {
                    conflicts++;
                    Console.WriteLine(
                        $"{room.DramaId}: already carries a DIFFERENT risk ({currentRisk}); left untouched "
                        + "(re-run with --force to overwrite).");
                    continue;
                }

                await using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = """
                    UPDATE SceneAssets
                    SET DramaEncounterRisk = $risk,
                        DramaRiskNote = $note,
                        UpdatedUtc = $updatedUtc
                    WHERE Id = $assetId;
                    """;
                update.Parameters.AddWithValue("$risk", (object?)room.EncounterRisk ?? DBNull.Value);
                update.Parameters.AddWithValue("$note", (object?)note ?? DBNull.Value);
                update.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
                update.Parameters.AddWithValue("$assetId", room.AssetId);
                if (await update.ExecuteNonQueryAsync() != 1)
                {
                    throw new InvalidOperationException(
                        $"Asset '{room.AssetId}' ('{room.DramaId}') was not updated; the transaction is rolled back.");
                }

                updated++;
                Console.WriteLine($"{room.DramaId}: risk {room.EncounterRisk} written.");
            }

            await transaction.CommitAsync();
            Console.WriteLine($"Done: {updated} written, {unchanged} already current, {conflicts} conflict(s) left untouched.");
            return conflicts == 0 ? 0 : 1;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static string ResolveFile(string? filePath)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            return Path.GetFullPath(filePath);
        }

        // Default: the Party file, the scenario the attribute was designed for. The campground file is passed explicitly.
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "content", "drama", "location-risk", "party.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            "content/drama/location-risk/party.json was not found from the current directory; pass the file path.");
    }

    private sealed record RiskFile(
        string ScenarioId,
        string? ScenarioLabel,
        string? Note,
        IReadOnlyList<RiskRoom> Rooms);

    private sealed record RiskRoom(
        string AssetId,
        string DramaId,
        string Label,
        decimal? EncounterRisk,
        string? RiskNote);
}
