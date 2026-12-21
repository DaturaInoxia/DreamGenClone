using DreamGenClone.Application.RolePlay;
using DreamGenClone.SessionHarness.Legacy;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Tests.Harness;

public sealed class LegacyRunnerTests
{
    [Fact]
    public async Task RunCore_CreatesSessionAndRunsAutoComplete()
    {
        var engine = new FakeEngine();
        var autoComplete = new FakeAutoComplete();

        var results = await LegacyRunner.RunCoreAsync(engine, autoComplete, Recipe(), runs: 1, maxSteps: 30, CancellationToken.None);

        var result = Assert.Single(results);
        Assert.Equal(1, result.RunIndex);
        Assert.Equal("session-1", result.SessionId);
        Assert.Equal("MaxTurnsReached", result.StopReason);
        Assert.Equal(7, result.Steps);
        Assert.Equal(2, result.Interactions);
        Assert.True(result.DurationMs >= 0);
        Assert.Empty(result.DebugEventCounts);
        Assert.Empty(result.PhaseSequence);
        Assert.Empty(result.Calls);
    }

    [Fact]
    public async Task RunCore_MultipleRuns_ProducesOneResultPerRun()
    {
        var engine = new FakeEngine();
        var autoComplete = new FakeAutoComplete();

        var results = await LegacyRunner.RunCoreAsync(engine, autoComplete, Recipe(), runs: 3, maxSteps: 10, CancellationToken.None);

        Assert.Equal(3, results.Count);
        Assert.Equal(new[] { 1, 2, 3 }, results.Select(r => r.RunIndex));
        Assert.Equal(3, engine.CreateCallCount);
    }

    private static LegacyRecipe Recipe() => LegacyRecipeLoader.Load("""
        { "scenarioName": "The Party", "title": "The Party", "scenarioId": "scenario-1" }
        """);

    private sealed class FakeEngine : IRolePlayEngineService
    {
        public int CreateCallCount { get; private set; }

        public Task<RolePlaySession> CreateSessionAsync(CreateRolePlaySessionRequest request, CancellationToken cancellationToken = default)
        {
            CreateCallCount++;
            return Task.FromResult(new RolePlaySession
            {
                Id = $"session-{CreateCallCount}",
                Interactions =
                [
                    new RolePlayInteraction { Content = "a" },
                    new RolePlayInteraction { Content = "b" },
                ],
            });
        }

        public Task<RolePlaySession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<RolePlaySession?>(new RolePlaySession { Id = sessionId, Interactions = [new RolePlayInteraction { Content = "a" }, new RolePlayInteraction { Content = "b" }] });

        public Task<RolePlaySession> CreateSessionAsync(string title, string? scenarioId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<RolePlaySession>> GetSessionsAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public void InvalidateSessionCache(string sessionId) => throw new NotSupportedException();

        public Task<RolePlaySession> OpenSessionAsync(string sessionId, RolePlaySessionOpenAction action, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlaySession> SaveSessionAsync(RolePlaySession session, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlaySession> RebuildAdaptiveStateAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlaySession> OverrideAdaptiveThemeAsync(string sessionId, string requestedThemeId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> UpdateBehaviorModeAsync(string sessionId, BehaviorMode mode, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlayInteraction> AddInteractionAsync(string sessionId, ContinueAsActor actor, string content, string? customActorName = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlayInteraction> ContinueAsync(string sessionId, ContinueAsActor actor, string? customActorName = null, string? instruction = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlayInteraction> SubmitPromptAsync(UnifiedPromptSubmission submission, Func<string, Task>? onChunk = null, Func<RolePlayInteraction, int, int, bool, Task>? onInteractionCompleted = null, Func<int, string, int, Task>? onActorStart = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ContinueAsResult> ContinueAsAsync(ContinueAsRequest request, Func<string, Task>? onChunk = null, Func<RolePlayInteraction, int, int, bool, Task>? onInteractionCompleted = null, Func<int, string, int, Task>? onActorStart = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<RolePlayPendingDecisionPrompt?> GetPendingDecisionPromptAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<RolePlayPendingDecisionPrompt>> GetDeferredDecisionPromptsAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<DecisionOutcome?> ApplyDecisionAsync(string sessionId, string decisionPointId, string optionId, string? customResponseText = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> DeferDecisionPointAsync(string sessionId, string decisionPointId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> RestoreDeferredDecisionPointAsync(string sessionId, string decisionPointId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> SkipDecisionPointAsync(string sessionId, string decisionPointId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeAutoComplete : IRolePlayAutoCompleteService
    {
        public Task<AutoCompleteState> RunAsync(string sessionId, AutoCompleteOptions options, CancellationToken cancellationToken)
            => Task.FromResult(new AutoCompleteState
            {
                SessionId = sessionId,
                Status = AutoCompleteStatus.Completed,
                CurrentTurn = 7,
                StopReason = AutoCompleteStopReason.MaxTurnsReached,
            });

        public AutoCompleteState? GetState(string sessionId) => null;
    }
}
