using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-438 (session 241a8285 step 18): the pre-due standing-appointment reminder is the promiser's own-beat reminder. A
/// husband-initiated discovery beat must not carry the wife's appointment reminder; a wife-initiated beat does.
/// </summary>
public sealed class AppointmentClauseTests
{
    private static readonly CommitmentsSettings Settings = new(
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["soon"] = 90,
            ["later-tonight"] = 240,
            ["tomorrow"] = 720,
        },
        30,
        ["critical", "major", "minor"],
        2);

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

    /// <summary>
    /// D-574: the orchestrator builds the D-161 open-commitment clauses once, for the primary step and a prose retry.
    /// This pins the step-35 shape — Dean (the initiator) owes Becky an early appointment — producing the reminder the
    /// verifier may miss and the reconciler must not treat as a DRAMA-EXT-001 contradiction.
    /// </summary>
    [Fact]
    public void OpenCommitmentClauses_SurfacesTheEarlyReminderOnThePromisersOwnBeat()
    {
        var state = DramaFixtures.State(
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:planned",
                    OpenCommitments.PlannedFactType,
                    clockMinute: 250,
                    args:
                    [
                        ("a", (object)"dean"),
                        ("b", (object)"becky"),
                        ("what", (object)"come to me in the back hall by the coats"),
                        ("horizon", (object)"soon"),
                        ("importance", (object)"critical"),
                    ]),
            ],
            clockMinute: 300);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var ask = DramaFixtures.MakeStorylet(
            "om.asks-again",
            initiatorRole: "other",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var (clauses, effects) = DramaStepOrchestrator.OpenCommitmentClauses(
            ask, bindings, state, DramaFixtures.View(state), Settings);

        var clause = Assert.Single(clauses);
        Assert.Contains(
            "The appointment is still coming: dean promised becky - \"come to me in the back hall by the coats\"",
            clause,
            StringComparison.Ordinal);
        Assert.Empty(effects);
    }
}
