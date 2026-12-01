using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Rendering;

/// <summary>
/// D-122 change 4's rung, split from the frame (2026-11-29, operator session
/// <c>8df71e24-d0af-4d33-a698-ed8bd1361054</c>).
/// <para>
/// The session's step 3 selected <c>act.touch.clothed</c> and staged it; its only violation was on
/// <c>agentId: "scene"</c> —
/// <c>mustIncludeMissing: "Becky leaves where this beat started and goes to The Den … show the leaving, the walk…"</c>.
/// The rung was withheld, so no <c>intimacy-step</c>, no scene, no act the reader could see. A frame clause is not a
/// statement that the act did not happen, and this pins the split.
/// </para>
/// </summary>
public sealed class RungEarnedTests
{
    private const string Scene = DeterministicVerifier.SceneAgentId;
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";

    /// <summary>A Commitment miss on the SCENE does not withhold the rung: the act was staged.</summary>
    [Fact]
    public void ASceneClauseMiss_StillEarnsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: Becky leaves where this beat started and goes to The Den"),
                ]),
        };

        Assert.True(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.True(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>A Commitment miss on a POSITION's own clause withholds it: the act itself may not be on the page.</summary>
    [Fact]
    public void APositionClauseMiss_WithholdsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Becky,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: The act: his hand on her waist."),
                ]),
        };

        Assert.False(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.False(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>D-140: an overrun or a crossing finding is not a failure to stage the act.</summary>
    [Fact]
    public void AnOverrunOrCrossingFinding_StillEarnsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(Becky, VerificationClass.Crossing, "ladderRungOutrun: the prose landed 2a"),
                    new VerificationViolation(Scene, VerificationClass.Tempo, "stopOverrun: the beat ran past its stop"),
                ]),
        };

        Assert.True(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.True(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>Verified still wins, and no attempts means no rung (D-122 change 4).</summary>
    [Fact]
    public void Verified_Earns_AndNoAttempts_DoesNot()
    {
        Assert.True(RungEarned.Of(proseVerified: true, []));
        Assert.False(RungEarned.Of(proseVerified: false, []));
    }
}
