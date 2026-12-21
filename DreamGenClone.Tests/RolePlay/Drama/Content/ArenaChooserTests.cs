using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Components.Shared;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STEP 11 â€” THE CHOOSER (TIME-AND-OCCASIONS Â§3.4-3.6). The last unbuilt piece of the time design: the timetable gives the
/// clock and the place, and the chooser decides which activities get real beats and which pass in a sentence. These tests
/// are its level proofs:
/// <list type="bullet">
/// <item><b>(a)</b> a pass writes exactly one sentence, one or two facts and a clock jump to the activity's end;</item>
/// <item><b>(b)</b> a skip writes no scene and records the miss;</item>
/// <item><b>(c)</b> the same night under Collapse and PlayOut differs in played/passed counts and total beats;</item>
/// <item><b>(d)</b> the first and last activity of the programme are never skipped;</item>
/// <item><b>(e)</b> a deviation is journaled and the beat still plays;</item>
/// <item><b>(f)</b> the journal round-trips: replay reproduces the passed step from the journaled verdict.</item>
/// </list>
/// Clock minutes in this file are ELAPSED story minutes (the session opens at 0 = 19:00); wall-clock minutes of the day
/// are derived as <c>(1140 + clockMinute) % 1440</c>, exactly as the engine's <c>ArenaSchedule.MinuteOfDay</c> does.
/// </summary>
public sealed class ArenaChooserTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    /// <summary>The Party timeframe's start as a wall-clock minute-of-day (19:00). The spine rule reads "first" and "last" relative to it.</summary>
    private const int PartyStartMinute = 1140;
    private const long Seed = 7L;

    /// <summary>The places a pure-fixture reroute may name (the Party's declared rooms plus the hallway).</summary>
    private static readonly string[] DeclaredPlaces =
    [
        "living-room", "kitchen", "game-room", "guest-room", "hot-tub", "garden", "hallway", "den", "bunkies",
    ];

    private readonly ITestOutputHelper _output;

    public ArenaChooserTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // â”€â”€ the score and the thresholds â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheScoreIsTheStatedFormula_AndTheThresholdsAreTheStatedBands()
    {
        Assert.Equal(0.06m + 0.30m + 0.15m + 0.075m, ArenaChooser.Score(0.2m, 1m, 1m, 0.30m));
        Assert.Equal(0.27m + 0.30m + 0.15m + 0.25m, ArenaChooser.Score(0.9m, 1m, 1m, 1.0m));
        Assert.Equal(
            (ArenaChooser.StoryFitWeight * 0.5m) + (ArenaChooser.OpportunityWeight * 0.4m)
                + (ArenaChooser.NoveltyWeight * 0.8m) + (ArenaChooser.PacingWeight * 0.6m),
            ArenaChooser.Score(0.5m, 0.4m, 0.8m, 0.6m));
        Assert.Equal(0.30m, ArenaChooser.StoryFitWeight);
        Assert.Equal(0.30m, ArenaChooser.OpportunityWeight);
        Assert.Equal(0.15m, ArenaChooser.NoveltyWeight);
        Assert.Equal(0.25m, ArenaChooser.PacingWeight);
        Assert.Equal(0.62m, ArenaChooser.PlayThreshold);
        Assert.Equal(0.45m, ArenaChooser.SkipFloor);
        Assert.Equal(0.60m, ArenaChooser.PassOpportunityFloor);
        Assert.Equal(90, ArenaChooser.PassWindowCapMinutes);
    }

    [Fact]
    public void PacingIsCollapseNormalPlayOut_WithTheSpineBoost()
    {
        Assert.Equal(0.30m, ArenaChooser.Pacing(DramaGranularity.Collapse, spine: false));
        Assert.Equal(0.40m, ArenaChooser.Pacing(DramaGranularity.Collapse, spine: true));
        Assert.Equal(0.60m, ArenaChooser.Pacing(DramaGranularity.Normal, spine: false));
        Assert.Equal(1.0m, ArenaChooser.Pacing(DramaGranularity.Normal, spine: true));
        Assert.Equal(1.0m, ArenaChooser.Pacing(DramaGranularity.PlayOut, spine: false));
        Assert.Equal(1.0m, ArenaChooser.Pacing(DramaGranularity.PlayOut, spine: true));
    }

    [Fact]
    public void TheSameActivity_ScoresPlayUnderNormalAndPlayOut_AndPassUnderCollapse()
    {
        // 21:45: the cards are the activity due (they close at 00:30, sooner than the terrace or the drinks), the husband,
        // the other man and the guests are at the game room, and no theme is live (fit .2, opp 1, nov 1). The pacing term
        // is the only difference between the three verdicts â€” which is exactly what the pacing term is for.
        var cast = new[] { ("husband", "game-room"), ("other", "game-room"), ("guests", "game-room"), ("wife", "hallway") };
        var collapse = Decide(DramaGranularity.Collapse, 165, cast);
        var normal = Decide(DramaGranularity.Normal, 165, cast);
        var playOut = Decide(DramaGranularity.PlayOut, 165, cast);

        Assert.Equal("cards", collapse.Card.ActivityId);
        Assert.Equal(ArenaVerdict.Pass, collapse.Card.Verdict);
        Assert.Equal(ArenaVerdict.Play, normal.Card.Verdict);
        Assert.Equal(ArenaVerdict.Play, playOut.Card.Verdict);
        Assert.Equal(0.2m, collapse.Card.StoryFit);
        Assert.Equal(1m, collapse.Card.Opportunity);
        Assert.Equal(1m, collapse.Card.Novelty);
        Assert.Equal(0.585m, collapse.Card.Score);
        Assert.Equal(0.66m, normal.Card.Score);
        Assert.Equal(0.76m, playOut.Card.Score);
        _output.WriteLine("collapse cards: " + collapse.Line());
        _output.WriteLine("normal cards:   " + normal.Line());
        _output.WriteLine("playOut cards:  " + playOut.Line());
    }

    // â”€â”€ (d) the spine rule â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheFirstAndLastActivityOfTheProgramme_AreNeverSkipped()
    {
        // 02:00: only "turning in" is still live and nobody is in the guest room, so the score is a skip â€” except that
        // turn-in is the LAST activity of the programme, so a Collapse night passes it instead.
        var lateCast = new[] { ("wife", "hallway"), ("husband", "hallway"), ("other", "living-room"), ("guests", "living-room") };
        var late = Decide(DramaGranularity.Collapse, 420, lateCast);
        Assert.Equal("turn-in", late.Card.ActivityId);
        Assert.True(late.Card.Spine);
        Assert.Equal(ArenaVerdict.Pass, late.Card.Verdict);
        Assert.Equal(0m, late.Card.Opportunity);
        Assert.Contains("spine", late.Card.Reason, StringComparison.Ordinal);

        // 19:05: the drinks are the first activity and only the other man and the guests are in the living room. Half the
        // activity's people are there, which scores a skip â€” upgraded to a pass by the rule.
        var earlyCast = new[] { ("wife", "hallway"), ("husband", "hallway"), ("other", "living-room"), ("guests", "living-room") };
        var early = Decide(DramaGranularity.Collapse, 5, earlyCast);
        Assert.Equal("drinks", early.Card.ActivityId);
        Assert.True(early.Card.Spine);
        Assert.Equal(0.5m, early.Card.Opportunity);
        Assert.NotEqual(ArenaVerdict.Skip, early.Card.Verdict);
        Assert.Equal(ArenaVerdict.Pass, early.Card.Verdict);

        // A MIDDLE activity with nobody there skips: nothing but the two ends of the programme is forced.
        var middle = Decide(DramaGranularity.Collapse, 200, new[] { ("wife", "hallway"), ("husband", "hallway"), ("other", "living-room") });
        Assert.Equal("cards", middle.Card.ActivityId);
        Assert.False(middle.Card.Spine);
        Assert.Equal(ArenaVerdict.Skip, middle.Card.Verdict);
        Assert.False(middle.IsMontage);

        // Under Normal the spine is PLAYED, not passed: the design's "Normal plays the spine".
        var normalLate = Decide(DramaGranularity.Normal, 420, lateCast);
        Assert.Equal(ArenaVerdict.Play, normalLate.Card.Verdict);
        Assert.Equal(0, normalLate.MontageMinutes);
    }

    [Fact]
    public void TheSpineIsTheEarliestOpeningAndTheLatestClosing_WindowAcrossMidnight()
    {
        var setup = LoadSetup();
        var activities = Assert.IsAssignableFrom<IReadOnlyList<ActivityArena>>(setup.Activities);
        // D-053 (2026-11-25): the programme gained a 02:00-06:00 window (`late-night`) and a 07:00-09:00 window
        // (`breakfast`), so "first" and "last" are read from the programme's own start (19:00 = 1140) and not from a raw
        // minute-of-day comparison: 120 < 1140 would otherwise call the dead hours "the first activity of the evening".
        Assert.Equal("drinks", ArenaChooser.FirstOf(activities, PartyStartMinute)!.Id);
        Assert.Equal("breakfast", ArenaChooser.LastOf(activities, PartyStartMinute)!.Id);
        // breakfast opens 07:00 and closes 09:00 on the following day: no wrap, close is minute 540.
        Assert.Equal(540, ArenaChooser.EndMinute(ArenaChooser.LastOf(activities, PartyStartMinute)!));
        Assert.True(ArenaChooser.IsSpine(activities, "drinks", PartyStartMinute));
        Assert.True(ArenaChooser.IsSpine(activities, "breakfast", PartyStartMinute));
        // turn-in is no longer the programme's last window: breakfast is, which is what gives the night a horizon.
        Assert.False(ArenaChooser.IsSpine(activities, "turn-in", PartyStartMinute));
        Assert.False(ArenaChooser.IsSpine(activities, "late-night", PartyStartMinute));
        Assert.False(ArenaChooser.IsSpine(activities, "cards", PartyStartMinute));
        Assert.False(ArenaChooser.IsSpine(activities, "hot-tub", PartyStartMinute));
        // Every activity of the pack declares the sentence a pass writes.
        Assert.All(activities, activity => Assert.False(string.IsNullOrWhiteSpace(activity.PassProse)));
    }

    // â”€â”€ (a) the time arithmetic â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void APassJumpsTheClockToTheActivityEnd_AndASkipNeverJumps()
    {
        var cardsCast = new[] { ("husband", "game-room"), ("other", "game-room"), ("guests", "game-room") };

        // 21:45 (clock 165): the cards close at 00:30 (minute 30), which is 165 minutes away.
        var pass = Decide(DramaGranularity.Collapse, 165, cardsCast);
        Assert.Equal(ArenaVerdict.Pass, pass.Card.Verdict);
        Assert.True(pass.IsMontage);
        Assert.Equal(165, pass.MontageMinutes);
        Assert.Equal(165, pass.DecidedAtMinute);
        Assert.Equal(330, pass.ClockEnd);

        // A skip is not a beat: it records the miss and leaves the clock to advance normally. At 22:20 the cards are due
        // and none of their people are in the game room (the husband, the other man and the guests are in the living
        // room), so the activity does not happen.
        var skip = Decide(
            DramaGranularity.Collapse, 200,
            [("husband", "living-room"), ("other", "living-room"), ("guests", "living-room")]);
        Assert.Equal("cards", skip.Card.ActivityId);
        Assert.Equal(0m, skip.Card.Opportunity);
        Assert.Equal(ArenaVerdict.Skip, skip.Card.Verdict);
        Assert.False(skip.IsMontage);
        Assert.Equal(0, skip.MontageMinutes);
        Assert.Equal(200, skip.ClockEnd);

        // A play never jumps: the scene advances by its beats.
        var play = Decide(DramaGranularity.PlayOut, 165, cardsCast);
        Assert.Equal(ArenaVerdict.Play, play.Card.Verdict);
        Assert.Equal(0, play.MontageMinutes);

        // Minutes to close wrap midnight: the drinks (19:00-01:30) at 19:05 are 385 minutes from their close.
        Assert.Equal(385, ArenaChooser.MinutesToClose(Party()[0], 1145));

        // A pass never lands after the last activity's own end: the clock stays inside the programme.
        var lastEnd = ArenaChooser.MinutesToClose(ArenaChooser.LastOf(Party(), PartyStartMinute)!, 1145);
        for (var clock = 5; clock < 480; clock += 5)
        {
            var choice = ArenaChooser.Decide(Input(DramaGranularity.Collapse, clock, cardsCast, []))!;
            Assert.True(
                choice.MontageMinutes <= lastEnd,
                $"a pass at clock {clock} jumped {choice.MontageMinutes} minutes, past the last activity's end ({lastEnd})");
        }
    }

    // â”€â”€ (e) the deviation â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void ADeviationIsAcceptedWhenSomeOfTheActivitysPeopleAreElsewhereTogether_AndJournaledWithItsPlaces()
    {
        // 01:35: the hot tub (22:30-02:00) is the activity due; the wife is AT the tub and the other man is not — the
        // earlier beats' committed movements left him in the den. Half the activity is happening, the missing man is in
        // one place, so the chooser accepts the reroute and journals both places. (The design's shape: "the buffet
        // plays; she is in the garden".)
        var cast = new[] { ("wife", "hot-tub"), ("other", "den"), ("husband", "game-room") };
        var choice = Decide(DramaGranularity.Normal, 395, cast);
        Assert.Equal("hot-tub", choice.Card.ActivityId);
        Assert.Equal(ArenaVerdict.Deviate, choice.Card.Verdict);
        Assert.Equal("hot-tub", choice.Card.From);
        Assert.Equal("den", choice.Card.To);
        Assert.Contains("accepted", choice.Card.Reason, StringComparison.Ordinal);
        // The journal records the activity's OWN opportunity (half its people were there) and the rerouted score.
        Assert.Equal(0.5m, choice.Card.Opportunity);
        Assert.Equal(0.66m, choice.Card.Score);
        // The live-arena list the selector and the commit read now names the den for that activity.
        Assert.Equal("den", ArenaSchedule.LocationIdOf(choice.Arenas, "hot-tub"));
        // The beat plays: a deviate is never a montage.
        Assert.False(choice.IsMontage);
        Assert.Equal(0, choice.MontageMinutes);
        _output.WriteLine("deviate: " + choice.Line() + " â€” " + choice.Card.Reason);
    }

    [Fact]
    public void ADeviationIsRefusedWhenTheMissingPeopleAreScattered_AndTheActivityFallsBackToTheScore()
    {
        // The hot tub's wife is at the tub but the other man is in the game room: the missing man is alone, so there is
        // no group to reroute to and the activity falls through to the score (nobody to play with: it skips).
        var cast = new[] { ("wife", "hot-tub"), ("other", "game-room"), ("husband", "living-room") };
        var choice = Decide(DramaGranularity.Collapse, 395, cast);
        Assert.Equal("hot-tub", choice.Card.ActivityId);
        Assert.NotEqual(ArenaVerdict.Deviate, choice.Card.Verdict);
        Assert.Null(choice.Card.To);
        Assert.Equal(0.5m, choice.Card.Opportunity);
        Assert.Equal(ArenaVerdict.Skip, choice.Card.Verdict);
        Assert.False(choice.IsMontage);

        // An activity NOBODY is at is never a reroute either: it simply did not happen.
        var empty = Decide(DramaGranularity.Normal, 395, [("wife", "den"), ("other", "den"), ("husband", "den")]);
        Assert.Equal("hot-tub", empty.Card.ActivityId);
        Assert.Equal(0m, empty.Card.Opportunity);
        Assert.Equal(ArenaVerdict.Skip, empty.Card.Verdict);
    }

    // â”€â”€ the journal line â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void TheJournalLineNamesTheActivityTheVerdictAndAllFourTerms()
    {
        var choice = Decide(
            DramaGranularity.Collapse, 165,
            [("husband", "game-room"), ("other", "game-room"), ("guests", "game-room")]);
        Assert.Equal("arena cards: pass (fit .2, opp 1, nov 1, pace .3)", choice.Line());
        Assert.Equal(".25", ArenaCard.Term(0.25m));
        Assert.Equal("1", ArenaCard.Term(1m));
        Assert.Equal(".8", ArenaCard.Term(0.8m));
        Assert.Equal("play", ArenaCard.VerdictLabel(ArenaVerdict.Play));
        Assert.Equal("skip", ArenaCard.VerdictLabel(ArenaVerdict.Skip));
        Assert.Equal("deviate", ArenaCard.VerdictLabel(ArenaVerdict.Deviate));
    }

    [Fact]
    public void NoveltyDropsWhenAnActivityHasAlreadyBeenJudged_AndASkippedActivityIsNotReJudged()
    {
        var cast = new[] { ("husband", "game-room"), ("other", "game-room"), ("guests", "game-room") };
        var fresh = Decide(DramaGranularity.Collapse, 165, cast);
        var played = Decide(DramaGranularity.Collapse, 165, cast, ("cards", ArenaVerdict.Play));
        var passed = Decide(DramaGranularity.Collapse, 165, cast, ("cards", ArenaVerdict.Pass));
        Assert.Equal(1m, fresh.Card.Novelty);
        Assert.Equal(0.8m, played.Card.Novelty);
        Assert.Equal(0.5m, passed.Card.Novelty);
        Assert.True(fresh.Card.Score > played.Card.Score && played.Card.Score > passed.Card.Score);
        Assert.True(fresh.Card.FirstTime);
        Assert.False(played.Card.FirstTime);

        // A skipped activity is not judged again beat after beat: it is off the night's menu, and when it was the only
        // activity live the chooser has nothing to decide (the beat plays normally).
        Assert.Equal(
            "drinks",
            Decide(DramaGranularity.Collapse, 5, cast, ("cards", ArenaVerdict.Skip)).Card.ActivityId);
        var onlyCard = new ArenaChoiceInput(
            Party(),
            ArenaSchedule.LiveAt(Party(), 100),
            100,
            PartyStartMinute,
            400,
            DramaGranularity.Collapse,
            [DramaFixtures.Agent("wife", "wife", location: "hallway")],
            DeclaredPlaces,
            [],
            new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal),
            new SortedDictionary<string, ArenaVerdict>(StringComparer.Ordinal)
            {
                ["hot-tub"] = ArenaVerdict.Skip,
                ["turn-in"] = ArenaVerdict.Skip,
            });
        Assert.Null(ArenaChooser.Decide(onlyCard));
    }

    [Fact]
    public void TheNightOpensOnAScene_SoTheFirstDecisionIsAlwaysPlayed()
    {
        // At 19:05 the drinks are spine and Collapse would pass them, but the night has not opened yet: the first
        // ordinary beat is played, which is what keeps the arrival beat (and the gather it makes) on the page.
        var cast = new[] { ("wife", "hallway"), ("husband", "hallway"), ("other", "living-room"), ("guests", "living-room") };
        var opened = Decide(DramaGranularity.Collapse, 5, cast);
        var first = Decide(DramaGranularity.Collapse, 5, cast, nightNotYetOpened: true);
        Assert.Equal(ArenaVerdict.Pass, opened.Card.Verdict);
        Assert.Equal(ArenaVerdict.Play, first.Card.Verdict);
        Assert.Contains("the night opens", first.Card.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingIsJudgedWhenTheScenarioDeclaresNoSchedule()
    {
        var input = new ArenaChoiceInput(
            [],
            [],
            1200,
            PartyStartMinute,
            60,
            DramaGranularity.Normal,
            [DramaFixtures.Agent("wife", "wife")],
            DeclaredPlaces,
            [],
            new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal),
            new SortedDictionary<string, ArenaVerdict>(StringComparer.Ordinal));
        Assert.Null(ArenaChooser.Decide(input));
    }

    // â”€â”€ (a)(b) the real night: the montage step, its facts and its clock â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task LevelProofA_APassCommitsOneSentence_OneOrTwoFacts_AndTheClockJump()
    {
        // SPARK PRESENCE FIX (2026-11-24): theme sparks can ignite before the gather now, which lengthens a Collapse
        // night's played prefix; the first montage can land after beat 10. The proof is the montage, not its index, so
        // the window is widened rather than the assertion weakened.
        await using var night = await PlayNightAsync(DramaGranularity.Collapse, maxBeats: 40, stopAtFirstMontage: true);
        var montage = night.Steps.Single(step => step.Kind == DramaStepKind.Montage);
        var card = night.Cards[montage.StepIndex];
        Assert.Equal(ArenaVerdict.Pass, card.Verdict);

        // ONE sentence: the authored fragment, and exactly one sentence terminator.
        Assert.False(string.IsNullOrWhiteSpace(card.Prose));
        var prose = card.Prose!;
        Assert.Equal(1, prose.Count(character => character is '.' or '!' or '?'));
        Assert.DoesNotContain("\n", prose, StringComparison.Ordinal);

        // The clock jumps to the activity's end: from the minute the chooser decided, the step spans the activity's
        // remaining window (plus the minute-to-minute advance the beat had already taken).
        Assert.NotNull(montage.ClockStart);
        Assert.NotNull(montage.ClockEnd);
        Assert.Equal(card.MinutesToClose, montage.ClockEnd!.Value - night.DecidedAtMinute(montage.StepIndex));
        Assert.True(
            montage.ClockEnd.Value > montage.ClockStart.Value + 60,
            $"the montage only advanced {montage.ClockEnd.Value - montage.ClockStart.Value} minutes");

        // ONE OR TWO facts, and they are the pass's own:
        var facts = night.FactsAfter(montage.StepIndex);
        Assert.InRange(facts.Count, 1, 2);
        Assert.Contains(facts, fact => fact.FactTypeId == ArenaMontage.PassedFactType);
        if (facts.Count == 2)
        {
            Assert.Contains(facts, fact => fact.FactTypeId == ArenaMontage.JoinedActivityFactType);
        }

        // It rendered nothing: a pass is a sentence, not a scene.
        Assert.Null(montage.RendersJson);
        Assert.NotNull(montage.PlanJson);

        // ... and the WORKSPACE transcript shows the sentence: the reader sees the montage where a scene would have been.
        var head = await night.Replayer.ReplayToAsync(night.SessionId, night.Steps[^1].StepIndex);
        var transcript = DramaTranscriptBuilder.Build(night.Steps, head.State, LoadTimeframe("timeframe.the-party"));
        var narrative = transcript.Single(line => line.Entry is not null && line.Entry.Id == $"{montage.StepIndex}:narrative");
        Assert.Equal(prose, narrative.Entry!.Segments[0].Text);
        Assert.Equal(TranscriptEntryKind.Narrative, narrative.Entry.Kind);
        _output.WriteLine(
            $"montage step {montage.StepIndex}: {card.Line()} clock {montage.ClockStart}..{montage.ClockEnd}; "
            + $"facts {string.Join(",", facts.Select(fact => fact.FactTypeId))}");
        _output.WriteLine("pass prose: " + prose);
    }

    [Fact]
    public async Task LevelProofB_ASkipProducesNoScene_AndRecordsTheMiss()
    {
        await using var night = await PlayNightAsync(DramaGranularity.Collapse, maxBeats: 10, stopAtFirstSkip: true);
        var step = night.Steps.Single(candidate =>
            night.Cards.TryGetValue(candidate.StepIndex, out var card) && card.Verdict == ArenaVerdict.Skip);
        var card = night.Cards[step.StepIndex];
        Assert.Equal(ArenaVerdict.Skip, card.Verdict);
        Assert.Null(card.Prose);

        // A skip is a decision about an activity, never a beat burned: the step itself played normally (a Moment, with
        // prose of its own), and the clock did NOT jump to the skipped activity's end.
        Assert.NotEqual(DramaStepKind.Montage, step.Kind);
        Assert.True(
            step.ClockEnd - step.ClockStart <= 60,
            $"a skip advanced {step.ClockEnd - step.ClockStart} minutes: a skip is not a montage");
        Assert.NotEqual(night.DecidedAtMinute(step.StepIndex) + card.MinutesToClose, step.ClockEnd);

        // The miss is recorded, once, as its own fact.
        var facts = night.FactsAfter(step.StepIndex);
        Assert.Contains(facts, fact => fact.FactTypeId == ArenaMontage.SkippedFactType);
        Assert.DoesNotContain(facts, fact => fact.FactTypeId == ArenaMontage.PassedFactType);
        _output.WriteLine($"skip step {step.StepIndex}: {card.Line()} â€” {card.Reason}");
    }

    // â”€â”€ (c) Collapse versus PlayOut â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task LevelProofC_TheSameNightUnderCollapseAndPlayOut_DiffersInPlayedPassedAndTotalBeats()
    {
        // The same session, the same seed, the same content: only the pacing changes. Collapse runs a short night; PlayOut
        // is allowed a generous beat budget so "far fewer beats" is measured against a night that actually gets to 03:00.
        await using var collapse = await PlayNightAsync(DramaGranularity.Collapse, maxBeats: 40);
        await using var playOut = await PlayNightAsync(DramaGranularity.PlayOut, maxBeats: 200);

        var collapsePassed = collapse.Cards.Values.Count(card => card.Verdict == ArenaVerdict.Pass);
        var playOutPassed = playOut.Cards.Values.Count(card => card.Verdict == ArenaVerdict.Pass);
        var collapsePlayed = collapse.Cards.Values.Count(card => card.Verdict is ArenaVerdict.Play or ArenaVerdict.Deviate);
        var playOutPlayed = playOut.Cards.Values.Count(card => card.Verdict is ArenaVerdict.Play or ArenaVerdict.Deviate);

        _output.WriteLine(
            $"collapse: {collapse.Steps.Count} committed beats, played {collapsePlayed}, passed {collapsePassed}, "
            + $"clock end {collapse.EndClock}");
        _output.WriteLine(
            $"playout:  {playOut.Steps.Count} committed beats, played {playOutPlayed}, passed {playOutPassed}, "
            + $"clock end {playOut.EndClock}");

        Assert.True(collapsePassed > playOutPassed, "Collapse must pass more activities than PlayOut");
        Assert.True(playOutPlayed > collapsePlayed, "PlayOut must play more activities than Collapse");
        Assert.True(
            collapse.Steps.Count * 2 < playOut.Steps.Count,
            $"a Collapse night took {collapse.Steps.Count} beats and a PlayOut night {playOut.Steps.Count}");
        Assert.True(collapse.EndClock >= 480, $"the Collapse night stopped at clock {collapse.EndClock}");
        Assert.True(playOut.EndClock >= 480, $"the PlayOut night stopped at clock {playOut.EndClock}");

        // The spine rule held on both nights: neither ever skipped the first or the last activity.
        Assert.DoesNotContain(collapse.Cards.Values, card => card.Spine && card.Verdict == ArenaVerdict.Skip);
        Assert.DoesNotContain(playOut.Cards.Values, card => card.Spine && card.Verdict == ArenaVerdict.Skip);
    }

    // â”€â”€ (f) the journal round-trips â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task LevelProofF_TheJournalRoundTrips_AndReplayUsesTheVerdict()
    {
        // SPARK PRESENCE FIX (2026-11-24): see LevelProofA; the montage is the proof, so the window is widened.
        await using var night = await PlayNightAsync(DramaGranularity.Collapse, maxBeats: 40, stopAtFirstMontage: true);
        var montage = night.Steps.Single(step => step.Kind == DramaStepKind.Montage);

        // The verdict is IN the journal, not re-derivable: the plan's card carries the verdict, its four terms and the
        // sentence it committed.
        Assert.NotNull(montage.PlanJson);
        using var document = JsonDocument.Parse(montage.PlanJson!);
        var choice = document.RootElement.GetProperty("arenaChoice");
        var card = choice.GetProperty("card");
        Assert.Equal("Pass", card.GetProperty("verdict").GetString());
        Assert.False(card.GetProperty("storyFit").GetDecimal() < 0m);
        Assert.False(string.IsNullOrWhiteSpace(card.GetProperty("prose").GetString()));
        // The jump is journaled: the montage's minutes are the step's own ClockEnd minus the minute it was decided at.
        Assert.Equal(
            montage.ClockEnd!.Value - night.DecidedAtMinute(montage.StepIndex),
            (int)choice.GetProperty("montageMinutes").GetDecimal());

        // Replay to the montage step reproduces its committed state hash from the journal alone.
        var replay = await night.Replayer.ReplayToAsync(night.SessionId, montage.StepIndex);
        Assert.Equal(montage.StateHashAfter, replay.StateHash);
        Assert.Contains(replay.State.Facts, fact => fact.FactTypeId == ArenaMontage.PassedFactType);

        // Replaying the whole night is stable: the same hash as the last committed step.
        var whole = await night.Replayer.ReplayToAsync(night.SessionId, night.Steps[^1].StepIndex);
        Assert.Equal(night.Steps[^1].StateHashAfter, whole.StateHash);

        // A montage has no prose to retry: the retry path refuses it by name instead of re-running the chooser.
        var refused = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => night.Service.RetryProseAsync(night.SessionId, montage.StepIndex));
        Assert.Equal("DRAMA-CFG-002", refused.Code);
    }

    // â”€â”€ the fixture: one real-pack night under a granularity â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private sealed record Night(
        string SessionId,
        IReadOnlyList<DramaStepRecord> Steps,
        IReadOnlyDictionary<int, ArenaCard> Cards,
        IReadOnlyDictionary<int, IReadOnlyList<Fact>> FactsByStep,
        IReadOnlyDictionary<int, int> DecidedAt,
        int EndClock,
        DramaReplayer Replayer,
        IDramaSessionService Service,
        DramaTestDb Db) : IAsyncDisposable
    {
        public IReadOnlyList<Fact> FactsAfter(int stepIndex)
            => FactsByStep.TryGetValue(stepIndex, out var facts) ? facts : [];

        /// <summary>The minute the chooser decided at for one step (the plan's journaled <c>decidedAtMinute</c>).</summary>
        public int DecidedAtMinute(int stepIndex) => DecidedAt[stepIndex];

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private async Task<Night> PlayNightAsync(
        DramaGranularity granularity,
        int maxBeats,
        bool stopAtFirstMontage = false,
        bool stopAtFirstSkip = false)
    {
        // The database outlives this method: the returned Night is disposed by the test, so replay and the retry guard
        // can still read the journal the night wrote.
        var db = await DramaTestDb.CreateAsync();
        try
        {
            return await PlayNightCoreAsync(db, granularity, maxBeats, stopAtFirstMontage, stopAtFirstSkip);
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private async Task<Night> PlayNightCoreAsync(
        DramaTestDb db,
        DramaGranularity granularity,
        int maxBeats,
        bool stopAtFirstMontage,
        bool stopAtFirstSkip)
    {
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(Path.Combine(TestRepositoryRoot.Find(), "content", "drama"));

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            tendencies: [],
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false,
            presetOverrides: null);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, Seed);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId, granularity));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        var stop = false;
        for (var beat = 0; beat < maxBeats && !stop; beat++)
        {
            var committed = await CommittedAsync(db, created.SessionId);
            if (committed.Count > 0 && (committed[^1].ClockEnd ?? 0) >= 480)
            {
                break;
            }

            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId, granularity));
            Assert.True(step.Status == DramaStepStatus.Committed, $"beat {beat}: {step.FailureCode}: {step.FailureMessage}");

            var latest = (await CommittedAsync(db, created.SessionId))[^1];
            var card = ReadCard(latest);
            if ((stopAtFirstMontage && latest.Kind == DramaStepKind.Montage)
                || (stopAtFirstSkip && card is { Verdict: ArenaVerdict.Skip }))
            {
                stop = true;
            }
        }

        var steps = await CommittedAsync(db, created.SessionId);
        var cards = new SortedDictionary<int, ArenaCard>();
        var factsByStep = new SortedDictionary<int, IReadOnlyList<Fact>>();
        var decidedAt = new SortedDictionary<int, int>();
        foreach (var step in steps)
        {
            var choice = ReadChoice(step);
            if (choice is not null)
            {
                cards[step.StepIndex] = choice.Value.Card;
                decidedAt[step.StepIndex] = choice.Value.DecidedAtMinute;
            }

            factsByStep[step.StepIndex] = FactsOf(step);
        }

        var night = new Night(
            created.SessionId,
            steps,
            cards,
            factsByStep,
            decidedAt,
            steps[^1].ClockEnd ?? 0,
            harness.Replayer,
            harness.Service,
            db);
        foreach (var step in steps)
        {
            _output.WriteLine(
                $"step {step.StepIndex} {step.Kind} clock {step.ClockStart}..{step.ClockEnd}"
                + (cards.TryGetValue(step.StepIndex, out var card) ? " | " + card.Line() : string.Empty));
        }

        return night;
    }

    private static (ArenaCard Card, int DecidedAtMinute)? ReadChoice(DramaStepRecord step)
    {
        if (string.IsNullOrWhiteSpace(step.PlanJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(step.PlanJson);
        if (!document.RootElement.TryGetProperty("arenaChoice", out var choice)
            || choice.ValueKind != JsonValueKind.Object
            || !choice.TryGetProperty("card", out var card)
            || card.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var parsed = card.Deserialize<ArenaCard>(DramaJson.Options);
        if (parsed is null)
        {
            return null;
        }

        return (parsed, choice.TryGetProperty("decidedAtMinute", out var decided)
            ? (int)decided.GetDecimal()
            : 0);
    }

    private static ArenaCard? ReadCard(DramaStepRecord step) => ReadChoice(step)?.Card;

    private static async Task<IReadOnlyList<DramaStepRecord>> CommittedAsync(DramaTestDb db, string sessionId)
        => (await db.Journal.LoadStepsAsync(sessionId))
            .Where(step => step.Status == DramaStepStatus.Committed)
            .OrderBy(step => step.StepIndex)
            .ToList();

    private static IReadOnlyList<Fact> FactsOf(DramaStepRecord step)
    {
        if (string.IsNullOrWhiteSpace(step.FactsJson))
        {
            return [];
        }

        var facts = JsonSerializer.Deserialize<List<Fact>>(step.FactsJson, DramaJson.Options);
        return facts ?? [];
    }

    // â”€â”€ pure-fixture helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static ActivityArena[] Party() =>
    [
        Arena("drinks", "living-room", 1140, 90, ["wife", "husband", "other", "guests"], 0.9m),
        Arena("terrace", "garden", 1200, 60, ["wife", "other", "guests"], 0.7m),
        Arena("buffet", "kitchen", 1230, 1290, ["guests", "wife"], 0.6m),
        Arena("cards", "game-room", 1290, 30, ["husband", "other", "guests"], 0.8m),
        Arena("hot-tub", "hot-tub", 1350, 120, ["wife", "other"], 0.8m),
        Arena("turn-in", "guest-room", 1380, 180, ["husband", "wife"], 0.4m),
    ];

    private static ActivityArena Arena(
        string id,
        string location,
        int open,
        int close,
        IReadOnlyList<string> roles,
        decimal draw)
        => new(
            id,
            id,
            location,
            open,
            close,
            roles,
            ["social"],
            draw,
            "The " + id + " came and went while the evening went on around it.");

    private static ArenaChoice Decide(
        DramaGranularity granularity,
        int clockMinute,
        (string Role, string Place)[] cast,
        params (string Activity, ArenaVerdict Verdict)[] prior)
    {
        var choice = ArenaChooser.Decide(Input(granularity, clockMinute, cast, prior));
        Assert.NotNull(choice);
        return choice!;
    }

    private static ArenaChoice Decide(
        DramaGranularity granularity,
        int clockMinute,
        (string Role, string Place)[] cast,
        bool nightNotYetOpened)
    {
        var input = Input(granularity, clockMinute, cast, []) with { NightNotYetOpened = nightNotYetOpened };
        var choice = ArenaChooser.Decide(input);
        Assert.NotNull(choice);
        return choice!;
    }

    private static ArenaChoiceInput Input(
        DramaGranularity granularity,
        int clockMinute,
        (string Role, string Place)[] cast,
        (string Activity, ArenaVerdict Verdict)[] prior)
    {
        var activities = Party();
        var minuteOfDay = (1140 + clockMinute) % 1440;
        var agents = new List<AgentRuntime>();
        foreach (var (role, place) in cast)
        {
            if (string.Equals(role, "guests", StringComparison.Ordinal))
            {
                agents.Add(DramaFixtures.Agent("guest-1", "background", location: place));
                agents.Add(DramaFixtures.Agent("guest-2", "background", location: place));
                continue;
            }

            agents.Add(DramaFixtures.Agent(role, role, location: place));
        }

        var priors = new SortedDictionary<string, ArenaVerdict>(StringComparer.Ordinal);
        foreach (var (activity, verdict) in prior)
        {
            priors[activity] = verdict;
        }

        return new ArenaChoiceInput(
            activities,
            ArenaSchedule.LiveAt(activities, minuteOfDay),
            minuteOfDay,
            PartyStartMinute,
            clockMinute,
            granularity,
            agents,
            DeclaredPlaces,
            [],
            new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal),
            priors);
    }

    private static ScenarioSetup LoadSetup()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", ScenarioId + ".md")));
        return Assert.IsType<ScenarioSetup>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static TimeframeProfile LoadTimeframe(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "TimeframeProfile", entryId + ".md")));
        return Assert.IsType<TimeframeProfile>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
