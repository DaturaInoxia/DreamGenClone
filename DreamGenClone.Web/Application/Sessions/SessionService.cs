using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.StoryAnalysis;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Story;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Web.Application.Sessions;

public sealed class SessionService : ISessionService
{
    public const string StorySessionType = "story";
    public const string RolePlaySessionType = "roleplay";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString;
    private readonly ILogger<SessionService> _logger;
    private readonly IRolePlayStateRepository? _rpStateRepository;

    public SessionService(
        IOptions<PersistenceOptions> options,
        ILogger<SessionService> logger,
        IRolePlayStateRepository? rpStateRepository = null)
    {
        _connectionString = options.Value.ConnectionString;
        _logger = logger;
        _rpStateRepository = rpStateRepository;
    }

    public Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default)
    {
        return SaveAsync(session.Id, StorySessionType, session.Title, JsonSerializer.Serialize(session, JsonOptions), cancellationToken);
    }

    public Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default)
    {
        // AdaptiveState is [JsonIgnore] — it lives exclusively in V2 tables and is
        // not serialized into the session blob. CharacterSnapshots sync is handled
        // by IRolePlayStateRepository.SaveAdaptiveStateAsync.
        var payloadJson = JsonSerializer.Serialize(session, JsonOptions);
        return SaveRolePlayAsync(
            session.Id,
            session.Title,
            payloadJson,
            null,
            session.MaxMilestonesToInject,
            session.MaxArcCompletionsToInject,
            session.MaxEncounterCompletionsToInject,
            session.MaxPromptChars,
            session.ContextWindowTurns,
            session.ScenarioCompressionTurnThreshold,
            session.HistoryFullDetailTurnBand,
            session.HistoryNarrativeOnlyTurnBand,
            session.SessionMemoryLongTermTurnThreshold,
            cancellationToken);
    }

    public async Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var row = await LoadRowAsync(sessionId, cancellationToken);
        if (row is null || !string.Equals(row.SessionType, StorySessionType, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return JsonSerializer.Deserialize<StorySession>(row.PayloadJson, JsonOptions);
    }

    public async Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var row = await LoadRowAsync(sessionId, cancellationToken);
        if (row is null || !string.Equals(row.SessionType, RolePlaySessionType, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Role-play session load miss: RequestedId={RequestedId}, RowFound={RowFound}, RowId={RowId}, RowType={RowType}, ConnectionString={ConnectionString}, CurrentDirectory={CurrentDirectory}",
                sessionId,
                row is not null,
                row?.Id,
                row?.SessionType,
                _connectionString,
                Environment.CurrentDirectory);
            return null;
        }

        var session = JsonSerializer.Deserialize<RolePlaySession>(row.PayloadJson, JsonOptions);
        _logger.LogInformation(
            "Role-play session loaded: RequestedId={RequestedId}, RowId={RowId}, PayloadSessionId={PayloadSessionId}, InteractionCount={InteractionCount}",
            sessionId,
            row.Id,
            session?.Id,
            session?.Interactions.Count);

        // AdaptiveState is [JsonIgnore] — load from the authoritative V2 tables.
        // The V2 store is the single source of truth for adaptive state.
        if (session is not null && _rpStateRepository is not null)
        {
            var v2State = await _rpStateRepository.LoadAdaptiveStateAsync(session.Id, cancellationToken);
            if (v2State is not null)
            {
                session.AdaptiveState = v2State;
            }
        }

        NormalizeRolePlaySession(session);
        return session;
    }

    public async Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(string sessionType, CancellationToken cancellationToken = default)
    {
        var results = new List<SessionListItem>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, SessionType, Name, UpdatedUtc, PayloadJson
            FROM Sessions
            WHERE SessionType = $sessionType
            ORDER BY UpdatedUtc DESC;
            """;
        command.Parameters.AddWithValue("$sessionType", sessionType);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetString(0);
            var name = reader.GetString(2);
            var updatedUtc = DateTime.Parse(reader.GetString(3));
            var payloadJson = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);

            var listItem = new SessionListItem
            {
                Id = id,
                SessionType = reader.GetString(1),
                Title = name,
                LastUpdatedUtc = updatedUtc,
                Status = string.Empty,
                InteractionCount = 0
            };

            if (string.Equals(sessionType, RolePlaySessionType, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(payloadJson))
            {
                var rolePlay = JsonSerializer.Deserialize<RolePlaySession>(payloadJson, JsonOptions);
                if (rolePlay is not null)
                {
                    NormalizeRolePlaySession(rolePlay);

                    var status = rolePlay.Status;
                    if (status == RolePlaySessionStatus.NotStarted && rolePlay.Interactions.Count > 0)
                    {
                        status = RolePlaySessionStatus.InProgress;
                    }

                    listItem.EngineKind = rolePlay.EngineKind;
                    listItem.Title = string.IsNullOrWhiteSpace(rolePlay.Title) ? name : rolePlay.Title;
                    listItem.Status = status.ToString();
                    listItem.InteractionCount = rolePlay.Interactions.Count;
                    listItem.LastUpdatedUtc = rolePlay.ModifiedAt == default ? updatedUtc : rolePlay.ModifiedAt;
                }
            }

            results.Add(listItem);
        }

        _logger.LogInformation(
            SessionLogEvents.RetrievedSessions,
            "Retrieved {Count} persisted sessions for type {SessionType}",
            results.Count,
            sessionType);
        return results;
    }

    public async Task<IReadOnlyList<RolePlaySessionSummary>> GetRolePlaySessionSummariesAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<RolePlaySessionSummary>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT Id, Name, PayloadJson, UpdatedUtc
                FROM Sessions
                WHERE SessionType = $sessionType
                ORDER BY UpdatedUtc DESC;
                """;
            command.Parameters.AddWithValue("$sessionType", RolePlaySessionType);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var rowId = reader.GetString(0);
                var rowName = reader.GetString(1);
                var payloadJson = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                var updatedUtc = DateTime.TryParse(
                    reader.GetString(3),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out var parsedUpdatedUtc)
                    ? parsedUpdatedUtc
                    : DateTime.UtcNow;

                results.Add(BuildSessionSummary(rowId, rowName, payloadJson, updatedUtc));
            }
        }

        await AttachAdaptiveRoleSummariesAsync(connection, results, cancellationToken);

        _logger.LogInformation("Retrieved {Count} role-play session summaries", results.Count);
        return results;
    }

    private RolePlaySessionSummary BuildSessionSummary(
        string rowId,
        string rowName,
        string payloadJson,
        DateTime updatedUtc)
    {
        RolePlaySessionSummary? parsed = null;
        if (!string.IsNullOrWhiteSpace(payloadJson))
        {
            try
            {
                parsed = JsonSerializer.Deserialize<RolePlaySessionSummary>(payloadJson, JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Could not read the role-play summary for session {SessionId}", rowId);
            }
        }

        var summary = parsed ?? new RolePlaySessionSummary();

        // The row is authoritative for identity. A malformed or older payload must still produce a
        // usable row rather than take the whole page down with it.
        summary.Id = rowId;
        if (string.IsNullOrWhiteSpace(summary.Title))
        {
            summary.Title = rowName;
        }

        if (summary.ModifiedAt == default)
        {
            summary.ModifiedAt = updatedUtc;
        }

        if (summary.Status == RolePlaySessionStatus.NotStarted && summary.InteractionCount > 0)
        {
            summary.Status = RolePlaySessionStatus.InProgress;
        }

        return summary;
    }

    /// <summary>
    /// Adds the two adaptive-state lookups the list renders (character roles and encounter profile
    /// ids) with one small query. The full <see cref="DreamGenClone.Domain.RolePlay.AdaptiveScenarioState"/>
    /// is deliberately not loaded here: it carries large semantic/snapshot blobs that a list row
    /// never reads.
    /// </summary>
    private async Task AttachAdaptiveRoleSummariesAsync(
        SqliteConnection connection,
        IReadOnlyList<RolePlaySessionSummary> summaries,
        CancellationToken cancellationToken)
    {
        if (summaries.Count == 0)
        {
            return;
        }

        try
        {
            var summariesById = summaries.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);

            // SQLite's default host-parameter limit is 999. A session list can outgrow that, so the
            // ids are queried in bounded batches instead of one giant IN clause.
            const int batchSize = 400;
            for (var start = 0; start < summaries.Count; start += batchSize)
            {
                var count = Math.Min(batchSize, summaries.Count - start);
                await using var command = connection.CreateCommand();
                var parameterNames = new List<string>(count);
                for (var i = 0; i < count; i++)
                {
                    var parameterName = $"$id{i}";
                    parameterNames.Add(parameterName);
                    command.Parameters.AddWithValue(parameterName, summaries[start + i].Id);
                }

                command.CommandText = $"""
                    SELECT SessionId, CharacterSnapshotsJson, CharacterEncounterProfileIdsJson
                    FROM RolePlayV2AdaptiveStates
                    WHERE SessionId IN ({string.Join(", ", parameterNames)});
                    """;

                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (!summariesById.TryGetValue(reader.GetString(0), out var summary))
                    {
                        continue;
                    }

                    if (!reader.IsDBNull(1))
                    {
                        ApplyCharacterRoles(summary, reader.GetString(1));
                    }

                    if (!reader.IsDBNull(2))
                    {
                        ApplyEncounterProfiles(summary, reader.GetString(2));
                    }
                }
            }
        }
        catch (SqliteException ex)
        {
            // A database created before the V2 store existed has no role rows. The list is still
            // complete; only the role/profile suffixes are absent.
            _logger.LogDebug(ex, "Adaptive role summaries are unavailable; listing sessions without them");
        }
    }

    private static void ApplyCharacterRoles(RolePlaySessionSummary summary, string snapshotsJson)
    {
        List<CharacterRoleSnapshot>? snapshots;
        try
        {
            snapshots = JsonSerializer.Deserialize<List<CharacterRoleSnapshot>>(snapshotsJson, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (snapshots is null)
        {
            return;
        }

        foreach (var snapshot in snapshots)
        {
            if (!string.IsNullOrWhiteSpace(snapshot.CharacterId)
                && !string.IsNullOrWhiteSpace(snapshot.CharacterRole))
            {
                summary.CharacterRoles[snapshot.CharacterId] = snapshot.CharacterRole;
            }
        }
    }

    private static void ApplyEncounterProfiles(RolePlaySessionSummary summary, string profilesJson)
    {
        Dictionary<string, string>? profiles;
        try
        {
            profiles = JsonSerializer.Deserialize<Dictionary<string, string>>(profilesJson, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (profiles is null)
        {
            return;
        }

        foreach (var (characterId, profileId) in profiles)
        {
            if (!string.IsNullOrWhiteSpace(characterId) && !string.IsNullOrWhiteSpace(profileId))
            {
                summary.CharacterEncounterProfileIds[characterId] = profileId;
            }
        }
    }

    private sealed class CharacterRoleSnapshot
    {
        public string? CharacterId { get; set; }

        public string? CharacterRole { get; set; }
    }

    public async Task<SessionExportEnvelope?> GetExportEnvelopeAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var row = await LoadRowAsync(sessionId, cancellationToken);
        if (row is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(row.PayloadJson);
        return new SessionExportEnvelope
        {
            SchemaVersion = 1,
            SessionType = row.SessionType,
            Payload = document.RootElement.Clone()
        };
    }

    public async Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Sessions WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", sessionId);

        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affected > 0)
        {
            _logger.LogInformation(SessionLogEvents.DeletedSession, "Deleted persisted session {SessionId}", sessionId);
        }

        return affected > 0;
    }

    internal Task SaveImportedPayloadAsync(string sessionType, string name, string payloadJson, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString();
        return SaveAsync(id, sessionType, name, payloadJson, cancellationToken);
    }

    private async Task SaveAsync(string id, string sessionType, string name, string payloadJson, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Sessions (Id, SessionType, Name, PayloadJson, UpdatedUtc)
            VALUES ($id, $sessionType, $name, $payloadJson, $updatedUtc)
            ON CONFLICT(Id) DO UPDATE SET
                SessionType = excluded.SessionType,
                Name = excluded.Name,
                PayloadJson = excluded.PayloadJson,
                UpdatedUtc = excluded.UpdatedUtc;
            """;

        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$sessionType", sessionType);
        command.Parameters.AddWithValue("$name", string.IsNullOrWhiteSpace(name) ? "Untitled Session" : name.Trim());
        command.Parameters.AddWithValue("$payloadJson", payloadJson);
        command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));

        await command.ExecuteNonQueryAsync(cancellationToken);
        _logger.LogInformation(SessionLogEvents.PersistedSession, "Persisted session {SessionId} as {SessionType}", id, sessionType);
    }

    private async Task SaveRolePlayAsync(string id, string name, string payloadJson, string? adaptiveStateJson, int? maxMilestonesToInject, int? maxArcCompletionsToInject, int? maxEncounterCompletionsToInject, int? maxPromptChars, int? contextWindowTurns, int? scenarioCompressionTurnThreshold, int? historyFullDetailTurnBand, int? historyNarrativeOnlyTurnBand, int? sessionMemoryLongTermTurnThreshold, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var tx = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = tx;
            command.CommandText = """
                INSERT INTO Sessions (Id, SessionType, Name, PayloadJson, AdaptiveStateJson, MaxMilestonesToInject, MaxArcCompletionsToInject, MaxEncounterCompletionsToInject, MaxPromptChars, ContextWindowTurns, ScenarioCompressionTurnThreshold, HistoryFullDetailTurnBand, HistoryNarrativeOnlyTurnBand, SessionMemoryLongTermTurnThreshold, UpdatedUtc)
                VALUES ($id, $sessionType, $name, $payloadJson, $adaptiveStateJson, $maxMilestonesToInject, $maxArcCompletionsToInject, $maxEncounterCompletionsToInject, $maxPromptChars, $contextWindowTurns, $scenarioCompressionTurnThreshold, $historyFullDetailTurnBand, $historyNarrativeOnlyTurnBand, $sessionMemoryLongTermTurnThreshold, $updatedUtc)
                ON CONFLICT(Id) DO UPDATE SET
                    SessionType = excluded.SessionType,
                    Name = excluded.Name,
                    PayloadJson = excluded.PayloadJson,
                    AdaptiveStateJson = excluded.AdaptiveStateJson,
                    MaxMilestonesToInject = excluded.MaxMilestonesToInject,
                    MaxArcCompletionsToInject = excluded.MaxArcCompletionsToInject,
                    MaxEncounterCompletionsToInject = excluded.MaxEncounterCompletionsToInject,
                    MaxPromptChars = excluded.MaxPromptChars,
                    ContextWindowTurns = excluded.ContextWindowTurns,
                    ScenarioCompressionTurnThreshold = excluded.ScenarioCompressionTurnThreshold,
                    HistoryFullDetailTurnBand = excluded.HistoryFullDetailTurnBand,
                    HistoryNarrativeOnlyTurnBand = excluded.HistoryNarrativeOnlyTurnBand,
                    SessionMemoryLongTermTurnThreshold = excluded.SessionMemoryLongTermTurnThreshold,
                    UpdatedUtc = excluded.UpdatedUtc;
                """;

            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$sessionType", RolePlaySessionType);
            command.Parameters.AddWithValue("$name", string.IsNullOrWhiteSpace(name) ? "Untitled Session" : name.Trim());
            command.Parameters.AddWithValue("$payloadJson", payloadJson);
            command.Parameters.AddWithValue("$adaptiveStateJson", (object?)adaptiveStateJson ?? DBNull.Value);
            command.Parameters.AddWithValue("$maxMilestonesToInject", (object?)maxMilestonesToInject ?? DBNull.Value);
            command.Parameters.AddWithValue("$maxArcCompletionsToInject", (object?)maxArcCompletionsToInject ?? DBNull.Value);
            command.Parameters.AddWithValue("$maxEncounterCompletionsToInject", (object?)maxEncounterCompletionsToInject ?? DBNull.Value);
            command.Parameters.AddWithValue("$maxPromptChars", (object?)maxPromptChars ?? DBNull.Value);
            command.Parameters.AddWithValue("$contextWindowTurns", (object?)contextWindowTurns ?? DBNull.Value);
            command.Parameters.AddWithValue("$scenarioCompressionTurnThreshold", (object?)scenarioCompressionTurnThreshold ?? DBNull.Value);
            command.Parameters.AddWithValue("$historyFullDetailTurnBand", (object?)historyFullDetailTurnBand ?? DBNull.Value);
            command.Parameters.AddWithValue("$historyNarrativeOnlyTurnBand", (object?)historyNarrativeOnlyTurnBand ?? DBNull.Value);
            command.Parameters.AddWithValue("$sessionMemoryLongTermTurnThreshold", (object?)sessionMemoryLongTermTurnThreshold ?? DBNull.Value);
            command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);
        _logger.LogInformation(SessionLogEvents.PersistedSession, "Persisted session {SessionId} as {SessionType}", id, RolePlaySessionType);
    }

    private async Task<SessionRow?> LoadRowAsync(string sessionId, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, SessionType, Name, PayloadJson, AdaptiveStateJson, UpdatedUtc FROM Sessions WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new SessionRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            DateTime.Parse(reader.GetString(5)));
    }

    private sealed record SessionRow(string Id, string SessionType, string Name, string PayloadJson, string? AdaptiveStateJson, DateTime UpdatedUtc);

    private static void NormalizeRolePlaySession(RolePlaySession? session)
    {
        if (session is null)
        {
            return;
        }

        session.AdaptiveState ??= new AdaptiveScenarioState();

        // SessionId in AdaptiveScenarioState is the foreign-key used by SaveAdaptiveStateAsync.
        // It is not set in old PayloadJson blobs; always stamp it from the authoritative session Id.
        if (string.IsNullOrWhiteSpace(session.AdaptiveState.SessionId))
        {
            session.AdaptiveState.SessionId = session.Id;
        }

        session.AdaptiveState.CompletedScenarios = Math.Max(
            session.AdaptiveState.CompletedScenarios,
            session.AdaptiveState.ScenarioHistory.Count);
        session.AdaptiveState.TurnsSinceCommitment = Math.Max(0, session.AdaptiveState.TurnsSinceCommitment);
        session.AdaptiveState.TurnsInApproaching = Math.Max(0, session.AdaptiveState.TurnsInApproaching);

        if (string.IsNullOrWhiteSpace(session.AdaptiveIntensityProfileId)
            && !string.IsNullOrWhiteSpace(session.SelectedIntensityProfileId))
        {
            session.AdaptiveIntensityProfileId = session.SelectedIntensityProfileId;
        }

        // V2 tables are the single source of truth for adaptive state.
        // No repair logic needed — ActiveScenarioId, ThemeSelectionRule, and
        // CurrentPhase are loaded directly from RolePlayV2AdaptiveStates.
    }
}
