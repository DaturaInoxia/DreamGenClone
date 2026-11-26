using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// A MODEL MUST-NOT IS CORROBORATED OR IT IS NOT A VIOLATION (2026-11-27).
/// <para>
/// Real night <c>51000933</c> committed eleven <c>DRAMA-VER-002</c> deviations, and reading their quoted prose showed the
/// model claiming things the page did not say: beat 21's clause was <c>'a kiss'</c> with the prose "He pulled out and
/// stepped back…", and beat 22's <c>'physical contact with anyone'</c> matched on "Ken unlocked the door and held it for
/// her". The model is a good reader of meaning and a poor one of wording.
/// </para>
/// <para>
/// So its claim is treated exactly as its BOUNDARY claim already is: kept only when the deterministic matcher finds the
/// clause on the page. The deterministic verifier's own verdicts are self-confirming and pass untouched.
/// </para>
/// </summary>
public sealed class MustNotCorroborationTests
{
    [Fact]
    public void AModelClaimWhoseClauseIsNotOnThePage_IsNotConfirmed()
    {
        var plan = Plan(mustNot: ["a kiss"]);
        var claim = Claim("Priya leaned in and the whole room went quiet.");

        Assert.False(MustNotDeviations.Corroborated(claim, plan, "He pulled out and stepped back, and Becky straightened."));
    }

    [Fact]
    public void AModelClaimWhoseClauseIsOnThePage_IsConfirmed()
    {
        var plan = Plan(mustNot: ["a kiss"]);
        var claim = Claim("there was a kiss before she stepped away");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "He crosses the room and there is a kiss before she steps away."));
    }

    [Fact]
    public void TheDeterministicVerifiersOwnVerdict_IsSelfConfirming()
    {
        var plan = Plan(mustNot: ["a kiss"]);
        var deterministic = new VerificationViolation(
            "scene",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustNotPresent,
                "the render carries the forbidden clause 'a kiss' (kiss); it matched as a phrase."));

        Assert.True(MustNotDeviations.Corroborated(deterministic, plan, "nothing of the sort happens here"));
    }

    [Fact]
    public void ABeatWithNoMustNotClauses_CannotBeCorroboratedAgainst_SoTheClaimStands()
    {
        var plan = Plan(mustNot: []);
        var claim = Claim("something forbidden");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "anything at all"));
    }

    /// <summary>The journaled record of a dropped claim: it names the clause, the beat and the model's own quote.</summary>
    [Fact]
    public void TheDroppedClaim_IsStillRecordedByName()
    {
        var plan = Plan(mustNot: ["a kiss"]);
        var claim = Claim("Priya leaned in");

        var evidence = MustNotDeviations.UncorroboratedEvidence(claim, plan, "He pulled out and stepped back.");

        Assert.Contains("DRAMA-VER-003 mustNotUncorroborated", evidence, StringComparison.Ordinal);
        Assert.Contains("'a kiss'", evidence, StringComparison.Ordinal);
        Assert.Contains("Priya leaned in", evidence, StringComparison.Ordinal);
        Assert.Contains("NOT kept", evidence, StringComparison.Ordinal);
    }

    private static VerificationViolation Claim(string quote)
        => new(
            "scene",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(VerificationKinds.MustNotPresent, quote));

    private static StepPlan Plan(IReadOnlyList<string> mustNot)
        => DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract("becky", mustNot: mustNot, wordMin: 1, wordMax: 4000)),
            ]);
}
