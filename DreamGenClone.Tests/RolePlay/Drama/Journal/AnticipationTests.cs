using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-301 (2026-12-10): the deferred appointment's skipped passage is her waiting. The anticipation pass raises her
/// <c>need.climax</c> and <c>affect.tension</c> with the skipped hours and adds back the arousal the ordinary decay took,
/// so a five-hour skip holds her where the social window left her instead of cooling her by ten points.
/// </summary>
public sealed class AnticipationTests
{
    [Fact]
    public void ASkippedPassage_RaisesNeedAndTension_AndHoldsArousal()
    {
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent("becky", "wife", arousal: 40m)]);
        state.Agents["becky"].Dims["need.climax"] = 50m;
        state.Agents["becky"].Dims["affect.tension"] = 20m;

        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(300, 0, 0, TimeSource.Skip, null, 300),
        };

        var updates = Anticipation.Apply(plan, state);

        Assert.Contains(updates, update => update.Path == "agent.becky.need.climax" && update.After == 55m);
        Assert.Contains(updates, update => update.Path == "agent.becky.affect.tension" && update.After == 25m);
        Assert.Contains(updates, update => update.Path == "agent.becky.affect.arousal" && update.After == 50m);
    }

    [Fact]
    public void AnOrdinaryBeat_AddsNothing()
    {
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", "wife", arousal: 40m)]);
        state.Agents["becky"].Dims["need.climax"] = 50m;

        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(20, 10, 30, TimeSource.Draw),
        };

        Assert.Empty(Anticipation.Apply(plan, state));
    }

    [Fact]
    public void ASkipWithNoMinutes_AddsNothing()
    {
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", "wife", arousal: 40m)]);
        state.Agents["becky"].Dims["need.climax"] = 50m;

        var plan = DramaFixtures.Plan("party.smalltalk") with
        {
            Time = new BeatTime(0, 0, 0, TimeSource.Skip),
        };

        Assert.Empty(Anticipation.Apply(plan, state));
    }
}
