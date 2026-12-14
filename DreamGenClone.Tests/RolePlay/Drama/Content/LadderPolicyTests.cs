using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE LADDER ONLY ASCENDS (operator 2026-12-13: "ALSO GOING DOWN THE LADDER NOT UP WRONG", D-361 - superseding ruling B's
/// "a lower rung is legal"): a higher code is legal, a code below the one just played is refused. The act just
/// played is the only repeat refused; a finish still closes the ladder. The act's own arousal/boundary gate is the
/// comfort rule, not the code order.
/// </summary>
public sealed class LadderPolicyTests
{
    [Fact]
    public void TheNextCode_IsTheNextRung_InOrder()
    {
        Assert.Equal("2b", ActRungs.NextAfter("2a"));
        Assert.Equal("2a", ActRungs.NextAfter("1g"));
        Assert.Equal("3a", ActRungs.NextAfter("2e"));
        Assert.Equal("1a", ActRungs.NextAfter(null));
        Assert.Null(ActRungs.NextAfter("8g"));
    }

    [Fact]
    public void TheSceneMayOpenAtAnyBand()
    {
        // D-226 (2026-12-07, operator): "it does not have to start at 1, it can start at 5. It can start anywhere." A
        // 2-budget quickie may open at a high rung; the act's own state gate decides whether she would. The D-213 band-1
        // opening check is retired.
        Assert.Null(LadderPolicy.Deny("1a", [], false, false));
        Assert.Null(LadderPolicy.Deny("1c", [], false, false));
        Assert.Null(LadderPolicy.Deny("2a", [], false, false));
        Assert.Null(LadderPolicy.Deny("5b", [], false, false));
        Assert.Null(LadderPolicy.Deny("8g", [], false, false));
    }

    [Fact]
    public void TheSameBandAndTheNextBand_AreAllowed()
    {
        // The same band: the variety within the tier (D-213).
        Assert.Null(LadderPolicy.Deny("2b", ["2a"], sceneFinished: false, isFinish: false));
        // A same-band move can be lateral below the top: 7b -> 7a and the now-retired D-361 exact-code cases below it.
        Assert.Null(LadderPolicy.Deny("7a", ["7b"], sceneFinished: false, isFinish: false));
        Assert.Null(LadderPolicy.Deny("3a", ["3c"], sceneFinished: false, isFinish: false));
        // The next band: the climb.
        Assert.Null(LadderPolicy.Deny("3a", ["2a"], sceneFinished: false, isFinish: false));
        // A lower band after a deeper one is now REFUSED (D-361: the ladder only ascends).
        Assert.Equal("ladder:down", LadderPolicy.Deny("3a", ["8f"], sceneFinished: false, isFinish: false));
    }

    [Fact]
    public void LateralMovement_AndAnyHigherBand_AreLegal_ButADescentIsNot()
    {
        Assert.Null(LadderPolicy.Deny("3b", ["3a"], sceneFinished: false, isFinish: false)); // lateral
        Assert.Null(LadderPolicy.Deny("4c", ["3c"], sceneFinished: false, isFinish: false)); // next band
        // D-226 removed the band-jump gate: a higher band the state admits is legal.
        Assert.Null(LadderPolicy.Deny("5b", ["1c"], sceneFinished: false, isFinish: false));
        Assert.Equal("ladder:at-top", LadderPolicy.Deny("5a", ["4c", "8g"], sceneFinished: false, isFinish: false));
        Assert.Equal("ladder:down", LadderPolicy.Deny("3a", ["8f"], sceneFinished: false, isFinish: false));
        // The anti-repeat still stands: the exact act just played cannot be drawn again on the immediate next beat.
        Assert.StartsWith(
            "ladder:repeat",
            LadderPolicy.Deny("1a", ["1a"], sceneFinished: false, isFinish: false),
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheLastRung_IsRefused_AndALowerRungIsRefused()
    {
        // Repeat of the act just played.
        Assert.StartsWith("ladder:repeat", LadderPolicy.Deny("2a", ["2a"], false, false), StringComparison.Ordinal);
        // A lower band than the last one is REFUSED (D-361: the ladder only ascends).
        Assert.Equal("ladder:down", LadderPolicy.Deny("1g", ["2a"], false, false));
    }

    [Fact]
    public void TheDeepestBandReached_IsTheFloor_NotTheLastCode()
    {
        // A LATERAL same-band move does not lower the floor: after 8f -> 8e the floor remains band 8, so band 7 is still
        // refused. The exact act just played is the repeat.
        Assert.Null(LadderPolicy.Deny("8e", ["8f"], false, false));
        Assert.Equal("ladder:down", LadderPolicy.Deny("7a", ["8f", "8e"], false, false));
        Assert.StartsWith("ladder:repeat", LadderPolicy.Deny("8e", ["8f", "8e"], false, false), StringComparison.Ordinal);
    }

    [Fact]
    public void AFinishClosesTheLadder_ForActsAndForASecondFinish()
    {
        Assert.Equal("ladder:closed-by-finish", LadderPolicy.Deny("2b", ["2a"], sceneFinished: true, isFinish: false));
        Assert.Equal("ladder:closed-by-finish", LadderPolicy.Deny(null, ["2a"], sceneFinished: true, isFinish: true));
    }

    [Fact]
    public void AFinishBeforeAnyFinish_IsAllowedAndANonActBeatIsAlwaysAllowed()
    {
        Assert.Null(LadderPolicy.Deny(null, ["2a"], sceneFinished: false, isFinish: true));
        Assert.Null(LadderPolicy.Deny(null, [], sceneFinished: false, isFinish: false));
    }

    [Fact]
    public void TheBandsClimb_AndTheHolesDontMatter()
    {
        Assert.Null(LadderPolicy.Deny("2d", ["2b"], false, false));
        Assert.Null(LadderPolicy.Deny("2c", ["2b"], false, false));
        Assert.Null(LadderPolicy.Deny("4c", ["3c"], false, false));
        Assert.Null(LadderPolicy.Deny("5a", ["4c"], false, false));
        // A lower band after a deeper one is REFUSED (D-361).
        Assert.Equal("ladder:down", LadderPolicy.Deny("3b", ["4c"], false, false));
    }

    [Fact]
    public void OralAndPenetrativePositions_AreLateralWithinTheirOwnBands()
    {
        // oral.her -> oral.him -> oral.mutual is laterally free, but jumping from oral to penetrative is a band skip.
        Assert.Null(LadderPolicy.Deny("5b", ["5a"], false, false));
        Assert.Null(LadderPolicy.Deny("6a", ["5b"], false, false));
        // The higher band is legal under D-226; it is not constrained to a lateral-only lane.
        Assert.Null(LadderPolicy.Deny("8f", ["6a"], false, false));
        // Penetrative positions move laterally within band 8: lap -> behind/bend/prone.
        Assert.Null(LadderPolicy.Deny("8d", ["8f"], false, false));
        Assert.Null(LadderPolicy.Deny("8c", ["8f"], false, false));
    }

    [Fact]
    public void TheTopRung_HasNoLateralSuccessor_TheFinishIsNext()
    {
        // D-374 (2026-12-14, session 4f7e9d76 step 13): 8g is the authored top rung. After it lands, no 8x position can
        // be played; the finish is the only continuation.
        Assert.Equal("ladder:at-top", LadderPolicy.Deny("8f", ["8g"], false, false));
        Assert.Equal("ladder:at-top", LadderPolicy.Deny("7a", ["8g"], false, false));
        Assert.Null(LadderPolicy.Deny(null, ["8g"], false, isFinish: true));
    }
}
