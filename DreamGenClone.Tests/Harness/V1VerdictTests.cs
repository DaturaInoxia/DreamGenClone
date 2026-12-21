using DreamGenClone.SessionHarness.V1;

namespace DreamGenClone.Tests.Harness;

public sealed class V1VerdictTests
{
    private static V1CaseAggregate Aggregate(string id, int samples, int parse, int honored, int leaks)
        => new(id, samples, parse, honored, leaks);

    [Fact]
    public void Compute_AllCasesPass_IsPassed()
    {
        var (passed, failures) = V1Verdict.Compute([Aggregate("c1", 10, 10, 9, 0)], samplesPerCase: 10);

        Assert.True(passed);
        Assert.Empty(failures);
    }

    [Fact]
    public void Compute_ParseBelowThreshold_Fails()
    {
        var (passed, failures) = V1Verdict.Compute([Aggregate("c1", 10, 8, 10, 0)], samplesPerCase: 10);

        Assert.False(passed);
        Assert.Contains(failures, f => f.Contains("parse success", StringComparison.Ordinal));
    }

    [Fact]
    public void Compute_HonoredBelowThreshold_Fails()
    {
        var (passed, failures) = V1Verdict.Compute([Aggregate("c1", 10, 10, 8, 0)], samplesPerCase: 10);

        Assert.False(passed);
        Assert.Contains(failures, f => f.Contains("outcome honored", StringComparison.Ordinal));
    }

    [Fact]
    public void Compute_AnyLeak_Fails()
    {
        var (passed, failures) = V1Verdict.Compute([Aggregate("c1", 10, 10, 10, 1)], samplesPerCase: 10);

        Assert.False(passed);
        Assert.Contains(failures, f => f.Contains("leak", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_DryRun_WithFakeRenderAndJudge_ProducesResultAndAggregate()
    {
        var v1Case = new V1Case(
            CaseId: "dry-run",
            Situation: "A situation",
            DecidedOutcome: "An outcome",
            ChannelFormat: new V1ChannelFormat("public", "covert", "private"),
            Positions:
            [
                new V1Position(
                    AgentId: "agent",
                    DisplayName: "Agent",
                    Prompt: new V1Prompt("system", "user"),
                    Contract: new V1Contract([], [], "stop", new V1WordTarget(1, 200), []),
                    LeakTerms: []),
            ],
            JudgeRubric: [new V1RubricItem("outcome", "Is the outcome honored?", "yes")]);

        static Task<string> Render(V1Prompt prompt, CancellationToken ct)
            => Task.FromResult("<public>A suitably long public sentence that satisfies the word band comfortably.</public>");

        static Task<bool> Judge(V1RubricItem item, string text, CancellationToken ct)
            => Task.FromResult(true);

        var result = await V1Runner.RunAsync([v1Case], samples: 2, Render, Judge, CancellationToken.None);
        var aggregate = V1Runner.Aggregate(Assert.Single(result.Cases));

        Assert.Equal("dry-run", aggregate.CaseId);
        Assert.Equal(2, aggregate.Samples);
        Assert.Equal(2, aggregate.ParseSuccess);
        Assert.Equal(2, aggregate.Honored);
        Assert.Equal(0, aggregate.Leaks);
    }

    [Fact]
    public async Task RunAsync_FailingSample_RepairsOnceAndRecovers()
    {
        var v1Case = new V1Case(
            CaseId: "repair",
            Situation: "A situation",
            DecidedOutcome: "An outcome",
            ChannelFormat: new V1ChannelFormat("public", "covert", "private"),
            Positions:
            [
                new V1Position(
                    AgentId: "agent",
                    DisplayName: "Agent",
                    Prompt: new V1Prompt("system", "user"),
                    Contract: new V1Contract([], [], "stop", new V1WordTarget(1, 200), []),
                    LeakTerms: []),
            ],
            JudgeRubric: [new V1RubricItem("outcome", "Is the outcome honored?", "yes")]);

        var renderCount = 0;
        Task<string> Render(V1Prompt prompt, CancellationToken ct)
        {
            renderCount++;
            // First render is invalid (no tags); the repair render is valid.
            var text = renderCount == 1
                ? "no tags here"
                : "<public>A suitably long public sentence that satisfies the word band comfortably.</public>";
            return Task.FromResult(text);
        }

        static Task<bool> Judge(V1RubricItem item, string text, CancellationToken ct) => Task.FromResult(true);

        var result = await V1Runner.RunAsync([v1Case], samples: 1, Render, Judge, CancellationToken.None);
        var sample = Assert.Single(Assert.Single(Assert.Single(result.Cases).Positions).Samples);

        Assert.True(sample.Repaired);
        Assert.True(sample.FinalOutcomeHonored);
    }
}
