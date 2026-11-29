using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-122 change 5 (2026-11-28): THE LADDER IS MONOTONIC INSIDE A SCENE. Session 65f7ef4d recorded 2a -> 1g -> 2e -> 2b -> 2a -> 3c,
/// which repeats and goes backwards. The rule is: the next act is exactly the next CODE after the highest recorded in this scene; a
/// finish closes the ladder; and there is no fallback to a lower rung.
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
    public void AnyWarmUpAct_MayOpenAScene_AndAnythingHigherMayNot()
    {
        Assert.Null(LadderPolicy.Deny("1a", [], false, false));
        Assert.Null(LadderPolicy.Deny("1c", [], false, false));
        Assert.StartsWith("ladder:not-next", LadderPolicy.Deny("2a", [], false, false), StringComparison.Ordinal);
    }

    [Fact]
    public void AnActAtTheNextRung_IsAllowed()
    {
        Assert.Null(LadderPolicy.Deny("2b", ["2a"], sceneFinished: false, isFinish: false));
        Assert.Null(LadderPolicy.Deny("3a", ["2a", "2b", "2e"], sceneFinished: false, isFinish: false));
    }

    [Fact]
    public void ARepeatedRung_ALowerRung_AndASkip_AreAllRefused()
    {
        // Repeat.
        Assert.StartsWith("ladder:not-next", LadderPolicy.Deny("2a", ["2a"], false, false), StringComparison.Ordinal);
        // Backwards (the 65f7ef4d oscillation).
        Assert.StartsWith("ladder:not-next", LadderPolicy.Deny("1g", ["2a"], false, false), StringComparison.Ordinal);
        // Skip (2e would skip 2b+2d).
        Assert.StartsWith("ladder:not-next", LadderPolicy.Deny("2e", ["2a"], false, false), StringComparison.Ordinal);
    }

    [Fact]
    public void TheHighestRecordedCode_IsTheAnchor_NotTheLastOne()
    {
        // 2a then 1g recorded (the oscillation): the anchor is 2a, so the next is 2b - a lower rung can never become the anchor.
        Assert.Null(LadderPolicy.Deny("2b", ["2a", "1g"], false, false));
        Assert.StartsWith("ladder:not-next", LadderPolicy.Deny("2a", ["2a", "1g"], false, false), StringComparison.Ordinal);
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
}
