using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Slice 2: the shared route planner. The selected exposure act's need, the open-frame policy need and the stuck need
/// all decide through this one function; public gaze/display and every non-producer are never routed; a second demand
/// and a missing destination are named ineligible results.
/// </summary>
public sealed class ExposureRoutePlannerTests
{
    private static readonly ExposureRiskReading Risk = new(
        WifeCap: 3,
        StateBonus: 1,
        OtherManDelta: 0,
        HusbandCap: 3,
        ActorCap: 3,
        WifeScore: 66,
        BeliefSource: "last-known",
        BelievedHusbandLocation: "kitchen",
        HusbandKnownAttentive: false,
        OpenKnowledge: false);

    [Fact]
    public void SelectedEncounterAct_WhenBlocked_RoutesViaTheFirstEligibleNamedProducer()
    {
        var act = Load("act.undress");
        var current = Gate(act, allowed: false, requiredCap: 3, placeCap: 2);
        var candidates = new[]
        {
            new ExposureRouteCandidate("brief.slip-away", "garden", Gate(act, allowed: false, requiredCap: 3, placeCap: 2)),
            new ExposureRouteCandidate("wife.get-air", "garden", Gate(act, allowed: true, requiredCap: 3, placeCap: 3)),
        };

        var plan = ExposureRoutePlanner.Plan(act, current, candidates);

        Assert.True(plan.Required);
        Assert.True(plan.Routed);
        Assert.Equal("wife.get-air", plan.RouteStoryletId);
        Assert.Equal("garden", plan.DestinationLocationId);
        Assert.Null(plan.Failure);
        Assert.Equal($"routed {ExposurePolicy.FullUndressFailure} via wife.get-air to garden", plan.Reason);
    }

    [Fact]
    public void NoEligibleProducerOrDestination_IsNamedIneligible()
    {
        var act = Load("act.undress");
        var current = Gate(act, allowed: false, requiredCap: 3, placeCap: 2);

        var plan = ExposureRoutePlanner.Plan(
            act,
            current,
            [new ExposureRouteCandidate("brief.slip-away", "living-room", Gate(act, allowed: false, requiredCap: 3, placeCap: 2))]);

        Assert.True(plan.Required);
        Assert.False(plan.Routed);
        Assert.Equal(ExposureRoutePlanner.NoEligibleRouteFailure, plan.Failure);
        Assert.Equal($"no eligible route producer/destination for {ExposurePolicy.FullUndressFailure}", plan.Reason);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" \t", false)]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData(" \t", true)]
    public void BlockedExposureGate_RequiresFailureReason_WithOrWithoutRoute(string? failure, bool routeAvailable)
    {
        var act = Load("act.undress");
        var current = Gate(act, allowed: false, requiredCap: 3, placeCap: 2) with { Failure = failure };
        var candidates = routeAvailable
            ? new[] { new ExposureRouteCandidate("brief.slip-away", "garden", Gate(act, true, 3, 3)) }
            : Array.Empty<ExposureRouteCandidate>();

        var error = Assert.Throws<DramaConfigurationException>(
            () => ExposureRoutePlanner.Plan(act, current, candidates));

        Assert.Contains("DRAMA-CFG-002", error.Message);
        Assert.Contains(act.Id, error.Message);
        Assert.Contains("failure reason", error.Message);
    }

    [Fact]
    public void BlockedExposureGate_RequiresFailureReason_EvenWhenRouteAlreadyUsed()
    {
        var act = Load("act.undress");
        var current = Gate(act, false, 3, 2) with { Failure = null };

        var error = Assert.Throws<DramaConfigurationException>(
            () => ExposureRoutePlanner.Plan(act, current, [], routeAlreadyUsed: true));

        Assert.Contains("DRAMA-CFG-002", error.Message);
        Assert.Contains(act.Id, error.Message);
    }

    [Fact]
    public void ExposureAct_RequiresLiveGate()
    {
        var act = Load("act.undress");

        var error = Assert.Throws<DramaConfigurationException>(
            () => ExposureRoutePlanner.Plan(act, null, []));

        Assert.Contains("DRAMA-CFG-002", error.Message);
        Assert.Contains(act.Id, error.Message);
    }

    [Fact]
    public void OnceOnly_SecondDemandIsRefusedByName()
    {
        var act = Load("act.bare-skin");
        var current = Gate(act, allowed: false, requiredCap: 2, placeCap: 0);

        var plan = ExposureRoutePlanner.Plan(
            act,
            current,
            [new ExposureRouteCandidate("brief.slip-away", "garden", Gate(act, allowed: true, requiredCap: 2, placeCap: 3))],
            routeAlreadyUsed: true);

        Assert.True(plan.Required);
        Assert.False(plan.Routed);
        Assert.Equal(ExposureRoutePlanner.RouteAlreadyUsedFailure, plan.Failure);
    }

    [Fact]
    public void LegalAct_DoesNotRoute()
    {
        var act = Load("act.undress");
        var plan = ExposureRoutePlanner.Plan(
            act,
            Gate(act, allowed: true, requiredCap: 3, placeCap: 3),
            []);

        Assert.False(plan.Required);
        Assert.False(plan.Routed);
    }

    [Fact]
    public void PublicGaze_DoesNotTriggerAnExposureRoute()
    {
        var act = Load("act.gaze");
        Assert.Null(ExposurePolicy.RequiredCap(act));

        var plan = ExposureRoutePlanner.Plan(
            act,
            null,
            [new ExposureRouteCandidate("brief.slip-away", "garden", null)]);

        Assert.False(plan.Required);
        Assert.False(plan.Routed);
    }

    [Fact]
    public void DisplayRow_DoesNotTriggerAnExposureRoute()
    {
        var display = Load("display.kneel");
        Assert.Null(ExposurePolicy.RequiredCap(display));

        var plan = ExposureRoutePlanner.Plan(
            display,
            null,
            [new ExposureRouteCandidate("brief.slip-away", "garden", null)]);

        Assert.False(plan.Required);
        Assert.False(plan.Routed);
    }

    [Fact]
    public void OpenFramePolicyAndStuckNeed_UseTheSamePlanner()
    {
        var framePlan = ExposureRoutePlanner.Plan(
            selectedAct: null,
            currentGate: null,
            [new ExposureRouteCandidate("world.commit.a-private-room", "garden", null)],
            framePolicyNeedsPrivate: true);
        var stuckPlan = ExposureRoutePlanner.Plan(
            selectedAct: null,
            currentGate: null,
            [new ExposureRouteCandidate("wife.get-air", "garden", null)],
            stuckNeed: true);

        Assert.True(framePlan.Routed);
        Assert.Equal("world.commit.a-private-room", framePlan.RouteStoryletId);
        Assert.Equal("routed the frame policy via world.commit.a-private-room to garden", framePlan.Reason);
        Assert.True(stuckPlan.Routed);
        Assert.Equal("wife.get-air", stuckPlan.RouteStoryletId);
        Assert.Equal("routed the stuck need via wife.get-air to garden", stuckPlan.Reason);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FramePolicyAndStuckNeed_DoNotRequireFailureForNonExposureAct(bool framePolicy)
    {
        var act = Load("act.gaze");
        var unrelatedGate = Gate(act, false, 0, 0) with { Failure = null };
        var plan = ExposureRoutePlanner.Plan(
            act,
            unrelatedGate,
            [new ExposureRouteCandidate("wife.get-air", "garden", null)],
            framePolicyNeedsPrivate: framePolicy,
            stuckNeed: !framePolicy);

        Assert.True(plan.Routed);
        Assert.Equal(framePolicy
            ? "routed the frame policy via wife.get-air to garden"
            : "routed the stuck need via wife.get-air to garden", plan.Reason);
    }

    [Theory]
    [InlineData(true, "frame-policy")]
    [InlineData(false, "stuck")]
    public void FramePolicyAndStuckNeed_WithoutRouteReportTheirOwnReason(bool framePolicy, string need)
    {
        var plan = ExposureRoutePlanner.Plan(
            selectedAct: null,
            currentGate: null,
            [],
            framePolicyNeedsPrivate: framePolicy,
            stuckNeed: !framePolicy);

        Assert.True(plan.Required);
        Assert.False(plan.Routed);
        Assert.Equal(ExposureRoutePlanner.NoEligibleRouteFailure, plan.Failure);
        Assert.Equal($"no eligible route producer/destination for {need}", plan.Reason);
    }

    [Fact]
    public void OnlyRouteProducersAreAccepted()
    {
        var act = Load("act.undress");
        var current = Gate(act, allowed: false, requiredCap: 3, placeCap: 2);

        var plan = ExposureRoutePlanner.Plan(
            act,
            current,
            [
                new ExposureRouteCandidate("act.undress", "garden", Gate(act, allowed: true, requiredCap: 3, placeCap: 3), ProducerAllowed: false),
                new ExposureRouteCandidate("display.kneel", "garden", Gate(act, allowed: true, requiredCap: 3, placeCap: 3), ProducerAllowed: false),
                new ExposureRouteCandidate("brief.slip-away", "garden", Gate(act, allowed: true, requiredCap: 3, placeCap: 3), ProducerAllowed: true),
            ]);

        Assert.Equal("brief.slip-away", plan.RouteStoryletId);
    }

    private static ExposurePolicy.ExposureGateResult Gate(
        StoryletEntry act,
        bool allowed,
        int requiredCap,
        int placeCap)
        => new(
            requiredCap,
            placeCap,
            Risk.ActorCap,
            3,
            allowed,
            allowed ? null : ExposurePolicy.FailureFor(requiredCap),
            Risk);

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, payload);
    }
}
