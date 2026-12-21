using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-386 follow-up (runtime DRAMA-CFG-002): the agent-directed core returns reserved, pinned and opening-arrival beats
/// without an agent-direction journal. Those are not exposure decisions and must not require a route record.
/// </summary>
public sealed class ExposureRouteWiringTests
{
    [Fact]
    public void ResolveExposureSelection_DoesNotRequireADirection_ForANonExposureBeat()
    {
        var entry = DramaFixtures.MakeStorylet(
            "world.somewhere",
            initiatorRole: null,
            world: true,
            tags: ["content:world"]);
        var selected = new SelectionResult(
            entry,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            0m,
            [],
            new EligibilityReport([], null),
            [],
            DramaFixtures.LivingRoom,
            []);

        var resolved = DramaStepOrchestrator.ResolveExposureSelection(
            selected,
            request: null!,
            agents: [],
            catalog: null!);

        Assert.Same(selected, resolved);
        Assert.Null(resolved.AgentDirection);
    }

    [Fact]
    public void ResolveExposureSelection_WhenNoRouteExists_ReSelectsWithTheDirectGate_NotSeventeenBlockedActs()
    {
        // Session 8ea8c5b2's hot-tub shape: the open ladder's exposure acts are all blocked and no route can host them.
        // The agent path admits them by design; the fallback must switch the direct exposure gate ON, exclude the whole
        // blocked pool in one pass, and let the selector reach the legal act. The old fallback excluded only the picked
        // act and re-ran the agent-path flag, so a pool of 17 blocked acts threw DRAMA-CFG-002 after sixteen attempts.
        var wife = DramaFixtures.Agent("becky", "wife", arousal: 80m, location: "living-room");
        wife.Dims["need.attention"] = 50m;
        wife.Dims["need.climax"] = 70m;
        wife.Dims["disposition.exhibitionism"] = 80m;
        var agents = new List<AgentRuntime>
        {
            wife,
            DramaFixtures.Agent("dean", "other", location: "living-room"),
            DramaFixtures.Agent("ken", "husband", location: "kitchen"),
        };

        var storylets = new List<StoryletEntry>();
        for (var i = 0; i < 17; i++)
        {
            var blocked = DramaFixtures.MakeStorylet(
                "act.blocked." + i,
                tags: ["ladder", "agenda:pursue"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a'}, channel: 'Public')"]);
            blocked = blocked with
            {
                Payload = blocked.Payload with
                {
                    ExposureTier = ExposureTier.Bare,
                    PublicContact = PublicContact.Open,
                },
            };
            storylets.Add(blocked);
        }

        storylets.Add(DramaFixtures.MakeStorylet(
            "act.hand-brush",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1b'}, channel: 'Public')"]));

        var state = DramaFixtures.State(agents: agents, facts: [], clockMinute: 110, stepIndex: 6);
        var view = DramaFixtures.View(state);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            OpenActCode = "1a",
            ActKind = "brief",
            ActBudget = 2,
            ActsLanded = 1,
            BeatsInScene = 2,
        };
        var request = new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 6,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: DramaFixtures.Locations(),
            Scene: scene,
            Setup: DramaFixtures.ExposureSetup(),
            ExposureRisk: DramaFixtures.ExposureRisk(),
            RouteExposureBlockedActs: true);

        var selected = StoryletSelector.TrySelect(request with { PickedStoryletId = storylets[0].Id }).Result;
        Assert.NotNull(selected);

        var resolved = DramaStepOrchestrator.ResolveExposureSelection(
            selected,
            request,
            agents,
            catalog: null!);

        Assert.Equal("act.hand-brush", resolved.Storylet.Id);
    }

    [Fact]
    public void DirectionWithNote_CreatesAMinimalRouteRecord_WhenThereIsNoDirection()
    {
        var entry = DramaFixtures.MakeStorylet("act.gaze", tags: ["ladder"]);
        var selected = new SelectionResult(
            entry,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            0m,
            [],
            new EligibilityReport([], null),
            [],
            DramaFixtures.LivingRoom,
            []);

        var journal = DramaStepOrchestrator.DirectionWithNote(
            null,
            selected,
            "routed exposure:bare-contact-not-allowed-here via brief.slip-away to garden");

        Assert.Equal("act.gaze", journal.ChosenStoryletId);
        Assert.Equal(
            "routed exposure:bare-contact-not-allowed-here via brief.slip-away to garden",
            journal.Note);
        Assert.Empty(journal.Proposals);
        Assert.Null(journal.ManagerAllowed);
        Assert.Empty(journal.Blocked ?? []);
    }
}
