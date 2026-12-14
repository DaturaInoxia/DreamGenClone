using Microsoft.Data.Sqlite;

namespace DreamGenClone.DbQuery;

/// <summary>
/// D-135 (2026-12-03): the one-time authoring pass for the shipped places' garment hints. Under operator ruling B the
/// Asset Manager row is the single author of a Drama place, so the hint mask lives in
/// <c>SceneAssets.DramaGarmentHints</c>; this command seeds the places where a change of dress is UNAMBIGUOUS (a hot
/// tub, the beach, the beach changing rooms) and leaves every other place unauthored — a bedroom or a bathroom is not a
/// licence to re-dress, and A3 must never fire on an ambiguous arrival.
/// <para>
/// Idempotent: a row that already carries a value is left untouched, so re-running is safe and never overwrites an
/// operator edit. Read-write, one transaction (a proper timestamped backup is taken first). Values are the exact
/// <c>WardrobeGarmentHint</c> names the projection parses; an unknown name there fails by name.
/// </para>
/// </summary>
internal static class DramaGarmentHints
{
    /// <summary>The authored mapping: Drama place id → the garment hint mask's name.</summary>
    private static readonly (string DramaLocationId, string Hints)[] Authored =
    [
        ("hot-tub", "Swimwear"),
        ("beach", "Swimwear"),
        ("beach-change-rooms", "Swimwear"),
    ];

    public static async Task<int> RunAsync(SqliteConnection connection)
    {
        Directory.CreateDirectory(Path.Combine("artifacts", "tmp"));
        var backupPath = Path.Combine(
            "artifacts", "tmp", $"db-backup-garment-hints-{DateTime.UtcNow:yyyyMMdd-HHmmss}.db");
        await using (var backup = new SqliteConnection($"Data Source={backupPath};Mode=ReadWriteCreate"))
        {
            await backup.OpenAsync();
            connection.BackupDatabase(backup);
        }

        Console.WriteLine($"Backup written: {backupPath}");

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        try
        {
            var updated = 0;
            var skipped = 0;
            var missing = 0;

            foreach (var (dramaLocationId, hints) in Authored)
            {
                await using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = """
                    UPDATE SceneAssets
                    SET DramaGarmentHints = $hints,
                        UpdatedUtc = $updatedUtc
                    WHERE Type = 'Location'
                      AND DramaLocationId = $dramaId
                      AND DramaGarmentHints IS NULL;
                    """;
                update.Parameters.AddWithValue("$hints", hints);
                update.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("o"));
                update.Parameters.AddWithValue("$dramaId", dramaLocationId);

                var rows = await update.ExecuteNonQueryAsync();
                if (rows > 0)
                {
                    updated += rows;
                    Console.WriteLine($"{dramaLocationId}: +{rows} row(s) -> {hints}");
                    continue;
                }

                await using var probe = connection.CreateCommand();
                probe.Transaction = transaction;
                probe.CommandText =
                    "SELECT COUNT(*) FROM SceneAssets WHERE Type = 'Location' AND DramaLocationId = $dramaId;";
                probe.Parameters.AddWithValue("$dramaId", dramaLocationId);
                var present = Convert.ToInt32(await probe.ExecuteScalarAsync());
                if (present == 0)
                {
                    missing++;
                    Console.WriteLine($"{dramaLocationId}: no location asset with that Drama id; skipped.");
                }
                else
                {
                    skipped++;
                    Console.WriteLine($"{dramaLocationId}: already carries hints; left untouched.");
                }
            }

            await transaction.CommitAsync();
            Console.WriteLine(
                $"Done: {updated} row(s) valued, {skipped} already valued, {missing} id(s) absent from this tree.");
            return 0;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
