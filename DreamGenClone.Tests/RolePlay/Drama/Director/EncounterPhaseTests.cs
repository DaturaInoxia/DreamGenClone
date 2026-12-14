using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// ENCOUNTER-STATE-MACHINE-DESIGN §12: every proposal gets an IntentMatch; an act always serves, an interruption always
/// serves, and a non-act serves only while no act is legal (the warm-up) or as the phase's aftermath.
/// </summary>
public sealed class EncounterPhaseTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void AnAct_ServesTheEncounter_WhenItIsLegal()
    {
        var act = Candidate("act.grind.bare");
        var state = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(act, state));
    }

    [Fact]
    public void ADisplay_ServesTheEncounter_WhenItIsLegal()
    {
        var display = Candidate("display.kneel");
        var state = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(display, state));
    }

    [Fact]
    public void ANonAct_DoesNotServe_WhenAnActIsLegal_AndDoesWhenNoActIs()
    {
        var proposition = Candidate("om.proposition");
        var withAct = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));
        var noAct = new EncounterState(EncounterPhase.None, ActAvailable: false, Intent([]));

        Assert.False(EncounterPhasePolicy.Serves(proposition, withAct));
        Assert.True(EncounterPhasePolicy.Serves(proposition, noAct));
    }

    [Fact]
    public void TheManager_ReportsThePropositionAsNotServing_WhenTheActIsLegal()
    {
        var state = new EncounterState(EncounterPhase.None, ActAvailable: true, Intent([]));

        var verdict = EncounterManager.Check(Candidate("om.proposition"), state, "full", [Wife, Other]);

        Assert.True(verdict.Allowed, "the proposition is legal; the match is data, not a hard veto");
        Assert.False(verdict.IntentMatch);
        Assert.Contains("does not serve", verdict.MatchNote, StringComparison.Ordinal);
    }

    [Fact]
    public void InTheDeferredPhase_ThePartyAndHusbandServe_AndTheActAndPursuitDoNot()
    {
        // D-298 (2026-12-09): a later appointment ends the approach. The ordinary party/husband beats are what serve;
        // the act, the display and the pursuit do not.
        var state = new EncounterState(EncounterPhase.Deferred, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(Candidate("husband.check-in"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.couple-time"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("om.pursue"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("act.gaze"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("display.kneel"), state));
    }

    [Fact]
    public void ADeferredAppointment_HoldsThePhase_UntilItsMinute()
    {
        // The appointment is the newest secret-meeting with an atMinute; the phase holds while the clock is before it.
        var agents = DramaFixtures.DefaultAgents();
        var meeting = DramaFixtures.MakeFact("m1", "secret-meeting", 300, ("a", "becky"), ("b", "dean"), ("atMinute", 400));

        var during = SceneSelectionContext.For([meeting], agents, stepIndex: 5);
        Assert.Equal(EncounterPhase.Deferred, during?.Phase);
        // D-298: the orchestrator reads the minute from the same context to declare the skip.
        Assert.Equal(400, during?.DeferredAtMinute);

        // The clock reaches the appointment: a later fact carries it past 400, and the phase is no longer held.
        var later = DramaFixtures.MakeFact("m2", "world.beat", 420, ("a", "becky"));
        var past = SceneSelectionContext.For([meeting, later], agents, stepIndex: 6);
        Assert.NotEqual(EncounterPhase.Deferred, past?.Phase);
    }

    [Fact]
    public void InTheRebuffedPhase_ThePartyAndHusbandServe_AndTheActAndPursuitDoNot()
    {
        // D-299: a refused explicit approach holds the approach over for a couple of beats, with the same beat law as the
        // deferred appointment.
        var state = new EncounterState(EncounterPhase.Rebuffed, ActAvailable: true, Intent([]));

        Assert.True(EncounterPhasePolicy.Serves(Candidate("husband.check-in"), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate("wife.couple-time"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("om.pursue"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("act.gaze"), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate("display.kneel"), state));
    }

    [Fact]
    public void ARefusedApproach_HoldsThePhase_ForTwoBeats()
    {
        var agents = DramaFixtures.DefaultAgents();
        var rebuff = DramaFixtures.MakeFact(
            "r1",
            "advance-refused",
            300,
            ("a", "dean"),
            ("b", "becky"),
            ("beat", Rebuff.ApproachBeat));

        Assert.Equal(EncounterPhase.Rebuffed, SceneSelectionContext.For([rebuff], agents, stepIndex: 2)?.Phase);
        Assert.NotEqual(EncounterPhase.Rebuffed, SceneSelectionContext.For([rebuff], agents, stepIndex: 6)?.Phase);
    }

    private static EncounterIntent Intent(IReadOnlyList<string> conditions) =>
        new("encounter", "other", "finish", "concealed", 0.7m, conditions);

    private static StoryletEntry Entry(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }

    private static AgentCandidate Candidate(string entryId)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        return new AgentCandidate(Entry(entryId), bindings, Interest: 50m, IntentionStrength: 50m, Salience: 100m);
    }
}
