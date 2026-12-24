using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-063: the mode weights come from HER numbers, and the two casts already played must rank differently. The figures below are
/// the handoff's own table (measured on sessions `be1a52d0` and `f04216cc`), plus a loyal cast.
/// </summary>
public sealed class ClaimModesTests
{
    private static readonly ClaimModeSettings Policy = DramaFixtures.ClaimModePolicy();

    private static readonly ClaimModeInput Be1a52d0 = new(
        Conscience: 30.6m,
        BoundaryFirmness: 12.1m,
        Attachment: 10.8m,
        Receptivity: 95.5m,
        Exhibitionism: 87.7m,
        Libido: 86.1m,
        Arrangement: null);

    private static readonly ClaimModeInput F04216cc = new(
        Conscience: 54.6m,
        BoundaryFirmness: 9.8m,
        Attachment: 5.75m,
        Receptivity: 80.1m,
        Exhibitionism: 89.5m,
        Libido: 71.9m,
        Arrangement: null);

    private static readonly ClaimModeInput Loyal = new(
        Conscience: 80m,
        BoundaryFirmness: 80m,
        Attachment: 70m,
        Receptivity: 40m,
        Exhibitionism: 30m,
        Libido: 50m,
        Arrangement: "none");

    [Fact]
    public void TheUninhibitedCast_ReachesSecret()
    {
        var plan = ClaimModes.Compute(Be1a52d0, Policy);

        Assert.Equal(ClaimMode.Secret, plan.Planned);
        Assert.Equal(ClaimMode.Secret, plan.Ordered[0].Mode);
        // The handoff's own order for this cast: secret far above everything, then facade, then include.
        Assert.Equal(ClaimMode.Facade, plan.Ordered[1].Mode);
        Assert.Equal(ClaimMode.Include, plan.Ordered[2].Mode);
        Assert.True(plan.Ordered[0].Weight > plan.Ordered[1].Weight * 2m);
    }

    [Fact]
    public void TheSecondCast_AlsoReachesSecret_AndItsOrderIsTheHandoffs()
    {
        var plan = ClaimModes.Compute(F04216cc, Policy);
        var order = plan.Ordered.Select(weight => weight.Mode).ToList();

        Assert.Equal(ClaimMode.Secret, plan.Planned);
        Assert.True(order.IndexOf(ClaimMode.Secret) < order.IndexOf(ClaimMode.Facade));
        Assert.True(order.IndexOf(ClaimMode.Facade) < order.IndexOf(ClaimMode.TestHim));
        Assert.True(order.IndexOf(ClaimMode.TestHim) < order.IndexOf(ClaimMode.Refuse));
    }

    [Fact]
    public void ALoyalCast_DoesNotReachSecrecy()
    {
        var plan = ClaimModes.Compute(Loyal, Policy);

        Assert.NotEqual(ClaimMode.Secret, plan.Planned);
        Assert.True(
            plan.Planned is ClaimMode.TestHim or ClaimMode.Refuse,
            $"a loyal cast decided {plan.Planned}");
        Assert.DoesNotContain("already willing", plan.DispositionNote, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnAppetiteWife_IsNeverToldToHesitateForPermission()
    {
        var note = ClaimModes.Compute(Be1a52d0, Policy).DispositionNote;

        Assert.Contains("already willing", note, StringComparison.Ordinal);
        Assert.Contains("about who sees", note, StringComparison.Ordinal);
    }

    [Fact]
    public void ALoyalWife_IsToldHerFirstMoveIsToFindOutWhatHeThinks()
    {
        var note = ClaimModes.Compute(Loyal, Policy).DispositionNote;

        Assert.Contains("not willing", note, StringComparison.Ordinal);
        // A firm boundary may refuse rather than probe; both notes are the loyal note, and neither lets her be willing.
        Assert.DoesNotContain("already willing", note, StringComparison.Ordinal);
    }

    [Fact]
    public void NoArrangement_IsNoStandingPermission_NotAnImpossibleOne()
    {
        var weights = ClaimModes.Compute(Be1a52d0, Policy).Ordered;

        var permitted = Assert.Single(weights, weight => weight.Mode == ClaimMode.Permitted);
        Assert.True(permitted.Weight > 0m, "arrangement none must never zero the permitted mode");
        // But it is not PLANNED without an arrangement.
        Assert.NotEqual(ClaimMode.Permitted, ClaimModes.Compute(Be1a52d0, Policy).Planned);
    }

    [Fact]
    public void Include_NeedsTheHusbandAxisToHaveMoved()
    {
        var withoutHim = ClaimModes.Compute(Be1a52d0, Policy);
        Assert.NotEqual(ClaimMode.Include, withoutHim.Planned);

        var joining = ClaimModes.Compute(Be1a52d0 with { HusbandJoins = true }, Policy);
        Assert.Equal(ClaimMode.Include, joining.Planned);
    }

    [Fact]
    public void Permitted_IsPlannedOnlyWithAnArrangement()
    {
        var arranged = ClaimModes.Compute(
            Be1a52d0 with
            {
                Arrangement = "he likes to watch",
                HusbandJoins = true,
            },
            Policy);

        Assert.Equal(ClaimMode.Include, arranged.Planned);
        Assert.True(
            arranged.Ordered.Any(weight => weight.Mode == ClaimMode.Permitted && weight.Weight > 0m));
    }

    [Fact]
    public void MissingClaimModeSettings_FailsDramaCfg002()
    {
        var error = Assert.Throws<DramaConfigurationException>(() => ClaimModes.Compute(Be1a52d0, null!));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("claimModes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoredClaimModeSettings_DriveBonusesAndArrangementWeights()
    {
        var custom = Policy with
        {
            FacadeThemeBonus = 150m,
            PermittedArrangementWeight = 200m,
            PermittedNoArrangementWeight = 7m,
        };

        var facadePlan = ClaimModes.Compute(Be1a52d0 with { FacadeThemeLive = true }, custom);
        Assert.Equal(ClaimMode.Facade, facadePlan.Planned);
        Assert.Equal(7m, facadePlan.Ordered.Single(weight => weight.Mode == ClaimMode.Permitted).Weight);

        var arrangedPlan = ClaimModes.Compute(Be1a52d0 with { Arrangement = "open marriage" }, custom);
        Assert.Equal(ClaimMode.Permitted, arrangedPlan.Planned);
        Assert.Equal(200m, arrangedPlan.Ordered.Single(weight => weight.Mode == ClaimMode.Permitted).Weight);
    }

    [Fact]
    public void EveryModeTag_IsTheFactVocabulary()
    {
        Assert.Equal("secret", ClaimModes.Tag(ClaimMode.Secret));
        Assert.Equal("test-him", ClaimModes.Tag(ClaimMode.TestHim));
        Assert.Equal("refuse", ClaimModes.Tag(ClaimMode.Refuse));
        Assert.Equal("facade", ClaimModes.Tag(ClaimMode.Facade));
        Assert.Equal("permitted", ClaimModes.Tag(ClaimMode.Permitted));
        Assert.Equal("include", ClaimModes.Tag(ClaimMode.Include));
    }

    // D-154 (2026-12-01): the live-theme flag reads the journal's own vocabulary. Measured defect: session 882f9755
    // step 6 - the previous reading scanned fact ids for the prefix "theme." (with a dot), which the engine's
    // hyphenated "theme-ignited" can never match, so the sanctioned night's live stag-vixen theme lifted the include
    // mode by nothing and the claim planned her refusal.
    [Fact]
    public void ThemeLive_ReadsTheJournaledIgnitionFact()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("t1", "theme-ignited", 1200, ("theme", "stag-vixen")),
            DramaFixtures.MakeFact("t2", "theme-window", 1200, ("theme", "stag-vixen")),
        };

        Assert.True(ClaimModes.ThemeLive(facts, "stag-vixen"));
        Assert.False(ClaimModes.ThemeLive(facts, "public-facade"));
        Assert.False(ClaimModes.ThemeLive(Array.Empty<Fact>(), "stag-vixen"));
    }

    [Fact]
    public void ThemeLive_MatchesTheFamilyNotThePresenceOfAnyThemeFact()
    {
        var otherFamily = new[] { DramaFixtures.MakeFact("t1", "theme-ignited", 1200, ("theme", "wife-reawakening")) };

        Assert.False(ClaimModes.ThemeLive(otherFamily, "stag-vixen"));
    }
}
