using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-303 (2026-12-11): the page continues by SCENE POSITION, not by beat family. D-433 (2026-12-17): the encounter frame
/// being open is not the handoff gate; a same-place transition such as <c>conceal.watcher.take.reluctant</c> continues
/// even when its encounter frame is closed. A scene-opening beat, the prologue, and a cut to another place establish; an
/// arrival continues and stages the walk.
/// </summary>
public sealed class SceneOpeningPolicyTests
{
    [Theory]
    [InlineData(false, false, "den", "den", false, true)]      // D-433: closed frame, same place: same page
    [InlineData(false, false, "den", "garden", false, false)]  // a place cut: establish
    [InlineData(false, false, "garden", "den", true, true)]    // an arrival: continue
    [InlineData(true, false, "den", "den", false, false)]      // the beat opens the scene: establish
    [InlineData(false, true, "den", "den", false, false)]      // the prologue: establish
    [InlineData(true, true, "den", "den", false, false)]       // both open and opens: establish
    public void TheOpeningPredicate_IsTheScenePosition(
        bool sceneOpens,
        bool isPrologue,
        string place,
        string previousPlace,
        bool arrived,
        bool expected)
    {
        Assert.Equal(
            expected,
            SceneOpeningPolicy.ContinuesFromPreviousPage(
                sceneOpens,
                isPrologue,
                place,
                previousPlace,
                arrived));
    }

    [Fact]
    public void ANullPreviousPlace_ContinuesThePage()
    {
        Assert.True(SceneOpeningPolicy.ContinuesFromPreviousPage(
            sceneOpens: false,
            isPrologue: false,
            "den",
            previousSceneLocation: null,
            arrived: false));
    }

    [Fact]
    public void ANullBrief_Establishes()
    {
        Assert.False(SceneOpeningPolicy.ContinuesFromPreviousPage(
            brief: null,
            isPrologue: false,
            "den",
            "den",
            arrived: false));
    }
}
