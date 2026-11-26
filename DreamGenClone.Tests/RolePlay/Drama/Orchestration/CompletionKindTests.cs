using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// ARCHITECTURE-V2 section 11.12: an arc that settles into a basin schedules the closing (the state-driven primary
/// trigger), and the closing step is what makes the session <c>Completed</c>. A span that ends with no arc at all
/// schedules the recognizer's declared unnamed closing instead of failing. A closing storylet picked as an ordinary
/// Moment does not complete the session. The closing beat gets the landing direction; a Moment does not.
/// </summary>
public sealed class CompletionKindTests
{
    private const string RenderText = "<public>She holds his gaze across the table and says nothing at all.</public>";
    private const string CloseText = "The room holds its breath while the moment settles between them.";
    private const string VerifierPass = "{\"violations\":[]}";
    private const string ExtractionEmpty = "{\"facts\":[]}";
    private const string ClosingId = "closing.arc.affair.hidden-ongoing";
    private const string UnnamedClosingId = "closing.arc.affair.unnamed";
    private const string BasinKey = "arc.affair:hidden-ongoing";

    [Fact]
    public async Task ArcInBasin_OffersTheEnding_KeepsRunning_AndTakingItPlaysTheClosing()
    {
        // ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a terminal basin schedules nothing. The head is step 1 (the
        // prologue), so six ordinary beats are steps 2-7; at step 7 the ending is OFFERED on the step result and the
        // session keeps Running. Only the operator's take plays the closing and completes the session.
        const int moments = CompletionCheck.MinimumBeatsBeforeClosing - 1;
        var responses = new List<string>();
        // Six ordinary beats, the taken closing, and the one beat played after the resume.
        for (var beat = 0; beat < moments + 2; beat++)
        {
            responses.AddRange([RenderText, VerifierPass, ExtractionEmpty, CloseText]);
        }

        await using var harness = await DramaStepHarness.CreateWithStateAndRecognizersAsync(
            maxRepairs: 0,
            [RepeatingBeat(), Closing()],
            [Recognizer()],
            HeadWithArcInBasin(),
            responses.ToArray());

        DramaStepResult? offer = null;
        for (var beat = 0; beat < moments; beat++)
        {
            var moment = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

            Assert.True(
                moment.Status == DramaStepStatus.Committed,
                $"{moment.FailureCode}: {moment.FailureMessage}");
            Assert.Equal(DramaStepKind.Moment, moment.Kind);
            Assert.False(moment.SessionCompleted);

            var head = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, moment.StepIndex);
            if (beat < moments - 1)
            {
                // Before the guard: no offer, no schedule.
                Assert.Null(head.State.Completion);
                Assert.Null(moment.EndingAvailable);
            }
            else
            {
                // The sixth ordinary beat lands on step 7: the terminal basin OFFERS the closing, at the last beat.
                offer = moment;
            }
        }

        Assert.NotNull(offer);
        Assert.Equal(ClosingId, offer!.EndingAvailable!.ClosingStoryletId);
        Assert.Contains("terminal basin", offer.EndingAvailable.Reason, StringComparison.Ordinal);
        Assert.False(offer.SessionCompleted);

        // (a) The offer schedules nothing and the session is still in play: no Closing step exists yet.
        var atOffer = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, offer.StepIndex);
        Assert.Null(atOffer.State.Completion);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(DramaSessionStatus.Running, session!.Status);
        Assert.Null(session.CompletionJson);
        Assert.Equal(offer.StepIndex, session.HeadStepIndex);
        Assert.DoesNotContain(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId),
            step => step.Kind == DramaStepKind.Closing);

        // The offer is a journaled event, not a silent value.
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaEndingAvailable");

        // (b) The operator takes the ending: the chosen closing plays as one Closing step and completes the session.
        var closing = await harness.Orchestrator.EndSessionAsync(DramaStepHarness.SessionId);

        Assert.True(
            closing.Status == DramaStepStatus.Committed,
            $"{closing.FailureCode}: {closing.FailureMessage}");
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.True(closing.SessionCompleted);
        Assert.Equal(offer.StepIndex + 1, closing.StepIndex);
        Assert.Null(closing.EndingAvailable);
        // The closing is an epilogue: it does not advance the clock.
        Assert.Equal(
            await ClockOfAsync(harness, closing.StepIndex - 1),
            await ClockOfAsync(harness, closing.StepIndex));

        var completed = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, closing.StepIndex);
        Assert.Equal(ClosingId, completed.State.Completion!.ClosingStoryletId);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaEndingTaken");

        // (c) A completed session can be resumed: Running again, completion record cleared, facts/state intact, and the
        // next beat plays (it is an ordinary Moment, never a second closing) from the next step.
        var resumed = await harness.Orchestrator.ResumeAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaSessionStatus.Running, resumed.Status);
        Assert.Null(resumed.CompletionJson);
        Assert.Equal(closing.StepIndex, resumed.HeadStepIndex);
        Assert.Equal(closing.StateHashAfter, resumed.HeadStateHash);
        // The journal (including the committed closing beat) is untouched: it still replays to the same hash.
        var afterResume = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, closing.StepIndex);
        Assert.Equal(closing.StateHashAfter, afterResume.StateHash);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaSessionResumed");

        var next = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            next.Status == DramaStepStatus.Committed,
            $"{next.FailureCode}: {next.FailureMessage}");
        Assert.Equal(DramaStepKind.Moment, next.Kind);
        Assert.False(next.SessionCompleted);
        Assert.Equal(closing.StepIndex + 1, next.StepIndex);
        // The arcs still rest in the terminal basin, so the night is offered its ending again - and keeps running.
        Assert.Equal(ClosingId, next.EndingAvailable!.ClosingStoryletId);

        var afterNext = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, next.StepIndex);
        Assert.Null(afterNext.State.Completion);
        Assert.Single(afterNext.State.Arcs, arc => arc.RecognizerId == "arc.affair");
    }

    [Fact]
    public async Task SpanEndWithNoArc_SchedulesTheUnnamedClosingAndCompletes()
    {
        // The clock is just short of the span: the next ordinary beat reaches the end, and there is no arc instance at
        // all (the empty `$.arcs` shape of a session whose prose never produced a milestone fact).
        var head = DramaFixtures.State(
            agents: Agents(),
            arcs: [],
            clockMinute: 890,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAndRecognizersAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk(), UnnamedClosing()],
            [Recognizer()],
            head,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var moment = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            moment.Status == DramaStepStatus.Committed,
            $"{moment.FailureCode}: {moment.FailureMessage}");
        Assert.Equal(DramaStepKind.Moment, moment.Kind);
        Assert.False(moment.SessionCompleted);

        var scheduled = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, moment.StepIndex);
        Assert.True(scheduled.State.Clock.Minute >= 900);
        Assert.NotNull(scheduled.State.Completion);
        Assert.Equal(UnnamedClosingId, scheduled.State.Completion!.ClosingStoryletId);
        Assert.Contains(
            scheduled.State.Completion.Basins,
            pair => pair.Key == "arc.affair" && pair.Value == "unnamed");

        var closing = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            closing.Status == DramaStepStatus.Committed,
            $"{closing.FailureCode}: {closing.FailureMessage}");
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.True(closing.SessionCompleted);

        // The closing step's state hash verifies through the journal replay.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, closing.StepIndex);
        Assert.Equal(closing.StateHashAfter, replay.StateHash);
        Assert.NotNull(replay.State.Completion);
        Assert.Equal(UnnamedClosingId, replay.State.Completion!.ClosingStoryletId);
    }

    /// <summary>
    /// ENDINGS ARE OFFERED, NOT FORCED, level proof (e): the closing id is computed at the moment the ending is TAKEN,
    /// over the current reached basins and with the existing preference rule. Two terminal basins are reached (a
    /// coverage tie); the live dominant theme's arc wins even though the other closing has the lower entry id.
    /// </summary>
    [Fact]
    public async Task TakingTheEnding_PicksTheThemePreferredClosingOverTheLowerId()
    {
        const int moments = CompletionCheck.MinimumBeatsBeforeClosing - 1;
        var responses = new List<string>();
        for (var beat = 0; beat < moments; beat++)
        {
            responses.AddRange([RenderText, VerifierPass, ExtractionEmpty, CloseText]);
        }

        // No position on either closing: the take itself needs no model call, so the assertion is about the RULE.
        await using var harness = await DramaStepHarness.CreateWithStateAndRecognizersAsync(
            maxRepairs: 0,
            [RepeatingBeat(), AffairClosing(), DiscoveryClosing()],
            [AffairRecognizer(), DiscoveryRecognizer()],
            HeadWithTwoTerminalBasins(),
            responses.ToArray());

        for (var beat = 0; beat < moments; beat++)
        {
            var moment = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
            Assert.True(
                moment.Status == DramaStepStatus.Committed,
                $"{moment.FailureCode}: {moment.FailureMessage}");

            // Before the guard the endings are not offered; the observation at the offer itself is pinned above.
            if (beat < moments - 1)
            {
                Assert.Null(moment.EndingAvailable);
            }
        }

        // The offer names the theme-preferred closing (both arcs are tied on coverage; the dominant discovery arc wins).
        var head = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, moments + 1);
        Assert.Null(head.State.Completion);

        var closing = await harness.Orchestrator.EndSessionAsync(DramaStepHarness.SessionId);

        Assert.True(
            closing.Status == DramaStepStatus.Committed,
            $"{closing.FailureCode}: {closing.FailureMessage}");
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.True(closing.SessionCompleted);

        var completed = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, closing.StepIndex);
        Assert.Equal(DiscoveryClosingId, completed.State.Completion!.ClosingStoryletId);
        Assert.DoesNotContain(AffairClosingId, completed.State.Completion.ClosingStoryletId, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TimelineEnd_StillProducesAClosingStepWithTheLandingDirection()
    {
        var head = DramaFixtures.State(
            agents: Agents(),
            arcs: [ArcInBasin()],
            clockMinute: 900,
            stepIndex: 1,
            completion: new Completion(
                new SortedDictionary<string, string>(StringComparer.Ordinal) { [InstanceId] = "hidden-ongoing" },
                ClosingId));

        await using var harness = await DramaStepHarness.CreateWithStateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk(), Closing()],
            head,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        Assert.Equal(DramaStepKind.Closing, result.Kind);
        Assert.True(result.SessionCompleted);

        var scene = harness.Completion.Requests
            .Last(request => request.System.Contains("single scene that everyone present", StringComparison.Ordinal));
        Assert.Contains(DramaScenePromptBuilder.ClosingLandingDirection, scene.System, StringComparison.Ordinal);
        Assert.Contains("LAND THE NIGHT", scene.System, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PlayingAClosingBeatAsAMoment_DoesNotSetCompletion()
    {
        // No arc rests in a basin and the timeline has not ended, so nothing schedules this closing; the operator picked
        // it as an ordinary Moment. Playing it must not end the night.
        await using var harness = await DramaStepHarness.CreateWithStateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk(), Closing()],
            DramaFixtures.State(agents: Agents(), arcs: [], clockMinute: 0, stepIndex: 1),
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            DramaStepHarness.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: ClosingId));

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");
        Assert.Equal(DramaStepKind.Moment, result.Kind);
        Assert.False(result.SessionCompleted);

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, result.StepIndex);
        Assert.Null(replay.State.Completion);

        var scene = harness.Completion.Requests
            .Last(request => request.System.Contains("single scene that everyone present", StringComparison.Ordinal));
        Assert.DoesNotContain(DramaScenePromptBuilder.ClosingLandingDirection, scene.System, StringComparison.Ordinal);
    }

    private static async Task<int> ClockOfAsync(DramaStepHarness harness, int stepIndex)
        => (await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, stepIndex)).State.Clock.Minute;

    private const string InstanceId = "arc.affair:husband=ken|other=dean|wife=becky";

    private static DramaState HeadWithArcInBasin()
        => DramaFixtures.State(
            agents: Agents(),
            arcs: [ArcInBasin()],
            clockMinute: 0,
            stepIndex: 1);

    private static ArcInstance ArcInBasin()
        => new(
            InstanceId,
            "arc.affair",
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            "hidden-ongoing");

    private static IReadOnlyList<AgentRuntime> Agents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", characterDefinitionId: "char.ken"),
        ];

    /// <summary>An ordinary beat with no cooldown, so the guard test can play the same beat seven times.</summary>
    private static StoryletEntry RepeatingBeat()
        => DramaFixtures.MakeStorylet(
            "party.repeating-beat",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10",
            effects: ["add(agent(wife).need.attention, 5)"],
            cooldown: new StoryletCooldown(0, null, new StoryletScope()));

    /// <summary>Keeps the existing arc instance and its hidden-ongoing basin across a commit; no milestones fire.</summary>
    private static ArcRecognizerEntry Recognizer()
        => DramaFixtures.MakeRecognizer(
            "arc.affair",
            roles:
            [
                new ArcRole("wife", "true"),
                new ArcRole("other", "true"),
                new ArcRole("husband", "true"),
            ],
            milestones: [],
            basins:
            [
                new Basin("hidden-ongoing", "Hidden ongoing affair", "ending.hidden-ongoing", "true", ["closing:hidden-ongoing"]),
                new Basin("fling-ended", "A fling that ends", "ending.fling-ended", "false", ["closing:fling-ended"]),
            ],
            unnamed: new UnnamedBasin("nothing happened", ["closing:unnamed"]));

    private static StoryletEntry Closing()
        => DramaFixtures.MakeStorylet(
            ClosingId,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing", "closing:hidden-ongoing"],
            roles: [DramaFixtures.Role("wife")],
            closesBasins: [BasinKey]);

    private static StoryletEntry UnnamedClosing()
        => DramaFixtures.MakeStorylet(
            UnnamedClosingId,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing", "closing:unnamed"],
            roles: [DramaFixtures.Role("wife")],
            closesBasins: ["arc.affair:unnamed"]);

    // ----- ENDINGS ARE OFFERED, NOT FORCED: the take-time preference proof --------------------------------

    private const string AffairClosingId = "closing.arc.affair.fling-ended";
    private const string DiscoveryClosingId = "closing.arc.discovery.confronted";

    /// <summary>
    /// Two terminal basins reached (a coverage tie) and the discovery theme live and dominant. The affair closing has the
    /// lower entry id, so a take that ignored the theme would pick it; the preference rule must pick discovery.
    /// </summary>
    private static DramaState HeadWithTwoTerminalBasins()
        => DramaFixtures.State(
            agents: Agents(),
            arcs:
            [
                new ArcInstance(
                    "arc.affair:husband=ken|other=dean|wife=becky",
                    "arc.affair",
                    Bindings(),
                    1,
                    new SortedDictionary<string, string>(StringComparer.Ordinal),
                    "fling-ended"),
                new ArcInstance(
                    "arc.discovery:husband=ken|other=dean|wife=becky",
                    "arc.discovery",
                    Bindings(),
                    1,
                    new SortedDictionary<string, string>(StringComparer.Ordinal),
                    "confronted"),
            ],
            facts: [ThemeIgnited("public-facade", "dominant", 1)],
            clockMinute: 0,
            stepIndex: 1);

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static Fact ThemeIgnited(string theme, string slot, int step)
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

    /// <summary>Keeps the affair instance in its <c>fling-ended</c> terminal basin across a commit.</summary>
    private static ArcRecognizerEntry AffairRecognizer()
        => DramaFixtures.MakeRecognizer(
            "arc.affair",
            roles:
            [
                new ArcRole("wife", "true"),
                new ArcRole("other", "true"),
                new ArcRole("husband", "true"),
            ],
            milestones: [],
            basins:
            [
                new Basin("fling-ended", "A fling that ends", "ending.fling-ended", "true", ["closing:fling-ended"]),
                new Basin("feelings", "Feelings", "ending.feelings", "false", ["closing:feelings"]),
            ],
            unnamed: new UnnamedBasin("nothing happened", ["closing:unnamed"]));

    /// <summary>Keeps the discovery instance in its <c>confronted</c> terminal basin across a commit.</summary>
    private static ArcRecognizerEntry DiscoveryRecognizer()
        => DramaFixtures.MakeRecognizer(
            "arc.discovery",
            roles:
            [
                new ArcRole("wife", "true"),
                new ArcRole("other", "true"),
                new ArcRole("husband", "true"),
            ],
            milestones: [],
            basins:
            [
                new Basin("confronted", "Confronted", "ending.confronted", "true", ["closing:confronted"]),
                new Basin("pretends", "Pretends", "ending.pretends", "false", ["closing:pretends"]),
            ],
            unnamed: new UnnamedBasin("nothing happened", ["closing:unnamed"]));

    private static StoryletEntry AffairClosing()
        => DramaFixtures.MakeStorylet(
            AffairClosingId,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            roles: [DramaFixtures.Role("wife", renders: false)],
            closesBasins: ["arc.affair:fling-ended"]);

    private static StoryletEntry DiscoveryClosing()
        => DramaFixtures.MakeStorylet(
            DiscoveryClosingId,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            roles: [DramaFixtures.Role("wife", renders: false)],
            closesBasins: ["arc.discovery:confronted"]);
}
