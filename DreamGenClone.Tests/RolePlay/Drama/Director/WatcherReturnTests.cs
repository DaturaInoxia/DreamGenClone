using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-322 (operator 2026-12-13: *"the watcher needs to 'hurry back and pretend he was always in that location not in the
/// watching location'"*). The moment the encounter finishes, the concealed watcher is released and moved to the place the
/// wife believes he is — so the pair's clean-up and return play exactly as on a night with no watcher.
/// </summary>
public sealed class WatcherReturnTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Watching = DramaFixtures.Garden;
    private const string Supposed = DramaFixtures.LivingRoom;

    [Fact]
    public void AFinishWithAConcealedWatcher_ReleasesHimAndMovesHimToTheSeenPlace()
    {
        var plan = Decide(state: State(concealed: true, seen: true), finished: true);

        Assert.NotNull(plan);
        Assert.Equal(Husband, plan!.HusbandId);
        Assert.Equal(Supposed, plan.Place);
        Assert.NotNull(plan.Release);
        Assert.Equal("concealed", plan.Release!.FactTypeId);
        Assert.Equal(Husband, plan.Release.Args["agent"]);
        Assert.Equal("none", plan.Release.Args["cover"]);
        Assert.Equal(FactChannels.Private, plan.Release.Channel);
    }

    [Fact]
    public void NoFinish_NoReturn()
        => Assert.Null(Decide(state: State(concealed: true, seen: true), finished: false));

    [Fact]
    public void AnInActFinish_WithoutASceneClose_DoesNotReturn()
    {
        // D-356 (2026-12-13, session 16ca3505 step 10): the wife's in-act finish fired the return mid-encounter - he left
        // the dark, was moved to the living room and the concealment was released while the pair were still at it. The
        // return is the encounter's END: a finish alone is not that.
        var plan = WatcherReturn.Decide(
            State(concealed: true, seen: true),
            [DramaFixtures.MakeFact("finish-1", "finish", 1200, ("a", Wife), ("b", Dean))],
            () => "release-1",
            1200,
            20);

        Assert.Null(plan);
    }

    [Fact]
    public void AWatcherWhoIsNotConcealed_HasNothingToReturnFrom()
        => Assert.Null(Decide(state: State(concealed: false, seen: true), finished: true));

    [Fact]
    public void WithoutASightingTheEngineDoesNotInventAPlace()
    {
        var plan = Decide(state: State(concealed: true, seen: false), finished: true);

        Assert.NotNull(plan);
        Assert.Null(plan!.Place);
        Assert.Null(plan.Release);
        Assert.Contains("no sighting", plan.Detail, StringComparison.Ordinal);
    }

    private static WatcherReturnPlan? Decide(DramaState state, bool finished)
        => WatcherReturn.Decide(
            state,
            finished
                ?
                [
                    DramaFixtures.MakeFact("finish-1", "finish", 1200, ("a", Wife), ("b", Dean)),
                    DramaFixtures.MakeFact("close-1", "scene-close", 1200, ("a", Wife), ("b", Dean)),
                ]
                : [],
            () => "release-1",
            1200,
            20);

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
