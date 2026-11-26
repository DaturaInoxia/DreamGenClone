using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Social;

public sealed class DriftApplierTests
{
    [Theory]
    [InlineData(1, 52)]
    [InlineData(3, 56)]
    [InlineData(24, 98)]
    public void Apply_ScalesPerHourEffectsByElapsedHours(int hours, int expected)
    {
        var rule = Rule("drift.attention", DriftOwner.Agent, "true", "add(agent(self).need.attention, 2)");
        var state = DramaFixtures.State();
        var view = DramaFixtures.View(state);
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife")], [], []);

        var result = DriftApplier.Apply(hours, [rule], bindings, view, 1, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal("agent.becky.need.attention", update.Path);
        Assert.Equal(50m, update.Before);
        Assert.Equal(expected, update.After);
    }

    [Fact]
    public void Apply_ScalesFractionalHours()
    {
        var rule = Rule("drift.attention", DriftOwner.Agent, "true", "add(agent(self).need.attention, 2)");
        var state = DramaFixtures.State();
        var view = DramaFixtures.View(state);
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife")], [], []);

        var result = DriftApplier.Apply(0.25m, [rule], bindings, view, 1, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal(50.5m, update.After);
    }

    [Fact]
    public void Apply_WithNoElapsedHours_ProducesNothing()
    {
        var rule = Rule("drift.attention", DriftOwner.Agent, "true", "add(agent(self).need.attention, 2)");
        var state = DramaFixtures.State();
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife")], [], []);

        var result = DriftApplier.Apply(0m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds());

        Assert.Empty(result.DimensionUpdates);
        Assert.Empty(result.Applications);
    }

    [Fact]
    public void Apply_SkipsWhenTheRulesOwnAppliesPredicateIsFalse()
    {
        var rule = Rule("drift.attention", DriftOwner.Agent, "agent(self).affect.arousal > 100", "add(agent(self).need.attention, 2)");
        var state = DramaFixtures.State();
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife")], [], []);

        var result = DriftApplier.Apply(3m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds());

        Assert.Empty(result.DimensionUpdates);
    }

    [Fact]
    public void Apply_DyadRuleBindsBothPartners()
    {
        var rule = Rule("drift.trust", DriftOwner.Dyad, "true", "add(dyad(a, b).trust, 1)");
        var state = DramaFixtures.State(dyads: [DramaFixtures.Dyad("becky", "dean")]);
        var bindings = DriftApplier.BindingsFor([rule], [], state.Dyads.Values.ToList(), []);

        var result = DriftApplier.Apply(2m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal("dyad.becky|dean.trust", update.Path);
        Assert.Equal(42m, update.After);
    }

    [Fact]
    public void Apply_CoupleRuleWritesCoupleItems()
    {
        var rule = Rule("drift.satisfaction", DriftOwner.Couple, "true", "add(couple(a, b).intimacy.frequency, 5)");
        var state = DramaFixtures.State(couples: [DramaFixtures.Couple("becky", "ken")]);
        var bindings = DriftApplier.BindingsFor([rule], [], [], state.Couples.Values.ToList());

        var result = DriftApplier.Apply(2m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal("couple.becky|ken.intimacy.frequency", update.Path);
        Assert.Equal(40m, update.After);
    }

    [Fact]
    public void Apply_ClampsAtTheRegistryBound()
    {
        var rule = Rule("drift.extreme", DriftOwner.Agent, "true", "add(agent(self).need.attention, 100)");
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", "wife", attention: 90m)]);
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife", attention: 90m)], [], []);

        var result = DriftApplier.Apply(5m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal(100m, update.After);
    }

    [Fact]
    public void Apply_RejectsAPerHourEffectThatIsNotAnAdd()
    {
        var rule = Rule("drift.set", DriftOwner.Agent, "true", "set(agent(self).need.attention, 5)");
        var state = DramaFixtures.State();
        var bindings = DriftApplier.BindingsFor([rule], [DramaFixtures.Agent("becky", "wife")], [], []);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => DriftApplier.Apply(1m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("perHour[0]", ex.Message);
    }

    [Fact]
    public void Apply_ThrowsForAnUnknownRule()
    {
        var rule = Rule("drift.attention", DriftOwner.Agent, "true", "add(agent(self).need.attention, 2)");
        var state = DramaFixtures.State();
        var bindings = new List<DriftBinding> { new("drift.missing", "becky", new SortedDictionary<string, object> { ["self"] = "becky" }) };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => DriftApplier.Apply(1m, [rule], bindings, DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds()));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    [Fact]
    public void Apply_ThrowsOnNegativeElapsedHours()
    {
        var state = DramaFixtures.State();

        var ex = Assert.Throws<DramaConfigurationException>(
            () => DriftApplier.Apply(-1m, [], [], DramaFixtures.View(state), 1, state.Clock.Minute, DramaFixtures.FactIds()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void BindingsFor_BuildsOneBindingPerOwnerAndNeverCrossesOwnerTypes()
    {
        var agentRule = Rule("drift.attention", DriftOwner.Agent, "true", "add(agent(self).need.attention, 1)");
        var dyadRule = Rule("drift.trust", DriftOwner.Dyad, "true", "add(dyad(a, b).trust, 1)");
        var coupleRule = Rule("drift.frequency", DriftOwner.Couple, "true", "add(couple(a, b).intimacy.frequency, 1)");

        var bindings = DriftApplier.BindingsFor(
            [agentRule, dyadRule, coupleRule],
            [DramaFixtures.Agent("becky", "wife"), DramaFixtures.Agent("dean", "other")],
            [DramaFixtures.Dyad("becky", "dean")],
            [DramaFixtures.Couple("becky", "ken")]);

        Assert.Equal(4, bindings.Count);
        Assert.Equal(2, bindings.Where(binding => binding.RuleId == "drift.attention").Count());
        Assert.Equal("drift.trust", bindings[2].RuleId);
        Assert.Equal("becky|dean", bindings[2].TargetId);
        Assert.Equal("becky|ken", bindings[3].TargetId);
    }

    [Fact]
    public void ArousalDrift_DoesNotFire_WhenARecentIntimacyStepSustainsIt()
    {
        // W2: the SHIPPED rule, not a test copy. Its applies predicate is "nothing sustained it for an hour", so an
        // intimacy-step 20 story minutes ago must suppress the fade even though a full hour elapsed.
        var rule = RealDriftRule("drift.affect.arousal");
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent("becky", "wife", arousal: 40m)],
            facts: [DramaFixtures.MakeFact("f1", "intimacy-step", 280, ("a", "becky"), ("b", "dean"), ("code", "1a"))],
            clockMinute: 300);
        var bindings = DriftApplier.BindingsFor([rule], [state.Agents["becky"]], [], []);

        var result = DriftApplier.Apply(1m, [rule], bindings, DramaFixtures.View(state), 6, state.Clock.Minute, DramaFixtures.FactIds());

        Assert.NotEqual("true", rule.Payload.Applies);
        Assert.Empty(result.Applications);
        Assert.Empty(result.DimensionUpdates);
    }

    [Fact]
    public void ArousalDrift_Fires_WhenNothingHasSustainedItForAnHour()
    {
        // The same shipped rule fires once the sustainer is older than an hour: 100 story minutes here.
        var rule = RealDriftRule("drift.affect.arousal");
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent("becky", "wife", arousal: 40m)],
            facts: [DramaFixtures.MakeFact("f1", "intimacy-step", 200, ("a", "becky"), ("b", "dean"), ("code", "1a"))],
            clockMinute: 300);
        var bindings = DriftApplier.BindingsFor([rule], [state.Agents["becky"]], [], []);

        var result = DriftApplier.Apply(1m, [rule], bindings, DramaFixtures.View(state), 6, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal("agent.becky.affect.arousal", update.Path);
        Assert.Equal(38m, update.After);
    }

    [Fact]
    public void ArousalDrift_DoesNotFire_BelowItsRestingFloor()
    {
        // The floor is part of the predicate: below 5 there is nothing left to fade, so the drift can never pin the
        // dimension at 0. This is the "Arousal fades" sentence read literally, not an unconditional clock.
        var rule = RealDriftRule("drift.affect.arousal");
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent("becky", "wife", arousal: 4m)],
            clockMinute: 300);
        var bindings = DriftApplier.BindingsFor([rule], [state.Agents["becky"]], [], []);

        var result = DriftApplier.Apply(3m, [rule], bindings, DramaFixtures.View(state), 6, state.Clock.Minute, DramaFixtures.FactIds());

        Assert.Empty(result.DimensionUpdates);
    }

    [Fact]
    public void NoiseDrift_DecaysAtTwentyFiveAnHour_AndTheWindowAndCoverDoNotDrift()
    {
        // S3 (SCENE-FRAMING DESIGN E.2): the pair's own noise is the one frame dimension that moves on its own. The
        // shipped rule is -25/hour; half an elapsed hour is -12.5.
        var rule = RealDriftRule("drift.dyad.noise");
        var state = DramaFixtures.State(
            dyads:
            [
                new DyadRuntime(
                    "becky",
                    "dean",
                    null,
                    new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["noise"] = 80m,
                        ["concealment"] = 50m,
                        ["opportunity"] = 60m,
                    }),
            ]);
        var bindings = DriftApplier.BindingsFor([rule], [], [state.Dyads["becky|dean"]], []);

        var result = DriftApplier.Apply(
            0.5m, [rule], bindings, DramaFixtures.View(state), 6, state.Clock.Minute, DramaFixtures.FactIds());

        var update = Assert.Single(result.DimensionUpdates);
        Assert.Equal("dyad.becky|dean.noise", update.Path);
        Assert.Equal(67.5m, update.After);

        // There is deliberately no drift rule for the window or the cover.
        Assert.False(File.Exists(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "DriftRule", "drift.dyad.opportunity.md")));
        Assert.False(File.Exists(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "DriftRule", "drift.dyad.concealment.md")));
    }

    private static DriftRuleEntry RealDriftRule(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "DriftRule", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new DriftRuleEntry(entry.EntryId, (DriftRule)payload);
    }

    private static DriftRuleEntry Rule(string id, DriftOwner owner, string applies, params string[] perHour)
        => new(id, new DriftRule(owner, applies, perHour));
}
