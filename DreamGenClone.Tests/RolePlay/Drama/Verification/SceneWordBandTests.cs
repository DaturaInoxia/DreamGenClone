using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// FIX 2: the shared scene's word band. The live step <c>3bd4af41-0280-4ed4-a22d-7704073422b3:step:7:1</c> wrote 662
/// words against a contract of 200-400. The verifier rejected it against 170-460 - position zero's band widened by the
/// tolerance - while the scene carried MULTIPLE rendering positions and the close. The band therefore scales with the
/// positions the scene renders: <c>min = sum of position mins</c>, <c>max = sum of position maxes + close allowance</c>
/// (<see cref="ContractBuilder.SceneCloseAllowanceWords"/>), widened by the policy tolerance. ARCHITECTURE-V2 section 13
/// declares a word band but no scene formula and DATA-MODEL declares no close target, so the formula is recorded as a
/// design gap on that constant rather than presented as a specification.
/// </summary>
public sealed class SceneWordBandTests
{
    /// <summary>The band in words: a three-position scene of 600 words is inside it, a single-position one is over.</summary>
    [Fact]
    public void SceneWordBand_ScalesWithTheRenderingPositions()
    {
        var positions = ThreePositions();

        Assert.Equal(new WordRange(600, 1280), ContractBuilder.SceneWordBand(positions, tolerancePercent: 0));
        Assert.Equal(new WordRange(600, 1280), ContractBuilder.SceneWordTarget(positions));

        // One position: the same 200-400 target plus the close allowance, and 600 words is over it.
        Assert.Equal(new WordRange(200, 480), ContractBuilder.SceneWordBand([positions[0]], tolerancePercent: 0));
    }

    /// <summary>Acceptance: a 3-position scene of 600 words is inside its band.</summary>
    [Fact]
    public void ThreePositionScene_Of600Words_IsInsideItsBand()
    {
        var plans = ThreePositions();
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + Words(600) + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            plans,
            Renders(plans),
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene,
            plans));

        Assert.DoesNotContain(violations, violation => violation.Class is VerificationClass.Tempo or VerificationClass.Style);
    }

    /// <summary>Acceptance: a single-position scene of 600 words is still over its band and still fails.</summary>
    [Fact]
    public void SinglePositionScene_Of600Words_IsStillOverAndStillFails()
    {
        var plans = new[] { Position("becky") };
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + Words(600) + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            plans,
            Renders(plans),
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            scene,
            plans));

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Tempo, violation.Class);
        Assert.StartsWith(VerificationKinds.StopOverrun + ": ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("600 words runs past the tolerated band 200-480", violation.Evidence, StringComparison.Ordinal);
    }

    private static IReadOnlyList<PositionPlan> ThreePositions()
        => [Position("becky"), Position("dean"), Position("ken")];

    private static PositionPlan Position(string agentId)
        => DramaVerifyFixtures.Position(agentId, DramaVerifyFixtures.Contract(agentId, wordMin: 200, wordMax: 400));

    private static IReadOnlyList<PositionRender> Renders(IReadOnlyList<PositionPlan> plans)
        => [.. plans.Select(plan => new PositionRender(plan.AgentId, "<public>She waits.</public>"))];

    private static string Words(int count) => DramaVerifyFixtures.Words(count);
}
