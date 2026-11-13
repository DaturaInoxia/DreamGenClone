using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;
using DirectorArcRecognizer = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// ARCHITECTURE-V2 section 11.12 / A-42: completion. The closing is scheduled when every active arc instance rests in a
/// basin (the state-driven primary trigger) OR when the timeline ends; the basin picks the closing, and a span with no
/// named basin schedules the recognizer's declared unnamed closing. Completion never throws a configuration error: a
/// basin the content does not cover is reported and the session continues.
/// </summary>
public sealed class CompletionCheckTests
{
    private static readonly TimeframeProfile Timeframe = DramaFixtures.Timeframe(spanMinutes: 900);

    private static readonly IReadOnlyList<ArcRecognizerEntry> Recognizers =
    [
        DramaFixtures.MakeRecognizer("arc.affair"),
        DramaFixtures.MakeRecognizer("arc.discovery"),
        DramaFixtures.MakeRecognizer("arc.sanctioned"),
    ];

    [Fact]
    public void Evaluate_ReportsInProgressWhileNeitherTheTimelineNorTheBasinsAreDone()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", null)],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_AnArcRestingInABasinSchedulesItsClosing()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
        Assert.NotNull(result.Completion);
        Assert.Contains("basin", result.Reason, StringComparison.Ordinal);
        Assert.Equal(new[] { "arc.affair:fling-ended" }, result.BasinKeys);
    }

    [Fact]
    public void Evaluate_EveryArcMustRestInABasinToSchedule()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended"), Arc("feelings", null)],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_SchedulesTheClosingAtTheTimelineEnd()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Contains("timeline", result.Reason);
        Assert.True(CompletionCheck.IsTimelineEnded(state, Timeframe));
    }

    [Fact]
    public void Evaluate_CompletesOnlyAfterTheClosingStep()
    {
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["arc.affair:other=dean|wife=becky"] = "fling-ended" },
            "closing.fling-ended");
        var state = DramaFixtures.State(arcs: [Arc("fling-ended", "fling-ended")], completion: completion);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")],
            closingStepPlayed: true));

        Assert.Equal(CompletionDecision.Completed, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_AClosingStepWithoutAScheduleCompletesInsteadOfThrowing()
    {
        var state = DramaFixtures.State(arcs: [Arc("fling-ended", "fling-ended")]);

        var result = CompletionCheck.Evaluate(Input(state, [], closingStepPlayed: true));

        Assert.Equal(CompletionDecision.Completed, result.Decision);
        Assert.Contains("completing anyway", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_AReachedBasinWithoutACoveringClosingIsReportedAndTheSessionContinues()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(Input(state, []));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
        Assert.Contains("continues", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_SpanEndWithNoArcSchedulesTheDeclaredUnnamedClosing()
    {
        var state = DramaFixtures.State(clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.arc.affair.unnamed", "arc.affair:unnamed")]));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.arc.affair.unnamed", result.ClosingStoryletId);
        Assert.NotNull(result.Completion);
        Assert.Contains("unnamed", result.Reason, StringComparison.Ordinal);

        // The key is exactly what the content declares: <recognizerId>:unnamed.
        Assert.Equal("arc.affair:unnamed", CompletionCheck.UnnamedBasinKey("arc.affair"));
        Assert.Contains(
            result.Completion!.Basins,
            pair => pair.Key == "arc.affair" && pair.Value == DirectorArcRecognizer.UnnamedBasinId);
    }

    [Fact]
    public void Evaluate_SpanEndWhenAnArcHasNoBasinSchedulesTheUnnamedClosing()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", null)],
            clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.arc.affair.unnamed", "arc.affair:unnamed")]));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.arc.affair.unnamed", result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_UnnamedFallbackPrefersTheRecognizerThatHasAnInstance()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", null)],
            clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [
                Closing("closing.arc.affair.unnamed", "arc.affair:unnamed"),
                Closing("closing.arc.discovery.unnamed", "arc.discovery:unnamed"),
            ]));

        // arc.affair has the instance, so its unnamed key is the one consulted; the affair closing wins by coverage.
        Assert.Equal("closing.arc.affair.unnamed", result.ClosingStoryletId);
        Assert.Contains(
            result.Completion!.Basins,
            pair => pair.Key == "arc.affair:other=dean|wife=becky|fling-ended" && pair.Value == "unnamed");
    }

    [Fact]
    public void Evaluate_SpanEndWithNoDeclaredUnnamedClosingIsNonFatal()
    {
        var state = DramaFixtures.State(clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(state, []));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
        Assert.Contains("no unnamed closing", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_IsIdempotentOnceAClosingIsScheduled()
    {
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["arc.affair:other=dean|wife=becky"] = "fling-ended" },
            "closing.fling-ended");
        var state = DramaFixtures.State(arcs: [Arc("fling-ended", "fling-ended")], completion: completion);

        var result = CompletionCheck.Evaluate(Input(state, []));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
    }

    [Fact]
    public void TryScheduleClosing_PrefersTheStoryletCoveringTheMostReachedBasins()
    {
        var arcs = new[] { Arc("fling-ended", "fling-ended"), Arc("feelings", "feelings") };

        var completion = CompletionCheck.TryScheduleClosing(
            arcs,
            [
                Closing("closing.fling-ended", "arc.affair:fling-ended"),
                Closing("closing.both", "arc.affair:fling-ended", "arc.affair:feelings"),
            ]);

        Assert.NotNull(completion);
        Assert.Equal("closing.both", completion!.ClosingStoryletId);
        Assert.Equal(2, completion.Basins.Count);
    }

    [Fact]
    public void TryScheduleClosing_BreaksCoverageTiesOnTheEntryId()
    {
        var arcs = new[] { Arc("fling-ended", "fling-ended") };

        var completion = CompletionCheck.TryScheduleClosing(
            arcs,
            [
                Closing("closing.z", "arc.affair:fling-ended"),
                Closing("closing.a", "arc.affair:fling-ended"),
            ]);

        Assert.NotNull(completion);
        Assert.Equal("closing.a", completion!.ClosingStoryletId);
    }

    [Fact]
    public void TryScheduleClosing_ReturnsNullWhenNoClosingDeclaresTheBasin()
    {
        var arcs = new[] { Arc("fling-ended", "fling-ended") };

        Assert.Null(CompletionCheck.TryScheduleClosing(arcs, []));
    }

    private static CompletionInput Input(
        DramaState state,
        IReadOnlyList<StoryletEntry> storylets,
        bool closingStepPlayed = false)
        => new(state, Timeframe, storylets, closingStepPlayed, Recognizers);

    private static ArcInstance Arc(string instanceSuffix, string? basin)
        => new(
            $"arc.affair:other=dean|wife=becky|{instanceSuffix}",
            "arc.affair",
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            basin);

    private static StoryletEntry Closing(string id, params string[] closesBasins)
        => DramaFixtures.Closing(id, closesBasins);
}
