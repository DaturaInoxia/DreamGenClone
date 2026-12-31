using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0B (D-527): a proposal belongs to the concrete bound agent, not the first man seen with that role, and every
/// other slot has the same pursue goal.
/// </summary>
public sealed class AgentDirectorMultiManTests
{
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string Ken = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string Dean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string Sam = "28d673b0-88ce-4932-a99e-65c5b4957412";

    [Fact]
    public void Other2_HasTheSamePursueSexGoalAsOther()
    {
        Assert.Equal(AgentGoals.ForRole("other"), AgentGoals.ForRole("other2"));
    }

    [Fact]
    public void SamBoundAsOther_FilesTheProposalToSam_NotDean()
    {
        var entry = Storylet("om.pursue", "other");
        var turn = AgentDirector.Decide(Input(
            [entry],
            [Candidate(entry, ("other", Sam), ("wife", Becky))],
            [
                Agent(Becky, "wife"),
                Agent(Dean, "other"),
                Agent(Ken, "husband"),
                Agent(Sam, "other"),
            ],
            [Becky, Sam]));

        var proposal = Assert.Single(turn.Proposals);
        Assert.Equal(Sam, proposal.AgentId);
        Assert.Equal("pursue-sex", proposal.Goal.Kind);
    }

    [Fact]
    public void AnotherInitiatedStorylet_IsNotDropped_WhenTheConcreteAgentIsOther2()
    {
        var entry = Storylet("om.proposition", "other2");
        var turn = AgentDirector.Decide(Input(
            [entry],
            [Candidate(entry, ("other2", Sam), ("wife", Becky))],
            [
                Agent(Becky, "wife"),
                Agent(Dean, "other"),
                Agent(Ken, "husband"),
                Agent(Sam, "other"),
            ],
            [Becky, Sam]));

        Assert.NotEmpty(turn.Proposals);
        Assert.Equal(Sam, Assert.Single(turn.Proposals).AgentId);
    }

    [Fact]
    public void TwoCoLocatedMen_SelectorEmitsBothProposals_AndDirectorSelectsSamWhenDeanAlreadyActed()
    {
        var entry = Storylet("om.pursue", "other");
        var agents = new[]
        {
            Agent(Becky, "wife"),
            Agent(Dean, "other"),
            Agent(Ken, "husband"),
            Agent(Sam, "other"),
        };
        var state = DramaFixtures.State(agents: agents, stepIndex: 2);
        var view = DramaFixtures.View(state);
        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [entry],
            agents,
            IntentionCalculator.Compute(agents, [entry], view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));

        var eligible = outcome.Report.Candidates
            .Where(candidate => candidate.StoryletId == entry.Id && candidate.Eligible)
            .ToList();
        Assert.Equal(2, eligible.Count);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Dean);
        Assert.Contains(eligible, candidate => candidate.Bindings["other"] == Sam);

        var turn = AgentDirector.Decide(
            Input([entry], outcome.Report.Candidates, agents, [Becky, Dean, Ken, Sam]),
            agentsActedThisRound: new HashSet<string>(StringComparer.Ordinal) { Dean });

        Assert.Equal(2, turn.Proposals.Count);
        Assert.Contains(turn.Proposals, proposal => proposal.AgentId == Dean);
        Assert.Contains(turn.Proposals, proposal => proposal.AgentId == Sam);
        Assert.NotNull(turn.Proposal);
        Assert.Equal(Sam, turn.Proposal!.AgentId);
        Assert.Equal(Sam, turn.Proposal.Candidate.Bindings["other"]);
    }

    [Fact]
    public void MissingBoundInitiator_ThrowsConfigurationDiagnostic()
    {
        var entry = Storylet("om.pursue", "other");
        var error = Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(() =>
            AgentDirector.Decide(Input(
                [entry],
                [Candidate(entry, ("wife", Becky))],
                [Agent(Becky, "wife"), Agent(Dean, "other")],
                [Becky, Dean])));

        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    [Fact]
    public void PerManActPreference_ReachesTheDirectorPolicy()
    {
        var act = Storylet("act.kiss.other.test", "other", ["ladder", "agenda:pursue"]);
        var overture = Storylet("om.pursue", "other");
        var turn = AgentDirector.Decide(Input(
            [act, overture],
            [
                Candidate(act, ("other", Dean), ("wife", Becky)),
                Candidate(overture, ("other", Dean), ("wife", Becky)),
            ],
            [
                Agent(Becky, "wife"),
                Agent(Dean, "other", riskTolerance: 80m),
                Agent(Ken, "husband"),
                Agent(Sam, "other"),
            ],
            [Becky, Dean],
            mayPreferActByOther: new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                [Dean] = true,
                [Sam] = false,
            }));

        var proposal = Assert.Single(turn.Proposals, candidate => candidate.AgentId == Dean);
        Assert.True(
            proposal.Candidate.Entry.Id == act.Id,
            $"picked {proposal.Candidate.Entry.Id}; blocked=[{string.Join(" | ", (turn.Blocked ?? []).Select(b => $"{b.AgentId}:{b.StoryletId}:{b.Condition}"))}] proposals=[{string.Join(" | ", turn.Proposals.Select(p => $"{p.AgentId}:{p.Candidate.Entry.Id}:{p.Utility}"))}]");
    }

    private static AgentTurnInput Input(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<EligibilityCandidate> candidates,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<string> coLocated,
        bool mayPreferAct = false,
        IReadOnlyDictionary<string, bool>? mayPreferActByOther = null) => new(
            storylets,
            candidates,
            agents,
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: coLocated,
            Intent: new EncounterIntent("encounter", "other", "finish", "concealed", 1m, []),
            Policy: DramaFixtures.DirectorPolicy(),
            Phase: EncounterPhase.None,
            MayPreferAct: mayPreferAct,
            MayPreferActByOther: mayPreferActByOther);

    private static StoryletEntry Storylet(string id, string initiator, IReadOnlyList<string>? tags = null) => new(
        id,
        1,
        new Storylet(
            Initiator: new StoryletInitiator(initiator, null),
            Intention: new StoryletIntention($"agent({initiator}).drive.pursuit > 0", $"agent({initiator}).drive.pursuit"),
            Roles:
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole(initiator, "true", true, 1),
            ],
            Preconditions: "true",
            Interest: "10",
            Tags: tags ?? ["agenda:pursue"],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract([], [], "stop", []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 10),
                        Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 2),
            Cooldown: new StoryletCooldown(60, null, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null));

    private static EligibilityCandidate Candidate(
        StoryletEntry entry,
        params (string Role, string AgentId)[] bindings)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (role, agentId) in bindings)
        {
            map[role] = agentId;
        }

        return new EligibilityCandidate(
            entry.Id,
            map,
            Eligible: true,
            Failed: [],
            IntentionStrength: 50m,
            Interest: 50m,
            EnvelopeFit: 1m,
            TendencyBias: 1m,
            Salience: 100m,
            FailedClauses: []);
    }

    private static AgentRuntime Agent(string agentId, string role, decimal riskTolerance = 50m)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["drive.pursuit"] = 70m,
            ["need.sexual"] = 70m,
            ["need.attention"] = 80m,
            ["disposition.riskTolerance"] = riskTolerance,
            ["disposition.compersion"] = 20m,
            ["disposition.humiliation"] = 20m,
            ["disposition.voyeurism"] = 50m,
            ["disposition.encouragement"] = 50m,
            ["disposition.attachment"] = 50m,
            ["disposition.assertiveness"] = 50m,
            ["sex.libido"] = 70m,
        };
        return new AgentRuntime(
            agentId,
            role,
            AgentControl.Engine,
            Principal: true,
            DisplayName: agentId,
            CharacterDefinitionId: null,
            LocationId: "living-room",
            Dims: dims,
            Enums: new SortedDictionary<string, string>(StringComparer.Ordinal),
            Desires: [],
            Fantasies: [],
            Limits: [],
            Attractions: [],
            TraitTags: []);
    }
}
