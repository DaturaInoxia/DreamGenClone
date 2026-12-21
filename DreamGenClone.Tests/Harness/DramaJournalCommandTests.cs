using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// B-170 T-S2-40: the four Drama journal DbQuery commands over a temp database. They run against the same journal the
/// orchestrator writes, so the tests prove the commands read (and the rebuild command re-projects) a real journal rather
/// than a hand-built one. <c>drama-replay</c> must exit non-zero on <c>DRAMA-JRN-001</c>.
/// </summary>
public sealed class DramaJournalCommandTests
{
    [Fact]
    public async Task Commands_ListStepsRecomputeStateVerifyReplayAndRebuildProjections()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        await using var connection = harness.Db.OpenConnection();
        await connection.OpenAsync();

        Assert.Equal(0, await DramaJournalCommands.RunStepsAsync(connection, DramaStepHarness.SessionId));
        Assert.Equal(0, await DramaJournalCommands.RunStateAsync(connection, DramaStepHarness.SessionId));
        Assert.Equal(0, await DramaJournalCommands.RunReplayAsync(connection, DramaStepHarness.SessionId, 1));

        var factsBefore = await harness.Db.Journal.LoadFactsAsync(DramaStepHarness.SessionId);

        Assert.Equal(0, await DramaJournalCommands.RunRebuildProjectionsAsync(connection, DramaStepHarness.SessionId));

        var factsAfter = await harness.Db.Journal.LoadFactsAsync(DramaStepHarness.SessionId);
        Assert.Equal(factsBefore.Count, factsAfter.Count);

        // The rebuild is idempotent: the journal is its only input.
        Assert.Equal(0, await DramaJournalCommands.RunRebuildProjectionsAsync(connection, DramaStepHarness.SessionId));
        Assert.Equal(factsBefore.Count, (await harness.Db.Journal.LoadFactsAsync(DramaStepHarness.SessionId)).Count);
        Assert.Equal(0, await DramaJournalCommands.RunReplayAsync(connection, DramaStepHarness.SessionId, 1));
    }

    [Fact]
    public async Task ReplayCommand_ExitsNonZeroOnATamperedJournal()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        await using var connection = harness.Db.OpenConnection();
        await connection.OpenAsync();

        await using (var tamper = connection.CreateCommand())
        {
            // Step 1 is the snapshot's own step and is never replayed; the first replayed delta is step 2.
            tamper.CommandText = """
                UPDATE DramaSteps SET DeltasJson = NULL
                WHERE SessionId = $sessionId AND StepIndex = 2;
                """;
            tamper.Parameters.AddWithValue("$sessionId", DramaStepHarness.SessionId);
            await tamper.ExecuteNonQueryAsync();
        }

        Assert.Equal(0, await DramaJournalCommands.RunReplayAsync(connection, DramaStepHarness.SessionId, 1));
        Assert.Equal(1, await DramaJournalCommands.RunReplayAsync(connection, DramaStepHarness.SessionId, 2));
    }

    [Fact]
    public async Task Commands_RequireTheDocumentedOptions()
    {
        Assert.Throws<ArgumentException>(() => DramaJournalCommands.RequireSession(["drama-steps"]));
        Assert.Throws<ArgumentException>(() => DramaJournalCommands.RequireSession(["drama-steps", "--session"]));
        Assert.Throws<ArgumentException>(() => DramaJournalCommands.RequireToStep(["drama-replay", "--session", "session-1"]));
        Assert.Throws<ArgumentException>(
            () => DramaJournalCommands.RequireToStep(["drama-replay", "--to", "not-a-number"]));

        Assert.Equal("session-1", DramaJournalCommands.RequireSession(["drama-steps", "--session", "session-1"]));
        Assert.Equal(3, DramaJournalCommands.RequireToStep(["drama-replay", "--session", "session-1", "--to", "3"]));
    }
}
