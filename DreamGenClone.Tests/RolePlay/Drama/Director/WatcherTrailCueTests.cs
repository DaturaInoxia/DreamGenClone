using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-487 (operator report, run 8 85f9b71c, 2026-12-19): the watcher's pre-act catch-up is reserved on the pair's
/// slip-away/overheard HISTORY, not only the previous step, so a released voyeur watcher catches up with later
/// encounters too. The trail content's own cue and this engine cue now read the same facts.
/// </summary>
public sealed class WatcherTrailCueTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void ARepeatCatchUp_IsPending_WhenThePairAreTogetherAwayFromAnUnconcealedWatcher()
    {
        var facts = new List<Fact>
        {
            FactAt(8, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed")),
        };
        var agents = Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden);

        // A slip-away in the first encounter, an unconcealed husband elsewhere, the pair together again: the second
        // encounter gets its own catch-up (the trail's own preconditions still decide whether he is disposed).
        Assert.True(WatcherTrailCue.Pending(facts, agents, stepIndex: 30, DramaFixtures.PostEncounterPolicy()));

        // Currently concealed: no second conceal; the follow/take cover that.
        facts.Add(FactAt(25, "concealed", ("agent", Husband), ("cover", "dark")));
        Assert.False(WatcherTrailCue.Pending(facts, agents, stepIndex: 30, DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void ASecondEncounterPerceivedDeparture_AfterAReturn_IsAPendingCatchUp()
    {
        // D-621 R2-05: the return releases the earlier slip cue, and the next encounter's perceived departure re-arms it.
        var facts = new List<Fact>
        {
            FactAt(10, "aftermath", ("a", Wife), ("kind", "return")),
            FactAt(11, "scene-open", ("a", Wife), ("b", Other), ("scene", 2m)),
            FactAt(11, "observed-interaction", ("a", Husband), ("b", Wife), ("kind", "departure"), ("loc", "living-room")),
        };

        Assert.True(WatcherTrailCue.Pending(
            facts,
            Agents(husbandAt: DramaFixtures.Kitchen, otherAt: DramaFixtures.Garden),
            stepIndex: 12,
            DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void ARepeatCatchUp_IsNotPending_WhenHeIsInTheSameRoomOrThePairAreApart()
    {
        var facts = new List<Fact>
        {
            FactAt(8, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed")),
        };

        // Same room as the pair: the take, not the trail.
        Assert.False(WatcherTrailCue.Pending(
            facts,
            Agents(husbandAt: DramaFixtures.Garden, otherAt: DramaFixtures.Garden),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));

        // The pair are not together: nothing to catch up with.
        Assert.False(WatcherTrailCue.Pending(
            facts,
            Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.LivingRoom),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void ARepeatCatchUp_NeedsTheCue_AndAFreshCueIsPendingOnTheNextStep()
    {
        // No slip-away/overheard in history: no catch-up, whatever the locations.
        Assert.False(WatcherTrailCue.Pending(
            [],
            Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));

        // A fresh slip on the previous step keeps the original one-shot trigger.
        Assert.True(WatcherTrailCue.Pending(
            [FactAt(29, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed"))],
            Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.LivingRoom),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));

        // The husband's overheard history is the other cue; it also repeats.
        Assert.True(WatcherTrailCue.Pending(
            [FactAt(10, "overheard", ("a", Wife), ("b", Other), ("by", Husband), ("kind", "encounter"), ("what", "their breath"))],
            Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void GenericSoundAndActivePublicCover_DoNotManufactureAPrivateTrail()
    {
        var agents = Agents(DramaFixtures.LivingRoom, DramaFixtures.Garden);
        Assert.False(WatcherTrailCue.Pending(
            [FactAt(29, "overheard", ("a", Wife), ("by", Husband), ("what", "her laugh"))],
            agents, 30, DramaFixtures.PostEncounterPolicy()));
        Assert.False(WatcherTrailCue.Pending(
            [
                FactAt(28, "cover", ("a", Wife), ("b", Other), ("kind", "table"), ("scope", "facade")),
                FactAt(29, "overheard", ("a", Wife), ("b", Other), ("by", Husband), ("kind", "encounter")),
            ], agents, 30, DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void AFreshPerceivedDepartureWithAnUnknownDestination_ArmsTheCatchUp()
    {
        // D-621n / F16 (operator report, f16be111 step 11): the husband heard the pair leave (observed-interaction
        // departure) but the cue carries loc=unknown. The perceived departure is still the catch-up cue; the trail
        // contract states how he knows the place. Before D-621n this returned false and the trail never reserved.
        var facts = new List<Fact>
        {
            FactAt(
                29,
                "observed-interaction",
                ("a", Husband),
                ("b", Wife),
                ("c", Other),
                ("kind", "departure"),
                ("loc", "unknown")),
        };

        Assert.True(WatcherTrailCue.Pending(
            facts,
            Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden),
            stepIndex: 30,
            DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void ARepeatCatchUp_DoesNotFire_BeforeThePreviousEncountersReturn()
    {
        // D-488 (run 10 b1aa840f step 13): after the watcher-return released the husband, the repeat cue re-trailed him
        // on the very next step, before the wife's own return. The repeat belongs to the next encounter: the previous
        // finish must already have the wife's return.
        var facts = new List<Fact>
        {
            FactAt(8, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed")),
            FactAt(10, "finish", ("a", Other), ("b", Wife)),
            FactAt(12, "watcher-returned", ("a", Husband)),
        };
        var agents = Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden);
        Assert.False(WatcherTrailCue.Pending(facts, agents, stepIndex: 13, DramaFixtures.PostEncounterPolicy()));

        facts.Add(FactAt(14, "aftermath", ("a", Wife), ("kind", "return")));
        // D-489: the post window is active right after the wife's return; the next catch-up waits for its exit.
        Assert.False(WatcherTrailCue.Pending(facts, agents, stepIndex: 15, DramaFixtures.PostEncounterPolicy()));

        // D-621 IG-03: the pre-return slip is stale after the return; a fresh slip re-arms the cue.
        facts.Add(FactAt(18, "slipped-away", ("a", Wife), ("b", Other), ("how", "slipped")));
        facts.Add(FactAt(19, "got-away", ("a", Wife), ("what", "she got away with it")));
        Assert.True(WatcherTrailCue.Pending(facts, agents, stepIndex: 20, DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void ARepeatCatchUp_DoesNotFire_InsideThePostEncounterWindow()
    {
        // D-489 (run 11 25b35ab5 step 18): the repeat cue fired in the post window (return 15 -> compose 16 -> world 17)
        // and its reservation ran before the post phase's other-man-away filter, leaving no eligible storylet.
        var facts = new List<Fact>
        {
            FactAt(8, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed")),
            FactAt(12, "finish", ("a", Other), ("b", Wife)),
            FactAt(15, "aftermath", ("a", Wife), ("kind", "return")),
            FactAt(16, "returned-composed", ("a", Wife), ("b", Husband), ("what", "composed")),
            FactAt(17, "scene-beat", ("code", "world.movement.wife-garden")),
        };
        var agents = Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden);
        Assert.False(WatcherTrailCue.Pending(facts, agents, stepIndex: 18, DramaFixtures.PostEncounterPolicy()));

        // D-621 IG-03: after the return the old slip is history; a fresh slip after the window re-arms the catch-up.
        facts.Add(FactAt(18, "slipped-away", ("a", Wife), ("b", Other), ("how", "slipped")));
        facts.Add(FactAt(19, "got-away", ("a", Wife), ("what", "she got away with it")));
        Assert.True(WatcherTrailCue.Pending(facts, agents, stepIndex: 20, DramaFixtures.PostEncounterPolicy()));
    }

    [Fact]
    public void WatcherTrailCue_RequiresPostEncounterSettings_AndAgreesWithCustomMaxBeats()
    {
        const int returnStep = 15;
        var facts = new List<Fact>
        {
            FactAt(8, "slipped-away", ("a", Wife), ("b", Other), ("how", "unnoticed")),
            FactAt(12, "finish", ("a", Other), ("b", Wife)),
            FactAt(returnStep, "aftermath", ("a", Wife), ("kind", "return")),
            // D-621 IG-03: the old slip is before the return; a fresh slip after the window is the live cue.
            FactAt(returnStep + 10, "slipped-away", ("a", Wife), ("b", Other), ("how", "slipped")),
        };
        var agents = Agents(husbandAt: DramaFixtures.LivingRoom, otherAt: DramaFixtures.Garden);

        var nullError = Assert.Throws<DramaConfigurationException>(
            () => WatcherTrailCue.Pending(facts, agents, stepIndex: returnStep + 11, null!));
        Assert.Equal("DRAMA-CFG-002", nullError.Code);

        // With MaxBeats = 15, returnStep + 11 is STILL inside the active post-encounter window, so both
        // PostEncounterState.Of and WatcherTrailCue.Pending agree (Active == true -> Pending == false).
        var extended = new PostEncounterSettings(MaxBeats: 15, WorldBeatsBeforeRealization: 2);
        var postAtPlus11 = Assert.IsType<PostEncounterState>(
            PostEncounterState.Of(facts, agents, head: returnStep + 11, extended));
        Assert.True(postAtPlus11.Active);
        Assert.False(WatcherTrailCue.Pending(facts, agents, stepIndex: returnStep + 11, extended));

        // With MaxBeats = 10, returnStep + 11 is past the window, so both agree (Active == false -> Pending == true).
        var standard = DramaFixtures.PostEncounterPolicy();
        var standardPost = Assert.IsType<PostEncounterState>(
            PostEncounterState.Of(facts, agents, head: returnStep + 11, standard));
        Assert.False(standardPost.Active);
        Assert.True(WatcherTrailCue.Pending(facts, agents, stepIndex: returnStep + 11, standard));
    }

    private static List<AgentRuntime> Agents(string husbandAt, string otherAt) =>
    [
        DramaFixtures.Agent(Wife, DramaRoles.Wife, location: DramaFixtures.Garden),
        DramaFixtures.Agent(Other, DramaRoles.Other, location: otherAt),
        DramaFixtures.Agent(Husband, DramaRoles.Husband, location: husbandAt),
    ];

    private static Fact FactAt(int stepIndex, string type, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(
            $"f-{stepIndex}-{type}",
            type,
            values,
            "Engine",
            "Public",
            true,
            1200,
            stepIndex,
            false,
            null,
            null);
    }
}
