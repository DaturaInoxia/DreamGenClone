using System.Text.Json.Nodes;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// B-170 T-S2-40 / ARCHITECTURE-V2 section 15: replay over a journal the orchestrator wrote. The head hash must be exactly
/// the hash the orchestrator recorded, and a tampered or missing delta must be <c>DRAMA-JRN-001</c> naming the step and
/// both hashes.
/// </summary>
public sealed class DramaReplayerTests
{
    [Fact]
    public async Task ReplayTo_ReproducesTheOrchestratorHeadHashExactly()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);

        // The harness starts after the played prologue: the fixture snapshot is at step 1 and the first played moment
        // step is 2.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);

        Assert.Equal(step.StateHashAfter, replay.StateHash);
        Assert.Equal(session!.HeadStateHash, replay.StateHash);
        Assert.Equal(StateHasher.Compute(replay.State), replay.StateHash);
        Assert.Equal(2, replay.State.StepIndex);
        Assert.Equal(1, replay.Snapshot.StepIndex);
        Assert.Equal(2, replay.HashChain.Count);
        Assert.Equal(1, replay.HashChain[0].StepIndex);
        Assert.True(replay.HashChain[0].FromSnapshot);
        Assert.Equal(2, replay.HashChain[1].StepIndex);
        Assert.Equal(replay.StateHash, replay.HashChain[1].StateHash);
    }

    [Fact]
    public async Task ReplayTo_TwoCommittedSteps_ReproducesEveryHeadHash()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk(), DramaStepHarness.AltSmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var second = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        var replayFirst = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);
        var replaySecond = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 3);

        Assert.Equal(first.StateHashAfter, replayFirst.StateHash);
        Assert.Equal(second.StateHashAfter, replaySecond.StateHash);
        Assert.Equal(3, replaySecond.HashChain.Count);
        Assert.Equal(3, replaySecond.State.StepIndex);

        // A tampered step 2 is caught by its own recorded after-hash before step 3's before-hash can agree.
        await TamperCooldownAsync(harness.Db, 2);
        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 3));
        Assert.Equal("DRAMA-JRN-001", exception.Code);
        Assert.Contains("Step 2", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The earliest snapshot is the harness's head (step 1, the played prologue), and replaying to it returns exactly that
    /// state with a one-entry chain. It used to replay to step 0; the fixture now starts after the prologue, whose only
    /// effect is the clock, so step 1 is the genesis-equivalent snapshot.
    /// </summary>
    [Fact]
    public async Task ReplayTo_EarliestSnapshot_ReturnsTheFixtureHeadState()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 1);

        Assert.Equal(StateHasher.Compute(harness.Head), replay.StateHash);
        Assert.Equal(1, replay.State.StepIndex);
        Assert.Single(replay.HashChain);
    }

    [Fact]
    public async Task ReplayTo_TamperedDelta_IsDramaJournal001NamingTheStepAndBothHashes()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.NotNull(step.StateHashAfter);

        await TamperCooldownAsync(harness.Db, 2);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2));

        Assert.Equal("DRAMA-JRN-001", exception.Code);
        Assert.Contains("Step 2", exception.Message, StringComparison.Ordinal);
        Assert.Contains(step.StateHashAfter!, exception.Message, StringComparison.Ordinal);
        Assert.Contains("recomputes", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReplayTo_MissingDelta_IsDramaJournal001()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        await ExecuteAsync(
            harness.Db,
            "UPDATE DramaSteps SET DeltasJson = NULL WHERE SessionId = $sessionId AND StepIndex = 2;");

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2));

        Assert.Equal("DRAMA-JRN-001", exception.Code);
        Assert.Contains("DeltasJson", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Changes one journaled cooldown end by a minute. The delta still parses and still applies, so the failure is exactly
    /// the state-hash mismatch replay is meant to detect, not a parse error.
    /// </summary>
    private static async Task TamperCooldownAsync(DramaTestDb db, int stepIndex)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();

        string? deltasJson;
        await using (var read = connection.CreateCommand())
        {
            read.CommandText = """
                SELECT DeltasJson FROM DramaSteps
                WHERE SessionId = $sessionId AND StepIndex = $stepIndex AND Status = 'Committed';
                """;
            read.Parameters.AddWithValue("$sessionId", DramaStepHarness.SessionId);
            read.Parameters.AddWithValue("$stepIndex", stepIndex);
            deltasJson = await read.ExecuteScalarAsync() as string;
        }

        Assert.False(string.IsNullOrWhiteSpace(deltasJson));

        var node = JsonNode.Parse(deltasJson!) ?? throw new InvalidOperationException("The journaled delta did not parse.");
        var cooldowns = node["cooldowns"]?.AsArray() ?? throw new InvalidOperationException("The delta has no cooldowns.");
        Assert.NotEmpty(cooldowns);

        var cooldown = cooldowns[0]!.AsObject();
        if (cooldown["untilMinute"] is { } untilMinute)
        {
            cooldown["untilMinute"] = untilMinute.GetValue<int>() + 1;
        }
        else
        {
            cooldown["untilMinute"] = 9999;
        }

        await using var write = connection.CreateCommand();
        write.CommandText = """
            UPDATE DramaSteps SET DeltasJson = $deltasJson
            WHERE SessionId = $sessionId AND StepIndex = $stepIndex;
            """;
        write.Parameters.AddWithValue("$deltasJson", node.ToJsonString());
        write.Parameters.AddWithValue("$sessionId", DramaStepHarness.SessionId);
        write.Parameters.AddWithValue("$stepIndex", stepIndex);
        await write.ExecuteNonQueryAsync();
    }

    private static async Task ExecuteAsync(DramaTestDb db, string sql)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$sessionId", DramaStepHarness.SessionId);
        await command.ExecuteNonQueryAsync();
    }
}
