using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// Phase 0A (D-527): a proposal belongs to the concrete bound agent, not the first man seen with that role, and every
/// other slot has the same pursue goal. Display debt must also be per concrete viewer; the current AgentTurnInput has
/// one DisplayResponse for the whole turn, so a Sam-only debt cannot be expressed without leaking to Dean. RED.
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
                Agent(Sam, "other2"),
            ],
            [Becky, Sam]));

        Assert.NotEmpty(turn.Proposals);
        Assert.Equal(Sam, Assert.Single(turn.Proposals).AgentId);
    }

        /// <summary>
        /// D-527 per-viewer display debt. The desired contract: Sam's owed overture blocks only Sam; Dean still proposes.
        /// The current AgentTurnInput carries one DisplayResponse value and AgentDirector applies it to every agent with
        /// role `other`, so this cannot pass. It is deliberately RED until a per-agent/per-viewer map is the input.
        /// </summary>
        [Fact]
        public void SamsDisplayDebt_DoesNotBlockDeansProposal()
        {
            var entry = Storylet("om.proposition", "other");
            var fine = Storylet("om.pursue", "other");
            var turn = AgentDirector.Decide(Input(
                [entry, fine],
                [
                    Candidate(entry, ("other", Sam), ("wife", Becky)),
                    Candidate(fine, ("other", Dean), ("wife", Becky)),
                ],
                [
                    Agent(Becky, "wife"),
                    Agent(Dean, "other"),
                    Agent(Ken, "husband"),
                    Agent(Sam, "other"),
                ],
                [Becky, Dean, Sam]) with
                {
                    // Sam's display was taken. Dean has no debt.
                    DisplayResponse = new DisplayResponseSnapshot(
                        Owed: true,
                        AnswerStep: 3,
                        How: "taken",
                        DisplayWhat: "kneel"),
                });

            Assert.Contains(turn.Proposals, proposal => proposal.AgentId == Dean);
            Assert.DoesNotContain(turn.Proposals, proposal => proposal.AgentId == Sam);
        }

    private static AgentTurnInput Input(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<EligibilityCandidate> candidates,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<string> coLocated) => new(
            storylets,
            candidates,
            agents,
            PlaceUndressLimit: "full",
            CoLocatedAgentIds: coLocated,
            Intent: new EncounterIntent("encounter", "other", "finish", "concealed", 1m, []),
            Phase: EncounterPhase.None);

    private static StoryletEntry Storylet(string id, string initiator) => new(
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
            Tags: ["agenda:pursue"],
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

    private static AgentRuntime Agent(string agentId, string role)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["drive.pursuit"] = 70m,
            ["need.sexual"] = 70m,
            ["need.attention"] = 80m,
            ["disposition.riskTolerance"] = 50m,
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
