using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

public sealed class CelEffectsTests
{
    private static readonly IReadOnlyDictionary<string, object> Bindings =
        new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["x"] = "becky",
            ["y"] = "dean",
        };

    private static StateDelta ApplyClamp(string source, FakeCelState state, int stepIndex, int clockMinute)
        => Apply(source, state, stepIndex, clockMinute, DimensionRegistry.ResolveNumericSpec);

    private static StateDelta ApplyAtPlace(string source, FakeCelState state, int stepIndex, int clockMinute, string sceneLocationId)
        => Apply(source, state, stepIndex, clockMinute, DimensionRegistry.ResolveNumericSpec, sceneLocationId);

    private static StateDelta ApplyReject(string source, FakeCelState state, int stepIndex, int clockMinute)
        => Apply(source, state, stepIndex, clockMinute, (root, members) => new NumericSpec(0m, 100m, 2, Overflow.Reject));

    private static StateDelta Apply(
        string source,
        FakeCelState state,
        int stepIndex,
        int clockMinute,
        DimensionSpecResolver resolveSpec,
        string? sceneLocationId = null)
    {
        var counter = 0;
        var context = new EffectContext(stepIndex, clockMinute, "Engine", () => $"f{++counter}")
        {
            SceneLocationId = sceneLocationId,
        };
        return CelEffects.Apply(new[] { CelParser.Parse(source) }, state, Bindings, context, resolveSpec);
    }

    [Fact]
    public void Withdraw_MovesTheHusbandToAnotherAuthoredRoom_NeverOffStage()
    {
        var locations = LocationMap.From(
        [
            new LocationDefinition("living-room", "Living room", null, 40m, ["kitchen"], "Shared.", OwnerRole: "shared"),
            new LocationDefinition("kitchen", "Kitchen", null, 15m, ["living-room"], "Shared.", OwnerRole: "shared"),
            new LocationDefinition("bedroom", "Bedroom", null, 80m, [], "The marriage bed.", OwnerRole: "husband-wife"),
        ]);
        var state = new FakeCelState { StepIndex = 3 };
        foreach (var agent in new[] { "ken", "becky", "dean" })
        {
            state.AddAgent(agent);
            state.SetPresence(agent, "living-room");
        }

        var bindings = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["husband"] = "ken",
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        StateDelta ApplyWidth(string source)
        {
            var context = new EffectContext(3, 900, "Engine", () => "f1") { Locations = locations };
            return CelEffects.Apply(
                new[] { CelParser.Parse(source) },
                state,
                bindings,
                context,
                DimensionRegistry.ResolveNumericSpec);
        }

        var move = Assert.Single(ApplyWidth("withdraw('husband')").Moves);
        Assert.Equal("ken", move.AgentId);
        Assert.Equal("kitchen", move.LocationId);

        var bedroom = Assert.Single(ApplyWidth("withdraw('husband', 'bedroom')").Moves);
        Assert.Equal("bedroom", bedroom.LocationId);
    }

    [Fact]
    public void Set_ClampsToBounds()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 50m);

        var delta = ApplyClamp("set(agent(x).need.intimacy, 150)", state, 0, 0);

        var update = Assert.Single(delta.DimensionUpdates);
        Assert.Equal("agent.becky.need.intimacy", update.Path);
        Assert.Equal(50m, update.Before);
        Assert.Equal(100m, update.After);
    }

    [Fact]
    public void Set_RoundsToTwoDecimals()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 50m);

        var delta = ApplyClamp("set(agent(x).need.intimacy, 12.345)", state, 0, 0);

        Assert.Equal(12.35m, Assert.Single(delta.DimensionUpdates).After);
    }

    [Fact]
    public void Add_ClampsToBounds()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 50m);

        var delta = ApplyClamp("add(agent(x).need.intimacy, 60)", state, 0, 0);

        Assert.Equal(100m, Assert.Single(delta.DimensionUpdates).After);
    }

    [Fact]
    public void Add_RejectThrowsOnOverflow()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 50m);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => ApplyReject("add(agent(x).need.intimacy, 60)", state, 0, 0));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void CameraPlant_WritesTheDeviceAtTheBeatsPlace_NotARecording()
    {
        var state = new FakeCelState();
        state.AddAgent("becky");
        state.SetPresence("becky", "living-room");

        // D-570: the target is the beat's place (the anticipated room the relocation took him to), never the holder's
        // pre-step room. Here he is in the living-room and the plant's target is the garden.
        var delta = ApplyAtPlace("camera_plant(x)", state, 7, 120, "garden");

        var fact = Assert.Single(delta.NewFacts);
        Assert.Equal("camera-planted", fact.FactTypeId);
        Assert.Equal("becky", fact.Args["holder"]);
        Assert.Equal("garden", fact.Args["loc"]);
        Assert.Equal("Backstory", fact.Channel);
        Assert.Equal(7, fact.StepIndex);
        Assert.Equal(120, fact.ClockMinute);
        Assert.DoesNotContain(delta.NewFacts, written => written.FactTypeId == "recorded");
    }

    [Fact]
    public void CameraPlant_FailsLoudlyWithoutABeatPlace()
    {
        var state = new FakeCelState();
        state.AddAgent("becky");
        state.SetPresence("becky", "living-room");

        var ex = Assert.Throws<DramaConfigurationException>(() => ApplyClamp("camera_plant(x)", state, 7, 120));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
        Assert.Contains("beat has no recorded place", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Set_DyadDimension()
    {
        var state = new FakeCelState();
        state.SetDyadDimension("becky", "dean", "trust", 10m);

        var delta = ApplyClamp("set(dyad(x, y).trust, 40)", state, 0, 0);

        var update = Assert.Single(delta.DimensionUpdates);
        Assert.Equal("dyad.becky|dean.trust", update.Path);
        Assert.Equal(10m, update.Before);
        Assert.Equal(40m, update.After);
    }

    [Fact]
    public void Believe_ProducesExactBeliefUpdate()
    {
        var delta = ApplyClamp(
            "believe(x, fact('kissed', {a: y, b: x}), value: true, confidence: 0.8, level: 2, pretence: 'None')",
            new FakeCelState(), 0, 0);

        var update = Assert.Single(delta.BeliefUpdates);
        Assert.Equal("becky", update.HolderId);
        Assert.Equal("kissed(a=dean,b=becky)", update.PropositionKey);
        Assert.True(update.BelievedValue);
        Assert.Equal(0.8m, update.Confidence);
        Assert.Equal(2, update.Level);
        Assert.Equal("None", update.Pretence);
    }

    [Fact]
    public void Fact_BooleanArgument_IsRejectedNamingTheFactTypeAndArg()
    {
        var exception = Assert.Throws<DramaConfigurationException>(
            () => ApplyClamp("fact('kissed', {a: x, hidden: true}, channel: 'Public')", new FakeCelState(), 0, 0));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("kissed", exception.Message, StringComparison.Ordinal);
        Assert.Contains("hidden", exception.Message, StringComparison.Ordinal);
        Assert.Contains("boolean (true)", exception.Message, StringComparison.Ordinal);
        Assert.Contains("engine effect", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Fact_ProducesExactFact()
    {
        var delta = ApplyClamp("fact('kissed', {a: x, b: y}, channel: 'Public')", new FakeCelState(), 3, 42);

        var fact = Assert.Single(delta.NewFacts);
        Assert.Equal("f1", fact.FactId);
        Assert.Equal("kissed", fact.FactTypeId);
        Assert.Equal("becky", fact.Args["a"]);
        Assert.Equal("dean", fact.Args["b"]);
        Assert.Equal("Public", fact.Channel);
        Assert.Equal("Engine", fact.Provenance);
        Assert.Equal(42, fact.ClockMinute);
        Assert.Equal(3, fact.StepIndex);
        Assert.True(fact.Truth);
        Assert.False(fact.IsMilestone);
    }

    [Fact]
    public void Milestone_ProducesMilestoneFactAndUpdate()
    {
        var delta = ApplyClamp("milestone('arc.affair', 'feelings')", new FakeCelState(), 1, 10);

        var update = Assert.Single(delta.MilestoneUpdates);
        Assert.Equal("arc.affair", update.RecognizerId);
        Assert.Equal("feelings", update.MilestoneId);

        var fact = Assert.Single(delta.NewFacts);
        Assert.Equal(update.FactId, fact.FactId);
        Assert.True(fact.IsMilestone);
    }

    [Fact]
    public void Cooldown_Minutes()
    {
        var delta = ApplyClamp("cooldown('kissed', minutes: 30)", new FakeCelState(), 5, 100);

        var update = Assert.Single(delta.CooldownUpdates);
        Assert.Equal("kissed", update.Key);
        Assert.Equal(130, update.UntilMinute);
        Assert.Null(update.UntilStep);
    }

    [Fact]
    public void Cooldown_Steps()
    {
        var delta = ApplyClamp("cooldown('kissed', steps: 2)", new FakeCelState(), 5, 100);

        var update = Assert.Single(delta.CooldownUpdates);
        Assert.Equal("kissed", update.Key);
        // UntilStep is the first ALLOWED step: steps: 2 at step 5 blocks 6 and 7, so it writes 8 (was 7, the same
        // off-by-one the declared-cooldown writer had).
        Assert.Equal(8, update.UntilStep);
        Assert.Null(update.UntilMinute);
    }

    [Fact]
    public void Move_ProducesExactMove()
    {
        var delta = ApplyClamp("move(x, 'bedroom')", new FakeCelState(), 0, 0);

        var move = Assert.Single(delta.Moves);
        Assert.Equal("becky", move.AgentId);
        Assert.Equal("bedroom", move.LocationId);
    }

    [Fact]
    public void MoveTo_MovesTheFirstAgentToTheSecondAgentsLocation()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");
        state.SetPresence("dean", "bedroom");

        var delta = ApplyClamp("move_to(x, y)", state, 0, 0);

        var move = Assert.Single(delta.Moves);
        Assert.Equal("becky", move.AgentId);
        Assert.Equal("bedroom", move.LocationId);
    }

    [Fact]
    public void MoveTo_TargetOffStage_FailsFast()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");
        state.AddAgent("offstage");

        var ex = Assert.Throws<DramaConfigurationException>(
            () => ApplyClamp("move_to(x, 'offstage')", state, 0, 0));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
        Assert.Contains("has no location", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MoveTo_UnknownAgent_FailsFast()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");

        var targetUnknown = Assert.Throws<DramaConfigurationException>(
            () => ApplyClamp("move_to(x, 'nobody')", state, 0, 0));
        Assert.Equal("DRAMA-CEL-003", targetUnknown.Code);

        var sourceUnknown = Assert.Throws<DramaConfigurationException>(
            () => ApplyClamp("move_to('nobody', x)", state, 0, 0));
        Assert.Equal("DRAMA-CEL-003", sourceUnknown.Code);
    }

    [Fact]
    public void MultipleEffects_DeltaIsExact()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 40m);

        var effects = new[]
        {
            CelParser.Parse("add(agent(x).need.intimacy, 10)"),
            CelParser.Parse("move(x, 'bedroom')"),
        };

        var counter = 0;
        var context = new EffectContext(2, 60, "Engine", () => $"f{++counter}");
        var delta = CelEffects.Apply(effects, state, Bindings, context, DimensionRegistry.ResolveNumericSpec);

        Assert.Equal(
            new[] { new DimensionUpdate("agent.becky.need.intimacy", 40m, 50m) },
            delta.DimensionUpdates);
        Assert.Equal(new[] { new MoveUpdate("becky", "bedroom") }, delta.Moves);
        Assert.Empty(delta.NewFacts);
        Assert.Empty(delta.BeliefUpdates);
        Assert.Empty(delta.MilestoneUpdates);
        Assert.Empty(delta.CooldownUpdates);
    }
}
