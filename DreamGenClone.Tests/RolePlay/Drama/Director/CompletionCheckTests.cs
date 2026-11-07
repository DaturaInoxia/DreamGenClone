using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class CompletionCheckTests
{
    private static readonly TimeframeProfile Timeframe = DramaFixtures.Timeframe(spanMinutes: 900);

    [Fact]
    public void Evaluate_ReportsInProgressWhileNeitherTheTimelineNorTheBasinsAreDone()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", null)],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [Closing("closing.fling-ended", "arc.affair:fling-ended")], false));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_SchedulesTheClosingWhenEveryArcRestsInABasin()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [Closing("closing.fling-ended", "arc.affair:fling-ended")], false));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
        Assert.NotNull(result.Completion);
        Assert.Equal("closing.fling-ended", result.Completion!.ClosingStoryletId);
        Assert.Equal("fling-ended", result.Completion.Basins["arc.affair:other=dean|wife=becky|fling-ended"]);
        Assert.Equal(new[] { "arc.affair:fling-ended" }, result.BasinKeys);
    }

    [Fact]
    public void Evaluate_SchedulesTheClosingAtTheTimelineEnd()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 900);

        var result = CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [Closing("closing.fling-ended", "arc.affair:fling-ended")], false));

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

        var result = CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [Closing("closing.fling-ended", "arc.affair:fling-ended")], true));

        Assert.Equal(CompletionDecision.Completed, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_ThrowsWhenAClosingStepWasCommittedWithoutASchedule()
    {
        var state = DramaFixtures.State(arcs: [Arc("fling-ended", "fling-ended")]);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [], true)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void Evaluate_ThrowsWhenNoClosingStoryletDeclaresTheReachedBasin()
    {
        var state = DramaFixtures.State(
            arcs: [Arc("fling-ended", "fling-ended")],
            clockMinute: 60);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [], false)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("arc.affair:fling-ended", ex.Message);
    }

    [Fact]
    public void Evaluate_ThrowsAtTheTimelineEndWhenNoArcRestsInABasin()
    {
        var state = DramaFixtures.State(clockMinute: 900);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [Closing("closing.ending", "arc.affair:unnamed")], false)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void Evaluate_IsIdempotentOnceAClosingIsScheduled()
    {
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["arc.affair:other=dean|wife=becky"] = "fling-ended" },
            "closing.fling-ended");
        var state = DramaFixtures.State(arcs: [Arc("fling-ended", "fling-ended")], completion: completion);

        var result = CompletionCheck.Evaluate(new CompletionInput(state, Timeframe, [], false));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
    }

    [Fact]
    public void ScheduleClosing_PrefersTheStoryletCoveringTheMostReachedBasins()
    {
        var arcs = new[] { Arc("fling-ended", "fling-ended"), Arc("feelings", "feelings") };

        var completion = CompletionCheck.ScheduleClosing(
            arcs,
            [
                Closing("closing.fling-ended", "arc.affair:fling-ended"),
                Closing("closing.both", "arc.affair:fling-ended", "arc.affair:feelings"),
            ]);

        Assert.Equal("closing.both", completion.ClosingStoryletId);
        Assert.Equal(2, completion.Basins.Count);
    }

    [Fact]
    public void ScheduleClosing_BreaksCoverageTiesOnTheEntryId()
    {
        var arcs = new[] { Arc("fling-ended", "fling-ended") };

        var completion = CompletionCheck.ScheduleClosing(
            arcs,
            [
                Closing("closing.z", "arc.affair:fling-ended"),
                Closing("closing.a", "arc.affair:fling-ended"),
            ]);

        Assert.Equal("closing.a", completion.ClosingStoryletId);
    }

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
