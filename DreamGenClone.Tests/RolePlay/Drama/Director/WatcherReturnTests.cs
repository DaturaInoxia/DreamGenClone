using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-322 (operator 2026-12-13: *"the watcher needs to 'hurry back and pretend he was always in that location not in the
/// watching location'"*). The moment the encounter finishes, the concealed watcher is released and moved to the place the
/// wife believes he is — so the pair's clean-up and return play exactly as on a night with no watcher. D-376: he stays
/// through the finish and the resolve; the rendered return marker is his cue to leave, immediately before
/// `finishresolve.return` (D-378), so the page shows the walk back instead of a teleport.
/// </summary>
public sealed class WatcherReturnTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Watching = DramaFixtures.Garden;
    private const string Supposed = DramaFixtures.LivingRoom;

    [Fact]
    public void TheFinishStep_DoesNotReleaseTheWatcher_BeforeTheResolve()
    {
        // D-376 (session 930219cc step 14): the terminal finish writes scene-close, but he watches the finish from the
        // dark. Returning here is what moved him back to the living room before the resolve beat he had missed.
            Assert.Null(Decide(state: State(concealed: true, seen: true), finished: true, resolved: false));
    }

    [Fact]
        public void TheResolveStep_DoesNotReleaseHim_UntilTheRenderedReturn()
        {
            var waiting = WaitingState();
            var terminal = waiting.Facts.Single(fact => fact.FactTypeId == WatcherReturn.FinishFactType);
            Assert.False(FinishTerminal.IsInAct(terminal));
            Assert.True(WatcherReturn.AwaitingReturn(waiting.Facts, Husband, Wife, 21));

            Assert.Null(WatcherReturn.Decide(waiting, [], () => "release-1", 1210, 21));
            Assert.Equal(Supposed, WatcherReturn.BelievedPlace(waiting.Facts, Wife, Husband));
        }

        [Fact]
        public void TheRenderedWatcherReturn_ReleasesHimAndMovesHimToTheSeenPlace()
    {
            var waiting = WaitingState();
            var marker = DramaFixtures.MakeFact(
                            "returned-1", WatcherReturn.WatcherReturnedFactType, 1211, ("a", Husband)) with { StepIndex = 12 };

                        var plan = WatcherReturn.Decide(waiting, [marker], () => "release-1", 1211, 12);

        Assert.NotNull(plan);
        Assert.Equal(Husband, plan!.HusbandId);
        Assert.Equal(Supposed, plan.Place);
        Assert.NotNull(plan.Release);
        Assert.Equal("concealed", plan.Release!.FactTypeId);
        Assert.Equal(Husband, plan.Release.Args["agent"]);
        Assert.Equal("none", plan.Release.Args["cover"]);
        Assert.Equal(FactChannels.Private, plan.Release.Channel);
            Assert.False(WatcherReturn.AwaitingReturn(
                            [.. waiting.Facts, marker], Husband, Wife, 12));
    }

    [Fact]
    public void NoFinish_NoReturn()
        => Assert.Null(Decide(state: State(concealed: true, seen: true), finished: false, resolved: true));

    [Fact]
    public void NonFinishSceneClose_WithBelievedPlace_AwaitsReturn()
    {
        var close = DramaFixtures.MakeFact(
            "close-1",
            "scene-close",
            1210,
            ("a", Wife),
            ("b", Dean),
            ("scene", 1m));
        var sighting = DramaFixtures.MakeFact(
            "sighting-1",
            "seen",
            1200,
            ("observer", Wife),
            ("target", Husband),
            ("loc", Supposed));
        var conceal = DramaFixtures.MakeFact(
            "conceal-1",
            "concealed",
            1190,
            ("agent", Husband),
            ("cover", "dark"));
        var facts = new[] { sighting, conceal, close };

        Assert.True(WatcherReturn.AwaitingReturn(facts, Husband, Wife, 22));
    }

    [Fact]
    public void AnInActFinish_WithoutATerminalFinishOrResolve_DoesNotReturn()
    {
        // D-356 + D-376: her in-act finish is not the encounter's end and has no resolve. The terminal readers are what
        // the release needs; neither her finish nor a resolve alone can move him.
        var inAct = DramaFixtures.MakeFact("finish-1", "finish", 1200, ("a", Wife), ("b", Dean), ("in-act", 1m));
        var resolve = DramaFixtures.MakeFact("resolve-1", "finish-resolved", 1210, ("a", Wife), ("b", Dean));

        Assert.Null(WatcherReturn.Decide(
            State(concealed: true, seen: true),
            [inAct, resolve],
            () => "release-1",
            1210,
            20));
    }

    [Fact]
    public void AWatcherWhoIsNotConcealed_HasNothingToReturnFrom()
            => Assert.Null(Decide(state: State(concealed: false, seen: true), finished: true, resolved: true, returned: true));

    [Fact]
    public void WithoutASightingTheEngineDoesNotInventAPlace()
    {
            var plan = Decide(state: State(concealed: true, seen: false), finished: true, resolved: true, returned: true);

        Assert.NotNull(plan);
        Assert.Null(plan!.Place);
        Assert.Null(plan.Release);
        Assert.Contains("no sighting", plan.Detail, StringComparison.Ordinal);
    }

        private static DramaState WaitingState()
            {
                var state = State(concealed: true, seen: true);
                var facts = state.Facts.ToList();
                facts.Add(DramaFixtures.MakeFact("finish-1", "finish", 1200,
                    ("a", Wife), ("b", Dean)) with { StepIndex = 10 });
                facts.Add(DramaFixtures.MakeFact("close-1", "scene-close", 1200,
                    ("a", Wife), ("b", Dean)) with { StepIndex = 10 });
                facts.Add(DramaFixtures.MakeFact("resolve-1", "finish-resolved", 1210,
                    ("a", Wife), ("b", Dean)) with { StepIndex = 11 });
                return state with { Facts = facts };
            }

            private static WatcherReturnPlan? Decide(
                DramaState state,
                bool finished,
                bool resolved,
                bool returned = false)
    {
                var history = new List<Fact>();
                if (finished)
        {
                    history.Add(DramaFixtures.MakeFact("finish-1", "finish", 1200,
                        ("a", Wife), ("b", Dean)) with { StepIndex = 10 });
                    history.Add(DramaFixtures.MakeFact("close-1", "scene-close", 1200,
                        ("a", Wife), ("b", Dean)) with { StepIndex = 10 });
                    if (resolved)
                    {
                        history.Add(DramaFixtures.MakeFact("resolve-1", "finish-resolved", 1210,
                            ("a", Wife), ("b", Dean)) with { StepIndex = 11 });
            }
        }

                state = state with { Facts = [.. state.Facts, .. history] };
                var current = returned
                    ? new List<Fact>
                    {
                        DramaFixtures.MakeFact("returned-now", WatcherReturn.WatcherReturnedFactType, 1212,
                            ("a", Husband)) with { StepIndex = 12 },
                    }
                    : new List<Fact>();
                return WatcherReturn.Decide(state, current, () => "release-1", 1212, 12);
    }

    private static DramaState State(bool concealed, bool seen)
    {
        var facts = new List<Fact>();
        if (concealed)
        {
            facts.Add(DramaFixtures.MakeFact("c-1", "concealed", 1000, ("agent", Husband), ("cover", "dark")));
        }

        if (seen)
        {
            facts.Add(DramaFixtures.MakeFact(
                "s-1",
                "seen",
                900,
                ("observer", Wife),
                ("target", Husband),
                ("loc", Supposed)));
        }

        return DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Watching),
                DramaFixtures.Agent(Dean, DramaRoles.Other, location: Watching),
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Watching),
            ],
            facts: facts);
    }
}
