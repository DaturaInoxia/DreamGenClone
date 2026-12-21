using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.DbQuery;

/// <summary>
/// D-239 (2026-12-08): applies the authored room graphs (cover zones, vantages, sightlines) to the Asset Manager
/// location rows. The data is authored in <c>content/drama/room-graph/party.json</c> — one entry per Drama place, keyed by
/// the asset id and the Drama location id — and this command is the portable applier: validate, then write the three
/// columns in one transaction. Under operator ruling B the asset row is the single author of a Drama place, so the room
/// graph lives there like the affordances.
/// <para>
/// Idempotent: re-running writes the same JSON and reports each row as unchanged when it already matches, so an
/// operator edit that the file does not carry is reported rather than silently overwritten — pass <c>--force</c> to
/// overwrite. A timestamped backup is taken first. A stale asset id, a place whose Drama id disagrees with the file, or
/// a graph the shared validator refuses aborts the whole run before anything is written.
/// </para>
/// </summary>
internal static class DramaRoomGraph
{
    public static async Task<int> RunAsync(SqliteConnection connection, string? filePath, bool force)
    {
        // A leading flag ('--force') is not a path: the default file is used.
        if (filePath is not null && filePath.StartsWith("--", StringComparison.Ordinal))
        {
            filePath = null;
        }

        var path = ResolveFile(filePath);
        var data = JsonSerializer.Deserialize<PartyRoomGraph>(
            await File.ReadAllTextAsync(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"The room-graph file '{path}' is empty or unreadable.");

        if (data.Rooms is null || data.Rooms.Count == 0)
        {
            throw new InvalidOperationException($"The room-graph file '{path}' declares no rooms.");
        }

        Directory.CreateDirectory(Path.Combine("artifacts", "tmp"));
        var backupPath = Path.Combine(
            "artifacts", "tmp", $"db-backup-room-graph-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db");
        await using (var backup = new SqliteConnection($"Data Source={backupPath};Mode=ReadWriteCreate"))
        {
            await backup.OpenAsync();
            connection.BackupDatabase(backup);
        }

        Console.WriteLine($"File: {path}");
        Console.WriteLine($"Backup written: {backupPath}");

        // Validate every room BEFORE the transaction: a bad graph must abort with nothing written.
        foreach (var room in data.Rooms)
        {
            var probe = new LocationDefinition(
                room.DramaId,
                room.Label,
                null,
                0m,
                [],
                room.Label,
                Surfaces: ["floor"],
                UndressLimit: "none",
                Facilities: [],
                Sound: "quiet",
                WalkIn: true,
                Opportunity: "brief",
                OwnerRole: "shared",
                CoverZones: room.Cover,
                Vantages: room.Vantages,
                Sightlines: room.Sightlines);
            PayloadSchemaValidator.ValidateRoomGraph(
                $"room '{room.DramaId}'",
                probe,
                (field, reason) => new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"{path}: {field} {reason}"));
        }

        var coverByRoom = new Dictionary<string, string>(StringComparer.Ordinal);
        var vantagesByRoom = new Dictionary<string, string>(StringComparer.Ordinal);
        var sightlinesByRoom = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var room in data.Rooms)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = false,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            };
            coverByRoom[room.DramaId] = JsonSerializer.Serialize(room.Cover, options);
            vantagesByRoom[room.DramaId] = JsonSerializer.Serialize(room.Vantages, options);
            sightlinesByRoom[room.DramaId] = JsonSerializer.Serialize(room.Sightlines, options);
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
                string? currentCover;
                string? currentVantages;
                string? currentSightlines;
                string? currentDescription;
                await using (var select = connection.CreateCommand())
                {
                    select.Transaction = transaction;
                    select.CommandText = """
                        SELECT DramaLocationId, COALESCE(DramaCoverJson, ''),
                               COALESCE(DramaVantagesJson, ''), COALESCE(DramaSightlinesJson, ''),
                               COALESCE(NarrativeDescription, '')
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
                    currentCover = reader.GetString(1);
                    currentVantages = reader.GetString(2);
                    currentSightlines = reader.GetString(3);
                    currentDescription = reader.GetString(4);
                }

                if (!string.Equals(currentDramaId, room.DramaId, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Asset '{room.AssetId}' carries Drama id '{currentDramaId}', but the file says "
                        + $"'{room.DramaId}'; nothing was written.");
                }

                var cover = coverByRoom[room.DramaId];
                var vantages = vantagesByRoom[room.DramaId];
                var sightlines = sightlinesByRoom[room.DramaId];
                var graphMatches = string.Equals(currentCover, cover, StringComparison.Ordinal)
                    && string.Equals(currentVantages, vantages, StringComparison.Ordinal)
                    && string.Equals(currentSightlines, sightlines, StringComparison.Ordinal);
                var descriptionMatches = string.IsNullOrWhiteSpace(room.Description)
                    || string.Equals(currentDescription, room.Description, StringComparison.Ordinal);

                if (!graphMatches || !descriptionMatches)
                {
                    if (!graphMatches && currentCover.Length > 0 && !force)
                    {
                        conflicts++;
                        Console.WriteLine(
                            $"{room.DramaId}: already carries a DIFFERENT room graph; left untouched "
                            + "(re-run with --force to overwrite).");
                        continue;
                    }

                    await using var update = connection.CreateCommand();
                    update.Transaction = transaction;
                    update.CommandText = string.IsNullOrWhiteSpace(room.Description)
                        ? """
                          UPDATE SceneAssets
                          SET DramaCoverJson = $cover,
                              DramaVantagesJson = $vantages,
                              DramaSightlinesJson = $sightlines,
                              UpdatedUtc = $updatedUtc
                          WHERE Id = $assetId;
                          """
                        : """
                          UPDATE SceneAssets
                          SET DramaCoverJson = $cover,
                              DramaVantagesJson = $vantages,
                              DramaSightlinesJson = $sightlines,
                              NarrativeDescription = $description,
                              UpdatedUtc = $updatedUtc
                          WHERE Id = $assetId;
                          """;
                    update.Parameters.AddWithValue("$cover", cover);
                    update.Parameters.AddWithValue("$vantages", vantages);
                    update.Parameters.AddWithValue("$sightlines", sightlines);
                    update.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
                    update.Parameters.AddWithValue("$assetId", room.AssetId);
                    if (!string.IsNullOrWhiteSpace(room.Description))
                    {
                        update.Parameters.AddWithValue("$description", room.Description);
                    }

                    if (await update.ExecuteNonQueryAsync() != 1)
                    {
                        throw new InvalidOperationException(
                            $"Asset '{room.AssetId}' ('{room.DramaId}') was not updated; the transaction is rolled back.");
                    }

                    updated++;
                    Console.WriteLine(
                        $"{room.DramaId}: written ({room.Cover.Count} cover zone(s), {room.Vantages.Count} "
                        + $"vantage(s), {room.Sightlines.Count} sightline(s))"
                        + (descriptionMatches ? string.Empty : ", description updated"));
                    continue;
                }

                unchanged++;
                Console.WriteLine($"{room.DramaId}: already current; left untouched.");
            }

            await transaction.CommitAsync();
            Console.WriteLine(
                $"Done: {updated} written, {unchanged} already current, {conflicts} conflict(s) left untouched.");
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

        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "content", "drama", "room-graph", "party.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            "content/drama/room-graph/party.json was not found from the current directory; pass the file path.");
    }

    private sealed record PartyRoomGraph(
        string ScenarioId,
        string? ScenarioLabel,
        string? Note,
        IReadOnlyList<PartyRoom> Rooms);

    private sealed record PartyRoom(
        string AssetId,
        string DramaId,
        string Label,
        string? Description,
        IReadOnlyList<CoverZone> Cover,
        IReadOnlyList<Vantage> Vantages,
        IReadOnlyList<Sightline> Sightlines);
}
