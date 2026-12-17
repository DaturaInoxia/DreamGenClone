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
