using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-498 (operator, 2026-12-19): the arousal fade must not run for either participant of a live intimacy-step. The old
/// rule guarded only <c>intimacy-step {a: self}</c>; the committed fact is <c>{a: wife, b: other}</c>, so the other man
/// was not protected and his arousal fell during the encounter (session 933d9c50 step 40.2: 35.2 in the last committed
/// state, 34.77 after the 13-minute drift, which crossed the old 35/34 AffectMood/D-169 band boundary). The rule now
/// requires the last intimacy-step with <c>a: self</c> AND the last with <c>b: self</c> to be at least 60 minutes old.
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

        Assert.DoesNotContain(result.DimensionUpdates, update => update.Path == "agent.becky.affect.arousal");
        Assert.DoesNotContain(result.DimensionUpdates, update => update.Path == "agent.dean.affect.arousal");

        var guestUpdate = Assert.Single(
            result.DimensionUpdates,
            update => update.Path == "agent.guest.affect.arousal");
        Assert.Equal(35.2m - (2m * 13m / 60m), guestUpdate.After, 2);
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
