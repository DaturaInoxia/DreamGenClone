using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0B (D-527): the real Party GUIDs, not synthetic "dean"/"sam", prove the production selector's semantic slot
/// identity using the scenario's explicit cast order.
/// </summary>
public sealed class RoleBinderRealGuidTests
{
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string Ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string Dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string Sam = "28d673b0-88ce-4932-a99e-65c5b4957412";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public void CastOrderedAgents_ReordersSortedStateValuesByScenarioCast()
    {
        var cast = new[]
        {
            new CastMember(Becky, "Becky", "char.becky", "wife", CastControl.Engine, true, []),
            new CastMember(Dean, "Dean", "char.dean", "other", CastControl.Engine, true, []),
            new CastMember(Sam, "Sam", "char.sam", "other", CastControl.Engine, true, []),
        };
        var sortedState = new[]
        {
            Agent(Sam, "other", LivingRoom),
            Agent(Dean, "other", LivingRoom),
        };

        var ordered = DramaStepOrchestrator.CastOrderedAgents(cast, sortedState);

        Assert.Equal(Dean, ordered[0].AgentId);
        Assert.Equal(Sam, ordered[1].AgentId);
    }

    [Fact]
    public void SeededOther2_DoesNotReverseTheOtherSlot()
    {
        var agents = new[]
        {
            Agent(Dean, "other", LivingRoom),
            Agent(Sam, "other", LivingRoom),
        };
        var state = DramaFixtures.State(agents: agents);
        var seed = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["other2"] = Sam,
        };

        var result = RoleBinder.Enumerate(
            [("other", "true"), ("other2", "true")],
            seed,
            agents,
            DramaFixtures.View(state));

        var binding = Assert.Single(result.Bindings);
        Assert.Equal(Dean, binding["other"]);
        Assert.Equal(Sam, binding["other2"]);
    }

    [Fact]
    public void DeanInRoom_SamElsewhere_BindsOtherToDean()
    {
        var result = Select(OneManStorylet(), PartyCast(LivingRoom, Kitchen), dyads: []);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
    }

    [Fact]
    public void SamInRoom_DeanElsewhere_BindsOtherToSam()
    {
        var result = Select(OneManStorylet(), PartyCast(Kitchen, LivingRoom), dyads: []);

        Assert.NotNull(result.Result);
        Assert.Equal(Sam, result.Result!.Bindings["other"]);
    }

    [Fact]
    public void SharedPlanner_SamBoundAsOther_AttributesProposalToSam()
    {
        var source = OneManStorylet();
        var storylet = source with { Payload = source.Payload with { Tags = ["agenda:pursue"] } };
        var agents = PartyCast(Kitchen, LivingRoom);
        var state = DramaFixtures.State(agents: agents, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var request = new SelectionRequest(
            [storylet], agents, IntentionCalculator.Compute(agents, [storylet], view), view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal), [], [], DramaFixtures.Settings(),
            1m, new IntensityWindow(1, 5), ScenarioId, null, 2, 42UL, 0, 0, DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AgentTiebreakDrawIndex: 0,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
        var setup = DramaFixtures.Setup() with
        {
            Cast = agents.Select(agent => new CastMember(
                agent.AgentId, agent.DisplayName, agent.CharacterDefinitionId, agent.Role,
                CastControl.Engine, true, [])).ToList(),
        };

        var plan = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            [storylet],
            setup,
            true,
            DirectorPolicy: DramaFixtures.DirectorPolicy()));

        var selected = Assert.IsType<SelectionResult>(plan.Selection.Result);
        Assert.Equal(Sam, selected.Bindings["other"]);
        var direction = Assert.IsType<AgentTurnJournal>(selected.AgentDirection);
        Assert.Equal(Sam, Assert.Single(direction.Proposals).AgentId);
        Assert.Equal(Sam, direction.ChosenAgentId);
    }

    [Fact]
    public void DeanAndSam_BindOtherToDean_AndOther2ToSam()
    {
        var result = Select(
            TwoManStorylet(),
            PartyCast(LivingRoom, LivingRoom),
            dyads: [(Becky, Sam, 100m), (Becky, Dean, 1m)]);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
        Assert.NotEqual(result.Result.Bindings["other"], result.Result.Bindings["other2"]);
    }

    [Fact]
    public void DyadStrength_DoesNotSwapTheConcreteSlotBindings()
    {
        var result = Select(
            TwoManStorylet(),
            PartyCast(LivingRoom, LivingRoom),
            dyads: [(Becky, Sam, 10m), (Becky, Dean, 10m)]);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void WithoutDyadState_SlotSemanticsStillUseScenarioCastOrder()
    {
        var result = Select(
            TwoManStorylet(),
            PartyCast(LivingRoom, LivingRoom),
            dyads: []);

        Assert.NotNull(result.Result);
        Assert.Equal(Dean, result.Result!.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void CompetitionBeat_PreservesSlotIdentity_RegardlessOfDyadStrength()
    {
        var result = Select(
            TwoManStorylet("compete.chooses"),
            PartyCast(LivingRoom, LivingRoom),
            dyads: [(Becky, Sam, 100m), (Becky, Dean, 1m)]);

        Assert.NotNull(result.Result);
        Assert.Equal("compete.chooses", result.Result!.Storylet.Id);
        Assert.Equal(Dean, result.Result.Bindings["other"]);
        Assert.Equal(Sam, result.Result.Bindings["other2"]);
    }

    [Fact]
    public void BothMenCoLocated_TrySelectEmitsCandidatesForBothDeanAndSam()
    {
        var storylet = OneManStorylet();
        var agents = PartyCast(LivingRoom, LivingRoom);

        var outcome = Select(storylet, agents, dyads: []);

        Assert.NotNull(outcome.Result);
        var eligible = outcome.Report.Candidates
            .Where(candidate => candidate.StoryletId == storylet.Id && candidate.Eligible)
            .ToList();
        Assert.Equal(2, eligible.Count);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Dean);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Sam);

        var state = DramaFixtures.State(agents: agents, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var constrained = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            IntentionCalculator.Compute(agents, [storylet], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            PickedInitiatorAgentId: Sam));

        Assert.NotNull(constrained.Result);
        Assert.Equal(Sam, constrained.Result!.Bindings["other"]);
    }

    [Fact]
    public void BothMenCoLocated_PlanStepPreservesSamsPickWhenSamWinsAgentDirector()
    {
        var source = OneManStorylet();
        var storylet = source with { Payload = source.Payload with { Tags = ["agenda:pursue"] } };
        var agents = PartyCast(LivingRoom, LivingRoom);
        var state = DramaFixtures.State(agents: agents, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var request = new SelectionRequest(
            [storylet], agents, IntentionCalculator.Compute(agents, [storylet], view), view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal), [], [], DramaFixtures.Settings(),
            1m, new IntensityWindow(1, 5), ScenarioId, null, 2, 42UL, 0, 0, DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AgentTiebreakDrawIndex: 0,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
        var setup = DramaFixtures.Setup() with
        {
            Cast = agents.Select(agent => new CastMember(
                agent.AgentId, agent.DisplayName, agent.CharacterDefinitionId, agent.Role,
                CastControl.Engine, true, [])).ToList(),
        };

        var plan = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            [storylet],
            setup,
            AgentDirected: true,
            AgentsActedThisRound: new HashSet<string>(StringComparer.Ordinal) { Dean },
            DirectorPolicy: DramaFixtures.DirectorPolicy()));

        var selected = Assert.IsType<SelectionResult>(plan.Selection.Result);
        Assert.Equal(storylet.Id, selected.Storylet.Id);
        Assert.Equal(Sam, selected.Bindings["other"]);
        var direction = Assert.IsType<AgentTurnJournal>(selected.AgentDirection);
        Assert.Equal(2, direction.Proposals.Count);
        Assert.Contains(direction.Proposals, proposal => proposal.AgentId == Dean);
        Assert.Contains(direction.Proposals, proposal => proposal.AgentId == Sam);
        Assert.Equal(Sam, direction.ChosenAgentId);
        Assert.Equal("re-selected the director's pick", direction.Note);
    }

    [Fact]
    public void WifeInitiatedSingleOther_EmitsBothRealGuidMen_AndPickedPartnerConstrainsOtherToSam()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "test.real-guid.wife-one-other",
            initiatorRole: "wife",
            intentionPredicate: "true",
            intentionStrength: "1",
            preconditions: "present(wife) and present(other) and together(wife, other)",
            tags: ["agenda:intimacy"],
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1),
            ]);
        var agents = PartyCast(LivingRoom, LivingRoom);

        var outcome = Select(storylet, agents, dyads: []);

        Assert.NotNull(outcome.Result);
        Assert.Equal(Dean, outcome.Result!.Bindings["other"]);
        var eligible = outcome.Report.Candidates
            .Where(candidate => candidate.StoryletId == storylet.Id && candidate.Eligible)
            .ToList();
        Assert.Equal(2, eligible.Count);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Dean);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Sam);

        var state = DramaFixtures.State(agents: agents, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var constrained = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            IntentionCalculator.Compute(agents, [storylet], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            ScenarioId,
            PickedStoryletId: storylet.Id,
            StepIndex: 2,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            PickedInitiatorAgentId: Becky,
            PickedPartnerAgentId: Sam));

        Assert.NotNull(constrained.Result);
        Assert.Equal(Becky, constrained.Result!.Bindings["wife"]);
        Assert.Equal(Sam, constrained.Result.Bindings["other"]);
    }

    [Fact]
    public void GroupStorylet_BindsOnlyTheActiveRealGuidOtherMan()
    {
        var oneManStorylet = OneManStorylet();
        var storylet = oneManStorylet with
        {
            Payload = oneManStorylet.Payload with
            {
                GroupScene = true,
                GroupParticipants = ["wife", "other"],
            },
        };
        var agents = PartyCast(Kitchen, LivingRoom);
        var state = DramaFixtures.State(agents: agents);
        var participants = new EncounterParticipantSet(
            Becky,
            [Sam],
            [],
            EncounterHusbandRole.Absent,
            null,
            [],
            2);

        var result = EncounterBinder.Enumerate(
            storylet,
            [("wife", "true"), ("other", "true")],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            agents,
            DramaFixtures.View(state),
            participants);

        Assert.Equal(EncounterBindingMode.AllCurrent, EncounterBinder.Project(storylet).Mode);
        Assert.Equal(Sam, Assert.Single(result.Bindings)["other"]);
    }

    private static IReadOnlyList<AgentRuntime> PartyCast(string deanLocation, string samLocation) =>
    [
        Agent(Becky, "wife", LivingRoom),
        Agent(Dean, "other", deanLocation),
        Agent(Ken, "husband", Kitchen),
        Agent(Sam, "other", samLocation),
    ];

    private static StoryletEntry OneManStorylet() => DramaFixtures.MakeStorylet(
        "test.real-guid.one-other",
        initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
        preconditions: "present(wife) and present(other) and together(wife, other)",
        roles:
        [
            DramaFixtures.Role("wife"),
            DramaFixtures.Role("other", order: 1),
        ]);

    private static StoryletEntry TwoManStorylet(string id = "test.real-guid.two-other") => DramaFixtures.MakeStorylet(
        id,
        initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
        preconditions: "present(wife) and present(other) and present(other2) and together(wife, other)",
        roles:
        [
            DramaFixtures.Role("wife"),
            DramaFixtures.Role("other", order: 1),
            DramaFixtures.Role("other2", order: 2),
        ]);

    private static AgentRuntime Agent(string id, string role, string location)
    {
        var agent = DramaFixtures.Agent(id, role, location: location);
        agent.Dims["drive.pursuit"] = 70m;
        agent.Dims["need.sexual"] = 70m;
        agent.Dims["need.attention"] = 60m;
        agent.Dims["sex.libido"] = 70m;
        return agent;
    }

    private static SelectionOutcome Select(
        StoryletEntry storylet,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<(string A, string B, decimal Attraction)> dyads)
    {
        var state = DramaFixtures.State(
            agents: agents,
            dyads: dyads.Select(pair => DramaFixtures.Dyad(pair.A, pair.B, attraction: pair.Attraction)).ToList(),
            stepIndex: 2);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }
}
