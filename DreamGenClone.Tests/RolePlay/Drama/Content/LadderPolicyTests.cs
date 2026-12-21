using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-462 (2026-12-18, operator: "the engine is still stuck on this act ladder concept, i want to just remove the whole
/// thing now"): the act ladder no longer orders or anti-repeats acts. Repeats, lower bands, lateral moves, moves after 8g
/// and same-rung registers are all legal; only a terminal finish still closes the scene. The act's own state/place/consent
/// gates decide what she will do.
/// </summary>
public sealed class LadderPolicyTests
{
    [Fact]
    public void TheLadderNoLongerOrdersOrAntiRepeatsTheActs()
    {
        Assert.Null(LadderPolicy.Deny("2a", ["2a"], sceneFinished: false, isFinish: false)); // repeat
        Assert.Null(LadderPolicy.Deny("1g", ["8f"], sceneFinished: false, isFinish: false)); // lower band
        Assert.Null(LadderPolicy.Deny("5a", ["8g"], sceneFinished: false, isFinish: false)); // after the old top
        Assert.Null(LadderPolicy.Deny("8g", ["8g"], sceneFinished: false, isFinish: false)); // top repeat
        Assert.Null(LadderPolicy.Deny("1e", ["1f"], sceneFinished: false, isFinish: false)); // the step-6 hold case
        Assert.Null(LadderPolicy.Deny("3a", ["1c"], sceneFinished: false, isFinish: false)); // a jump
        Assert.Null(LadderPolicy.Deny(null, ["8g"], sceneFinished: false, isFinish: false)); // non-act
    }

    [Fact]
    public void AFinishStillClosesTheScene()
    {
        Assert.Equal("ladder:closed-by-finish", LadderPolicy.Deny("2b", ["2a"], sceneFinished: true, isFinish: false));
        Assert.Equal("ladder:closed-by-finish", LadderPolicy.Deny(null, ["2a"], sceneFinished: true, isFinish: true));
    }

    [Fact]
    public void AFinishBeforeAnyFinish_IsAllowed()
    {
        Assert.Null(LadderPolicy.Deny(null, ["2a"], sceneFinished: false, isFinish: true));
    }
}
