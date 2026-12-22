using System.Globalization;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;

/// <summary>
/// B-170 DATA-MODEL sections 2.3-2.4: raw-SQLite persistence for <c>DramaSessions</c> and
/// <c>DramaGenesisSeeds</c>. A <see cref="GenesisSeedStatus.Draft"/> seed may be replaced until accepted;
/// an <see cref="GenesisSeedStatus.Accepted"/> seed is immutable.
/// </summary>
public sealed class DramaSessionStore : IDramaSessionStore
{
    private readonly string _connectionString;

    public DramaSessionStore(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task<DramaSessionRecord?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, ScenarioId, Status, SeedValue, PinnedCatalogJson, SettingsJson,
                   HeadStepIndex, HeadStateHash, ProjectionStepIndex, CompletionJson, CreatedUtc, UpdatedUtc,
                   ResolvedSetupJson, CompletionCleared, EngineSchemaVersion
            FROM DramaSessions
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSession(reader) : null;
    }

    public async Task UpsertSessionAsync(DramaSessionRecord session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DramaSessions (
                SessionId, ScenarioId, Status, SeedValue, PinnedCatalogJson, SettingsJson,
                HeadStepIndex, HeadStateHash, ProjectionStepIndex, CompletionJson, CreatedUtc, UpdatedUtc,
                ResolvedSetupJson, CompletionCleared, EngineSchemaVersion)
            VALUES (
                $sessionId, $scenarioId, $status, $seedValue, $pinnedCatalogJson, $settingsJson,
                $headStepIndex, $headStateHash, $projectionStepIndex, $completionJson, $createdUtc, $updatedUtc,
                $resolvedSetupJson, $completionCleared, $engineSchemaVersion)
            ON CONFLICT(SessionId) DO UPDATE SET
                ScenarioId = $scenarioId,
                Status = $status,
                SeedValue = $seedValue,
                PinnedCatalogJson = $pinnedCatalogJson,
                SettingsJson = $settingsJson,
                HeadStepIndex = $headStepIndex,
                HeadStateHash = $headStateHash,
                ProjectionStepIndex = $projectionStepIndex,
                CompletionJson = $completionJson,
                UpdatedUtc = $updatedUtc,
                ResolvedSetupJson = $resolvedSetupJson,
                CompletionCleared = $completionCleared,
                EngineSchemaVersion = $engineSchemaVersion;
            """;
        command.Parameters.AddWithValue("$sessionId", session.SessionId);
        command.Parameters.AddWithValue("$scenarioId", session.ScenarioId);
        command.Parameters.AddWithValue("$status", session.Status.ToString());
        command.Parameters.AddWithValue("$seedValue", session.SeedValue);
        command.Parameters.AddWithValue("$pinnedCatalogJson", session.PinnedCatalogJson);
        command.Parameters.AddWithValue("$settingsJson", session.SettingsJson);
        command.Parameters.AddWithValue("$headStepIndex", session.HeadStepIndex);
        command.Parameters.AddWithValue("$headStateHash", SqlBinding.Value(session.HeadStateHash));
        command.Parameters.AddWithValue("$projectionStepIndex", session.ProjectionStepIndex);
        command.Parameters.AddWithValue("$completionJson", SqlBinding.Value(session.CompletionJson));
        command.Parameters.AddWithValue(
            "$resolvedSetupJson",
            session.ResolvedSetupJson is null ? string.Empty : session.ResolvedSetupJson);
        command.Parameters.AddWithValue("$completionCleared", Convert.ToInt32(session.CompletionCleared));
        command.Parameters.AddWithValue("$engineSchemaVersion", session.EngineSchemaVersion);
        command.Parameters.AddWithValue("$createdUtc", session.CreatedUtc.ToString("o"));
        command.Parameters.AddWithValue("$updatedUtc", session.UpdatedUtc.ToString("o"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<DramaGenesisSeedRecord?> GetSeedAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, Status, Mode, SeedJson, DiagnosticsJson, AcceptedBy, AcceptedUtc,
                   DerivedFromSessionId, CreatedUtc, UpdatedUtc
            FROM DramaGenesisSeeds
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSeed(reader) : null;
    }

    public async Task UpsertSeedAsync(DramaGenesisSeedRecord seed, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seed);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        var existing = await GetSeedCoreAsync(connection, transaction, seed.SessionId, cancellationToken);
        if (existing is not null && existing.Status == GenesisSeedStatus.Accepted)
        {
            throw new InvalidOperationException(
                $"The genesis seed for session '{seed.SessionId}' is accepted and immutable.");
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaGenesisSeeds (
                SessionId, Status, Mode, SeedJson, DiagnosticsJson, AcceptedBy, AcceptedUtc,
                DerivedFromSessionId, CreatedUtc, UpdatedUtc)
            VALUES (
                $sessionId, $status, $mode, $seedJson, $diagnosticsJson, $acceptedBy, $acceptedUtc,
                $derivedFromSessionId, $createdUtc, $updatedUtc)
            ON CONFLICT(SessionId) DO UPDATE SET
                Status = $status,
                Mode = $mode,
                SeedJson = $seedJson,
                DiagnosticsJson = $diagnosticsJson,
                AcceptedBy = $acceptedBy,
                AcceptedUtc = $acceptedUtc,
                DerivedFromSessionId = $derivedFromSessionId,
                UpdatedUtc = $updatedUtc;
            """;
        command.Parameters.AddWithValue("$sessionId", seed.SessionId);
        command.Parameters.AddWithValue("$status", seed.Status.ToString());
        command.Parameters.AddWithValue("$mode", seed.Mode.ToString());
        command.Parameters.AddWithValue("$seedJson", seed.SeedJson);
        command.Parameters.AddWithValue("$diagnosticsJson", seed.DiagnosticsJson);
        command.Parameters.AddWithValue("$acceptedBy", SqlBinding.Value(seed.AcceptedBy));
        command.Parameters.AddWithValue("$acceptedUtc", SqlBinding.Value(seed.AcceptedUtc?.ToString("o")));
        command.Parameters.AddWithValue("$derivedFromSessionId", SqlBinding.Value(seed.DerivedFromSessionId));
        command.Parameters.AddWithValue("$createdUtc", seed.CreatedUtc.ToString("o"));
        command.Parameters.AddWithValue("$updatedUtc", seed.UpdatedUtc.ToString("o"));
        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task<DramaGenesisSeedRecord?> GetSeedCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT SessionId, Status, Mode, SeedJson, DiagnosticsJson, AcceptedBy, AcceptedUtc,
                   DerivedFromSessionId, CreatedUtc, UpdatedUtc
            FROM DramaGenesisSeeds
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSeed(reader) : null;
    }

    private static DramaSessionRecord ReadSession(SqliteDataReader reader) => new(
        reader.GetString(0),
        reader.GetString(1),
        Enum.Parse<DramaSessionStatus>(reader.GetString(2)),
        reader.GetInt64(3),
        reader.GetString(4),
        reader.GetString(5),
        reader.GetInt32(6),
        reader.IsDBNull(7) ? null : reader.GetString(7),
        reader.GetInt32(8),
        reader.IsDBNull(9) ? null : reader.GetString(9),
        DateTime.Parse(reader.GetString(10), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        DateTime.Parse(reader.GetString(11), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        reader.IsDBNull(12) ? string.Empty : reader.GetString(12),
        !reader.IsDBNull(13) && reader.GetInt64(13) != 0,
        reader.GetInt32(14));

    private static DramaGenesisSeedRecord ReadSeed(SqliteDataReader reader) => new(
        reader.GetString(0),
        Enum.Parse<GenesisSeedStatus>(reader.GetString(1)),
        Enum.Parse<GenesisSeedMode>(reader.GetString(2)),
        reader.GetString(3),
        reader.GetString(4),
        reader.IsDBNull(5) ? null : reader.GetString(5),
        reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        reader.IsDBNull(7) ? null : reader.GetString(7),
        DateTime.Parse(reader.GetString(8), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
        DateTime.Parse(reader.GetString(9), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
}
