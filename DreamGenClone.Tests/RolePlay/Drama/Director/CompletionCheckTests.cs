using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;
using DirectorArcRecognizer = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// ARCHITECTURE-V2 section 11.12 / A-42: completion. ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a terminal basin
/// OFFERS the chosen closing (the session keeps playing), while the timeline's end FORCES it into the state. The basin
/// picks the closing, and a span with no named basin schedules the recognizer's declared unnamed closing. Completion
/// never throws a configuration error: a basin the content does not cover is reported and the session continues.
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
            clockMinute: 60);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
    }

    [Fact]
    public void Evaluate_AnArcRestingInABasinOffersItsClosing()
    {
        var state = DramaFixtures.State(
            clockMinute: 60,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing) with
        {
            Arcs = [Arc("fling-ended", "fling-ended")],
        };

        var result = CompletionCheck.Evaluate(Input(
            state,
            [Closing("closing.fling-ended", "arc.affair:fling-ended")]));

        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a terminal basin OFFERS the chosen closing; it never schedules
        // it, so the session stays Running and keeps playing until the operator takes the ending.
        Assert.Equal(CompletionDecision.EndingAvailable, result.Decision);
        Assert.Equal("closing.fling-ended", result.ClosingStoryletId);
        Assert.NotNull(result.Completion);
        Assert.Contains("ending is available", result.Reason, StringComparison.Ordinal);
        Assert.Contains("terminal basin", result.Reason, StringComparison.Ordinal);
        Assert.Equal(new[] { "arc.affair:fling-ended" }, result.BasinKeys);
    }

    [Fact]
    public void Evaluate_EveryArcMustRestInABasinToSchedule()
    {
        var state = DramaFixtures.State(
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
            clockMinute: 900);

        var result = CompletionCheck.Evaluate(Input(
            state,
            [
                Closing("closing.fling-ended", "arc.affair:fling-ended"),
                // ARC REMOVAL (2026-12-04): completion reads no committed arcs, so the span end takes the declared
                // unnamed closing rather than a reached-basin closing.
                Closing("closing.arc.affair.unnamed", "arc.affair:unnamed"),
            ]));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.arc.affair.unnamed", result.ClosingStoryletId);
        Assert.Contains("timeline", result.Reason);
        Assert.True(CompletionCheck.IsTimelineEnded(state, Timeframe));
    }

    [Fact]
    public void Evaluate_CompletesOnlyAfterTheClosingStep()
    {
        var completion = new Completion(
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["arc.affair:other=dean|wife=becky"] = "fling-ended" },
            "closing.fling-ended");
        var state = DramaFixtures.State(completion: completion);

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
        var state = DramaFixtures.State();

        var result = CompletionCheck.Evaluate(Input(state, [], closingStepPlayed: true));

        Assert.Equal(CompletionDecision.Completed, result.Decision);
        Assert.Contains("completing anyway", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_AReachedBasinWithoutACoveringClosingIsReportedAndTheSessionContinues()
    {
        var state = DramaFixtures.State(
            clockMinute: 60,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing) with
        {
            Arcs = [Arc("fling-ended", "fling-ended")],
        };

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
            clockMinute: 900) with
        {
            Arcs = [Arc("fling-ended", null)],
        };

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
        var state = DramaFixtures.State(completion: completion);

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

    [Fact]
    public void Evaluate_PrefersTheLiveDominantThemesArc_ThenCoverage_ThenTheLowestId()
    {
        // Both arcs rest in a basin (a coverage tie). Without a live theme the tie breaks on the lowest entry id.
        var arcs = new[]
        {
            new ArcInstance("arc.affair", "arc.affair", Bindings(), 1, Milestones(), "fling-ended"),
            new ArcInstance("arc.discovery", "arc.discovery", Bindings(), 1, Milestones(), "confronted"),
        };
        var tied = DramaFixtures.State(
            clockMinute: 60,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing) with { Arcs = arcs };
        var storylets = new[]
        {
            Closing("closing.affair", "arc.affair:fling-ended"),
            Closing("closing.discovery", "arc.discovery:confronted"),
        };

        var withoutTheme = CompletionCheck.Evaluate(Input(tied, storylets));
        Assert.Equal("closing.affair", withoutTheme.ClosingStoryletId);
        Assert.DoesNotContain("was dominant", withoutTheme.Reason, StringComparison.Ordinal);

        // THEME-ARC §5: with public-facade live and dominant, the discovery arc's basin wins even though the coverage
        // is equal, and the reason names both the choice and the ending it beat. (THEME-MODEL MIGRATION, 2026-11-24: the
        // fixture family is public-facade, the discovery-facing theme that still has an arc rule.)
        var themed = DramaFixtures.State(
            facts: [Ignited("public-facade", "dominant", 1)],
            clockMinute: 60,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing) with { Arcs = arcs };

        // ONE ARC (operator, 2026-12-04): the live dominant theme's arc no longer exists as a preference - there is one
        // arc (arc.session), so a coverage tie breaks on the lowest entry id even with a theme live.
        var result = CompletionCheck.Evaluate(Input(themed, storylets));
        Assert.Equal(CompletionDecision.EndingAvailable, result.Decision);
        Assert.Equal("closing.affair", result.ClosingStoryletId);
        Assert.DoesNotContain("was dominant", result.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain("[arc-preferred]", result.Reason, StringComparison.Ordinal);

        // Coverage still beats a lower id when no arc is preferred.
        var covered = new[]
        {
            Closing("closing.affair", "arc.affair:fling-ended"),
            Closing("closing.both", "arc.affair:fling-ended", "arc.discovery:confronted"),
        };
        Assert.Equal("closing.both", CompletionCheck.Evaluate(Input(tied, covered)).ClosingStoryletId);
    }

    // ----- COMPLETION-TERMINAL (2026-11-22): the live session shape, the ambient span end, and the seven-beat guard -----

    /// <summary>The real content's distinction: hidden-ongoing is ambient, fling-ended is terminal.</summary>
    private static readonly IReadOnlyList<ArcRecognizerEntry> TerminalAndAmbientRecognizers =
    [
        DramaFixtures.MakeRecognizer(
            "arc.affair",
            basins:
            [
                new Basin("fling-ended", "A fling that ends", "ending.fling-ended", "false", ["closing:fling-ended"]),
                new Basin(
                    "hidden-ongoing",
                    "Hidden ongoing affair",
                    "ending.hidden-ongoing",
                    "true",
                    ["closing:hidden-ongoing"],
                    Ambient: true),
            ],
            unnamed: new UnnamedBasin("Nothing happened", ["closing:unnamed"])),
    ];

    [Fact]
    public void Evaluate_TheLiveSessionShape_DoesNotCloseOnHiddenOngoing()
    {
        // Live session 8cc80afd: prologue + om.more-time + ladder.1a/b/c/d, then the recognition pass rested the only
        // instantiated arc (the affair) in hidden-ongoing at step 6. Three intimacy steps is an ambient state, not an
        // ending, so the night must continue.
        var state = DramaFixtures.State(
            clockMinute: 300,
            stepIndex: 6) with
        {
            Arcs = [Arc("hidden-ongoing", "hidden-ongoing")],
        };

        var result = CompletionCheck.Evaluate(new CompletionInput(
            state,
            Timeframe,
            [Closing("closing.arc.affair.hidden-ongoing", "arc.affair:hidden-ongoing")],
            ClosingStepPlayed: false,
            TerminalAndAmbientRecognizers,
            HorizonMinute: WorldAdvancer.EndMinute(Timeframe)));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
        Assert.Contains("ambient", result.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "arc.affair:hidden-ongoing",
            CompletionCheck.TerminalBasinKeys(state.Arcs!, TerminalAndAmbientRecognizers));
    }

    [Fact]
    public void Evaluate_SpanEndAtTheSameAmbientStateClosesHiddenOngoing()
    {
        var state = DramaFixtures.State(
            clockMinute: 900,
            stepIndex: 6) with
        {
            Arcs = [Arc("hidden-ongoing", "hidden-ongoing")],
        };

        var result = CompletionCheck.Evaluate(new CompletionInput(
            state,
            Timeframe,
            [Closing("closing.arc.affair.hidden-ongoing", "arc.affair:hidden-ongoing")],
            ClosingStepPlayed: false,
            TerminalAndAmbientRecognizers,
            HorizonMinute: WorldAdvancer.EndMinute(Timeframe)));

        Assert.Equal(CompletionDecision.ClosingScheduled, result.Decision);
        Assert.Equal("closing.arc.affair.hidden-ongoing", result.ClosingStoryletId);
        Assert.Contains("timeline", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_ATerminalBasinStillOffersTheEnding_OnceTheMinimumProgressGuardIsPast()
    {
        var state = DramaFixtures.State(
            clockMinute: 300,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing) with
        {
            Arcs = [Arc("fling-ended", "fling-ended")],
        };

        var result = CompletionCheck.Evaluate(new CompletionInput(
            state,
            Timeframe,
            [Closing("closing.arc.affair.fling-ended", "arc.affair:fling-ended")],
            ClosingStepPlayed: false,
            TerminalAndAmbientRecognizers,
            HorizonMinute: WorldAdvancer.EndMinute(Timeframe)));

        Assert.Equal(CompletionDecision.EndingAvailable, result.Decision);
        Assert.Equal("closing.arc.affair.fling-ended", result.ClosingStoryletId);
        Assert.Contains("terminal basin", result.Reason, StringComparison.Ordinal);
        Assert.Contains("ending is available", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_A_TerminalBasinCannotScheduleABasinCloseInTheFirstSevenBeats()
    {
        var state = DramaFixtures.State(
            clockMinute: 300,
            stepIndex: CompletionCheck.MinimumBeatsBeforeClosing - 1) with
        {
            Arcs = [Arc("fling-ended", "fling-ended")],
        };

        var result = CompletionCheck.Evaluate(new CompletionInput(
            state,
            Timeframe,
            [Closing("closing.arc.affair.fling-ended", "arc.affair:fling-ended")],
            ClosingStepPlayed: false,
            TerminalAndAmbientRecognizers,
            HorizonMinute: WorldAdvancer.EndMinute(Timeframe)));

        Assert.Equal(CompletionDecision.None, result.Decision);
        Assert.Null(result.ClosingStoryletId);
        Assert.Contains(
            $"before beat {CompletionCheck.MinimumBeatsBeforeClosing}",
            result.Reason,
            StringComparison.Ordinal);
    }

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean", ["husband"] = "ken" };

    private static SortedDictionary<string, string> Milestones()
        => new(StringComparer.Ordinal);

    private static Fact Ignited(string theme, string slot, int step)
        => new(
            $"fact:theme-ignited:{theme}:{step}",
            "theme-ignited",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["theme"] = theme,
                ["slot"] = slot,
                ["class"] = "scene-opening",
                ["step"] = (decimal)step,
            },
            "Engine",
            "Private",
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static CompletionInput Input(
        DramaState state,
        IReadOnlyList<StoryletEntry> storylets,
        bool closingStepPlayed = false)
        => new(state, Timeframe, storylets, closingStepPlayed, Recognizers, WorldAdvancer.EndMinute(Timeframe));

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
