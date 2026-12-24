using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using SettingsChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// FIX 1 (live DRAMA-VER-001, step <c>3bd4af41-0280-4ed4-a22d-7704073422b3:step:7:1</c>, storylet
/// <c>husband.encourage</c>): the resolved branch was <c>falls-flat</c>, the branch clause read "the attempt lands on
/// nobody", and the scene satisfied it by having NOTHING happen - "Ken draws a breath to say it but Becky stands up and
/// leaves; no attempt is made". The verifier correctly rejected it because the planned outcome (the attempt falling
/// flat) was not rendered.
/// <para>
/// The contract now says the attempt IS made and fails, naming the subject and the action; the per-class clause says
/// what the refusal looks like ("tries and is refused", "the words do not come", "it goes nowhere") instead of what does
/// not happen. Both the scene prompt and the verifier prompt carry that instruction, and the verifier prompt tells the
/// model that a scene with no attempt has not rendered a non-landing branch.
/// </para>
/// </summary>
public sealed class FallsFlatAttemptContractTests
{
    private const string Success = "Say the thing that makes it allowed.";
    private const string Failure = "the attempt is made and it goes nowhere";
    private const string AttemptInstruction =
        "The attempt IS made and it does not land: Becky tries to say the thing that makes it allowed and it goes "
        + "nowhere.";

    [Fact]
    public void Contract_StatesTheAttemptIsMadeAndFails()
    {
        var contract = FallsFlatContract();
        var text = ContractBuilder.Render(contract);

        Assert.Contains(AttemptInstruction, text, StringComparison.Ordinal);
        Assert.Contains("tries to tell Ken and is refused", text, StringComparison.Ordinal);
        Assert.Contains("the words do not come", text, StringComparison.Ordinal);
        Assert.DoesNotContain("does not make the disclosure", text, StringComparison.Ordinal);

        // The must-include and the playable instruction agree: the attempt is made and it fails.
        Assert.Contains(Failure, contract.MustInclude);
        var outcome = Assert.Single(contract.ResolvedOutcomes!);
        Assert.False(outcome.Lands);
        Assert.Contains(Failure, outcome.Clauses!);
        Assert.Contains(outcome.PlayableClauses!, clause => clause.StartsWith(
            "The attempt IS made and it does not land:", StringComparison.Ordinal));
    }

    /// <summary>The writer's prompt carries the attempt instruction, not only the ambiguous branch clause.</summary>
    [Fact]
    public void ScenePrompt_AsksForTheAttemptThatFails()
    {
        var prompt = DramaScenePromptBuilder.Build(new ScenePromptRequest(
            FallsFlatContract(),
            DramaFixtures.Setup(),
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            PromptFixtures.EngineSettings(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            PromptFixtures.Rung(),
            null,
            DramaFixtures.Timeframe(),
            300));

        Assert.Contains(AttemptInstruction, prompt.Text, StringComparison.Ordinal);
        Assert.Contains(Failure, prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The verifier is told the same thing: the resolved outcome carries the attempt clause, and the system rules say a
    /// scene that never attempts a non-landing branch has not rendered it. The verifier's live rejection was correct;
    /// with the contract fixed the input it judges now states the attempt requirement, so an attempt-less scene is
    /// rejected for the right reason and an attempt that fails is accepted.
    /// </summary>
    [Fact]
    public void VerifierPrompt_CarriesTheAttemptRequirement_AndASceneWithoutItIsAViolation()
    {
        var contract = FallsFlatContract();
        var request = new VerifierRequest(
            "session-1",
            "step-7",
            [new VerifierPosition("becky", contract, "<public>She waits.</public>", "she is at the party")],
            [],
            new VerifierScene("Ken draws a breath to say it but Becky stands up and leaves.", contract));

        var user = VerifierPromptTemplate.BuildUserPrompt(request);
        Assert.Contains("\"lands\":false", user, StringComparison.Ordinal);
        Assert.Contains("tries to say the thing that makes it allowed", user, StringComparison.Ordinal);
        Assert.Contains("tries to tell Ken and is refused", user, StringComparison.Ordinal);

        Assert.Contains("requires the ATTEMPT to be made", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    private static BeatContract FallsFlatContract()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "husband.encourage",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            checks:
            [
                DramaFixtures.Check(
                    "beat",
                    outcomeClass: OutcomeClass.Disclosure,
                    propensity: "0",
                    outcomes:
                    [
                        DramaFixtures.Outcome("lands", mustInclude: [Success]),
                        DramaFixtures.Outcome("falls-flat", mustInclude: [Failure]),
                    ]),
            ],
            contract: new StoryletContract([Success], [], "Stop when the moment has passed.", []));

        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["husband"] = "ken",
            },
            [new ResolvedCheck("beat", OutcomeClass.Disclosure, "becky", new PropensityTerms(0.5m, 1m, 0.5m), 0.9m, "falls-flat")],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["ken"] = "Ken",
            })).Positions;

        return Assert.Single(positions).Contract;
    }

    /// <summary>The prompt-builder fixtures the shared Drama tests use, named together to keep the call short.</summary>
    private static class PromptFixtures
    {
        internal static EngineSettings EngineSettings()
            => new(
                1,
                10,
                3,
                0.5m,
                0.1m,
                2,
                new SectionBudgets(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 4000),
                new SettingsChannelFormat("public", "covert", "private"),
                [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
                new AutoPlay(10),
                new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review), null, CommitmentFixtures.Settings,
                ExposureRisk: DramaFixtures.ExposureRisk(),
                AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
                Finish: DramaFixtures.FinishPolicy(),
                Encounter: DramaFixtures.EncounterConfiguration(),
                Director: DramaFixtures.DirectorPolicy(),
                ClaimModes: DramaFixtures.ClaimModePolicy(),
                DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
                Placement: DramaFixtures.PlacementPolicy(),
                PostEncounter: DramaFixtures.PostEncounterPolicy(),
                PrivateTarget: DramaFixtures.PrivateTargetPolicy());

        internal static IntensityRung Rung()
            => new(
                3,
                "heated",
                new IntensityDirectives("the room narrows", "short sentences", "breathy", "urgent", "hands", "high"),
                ["stay in the moment"],
                ["melodrama"],
                "Climax");
    }
}
