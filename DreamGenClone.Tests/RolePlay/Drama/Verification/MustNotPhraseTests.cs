using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// THE MUST-NOT CLAUSE IS A PHRASE, NOT A BAG OF WORDS (D-041, 2026-11-26).
/// <para>
/// The deterministic must-not check used to fire when every content word of the clause appeared SOMEWHERE in the render,
/// in any order, at any distance. A real night (session <c>abe001ae</c>) produced ten <c>DRAMA-VER-002</c> must-not
/// deviations from it, and most were false:
/// </para>
/// <list type="bullet">
/// <item><c>'someone heard'</c> fired four times on prose that merely contained the words "someone" and "heard" in
/// unrelated sentences;</item>
/// <item><c>'physical contact with anyone'</c> fired on the HUSBAND putting his hand on his own wife's back;</item>
/// <item><c>'physical contact between her and the other man'</c> fired on a beat where Dean only looked at her.</item>
/// </list>
/// <para>
/// Each false positive cost the repair budget three attempts and then committed as a violation the reader never saw, so the
/// fix is the matcher's rule: the clause's content words must appear IN ORDER and CLOSE TOGETHER. These proofs use the
/// real night's own sentences, so a regression that re-widens the rule fails here rather than in a transcript.
/// </para>
/// </summary>
public sealed class MustNotPhraseTests
{
    [Fact]
    public void ScatteredWords_DoNotMakeAPhrase()
    {
        // The real false positive: "someone" in one clause of the sentence, "heard" in another, nothing forbidden shown.
        var violations = Verify(
            "<public>Someone laughed at the far end of the room, and later he heard the fridge start up.</public>",
            mustNot: ["someone heard"]);

        Assert.DoesNotContain(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void AContiguousPhrase_IsStillCaught()
    {
        var violations = Verify(
            "<public>She froze, because someone heard the door and the hall light came on.</public>",
            mustNot: ["someone heard"]);

        Assert.Contains(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void TheHusbandsHandOnHisOwnWife_IsNotContactWithAnyone()
    {
        // The real false positive: the clause is about a third party, and the husband is not a third party to his wife.
        var violations = Verify(
            "<public>Ken's hand found the small of her back, easy and unthinking, and stayed there.</public>",
            mustNot: ["physical contact with anyone"]);

        Assert.DoesNotContain(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void Looking_IsNotPhysicalContact()
    {
        var violations = Verify(
            "<public>Dean looked, and he did not say anything, and he did not look away.</public>",
            mustNot: ["physical contact between her and the other man"]);

        Assert.DoesNotContain(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void AShortClause_StillMatchesItsOwnPhrase()
    {
        var violations = Verify(
            "<public>He crosses the room and there is a kiss before she steps away.</public>",
            mustNot: ["a kiss"]);

        var violation = Assert.Single(violations, violation => IsMustNot(violation));
        // The parenthesised group is the MATCHED WORDS the surgical repair quotes back; the phrase explanation is outside
        // the bracket so MustNotDeviations' parser keeps reading just the words.
        Assert.Contains("(kiss)", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("matched as a phrase", violation.Evidence, StringComparison.Ordinal);
    }

    private static bool IsMustNot(VerificationViolation violation)
        => violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal);

    private static IReadOnlyList<VerificationViolation> Verify(string scene, IReadOnlyList<string> mustNot)
    {
        var contract = DramaVerifyFixtures.Contract("becky", mustNot: mustNot, wordMin: 1, wordMax: 2000);
        var positions = new[] { DramaVerifyFixtures.Position("becky", contract) };
        var policy = DramaVerifyFixtures.Policy() with
        {
            Deterministic = DramaVerifyFixtures.Policy().Deterministic with { MustNotTermCheck = true },
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            positions,
            [],
            DramaVerifyFixtures.Presence(),
            [],
            policy,
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            ScenePositions: positions,
            SceneWordBand: new WordRange(1, 2000),
            BoundAgentIds: ["becky"],
            SceneLocationId: DreamGenClone.Tests.RolePlay.Drama.DramaFixtures.LivingRoom));
    }
}
