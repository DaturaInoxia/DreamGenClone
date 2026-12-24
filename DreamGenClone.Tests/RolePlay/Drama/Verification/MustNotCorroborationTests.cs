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
    public void AnUnmatchedModelClaim_IsNotCorroboratedByAnUnrelatedClauseOnThePage()
    {
        var plan = Plan(mustNot: ["a kiss", "the husband sees the display"]);
        var claim = Claim("the stranger entered");

        Assert.False(MustNotDeviations.Corroborated(claim, plan, "There was a kiss before she left."));
    }

    [Fact]
    public void ResolvingAnUnmatchedModelClaim_LeavesItsClauseUnattributed()
    {
        var plan = Plan(mustNot: ["a kiss", "the husband sees the display"]);
        var claim = Claim("the stranger entered");

        var occurrence = MustNotDeviations.Resolve(claim, plan, "There was a kiss before she left.");

        Assert.Null(occurrence.Clause);
        Assert.Equal("the stranger entered", occurrence.MatchedWords);
    }

    [Fact]
    public void AnUnmatchedFindingStillStandsWhenThePlanContainsAHardMustNot()
    {
        var plan = Plan(mustNot: ["[hard] a stranger watching"]);
        var claim = Claim("the husband is watching");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "Ken is standing by the door."));

        var occurrence = MustNotDeviations.Resolve(claim, plan, "Ken is standing by the door.");
        var instruction = MustNotDeviations.RepairInstruction(claim, plan, "Ken is standing by the door.");

        Assert.Null(occurrence.Clause);
        Assert.Contains("must-not verdict is binding", instruction, StringComparison.Ordinal);
        Assert.Contains("the husband is watching", instruction, StringComparison.Ordinal);
        Assert.DoesNotContain("[hard] a stranger watching", instruction, StringComparison.Ordinal);
    }

    [Fact]
    public void AHardMustNotIsResolvedWhenTheModelNamesItsForbiddenWording()
    {
        const string hardClause = "[hard] a stranger watching";
        var plan = Plan(mustNot: [hardClause]);
        var claim = Claim("a stranger watching");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "Ken is standing by the door."));
        Assert.Equal(hardClause, MustNotDeviations.Resolve(claim, plan, "Ken is standing by the door.").Clause);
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

    /// <summary>
    /// D-510: the hand finish's target ask is detected deterministically, so its finding is self-confirming rather than
    /// discarded for lack of a lexical match.
    /// </summary>
    [Fact]
    public void TheDeterministicHandFinishTargetAsk_IsSelfConfirming()
    {
        var plan = Plan(
            mustNot: [ContractBuilder.HandFinishTargetMustNot],
            mustInclude: [ContractBuilder.HandFinishClauseLead]);
        var deterministic = new VerificationViolation(
            "scene",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustNotPresent,
                $"the render carries the forbidden clause '{ContractBuilder.HandFinishTargetMustNot}' (Where do you want "
                + "it? / In my hand.); the hand finish is the handjob's release, and her hand is not a landing to ask for."));

        Assert.True(MustNotDeviations.Corroborated(deterministic, plan, "She keeps her hand on him."));
    }

    [Fact]
    public void ABeatWithNoMustNotClauses_CannotBeCorroboratedAgainst_SoTheClaimStands()
    {
        var plan = Plan(mustNot: []);
        var claim = Claim("something forbidden");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "anything at all"));
    }

    /// <summary>The journaled record of a dropped claim: it names the clause, the beat and the model's own quote.</summary>
    /// <summary>
    /// D-461 (2026-12-18, session d55745e8 step 5): the watch frame's "he is not spoken to" is a negative must-include.
    /// The model's finding that Dean addressed the witness must stand, and the repair must name the watch clause rather
    /// than falling back to the first unrelated must-not ("a kiss").
    /// </summary>
    [Fact]
    public void TheWatchFramesNotSpokenTo_ConfirmsTheModelFinding_AndRepairsAgainstTheWatchClause()
    {
        const string watchClause =
            "He is in the room and excluded from it: he watches, his hands do not touch her, and he is not spoken to. "
            + "Write what he sees she is doing, not what she feels.";
        var plan = Plan(mustNot: ["a kiss"], mustInclude: [watchClause]);
        var claim = Claim(
            "\"Well. One person is. But he's not going to say anything, are you.\" — Dean speaks to Ken, who the "
            + "contract requires be \"not spoken to\"");

        Assert.True(MustNotDeviations.Corroborated(claim, plan, "The fire cracked. Ken watched."));

        Assert.Equal(watchClause, MustNotDeviations.Resolve(claim, plan, "The fire cracked. Ken watched.").Clause);

        var instruction = MustNotDeviations.RepairInstruction(claim, plan, "The fire cracked. Ken watched.");
        Assert.Contains("He is in the room and excluded from it", instruction, StringComparison.Ordinal);
        Assert.Contains("not spoken to", instruction, StringComparison.Ordinal);
        Assert.DoesNotContain("'a kiss'", instruction, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDroppedClaim_IsRecordedWithoutInventingAClause()
    {
        var plan = Plan(mustNot: ["a kiss"]);
        var claim = Claim("Priya leaned in");

        var evidence = MustNotDeviations.UncorroboratedEvidence(claim, plan, "He pulled out and stepped back.");

        Assert.Contains("DRAMA-VER-003 mustNotUncorroborated", evidence, StringComparison.Ordinal);
        Assert.Contains("no uniquely matching plan clause was identified", evidence, StringComparison.Ordinal);
        Assert.DoesNotContain("'a kiss'", evidence, StringComparison.Ordinal);
        Assert.Contains("Priya leaned in", evidence, StringComparison.Ordinal);
        Assert.Contains("NOT kept", evidence, StringComparison.Ordinal);
    }

    private static VerificationViolation Claim(string quote)
        => new(
            "scene",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(VerificationKinds.MustNotPresent, quote));

    private static StepPlan Plan(IReadOnlyList<string> mustNot, IReadOnlyList<string>? mustInclude = null)
        => DramaVerifyFixtures.Plan(
            positions:
            [
                DramaVerifyFixtures.Position(
                    "becky",
                    DramaVerifyFixtures.Contract(
                        "becky",
                        mustInclude: mustInclude ?? [],
                        mustNot: mustNot,
                        wordMin: 1,
                        wordMax: 4000)),
            ]);
}
