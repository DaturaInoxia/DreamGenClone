using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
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
    public async Task ArcInBasin_SchedulesTheClosing_AndTheClosingStepCompletes()
    {
        await using var harness = await DramaStepHarness.CreateWithStateAndRecognizersAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk(), Closing()],
            [Recognizer()],
            HeadWithArcInBasin(),
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText,
            RenderText,
            VerifierPass,
            ExtractionEmpty,
            CloseText);

        // The ordinary beat commits, and the commit's completion check sees every arc in a basin: the closing is
        // scheduled (not played yet), so the session is still running.
        var moment = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            moment.Status == DramaStepStatus.Committed,
            $"{moment.FailureCode}: {moment.FailureMessage}");
        Assert.Equal(DramaStepKind.Moment, moment.Kind);
        Assert.False(moment.SessionCompleted);

        var scheduled = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, moment.StepIndex);
        Assert.NotNull(scheduled.State.Completion);
        Assert.Equal(ClosingId, scheduled.State.Completion!.ClosingStoryletId);
        Assert.Contains(
            scheduled.State.Completion.Basins,
            pair => pair.Value == "hidden-ongoing");

        // The next step is the closing: it does not advance the clock, and committing it completes the session.
        var closing = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            closing.Status == DramaStepStatus.Committed,
            $"{closing.FailureCode}: {closing.FailureMessage}");
        Assert.Equal(DramaStepKind.Closing, closing.Kind);
        Assert.True(closing.SessionCompleted);
        Assert.Equal(
            await ClockOfAsync(harness, closing.StepIndex - 1),
            await ClockOfAsync(harness, closing.StepIndex));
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
}
