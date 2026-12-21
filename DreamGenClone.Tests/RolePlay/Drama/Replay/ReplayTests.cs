using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.RolePlay.Drama.Replay;

/// <summary>
/// B-170 T-S2-61 / ARCHITECTURE-V2 section 15: replay over journals the engine actually wrote (via
/// <see cref="DramaStepHarness"/>).
/// <para>
/// The journal is the source of truth: a multi-step journal must rebuild the exact head state hash, a tampered delta must
/// be <c>DRAMA-JRN-001</c> naming the step and both hashes, and a "retry prose" journal (two rows at step 1, the older one
/// truncated) must replay to the same unit of state as the retried committed attempt â€” the withdrawn prose never leaks
/// into the rebuilt state.
/// </para>
/// </summary>
public sealed class ReplayTests
{
    private const string RetryRender = "<public>He answers with a slow smile and lets the silence work for him.</public>";
    private const string RetryClose = "The moment turns, and the room seems to lean in with it.";

    [Fact]
    public async Task ThreeStepJournal_ReplaysToTheRecordedHeadHash()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk(), DramaStepHarness.AltSmallTalk(), ThirdSmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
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
        var third = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.Equal(DramaStepStatus.Committed, second.Status);
        Assert.Equal(DramaStepStatus.Committed, third.Status);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(4, session!.HeadStepIndex);

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 4);

        // The head hash is reproduced, both as the session recorded it and as the third step computed it.
        Assert.Equal(session.HeadStateHash, replay.StateHash);
        Assert.Equal(third.StateHashAfter, replay.StateHash);
        Assert.Equal(replay.StateHash, StateHasher.Compute(replay.State));
        Assert.Equal(4, replay.State.StepIndex);

        // Replay starts at the fixture's head snapshot (step 1, the played prologue) and recreates every step's
        // after-hash in order.
        Assert.Equal(4, replay.HashChain.Count);
        Assert.True(replay.HashChain[0].FromSnapshot);
        Assert.Equal(1, replay.HashChain[0].StepIndex);
        Assert.Equal(first.StateHashAfter, replay.HashChain[1].StateHash);
        Assert.Equal(second.StateHashAfter, replay.HashChain[2].StateHash);
        Assert.Equal(third.StateHashAfter, replay.HashChain[3].StateHash);
        for (var index = 1; index < replay.HashChain.Count; index++)
        {
            Assert.Equal(replay.HashChain[index - 1].StateHash, replay.HashChain[index].StateHashBefore);
        }

        // Every intermediate index replays too, not only the head.
        Assert.Equal(first.StateHashAfter, (await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2)).StateHash);
        Assert.Equal(second.StateHashAfter, (await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 3)).StateHash);
    }

    [Fact]
    public async Task TamperedDelta_IsDramaJournal001NamingTheStepAndTheRecordedHash()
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
        Assert.Equal(DramaStepStatus.Committed, second.Status);
        Assert.NotNull(first.StateHashAfter);

        // The delta still parses and still applies, so the failure is exactly the hash mismatch replay detects.
        await TamperFirstCooldownAsync(harness.Db, stepIndex: 2);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 3));

        Assert.Equal("DRAMA-JRN-001", exception.Code);
        Assert.Contains("Step 2", exception.Message, StringComparison.Ordinal);
        Assert.Contains(first.StateHashAfter!, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RetryProseJournal_ReplaysToTheSameHash()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText,
            RetryRender,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            RetryClose);

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        var retried = await harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, 2);

        Assert.Equal(DramaStepStatus.Committed, retried.Status);
        Assert.Equal(first.StateHashAfter, retried.StateHashAfter);

        // The journal keeps both attempts; only the committed one is replayed.
        var rows = await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId);
        Assert.Equal(2, rows.Count);
        Assert.Equal(DramaStepStatus.Truncated, Assert.Single(rows, row => row.Attempt == 1).Status);
        Assert.Equal(DramaStepStatus.Committed, Assert.Single(rows, row => row.Attempt == 2).Status);

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, 2);

        Assert.Equal(retried.StateHashAfter, replay.StateHash);
        Assert.Equal(first.StateHashAfter, replay.StateHash);
        Assert.Equal(StateHasher.Compute(replay.State), replay.StateHash);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(replay.StateHash, session!.HeadStateHash);

        // One delta (the retried attempt) after the genesis snapshot: the truncated attempt contributes nothing.
        Assert.Equal(2, replay.HashChain.Count);
        Assert.True(replay.HashChain[0].FromSnapshot);
        Assert.Equal(retried.StateHashAfter, replay.HashChain[1].StateHash);
    }

    /// <summary>
    /// A third step-scoped beat: with three candidates, whichever beats steps 1 and 2 draw, at least one candidate is
    /// still eligible at step 3, so a three-step journal is always playable.
    /// </summary>
    private static StoryletEntry ThirdSmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk.third",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            interest: "10",
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    /// <summary>
    /// Changes one journaled cooldown end by a minute. The delta still parses and still applies, so a replay failure is
    /// the state-hash mismatch, not a parse error.
    /// </summary>
    private static async Task TamperFirstCooldownAsync(DramaTestDb db, int stepIndex)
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

        var node = System.Text.Json.Nodes.JsonNode.Parse(deltasJson!)
            ?? throw new InvalidOperationException("The journaled delta did not parse.");
        var cooldowns = node["cooldowns"]?.AsArray()
            ?? throw new InvalidOperationException("The delta has no cooldowns.");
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
}
