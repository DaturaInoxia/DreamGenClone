using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The sessions list reads a lightweight projection instead of loading every full session. These
/// tests pin the projection's contract: the row identity wins, the transcript is counted rather
/// than materialized, display summaries survive, and a malformed payload cannot take the list down.
/// </summary>
public sealed class RolePlaySessionSummaryTests
{
    [Fact]
    public async Task Summaries_ProjectDisplayFieldsAndCountInteractionsWithoutMaterializingThem()
    {
        var dbPath = NewDatabasePath();
        await using (var connection = await OpenConnectionAsync(dbPath))
        {
            await CreateSessionsTableAsync(connection);

            await InsertSessionAsync(
                connection,
                id: "row-id",
                name: "Row Name",
                updatedUtc: "2026-01-02T03:04:05.0000000Z",
                payloadJson: """
                    {
                      "id": "payload-id",
                      "title": "The Long Night",
                      "engineKind": 1,
                      "scenarioId": "scenario-1",
                      "status": 0,
                      "personaName": "Alex",
                      "personaRole": "Husband",
                      "modifiedAt": "2026-01-02T03:04:05Z",
                      "sessionThemeSelections": [
                        { "themeId": "theme-a", "tier": 2 }
                      ],
                      "characterPerspectives": [
                        { "characterId": "char-1", "characterName": "Mara", "perspectiveMode": 1 }
                      ],
                      "interactions": [
                        { "id": "i1", "content": "first", "nested": { "x": 1 } },
                        { "id": "i2", "content": "second" }
                      ]
                    }
                    """);
        }

        try
        {
            var service = CreateService(dbPath);
            var summaries = await service.GetRolePlaySessionSummariesAsync();

            var summary = Assert.Single(summaries);
            Assert.Equal("row-id", summary.Id);
            Assert.Equal("The Long Night", summary.Title);
            Assert.Equal(RolePlayEngineKind.Drama, summary.EngineKind);
            Assert.Equal(RolePlaySessionStatus.InProgress, summary.Status);
            Assert.Equal(2, summary.InteractionCount);
            Assert.Equal("scenario-1", summary.ScenarioId);
            Assert.Equal("Alex", summary.PersonaName);
            Assert.Equal("Husband", summary.PersonaRole);
            Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), summary.ModifiedAt);
            Assert.Equal("theme-a", Assert.Single(summary.SessionThemeSelections).ThemeId);
            Assert.Equal("char-1", Assert.Single(summary.CharacterPerspectives).CharacterId);
            Assert.Empty(summary.CharacterRoles);
            Assert.Empty(summary.CharacterEncounterProfileIds);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task Summaries_AttachCharacterRolesAndEncounterProfilesFromTheAdaptiveState()
    {
        var dbPath = NewDatabasePath();
        await using (var connection = await OpenConnectionAsync(dbPath))
        {
            await CreateSessionsTableAsync(connection);
            await CreateAdaptiveStateTableAsync(connection);

            await InsertSessionAsync(
                connection,
                id: "row-id",
                name: "The Party",
                updatedUtc: "2026-02-03T10:11:12.0000000Z",
                payloadJson: """
                    {
                      "title": "The Party",
                      "personaName": "Alex",
                      "personaRole": "Husband",
                      "interactions": []
                    }
                    """);

            await using var roleCommand = connection.CreateCommand();
            roleCommand.CommandText = """
                INSERT INTO RolePlayV2AdaptiveStates (SessionId, CharacterSnapshotsJson, CharacterEncounterProfileIdsJson)
                VALUES ($sessionId, $snapshots, $profiles);
                """;
            roleCommand.Parameters.AddWithValue("$sessionId", "row-id");
            roleCommand.Parameters.AddWithValue(
                "$snapshots",
                """[{"CharacterId":"char-1","CharacterRole":"Wife"}]""");
            roleCommand.Parameters.AddWithValue(
                "$profiles",
                """{"__persona__":"profile-persona","char-1":"profile-wife"}""");
            await roleCommand.ExecuteNonQueryAsync();
        }

        try
        {
            var service = CreateService(dbPath);
            var summaries = await service.GetRolePlaySessionSummariesAsync();

            var summary = Assert.Single(summaries);
            Assert.Equal("Wife", summary.CharacterRoles["char-1"]);
            Assert.Equal("profile-persona", summary.CharacterEncounterProfileIds["__persona__"]);
            Assert.Equal("profile-wife", summary.CharacterEncounterProfileIds["char-1"]);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task Summaries_FallBackToTheRowWhenThePayloadIsMalformed()
    {
        var dbPath = NewDatabasePath();
        await using (var connection = await OpenConnectionAsync(dbPath))
        {
            await CreateSessionsTableAsync(connection);

            await InsertSessionAsync(
                connection,
                id: "broken-row",
                name: "Recovered Title",
                updatedUtc: "2026-03-04T05:06:07.0000000Z",
                payloadJson: "{ this is not json");
        }

        try
        {
            var service = CreateService(dbPath);
            var summaries = await service.GetRolePlaySessionSummariesAsync();

            var summary = Assert.Single(summaries);
            Assert.Equal("broken-row", summary.Id);
            Assert.Equal("Recovered Title", summary.Title);
            Assert.Equal(RolePlaySessionStatus.NotStarted, summary.Status);
            Assert.Equal(0, summary.InteractionCount);
            Assert.Equal(new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc), summary.ModifiedAt);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    [Fact]
    public async Task Summaries_DoNotPromoteAStatusWhenThereAreNoInteractions()
    {
        var dbPath = NewDatabasePath();
        await using (var connection = await OpenConnectionAsync(dbPath))
        {
            await CreateSessionsTableAsync(connection);

            await InsertSessionAsync(
                connection,
                id: "row-id",
                name: "Fresh Session",
                updatedUtc: "2026-04-05T06:07:08.0000000Z",
                payloadJson: """{ "title": "Fresh Session", "status": 0, "interactions": [] }""");
        }

        try
        {
            var service = CreateService(dbPath);
            var summaries = await service.GetRolePlaySessionSummariesAsync();

            var summary = Assert.Single(summaries);
            Assert.Equal(RolePlaySessionStatus.NotStarted, summary.Status);
        }
        finally
        {
            DeleteDatabaseFiles(dbPath);
        }
    }

    private static SessionService CreateService(string dbPath)
    {
        var options = Options.Create(new PersistenceOptions
        {
            ConnectionString = $"Data Source={dbPath};Pooling=False"
        });
        return new SessionService(options, NullLogger<SessionService>.Instance);
    }

    private static string NewDatabasePath()
        => Path.Combine(Path.GetTempPath(), $"rp-session-summary-{Guid.NewGuid():N}.db");

    private static async Task<SqliteConnection> OpenConnectionAsync(string dbPath)
    {
        var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        await connection.OpenAsync();
        return connection;
    }

    private static async Task CreateSessionsTableAsync(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE Sessions (
                Id TEXT PRIMARY KEY,
                SessionType TEXT NOT NULL,
                Name TEXT NOT NULL,
                PayloadJson TEXT NOT NULL,
                UpdatedUtc TEXT NOT NULL
            );
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task CreateAdaptiveStateTableAsync(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE RolePlayV2AdaptiveStates (
                SessionId TEXT PRIMARY KEY,
                CharacterSnapshotsJson TEXT NULL,
                CharacterEncounterProfileIdsJson TEXT NULL
            );
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertSessionAsync(
        SqliteConnection connection,
        string id,
        string name,
        string updatedUtc,
        string payloadJson)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Sessions (Id, SessionType, Name, PayloadJson, UpdatedUtc)
            VALUES ($id, 'roleplay', $name, $payload, $updatedUtc);
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$updatedUtc", updatedUtc);
        await command.ExecuteNonQueryAsync();
    }

    private static void DeleteDatabaseFiles(string dbPath)
    {
        SqliteConnection.ClearAllPools();

        foreach (var path in new[] { dbPath, $"{dbPath}-wal", $"{dbPath}-shm" })
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }

                    break;
                }
                catch (IOException) when (attempt < 4)
                {
                    Thread.Sleep(50);
                }
            }
        }
    }
}
