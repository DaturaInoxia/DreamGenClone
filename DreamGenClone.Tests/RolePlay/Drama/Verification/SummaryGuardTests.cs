using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// D-315 (2026-12-11, session 6b17084d step 14): the close recap is fed into the next beat's scene memory. When the beat
/// forbids a discovery ("a discovery of the affair"), a recap that says "Ken walked in on…" must be discarded; when the
/// beat's own contract decides the discovery (`watch.confront`), it is allowed.
/// </summary>
public sealed class SummaryGuardTests
{
    [Fact]
    public void AConcealedWatcherRecapThatSaysHeWalkedInOnThem_IsForbidden()
    {
        var plan = Plan("conceal.watcher.follow", ["a discovery of the affair"]);

        var reason = SummaryGuard.Forbidden(
            plan,
            "Ken walked in on Becky and Dean in the walled garden pergola and went in to face them.");

        Assert.NotNull(reason);
        Assert.Contains("discovery", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheConfrontBeatsOwnDiscovery_IsExempt()
    {
        var plan = Plan(
            "watch.confront",
            ["a discovery of the affair the beat did not decide (the watch.confront beat's own discovery is the exception)"]);

        Assert.Null(SummaryGuard.Forbidden(
            plan,
            "Ken walked in on Becky and Dean in the walled garden pergola; the finish and the discovery were one moment."));
    }

    [Fact]
    public void ARecapOfTheConcealedWatchWithoutADiscovery_IsAllowed()
    {
        var plan = Plan("conceal.watcher.follow", ["a discovery of the affair"]);

        Assert.Null(SummaryGuard.Forbidden(
            plan,
            "Ken followed them into the garden and watched from the dark without either of them noticing."));
    }

    [Fact]
    public void ABeatWithoutTheDiscoveryMustNot_IsAllowed()
    {
        var plan = Plan("act.ladder", []);

        Assert.Null(SummaryGuard.Forbidden(plan, "Ken walked in on Becky and Dean in the garden."));
    }

    private static DreamGenClone.Domain.RolePlay.Drama.Director.StepPlan Plan(
        string storyletId,
        IReadOnlyList<string> mustNot)
        => DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract("becky", mustNot: mustNot)),
            ],
            storyletId: storyletId);
}
