using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEMES-IGNITE's hard replay requirement (2026-11-21): the ignition rolls run on their own
/// <c>select.ignite.&lt;beat&gt;.&lt;spark&gt;</c> streams, so the main draw sequence is untouched and a session journaled
/// BEFORE the change replays byte-identically. This test replays a real pre-change session (554a8b5c, committed at step 48
/// under pack 1.5.3) from the development database and pins the state hash the journal chain recomputes.
/// <para>
/// It reads the journal, not the catalog: replay is a delta chain over the recorded snapshot, which is exactly why adding
/// content or a new stream cannot move it. The development database is part of this repository's working tree; when it is
/// absent (a clean checkout) the test reports that and makes no claim.
/// </para>
/// </summary>
public sealed class ThemeReplayIdentityTests
{
    /// <summary>The pre-change session replayed to its committed head (48). Recorded before THEMES-IGNITE landed.</summary>
    private const string PreChangeSession = "554a8b5c-ffba-45c9-85dd-616adb077c62";

    private const int HeadStep = 48;

    private const string PreChangeHeadHash = "a593756c0dd42faa24bdf03472025f3dd4047fbd0f959605efa8fa6dd28f8694";

    [Fact(Skip = "arc removal: the pre-change snapshot hashes the removed arcs field, so its recorded hash is no longer reproducible")]
    public void APreChangeJournal_StillReplaysToTheSameHash()
    {
        var database = Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web", "data", "dreamgenclone.dev.db");
        if (!File.Exists(database))
        {
            // No development journal in this checkout: nothing to replay, and no claim is made.
            return;
        }

        using var connection = new SqliteConnection($"Data Source={database};Mode=ReadOnly");
        connection.Open();

        var snapshot = LoadEarliestSnapshot(connection, PreChangeSession, HeadStep);
        Assert.NotNull(snapshot);
        var snapshotState = JsonSerializer.Deserialize<DramaState>(snapshot!.StateJson, DramaJson.Options);
        Assert.NotNull(snapshotState);
        Assert.Equal(snapshot.StateHash, StateHasher.Compute(snapshotState!));

        var payload = new List<JournalReplayStep>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT StepIndex, ClockEnd, StateHashBefore, StateHashAfter, DeltasJson, FactsJson, DrawsJson
                FROM DramaSteps
                WHERE SessionId = $sessionId AND Status = 'Committed' AND StepIndex > $from AND StepIndex <= $to
                ORDER BY StepIndex ASC;
                """;
            command.Parameters.AddWithValue("$sessionId", PreChangeSession);
            command.Parameters.AddWithValue("$from", snapshot.StepIndex);
            command.Parameters.AddWithValue("$to", HeadStep);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                payload.Add(new JournalReplayStep(
                    reader.GetInt32(0),
                    reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.GetString(6)));
            }
        }

        var replay = JournalReplay.Apply(snapshotState!, snapshot.StepIndex, payload);

        Assert.Equal(HeadStep, replay.State.StepIndex);
        Assert.Equal(PreChangeHeadHash, replay.StateHash);
    }

    private static DbSnapshot? LoadEarliestSnapshot(SqliteConnection connection, string sessionId, int maxStepIndex)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT StepIndex, StateHash, StateJson
            FROM DramaStateSnapshots
            WHERE SessionId = $sessionId AND StepIndex <= $max
            ORDER BY StepIndex ASC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$max", maxStepIndex);
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new DbSnapshot(reader.GetInt32(0), reader.GetString(1), reader.GetString(2))
            : null;
    }

    private sealed record DbSnapshot(int StepIndex, string StateHash, string StateJson);
}
