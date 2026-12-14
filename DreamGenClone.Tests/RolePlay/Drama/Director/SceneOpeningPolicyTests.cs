using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-303 (2026-12-11): the page continues by SCENE POSITION, not by beat family. A non-act beat inside an open scene at
/// the place the previous page ended continues (the step-12 rewind shape); a scene-opening beat, the prologue, and a cut
/// to another place establish; an arrival continues and stages the walk.
/// </summary>
public sealed class SceneOpeningPolicyTests
{
    [Theory]
    [InlineData(true, false, false, "den", "den", false, true)]      // open scene, same place, non-act: continue
    [InlineData(true, false, false, "den", "garden", false, false)]  // a place cut: establish
    [InlineData(true, false, false, "garden", "den", true, true)]    // an arrival: continue
    [InlineData(false, true, false, "den", "den", false, false)]     // the beat opens the scene: establish
    [InlineData(true, false, true, "den", "den", false, false)]      // the prologue: establish
    [InlineData(true, true, false, "den", "den", false, false)]      // both open and opens: establish
    public void TheOpeningPredicate_IsTheScenePosition(
        bool sceneOpen,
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
                sceneOpen,
                sceneOpens,
                isPrologue,
                place,
                previousPlace,
                arrived));
    }

    [Fact]
    public void ANullPreviousPlace_LeavesTheOpenSceneAsTheTruth()
    {
        Assert.True(SceneOpeningPolicy.ContinuesFromPreviousPage(
            sceneOpen: true,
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
