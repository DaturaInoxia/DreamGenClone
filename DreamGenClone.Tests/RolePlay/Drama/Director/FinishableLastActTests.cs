using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// THE BUDGET MUST BE SPENDABLE (2026-11-29, operator: *"if there is only 3 beats allowed then it needs to escalate quicker
/// to higher band, handjob, oral, penetrative then there is should be able to orgasm and finish"*).
/// <para>
/// A warm-up act (bare skin 2a, undress 2b, his cock out 2c, her breast 2d) is in no finish's code list, so a short encounter
/// that spends its LAST allowed act on one can never end: the promotion fires, finds nothing, and the scene drifts
/// (session b0655892 stopped at 2b and closed without a finish). On that last act beat the selector now excludes a warm-up
/// when a finishable act is eligible — so the scene climbs faster and can still end on an orgasm.
/// </para>
/// <para>
/// D-518 keeps this protection because it is not a forced menu: it only keeps the terminal budget beat finishable, and it
/// does nothing when no finishable act is legal. The act can still be touch, manual, oral, or penetrative; no ladder order
/// is imposed.
/// </para>
/// </summary>
public sealed class FinishableLastActTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";

    /// <summary>Last act beat of a brief (budget 2, one act landed): the warm-up is excluded, the finishable act plays.</summary>
    [Fact]
    public void OnTheLastActBeat_AWarmUp_IsExcluded_WhenAFinishableActIsAvailable()
    {
        var outcome = Select(actsLanded: 1, actBudget: 2);

        var warmUp = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.False(warmUp.Eligible);
        Assert.Contains("budget:must-end-finishable", warmUp.Failed);

        var finishable = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.True(finishable.Eligible, string.Join(", ", finishable.Failed));
    }

    /// <summary>Not the last beat: the warm-up is a perfectly good act, no exclusion.</summary>
    [Fact]
    public void BeforeTheLastActBeat_TheWarmUp_IsAllowed()
    {
        var outcome = Select(actsLanded: 0, actBudget: 2);

        var warmUp = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.True(warmUp.Eligible, string.Join(", ", warmUp.Failed));
    }

    /// <summary>No finishable act eligible: nothing is excluded, so the scene cannot deadlock.</summary>
    [Fact]
    public void WithNoFinishableActAvailable_TheWarmUp_StillPlays()
    {
        var outcome = Select(actsLanded: 1, actBudget: 2, withFinishable: false);

        var warmUp = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin");
        Assert.True(warmUp.Eligible, string.Join(", ", warmUp.Failed));
        Assert.DoesNotContain("budget:must-end-finishable", warmUp.Failed);
    }

    private static SelectionOutcome Select(int actsLanded, int actBudget, bool withFinishable = true)
    {
        // A finish whose own code list ends 3a, and an act that writes 3a: the pair that makes 3a "finishable".
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "finish.manual.him",
                tags: ["finish", "finish-him", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true and exists(fact('intimacy-step', {a: wife, b: other, code: '3a', scene: world.scene.number}))",
                interest: "40"),
            DramaFixtures.MakeStorylet(
                "act.bare-skin",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true",
                interest: "60",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Private')"]),
        };

        if (withFinishable)
        {
            storylets.Add(DramaFixtures.MakeStorylet(
                "act.manual.him",
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true",
                interest: "30",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a', scene: world.scene.number}, channel: 'Private')"]));
        }

        var acceptingTarget = DramaFixtures.Agent(Dean, "other");
        acceptingTarget = acceptingTarget with
        {
            Dims = new SortedDictionary<string, decimal>(acceptingTarget.Dims, StringComparer.Ordinal)
            {
                ["sex.libido"] = 100m,
                ["affect.arousal"] = 100m,
                ["disposition.conscience"] = 0m,
                ["disposition.boundaryFirmness"] = 0m,
                ["affect.guilt"] = 0m,
            },
        };
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 80m),
            acceptingTarget,
        };

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Dean), ("scene", (object)1m)]),
        };

        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            6,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            // THE MOVE CATALOG DECIDES WHAT CAN FINISH (2026-11-30): a manual-family move makes 3a/3b/3c finishable and
            // leaves the 2a warm-up unfinishable, which is the operator's design.
            FinishMoves:
            [
                new FinishMove("finish-locations", "On Tits", ["manual"], "nothing", 2, false, "him", null, null),
            ],
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = actsLanded + 1,
                LadderDepth = 2,
                ActsLanded = actsLanded,
                ActBudget = actBudget,
                ActFinishAllowed = true,
                ActKind = "brief",
            },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }
}
