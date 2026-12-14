using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-123 A3 (2026-11-28, operator ruling): THE ACT PERMITS, THE PLAN CHOOSES. The policy remains for a beat that declares
/// <c>finish-in-act</c>; since ruling C (2026-12-06) no act in the library does — an act is stop-at-act, and the finish is
/// its own beat, written by the finish model.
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
    /// Ruling C (2026-12-06): the act library no longer carries <c>finish-in-act</c>. The pounding act is a stop-at-act
    /// beat; its finish is the next, separate beat (the finish model), so the act cannot stamp a finish the page did not
    /// write.
    /// </summary>
    [Fact]
    public void ThePoundingAct_NoLongerCarriesAFinishInActStopPoint_TheFinishIsItsOwnBeat()
    {
        var pounding = Payload("act.penetrative.pounding");
        Assert.True(
            pounding.StopPoint is null || string.Equals(pounding.StopPoint, StoryletStopPoints.StopAtAct, StringComparison.Ordinal),
            $"the pounding act must be stop-at-act; found '{pounding.StopPoint}'.");
        Assert.Equal(StoryletStopPoints.StopAtAct, StopPointPolicy.Decide(pounding.StopPoint, false, 90m));
    }

    private static Storylet Payload(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<Storylet>(payload);
    }
}
