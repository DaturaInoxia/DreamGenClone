using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DreamGenClone.DbQuery;

/// <summary>
/// OPERATOR RULING B (2026-11-30): the Asset Manager location row is the single author of a Drama place. This
/// migration copies the six place affordances (surfaces, undress limit, facilities, sound, walk-in, opportunity) and
/// the owner role from the ACTIVE <c>ScenarioSetup</c> pack payloads - the last place that authored them - onto the
/// <c>SceneAssets</c> rows, matched by <c>DramaLocationId</c>. A sub-room with no authored values anywhere inherits
/// its nearest complete ancestor's row: a documented ONE-TIME data rule, editable afterwards in Location Studio. The
/// projection itself never defaults - a place that is still missing a value fails session creation by name.
/// <para>
/// Idempotent: a row that already carries values is left untouched, so re-running is safe. A payload location that
/// matches no asset row is a named failure (the pack knew a place the asset tree does not have). Read-write, one
/// transaction: any failure rolls back and changes nothing.
/// </para>
/// </summary>
internal static class DramaLocationAffordances
{
    private const string Complete = "DramaSurfacesJson IS NOT NULL AND DramaUndressLimit IS NOT NULL "
        + "AND DramaFacilitiesJson IS NOT NULL AND DramaSound IS NOT NULL AND DramaWalkIn IS NOT NULL "
        + "AND DramaOpportunity IS NOT NULL AND DramaOwnerRole IS NOT NULL";

    public static async Task<int> RunAsync(SqliteConnection connection)
    {
        // The safety net before any write: a proper online backup (sqlite3_backup), timestamped, under the git-ignored
        // artifacts/tmp. If the backup fails, nothing is mutated.
        Directory.CreateDirectory(Path.Combine("artifacts", "tmp"));
        var backupPath = Path.Combine("artifacts", "tmp", $"db-backup-affordances-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db");
        await using (var backup = new SqliteConnection($"Data Source={backupPath};Mode=ReadWriteCreate"))
        {
            await backup.OpenAsync();
            // Microsoft.Data.Sqlite's BackupDatabase is synchronous (void); awaiting it does not compile.
            connection.BackupDatabase(backup);
        }

        Console.WriteLine($"Backup written: {backupPath}");

        var payloads = new List<(string EntryId, string Json)>();
        await using (var select = connection.CreateCommand())
        {
            select.CommandText =
                "SELECT EntryId, PayloadJson FROM DramaCatalogEntries WHERE Kind = 'ScenarioSetup' AND Status = 'Active';";
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                payloads.Add((reader.GetString(0), reader.GetString(1)));
            }
        }

        if (payloads.Count == 0)
        {
            throw new InvalidOperationException(
                "No ACTIVE ScenarioSetup entries were found; the migration's source (the last pack that authored "
                + "place affordances) is missing. No changes were made.");
        }

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        try
        {
            var migrated = 0;
            var skipped = 0;
            foreach (var (entryId, json) in payloads)
            {
                var locations = ParseLocations(entryId, json);
                if (locations.Count == 0)
                {
                    Console.WriteLine(
                        $"{entryId}: the payload carries no locations[] (a post-ruling-B pack); nothing to copy.");
                    continue;
                }

                foreach (var location in locations)
                {
                    await using var update = connection.CreateCommand();
                    update.Transaction = transaction;
                    update.CommandText = """
                        UPDATE SceneAssets
                        SET DramaSurfacesJson = $surfaces,
                            DramaUndressLimit = $undress,
                            DramaFacilitiesJson = $facilities,
                            DramaSound = $sound,
                            DramaWalkIn = $walkIn,
                            DramaOpportunity = $opportunity,
                            DramaOwnerRole = $owner,
                            UpdatedUtc = $updatedUtc
                        WHERE Type = 'Location'
                          AND DramaLocationId = $dramaId
                          AND DramaSurfacesJson IS NULL AND DramaUndressLimit IS NULL
                          AND DramaFacilitiesJson IS NULL AND DramaSound IS NULL
                          AND DramaWalkIn IS NULL AND DramaOpportunity IS NULL AND DramaOwnerRole IS NULL;
                        """;
                    update.Parameters.AddWithValue("$surfaces", location.SurfacesJson);
                    update.Parameters.AddWithValue("$undress", location.UndressLimit);
                    update.Parameters.AddWithValue("$facilities", location.FacilitiesJson);
                    update.Parameters.AddWithValue("$sound", location.Sound);
                    update.Parameters.AddWithValue("$walkIn", location.WalkIn ? 1 : 0);
                    update.Parameters.AddWithValue("$opportunity", location.Opportunity);
                    update.Parameters.AddWithValue("$owner", location.OwnerRole);
                    update.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
                    update.Parameters.AddWithValue("$dramaId", location.Id);

                    var rows = await update.ExecuteNonQueryAsync();
                    if (rows == 0)
                    {
                        await using var probe = connection.CreateCommand();
                        probe.Transaction = transaction;
                        probe.CommandText =
                            "SELECT COUNT(*) FROM SceneAssets WHERE Type = 'Location' AND DramaLocationId = $dramaId;";
                        probe.Parameters.AddWithValue("$dramaId", location.Id);
                        var present = Convert.ToInt32(await probe.ExecuteScalarAsync());
                        if (present == 0)
                        {
                            throw new InvalidOperationException(
                                $"Payload location '{location.Id}' (entry '{entryId}') matches no SceneAssets row with "
                                + "that DramaLocationId; the pack knew a place the asset tree does not have. No changes "
                                + "were made.");
                        }

                        skipped++;
                        Console.WriteLine($"{entryId}: '{location.Id}' already carries values; skipped.");
                    }
                    else
                    {
                        migrated += rows;
                        Console.WriteLine($"{entryId}: '{location.Id}' -> {rows} row(s) valued.");
                    }
                }
            }

            // A sub-room with no authored values inherits its nearest complete ancestor's row, level by level. The
            // operator edits any sub-room that differs in Location Studio; the projection never defaults at runtime.
            var pass = 0;
            int inherited;
            do
            {
                pass++;
                await using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = """
                    UPDATE SceneAssets
                    SET DramaSurfacesJson = (SELECT p.DramaSurfacesJson FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaUndressLimit = (SELECT p.DramaUndressLimit FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaFacilitiesJson = (SELECT p.DramaFacilitiesJson FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaSound = (SELECT p.DramaSound FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaWalkIn = (SELECT p.DramaWalkIn FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaOpportunity = (SELECT p.DramaOpportunity FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        DramaOwnerRole = (SELECT p.DramaOwnerRole FROM SceneAssets p WHERE p.Id = SceneAssets.ParentAssetId),
                        UpdatedUtc = $updatedUtc
                    WHERE Type = 'Location'
                      AND DramaInclude = 1
                      AND ParentAssetId IS NOT NULL
                      AND (DramaSurfacesJson IS NULL OR DramaUndressLimit IS NULL OR DramaFacilitiesJson IS NULL
                           OR DramaSound IS NULL OR DramaWalkIn IS NULL OR DramaOpportunity IS NULL OR DramaOwnerRole IS NULL)
                      AND EXISTS (
                          SELECT 1 FROM SceneAssets p
                          WHERE p.Id = SceneAssets.ParentAssetId
                            AND p.DramaSurfacesJson IS NOT NULL AND p.DramaUndressLimit IS NOT NULL
                            AND p.DramaFacilitiesJson IS NOT NULL AND p.DramaSound IS NOT NULL
                            AND p.DramaWalkIn IS NOT NULL AND p.DramaOpportunity IS NOT NULL
                            AND p.DramaOwnerRole IS NOT NULL);
                    """;
                update.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
                inherited = await update.ExecuteNonQueryAsync();
                if (inherited > 0)
                {
                    Console.WriteLine($"Pass {pass}: {inherited} sub-room row(s) inherited their parent's values.");
                }
            }
            while (inherited > 0 && pass < 10);

            // Read-only report: what is still unvalued. Only scenario-linked rows and their descendants project, and
            // the projection fails by name on any of those that is missing a value; an unlinked row here is inert.
            var remaining = new List<string>();
            await using (var report = connection.CreateCommand())
            {
                report.Transaction = transaction;
                report.CommandText = $"""
                    SELECT Name, Id, COALESCE(DramaLocationId, '(no id)')
                    FROM SceneAssets
                    WHERE Type = 'Location' AND DramaInclude = 1 AND NOT ({Complete})
                    ORDER BY Name;
                    """;
                await using var reader = await report.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    remaining.Add($"{reader.GetString(0)} (asset {reader.GetString(1)}, Drama id {reader.GetString(2)})");
                }
            }

            await transaction.CommitAsync();
            Console.WriteLine(
                $"Done: {migrated} payload place row(s) valued, {skipped} already valued, descendants inherited across "
                + $"{pass} pass(es). {remaining.Count} Drama-included row(s) remain unvalued.");
            foreach (var line in remaining)
            {
                Console.WriteLine($"  still unvalued: {line}");
            }

            return 0;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// The locations[] of one payload, exactly as the pack authored them. The ACTIVE pack's locations were validated
    /// by the payload schema validator, so a missing field here is a named failure (the migration refuses to invent a
    /// value the pack never carried).
    /// </summary>
    private static List<PayloadLocation> ParseLocations(string entryId, string json)
    {
        var root = JsonNode.Parse(json) ?? throw new InvalidOperationException(
            $"ScenarioSetup payload '{entryId}' is not readable JSON; no changes were made.");
        var locations = root["locations"]?.AsArray();
        if (locations is null)
        {
            return [];
        }

        var result = new List<PayloadLocation>(locations.Count);
        foreach (var node in locations)
        {
            if (node is null)
            {
                continue;
            }

            var id = node["id"]?.ToString();
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException(
                    $"ScenarioSetup payload '{entryId}' has a location with no id; no changes were made.");
            }

            var trimmed = id.Trim();
            var surfaces = node["surfaces"]?.ToJsonString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no surfaces; the pack should have required them. "
                + "No changes were made.");
            var undress = node["undressLimit"]?.ToString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no undress limit. No changes were made.");
            var facilities = node["facilities"]?.ToJsonString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no facilities list. No changes were made.");
            var sound = node["sound"]?.ToString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no sound band. No changes were made.");
            var walkIn = node["walkIn"] is null
                ? throw new InvalidOperationException(
                    $"Payload location '{trimmed}' (entry '{entryId}') authors no walk-in reading. No changes were made.")
                : node["walkIn"]!.GetValue<bool>();
            var opportunity = node["opportunity"]?.ToString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no opportunity band. No changes were made.");
            var owner = node["ownerRole"]?.ToString() ?? throw new InvalidOperationException(
                $"Payload location '{trimmed}' (entry '{entryId}') authors no owner role. No changes were made.");

            result.Add(new PayloadLocation(trimmed, surfaces, undress, facilities, sound, walkIn, opportunity, owner));
        }

        return result;
    }

    private sealed record PayloadLocation(
        string Id,
        string SurfacesJson,
        string UndressLimit,
        string FacilitiesJson,
        string Sound,
        bool WalkIn,
        string Opportunity,
        string OwnerRole);
}
