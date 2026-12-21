using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay;

/// <summary>
/// SQLite persistence for the per-character wardrobe links (B-196). One row per (character template, wardrobe item);
/// the item stays in the shared library, the link is per-character.
/// </summary>
/// <remarks>
/// Validation is self-contained at the persistence boundary, the same pattern
/// <see cref="CharacterAppearanceVersionRepository"/> uses: the character template and the wardrobe asset are checked
/// by direct query, a duplicate pair is refused by name, and the asset foreign key is RESTRICT so a linked item cannot
/// be deleted underneath a character.
/// </remarks>
public sealed class CharacterWardrobeLinkRepository : ICharacterWardrobeLinkRepository
{
    private readonly string _connectionString;

    public CharacterWardrobeLinkRepository(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task<IReadOnlyList<CharacterWardrobeLink>> ListForCharacterAsync(
        string characterTemplateId,
        CancellationToken cancellationToken = default)
    {
        Require(characterTemplateId, "Character template id");
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, CharacterTemplateId, SceneAssetId, Ordinal, ContextNote, CreatedUtc
            FROM CharacterWardrobeLinks
            WHERE CharacterTemplateId = $owner
            ORDER BY Ordinal, CreatedUtc;
            """;
        command.Parameters.AddWithValue("$owner", characterTemplateId.Trim());
        return await ReadLinksAsync(command, cancellationToken);
    }

    public async Task<IReadOnlyList<CharacterWardrobeLink>> ListForAssetAsync(
        string wardrobeAssetId,
        CancellationToken cancellationToken = default)
    {
        Require(wardrobeAssetId, "Wardrobe asset id");
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, CharacterTemplateId, SceneAssetId, Ordinal, ContextNote, CreatedUtc
            FROM CharacterWardrobeLinks
            WHERE SceneAssetId = $asset
            ORDER BY CharacterTemplateId, Ordinal;
            """;
        command.Parameters.AddWithValue("$asset", wardrobeAssetId.Trim());
        return await ReadLinksAsync(command, cancellationToken);
    }

    public async Task<CharacterWardrobeLink> AddAsync(
        CharacterWardrobeLink link,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);
        Require(link.CharacterTemplateId, "Character template id");
        Require(link.WardrobeAssetId, "Wardrobe asset id");
        if (link.Ordinal < 0)
            throw new InvalidOperationException("A wardrobe link ordinal cannot be negative.");

        await using var connection = await OpenAsync(cancellationToken);
        await RequireCharacterTemplateAsync(connection, link.CharacterTemplateId.Trim(), cancellationToken);
        await RequireWardrobeAssetAsync(connection, link.WardrobeAssetId.Trim(), cancellationToken);

        var duplicate = connection.CreateCommand();
        duplicate.CommandText = """
            SELECT COUNT(*) FROM CharacterWardrobeLinks
            WHERE CharacterTemplateId = $owner AND SceneAssetId = $asset;
            """;
        duplicate.Parameters.AddWithValue("$owner", link.CharacterTemplateId.Trim());
        duplicate.Parameters.AddWithValue("$asset", link.WardrobeAssetId.Trim());
        if (Convert.ToInt32(await duplicate.ExecuteScalarAsync(cancellationToken)) > 0)
            throw new InvalidOperationException(
                $"Character template '{link.CharacterTemplateId.Trim()}' is already linked to wardrobe item "
                + $"'{link.WardrobeAssetId.Trim()}'.");

        var nextOrdinal = await NextOrdinalAsync(connection, link.CharacterTemplateId.Trim(), cancellationToken);
        await using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO CharacterWardrobeLinks (Id, CharacterTemplateId, SceneAssetId, Ordinal, ContextNote, CreatedUtc)
            VALUES ($id, $owner, $asset, $ordinal, $contextNote, $createdUtc);
            """;
        insert.Parameters.AddWithValue("$id", link.Id.Trim());
        insert.Parameters.AddWithValue("$owner", link.CharacterTemplateId.Trim());
        insert.Parameters.AddWithValue("$asset", link.WardrobeAssetId.Trim());
        // The caller's ordinal is advisory: a link is appended in the order it is added, and ReorderAsync is the ONE
        // writer of order afterwards. Accepting a caller ordinal here would let two links share one position.
        insert.Parameters.AddWithValue("$ordinal", link.Ordinal == 0 ? nextOrdinal : link.Ordinal);
        insert.Parameters.AddWithValue(
            "$contextNote",
            string.IsNullOrWhiteSpace(link.ContextNote) ? DBNull.Value : link.ContextNote!.Trim());
        insert.Parameters.AddWithValue("$createdUtc", link.CreatedUtc.ToString("O"));
        await insert.ExecuteNonQueryAsync(cancellationToken);

        return (await GetAsync(connection, link.Id.Trim(), cancellationToken))!;
    }

    public async Task RemoveAsync(string linkId, CancellationToken cancellationToken = default)
    {
        Require(linkId, "Wardrobe link id");
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM CharacterWardrobeLinks WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", linkId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Wardrobe link '{linkId.Trim()}' was not found, so it cannot be removed.");
    }

    public async Task ReorderAsync(
        string characterTemplateId,
        IReadOnlyList<string> linkIdsInOrder,
        CancellationToken cancellationToken = default)
    {
        Require(characterTemplateId, "Character template id");
        ArgumentNullException.ThrowIfNull(linkIdsInOrder);

        await using var connection = await OpenAsync(cancellationToken);
        var existing = await ListForCharacterAsync(characterTemplateId, cancellationToken);
        var existingIds = existing.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var submitted = linkIdsInOrder.Select(id => id.Trim()).ToHashSet(StringComparer.Ordinal);
        if (existingIds.Count != submitted.Count || !existingIds.SetEquals(submitted))
            throw new InvalidOperationException(
                $"Reordering character template '{characterTemplateId.Trim()}' wardrobe links requires exactly the "
                + "character's current links, in the new order.");

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        for (var index = 0; index < linkIdsInOrder.Count; index++)
        {
            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE CharacterWardrobeLinks SET Ordinal = $ordinal WHERE Id = $id;";
            update.Parameters.AddWithValue("$ordinal", index);
            update.Parameters.AddWithValue("$id", linkIdsInOrder[index].Trim());
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<CharacterWardrobeLink> SetContextNoteAsync(
        string linkId,
        string? contextNote,
        CancellationToken cancellationToken = default)
    {
        Require(linkId, "Wardrobe link id");
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE CharacterWardrobeLinks
            SET ContextNote = $contextNote
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue(
            "$contextNote",
            string.IsNullOrWhiteSpace(contextNote) ? DBNull.Value : contextNote!.Trim());
        command.Parameters.AddWithValue("$id", linkId.Trim());
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException($"Wardrobe link '{linkId.Trim()}' was not found, so its note cannot be saved.");

        return await GetAsync(connection, linkId.Trim(), cancellationToken)
            ?? throw new InvalidOperationException($"Wardrobe link '{linkId.Trim()}' was not found after its note was saved.");
    }

    private static async Task<int> NextOrdinalAsync(
        SqliteConnection connection,
        string characterTemplateId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COALESCE(MAX(Ordinal) + 1, 0) FROM CharacterWardrobeLinks WHERE CharacterTemplateId = $owner;
            """;
        command.Parameters.AddWithValue("$owner", characterTemplateId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static async Task<CharacterWardrobeLink?> GetAsync(
        SqliteConnection connection,
        string id,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, CharacterTemplateId, SceneAssetId, Ordinal, ContextNote, CreatedUtc
            FROM CharacterWardrobeLinks WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);
        var links = await ReadLinksAsync(command, cancellationToken);
        return links.Count == 0 ? null : links[0];
    }

    private static async Task<IReadOnlyList<CharacterWardrobeLink>> ReadLinksAsync(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        var results = new List<CharacterWardrobeLink>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CharacterWardrobeLink
            {
                Id = reader.GetString(0),
                CharacterTemplateId = reader.GetString(1),
                WardrobeAssetId = reader.GetString(2),
                Ordinal = reader.GetInt32(3),
                ContextNote = reader.IsDBNull(4) ? null : reader.GetString(4),
                CreatedUtc = DateTime.Parse(reader.GetString(5))
            });
        }

        return results;
    }

    private static async Task RequireCharacterTemplateAsync(
        SqliteConnection connection,
        string characterTemplateId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Templates WHERE Id = $id AND TemplateType = 'Character';";
        command.Parameters.AddWithValue("$id", characterTemplateId);
        if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 0)
            throw new InvalidOperationException(
                $"Character template '{characterTemplateId}' does not exist, so a wardrobe link cannot be created for it.");
    }

    private static async Task RequireWardrobeAssetAsync(
        SqliteConnection connection,
        string wardrobeAssetId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Type FROM SceneAssets WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", wardrobeAssetId);
        var type = await command.ExecuteScalarAsync(cancellationToken);
        if (type is null)
            throw new InvalidOperationException(
                $"Wardrobe item '{wardrobeAssetId}' does not exist, so it cannot be linked to a character.");
        if (!string.Equals(type.ToString(), SceneAssetType.Wardrobe.ToString(), StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Scene asset '{wardrobeAssetId}' is a {type}, not a wardrobe item, so it cannot be linked to a character.");
    }

    private static void Require(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"{name} is required.");
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var foreignKeys = connection.CreateCommand();
        foreignKeys.CommandText = "PRAGMA foreign_keys = ON;";
        await foreignKeys.ExecuteNonQueryAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        return connection;
    }

    private static async Task EnsureSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS CharacterWardrobeLinks (
                Id                  TEXT PRIMARY KEY,
                CharacterTemplateId TEXT NOT NULL,
                SceneAssetId        TEXT NOT NULL,
                Ordinal             INTEGER NOT NULL CHECK (Ordinal >= 0),
                ContextNote         TEXT NULL,
                CreatedUtc          TEXT NOT NULL,
                UNIQUE (CharacterTemplateId, SceneAssetId),
                FOREIGN KEY (SceneAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT
            );
            CREATE INDEX IF NOT EXISTS IX_CharacterWardrobeLinks_Character
                ON CharacterWardrobeLinks (CharacterTemplateId, Ordinal);
            CREATE INDEX IF NOT EXISTS IX_CharacterWardrobeLinks_Asset
                ON CharacterWardrobeLinks (SceneAssetId);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}


