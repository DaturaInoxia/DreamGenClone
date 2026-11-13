using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// ARCHITECTURE-V2 12.1a: the shared scene is the step's public prose, so the beat's contract — its word band, its
/// must-include / must-not clauses, its stop condition, and its absent-name/boundary checks — is verified against the
/// SCENE. A position is interiority and hidden action and keeps only perception/containment checks. These tests pin that
/// split: a position's short private monologue is not a Style or Commitment failure, a scene that omits the beat fails,
/// and a position that uses another character's private material still fails the leak class.
/// </summary>
public sealed class SceneVerificationTests
{
    private const string SceneWithExchange =
        "Becky asks Ken how the drive was, and Ken answers that the lanes were slow but the guests are still arriving.";

    [Fact]
    public void SceneMissingTheExchange_IsACommitmentViolationOnTheSceneOnly()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude:
            [
                "Show at least one exchange between Becky and Ken: something one of them says that the other answers.",
            ]);

        var violations = Verify(
            contract,
            "The room was silent and nothing happened at all during the long evening.",
            "<public></public><private>She waits and listens for him.</private>");

        var missing = Assert.Single(
            violations,
            violation => violation.AgentId == DeterministicVerifier.SceneAgentId
                && violation.Class == VerificationClass.Commitment);
        Assert.StartsWith("mustIncludeMissing: ", missing.Evidence, StringComparison.Ordinal);

        // The position is not asked to deliver the exchange: it is interiority only.
        Assert.DoesNotContain(
            violations,
            violation => violation.AgentId == "becky" && violation.Class == VerificationClass.Commitment);
    }

    [Fact]
    public void SceneBelowTheWordBand_IsAStyleViolationOnTheSceneNotOnThePosition()
    {
        var contract = DramaVerifyFixtures.Contract("becky", wordMin: 100, wordMax: 120);

        var violations = Verify(
            contract,
            "The room was quiet and nothing moved.",
            "<public></public><private>She waits and listens for him.</private>");

        Assert.Contains(
            violations,
            violation => violation.AgentId == DeterministicVerifier.SceneAgentId
                && violation.Class == VerificationClass.Style
                && violation.Evidence.StartsWith("wordBandMissed: ", StringComparison.Ordinal));

        // The position's own word band is the scene's; a short private monologue is silence, not a failure.
        Assert.DoesNotContain(
            violations,
            violation => violation.AgentId == "becky" && violation.Class == VerificationClass.Style);
    }

    [Fact]
    public void PositionUsingAnotherPositionsPrivateText_IsALeakViolation()
    {
        const string kensPrivate = "his pulse is loud in his ears";
        var beckyContract = DramaVerifyFixtures.Contract("becky");
        var kenContract = DramaVerifyFixtures.Contract("ken");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [
                DramaVerifyFixtures.Position("becky", beckyContract),
                DramaVerifyFixtures.Position("ken", kenContract),
            ],
            [
                new PositionRender(
                    "becky",
                    "<public>She stands near the window.</public>"
                    + "<private>She hears it: " + kensPrivate + ".</private>"),
                new PositionRender(
                    "ken",
                    "<public>He stays by the door.</public><private>" + kensPrivate + "</private>"),
            ],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(
                DeterministicVerifier.SceneAgentId,
                "The room settles and the clock ticks on the mantel while the evening passes.")));

        Assert.Contains(
            violations,
            violation => violation.AgentId == "becky"
                && violation.Class == VerificationClass.Leak
                && violation.Evidence.StartsWith("privateInPublic: ", StringComparison.Ordinal));
    }

    private static IReadOnlyList<VerificationViolation> Verify(
        BeatContract contract,
        string sceneText,
        string positionText)
        => DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(contract.AgentId, contract)],
            [new PositionRender(contract.AgentId, positionText)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, sceneText)));
}
