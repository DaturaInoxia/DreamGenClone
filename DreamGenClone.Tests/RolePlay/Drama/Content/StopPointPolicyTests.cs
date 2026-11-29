using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-123 A3 (2026-11-28, operator ruling): THE ACT PERMITS, THE PLAN CHOOSES. An act declaring <c>finish-in-act</c> says it CAN
/// finish; it must not turn every one of its beats into a climax, or D-121's one-finish rule silently becomes the only thing
/// stopping a night of finishes. The plan decides, and only when the scene has not finished and she is at the top of the encounter.
/// </summary>
public sealed class StopPointPolicyTests
{
    [Fact]
    public void APermittingAct_FinishesOnlyWhenThePlanSaysSo()
    {
        // The act permits and the plan agrees: this beat runs to the finish.
        Assert.Equal(
            StoryletStopPoints.FinishInAct,
            StopPointPolicy.Decide(StoryletStopPoints.FinishInAct, sceneAlreadyFinished: false, wifeArousal: 92m));
    }

    [Fact]
    public void TheSameAct_StopsAtTheAct_WhenSheIsNotAtTheTop()
    {
        Assert.Equal(
            StoryletStopPoints.StopAtAct,
            StopPointPolicy.Decide(StoryletStopPoints.FinishInAct, sceneAlreadyFinished: false, wifeArousal: 60m));
    }

    [Fact]
    public void ASecondFinish_IsRefusedByThePlan_NotOnlyByTheRule()
    {
        Assert.Equal(
            StoryletStopPoints.StopAtAct,
            StopPointPolicy.Decide(StoryletStopPoints.FinishInAct, sceneAlreadyFinished: true, wifeArousal: 99m));
    }

    [Fact]
    public void AnActThatDoesNotPermit_CanNeverFinishHere()
    {
        Assert.Equal(
            StoryletStopPoints.StopAtAct,
            StopPointPolicy.Decide(actStopPoint: null, sceneAlreadyFinished: false, wifeArousal: 100m));
        Assert.Equal(
            StoryletStopPoints.StopAtAct,
            StopPointPolicy.Decide(StoryletStopPoints.StopAtAct, sceneAlreadyFinished: false, wifeArousal: 100m));
    }

    /// <summary>
    /// Only an act that declares the permission carries it into the plan; the permission itself is authored on the beat, which is
    /// what makes the split visible in the payload.
    /// </summary>
    [Fact]
    public void ThePoundingAct_PermitsAndItsPlanWouldDecide()
    {
        var pounding = Payload("act.penetrative.pounding");
        Assert.Equal(StoryletStopPoints.FinishInAct, pounding.StopPoint);

        // The plan's decision for the same act at two states - the permission is the act's, the decision is the plan's.
        Assert.Equal(StoryletStopPoints.FinishInAct, StopPointPolicy.Decide(pounding.StopPoint, false, 90m));
        Assert.Equal(StoryletStopPoints.StopAtAct, StopPointPolicy.Decide(pounding.StopPoint, false, 40m));
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }
}
