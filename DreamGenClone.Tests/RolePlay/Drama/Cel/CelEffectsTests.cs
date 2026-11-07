using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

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

    private static StateDelta ApplyReject(string source, FakeCelState state, int stepIndex, int clockMinute)
        => Apply(source, state, stepIndex, clockMinute, (root, members) => new NumericSpec(0m, 100m, 2, Overflow.Reject));

    private static StateDelta Apply(string source, FakeCelState state, int stepIndex, int clockMinute, DimensionSpecResolver resolveSpec)
    {
        var counter = 0;
        var context = new EffectContext(stepIndex, clockMinute, "Engine", () => $"f{++counter}");
        return CelEffects.Apply(new[] { CelParser.Parse(source) }, state, Bindings, context, resolveSpec);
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
        Assert.Equal(7, update.UntilStep);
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
