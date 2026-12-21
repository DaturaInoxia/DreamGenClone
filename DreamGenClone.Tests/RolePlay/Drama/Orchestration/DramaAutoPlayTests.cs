using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// T-S2-58: the auto-play loop. It must stop when the session completes, when the step limit is reached, and when a
/// step is journaled as failed (surfacing that step's diagnostic code); it must never run past the limit. A scripted
/// <see cref="IDramaSessionService"/> stands in for the orchestrator, so the loop's stopping rules are tested without
/// any LLM call or database.
/// </summary>
public sealed class DramaAutoPlayTests
{
    [Fact]
    public async Task StopsAtCompleted()
    {
        var session = new ScriptedDramaSessionService(
            Committed(1),
            Committed(2, completed: true),
            Committed(3));

        var result = await DramaAutoPlay.RunAsync(session, "session-1", maxSteps: 10);

        Assert.True(result.Completed);
        Assert.False(result.LimitReached);
        Assert.Null(result.FailedStep);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal(2, session.PlayStepCalls);
    }

    [Fact]
    public async Task StopsAtTheStepLimit_AndNeverExceedsIt()
    {
        var session = new ScriptedDramaSessionService(
            Committed(1),
            Committed(2),
            Committed(3),
            Committed(4));

        var result = await DramaAutoPlay.RunAsync(session, "session-1", maxSteps: 3);

        Assert.False(result.Completed);
        Assert.True(result.LimitReached);
        Assert.Null(result.FailedStep);
        Assert.Equal(3, result.Steps.Count);
        Assert.Equal(3, session.PlayStepCalls);
    }

    [Fact]
    public async Task FailedStep_SurfacesItsCodeAndStopsTheLoop()
    {
        var session = new ScriptedDramaSessionService(
            Committed(1),
            Failed(2),
            Committed(3));

        var result = await DramaAutoPlay.RunAsync(session, "session-1", maxSteps: 10);

        Assert.False(result.Completed);
        Assert.False(result.LimitReached);
        Assert.NotNull(result.FailedStep);
        Assert.Equal("DRAMA-VER-001", result.FailedStep.FailureCode);
        Assert.Equal("The render leaked the covert gesture.", result.FailedStep.FailureMessage);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal(2, session.PlayStepCalls);
    }

    [Fact]
    public async Task RejectsANonPositiveStepLimit()
    {
        var session = new ScriptedDramaSessionService(Committed(1));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => DramaAutoPlay.RunAsync(session, "session-1", maxSteps: 0));
        Assert.Equal(0, session.PlayStepCalls);
    }

    private static DramaStepResult Committed(int stepIndex, bool completed = false)
        => new(
            $"step-{stepIndex}",
            stepIndex,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            FailureCode: null,
            FailureMessage: null,
            StateHashAfter: $"hash-{stepIndex}",
            SessionCompleted: completed,
            ProjectionTurnId: null,
            ProjectionFailed: false,
            ProjectionFailureCode: null);

    private static DramaStepResult Failed(int stepIndex)
        => new(
            $"step-{stepIndex}",
            stepIndex,
            DramaStepStatus.Failed,
            DramaStepKind.Moment,
            FailureCode: "DRAMA-VER-001",
            FailureMessage: "The render leaked the covert gesture.",
            StateHashAfter: null,
            SessionCompleted: false,
            ProjectionTurnId: null,
            ProjectionFailed: false,
            ProjectionFailureCode: null);

    /// <summary>The scripted session service: only the step call is exercised; every other port member is unused.</summary>
    private sealed class ScriptedDramaSessionService : IDramaSessionService
    {
        private readonly Queue<DramaStepResult> _results;

        public ScriptedDramaSessionService(params DramaStepResult[] results)
        {
            _results = new Queue<DramaStepResult>(results);
        }

        public int PlayStepCalls { get; private set; }

        public Task<DramaStepResult> PlayStepAsync(string sessionId, DramaGranularity? granularity = null, CancellationToken cancellationToken = default)
        {
            PlayStepCalls++;
            if (!_results.TryDequeue(out var result))
            {
                throw new InvalidOperationException(
                    "The auto-play loop asked for more steps than the script provides.");
            }

            return Task.FromResult(result);
        }

        public Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("The scripted session service does not re-pin a catalog.");

        public Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<GenesisSeed> EditGenesisDraftAsync(
            string sessionId,
            GenesisSeed seed,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<GenesisSeed> PinGenesisAsync(
            string sourceSessionId,
            string newSessionId,
            long seedValue,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DramaStepResult> RetryProseAsync(
            string sessionId,
            int stepIndex,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DramaStepResult> RetryStepAsync(
            string sessionId,
            int stepIndex,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
