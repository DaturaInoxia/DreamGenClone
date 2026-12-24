using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;

/// <summary>
/// B-170 DATA-MODEL sections 2.5-2.8: raw-SQLite persistence for the Drama journal — steps, LLM calls,
/// state snapshots, and the fact/belief projections. The journal is append-only; failed attempts are kept.
/// </summary>
public sealed class DramaJournalStore : IDramaJournalStore
{
    private const string StepColumns = """
        StepId, SessionId, StepIndex, Attempt, Status, Kind, ParentStepId, InputJson, PlanJson,
        IntentionsJson, EligibilityJson, DrawsJson, RendersJson, VerificationJson, FactsJson,
        DeltasJson, ClockStart, ClockEnd, StateHashBefore, StateHashAfter, FailureJson, TurnId, CreatedUtc
        """;

    private readonly string _connectionString;

    public DramaJournalStore(IOptions<PersistenceOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public async Task AppendStepAsync(DramaStepRecord step, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (calls is null) { calls = []; }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await InsertStepAsync(connection, transaction, step, cancellationToken);
        foreach (var call in calls)
        {
            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AppendCommittedStepAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(facts);

        if (!string.Equals(step.SessionId, state.SessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Step session '{step.SessionId}' does not match the state session '{state.SessionId}'.",
                nameof(state));
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await InsertStepAsync(connection, transaction, step, cancellationToken);
        foreach (var call in calls)
        {
            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await InsertSnapshotCoreAsync(connection, transaction, state, cancellationToken);
        foreach (var fact in facts)
        {
            await InsertFactCoreAsync(connection, transaction, step.SessionId, fact, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AppendCommittedStepAndUpdateSessionAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        DramaSessionRecord updatedSession,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(updatedSession);

        if (!string.Equals(step.SessionId, state.SessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Step session '{step.SessionId}' does not match the state session '{state.SessionId}'.",
                nameof(state));
        }

        if (!string.Equals(step.SessionId, updatedSession.SessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Step session '{step.SessionId}' does not match the updated session '{updatedSession.SessionId}'.",
                nameof(updatedSession));
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await InsertStepAsync(connection, transaction, step, cancellationToken);
        foreach (var call in calls)
        {
            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await InsertSnapshotCoreAsync(connection, transaction, state, cancellationToken);
        foreach (var fact in facts)
        {
            await InsertFactCoreAsync(connection, transaction, step.SessionId, fact, cancellationToken);
        }

        await UpdateSessionCoreAsync(connection, transaction, updatedSession, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AppendLlmCallsAsync(string sessionId, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (calls is null)
        {
            throw new ArgumentNullException(nameof(calls));
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var call in calls)
        {
            if (!string.Equals(call.SessionId, sessionId, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    $"LLM call '{call.CallId}' belongs to session '{call.SessionId}', not '{sessionId}'.",
                    nameof(calls));
            }

            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AppendGenesisAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(state);
        if (calls is null)
        {
            throw new ArgumentNullException(nameof(calls));
        }

        if (facts is null)
        {
            throw new ArgumentNullException(nameof(facts));
        }

        if (!string.Equals(step.SessionId, state.SessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Genesis step session '{step.SessionId}' does not match the state session '{state.SessionId}'.",
                nameof(state));
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await InsertStepAsync(connection, transaction, step, cancellationToken);
        foreach (var call in calls)
        {
            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await InsertSnapshotCoreAsync(connection, transaction, state, cancellationToken);
        foreach (var fact in facts)
        {
            await InsertFactCoreAsync(connection, transaction, step.SessionId, fact, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DramaStepRecord>> LoadCommittedStepsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {StepColumns}
            FROM DramaSteps
            WHERE SessionId = $sessionId AND Status = 'Committed'
            ORDER BY StepIndex ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var results = new List<DramaStepRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadStep(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<DramaStepRecord>> LoadStepsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {StepColumns}
            FROM DramaSteps
            WHERE SessionId = $sessionId
            ORDER BY StepIndex ASC, Attempt ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var results = new List<DramaStepRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(ReadStep(reader));
        }

        return results;
    }

    public async Task<DramaStepRecord?> LoadStepAsync(string sessionId, string stepId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (string.IsNullOrWhiteSpace(stepId))
            throw new ArgumentException("StepId is required.", nameof(stepId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {StepColumns}
            FROM DramaSteps
            WHERE SessionId = $sessionId AND StepId = $stepId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$stepId", stepId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadStep(reader) : null;
    }

    public async Task SetStepTurnIdAsync(
        string sessionId,
        string stepId,
        string turnId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (string.IsNullOrWhiteSpace(stepId))
            throw new ArgumentException("StepId is required.", nameof(stepId));
        if (string.IsNullOrWhiteSpace(turnId))
            throw new ArgumentException("TurnId is required.", nameof(turnId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE DramaSteps
            SET TurnId = $turnId
            WHERE SessionId = $sessionId AND StepId = $stepId AND Status = 'Committed';
            """;
        command.Parameters.AddWithValue("$turnId", turnId);
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$stepId", stepId);

        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affected != 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-PRJ-001",
                $"Step '{stepId}' of session '{sessionId}' is not a committed journal step; its turn cannot be recorded.");
        }
    }

    public async Task<IReadOnlyList<DramaLlmCallRecord>> LoadLlmCallsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        // Journal order is insertion order (rowid). Do NOT ask SQLite for `ORDER BY rowid` here: the plan uses
        // IX_DramaLlmCalls_Session_Step and then a TEMP B-TREE, and these rows carry the full prompts and responses
        // (~2.3MB by the twelfth beat). Once that sorter spills, it opens a temp file, and a process whose SQLite temp
        // directory is unwritable (container/read-only tmp, full disk, confined runner) fails with
        // `SQLite Error 14: unable to open database file` - the measured DRAMA-PRJ-001 at beat 12/13. The rowid is read
        // as a column instead and the (small, session-scoped) result is ordered in memory: no SQL sort, no temp file.
        command.CommandText = """
            SELECT rowid, CallId, SessionId, StepId, Role, Purpose, Attempt, ModelIdentifier, ProviderName,
                   RequestJson, ResponseText, ParsedJson, DurationMs, CreatedUtc, CompactedUtc
            FROM DramaLlmCalls
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var results = new List<(long RowId, DramaLlmCallRecord Call)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add((reader.GetInt64(0), new DramaLlmCallRecord(
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetInt32(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.GetString(10),
                reader.IsDBNull(11) ? null : reader.GetString(11),
                reader.GetInt32(12),
                DateTime.Parse(reader.GetString(13), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                reader.IsDBNull(14)
                    ? null
                    : DateTime.Parse(reader.GetString(14), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind))));
        }

        results.Sort(static (left, right) => left.RowId.CompareTo(right.RowId));
        var calls = new List<DramaLlmCallRecord>(results.Count);
        foreach (var (_, call) in results)
        {
            calls.Add(call);
        }

        return calls;
    }

    public async Task WriteSnapshotAsync(DramaState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        var stateJson = JsonSerializer.Serialize(state, DramaJson.Options);
        var stateHash = StateHasher.Compute(state);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DramaStateSnapshots (SessionId, StepIndex, StateHash, StateJson, CreatedUtc)
            VALUES ($sessionId, $stepIndex, $stateHash, $stateJson, $createdUtc)
            ON CONFLICT(SessionId, StepIndex) DO UPDATE SET
                StateHash = $stateHash,
                StateJson = $stateJson,
                CreatedUtc = $createdUtc;
            """;
        command.Parameters.AddWithValue("$sessionId", state.SessionId);
        command.Parameters.AddWithValue("$stepIndex", state.StepIndex);
        command.Parameters.AddWithValue("$stateHash", stateHash);
        command.Parameters.AddWithValue("$stateJson", stateJson);
        command.Parameters.AddWithValue("$createdUtc", DateTime.UtcNow.ToString("o"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<DramaSnapshotRecord?> LoadLatestSnapshotAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, StepIndex, StateHash, StateJson, CreatedUtc
            FROM DramaStateSnapshots
            WHERE SessionId = $sessionId
            ORDER BY StepIndex DESC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSnapshot(reader) : null;
    }

    public async Task<DramaHeadState?> LoadHeadAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadLatestSnapshotAsync(sessionId, cancellationToken);
        if (snapshot is null)
            return null;

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {StepColumns}
            FROM DramaSteps
            WHERE SessionId = $sessionId AND Status = 'Committed' AND StepIndex > $snapshotStepIndex
            ORDER BY StepIndex ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$snapshotStepIndex", snapshot.StepIndex);

        var deltas = new List<DramaStepRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            deltas.Add(ReadStep(reader));
        }

        return new DramaHeadState(snapshot, deltas);
    }

    public async Task WriteFactsAsync(string sessionId, IReadOnlyList<Fact> facts, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (facts is null) { facts = []; }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var fact in facts)
        {
            var argsJson = JsonSerializer.Serialize(fact.Args, DramaJson.Options);
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO DramaFacts (
                    FactId, SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel,
                    Truth, ClockMinute, IsMilestone, PlannedCheckId, EvidenceSpan)
                VALUES (
                    $factId, $sessionId, $stepIndex, $factTypeId, $argsJson, $provenance, $channel,
                    $truth, $clockMinute, $isMilestone, $plannedCheckId, $evidenceSpan);
                """;
            command.Parameters.AddWithValue("$factId", fact.FactId);
            command.Parameters.AddWithValue("$sessionId", sessionId);
            command.Parameters.AddWithValue("$stepIndex", fact.StepIndex);
            command.Parameters.AddWithValue("$factTypeId", fact.FactTypeId);
            command.Parameters.AddWithValue("$argsJson", argsJson);
            command.Parameters.AddWithValue("$provenance", fact.Provenance);
            command.Parameters.AddWithValue("$channel", fact.Channel);
            command.Parameters.AddWithValue("$truth", Convert.ToInt32(fact.Truth));
            command.Parameters.AddWithValue("$clockMinute", fact.ClockMinute);
            command.Parameters.AddWithValue("$isMilestone", Convert.ToInt32(fact.IsMilestone));
            command.Parameters.AddWithValue("$plannedCheckId", SqlBinding.Value(fact.PlannedCheckId));
            command.Parameters.AddWithValue("$evidenceSpan", SqlBinding.Value(fact.EvidenceSpan));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DramaFactRecord>> LoadFactsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        // Same rule as LoadLlmCallsAsync: keep the journal order (step, then insertion) in memory rather than asking
        // SQLite for an ORDER BY that can build a TEMP B-TREE and spill to a temp file (SQLite Error 14 on a confined
        // process). A fact row also carries its evidence span, so the sorter is not free.
        command.CommandText = """
            SELECT rowid, FactId, SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel,
                   Truth, ClockMinute, IsMilestone, PlannedCheckId, EvidenceSpan
            FROM DramaFacts
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var rows = new List<(int StepIndex, long RowId, DramaFactRecord Fact)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add((
                reader.GetInt32(3),
                reader.GetInt64(0),
                new DramaFactRecord(
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetInt32(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.GetInt32(8) != 0,
                    reader.GetInt32(9),
                    reader.GetInt32(10) != 0,
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    reader.IsDBNull(12) ? null : reader.GetString(12))));
        }

        rows.Sort(static (left, right) =>
        {
            var byStep = left.StepIndex.CompareTo(right.StepIndex);
            return byStep != 0 ? byStep : left.RowId.CompareTo(right.RowId);
        });

        var results = new List<DramaFactRecord>(rows.Count);
        foreach (var (_, _, fact) in rows)
        {
            results.Add(fact);
        }

        return results;
    }

    public async Task WriteBeliefsAsync(string sessionId, int stepIndex, IReadOnlyList<Belief> beliefs, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (beliefs is null) { beliefs = []; }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var belief in beliefs)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO DramaBeliefs (
                    SessionId, HolderId, PropositionKey, BelievedValue, Confidence, Level,
                    AboutAgentId, Pretence, SourceFactId, StepIndex)
                VALUES (
                    $sessionId, $holderId, $propositionKey, $believedValue, $confidence, $level,
                    $aboutAgentId, $pretence, $sourceFactId, $stepIndex)
                ON CONFLICT(SessionId, HolderId, PropositionKey) DO UPDATE SET
                    BelievedValue = $believedValue,
                    Confidence = $confidence,
                    Level = $level,
                    AboutAgentId = $aboutAgentId,
                    Pretence = $pretence,
                    SourceFactId = $sourceFactId,
                    StepIndex = $stepIndex;
                """;
            command.Parameters.AddWithValue("$sessionId", sessionId);
            command.Parameters.AddWithValue("$holderId", belief.HolderId);
            command.Parameters.AddWithValue("$propositionKey", belief.PropositionKey);
            command.Parameters.AddWithValue("$believedValue", Convert.ToInt32(belief.BelievedValue));
            command.Parameters.AddWithValue("$confidence", belief.Confidence.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$level", belief.Level);
            command.Parameters.AddWithValue("$aboutAgentId", SqlBinding.Value(belief.AboutAgentId));
            command.Parameters.AddWithValue("$pretence", belief.Pretence);
            command.Parameters.AddWithValue("$sourceFactId", SqlBinding.Value(belief.SourceFactId));
            command.Parameters.AddWithValue("$stepIndex", stepIndex);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DramaBeliefRecord>> LoadBeliefsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, HolderId, PropositionKey, BelievedValue, Confidence, Level,
                   AboutAgentId, Pretence, SourceFactId, StepIndex
            FROM DramaBeliefs
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        var results = new List<DramaBeliefRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new DramaBeliefRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3) != 0,
                decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.GetInt32(9)));
        }

        return results;
    }

    public async Task<DramaSnapshotRecord?> LoadEarliestSnapshotAsync(
        string sessionId,
        int maxStepIndex,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (maxStepIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(maxStepIndex), maxStepIndex, "A step index is never negative.");

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, StepIndex, StateHash, StateJson, CreatedUtc
            FROM DramaStateSnapshots
            WHERE SessionId = $sessionId AND StepIndex <= $maxStepIndex
            ORDER BY StepIndex ASC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$maxStepIndex", maxStepIndex);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadSnapshot(reader) : null;
    }

    public async Task<IReadOnlyList<DramaSnapshotRecord>> LoadRecentSnapshotsAsync(
        string sessionId,
        int maxStepIndex,
        int count,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));
        if (maxStepIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(maxStepIndex), maxStepIndex, "A step index is never negative.");
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), count, "A snapshot count is never negative.");

        if (count == 0)
        {
            return [];
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT SessionId, StepIndex, StateHash, StateJson, CreatedUtc
            FROM DramaStateSnapshots
            WHERE SessionId = $sessionId AND StepIndex <= $maxStepIndex
            ORDER BY StepIndex DESC
            LIMIT $count;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$maxStepIndex", maxStepIndex);
        command.Parameters.AddWithValue("$count", count);

        var snapshots = new List<DramaSnapshotRecord>(count);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            snapshots.Add(ReadSnapshot(reader));
        }

        // The query walks backwards so LIMIT keeps the NEWEST rows; the caller reads history oldest first.
        snapshots.Reverse();
        return snapshots;
    }

    public async Task TruncateAsync(string sessionId, int stepIndex, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SessionId is required.", nameof(sessionId));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await TruncateCoreAsync(connection, transaction, sessionId, stepIndex, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AppendReplacementStepAsync(
        DramaStepRecord step,
        IReadOnlyList<DramaLlmCallRecord> calls,
        DramaState state,
        IReadOnlyList<Fact> facts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(facts);

        if (!string.Equals(step.SessionId, state.SessionId, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"Replacement step session '{step.SessionId}' does not match the state session '{state.SessionId}'.",
                nameof(state));
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await TruncateCoreAsync(connection, transaction, step.SessionId, step.StepIndex, cancellationToken);
        await InsertStepAsync(connection, transaction, step, cancellationToken);
        foreach (var call in calls)
        {
            await InsertCallAsync(connection, transaction, call, cancellationToken);
        }

        await InsertSnapshotCoreAsync(connection, transaction, state, cancellationToken);
        foreach (var fact in facts)
        {
            await InsertFactCoreAsync(connection, transaction, step.SessionId, fact, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// T-S2-40: the shared truncation step. It supersedes the committed rows at or after <paramref name="stepIndex"/>
    /// (rows are kept, never deleted) and drops what is derived from them: their after-state snapshots and their
    /// projected facts. Replay rebuilds state from the journal, so a dropped snapshot loses nothing.
    /// </summary>
    private static async Task TruncateCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken)
    {
        await using (var steps = connection.CreateCommand())
        {
            steps.Transaction = transaction;
            steps.CommandText = """
                UPDATE DramaSteps
                SET Status = 'Truncated'
                WHERE SessionId = $sessionId AND Status = 'Committed' AND StepIndex >= $stepIndex;
                """;
            steps.Parameters.AddWithValue("$sessionId", sessionId);
            steps.Parameters.AddWithValue("$stepIndex", stepIndex);
            await steps.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var snapshots = connection.CreateCommand())
        {
            snapshots.Transaction = transaction;
            snapshots.CommandText = """
                DELETE FROM DramaStateSnapshots
                WHERE SessionId = $sessionId AND StepIndex >= $stepIndex;
                """;
            snapshots.Parameters.AddWithValue("$sessionId", sessionId);
            snapshots.Parameters.AddWithValue("$stepIndex", stepIndex);
            await snapshots.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var facts = connection.CreateCommand();
        facts.Transaction = transaction;
        facts.CommandText = """
            DELETE FROM DramaFacts
            WHERE SessionId = $sessionId AND StepIndex >= $stepIndex;
            """;
        facts.Parameters.AddWithValue("$sessionId", sessionId);
        facts.Parameters.AddWithValue("$stepIndex", stepIndex);
        await facts.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task InsertSnapshotCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaState state,
        CancellationToken cancellationToken)
    {
        var stateJson = JsonSerializer.Serialize(state, DramaJson.Options);
        var stateHash = StateHasher.Compute(state);

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaStateSnapshots (SessionId, StepIndex, StateHash, StateJson, CreatedUtc)
            VALUES ($sessionId, $stepIndex, $stateHash, $stateJson, $createdUtc)
            ON CONFLICT(SessionId, StepIndex) DO UPDATE SET
                StateHash = $stateHash,
                StateJson = $stateJson,
                CreatedUtc = $createdUtc;
            """;
        command.Parameters.AddWithValue("$sessionId", state.SessionId);
        command.Parameters.AddWithValue("$stepIndex", state.StepIndex);
        command.Parameters.AddWithValue("$stateHash", stateHash);
        command.Parameters.AddWithValue("$stateJson", stateJson);
        command.Parameters.AddWithValue("$createdUtc", DateTime.UtcNow.ToString("o"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertFactCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sessionId,
        Fact fact,
        CancellationToken cancellationToken)
    {
        var argsJson = JsonSerializer.Serialize(fact.Args, DramaJson.Options);

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaFacts (
                FactId, SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel,
                Truth, ClockMinute, IsMilestone, PlannedCheckId, EvidenceSpan)
            VALUES (
                $factId, $sessionId, $stepIndex, $factTypeId, $argsJson, $provenance, $channel,
                $truth, $clockMinute, $isMilestone, $plannedCheckId, $evidenceSpan);
            """;
        command.Parameters.AddWithValue("$factId", fact.FactId);
        command.Parameters.AddWithValue("$sessionId", sessionId);
        command.Parameters.AddWithValue("$stepIndex", fact.StepIndex);
        command.Parameters.AddWithValue("$factTypeId", fact.FactTypeId);
        command.Parameters.AddWithValue("$argsJson", argsJson);
        command.Parameters.AddWithValue("$provenance", fact.Provenance);
        command.Parameters.AddWithValue("$channel", fact.Channel);
        command.Parameters.AddWithValue("$truth", Convert.ToInt32(fact.Truth));
        command.Parameters.AddWithValue("$clockMinute", fact.ClockMinute);
        command.Parameters.AddWithValue("$isMilestone", Convert.ToInt32(fact.IsMilestone));
        command.Parameters.AddWithValue("$plannedCheckId", SqlBinding.Value(fact.PlannedCheckId));
        command.Parameters.AddWithValue("$evidenceSpan", SqlBinding.Value(fact.EvidenceSpan));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task UpdateSessionCoreAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaSessionRecord session,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE DramaSessions
            SET Status = $status,
                PinnedCatalogJson = $pinnedCatalogJson,
                SettingsJson = $settingsJson,
                HeadStepIndex = $headStepIndex,
                HeadStateHash = $headStateHash,
                ProjectionStepIndex = $projectionStepIndex,
                UpdatedUtc = $updatedUtc
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", session.SessionId);
        command.Parameters.AddWithValue("$status", session.Status.ToString());
        command.Parameters.AddWithValue("$pinnedCatalogJson", session.PinnedCatalogJson);
        command.Parameters.AddWithValue("$settingsJson", session.SettingsJson);
        command.Parameters.AddWithValue("$headStepIndex", session.HeadStepIndex);
        command.Parameters.AddWithValue("$headStateHash", SqlBinding.Value(session.HeadStateHash));
        command.Parameters.AddWithValue("$projectionStepIndex", session.ProjectionStepIndex);
        command.Parameters.AddWithValue("$updatedUtc", session.UpdatedUtc.ToString("o"));

        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affected != 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Session '{session.SessionId}' does not exist in DramaSessions; atomic step commit and session header update was rolled back.");
        }
    }

    private static async Task InsertStepAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaStepRecord step,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaSteps (
                StepId, SessionId, StepIndex, Attempt, Status, Kind, ParentStepId, InputJson, PlanJson,
                IntentionsJson, EligibilityJson, DrawsJson, RendersJson, VerificationJson, FactsJson,
                DeltasJson, ClockStart, ClockEnd, StateHashBefore, StateHashAfter, FailureJson, TurnId, CreatedUtc)
            VALUES (
                $stepId, $sessionId, $stepIndex, $attempt, $status, $kind, $parentStepId, $inputJson, $planJson,
                $intentionsJson, $eligibilityJson, $drawsJson, $rendersJson, $verificationJson, $factsJson,
                $deltasJson, $clockStart, $clockEnd, $stateHashBefore, $stateHashAfter, $failureJson, $turnId, $createdUtc);
            """;
        command.Parameters.AddWithValue("$stepId", step.StepId);
        command.Parameters.AddWithValue("$sessionId", step.SessionId);
        command.Parameters.AddWithValue("$stepIndex", step.StepIndex);
        command.Parameters.AddWithValue("$attempt", step.Attempt);
        command.Parameters.AddWithValue("$status", step.Status.ToString());
        command.Parameters.AddWithValue("$kind", step.Kind.ToString());
        command.Parameters.AddWithValue("$parentStepId", SqlBinding.Value(step.ParentStepId));
        command.Parameters.AddWithValue("$inputJson", step.InputJson);
        command.Parameters.AddWithValue("$planJson", SqlBinding.Value(step.PlanJson));
        command.Parameters.AddWithValue("$intentionsJson", SqlBinding.Value(step.IntentionsJson));
        command.Parameters.AddWithValue("$eligibilityJson", SqlBinding.Value(step.EligibilityJson));
        command.Parameters.AddWithValue("$drawsJson", step.DrawsJson);
        command.Parameters.AddWithValue("$rendersJson", SqlBinding.Value(step.RendersJson));
        command.Parameters.AddWithValue("$verificationJson", SqlBinding.Value(step.VerificationJson));
        command.Parameters.AddWithValue("$factsJson", SqlBinding.Value(step.FactsJson));
        command.Parameters.AddWithValue("$deltasJson", SqlBinding.Value(step.DeltasJson));
        command.Parameters.AddWithValue("$clockStart", SqlBinding.Value(step.ClockStart));
        command.Parameters.AddWithValue("$clockEnd", SqlBinding.Value(step.ClockEnd));
        command.Parameters.AddWithValue("$stateHashBefore", SqlBinding.Value(step.StateHashBefore));
        command.Parameters.AddWithValue("$stateHashAfter", SqlBinding.Value(step.StateHashAfter));
        command.Parameters.AddWithValue("$failureJson", SqlBinding.Value(step.FailureJson));
        command.Parameters.AddWithValue("$turnId", SqlBinding.Value(step.TurnId));
        command.Parameters.AddWithValue("$createdUtc", step.CreatedUtc.ToString("o"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertCallAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DramaLlmCallRecord call,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DramaLlmCalls (
                CallId, SessionId, StepId, Role, Purpose, Attempt, ModelIdentifier, ProviderName,
                RequestJson, ResponseText, ParsedJson, DurationMs, CreatedUtc, CompactedUtc)
            VALUES (
                $callId, $sessionId, $stepId, $role, $purpose, $attempt, $modelIdentifier, $providerName,
                $requestJson, $responseText, $parsedJson, $durationMs, $createdUtc, $compactedUtc);
            """;
        command.Parameters.AddWithValue("$callId", call.CallId);
        command.Parameters.AddWithValue("$sessionId", call.SessionId);
        command.Parameters.AddWithValue("$stepId", call.StepId);
        command.Parameters.AddWithValue("$role", call.Role);
        command.Parameters.AddWithValue("$purpose", call.Purpose);
        command.Parameters.AddWithValue("$attempt", call.Attempt);
        command.Parameters.AddWithValue("$modelIdentifier", call.ModelIdentifier);
        command.Parameters.AddWithValue("$providerName", call.ProviderName);
        command.Parameters.AddWithValue("$requestJson", SqlBinding.Value(call.RequestJson));
        command.Parameters.AddWithValue("$responseText", call.ResponseText);
        command.Parameters.AddWithValue("$parsedJson", SqlBinding.Value(call.ParsedJson));
        command.Parameters.AddWithValue("$durationMs", call.DurationMs);
        command.Parameters.AddWithValue("$createdUtc", call.CreatedUtc.ToString("o"));
        command.Parameters.AddWithValue("$compactedUtc", SqlBinding.Value(call.CompactedUtc?.ToString("o")));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DramaStepRecord ReadStep(SqliteDataReader reader) => new(
        reader.GetString(0),
        reader.GetString(1),
        reader.GetInt32(2),
        reader.GetInt32(3),
        Enum.Parse<DramaStepStatus>(reader.GetString(4)),
        Enum.Parse<DramaStepKind>(reader.GetString(5)),
        reader.IsDBNull(6) ? null : reader.GetString(6),
        reader.GetString(7),
        reader.IsDBNull(8) ? null : reader.GetString(8),
        reader.IsDBNull(9) ? null : reader.GetString(9),
        reader.IsDBNull(10) ? null : reader.GetString(10),
        reader.GetString(11),
        reader.IsDBNull(12) ? null : reader.GetString(12),
        reader.IsDBNull(13) ? null : reader.GetString(13),
        reader.IsDBNull(14) ? null : reader.GetString(14),
        reader.IsDBNull(15) ? null : reader.GetString(15),
        reader.IsDBNull(16) ? null : reader.GetInt32(16),
        reader.IsDBNull(17) ? null : reader.GetInt32(17),
        reader.IsDBNull(18) ? null : reader.GetString(18),
        reader.IsDBNull(19) ? null : reader.GetString(19),
        reader.IsDBNull(20) ? null : reader.GetString(20),
        reader.IsDBNull(21) ? null : reader.GetString(21),
        DateTime.Parse(reader.GetString(22), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

    private static DramaSnapshotRecord ReadSnapshot(SqliteDataReader reader) => new(
        reader.GetString(0),
        reader.GetInt32(1),
        reader.GetString(2),
        reader.GetString(3),
        DateTime.Parse(reader.GetString(4), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
}
