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

    /// <summary>
    /// 2026-12-08 (session a68df937 step 16): the act's must-not is "he comes" (the climax). The page said "If he comes
    /// back" — the husband returning — and the contiguous matcher fired, spent the repair budget, and the act never
    /// committed. A pronoun + verb clause is a COMPLETE predicate; a motion particle continues a different verb phrase.
    /// </summary>
    [Fact]
    public void HeComesBack_IsNotTheClimax()
    {
        var violations = Verify(
            "<public>If he comes back with a key she will have to answer the door.</public>",
            mustNot: ["he comes"]);

        Assert.DoesNotContain(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void HeComesToHer_IsNotTheClimax()
    {
        var violations = Verify(
            "<public>He comes to her at the hearth and says nothing at all.</public>",
            mustNot: ["he comes"]);

        Assert.DoesNotContain(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void HeComesAtTheEndOfItsClause_IsStillCaught()
    {
        var violations = Verify(
            "<public>She holds him and he comes.</public>",
            mustNot: ["he comes"]);

        Assert.Contains(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void HeComesOnHer_IsStillCaught()
    {
        var violations = Verify(
            "<public>She holds him and he comes on her stomach.</public>",
            mustNot: ["he comes"]);

        Assert.Contains(violations, violation => IsMustNot(violation));
    }

    [Fact]
    public void ANounPhrase_IsNotChangedByThePredicateRule()
    {
        // The predicate rule is scoped to a pronoun + verb; "a kiss on the cheek" is still a kiss.
        var violations = Verify(
            "<public>He gave her a kiss on the cheek and left.</public>",
            mustNot: ["a kiss"]);

        Assert.Contains(violations, violation => IsMustNot(violation));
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
