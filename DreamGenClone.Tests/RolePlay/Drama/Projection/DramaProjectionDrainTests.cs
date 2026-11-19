using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Projection;

/// <summary>
/// DATA-MODEL 9.4: the transcript projection must never dead-end a session. A lagging projection is drained (re-projected
/// from the journal) before the next step, a failed projection is retried and then surfaced as ONE legible error naming
/// the step and the cause, and the journal stays intact and replayable in both cases.
/// </summary>
public sealed class DramaProjectionDrainTests
{
    private const string SessionId = DramaStepHarness.SessionId;
    private const string RenderText = DramaStepHarness.RenderText;
    private const string VerifierPass = DramaStepHarness.VerifierPass;
    private const string ExtractionEmpty = DramaStepHarness.ExtractionEmpty;
    private const string CloseText = DramaStepHarness.CloseText;

    private static readonly string[] Responses = [RenderText, VerifierPass, ExtractionEmpty, CloseText];
    private static readonly string[] TwoSteps = [.. Responses, .. Responses];

    [Fact]
    public async Task LaggingProjection_IsDrained_AndTheNextStepPlays()
    {
        // Step 2's projection fails every attempt the step itself makes (a transient store fault), leaving it one step
        // behind. The next PlayStepAsync must repair step 2 from the journal and then play step 3 - not throw.
        var flaky = new FailsForFirstCallsProjector(failures: 3);
        await using var harness = await DramaStepOrchestratorTests.Harness.CreateWithProjectorAndPolicyAsync(
            maxRepairs: 0,
            [SmallTalk(), DramaStepHarness.AltSmallTalk()],
            db => flaky.Wrap(RealProjector(db)),
            new DramaProjectionPolicy(
                MaxAttempts: 3,
                RetryDelayMilliseconds: 1,
                AttemptTimeoutSeconds: 10),
            TwoSteps);

        // The real CompatibilityProjector writes the legacy reader transcript, whose session header the drama harness
        // does not create (it only writes the drama journal/session rows).
        await new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance)
            .SaveRolePlaySessionAsync(new RolePlaySession
            {
                Id = SessionId,
                Title = "The Party",
                ScenarioId = "the-party",
                EngineKind = RolePlayEngineKind.Drama,
                Status = RolePlaySessionStatus.InProgress,
            });

        var first = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.True(first.ProjectionFailed);
        var lagging = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(lagging);
        Assert.Equal(2, lagging!.HeadStepIndex);
        Assert.Equal(1, lagging.ProjectionStepIndex);
        var laggingSteps = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        Assert.Null(laggingSteps.Single(step => step.StepIndex == 2).TurnId);

        var second = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, second.Status);
        Assert.Equal(3, second.StepIndex);
        Assert.False(second.ProjectionFailed);
        Assert.False(string.IsNullOrWhiteSpace(second.ProjectionTurnId));

        var caughtUp = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(caughtUp);
        Assert.Equal(3, caughtUp!.HeadStepIndex);
        Assert.Equal(3, caughtUp.ProjectionStepIndex);

        // The drain really re-projected step 2 (its turn is recorded on its journal row) and step 3 is projected too.
        var steps = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        Assert.Equal(2, steps.Count);
        foreach (var step in steps)
        {
            Assert.False(string.IsNullOrWhiteSpace(step.TurnId), $"step {step.StepIndex} was not projected");
        }

        var step2Id = steps.Single(step => step.StepIndex == 2).StepId;
        var transcript = await new SessionService(harness.Db.PersistenceOptions, NullLogger<SessionService>.Instance)
            .LoadRolePlaySessionAsync(SessionId);
        Assert.NotNull(transcript);
        Assert.Contains(
            transcript!.Interactions,
            interaction => interaction.Id == DramaProjectionIds.PositionInteractionId(step2Id, "becky"));
        Assert.Contains(
            transcript.Interactions,
            interaction => interaction.Id == DramaProjectionIds.CloseInteractionId(step2Id));

        Assert.Contains(
            harness.Sink.Events,
            record => record.EventKind == DramaDebugEvents.ProjectionRecovered
                && record.MetadataJson.Contains("\"stepIndex\":2", StringComparison.Ordinal));

        var replay = await new DramaReplayer(harness.Db.Journal).ReplayToAsync(SessionId, 3);
        Assert.Equal(caughtUp.HeadStateHash, replay.StateHash);
    }

    [Fact]
    public async Task FailedProjection_SurfacesOneLegibleError_AndLeavesTheJournalIntact()
    {
        await using var harness = await DramaStepOrchestratorTests.Harness.CreateWithProjectorAndPolicyAsync(
            maxRepairs: 0,
            [SmallTalk()],
            _ => new AlwaysFailingProjector("the transcript store is unavailable"),
            new DramaProjectionPolicy(
                MaxAttempts: 2,
                RetryDelayMilliseconds: 1,
                AttemptTimeoutSeconds: 10),
            Responses);

        var first = await harness.Orchestrator.PlayStepAsync(SessionId);
        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.True(first.ProjectionFailed);

        var before = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(before);
        var committedBefore = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        var attemptsBefore = await harness.Db.Journal.LoadStepsAsync(SessionId);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));

        Assert.Equal("DRAMA-PRJ-001", error.Code);
        Assert.Contains("Projection failed at step 2", error.Message, StringComparison.Ordinal);
        Assert.Contains("the transcript store is unavailable", error.Message, StringComparison.Ordinal);
        Assert.Contains("the journal is intact", error.Message, StringComparison.Ordinal);
        Assert.Contains("can be replayed", error.Message, StringComparison.Ordinal);

        // The refusal is before the next journal attempt: no failed step row, no state move, no lost prose.
        var after = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(after);
        Assert.Equal(before!.HeadStepIndex, after!.HeadStepIndex);
        Assert.Equal(before.HeadStateHash, after.HeadStateHash);
        Assert.Equal(before.ProjectionStepIndex, after.ProjectionStepIndex);
        var committedAfter = await harness.Db.Journal.LoadCommittedStepsAsync(SessionId);
        Assert.Equal(committedBefore.Count, committedAfter.Count);
        Assert.Equal(attemptsBefore.Count, (await harness.Db.Journal.LoadStepsAsync(SessionId)).Count);
        var step2 = committedAfter.Single(step => step.StepIndex == 2);
        Assert.NotNull(step2.RendersJson);
        Assert.Null(step2.TurnId);

        var replay = await new DramaReplayer(harness.Db.Journal).ReplayToAsync(SessionId, 2);
        Assert.Equal(after.HeadStateHash, replay.StateHash);
        Assert.False(string.IsNullOrWhiteSpace(StepProse.Parse(step2.RendersJson!, "step 2").Scene));
    }

    [Fact]
    public async Task ProjectionTimeout_NamesTheProjection_AndIsNotAGenericBlock()
    {
        await using var harness = await DramaStepOrchestratorTests.Harness.CreateWithProjectorAndPolicyAsync(
            maxRepairs: 0,
            [SmallTalk()],
            _ => new HangingProjector(),
            new DramaProjectionPolicy(
                MaxAttempts: 1,
                RetryDelayMilliseconds: 1,
                AttemptTimeoutSeconds: 0.1),
            Responses);

        var first = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.True(first.ProjectionFailed);
        Assert.Equal("DRAMA-PRJ-001", first.ProjectionFailureCode);
        // The step result carries the code; the diagnostic the operator sees is the ProjectionFailed event.
        var failedEvent = Assert.Single(
            harness.Sink.Events,
            record => record.EventKind == DramaDebugEvents.ProjectionFailed);
        Assert.Contains(
            "The transcript projection of step 2 timed out",
            failedEvent.MetadataJson,
            StringComparison.Ordinal);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));
        Assert.Equal("DRAMA-PRJ-001", error.Code);
        Assert.Contains("Projection failed at step 2", error.Message, StringComparison.Ordinal);
        Assert.Contains("timed out", error.Message, StringComparison.Ordinal);
        Assert.Contains("the journal is intact", error.Message, StringComparison.Ordinal);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(2, session!.HeadStepIndex);
        Assert.Equal(1, session.ProjectionStepIndex);
    }

    private static IDramaStepProjector RealProjector(DramaTestDb db)
        => new CompatibilityProjector(
            new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance),
            new RolePlayStateRepository(db.PersistenceOptions),
            db.Journal);

    private static StoryletEntry SmallTalk() => DramaStepHarness.SmallTalk();

    private sealed class FailsForFirstCallsProjector
    {
        private readonly int _failures;
        private int _calls;
        private IDramaStepProjector? _inner;

        internal FailsForFirstCallsProjector(int failures) => _failures = failures;

        internal IDramaStepProjector Wrap(IDramaStepProjector inner)
        {
            _inner = inner;
            return new Delegate(this);
        }

        private sealed class Delegate : IDramaStepProjector
        {
            private readonly FailsForFirstCallsProjector _owner;

            internal Delegate(FailsForFirstCallsProjector owner) => _owner = owner;

            public Task<DramaProjectionResult> ProjectAsync(
                DramaProjectionRequest request,
                CancellationToken cancellationToken = default)
            {
                _owner._calls++;
                if (_owner._calls <= _owner._failures)
                {
                    return Task.FromResult(DramaProjectionResult.Failure(
                        "DRAMA-PRJ-001",
                        "the transcript store was momentarily unavailable"));
                }

                return _owner._inner!.ProjectAsync(request, cancellationToken);
            }
        }
    }

    private sealed class AlwaysFailingProjector(string cause) : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Failure("DRAMA-PRJ-001", cause));
    }

    private sealed class HangingProjector : IDramaStepProjector
    {
        public async Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return DramaProjectionResult.Projected(null);
        }
    }
}
