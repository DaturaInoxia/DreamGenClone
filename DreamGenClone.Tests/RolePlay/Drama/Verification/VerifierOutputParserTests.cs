using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// D-224's sibling (2026-12-07, session c645aadc step 8): the contract's "Staged:" clause is a POSITION/EXPOSURE statement,
/// and a page that stages a different position is a contract contradiction, not ordinary missed flavour. The verifier
/// reports the missed must-include as a Commitment; the parser promotes a violation whose evidence quotes the staging
/// clause to the Staging class, whose policy is RejectStep (repairable), while an ordinary missed must-include stays
/// AcceptWithDeviation.
/// </summary>
public sealed class VerifierOutputParserTests
{
    private const string Scene = "scene";

    [Fact]
    public void AStagingClauseMiss_IsPromotedToTheStagingClass()
    {
        const string response = """
            {"violations":[{"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
            "evidence":"missed clause: Staged: on her back beneath him. Either of them can set the rhythm. - the prose instead: \"he walked her back against the edge of the dresser\" (standing at the dresser, not on her back beneath him)"}]}
            """;

        var violations = VerifierOutputParser.Parse(response, [Scene], out var error);

        Assert.NotNull(violations);
        Assert.Equal(string.Empty, error);
        var violation = Assert.Single(violations!);
        Assert.Equal(VerificationClass.Staging, violation.Class);
    }

    [Fact]
    public void AContinueEncounterMiss_IsPromotedToTheContinuityClass()
    {
        const string response = """
            {"violations":[{"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
            "evidence":"missed clause: Continue: the encounter already open is this beat's scene - the next part of the same act, not a cut back to the party and not a restart of the moment. - the prose instead: \"Deal me in, Marcus. I've been out in the cold long enough,\" and a full cut to the game ending and the walk to the back hall"}]}
            """;

        var violations = VerifierOutputParser.Parse(response, [Scene], out var error);

        Assert.NotNull(violations);
        Assert.Equal(string.Empty, error);
        Assert.Equal(VerificationClass.Continuity, Assert.Single(violations!).Class);
    }

    [Fact]
    public void AContinuationPrefixOnly_IsPromotedToContinuity()
    {
        // D-307 (2026-12-11): the promotion is by the clause's "Continue:" prefix, not the whole sentence.
        const string response = """
            {"violations":[{"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
            "evidence":"missed clause: Continue: the page cut back to the party"}]}
            """;

        var violations = VerifierOutputParser.Parse(response, [Scene], out var error);

        Assert.NotNull(violations);
        Assert.Equal(string.Empty, error);
        Assert.Equal(VerificationClass.Continuity, Assert.Single(violations!).Class);
    }

    [Fact]
    public void AnOrdinaryMissedMustInclude_StaysCommitment()
    {
        const string response = """
            {"violations":[{"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
            "evidence":"missed clause: she says one line a reader could quote back"}]}
            """;

        var violations = VerifierOutputParser.Parse(response, [Scene], out var error);

        Assert.NotNull(violations);
        Assert.Equal(string.Empty, error);
        Assert.Equal(VerificationClass.Commitment, Assert.Single(violations!).Class);
    }

    /// <summary>
    /// 2026-12-08 (session a68df937 step 16): the staging is several must-includes now, and only the short position clause
    /// is the hard one. A model that misses the separate body-naming clause reports a Commitment — repairable, not a
    /// refused act — so a delivered position can never be failed by a body-naming finding.
    /// </summary>
    [Fact]
    public void ABodyNamingMiss_IsNotPromotedToStaging()
    {
        const string response = """
            {"violations":[{"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
            "evidence":"missed clause: Name what is touching what: his cock, her pussy, the hand, the mouth — the body's own word for it. - the prose instead: \"she sank down on him\" (the bodies are not named)"}]}
            """;

        var violations = VerifierOutputParser.Parse(response, [Scene], out var error);

        Assert.NotNull(violations);
        Assert.Equal(string.Empty, error);
        Assert.Equal(VerificationClass.Commitment, Assert.Single(violations!).Class);
    }
}
