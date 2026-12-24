using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Rendering;

/// <summary>
/// D-500 (2026-12-19): the per-character memory builder. It is a pure projection of committed StepProse/plan rows; the
/// ownership rule is rule 7 (own channels + the shared scene only when this actor rendered a non-watcher position), the
/// reader summary is never a source, and the simplified first slice gives non-rendered actors no prior scene.
/// </summary>
public sealed class ActorMemoryBuilderTests
{
    private const string LivingRoom = "living-room";

    private static readonly HistoryWindow Window = new(12, 6, new MemoryWindow(1, 4, 2, 400));

    [Fact]
    public void CommittedPlanWithDurableEncounterId_PreservesTheActorsMemory()
    {
        var plan = Plan(2, 300, Position("becky", Contract("becky"))) with
        {
            EncounterId = EncounterId.ForOpening(1, 1),
        };
        var step = Step(
            2, 300, plan,
            Prose("Their shared scene.", new PositionProse("becky", null, [], "Her own thought.", [])));

        var memory = ActorMemoryBuilder.Build("becky", [step], beforeStepIndex: 3, anchorClockMinute: 300, Window);

        var entry = Assert.Single(memory.Entries);
        Assert.Equal(2, entry.StepIndex);
        Assert.Equal("Their shared scene.", entry.SceneText);
        Assert.Equal("Her own thought.", entry.PrivateText);
    }

    [Fact]
    public void OwnChannels_AreInTheActorsMemory_AndNeverInAnotherActors()
    {
        var step = Step(
            1,
            300,
            Plan(
                1,
                300,
                Position("becky", Contract("becky")),
                Position("dean", Contract("dean"))),
            Prose(
                "The shared scene they both saw.",
                new PositionProse("becky", null, [new CovertSegment("touch", "Becky's hidden touch")], "Becky's private.", []),
                new PositionProse("dean", "Dean's own public line.", [new CovertSegment("whisper", "Dean's hidden whisper")], "Dean's private.", [])));

        var becky = ActorMemoryBuilder.Build("becky", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);
        var dean = ActorMemoryBuilder.Build("dean", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        var beckyEntry = Assert.Single(becky.Entries);
        Assert.Equal("The shared scene they both saw.", beckyEntry.SceneText);
        Assert.Null(beckyEntry.OwnPublicText);
        Assert.Equal(["Becky's hidden touch"], beckyEntry.CovertTexts);
        Assert.Equal("Becky's private.", beckyEntry.PrivateText);
        Assert.DoesNotContain("Dean's private.", Json(becky), StringComparison.Ordinal);
        Assert.DoesNotContain("Dean's hidden whisper", Json(becky), StringComparison.Ordinal);

        var deanEntry = Assert.Single(dean.Entries);
        Assert.Equal("The shared scene they both saw.", deanEntry.SceneText);
        Assert.Equal("Dean's own public line.", deanEntry.OwnPublicText);
        Assert.Equal(["Dean's hidden whisper"], deanEntry.CovertTexts);
        Assert.Equal("Dean's private.", deanEntry.PrivateText);
        Assert.DoesNotContain("Becky's private.", Json(dean), StringComparison.Ordinal);
        Assert.DoesNotContain("Becky's hidden touch", Json(dean), StringComparison.Ordinal);
    }

    [Fact]
    public void ReaderSummary_NeverEntersCharacterMemory()
    {
        var step = Step(
            1,
            300,
            Plan(1, 300, Position("becky", Contract("becky"))),
            new StepProse(
                "The scene everyone saw.",
                [new PositionProse("becky", null, [], "Becky's private.", [])],
                "The reader knows every private thought in the house."));

        var memory = ActorMemoryBuilder.Build("becky", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        Assert.Single(memory.Entries);
        Assert.DoesNotContain("reader knows", Json(memory), StringComparison.Ordinal);
    }

    [Fact]
    public void NonRenderedActor_IsNotFalselyGivenThePriorScene()
    {
        var step = Step(
            1,
            300,
            Plan(1, 300, Position("becky", Contract("becky"))),
            Prose(
                "The scene Becky rendered alone.",
                new PositionProse("becky", null, [], "Becky's private.", [])));

        var dean = ActorMemoryBuilder.Build("dean", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        Assert.Empty(dean.Entries);
    }

    [Fact]
    public void APlannedPositionTheStepDidNotActuallyRender_GetsNoSharedSceneEntry()
    {
        var step = Step(
            1,
            300,
            Plan(
                1,
                300,
                Position("becky", Contract("becky")),
                Position("dean", Contract("dean"))),
            Prose(
                "The scene only Becky actually rendered.",
                new PositionProse("becky", null, [], "Becky's private.", [])));

        var dean = ActorMemoryBuilder.Build("dean", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        Assert.Empty(dean.Entries);
    }

    [Fact]
    public void ConcealedWatcherPov_UsesItsOwnWatchCovertAndPrivate_NotTheSharedCloseUpScene()
    {
        var watcher = new BeatContract(
            "ken",
            [],
            [],
            "stop",
            "tempo.steady",
            2,
            new WordRange(200, 400),
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget);
        var step = Step(
            1,
            300,
            Plan(
                1,
                300,
                Position("becky", Contract("becky")),
                new PositionPlan("ken", AgentControl.Engine, watcher, PositionKind.WatcherPov)),
            Prose(
                "The pair's close-up scene that the watcher cannot see.",
                new PositionProse("becky", null, [], "Becky's private.", []),
                new PositionProse("ken", null, [new CovertSegment("watch", "I watched them from the gap.")], "My breath is loud.", [])));

        var memory = ActorMemoryBuilder.Build("ken", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        var entry = Assert.Single(memory.Entries);
        Assert.Null(entry.SceneText);
        Assert.Null(entry.OwnPublicText);
        Assert.Equal(["I watched them from the gap."], entry.CovertTexts);
        Assert.Equal("My breath is loud.", entry.PrivateText);
        Assert.DoesNotContain("close-up scene", Json(memory), StringComparison.Ordinal);
        Assert.DoesNotContain("Becky's private", Json(memory), StringComparison.Ordinal);
    }

    [Fact]
    public void APreviousWatcherCoverMatchingTheHandoff_IsNotRepeatedInMemory_PrivateAndOlderMemoriesStay()
    {
        var watcher = new BeatContract(
            "ken",
            [],
            [],
            "stop",
            "tempo.steady",
            2,
            new WordRange(200, 400),
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget);
        var previousCover = "I stayed low in the dark and watched them through the gap.";
        var step = Step(
            2,
            300,
            Plan(
                2,
                300,
                new PositionPlan("ken", AgentControl.Engine, watcher, PositionKind.WatcherPov)),
            Prose(
                "The pair's close-up scene that the watcher cannot see.",
                new PositionProse("ken", null, [new CovertSegment("watch", previousCover)], "I keep still.", [])));
        var older = Step(
            1,
            200,
            Plan(
                1,
                200,
                new PositionPlan("ken", AgentControl.Engine, watcher, PositionKind.WatcherPov)),
            Prose(
                "The pair's older close-up scene.",
                new PositionProse("ken", null, [new CovertSegment("watch", "An older cover.")], "An older thought.", [])));

        var memory = ActorMemoryBuilder.Build(
            "ken",
            [step, older],
            beforeStepIndex: 3,
            anchorClockMinute: 300,
            Window,
            previousWatcherCover: previousCover);

        Assert.Equal(2, memory.Entries.Count);
        Assert.Empty(memory.Entries[0].CovertTexts);
        Assert.Equal("I keep still.", memory.Entries[0].PrivateText);
        Assert.Equal(["An older cover."], memory.Entries[1].CovertTexts);
        Assert.Equal("An older thought.", memory.Entries[1].PrivateText);
        Assert.DoesNotContain(previousCover, Json(memory), StringComparison.Ordinal);
    }

    [Fact]
    public void AConcealScenePositionCarryingTheWatchCovert_AlsoGetsOwnMemoryOnly()
    {
        var watcher = new BeatContract(
            "ken",
            [],
            [],
            "stop",
            "tempo.steady",
            2,
            new WordRange(200, 400),
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget);
        var step = Step(
            1,
            300,
            Plan(
                1,
                300,
                new PositionPlan("ken", AgentControl.Engine, watcher, PositionKind.Scene),
                Position("becky", Contract("becky"))),
            Prose(
                "The pair's close-up scene that the concealed watcher cannot see.",
                new PositionProse("ken", null, [new CovertSegment("watch", "I stayed low in the dark.")], "I keep still.", []),
                new PositionProse("becky", null, [], "Becky's private.", [])));

        var memory = ActorMemoryBuilder.Build("ken", [step], beforeStepIndex: 2, anchorClockMinute: 300, Window);

        var entry = Assert.Single(memory.Entries);
        Assert.Null(entry.SceneText);
        Assert.Equal(["I stayed low in the dark."], entry.CovertTexts);
        Assert.Equal("I keep still.", entry.PrivateText);
    }

    [Fact]
    public void EntriesAreNewestFirst_WithThePlansClock()
    {
        var steps = new[]
        {
            Step(
                1,
                100,
                Plan(1, 100, Position("becky", Contract("becky"))),
                Prose("Beat one.", new PositionProse("becky", null, [], "One.", []))),
            Step(
                2,
                200,
                Plan(2, 200, Position("becky", Contract("becky"))),
                Prose("Beat two.", new PositionProse("becky", null, [], "Two.", []))),
        };

        var memory = ActorMemoryBuilder.Build("becky", steps, beforeStepIndex: 3, anchorClockMinute: 300, Window);

        Assert.Equal([2, 1], memory.Entries.Select(entry => entry.StepIndex));
        Assert.Equal([200, 100], memory.Entries.Select(entry => entry.ClockMinute));
        Assert.Equal("Beat two.", memory.Entries[0].SceneText);
        Assert.Equal("Beat one.", memory.Entries[1].SceneText);
    }

    [Fact]
    public void TheHistoryWindow_BoundsTheStepsAndTheClock()
    {
        var steps = new[]
        {
            Step(
                1,
                10,
                Plan(1, 10, Position("becky", Contract("becky"))),
                Prose("Too old by the clock.", new PositionProse("becky", null, [], "Old.", []))),
            Step(
                2,
                550,
                Plan(2, 550, Position("becky", Contract("becky"))),
                Prose("Inside the window.", new PositionProse("becky", null, [], "New.", []))),
        };
        var oneHour = new HistoryWindow(12, 1, new MemoryWindow(1, 4, 2, 400));

        var memory = ActorMemoryBuilder.Build("becky", steps, beforeStepIndex: 3, anchorClockMinute: 600, oneHour);

        var entry = Assert.Single(memory.Entries);
        Assert.Equal(2, entry.StepIndex);
        Assert.Equal("Inside the window.", entry.SceneText);
    }

    [Fact]
    public void BuildingTheSameCommittedRowsTwice_IsByteIdentical()
    {
        var steps = new[]
        {
            Step(
                1,
                100,
                Plan(1, 100, Position("becky", Contract("becky"))),
                Prose("Beat one.", new PositionProse("becky", null, [new CovertSegment("touch", "Hidden.")], "One.", []))),
            Step(
                2,
                200,
                Plan(2, 200, Position("becky", Contract("becky"))),
                Prose("Beat two.", new PositionProse("becky", null, [], "Two.", []))),
        };

        var first = Json(ActorMemoryBuilder.Build("becky", steps, 3, 300, Window));
        var second = Json(ActorMemoryBuilder.Build("becky", steps, 3, 300, Window));

        Assert.Equal(first, second);
    }

    private static string Json(ActorMemory memory) => JsonSerializer.Serialize(memory, DramaJson.Options);

    private static ActorMemoryStep Step(int stepIndex, int clockEnd, StepPlan plan, StepProse prose)
        => new(
            stepIndex,
            JsonSerializer.Serialize(plan, DramaJson.Options),
            prose.ToJson());

    private static StepPlan Plan(int stepIndex, int clockEnd, params PositionPlan[] positions)
        => new(
            $"step-{stepIndex}",
            stepIndex,
            clockEnd - 10,
            clockEnd,
            "storylet.memory-test",
            1,
            LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            positions,
            2,
            "tempo.steady",
            []);

    private static PositionPlan Position(string agentId, BeatContract contract)
        => new(agentId, AgentControl.Engine, contract);

    private static BeatContract Contract(string agentId, IReadOnlyList<string>? covertActionIds = null)
        => new(
            agentId,
            [],
            [],
            "stop",
            "tempo.steady",
            2,
            new WordRange(200, 400),
            covertActionIds ?? [],
            [],
            []);

    private static StepProse Prose(string scene, params PositionProse[] positions)
        => new(scene, positions, null);
}
