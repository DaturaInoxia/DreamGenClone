using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.FirstRun;

/// <summary>
/// T-S2-59 / DATA-MODEL 2.4-2.5, 7, 8: the offline first run. A fresh temp database, a fixture Drama content pack built in
/// code, and scripted completion answers are enough to seed the catalog, create a session whose genesis mode is
/// <c>AutoAccept</c>, auto-accept its seed (step 0), and auto-play to <c>Completed</c> with zero manual input. The test
/// then proves the compatibility transcript/turns were projected and that the journal replays to the head hash.
/// </summary>
public sealed class FirstRunTests
{
    [Fact]
    public async Task FirstRun_SeedsGenesisAutoAcceptsAndAutoPlaysToCompleted()
    {
        await using var harness = await FirstRunFixture.CreateAsync();

        // --- Genesis: the session starts in Genesis, auto-accepts its draft, and journals step 0. ---
        var sessionInGenesis = await harness.Db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(sessionInGenesis);
        Assert.Equal(DramaSessionStatus.Ready, sessionInGenesis!.Status);
        Assert.Equal(0, sessionInGenesis.HeadStepIndex);
        // Step 0 has no transcript row, so genesis counts as projected and the first step is not blocked.
        Assert.Equal(0, sessionInGenesis.ProjectionStepIndex);

        var seedRecord = await harness.Db.Sessions.GetSeedAsync(FirstRunFixture.SessionId);
        Assert.NotNull(seedRecord);
        Assert.Equal(GenesisSeedStatus.Accepted, seedRecord!.Status);
        Assert.Equal("AutoAccept", seedRecord.AcceptedBy);

        // --- Auto-play: two steps (the moment schedules the closing, the closing completes) and no manual input. ---
        var autoPlay = await harness.Service.PlayToEndAsync(FirstRunFixture.SessionId);

        Assert.True(autoPlay.Completed);
        Assert.False(autoPlay.LimitReached);
        Assert.Null(autoPlay.FailedStep);
        Assert.Equal(2, autoPlay.Steps.Count);
        Assert.All(autoPlay.Steps, step => Assert.Equal(DramaStepStatus.Committed, step.Status));

        var session = await harness.Db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Completed, session!.Status);
        Assert.Equal(2, session.HeadStepIndex);
        Assert.False(string.IsNullOrWhiteSpace(session.HeadStateHash));
        Assert.Equal(session.HeadStepIndex, session.ProjectionStepIndex);

        // --- The journal holds genesis plus the two committed beats. ---
        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(FirstRunFixture.SessionId);
        Assert.Equal(3, committed.Count);
        Assert.Equal(0, committed[0].StepIndex);
        Assert.Equal(DramaStepKind.Genesis, committed[0].Kind);
        Assert.Equal(1, committed[1].StepIndex);
        Assert.Equal(DramaStepKind.Moment, committed[1].Kind);
        Assert.Equal(2, committed[2].StepIndex);
        Assert.Equal(DramaStepKind.Closing, committed[2].Kind);

        foreach (var step in committed)
        {
            Assert.False(string.IsNullOrWhiteSpace(step.StateHashAfter));
        }

        // --- Zero manual input: every played step is a plain Continue with no operator position and no picked storylet. ---
        for (var i = 1; i < committed.Count; i++)
        {
            using var input = JsonDocument.Parse(committed[i].InputJson);
            var root = input.RootElement;
            Assert.Equal("Continue", root.GetProperty("kind").GetString());
            Assert.Equal(0, root.GetProperty("operatorPositions").EnumerateObject().Count());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("pickedStoryletId").ValueKind);
        }

        // --- Replay: the journal rebuilds every state hash and reaches the head hash. ---
        var replay = await harness.Replayer.ReplayToAsync(FirstRunFixture.SessionId, session.HeadStepIndex);

        Assert.Equal(session.HeadStateHash, replay.StateHash);
        Assert.Equal(3, replay.HashChain.Count);
        Assert.Equal(replay.Snapshot.StateHash, replay.HashChain[0].StateHash);

        foreach (var entry in replay.HashChain)
        {
            var journaled = committed[entry.StepIndex];
            Assert.Equal(entry.StepIndex, journaled.StepIndex);
            Assert.Equal(entry.StateHash, journaled.StateHashAfter);
        }

        // --- Projection: the reader transcript has every render plus the Narrative close, and one turn per beat. ---
        var legacySessions = new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var legacy = await legacySessions.LoadRolePlaySessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(legacy);
        Assert.Equal(RolePlayEngineKind.Drama, legacy!.EngineKind);
        Assert.Equal(RolePlaySessionStatus.Completed, legacy.Status);
        Assert.Equal(3, legacy.Interactions.Count);

        var narrative = Assert.Single(legacy.Interactions, interaction => interaction.ActorName == "Narrative");
        Assert.Equal(InteractionType.System, narrative.InteractionType);
        Assert.Equal("DramaClose", narrative.GeneratedByCommand);
        Assert.Equal(FirstRunFixture.CloseText, narrative.Content);

        var turns = new RolePlayStateRepository(harness.Db.PersistenceOptions);
        var writtenTurns = await turns.LoadTurnsAsync(FirstRunFixture.SessionId);
        Assert.Equal(2, writtenTurns.Count);
        Assert.All(writtenTurns, turn => Assert.Equal(RolePlayTurnStatus.Completed, turn.Status));

        // --- The genesis-completed event and both step-committed events were emitted. ---
        Assert.Contains(harness.Sink.Events, record => record.EventKind == "DramaGenesisCompleted");
        Assert.Equal(2, harness.Sink.Events.Count(record => record.EventKind == "DramaStepCommitted"));
    }
}
