using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE LADDER IS A GUIDE, NOT A SCRIPT (2026-11-29, operator clarification). It orders a scene — nearness, skin, hand and
/// mouth, penetration — and every act's own arousal/boundary gate is the comfort rule; the code order is not. Inside a scene
/// an act may be ANY code at or above the deepest one recorded: a skip forward is legal (that is how "he shows it" can be
/// answered by "she takes him in her hand"), a jump back is not (session 65f7ef4d's oscillation), a repeat is not, and a
/// finish still closes the ladder.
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
    public void AnyAct_MayOpenAScene()
    {
        Assert.Null(LadderPolicy.Deny("1a", [], false, false));
        Assert.Null(LadderPolicy.Deny("1c", [], false, false));
        Assert.Null(LadderPolicy.Deny("2a", [], false, false)); // D-140: any act may open a scene; the willingness ceiling decides
        Assert.Null(LadderPolicy.Deny("8g", [], false, false));
    }

    [Fact]
    public void AnActAtOrAboveTheAnchor_IsAllowed_IncludingASkipForward()
    {
        // The next rung, as the guide suggests.
        Assert.Null(LadderPolicy.Deny("2b", ["2a"], sceneFinished: false, isFinish: false));
        // A skip forward: 2a -> 3a, the "he shows it, she takes him in her hand" case.
        Assert.Null(LadderPolicy.Deny("3a", ["2a"], sceneFinished: false, isFinish: false));
        // A far skip: 1c -> 5b.
        Assert.Null(LadderPolicy.Deny("5b", ["1c"], sceneFinished: false, isFinish: false));
    }

    [Fact]
    public void ARepeatedRung_AndALowerRung_AreRefused()
    {
        // Repeat.
        Assert.StartsWith("ladder:repeat", LadderPolicy.Deny("2a", ["2a"], false, false), StringComparison.Ordinal);
        // Backwards (the 65f7ef4d oscillation).
        Assert.StartsWith("ladder:backwards", LadderPolicy.Deny("1g", ["2a"], false, false), StringComparison.Ordinal);
    }

    [Fact]
    public void TheHighestRecordedCode_IsTheAnchor_NotTheLastOne()
    {
        // 2a then 1g recorded (the oscillation): the anchor is 2a, so 2b is forward (allowed) and 2a again is a repeat.
        Assert.Null(LadderPolicy.Deny("2b", ["2a", "1g"], false, false));
        Assert.StartsWith("ladder:repeat", LadderPolicy.Deny("2a", ["2a", "1g"], false, false), StringComparison.Ordinal);
        // And anything below the anchor is backwards.
        Assert.StartsWith("ladder:backwards", LadderPolicy.Deny("1f", ["2a", "1g"], false, false), StringComparison.Ordinal);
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

    /// <summary>
    /// The holes in the 32-code order (2c used to be one, 4a/4b/4d still are) no longer need adjacency logic: any forward
    /// code is legal, so crossing a hole and skipping over an implemented code are the same case.
    /// </summary>
    [Fact]
    public void TheHolesNoLongerMatter_AnyForwardCodeIsLegal()
    {
        Assert.Null(LadderPolicy.Deny("2d", ["2b"], false, false));
        Assert.Null(LadderPolicy.Deny("2c", ["2b"], false, false));
        Assert.Null(LadderPolicy.Deny("4c", ["3c"], false, false));
        Assert.Null(LadderPolicy.Deny("5a", ["4c"], false, false));
        Assert.StartsWith("ladder:backwards", LadderPolicy.Deny("3b", ["4c"], false, false), StringComparison.Ordinal);
    }
}