using System.Linq;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-315 (2026-12-11, session `6b17084d`): the pair's private relocation leaves the concealed watcher behind. The follow
/// is the watcher's designed response and its only eligibility window is `hidden(husband)` + `not together`; the finish
/// reservation used to run first and exclude it, so the watcher could only follow after the finish and the page turned
/// that into a discovery. The follow is now reserved before the finish, and the watcher lane survives the pair's thread.
/// </summary>
public sealed class WatcherFollowReservationTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    [Fact]
    public void AFollowEligibleAfterThePairsMove_ReservesTheBeatBeforeTheFinish()
    {
        var outcome = Select(thread: null);

        var follow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.True(follow.Eligible, $"eligible={follow.Eligible} salience={follow.Salience} failed={string.Join(",", follow.Failed)}");
        Assert.Equal("conceal.watcher.follow", outcome.Result?.Storylet.Id);
        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.False(party.Eligible);
        Assert.Contains(StoryletSelector.WatcherFollowFailure, party.Failed);
        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.him");
        Assert.False(finish.Eligible);
    }

    /// <summary>
    /// D-609: after a private relocation, the first watcher follow owns the next beat. It is not displaced by an eligible
    /// ladder act; session b032be24 step 10 proved the old open-act-ownership pass could delay the follow to step 13.
    /// </summary>
    [Fact]
    public void APrivateRelocationFollow_OwnsTheNextBeat_BeforeAnEligibleLadderAct()
    {
        var outcome = Select(thread: null, ladderAct: true, finishPending: false);

        Assert.Equal("conceal.watcher.follow", outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void AFollowOnAnUnknownDestinationDeparture_IsReserved()
    {
        // D-621n / F16 (operator report, f16be111 step 11): the witness heard the pair leave but the departure cue's
        // destination was unknown. The perceived departure still grounds the non-concealed follow; the contract states
        // how he knows the place, so the follow reservation fires instead of ceding the beat to the pair's act.
        var outcome = Select(thread: null, departureLoc: "unknown");

        var follow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.True(follow.Eligible, string.Join(",", follow.Failed));
        Assert.Equal("conceal.watcher.follow", outcome.Result?.Storylet.Id);
        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.False(party.Eligible);
        Assert.Contains(StoryletSelector.WatcherFollowFailure, party.Failed);
    }

    [Fact]
    public void AFollowEligibleAfterThePairsMove_IsNotExcludedByTheEscalationThread()
    {
        var outcome = Select(thread: new SceneThreadState(
            new LiveSceneThread(SceneThread.Escalation, 1, Wife, Dean, null, 12, 1),
            null));

        Assert.Equal("conceal.watcher.follow", outcome.Result?.Storylet.Id);
        var follow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.DoesNotContain(follow.Failed, failure => failure.StartsWith("thread:", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-315 ordering: the follow and a fresh watch-response can be pending on the same step. The follow is the watcher's
    /// MOVE, so it takes the beat and the response waits (the pass order); the next step, the follow is no longer eligible
    /// and the response takes it. Without this order the response would render while the watcher is still in the hall.
    /// </summary>
    [Fact]
    public void WhenTheFollowIsEligible_TheFollowTakesTheBeat_AndTheResponseWaits()
    {
        var outcome = Select(thread: null, pending: true);

        Assert.Equal("conceal.watcher.follow", outcome.Result?.Storylet.Id);

        // The watch beat is not the follow's competition; the response is deferred to the step after the follow (where the
        // watcher is at the pair's place and the follow is no longer eligible).
        var watch = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "watch.confront");
        Assert.False(watch.Eligible);
    }

    [Fact]
    public void AfterTheFollow_ThePendingResponseTakesTheNextBeat()
    {
        var outcome = Select(thread: null, pending: true, husbandAway: false);

        Assert.Equal("watch.confront", outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void AClosedScene_DoesNotReserveASecondFollow()
    {
        var outcome = Select(thread: null, sceneClosed: true);

        var follow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "conceal.watcher.follow");
        Assert.False(follow.Eligible, string.Join(",", follow.Failed));
        Assert.DoesNotContain(follow.Failed, failure => failure == StoryletSelector.WatcherFollowFailure);
    }

    /// <summary>
    /// D-629 (session `76fc7fe6` step 15): the follow lane reserves one eligible member of the
    /// `conceal.watcher.follow` family. The `.hunting` and `.ashamed` rows are the same reserved follow in their
    /// jealousy/humiliation registers; the open-encounter invariant must recognize the family member as the owner
    /// instead of throwing `DRAMA-SEL-002` on an exact-id miss. The acts stay correctly suppressed by the follow.
    /// </summary>
    [Theory]
    [InlineData("conceal.watcher.follow.hunting", 10, 60, 10)]
    [InlineData("conceal.watcher.follow.ashamed", 10, 10, 60)]
    public void AFollowVariant_IsTheReservedWatcherOwner_NotRejectedByTheOpenEncounterInvariant(
        string followId,
        int voyeurism,
        int jealousy,
        int humiliation)
    {
        var outcome = Select(
            thread: null,
            ladderAct: true,
            finishPending: false,
            followId: followId,
            voyeurism: voyeurism,
            jealousy: jealousy,
            humiliation: humiliation);

        Assert.Equal(followId, outcome.Result?.Storylet.Id);
        var follow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == followId);
        Assert.True(follow.Eligible, string.Join(",", follow.Failed));
    }

    private static SelectionOutcome Select(
        SceneThreadState? thread,
        bool pending = false,
        bool husbandAway = true,
        bool ladderAct = false,
        bool finishPending = true,
        bool sceneClosed = false,
        string departureLoc = DramaFixtures.Garden,
        string followId = StoryletSelector.WatcherFollowId,
        decimal voyeurism = 60m,
        decimal jealousy = 30m,
        decimal humiliation = 30m)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Dean, "other", location: DramaFixtures.Garden),
            WatchfulHusband(Ken, husbandAway ? "hallway" : DramaFixtures.Garden, voyeurism, jealousy, humiliation),
        };

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", args: [("a", (object)Wife), ("b", (object)Dean), ("scene", (object)1m)]),
            DramaFixtures.MakeFact("act", "intimacy-step", args:
                [("a", (object)Wife), ("b", (object)Dean), ("code", (object)"8f"), ("scene", (object)1m)]),
            // D-621 Slice 2: the non-concealed watcher follows on the perceived departure cue, not on co-location alone.
            DramaFixtures.MakeFact("departure", "observed-interaction", args:
                [("a", (object)Ken), ("b", (object)Wife), ("c", (object)Dean), ("how", (object)"saw"),
                 ("source", (object)"test"), ("kind", (object)"departure"), ("loc", (object)departureLoc)]),
        };
        if (sceneClosed)
        {
            facts.Add(DramaFixtures.MakeFact("close", "scene-close", args:
                [("a", (object)Wife), ("b", (object)Dean), ("scene", (object)1m)]));
        }

        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: 13);
        var storylets = new List<StoryletEntry>
        {
            LoadStorylet(followId),
            DramaFixtures.MakeStorylet(
                "watch.confront",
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
        if (ladderAct)
        {
            storylets.Add(DramaFixtures.MakeStorylet(
                "act.continue",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                interest: "40",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '8g', scene: world.scene.number})"],
                contract: new StoryletContract([], [], "stop after the act", [])));
        }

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
            13,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Threads: thread,
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: false, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = 8,
                LadderDepth = 6,
                ActsLanded = finishPending ? 2 : 1,
                ActBudget = 2,
                ActFinishAllowed = true,
                ActKind = "private",
                OpenActCode = "8f",
                FinishPending = finishPending,
            },
            WatchResponse: pending ? "confront" : null,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy()));
    }

    private static AgentRuntime WatchfulHusband(
        string id,
        string location,
        decimal voyeurism,
        decimal jealousy,
        decimal humiliation)
    {
        var husband = DramaFixtures.Agent(id, "husband", location: location);
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in husband.Dims)
        {
            dims[pair.Key] = pair.Value;
        }

        dims["disposition.voyeurism"] = voyeurism;
        dims["disposition.jealousy"] = jealousy;
        dims["disposition.humiliation"] = humiliation;
        dims["affect.jealousy"] = 10m;
        dims["drive.persistence"] = 50m;
        return husband with { Dims = dims };
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
