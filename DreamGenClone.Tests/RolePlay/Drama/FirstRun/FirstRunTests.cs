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

        // --- Auto-play: three steps (the prologue, then the moment that schedules the closing, then the closing) and
        // no manual input. The prologue is step 1 of every session now, so every count below moved by one. ---
        var autoPlay = await harness.Service.PlayToEndAsync(FirstRunFixture.SessionId);

        Assert.True(autoPlay.Completed, autoPlay.FailedStep?.FailureCode + ": " + autoPlay.FailedStep?.FailureMessage);
        Assert.False(autoPlay.LimitReached);
        Assert.Null(autoPlay.FailedStep);
        Assert.Equal(3, autoPlay.Steps.Count);
        Assert.All(autoPlay.Steps, step => Assert.Equal(DramaStepStatus.Committed, step.Status));

        var session = await harness.Db.Sessions.GetSessionAsync(FirstRunFixture.SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Completed, session!.Status);
        Assert.Equal(3, session.HeadStepIndex);
        Assert.False(string.IsNullOrWhiteSpace(session.HeadStateHash));
        Assert.Equal(session.HeadStepIndex, session.ProjectionStepIndex);

        // --- The journal holds genesis, the prologue, the moment, and the closing beat. ---
        var committed = await harness.Db.Journal.LoadCommittedStepsAsync(FirstRunFixture.SessionId);
        Assert.Equal(4, committed.Count);
        Assert.Equal(0, committed[0].StepIndex);
        Assert.Equal(DramaStepKind.Genesis, committed[0].Kind);
        Assert.Equal(1, committed[1].StepIndex);
        Assert.Equal(DramaStepKind.Opening, committed[1].Kind);
        Assert.Equal(2, committed[2].StepIndex);
        Assert.Equal(DramaStepKind.Moment, committed[2].Kind);
        Assert.Equal(3, committed[3].StepIndex);
        Assert.Equal(DramaStepKind.Closing, committed[3].Kind);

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
        // The genesis snapshot plus the prologue, the moment, and the closing.
        Assert.Equal(4, replay.HashChain.Count);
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
        // One interaction per rendered position, plus one Narrative close per rendered step. Both are counted from the
        // committed plans so the assertions stay exact now that the prologue is also a rendered step.
        var renderedPositions = 0;
        var renderedSteps = 0;
        for (var i = 1; i < committed.Count; i++)
        {
            using var plan = JsonDocument.Parse(committed[i].PlanJson!);
            var positions = plan.RootElement.GetProperty("positions").GetArrayLength();
            if (positions > 0)
            {
                renderedPositions += positions;

                // D-021 (2026-11-28): the close runs when there is something to close, so an OPENING step spends no
                // DramaNarrativeClose any more. The Narrative interaction count is therefore one per rendered step that is
                // not an opening - the deliberate change, measured in session 12caf9d3 beat 1 where the prologue spent a
                // close call on the scene it had just opened.
                if (committed[i].Kind != DramaStepKind.Opening)
                {
                    renderedSteps++;
                }
            }
        }

        Assert.Equal(renderedPositions + renderedSteps, legacy.Interactions.Count);

        var narratives = legacy.Interactions
            .Where(interaction => interaction.ActorName == "Narrative")
            .ToList();
        Assert.Equal(renderedSteps, narratives.Count);
        Assert.All(narratives, narrative =>
        {
            Assert.Equal(InteractionType.System, narrative.InteractionType);
            Assert.Equal("DramaClose", narrative.GeneratedByCommand);
            Assert.Equal(FirstRunFixture.CloseText, narrative.Content);
        });

        var turns = new RolePlayStateRepository(harness.Db.PersistenceOptions);
        var writtenTurns = await turns.LoadTurnsAsync(FirstRunFixture.SessionId);
        // One turn per played beat: the prologue is a beat.
        Assert.Equal(3, writtenTurns.Count);
        Assert.All(writtenTurns, turn => Assert.Equal(RolePlayTurnStatus.Completed, turn.Status));

        // --- The genesis-completed event and every step-committed event were emitted. ---
        Assert.Contains(harness.Sink.Events, record => record.EventKind == "DramaGenesisCompleted");
        Assert.Equal(3, harness.Sink.Events.Count(record => record.EventKind == "DramaStepCommitted"));
    }

    /// <summary>
    /// B-193 section 8.2: every render prompt of a real step states the genesis-selected preset and its description. The
    /// fixture seeds one preset per layer, so the selection is fixed; the description is the fixture's catalog
    /// description. Before this change the prologue showed the candidate menu and the SELF section showed only numbers.
    /// </summary>
    [Fact]
    public async Task EveryRenderPrompt_StatesTheGenesisSelection_FromTheAcceptedSeed()
    {
        await using var harness = await FirstRunFixture.CreateAsync();

        var step = await harness.Service.PlayStepAsync(FirstRunFixture.SessionId);
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var prompts = harness.Completion.Requests;
        Assert.NotEmpty(prompts);

        // The shared scene (prologue) and the position renders both carry the wife's selected lines.
        Assert.Contains(
            prompts,
            request => request.User.Contains(
                "Personality (wife.devoted): First-run fixture content.",
                StringComparison.Ordinal));
        Assert.Contains(
            prompts,
            request => request.User.Contains(
                "Sexual self (sexself.balanced): First-run fixture content.",
                StringComparison.Ordinal));

        // The SELF section names it as the session's selection, and the candidate menu is gone.
        Assert.Contains(
            prompts,
            request => request.User.Contains(
                "Who this character is (the genesis selection this session runs on):",
                StringComparison.Ordinal));
        Assert.DoesNotContain(
            prompts,
            request => request.User.Contains("wife.devoted (1)", StringComparison.Ordinal));
    }
}
