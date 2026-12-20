using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-325 (operator 2026-12-13: *"he should have full memory of what he saw each act"*). The watcher's memory is derived
/// from the journal, not from a summary: every committed step that carried a <c>WatcherPov</c> position for him, with the
/// act its own <c>act-in-progress</c> fact recorded. Session `0b4c33f8` had five watched acts and his later return read
/// as if he had seen nothing.
/// </summary>
public sealed class WatcherMemoryTests
{
    private const string Ken = "ken";

    [Fact]
    public void WatcherIdsFromPlan_CoversTheAppendedPovAndTheWatcherWatchScene()
    {
        const string plan =
            "{\"storyletId\":\"act.penetrative\",\"positions\":["
            + "{\"agentId\":\"becky\",\"kind\":\"Scene\"},"
            + "{\"agentId\":\"dean\",\"kind\":\"Scene\"},"
            + "{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}";
        Assert.Equal(["ken"], DramaStepOrchestrator.WatcherAgentIdsFromPlan(plan));

        const string conceal =
            "{\"storyletId\":\"conceal.watcher.trail\",\"positions\":["
            + "{\"agentId\":\"ken\",\"kind\":\"Scene\",\"contract\":{\"covertActionIds\":[\"watch\"]}}]}";
        Assert.Equal(["ken"], DramaStepOrchestrator.WatcherAgentIdsFromPlan(conceal));

        const string plain =
            "{\"storyletId\":\"act.bare-skin\",\"positions\":[{\"agentId\":\"becky\",\"kind\":\"Scene\"}]}";
        Assert.Null(DramaStepOrchestrator.WatcherAgentIdsFromPlan(plain));
    }

    [Fact]
    public void TheActsHeWatched_AreJournalOrdered_AndDeduped()
    {
        var acts = DramaStepOrchestrator.WatchedActsFor(
            [
                ("{\"storyletId\":\"act.gaze\",\"positions\":[{\"agentId\":\"becky\",\"kind\":\"Scene\"},{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}",
                    "[{\"factTypeId\":\"act-in-progress\",\"args\":{\"what\":\"looking too long\"}}]"),
                ("{\"storyletId\":\"act.bare-skin\",\"positions\":[{\"agentId\":\"dean\",\"kind\":\"Scene\"}]}", null),
                ("{\"storyletId\":\"act.breast\",\"positions\":[{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}",
                    "[{\"factTypeId\":\"act-in-progress\",\"args\":{\"what\":\"his mouth on her breast\"}}]"),
                ("{\"storyletId\":\"act.breast\",\"positions\":[{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}",
                    "[{\"factTypeId\":\"act-in-progress\",\"args\":{\"what\":\"his mouth on her breast\"}}]"),
            ],
            Ken);

        Assert.Equal(["looking too long", "his mouth on her breast"], acts);
    }

    [Fact]
    public void ADisplayWitnessWithoutWatcherPov_IsNotWatchedEncounterMemory()
    {
        // D-393: the display witness makes the husband Secret, but no WatcherPov was committed for the encounter.
        var display = "{\"storyletId\":\"display.kneel\",\"displayWitness\":{\"husbandAgentId\":\"ken\"},"
            + "\"positions\":[{\"agentId\":\"becky\",\"kind\":\"Scene\"},{\"agentId\":\"ken\",\"kind\":\"Scene\"}]}";
        Assert.False(DramaStepOrchestrator.WatchedEncounterFor([(display, null)], Ken));

        var watchedFinish = "{\"storyletId\":\"finish.him\",\"positions\":["
            + "{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}";
        Assert.True(DramaStepOrchestrator.WatchedEncounterFor([(watchedFinish, null)], Ken));
    }

    [Fact]
    public void OnlyAWatcherPovInAnEarlierEncounter_MakesThisWatchARepeat()
    {
        // D-432: first watch is per encounter, not per beat. A prior WatcherPov in this same encounter does not make the
        // later beat a repeat; one in an earlier encounter does. A display witness is not a watched encounter.
        const string firstEncounter =
            "{\"storyletId\":\"act.penetrative.lap\",\"encounter\":{\"number\":1},\"positions\":["
            + "{\"agentId\":\"ken\",\"kind\":\"WatcherPov\"}]}";
        const string display =
            "{\"storyletId\":\"display.kneel\",\"encounter\":{\"number\":1},\"displayWitness\":{\"husbandAgentId\":\"ken\"},"
            + "\"positions\":[{\"agentId\":\"becky\",\"kind\":\"Scene\"},{\"agentId\":\"ken\",\"kind\":\"Scene\"}]}";

        Assert.False(DramaStepOrchestrator.WatchedEarlierEncounterFor([(firstEncounter, null)], Ken, 1));
        Assert.False(DramaStepOrchestrator.WatchedEarlierEncounterFor([(display, null)], Ken, 2));
        Assert.True(DramaStepOrchestrator.WatchedEarlierEncounterFor([(firstEncounter, null)], Ken, 2));
    }

    [Fact]
    public void TheWifesFirstWithThisMan_RespectsDyadHistory_AndFirstCheatingCountsEarlierOtherManIntimacy()
    {
        // D-434: lovers-before is history with THIS man, not proof of an affair; first cheating is the first other-man
        // intimacy in an earlier encounter. Same-encounter acts do not turn either into a repeat.
        var lovers = DramaFixtures.MakeFact(
            "lovers",
            "lovers-before",
            args: [("a", "becky"), ("b", "dean")]);
        var firstEncounter = DramaFixtures.MakeFact(
            "intimacy-1",
            "intimacy-step",
            args: [("a", "becky"), ("b", "dean"), ("scene", 1m)]);
        var husband = DramaFixtures.MakeFact(
            "intimacy-husband",
            "intimacy-step",
            args: [("a", "becky"), ("b", "ken"), ("scene", 1m)]);

        var loversState = DramaFixtures.State(facts: [lovers]);
        Assert.True(DramaStepOrchestrator.WifeHasBeenWithThisManBefore(loversState, "becky", "dean", 2));
        Assert.False(DramaStepOrchestrator.WifeHasCheatedBefore(loversState, "becky", "ken", 2));

        var sameEncounter = DramaFixtures.State(facts: [firstEncounter, husband]);
        Assert.False(DramaStepOrchestrator.WifeHasBeenWithThisManBefore(sameEncounter, "becky", "dean", 1));
        Assert.False(DramaStepOrchestrator.WifeHasCheatedBefore(sameEncounter, "becky", "ken", 1));

        var nextEncounter = DramaFixtures.State(facts: [firstEncounter, husband]);
        Assert.True(DramaStepOrchestrator.WifeHasBeenWithThisManBefore(nextEncounter, "becky", "dean", 2));
        Assert.True(DramaStepOrchestrator.WifeHasCheatedBefore(nextEncounter, "becky", "ken", 2));
    }

    [Fact]
    public void AStepThatDidNotCarryHisPov_IsNotHisMemory()
    {
        var acts = DramaStepOrchestrator.WatchedActsFor(
            [
                ("{\"storyletId\":\"act.gaze\",\"positions\":[{\"agentId\":\"becky\",\"kind\":\"Scene\"}]}",
                    "[{\"factTypeId\":\"act-in-progress\",\"args\":{\"what\":\"looking too long\"}}]"),
            ],
            Ken);

        Assert.Empty(acts);
    }
}
