using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Social;

/// <summary>
/// D-064 Task 0 (2026-11-26): THE DRIFT MUST REACH THE STATE. In session `be1a52d0` her arousal went 25.00 → 24.75 across
/// twelve beats while `drift.affect.arousal-proximity` is **+75/hour** and the beats were 6-17 minutes, so the rule should have
/// added 7-21 arousal per beat. It added nothing. These tests use the REAL pack rules and the real applier to find out which of
/// the handoff's candidates is true before anything is built on top of drift.
/// </summary>
public sealed class DriftReachesStateTests
{
    private static readonly IReadOnlyList<DriftRuleEntry> Rules = LoadDriftRules();

    [Fact]
    public void AProximityFact_OnTheWifesSide_MakesArousalDrift()
    {
        var result = ApplyProximity(fact: WifeIsA, elapsedHours: 0.25m);

        var arousal = Assert.Single(
            result.DimensionUpdates,
            update => update.Path.EndsWith("affect.arousal", StringComparison.Ordinal));
        Assert.True((arousal.After - arousal.Before) > 0m, $"arousal drift was {(arousal.After - arousal.Before)}; applied rules: {string.Join(", ", result.Applications.Select(application => application.RuleId))}; a +75/hour rule over 15 minutes must be positive");
    }

    [Fact]
    public void AProximityFact_RecordedWithTheWifeAsThePartner_AlsoDriftsArousal()
    {
        // The measured shape: the extraction writes forbidden-touch{a: <the other man>, b: <the wife>}. A rule keyed only on
        // `{a: self}` cannot see it, which is one of the handoff's candidates and the most likely one.
        var result = ApplyProximity(fact: WifeIsB, elapsedHours: 0.25m);

        Assert.Contains(
            result.DimensionUpdates,
            update => update.Path.EndsWith("affect.arousal", StringComparison.Ordinal) && (update.After - update.Before) > 0m);
    }

    [Fact]
    public void AProximityFact_BetweenTheWifeAndTheOtherMan_DoesNotDriftTheHusband()
    {
        // D-293 (2026-12-09): the binding names the OTHER MAN, not "anyone". A touch between Dean and Becky is her
        // exposure; it must not read as Ken's. The husband's own arousal still decays, only the proximity gain is denied.
        var result = ApplyProximity(fact: WifeIsB, elapsedHours: 0.25m, target: "ken");

        Assert.DoesNotContain(result.Applications, application => application.RuleId == "drift.affect.arousal-proximity");
    }

    [Fact]
    public void AProximityFact_WithTheWifeAsThePartner_MovesHerBoundaryAndConscience()
    {
        // D-293: the same both-order predicate drives the three disposition drifts, not only arousal.
        var result = ApplyProximity(fact: WifeIsB, elapsedHours: 0.5m);

        Assert.Contains(
            result.DimensionUpdates,
            update => update.Path == "agent.becky.disposition.boundaryFirmness" && update.After < update.Before);
        Assert.Contains(
            result.DimensionUpdates,
            update => update.Path == "agent.becky.disposition.conscience" && update.After < update.Before);
    }

    [Fact]
    public void NoProximityFact_GetsNoProximityGain()
    {
        // D-064 part 3 (2026-11-26): the decay is now a PULL TOWARD A RESTING POINT derived from disposition, so with no
        // proximity fact arousal still moves - toward where her stats put it, which can be up or down. What must not happen is
        // the proximity GAIN: without a fact the movement must be strictly smaller than the same state with one.
        static decimal ArousalDelta(DriftResult result)
        {
            var update = Assert.Single(result.DimensionUpdates, u => u.Path.EndsWith("affect.arousal", StringComparison.Ordinal));
            return update.After - update.Before;
        }

        var without = ArousalDelta(ApplyProximity(fact: null, elapsedHours: 0.25m));
        var with = ArousalDelta(ApplyProximity(fact: WifeIsA, elapsedHours: 0.25m));

        Assert.True(with > without, $"a proximity fact must add more than the resting pull: with {with}, without {without}");
    }

    [Fact]
    public void TheElapsedHoursAreHours_NotMinutes()
    {
        // 15 minutes of a +75/hour rule is +18.75; if elapsedHours were minutes the same call would ask for +1125.
        var result = ApplyProximity(fact: WifeIsA, elapsedHours: 0.25m);
        var arousal = Assert.Single(result.DimensionUpdates, update => update.Path.EndsWith("affect.arousal", StringComparison.Ordinal));

        Assert.InRange((arousal.After - arousal.Before), 1m, 30m);
    }

    [Fact]
    public void TheProximityPredicateIsTrue_WithAFreshFact()
    {
        // The decisive check behind the failing drift test: is the RULE's own applies expression true for this state, or is the
        // applier dropping it? If this passes and the drift does not, the fault is in the applier; if it fails, the fault is in
        // the fact the test planted or in how the view exposes facts.
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("ft-1", "forbidden-touch", 295, ("a", "becky"), ("b", "dean")),
        };
        var state = DramaFixtures.State(agents: DramaFixtures.DefaultAgents(), facts: facts);
        // D-064 part 3: the decays are proportional to a RESTING point derived from disposition, so the fixture must carry the
        // dimensions that resting point reads - genesis writes all of them.
        foreach (var agent in state.Agents.Values)
        {
            agent.Dims["sex.libido"] = 50m;
            agent.Dims["disposition.receptivity"] = 50m;
            agent.Dims["disposition.attachment"] = 40m;
            agent.Dims["disposition.conscience"] = 50m;
            agent.Dims["disposition.boundaryFirmness"] = 50m;
        }

        var view = DramaFixtures.View(state);
        var rule = Assert.Single(Rules, candidate => candidate.Id == "drift.affect.arousal-proximity");

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["self"] = "becky", ["other"] = "dean" };
        var parsed = CelParser.Parse(rule.Payload.Applies!);
        CelTypeChecker.Check(parsed, new CelContext(CelContextKind.DriftRule, new HashSet<string>(StringComparer.Ordinal) { "self", "other" }));
        var applies = CelEvaluator.Evaluate(parsed, view, bindings);

        Assert.Equal(true, applies);
    }
    private const string WifeIsA = "a";
    private const string WifeIsB = "b";

    private static DriftResult ApplyProximity(string? fact, decimal elapsedHours, string target = "becky")
    {
        var facts = new List<Fact>();
        if (fact is not null)
        {
            var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = fact == WifeIsA ? "becky" : "dean",
                ["b"] = fact == WifeIsA ? "dean" : "becky",
            };
            facts.Add(DramaFixtures.MakeFact("ft-1", "forbidden-touch", 295, [.. args.Select(pair => (pair.Key, pair.Value))]));
        }

        var state = DramaFixtures.State(agents: DramaFixtures.DefaultAgents(), facts: facts);
        // D-064 part 3: the decays are proportional to a RESTING point derived from disposition, so the fixture must carry the
        // dimensions that resting point reads - genesis writes all of them.
        foreach (var agent in state.Agents.Values)
        {
            agent.Dims["sex.libido"] = 50m;
            agent.Dims["disposition.receptivity"] = 50m;
            agent.Dims["disposition.attachment"] = 40m;
            agent.Dims["disposition.conscience"] = 50m;
            agent.Dims["disposition.boundaryFirmness"] = 50m;
        }

        var view = DramaFixtures.View(state);
        var bindings = DriftApplier.BindingsFor(
            Rules,
            state.Agents.Values.ToList(),
            state.Dyads.Values.ToList(),
            state.Couples.Values.ToList());

        var result = DriftApplier.Apply(
            elapsedHours,
            Rules,
            bindings.Where(binding => binding.TargetId == target).ToList(),
            view,
            2,
            300,
            () => "drift:1");

        return result;
    }

    private static IReadOnlyList<DriftRuleEntry> LoadDriftRules()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "DriftRule");
        var rules = new List<DriftRuleEntry>();
        foreach (var file in Directory.EnumerateFiles(directory, "drift.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (DriftRule)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            rules.Add(new DriftRuleEntry(entry.EntryId, payload));
        }

        return rules;
    }
}
