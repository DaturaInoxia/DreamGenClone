using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-064/D-498: arousal is a proportional pull toward each character's stat-derived resting point. Participants do not
/// receive a special flat suppression branch; missing required resting-point dimensions fails configuration explicitly.
/// </summary>
public sealed class ArousalDriftGuardTests
{
    [Fact]
    public void AnArousalDrift_DoesNotFadeEitherParticipant_ButStillFadesAnUninvolvedAgent()
    {
        var rule = LoadArousalDriftRule();
        var wife = DramaFixtures.Agent("becky", "wife", arousal: 35.2m);
        var other = DramaFixtures.Agent("dean", "other", arousal: 35.2m);
        var guest = DramaFixtures.Agent("guest", "background", arousal: 35.2m, principal: false);
        foreach (var agent in new[] { wife, other, guest })
        {
            agent.Dims["sex.libido"] = 50m;
            agent.Dims["disposition.receptivity"] = 50m;
            agent.Dims["disposition.attachment"] = 40m;
        }
        var step = DramaFixtures.MakeFact(
            "intimacy-1",
            "intimacy-step",
            clockMinute: 444,
            ("a", "becky"),
            ("b", "dean"),
            ("code", "6b"));
        var state = DramaFixtures.State(
            agents: [wife, other, guest],
            facts: [step],
            clockMinute: 457);
        var bindings = DriftApplier.BindingsFor(
            [rule],
            state.Agents.Values.ToList(),
            state.Dyads.Values.ToList(),
            state.Couples.Values.ToList());

        var result = DriftApplier.Apply(
            13m / 60m,
            [rule],
            bindings,
            DramaFixtures.View(state),
            state.StepIndex,
            state.Clock.Minute,
            DramaFixtures.FactIds());

        Assert.Contains(result.DimensionUpdates, update => update.Path == "agent.becky.affect.arousal");
        Assert.Contains(result.DimensionUpdates, update => update.Path == "agent.dean.affect.arousal");

        var guestUpdate = Assert.Single(
            result.DimensionUpdates,
            update => update.Path == "agent.guest.affect.arousal");
        var resting = 5m + (0.33m * 50m) + (0.30m * 50m) - (0.10m * 40m);
        var expected = 35.2m - (0.15m * (35.2m - resting) * 13m / 60m);
        Assert.Equal(expected, guestUpdate.After, 2);
    }

    private static DriftRuleEntry LoadArousalDriftRule()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "DriftRule", "drift.affect.arousal.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var rule = Assert.IsType<DriftRule>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new DriftRuleEntry(entry.EntryId, rule);
    }
}
