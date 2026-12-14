using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// 2026-12-07 (session efa0d961 steps 3-4): the pre-scene stand-down (a scene-continuity pass that keeps the ordinary
/// pool off the beat while an escalation is eligible) spared the display and the watchful beats but excluded the other
/// man's whole pursuit family. The journal's own failure string was <c>scene-continuity</c> on
/// <c>om.flirt</c>/<c>om.pursue</c>/<c>om.proposition</c>; the wife's display and the husband's discovery survived, and
/// the night became the two-proposal loop (her display, his discovery). The pursuit is the encounter's entry, not
/// ordinary pool (DECISIONS D-011; the operator's arc: her flash is answered by his flirt).
/// </summary>
public sealed class PursuitIsNeverExcludedTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void ThePreSceneStandDown_KeepsTheOtherMansPursuit_AndStillExcludesTheOrdinaryPool()
    {
        var outcome = Select();

        var pursuit = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "om.pursue");
        Assert.True(pursuit.Eligible, $"the pursuit must survive the stand-down: [{string.Join(", ", pursuit.Failed)}]");
        Assert.DoesNotContain(StoryletSelector.SceneContinuityFailure, pursuit.Failed);

        var display = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "display.kneel");
        Assert.True(display.Eligible);

        var watchful = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "discovery.someone-notices");
        Assert.True(watchful.Eligible);

        // The pass keeps its purpose: the ordinary social beat is still the stand-down's to exclude.
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.False(ordinary.Eligible);
        Assert.Contains(StoryletSelector.SceneContinuityFailure, ordinary.Failed);
    }

    private static SelectionOutcome Select()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.kiss",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number})"],
            contract: new StoryletContract([], [], "stop at the act", []));

        var pursuit = DramaFixtures.MakeStorylet(
            "om.pursue",
            initiatorRole: "other",
            intentionPredicate: "true",
            intentionStrength: "1",
            tags: ["agenda:pursue"],
            roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)],
            preconditions: "present(other) and present(wife)",
            interest: "10");

        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "10");

        var display = DramaFixtures.MakeStorylet(
            "display.kneel",
            tags: ["content:display", "theme:exhibitionism", "agenda:display"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");

        var watchful = DramaFixtures.MakeStorylet(
            "discovery.someone-notices",
            initiatorRole: "husband",
            intentionPredicate: "true",
            intentionStrength: "1",
            tags: ["agenda:watchful", "branch:discovery"],
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
            preconditions: "true",
            interest: "10");

        var storylets = new List<StoryletEntry> { act, pursuit, ordinary, display, watchful };
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m),
            DramaFixtures.Agent(Other, "other"),
            DramaFixtures.Agent(Husband, "husband"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.None,
        };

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
            4,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene));
    }
}
