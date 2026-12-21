using System.Globalization;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;

/// <summary>
/// B-170 DATA-MODEL section 2.2: raw-SQLite persistence for <c>DramaContentPackState</c> — the one-row
/// bookkeeping record the Drama seeder keeps for the <c>drama-core</c> content pack.
/// </summary>
public sealed class DramaContentPackStateRepository
{
    private readonly string _connectionString;

    public DramaContentPackStateRepository(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task SaveAsync(DramaContentPackState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DramaContentPackState (PackId, PackVersion, PackHash, AppliedUtc, ReportJson)
            VALUES ($packId, $packVersion, $packHash, $appliedUtc, $reportJson)
            ON CONFLICT(PackId) DO UPDATE SET
                PackVersion = $packVersion,
                PackHash = $packHash,
                AppliedUtc = $appliedUtc,
                ReportJson = $reportJson;
            """;
        command.Parameters.AddWithValue("$packId", state.PackId);
        command.Parameters.AddWithValue("$packVersion", state.PackVersion);
        command.Parameters.AddWithValue("$packHash", state.PackHash);
        command.Parameters.AddWithValue("$appliedUtc", state.AppliedUtc.ToString("o"));
        command.Parameters.AddWithValue("$reportJson", state.ReportJson);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<DramaContentPackState?> GetAsync(string packId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(packId))
            throw new ArgumentException("PackId is required.", nameof(packId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT PackId, PackVersion, PackHash, AppliedUtc, ReportJson
            FROM DramaContentPackState
            WHERE PackId = $packId;
            """;
        command.Parameters.AddWithValue("$packId", packId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new DramaContentPackState(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            DateTime.Parse(reader.GetString(3), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            reader.GetString(4));
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
