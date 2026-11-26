// B-170 T-S2-40: the journal inspection and rebuild DbQuery commands.
//
//   drama-steps <sessionId>               one line per journal row: index, attempt, status, kind, storylet, failure code
//   drama-state <sessionId>               replays the journal, checks the recorded head hash, prints a compact dump
//   drama-replay <sessionId> <stepIndex>  verifies the hash chain and prints every step hash; exit 1 on DRAMA-JRN-001
//   drama-rebuild-projections <sessionId> re-projects DramaFacts and DramaBeliefs from the journal (read-write)
//
// DbQuery is deliberately Domain-only (no Infrastructure, no Web), so this command re-states the journal queries against
// the raw SqliteConnection and then calls the SAME pure replay (Domain JournalReplay) the Web's DramaReplayer calls. The
// replay itself is never re-implemented here: only the SQL that feeds it. Keep this file in sync with
// DramaJournalStore (DATA-MODEL 2.5-2.8) and DramaReplayer (T-S2-40).

using System.Globalization;
using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using Microsoft.Data.Sqlite;

internal static class DramaJournalCommands
{
    private const string JournalErrorCode = "DRAMA-JRN-001";

    /// <summary>The <c>--session</c> value every journal command takes.</summary>
    public static string RequireSession(string[] args) => RequireOption(args, "--session");

    /// <summary>The <c>--to</c> step index <c>drama-replay</c> takes.</summary>
    public static int RequireToStep(string[] args)
    {
        var raw = RequireOption(args, "--to");
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var stepIndex))
        {
            throw new ArgumentException($"Option '--to' must be an integer step index, got '{raw}'.");
        }

        if (stepIndex < 0)
        {
            throw new ArgumentException($"Option '--to' must not be negative, got {stepIndex}.");
        }

        return stepIndex;
    }

    public static async Task<int> RunStepsAsync(SqliteConnection connection, string sessionId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT StepIndex, Attempt, Status, Kind, PlanJson, FailureJson
            FROM DramaSteps
            WHERE SessionId = $sessionId
            ORDER BY StepIndex ASC, Attempt ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var rows = 0;
        Console.WriteLine($"session {sessionId} steps:");
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows++;
            var stepIndex = reader.GetInt32(0);
            var attempt = reader.GetInt32(1);
            var status = reader.GetString(2);
            var kind = reader.GetString(3);
            var storylet = reader.IsDBNull(4) ? "-" : ReadPlanString(reader.GetString(4), "storyletId");
            var code = reader.IsDBNull(5) ? "-" : ReadPlanString(reader.GetString(5), "code");
            Console.WriteLine(
                $"  step {stepIndex} attempt {attempt} {status} {kind} storylet={storylet} code={code}");
        }

        if (rows == 0)
        {
            Console.WriteLine($"  (no journal rows for session '{sessionId}')");
        }

        return 0;
    }

    public static async Task<int> RunStateAsync(SqliteConnection connection, string sessionId)
    {
        var session = await LoadSessionAsync(connection, sessionId)
            ?? throw new DramaConfigurationException(
                JournalErrorCode,
                $"Drama session '{sessionId}' does not exist; there is no head state to recompute ({JournalErrorCode}).");

        var replay = await ReplayAsync(connection, sessionId, session.HeadStepIndex);
        Console.WriteLine(
            $"session {sessionId}: head step {session.HeadStepIndex}, replayed hash {replay.StateHash}, "
            + $"recorded head hash {Describe(session.HeadStateHash)}");

        if (session.HeadStateHash is not null
            && !string.Equals(session.HeadStateHash, replay.StateHash, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"Session '{sessionId}' records head state hash {session.HeadStateHash} at step {session.HeadStepIndex} "
                + $"but the journal replay recomputes {replay.StateHash} ({JournalErrorCode}).");
        }

        var state = replay.State;
        Console.WriteLine(
            $"  clock={state.Clock.Minute} step={state.StepIndex} arrangement={state.Arrangement} "
            + $"agents={state.Agents.Count} dyads={state.Dyads.Count} couples={state.Couples.Count} "
            + $"reasons={state.Reasons.Count} beliefs={state.Beliefs.Count} facts={state.Facts.Count} "
            + $"arcs={state.Arcs.Count} cooldowns={state.Cooldowns.Count} rngStreams={state.Rng.Count}");

        foreach (var agent in state.Agents.Values)
        {
            Console.WriteLine(
                $"  agent {agent.AgentId} role={agent.Role} control={agent.Control} at={Describe(agent.LocationId)} "
                + $"dims={agent.Dims.Count} limits={agent.Limits.Count}");
        }

        foreach (var pair in state.Rng)
        {
            Console.WriteLine($"  rng {pair.Key} nextIndex={pair.Value}");
        }

        return 0;
    }

    public static async Task<int> RunReplayAsync(SqliteConnection connection, string sessionId, int toStepIndex)
    {
        try
        {
            var replay = await ReplayAsync(connection, sessionId, toStepIndex);
            Console.WriteLine(
                $"session {sessionId} replayed to step {toStepIndex}: {replay.HashChain.Count} hash link(s), "
                + $"state hash {replay.StateHash}");
            foreach (var entry in replay.HashChain)
            {
                var source = entry.FromSnapshot ? "snapshot" : "delta";
                Console.WriteLine($"  step {entry.StepIndex} {source} {entry.StateHash}");
            }

            return 0;
        }
        catch (DramaConfigurationException exception) when (string.Equals(exception.Code, JournalErrorCode, StringComparison.Ordinal))
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    public static async Task<int> RunRebuildProjectionsAsync(SqliteConnection connection, string sessionId)
    {
        var session = await LoadSessionAsync(connection, sessionId)
            ?? throw new DramaConfigurationException(
                JournalErrorCode,
                $"Drama session '{sessionId}' does not exist; there is no journal to project ({JournalErrorCode}).");

        // The replay verifies the journal before anything is rewritten: a tampered journal never overwrites projections.
        var replay = await ReplayAsync(connection, sessionId, session.HeadStepIndex);
        var steps = await LoadCommittedStepsAsync(connection, sessionId);

        var facts = new List<DbFact>();
        var beliefs = new SortedDictionary<string, DbBelief>(StringComparer.Ordinal);
        foreach (var step in steps)
        {
            if (!string.IsNullOrWhiteSpace(step.FactsJson))
            {
                foreach (var fact in ParseFacts(step.FactsJson, step.StepIndex))
                {
                    facts.Add(new DbFact(
                        fact.FactId,
                        fact.StepIndex,
                        fact.FactTypeId,
                        JsonSerializer.Serialize(fact.Args, DramaJson.Options),
                        fact.Provenance,
                        fact.Channel,
                        fact.Truth,
                        fact.ClockMinute,
                        fact.IsMilestone,
                        fact.PlannedCheckId,
                        fact.EvidenceSpan));
                }
            }

            if (string.IsNullOrWhiteSpace(step.DeltasJson))
            {
                continue;
            }

            var delta = DramaJournalDelta.Parse(step.DeltasJson, step.StepIndex);
            foreach (var belief in delta.Beliefs)
            {
                var key = $"{belief.HolderId}|{belief.PropositionKey}";
                beliefs[key] = new DbBelief(
                    belief.HolderId,
                    belief.PropositionKey,
                    belief.BelievedValue,
                    belief.Confidence,
                    belief.Level,
                    belief.Pretence,
                    step.StepIndex,
                    belief.AboutAgentId,
                    belief.SourceFactId);
            }
        }

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        await using (var deleteFacts = connection.CreateCommand())
        {
            deleteFacts.Transaction = transaction;
            deleteFacts.CommandText = "DELETE FROM DramaFacts WHERE SessionId = $sessionId;";
            deleteFacts.Parameters.AddWithValue("$sessionId", sessionId);
            await deleteFacts.ExecuteNonQueryAsync();
        }

        await using (var deleteBeliefs = connection.CreateCommand())
        {
            deleteBeliefs.Transaction = transaction;
            deleteBeliefs.CommandText = "DELETE FROM DramaBeliefs WHERE SessionId = $sessionId;";
            deleteBeliefs.Parameters.AddWithValue("$sessionId", sessionId);
            await deleteBeliefs.ExecuteNonQueryAsync();
        }

        foreach (var fact in facts)
        {
            await using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO DramaFacts (
                    FactId, SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel,
                    Truth, ClockMinute, IsMilestone, PlannedCheckId, EvidenceSpan)
                VALUES (
                    $factId, $sessionId, $stepIndex, $factTypeId, $argsJson, $provenance, $channel,
                    $truth, $clockMinute, $isMilestone, $plannedCheckId, $evidenceSpan);
                """;
            insert.Parameters.AddWithValue("$factId", fact.FactId);
            insert.Parameters.AddWithValue("$sessionId", sessionId);
            insert.Parameters.AddWithValue("$stepIndex", fact.StepIndex);
            insert.Parameters.AddWithValue("$factTypeId", fact.FactTypeId);
            insert.Parameters.AddWithValue("$argsJson", fact.ArgsJson);
            insert.Parameters.AddWithValue("$provenance", fact.Provenance);
            insert.Parameters.AddWithValue("$channel", fact.Channel);
            insert.Parameters.AddWithValue("$truth", Convert.ToInt32(fact.Truth));
            insert.Parameters.AddWithValue("$clockMinute", fact.ClockMinute);
            insert.Parameters.AddWithValue("$isMilestone", Convert.ToInt32(fact.IsMilestone));
            insert.Parameters.AddWithValue("$plannedCheckId", SqlValue(fact.PlannedCheckId));
            insert.Parameters.AddWithValue("$evidenceSpan", SqlValue(fact.EvidenceSpan));
            await insert.ExecuteNonQueryAsync();
        }

        foreach (var belief in beliefs.Values)
        {
            await using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO DramaBeliefs (
                    SessionId, HolderId, PropositionKey, BelievedValue, Confidence, Level,
                    AboutAgentId, Pretence, SourceFactId, StepIndex)
                VALUES (
                    $sessionId, $holderId, $propositionKey, $believedValue, $confidence, $level,
                    $aboutAgentId, $pretence, $sourceFactId, $stepIndex);
                """;
            insert.Parameters.AddWithValue("$sessionId", sessionId);
            insert.Parameters.AddWithValue("$holderId", belief.HolderId);
            insert.Parameters.AddWithValue("$propositionKey", belief.PropositionKey);
            insert.Parameters.AddWithValue("$believedValue", Convert.ToInt32(belief.BelievedValue));
            insert.Parameters.AddWithValue("$confidence", belief.Confidence.ToString(CultureInfo.InvariantCulture));
            insert.Parameters.AddWithValue("$level", belief.Level);
            insert.Parameters.AddWithValue("$aboutAgentId", SqlValue(belief.AboutAgentId));
            insert.Parameters.AddWithValue("$pretence", belief.Pretence);
            insert.Parameters.AddWithValue("$sourceFactId", SqlValue(belief.SourceFactId));
            insert.Parameters.AddWithValue("$stepIndex", belief.StepIndex);
            await insert.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();

        Console.WriteLine(
            $"session {sessionId} projections rebuilt from the journal: facts={facts.Count} beliefs={beliefs.Count} "
            + $"headHash={replay.StateHash}");
        return 0;
    }

    private static async Task<DbReplay> ReplayAsync(SqliteConnection connection, string sessionId, int toStepIndex)
    {
        var steps = await LoadCommittedStepsAsync(connection, sessionId);

        var snapshot = await LoadEarliestSnapshotAsync(connection, sessionId, toStepIndex)
            ?? throw new DramaConfigurationException(
                JournalErrorCode,
                $"Session '{sessionId}' has no state snapshot at or before step {toStepIndex} ({JournalErrorCode}).");

        var snapshotState = DeserializeSnapshot(snapshot, sessionId);
        var snapshotHash = StateHasher.Compute(snapshotState);
        if (!string.Equals(snapshotHash, snapshot.StateHash, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' records state hash "
                + $"{snapshot.StateHash} but its state recomputes {snapshotHash} ({JournalErrorCode}).");
        }

        var payload = new List<JournalReplayStep>();
        foreach (var step in steps)
        {
            if (step.StepIndex <= snapshot.StepIndex || step.StepIndex > toStepIndex)
            {
                continue;
            }

            payload.Add(new JournalReplayStep(
                step.StepIndex,
                step.ClockEnd,
                step.StateHashBefore,
                step.StateHashAfter,
                step.DeltasJson,
                step.FactsJson,
                step.DrawsJson));
        }

        var replay = JournalReplay.Apply(snapshotState, snapshot.StepIndex, payload);

        if (replay.State.StepIndex != toStepIndex)
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"Session '{sessionId}' has no committed step at index {toStepIndex}; replay ends at step "
                + $"{replay.State.StepIndex} because the step's journal row or delta is missing ({JournalErrorCode}).");
        }

        var chain = new List<ReplayHashLink>(replay.Entries.Count + 1)
        {
            new(snapshot.StepIndex, snapshotHash, true),
        };

        foreach (var entry in replay.Entries)
        {
            chain.Add(new ReplayHashLink(entry.StepIndex, entry.RecomputedStateHash, false));
        }

        return new DbReplay(replay.State, replay.StateHash, chain);
    }

    private static async Task<IReadOnlyList<DbStep>> LoadCommittedStepsAsync(SqliteConnection connection, string sessionId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT StepIndex, ClockEnd, StateHashBefore, StateHashAfter, DeltasJson, FactsJson, DrawsJson
            FROM DramaSteps
            WHERE SessionId = $sessionId AND Status = 'Committed'
            ORDER BY StepIndex ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var steps = new List<DbStep>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            steps.Add(new DbStep(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetInt32(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetString(6)));
        }

        return steps;
    }

    private static async Task<DbSnapshot?> LoadEarliestSnapshotAsync(
        SqliteConnection connection,
        string sessionId,
        int maxStepIndex)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT StepIndex, StateHash, StateJson
            FROM DramaStateSnapshots
            WHERE SessionId = $sessionId AND StepIndex <= $maxStepIndex
            ORDER BY StepIndex ASC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$maxStepIndex", maxStepIndex);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new DbSnapshot(reader.GetInt32(0), reader.GetString(1), reader.GetString(2))
            : null;
    }

    private static async Task<DbSession?> LoadSessionAsync(SqliteConnection connection, string sessionId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT HeadStepIndex, HeadStateHash
            FROM DramaSessions
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new DbSession(reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetString(1))
            : null;
    }

    private static DramaState DeserializeSnapshot(DbSnapshot snapshot, string sessionId)
    {
        DramaState? state;
        try
        {
            state = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' is unreadable "
                + $"({exception.Message}) ({JournalErrorCode}).");
        }

        if (state is null)
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' has no state ({JournalErrorCode}).");
        }

        if (!string.Equals(state.SessionId, sessionId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"The snapshot at step {snapshot.StepIndex} of session '{sessionId}' belongs to session "
                + $"'{state.SessionId}' ({JournalErrorCode}).");
        }

        return state;
    }

    private static IReadOnlyList<Fact> ParseFacts(string factsJson, int stepIndex)
    {
        List<Fact>? facts;
        try
        {
            facts = JsonSerializer.Deserialize<List<Fact>>(factsJson, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"Step {stepIndex} has an unreadable FactsJson ({exception.Message}) ({JournalErrorCode}).");
        }

        if (facts is null)
        {
            throw new DramaConfigurationException(
                JournalErrorCode,
                $"Step {stepIndex} has an empty FactsJson ({JournalErrorCode}).");
        }

        return facts;
    }

    private static string RequireOption(string[] args, string name)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], name, StringComparison.Ordinal))
            {
                continue;
            }

            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"Option '{name}' requires a value.");
            }

            return args[i + 1];
        }

        throw new ArgumentException($"Option '{name}' is required.");
    }

    private static string Describe(string? value) => value is null ? "-" : value;

    private static object SqlValue(string? value) => value is null ? DBNull.Value : value;

    private static string ReadPlanString(string json, string property)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString();
            if (text is not null)
            {
                return text;
            }
        }

        return "-";
    }

    private sealed record DbStep(
        int StepIndex,
        int? ClockEnd,
        string? StateHashBefore,
        string? StateHashAfter,
        string? DeltasJson,
        string? FactsJson,
        string? DrawsJson);

    private sealed record DbFact(
        string FactId,
        int StepIndex,
        string FactTypeId,
        string ArgsJson,
        string Provenance,
        string Channel,
        bool Truth,
        int ClockMinute,
        bool IsMilestone,
        string? PlannedCheckId,
        string? EvidenceSpan);

    private sealed record DbBelief(
        string HolderId,
        string PropositionKey,
        bool BelievedValue,
        decimal Confidence,
        int Level,
        string Pretence,
        int StepIndex,
        string? AboutAgentId,
        string? SourceFactId);

    private sealed record DbSnapshot(int StepIndex, string StateHash, string StateJson);

    private sealed record DbSession(int HeadStepIndex, string? HeadStateHash);

    private sealed record ReplayHashLink(int StepIndex, string StateHash, bool FromSnapshot);

    private sealed record DbReplay(DramaState State, string StateHash, IReadOnlyList<ReplayHashLink> HashChain);
}
