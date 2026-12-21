using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// B1 (2026-11-28, session 4b579265): ROLE SUBSTITUTION. Beat 9 bound Dean as the other man, the prose gave the courtship to
/// Marcus, and the facts were written for Dean - the state recorded an advance the bound man never made. The verifier now
/// reads the scene's names against the plan's bindings and refuses a beat whose bound man is a bystander in his own scene.
/// <para>
/// Both edges are pinned: the substitution fires, and a scene that names the bound man, names nobody, or names a principal
/// does not.
/// </para>
/// </summary>
public sealed class RoleSubstitutionTests
{
    private const string Dean = "dean";
    private const string Marcus = "marcus";
    private const string Becky = "becky";
    private const string Ken = "ken";

    private static readonly IReadOnlyList<AgentPresence> Cast =
    [
        new(Becky, "Becky", true),
        new(Ken, "Ken", true),
        new(Dean, "Dean", true),
        new(Marcus, "Marcus", true),
    ];

    private static readonly IReadOnlyDictionary<string, string> Bindings =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Becky,
            [DramaRoles.Husband] = Ken,
            [DramaRoles.Other] = Dean,
        };

    [Fact]
    public void ASceneThatGivesTheOtherMansActionsToAGuest_IsARoleSubstitution()
    {
        // The audit's shape: Marcus acts, Dean is a bystander.
        var scene = "Marcus took her glass and set it down and leaned in to say something only she could hear. "
            + "Marcus had been working on her since the kitchen. Becky let him. Marcus stepped closer. Dean was at the door.";

        var violations = Verify(scene);

        var substitution = Assert.Single(
            violations,
            violation => violation.Evidence.Contains(VerificationKinds.RoleSubstitution, StringComparison.Ordinal));
        Assert.Contains("Marcus", substitution.Evidence, StringComparison.Ordinal);
        Assert.Contains("Dean", substitution.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void ASceneWhereTheBoundManActs_IsFine()
    {
        var scene = "Dean took her glass and set it down and leaned in to say something only she could hear. "
            + "Dean had been working on her since the kitchen. Becky let him. Dean stepped closer. Marcus was at the door.";

        Assert.DoesNotContain(
            Verify(scene),
            violation => violation.Evidence.Contains(VerificationKinds.RoleSubstitution, StringComparison.Ordinal));
    }

    [Fact]
    public void ASceneThatNamesNobody_IsFine()
    {
        // The verifier reads names, never meaning, so an unnamed scene has nothing to judge and it says nothing.
        Assert.DoesNotContain(
            Verify("She let him closer, and the room went on around them."),
            violation => violation.Evidence.Contains(VerificationKinds.RoleSubstitution, StringComparison.Ordinal));
    }

    [Fact]
    public void ASceneAboutTheHusband_IsNotASubstitutionOfTheOtherRole()
    {
        // Ken is a bound principal: a scene about the husband is not another man taking the other role.
        var scene = "Ken came in and Ken set the bottle down and Ken said nothing at all. "
            + "Ken watched her. Ken did not move. Dean was somewhere behind him in the hall.";

        Assert.DoesNotContain(
            Verify(scene),
            violation => violation.Evidence.Contains(VerificationKinds.RoleSubstitution, StringComparison.Ordinal));
    }

    private static IReadOnlyList<VerificationViolation> Verify(string scene)
    {
        var contract = DramaVerifyFixtures.Contract(Becky);
        var plan = DramaVerifyFixtures.Position(Becky, contract);

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [],
            Cast,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan],
            SceneWordBand: null,
            BoundAgentIds: [Becky, Dean],
            SceneLocationId: "living-room",
            RoleBindings: Bindings));
    }
}
