using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

/// <summary>
/// D-340 (2026-12-13, session `0b4c33f8` steps 12/17): a concealed agent is not "together" with someone who cannot perceive
/// him. Location equality alone let the hidden husband in the garden satisfy the pair's `together(husband, wife)`
/// preconditions, so husband-noticing beats were eligible for a man the pair could not see.
/// </summary>
public sealed class TogetherConcealmentTests
{
    private const string Wife = "becky";
    private const string Husband = "ken";
    private const string Dean = "dean";
    private const string Sam = "sam";
    private const string Mike = "mike";
    private const string Guest = "guest";

    [Fact]
    public void AConcealedHusband_IsNotTogetherWithTheWife()
    {
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.False(CelFunctions.Together(state, Wife, Husband));
        Assert.False(CelFunctions.Together(state, Husband, Wife));
    }

    [Fact]
    public void SeesIsOneWay_TheConcealedHusbandSeesHer_AndSheDoesNotSeeHim()
    {
        // D-351 (the D-340 consumer audit): `sees` was an alias for `together`; D-340 made that alias mutual, so "he sees
        // her" silently became "they see each other". It is co-location + one-way perception again.
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.True(CelFunctions.Sees(state, Husband, Wife));
        Assert.False(CelFunctions.Sees(state, Wife, Husband));
    }

    [Fact]
    public void AConcealedHusbandAtHerPlace_IsStillCoLocated()
    {
        // D-349 (2026-12-13, session ce96016a steps 11-17): the follow's catch-up gate is the place, not visibility. After he
        // caught up, `not together(husband, wife)` stayed true (D-340 makes the concealed pair not-together) and the follow
        // fired every beat. `co-located` ignores perception, so the gate closes once he is in the room.
        var state = State(
            [Wife, Husband],
            [DramaFixtures.MakeFact("c-1", "concealed", 10, ("agent", Husband), ("cover", "dark"))]);

        Assert.False(CelFunctions.Together(state, Husband, Wife));
        Assert.True(CelFunctions.CoLocated(state, Husband, Wife));
    }

    [Fact]
    public void WithoutConcealment_ThePairAreTogether()
    {
        var state = State([Wife, Husband], []);

        Assert.True(CelFunctions.Together(state, Wife, Husband));
    }

    [Fact]
    public void APairUnderTheirOwnCover_StillPerceiveEachOther()
    {
        // The pair's own dyad cover hides them from the room, not from each other: the ladder's acts must still see them as
        // together (the W2 case).
        var state = State(
            [Wife, Dean],
            [DramaFixtures.MakeFact("cover-1", "cover", 10, ("a", Wife), ("b", Dean), ("kind", "curtain"))]);

        Assert.True(CelFunctions.Together(state, Wife, Dean));
    }

    [Fact]
    public void TogetherAndAlone_StayUnchangedForConcealedWatcher_EvenDuringSharedEncounter()
    {
        // D-340 / D-349 guard: adding multi-participant encounter inner-circle helpers must not alter together() or alone().
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("encounter", "enc:1:1"), ("scene", 1m), ("participants", $"{Wife};{Dean};{Sam}")),
            DramaFixtures.MakeFact("c-1", "concealed", 105, ("agent", Husband), ("cover", "dark")),
        };
        var state = State([Wife, Dean, Sam, Husband], facts);

        Assert.False(CelFunctions.Together(state, Husband, Wife));
        Assert.True(CelFunctions.CoLocated(state, Husband, Wife));
        Assert.True(CelFunctions.Together(state, Wife, Dean));
        Assert.False(CelFunctions.Alone(state, Wife, Dean));
    }

    [Fact]
    public void Unobservable_IgnoresActiveCoParticipantInSameEncounter_AndBlocksUninvolvedVisibleOutsider()
    {
        var sharedFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("encounter", "enc:1:1"), ("scene", 1m), ("participants", $"{Wife};{Dean};{Sam}")),
        };
        var sharedState = State([Wife, Dean, Sam], sharedFacts);

        // Sam is an active co-participant inside the same open encounter -> unobservable(wife, dean) is TRUE.
        Assert.True(CelFunctions.Unobservable(sharedState, Wife, Dean));

        // When Sam is NOT in the open encounter, Sam is a visible outsider -> unobservable(wife, dean) is FALSE.
        var oneManFacts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("encounter", "enc:1:1"), ("scene", 1m), ("participants", $"{Wife};{Dean}")),
        };
        var outsiderManState = State([Wife, Dean, Sam], oneManFacts);
        Assert.False(CelFunctions.Unobservable(outsiderManState, Wife, Dean));

        // Once Sam leaves the shared encounter via encounter-left while remaining visibly in the room -> FALSE.
        var leftFacts = new List<Fact>(sharedFacts)
        {
            DramaFixtures.MakeFact("left-1", "encounter-left", 110, ("encounter", "enc:1:1"), ("scene", 1m), ("agent", Sam)),
        };
        var afterLeaveState = State([Wife, Dean, Sam], leftFacts);
        Assert.False(CelFunctions.Unobservable(afterLeaveState, Wife, Dean));

        // With no open encounter containing both, existing dyad behavior is preserved (visible third party blocks).
        var noEncounterState = State([Wife, Dean, Sam], []);
        Assert.False(CelFunctions.Unobservable(noEncounterState, Wife, Dean));

        // KnownWatcher husband in encounter-frame is part of inner circle; uninvolved guest still blocks.
        var watcherFrameFacts = new List<Fact>(sharedFacts)
        {
            DramaFixtures.MakeFact("frame-1", "encounter-frame", 101, ("encounter", "enc:1:1"), ("scene", 1m), ("materialChangeSeq", 0m), ("husbandRole", "KnownWatcher")),
        };
        Assert.True(CelFunctions.Unobservable(State([Wife, Dean, Sam, Husband], watcherFrameFacts), Wife, Dean));
        Assert.False(CelFunctions.Unobservable(State([Wife, Dean, Sam, Husband, Guest], watcherFrameFacts), Wife, Dean));
    }

    [Fact]
    public void FinishUnobservable_AllowsCoParticipantAndConcealedWatcher_AndBlocksVisibleGuestOrUninvolvedThirdMan()
    {
        var sharedWithConcealedHusband = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("encounter", "enc:1:1"), ("scene", 1m), ("participants", $"{Wife};{Dean};{Sam}")),
            DramaFixtures.MakeFact("c-1", "concealed", 105, ("agent", Husband), ("cover", "dark")),
        };

        // Active co-participant Sam + concealed husband watcher -> TRUE.
        Assert.True(CelFunctions.FinishUnobservable(
            State([Wife, Dean, Sam, Husband], sharedWithConcealedHusband),
            Wife,
            Dean));

        // Visible guest in the room -> FALSE.
        Assert.False(CelFunctions.FinishUnobservable(
            State([Wife, Dean, Sam, Husband, Guest], sharedWithConcealedHusband),
            Wife,
            Dean));

        // Uninvolved visible 3rd man Mike in the room -> FALSE.
        Assert.False(CelFunctions.FinishUnobservable(
            State([Wife, Dean, Sam, Husband, Mike], sharedWithConcealedHusband),
            Wife,
            Dean));
    }

    [Fact]
    public void NoVisibleOutsiders_PassesWithCoParticipantAndConcealedWatcher_AndFailsWithVisibleOutsider()
    {
        var sharedWithConcealedHusband = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("encounter", "enc:1:1"), ("scene", 1m), ("participants", $"{Wife};{Dean};{Sam}")),
            DramaFixtures.MakeFact("c-1", "concealed", 105, ("agent", Husband), ("cover", "dark")),
        };

        // Active co-participant Sam + concealed husband watcher -> TRUE (DQ-10a).
        Assert.True(CelFunctions.NoVisibleOutsiders(
            State([Wife, Dean, Sam, Husband], sharedWithConcealedHusband),
            Wife,
            Dean));

        // Visible uninvolved guest -> FALSE.
        Assert.False(CelFunctions.NoVisibleOutsiders(
            State([Wife, Dean, Sam, Husband, Guest], sharedWithConcealedHusband),
            Wife,
            Dean));

        // Visible uninvolved 3rd man Mike -> FALSE.
        Assert.False(CelFunctions.NoVisibleOutsiders(
            State([Wife, Dean, Sam, Husband, Mike], sharedWithConcealedHusband),
            Wife,
            Dean));
    }

    private static ICelState State(string[] agents, IReadOnlyList<Fact> facts)
    {
        var list = new List<AgentRuntime>(agents.Length);
        foreach (var agent in agents)
        {
            var role = agent switch
            {
                Husband => DramaRoles.Husband,
                Wife => DramaRoles.Wife,
                Guest => "guest",
                _ => DramaRoles.Other,
            };
            list.Add(DramaFixtures.Agent(agent, role, location: "den"));
        }

        var couples = new List<CoupleRuntime>();
        if (agents.Contains(Wife, StringComparer.Ordinal) && agents.Contains(Husband, StringComparer.Ordinal))
        {
            couples.Add(new CoupleRuntime(
                Wife,
                Husband,
                "routine",
                50m,
                50m,
                50m,
                new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                {
                    [Wife] = 50m,
                    [Husband] = 50m,
                }));
        }

        return new StateCelView(
            DramaFixtures.State(agents: list, couples: couples, facts: facts),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
    }
}
