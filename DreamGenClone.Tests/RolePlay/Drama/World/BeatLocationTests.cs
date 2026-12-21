using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 (amended 2026-11-10): the beat's recorded location and presence.
/// <list type="bullet">
/// <item>Rule 1: every step plan records its scene location, journaled and reused by the prompts, the verifier and the
/// replay.</item>
/// <item>Rule 2: a storylet may declare its location and an unknown declaration fails by name.</item>
/// <item>Rule 3: every bound role must be co-present, so a role elsewhere makes the storylet ineligible.</item>
/// <item>Rule 4: prose movement (moved / arrived / left) applies to agent locations, and an unknown or unreachable place
/// is refused with a named reason that moves nobody.</item>
/// <item>Rule 5: the verifier rejects a scene that stages a bound role away from the recorded location.</item>
/// </list>
/// These are the acceptance tests for the defect measured on session <c>2922374f</c>: three characters kept
/// <c>guest-room</c> in state for twelve beats while the prose moved them around the house.
/// </summary>
public sealed class BeatLocationTests
{
    // ---------------------------------------------------------------- rule 2: declared location

    [Fact]
    public void DeclaredLocation_ThatTheScenarioDoesNotDefine_FailsByName()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.attic",
            roles: [DramaFixtures.Role("wife")],
            location: "attic");

        var ex = Assert.Throws<DramaConfigurationException>(() => Select(storylet, DramaFixtures.DefaultAgents()));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("storylet.attic", ex.Message, StringComparison.Ordinal);
        Assert.Contains("attic", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DeclaredLocation_IsTheRecordedScene_WhenEveryBoundRoleIsThere()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.by-the-sink",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            location: DramaFixtures.Kitchen);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        var chosen = Assert.IsType<SelectionResult>(result.Result);
        Assert.Equal(DramaFixtures.Kitchen, chosen.SceneLocationId);
    }

    // ---------------------------------------------------------------- rule 3: co-presence

    [Fact]
    public void BoundRoleElsewhere_MakesTheStoryletIneligible_AndNeverTeleportsThemIn()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.alone-with-him",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        Assert.Null(result.Result);
        var candidate = Assert.Single(result.Report.Candidates);
        Assert.False(candidate.Eligible);
        Assert.Contains("presence:other", candidate.Failed);
    }

    [Fact]
    public void DeclaredLocationWithTheInitiatorElsewhere_IsIneligible()
    {
        // The storylet says the beat happens in the kitchen, but its initiator is in the living room: the scene would
        // stage her somewhere she is not (the exact shape of the measured defect, now ineligible rather than staged).
        var storylet = DramaFixtures.MakeStorylet(
            "storylet.by-the-sink",
            roles: [DramaFixtures.Role("wife")],
            location: DramaFixtures.Kitchen);

        var result = Select(storylet, [DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom)]);

        Assert.Null(result.Result);
        Assert.Contains("presence:wife", Assert.Single(result.Report.Candidates).Failed);
    }

    [Fact]
    public void DeclaredMovement_BringsAMissingRoleIntoTheScene_InsteadOfTeleportingIt()
    {
        // world.gather's shape: the beat declares move_to for the other roles, so the scene gathers where the wife is
        // and her declared arrival is part of the beat, not a silent catch-up (ARCHITECTURE-V2 section 16.1 rule 3).
        var storylet = DramaFixtures.MakeStorylet(
            "world.gather",
            initiatorRole: null,
            world: true,
            preconditions: "true",
            roles:
            [
                DramaFixtures.Role("wife", renders: false, order: 0),
                DramaFixtures.Role("other", renders: false, order: 1),
            ],
            effects: ["move_to('other', 'wife')"]);

        var result = Select(
            storylet,
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
            ]);

        var chosen = Assert.IsType<SelectionResult>(result.Result);
        Assert.Equal(DramaFixtures.LivingRoom, chosen.SceneLocationId);
        Assert.Equal(["dean"], chosen.ArrivedAgentIds);
    }

    // ---------------------------------------------------------------- rule 5: verifier

    [Fact]
    public void Verifier_RejectsASceneThatStagesABoundRoleAwayFromTheRecordedLocation()
    {
        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", DramaVerifyFixtures.Contract("becky"))]);
        var request = new DeterministicVerifyRequest(
            plan.Positions,
            [new PositionRender("becky", "<public>She waits by the window.</public>")],
            [
                new AgentPresence("becky", "Becky", true),
                new AgentPresence("ken", "Ken", false),
            ],
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(DeterministicVerifier.SceneAgentId, "<public>Becky waits by the window and watches the door.</public>"),
            ScenePositions: plan.Positions,
            BoundAgentIds: ["becky", "ken"],
            SceneLocationId: DramaFixtures.LivingRoom);

        var violations = DeterministicVerifier.Verify(request);

        var offStage = Assert.Single(violations, violation => violation.Class == VerificationClass.Presence);
        Assert.StartsWith(VerificationKinds.RoleOffStage + ":", offStage.Evidence, StringComparison.Ordinal);
        Assert.Contains("ken", offStage.Evidence, StringComparison.Ordinal);
        Assert.Contains(DramaFixtures.LivingRoom, offStage.Evidence, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>The adjudicator's answer for a prose claim the passage really shows (ARCHITECTURE-V2 section 14).</summary>
    private const string Established = """{"establishes":true,"reason":"the passage shows it happening"}""";

    private static StoryletEntry JourneyBeat(
        string id,
        int cooldownSteps = 60,
        IReadOnlyList<string>? tags = null)
        => DramaFixtures.MakeStorylet(
            id,
            roles: [DramaFixtures.Role("wife")],
            tags: tags ?? ["agenda:socialize"],
            cooldown: new StoryletCooldown(null, cooldownSteps, new StoryletScope()));

    private static string Moved(string reportingAgent, string movedAgent, string location, string evidence)
        => """
            {"facts":[
              {"agentId":"REPORTER","factTypeId":"moved","plannedCheckId":null,
               "args":{"a":"MOVED","loc":"LOCATION"},"channel":"Public","confidence":0.9,
               "evidenceSpan":"EVIDENCE"}
            ]}
            """.Replace("REPORTER", reportingAgent, StringComparison.Ordinal)
            .Replace("MOVED", movedAgent, StringComparison.Ordinal)
            .Replace("LOCATION", location, StringComparison.Ordinal)
            .Replace("EVIDENCE", evidence, StringComparison.Ordinal);

    private static SelectionOutcome Select(StoryletEntry storylet, IReadOnlyList<AgentRuntime> agents)
    {
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            state.Cooldowns,
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }
}
