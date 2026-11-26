using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The marital-room clause split (2026-11-21 night). The reported seed-40 step 24 carried ONE explanatory sentence into
/// the contract; the writer echoed it and the lexical mirror then failed the step for obeying instructions. The fix
/// separates the two halves: a short must-include EVENT phrase (the room is the one she shares with her husband) and a
/// short distinctive must-not PHRASE (the other man's own room). These tests pin both, and prove the verifier passes a
/// compliant marital-room scene and catches a scene that really restages it.
/// </summary>
public sealed class MaritalRoomClauseTests
{
    [Fact]
    public void TheContract_SplitsTheRequirementAndTheProhibition()
    {
        var positions = MaritalPositions();

        foreach (var position in positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => string.Equals(clause, ContractBuilder.MaritalRoomRequirement, StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustNot,
                clause => string.Equals(clause, ContractBuilder.MaritalRoomProhibition, StringComparison.Ordinal));

            // The requirement is a short event phrase, not the long explanatory sentence the writer echoed.
            Assert.True(ContractBuilder.MaritalRoomRequirement.Length < 100);
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("his things are here", StringComparison.OrdinalIgnoreCase));
            // The prohibition is a distinctive phrase, not a description of the risk.
            Assert.True(ContractBuilder.MaritalRoomProhibition.Length < 80);
            Assert.DoesNotContain(
                position.Contract.MustNot,
                clause => clause.Contains("could come to this room", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void ACompliantMaritalRoomScene_PassesBothClauses()
    {
        // The room is the marriage bed (the requirement), the other man has NOT restaged it as his own (the
        // prohibition), and the husband's things are present as the requirement's own evidence.
        const string scene =
            "<public>They were in the room she shared with her husband: his things were on the dresser and his side of "
            + "the bed was still rumpled, and the door to the hall stood ajar. Dean came to her and she let him, and the "
            + "risk of the open door was the charge between them. She kept her voice down and listened past him for a "
            + "sound in the hall.</public>";

        var violations = Verify(scene);

        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith(VerificationKinds.MustIncludeMissing + ": ", StringComparison.Ordinal)
                && violation.Evidence.Contains("room she shares with her husband", StringComparison.Ordinal));
        Assert.DoesNotContain(
            violations,
            violation => violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal));
    }

    [Fact]
    public void ASceneThatRestagesItAsTheOtherMansOwnRoom_IsCaught()
    {
        const string scene =
            "<public>The room was the other man's own room, not the one she shared with her husband: Dean's bag was by "
            + "the bed and his things were the only things in it. He came to her and she let him, and the door was "
            + "locked because there was no husband to hear them.</public>";

        var violations = Verify(scene);

        var forbidden = Assert.Single(
            violations,
            violation => violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal));
        Assert.Contains(ContractBuilder.MaritalRoomProhibition, forbidden.Evidence, StringComparison.Ordinal);
    }

    private static IReadOnlyList<VerificationViolation> Verify(string scene)
    {
        var positions = MaritalPositions();
        var policy = DramaVerifyFixtures.Policy();
        policy = policy with
        {
            // Both lexical halves ON: this is the check the reported step died on, and the split is what makes it pass.
            Deterministic = policy.Deterministic with { MustIncludeTermCheck = true, MustNotTermCheck = true },
        };

        return DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            positions,
            [],
            DramaVerifyFixtures.Presence(),
            [],
            policy,
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            ScenePositions: positions,
            SceneWordBand: new WordRange(1, 1000),
            BoundAgentIds: ["becky"],
            SceneLocationId: DramaFixtures.LivingRoom));
    }

    /// <summary>
    /// The real contract builder, with a minimal storylet so the ONLY clauses under test are the marital pair; the beat is
    /// a marital room (the risk flag the place ranker sets when it chooses the marriage bed with her husband nearby).
    /// </summary>
    private static IReadOnlyList<PositionPlan> MaritalPositions()
    {
        var storylet = new StoryletEntry(
            "marital.test",
            1,
            new Storylet(
                Initiator: new StoryletInitiator("wife", null),
                Intention: new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
                Roles:
                [
                    new StoryletRole("wife", "true", true, 0),
                    new StoryletRole("other", "true", true, 1),
                ],
                Preconditions: "true",
                Interest: "7",
                Tags: ["content:test"],
                Checks: [],
                Effects: [],
                Contract: new StoryletContract([], [], "stop when the moment passes", []),
                Tempo: "tempo.steady",
                Duration: new MinuteRange(10, 20),
                Gap: new MinuteRange(0, 0),
                IntensityBand: new IntensityBand(1, 3),
                Cooldown: new StoryletCooldown(null, 2, new StoryletScope()),
                Milestones: [],
                ClosesBasins: null));

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky",
            ["dean"] = "Dean",
        };

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            Rung: 2,
            [],
            controls,
            names,
            Spouses: null,
            SceneLocationLabel: "Guest room",
            MaritalRoomRisk: true));

        return contracts.Positions;
    }
}
