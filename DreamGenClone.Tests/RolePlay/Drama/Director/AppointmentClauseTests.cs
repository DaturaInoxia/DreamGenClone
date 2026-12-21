using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-438 (session 241a8285 step 18): the pre-due standing-appointment reminder is the promiser's own-beat reminder. A
/// husband-initiated discovery beat must not carry the wife's appointment reminder; a wife-initiated beat does.
/// </summary>
public sealed class AppointmentClauseTests
{
    [Fact]
    public void TheEarlyAppointmentClauseOnlySurfacesOnThePromisersOwnBeat()
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["husband"] = "ken",
            ["other"] = "dean",
        };
        var discovery = DramaFixtures.MakeStorylet(
            "discovery.someone-notices.suspicious",
            initiatorRole: "husband");
        var wifeBeat = DramaFixtures.MakeStorylet("wife.composes", initiatorRole: "wife");

        Assert.False(DramaStepOrchestrator.PromiserIsTheInitiator(discovery, bindings, "becky"));
        Assert.True(DramaStepOrchestrator.PromiserIsTheInitiator(wifeBeat, bindings, "becky"));
    }
}
