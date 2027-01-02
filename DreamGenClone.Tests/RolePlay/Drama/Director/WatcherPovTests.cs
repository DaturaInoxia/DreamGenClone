using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 W1: the watcher-live predicate. It answers "who is watching this beat, if anyone" and — by design — nothing
/// else: the pair's plan must be identical with and without him (operator ruling 2026-12-11), so this value may only
/// decide whether his position is appended.
/// </summary>
public sealed class WatcherPovTests
{
    private const string Place = DramaFixtures.LivingRoom;

    [Fact]
    public void AConcealedColocatedHusband_WhoSeesThePair_IsTheWatcher()
        => Assert.Equal("ken", Watcher(Encounter(), bindings: Pair(), facts: [Concealed()]));

    [Fact]
    public void AHusbandWhoIsNotHiding_IsNotTheWatcher()
        => Assert.Null(Watcher(Encounter(), bindings: Pair()));

    [Fact]
    public void AConcealedHusbandElsewhere_IsNotTheWatcher()
        => Assert.Null(Watcher(
            Encounter(),
            bindings: Pair(),
            facts: [Concealed()],
            husbandPlace: DramaFixtures.Kitchen));

    [Fact]
    public void APairUnderTheirOwnCover_IsNotVisibleToTheWatcher()
        => Assert.Null(Watcher(
            Encounter(),
            bindings: Pair(),
            facts:
            [
                Concealed(),
                DramaFixtures.MakeFact("f-cover", "cover", 1200, ("a", "becky"), ("b", "dean"), ("kind", "blanket")),
            ]));

    [Fact]
    public void AReleasedFacadeCover_DoesNotHideThePairFromTheConcealedWatcher()
        => Assert.Equal("ken", Watcher(
            Encounter(),
            bindings: Pair(),
            facts:
            [
                Concealed(),
                DramaFixtures.MakeFact("f-cover", "cover", 1200, ("a", "becky"), ("b", "dean"), ("kind", "sofa"), ("scope", "facade")),
                DramaFixtures.MakeFact("f-release", "cover", 1201, ("a", "becky"), ("b", "dean"), ("kind", "none")),
            ]));

    [Fact]
    public void ANonEncounterBeat_HasNoWatcher()
        => Assert.Null(Watcher(DramaFixtures.MakeStorylet("om.flirt"), bindings: Pair(), facts: [Concealed()]));

    [Theory]
    [InlineData("om.flirt", "content:flirt")]
    [InlineData("display.kneel", "content:display")]
    public void AConcealedObserverKeepsHisViewOfThePrelude(string id, string tag)
        => Assert.Equal("ken", Watcher(
            DramaFixtures.MakeStorylet(id, tags: [tag]), bindings: Pair(), facts: [Concealed()]));

    [Fact]
    public void AFinishBeat_IsAnEncounterBeat()
        => Assert.Equal("ken", Watcher(Finish(), bindings: Pair(), facts: [Concealed()]));

    [Fact]
    public void ARealFinishRenderer_IsAnEncounterBeat_EvenThoughTheEngineWritesTheFinishFact()
    {
        // D-376 (session 930219cc step 14): the real finish.him payload authors only stat effects; the orchestrator writes
        // the terminal finish fact. The watcher must still get his covert/private position on the finish.
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects: ["add(agent(other).affect.arousal, 4)"],
            tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"]);

        Assert.Equal("ken", Watcher(finish, bindings: Pair(), facts: [Concealed()]));
    }

    [Fact]
    public void AFinishResolveBeat_IsAnEncounterBeat_ButTheReturnBeatIsNot()
    {
        // D-376: the watcher watches the finish and the residue, not the wife's ordinary return after he has hurried back.
        var resolve = DramaFixtures.MakeStorylet(
            "finishresolve.facial.feed",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects: ["fact('finish-resolved', {a: wife, b: other, how: 'feed'}, channel: 'Private')"],
            tags: ["finish-resolve", "content:finish-resolve", "agenda:aftermath"]);
        var returnBeat = DramaFixtures.MakeStorylet(
            "finishresolve.return",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Husband, order: 1),
            ],
            effects: ["fact('aftermath', {a: wife, kind: 'return'}, channel: 'Private')"],
            tags: ["finish-return", "content:finish-return", "agenda:aftermath"]);

        Assert.Equal("ken", Watcher(resolve, bindings: Pair(), facts: [Concealed()]));
        Assert.Null(Watcher(returnBeat, bindings: Pair(), facts: [Concealed()]));
    }

    [Fact]
    public void TheBeatsOwnWatcherBeat_DoesNotGetASecondPosition()
        => Assert.Null(Watcher(
            Encounter(roles:
            [
                DramaFixtures.Role("husband", renders: true, order: 0),
                DramaFixtures.Role("wife", renders: false, order: 1),
                DramaFixtures.Role("other", renders: false, order: 2),
            ]),
            bindings: Pair(),
            facts: [Concealed()]));

    [Fact]
    public void ACastWithoutAHusband_HasNoWatcher()
        => Assert.Null(Watcher(
            Encounter(),
            bindings: Pair(),
            facts: [Concealed()],
            withHusband: false));

    [Fact]
    public void TheSameBeatWithoutAConcealedHusband_PlansIdentically()
    {
        // The no-difference rule at the predicate's own level: the value changes, and nothing else the caller has.
        var state = DramaFixtures.State(agents: Agents(), facts: [Concealed()]);
        var storylet = Encounter();

        Assert.Equal("ken", WatcherPov.AgentId(state, Place, storylet, Pair(), ConcealmentState.InForce(state)));
        var withoutHim = DramaFixtures.State(agents: Agents(), facts: []);
        Assert.Null(WatcherPov.AgentId(withoutHim, Place, storylet, Pair(), ConcealmentState.InForce(withoutHim)));
    }

    private static string? Watcher(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<Fact>? facts = null,
        string husbandPlace = Place,
        bool withHusband = true)
    {
        var state = DramaFixtures.State(
            agents: withHusband ? Agents(husbandPlace) : Agents(husbandPlace, includeHusband: false),
            facts: facts ?? []);
        return WatcherPov.AgentId(state, Place, storylet, bindings, ConcealmentState.InForce(state));
    }

    private static IReadOnlyList<AgentRuntime> Agents(string husbandPlace = Place, bool includeHusband = true)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: Place),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: Place),
        };

        if (includeHusband)
        {
            agents.Add(DramaFixtures.Agent("ken", DramaRoles.Husband, location: husbandPlace));
        }

        return agents;
    }

    private static Fact Concealed()
        => DramaFixtures.MakeFact("f-concealed", "concealed", 1200, ("agent", "ken"), ("cover", "dark"));

    private static IReadOnlyDictionary<string, string> Pair()
        => new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = "becky",
            [DramaRoles.Other] = "dean",
            [DramaRoles.Husband] = "ken",
        };

    private static StoryletEntry Encounter(IReadOnlyList<StoryletRole>? roles = null)
        => DramaFixtures.MakeStorylet(
            "act.oral.mutual",
            roles: roles ??
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '6a', scene: world.scene.number}, channel: 'Private')",
            ]);

    private static StoryletEntry Finish()
        => DramaFixtures.MakeStorylet(
            "finish.him",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
            ],
            effects: ["fact('finish', {a: wife, b: other, place: 'On Face'}, channel: 'Public')"]);
}
