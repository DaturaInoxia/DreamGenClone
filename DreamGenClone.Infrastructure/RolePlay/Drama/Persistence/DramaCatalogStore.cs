using System.Globalization;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;

/// <summary>
/// B-170 DATA-MODEL section 2.1: raw-SQLite persistence for <c>DramaCatalogEntries</c>. Versions are
/// immutable — editing and retiring write a new <c>(Kind, EntryId, Version)</c> row; rows are never updated.
/// </summary>
public sealed class DramaCatalogStore : IDramaCatalogStore
{
    private const string Columns = """
        Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, Description,
        SourceJson, PayloadJson, PayloadHash, CreatedUtc, CreatedBy
        """;

    private readonly string _connectionString;

    public DramaCatalogStore(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        ValidateIdentity(kind, entryId);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {Columns}
            FROM DramaCatalogEntries
            WHERE Kind = $kind AND EntryId = $entryId
            ORDER BY Version DESC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$entryId", entryId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadEntry(reader) : null;
    }

    public async Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        ValidateIdentity(kind, entryId);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {Columns}
            FROM DramaCatalogEntries
            WHERE Kind = $kind AND EntryId = $entryId
            ORDER BY Version ASC;
            """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$entryId", entryId);

        var results = new List<DramaCatalogEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadEntry(reader));
        }

        return results;
    }

    public async Task<DramaCatalogEntry> EditAsync(DramaCatalogEntry newContent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(newContent);
        ValidateIdentity(newContent.Kind, newContent.EntryId);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var current = await GetCurrentCoreAsync(connection, transaction, newContent.Kind, newContent.EntryId, newContent.Scope, cancellationToken);
        var nextVersion = current is null ? 1 : current.Version + 1;

        var createdUtc = DateTime.UtcNow;
        var entry = new DramaCatalogEntry(
            newContent.Kind,
            newContent.EntryId,
            nextVersion,
            newContent.Scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            newContent.Title,
            newContent.Description,
            newContent.SourceJson,
            newContent.PayloadJson,
            newContent.PayloadHash,
            createdUtc,
            "operator");

        await InsertCoreAsync(connection, transaction, entry, cancellationToken);
        // ONE ACTIVE VERSION PER ENTRY, the same invariant SeedAsync enforces. An edit that left the version it
        // replaced Active gave a second operator save two Active rows, and every loader that reads the Active set as
        // "exactly one" then refused to open the form it was saved from (the scenario setup card: "more than one
        // active ScenarioSetup entry exists"). Retiring the earlier actives here keeps the invariant on the editor path
        // too, and heals a catalog that already accumulated duplicates on the next save.
        await RetirePreviousVersionsAsync(connection, transaction, entry, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entry;
    }

    public async Task<DramaCatalogEntry> RetireAsync(string kind, string entryId, CancellationToken cancellationToken = default)
    {
        ValidateIdentity(kind, entryId);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var current = await GetCurrentCoreAsync(connection, transaction, kind, entryId, null, cancellationToken)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Cannot retire catalog entry: no version of Kind='{kind}', EntryId='{entryId}' exists.");

        if (current.Status == DramaCatalogStatus.Retired)
        {
            await transaction.CommitAsync(cancellationToken);
            return current;
        }

        var entry = new DramaCatalogEntry(
            current.Kind,
            current.EntryId,
            current.Version + 1,
            current.Scope,
            DramaCatalogStatus.Retired,
            DramaCatalogOrigin.Operator,
            null,
            current.Title,
            current.Description,
            current.SourceJson,
            current.PayloadJson,
            current.PayloadHash,
            DateTime.UtcNow,
            "operator");

        await InsertCoreAsync(connection, transaction, entry, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entry;
    }

    public async Task<IReadOnlyList<DramaCatalogEntry>> QueryAsync(
        string kind,
        string scope,
        DramaCatalogStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kind))
            throw new ArgumentException("Kind is required.", nameof(kind));
        if (string.IsNullOrWhiteSpace(scope))
            throw new ArgumentException("Scope is required.", nameof(scope));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = status is null
            ? $"""
                SELECT {Columns}
                FROM DramaCatalogEntries e
                WHERE e.Kind = $kind AND e.Scope = $scope
                  AND e.Version = (
                      SELECT MAX(v.Version) FROM DramaCatalogEntries v
                      WHERE v.Kind = e.Kind AND v.EntryId = e.EntryId AND v.Scope = e.Scope)
                ORDER BY e.EntryId ASC;
                """
            : $"""
                SELECT {Columns}
                FROM DramaCatalogEntries e
                WHERE e.Kind = $kind AND e.Scope = $scope AND e.Status = $status
                  AND e.Version = (
                      SELECT MAX(v.Version) FROM DramaCatalogEntries v
                      WHERE v.Kind = e.Kind AND v.EntryId = e.EntryId AND v.Scope = e.Scope)
                ORDER BY e.EntryId ASC;
                """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$scope", scope);
        if (status is not null)
        {
            command.Parameters.AddWithValue("$status", status.Value.ToString());
        }

        var results = new List<DramaCatalogEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadEntry(reader));
        }

        return results;
    }

    public async Task<DramaSeedResult> SeedAsync(DramaCatalogEntry packEntry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(packEntry);
        ValidateIdentity(packEntry.Kind, packEntry.EntryId);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var current = await GetCurrentCoreAsync(connection, transaction, packEntry.Kind, packEntry.EntryId, packEntry.Scope, cancellationToken);
        if (current is null)
        {
            var inserted = packEntry with { Version = 1, Status = DramaCatalogStatus.Active, CreatedUtc = DateTime.UtcNow };
            await InsertCoreAsync(connection, transaction, inserted, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new DramaSeedResult(DramaSeedOutcome.Inserted, inserted);
        }

        if (current.Origin == DramaCatalogOrigin.Operator)
        {
            await transaction.CommitAsync(cancellationToken);
            return new DramaSeedResult(DramaSeedOutcome.SkippedOperatorEdited, current);
        }

        if (string.Equals(current.PayloadHash, packEntry.PayloadHash, StringComparison.Ordinal))
        {
            await transaction.CommitAsync(cancellationToken);
            return new DramaSeedResult(DramaSeedOutcome.Unchanged, current);
        }

        var upgraded = packEntry with { Version = current.Version + 1, Status = DramaCatalogStatus.Active, CreatedUtc = DateTime.UtcNow };
        await InsertCoreAsync(connection, transaction, upgraded, cancellationToken);
                await RetirePreviousVersionsAsync(connection, transaction, upgraded, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new DramaSeedResult(DramaSeedOutcome.Upgraded, upgraded);
    }

    /// <summary>
    /// Retires every earlier Active version of the same entry when a new version is inserted. Without this an upgrade
    /// leaves the previous version Active, so a catalog that has simply been re-seeded after a pack change ends up with
    /// two Active versions of the same entry and fails the "exactly one active" rules (scenario setup, engine settings,
    /// storylet identity). It also heals a catalog that was seeded before this existed.
    /// </summary>
    private static async Task RetirePreviousVersionsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaCatalogEntry upgraded,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = upgraded.Scope is null
            ? $"""
                UPDATE DramaCatalogEntries
                SET Status = $retired
                WHERE Kind = $kind AND EntryId = $entryId AND Version < $version AND Status = $active;
                """
            : $"""
                UPDATE DramaCatalogEntries
                SET Status = $retired
                WHERE Kind = $kind AND EntryId = $entryId AND Scope = $scope
                  AND Version < $version AND Status = $active;
                """;
        command.Parameters.AddWithValue("$retired", DramaCatalogStatus.Retired.ToString());
        command.Parameters.AddWithValue("$active", DramaCatalogStatus.Active.ToString());
        command.Parameters.AddWithValue("$kind", upgraded.Kind);
        command.Parameters.AddWithValue("$entryId", upgraded.EntryId);
        command.Parameters.AddWithValue("$version", upgraded.Version);
        if (upgraded.Scope is not null)
        {
            command.Parameters.AddWithValue("$scope", upgraded.Scope);
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task<DramaCatalogEntry?> GetCurrentCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string kind,
        string entryId,
        string? scope,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = scope is null
            ? $"""
                SELECT {Columns}
                FROM DramaCatalogEntries
                WHERE Kind = $kind AND EntryId = $entryId
                ORDER BY Version DESC
                LIMIT 1;
                """
            : $"""
                SELECT {Columns}
                FROM DramaCatalogEntries
                WHERE Kind = $kind AND EntryId = $entryId AND Scope = $scope
                ORDER BY Version DESC
                LIMIT 1;
                """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$entryId", entryId);
        if (scope is not null)
        {
            command.Parameters.AddWithValue("$scope", scope);
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadEntry(reader) : null;
    }

    private static async Task InsertCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaCatalogEntry entry,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaCatalogEntries (
                Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, Description,
                SourceJson, PayloadJson, PayloadHash, CreatedUtc, CreatedBy)
            VALUES (
                $kind, $entryId, $version, $scope, $status, $origin, $packVersion, $title, $description,
                $sourceJson, $payloadJson, $payloadHash, $createdUtc, $createdBy);
            """;
        command.Parameters.AddWithValue("$kind", entry.Kind);
        command.Parameters.AddWithValue("$entryId", entry.EntryId);
        command.Parameters.AddWithValue("$version", entry.Version);
        command.Parameters.AddWithValue("$scope", entry.Scope);
        command.Parameters.AddWithValue("$status", entry.Status.ToString());
        command.Parameters.AddWithValue("$origin", entry.Origin.ToString());
        command.Parameters.AddWithValue("$packVersion", SqlBinding.Value(entry.PackVersion));
        command.Parameters.AddWithValue("$title", entry.Title);
        command.Parameters.AddWithValue("$description", entry.Description);
        command.Parameters.AddWithValue("$sourceJson", entry.SourceJson);
        command.Parameters.AddWithValue("$payloadJson", entry.PayloadJson);
        command.Parameters.AddWithValue("$payloadHash", entry.PayloadHash);
        command.Parameters.AddWithValue("$createdUtc", entry.CreatedUtc.ToString("o"));
        command.Parameters.AddWithValue("$createdBy", entry.CreatedBy);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DramaCatalogEntry ReadEntry(SqliteDataReader reader) => new(
        reader.GetString(0),
        reader.GetString(1),
        reader.GetInt32(2),
        reader.GetString(3),
        Enum.Parse<DramaCatalogStatus>(reader.GetString(4)),
        Enum.Parse<DramaCatalogOrigin>(reader.GetString(5)),
        reader.IsDBNull(6) ? null : reader.GetString(6),
        reader.GetString(7),
        reader.GetString(8),
        reader.GetString(9),
        reader.GetString(10),
        reader.GetString(11),
        DateTime.Parse(reader.GetString(12), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        reader.GetString(13));

    private static void ValidateIdentity(string kind, string entryId)
    {
        if (string.IsNullOrWhiteSpace(kind))
            throw new ArgumentException("Kind is required.", nameof(kind));
        if (string.IsNullOrWhiteSpace(entryId))
            throw new ArgumentException("EntryId is required.", nameof(entryId));
    }
}
