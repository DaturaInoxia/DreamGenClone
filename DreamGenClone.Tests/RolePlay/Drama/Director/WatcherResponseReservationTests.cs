using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-315 (2026-12-11) and D-316/P5 (operator: "no fluff"): the S4 watcher pass writes <c>watch-response</c> on the step
/// the concealed husband witnesses the act. Only a response that changes the world reserves the next beat —
/// <c>join</c> and <c>confront</c>. <c>watch</c> and <c>pretend</c> are his reaction, and the act itself now carries his
/// sight (the covert) and his reaction (the private), so reserving a beat for them would only stall the pair's ladder.
/// </summary>
public sealed class WatcherResponseReservationTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    [Fact]
    public void AJoinResponse_ReservesTheJoinBeatBeforeTheFinish()
    {
        var outcome = Select(response: "join");

        Assert.Equal("watch.join", outcome.Result?.Storylet.Id);
        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.False(party.Eligible);
        Assert.Contains(StoryletSelector.WatcherResponseFailure, party.Failed);
        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.him");
        Assert.False(finish.Eligible);
    }

    [Fact]
    public void AKeepWatchingResponse_TakesNoBeat_SoThePairLadderContinues()
    {
        // The no-fluff rule: he kept watching; his sight and reaction were the act's own covert/private. Nothing to
        // reserve, and the reservation must not be what removes the other candidates.
        var outcome = Select(response: "watch");

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.DoesNotContain(StoryletSelector.WatcherResponseFailure, party.Failed);
        Assert.NotEqual("watch.join", outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void WithoutAPendingResponse_TheBeatIsAnOrdinaryDraw()
    {
        var outcome = Select(response: null);

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.DoesNotContain(StoryletSelector.WatcherResponseFailure, party.Failed);
    }

    private static SelectionOutcome Select(string? response)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Dean, "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Ken, "husband", location: DramaFixtures.Garden),
        };

        var facts = new List<Fact>();
        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: 6);
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "watch.watch",
                tags: ["content:watch", "agenda:watchful"],
                roles: [DramaFixtures.Role("husband")],
                preconditions: "true",
                interest: "40"),
            DramaFixtures.MakeStorylet(
                "watch.join",
                tags: ["content:watch", "agenda:watchful"],
                roles: [DramaFixtures.Role("husband")],
                preconditions: "true",
                interest: "40"),
            DramaFixtures.MakeStorylet(
                "party.smalltalk",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "50"),
            DramaFixtures.MakeStorylet(
                "finish.manual.him",
                tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true",
                interest: "50"),
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            6,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = 4,
                LadderDepth = 3,
                ActsLanded = 2,
                ActBudget = 3,
                ActFinishAllowed = true,
                ActKind = "private",
                OpenActCode = "6a",
                FinishPending = true,
            },
            WatchResponse: response));
    }
}
