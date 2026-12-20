using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-446: the response is path-aware in selection. A compromise withholds the highest available act band so the lower
/// counter-act is the one proposed; an accepted advance that cannot become an immediate act reserves the route producer
/// (the 9cc8eeaa eligible-but-never-proposed defect), while an immediate act needs no plan.
/// </summary>
public sealed class AdvancePlanTests
{
    [Fact]
    public void Compromise_WithholdsTheHighestBand_AndLeavesTheLowerCounter()
    {
        var result = Select(
            [BandAct("test.act.3a"), BandAct("test.act.2a")],
            [Answer(AdvanceResponse.Compromise, stepIndex: 1)]);

        var high = result.Report.Candidates.Single(candidate => candidate.StoryletId == "test.act.3a");
        var low = result.Report.Candidates.Single(candidate => candidate.StoryletId == "test.act.2a");

        Assert.False(high.Eligible);
        Assert.Contains("response:compromise", high.Failed);
        Assert.True(low.Eligible);
        Assert.Equal("test.act.2a", result.Storylet.Id);
    }

    [Fact]
    public void AcceptedAdvance_DoesNotWithholdTheHighestBand()
    {
        var result = Select(
            [BandAct("test.act.3a"), BandAct("test.act.2a")],
            [Answer(AdvanceResponse.Accept, stepIndex: 1)]);

        Assert.True(result.Report.Candidates.Single(candidate => candidate.StoryletId == "test.act.3a").Eligible);
        Assert.True(result.Report.Candidates.Single(candidate => candidate.StoryletId == "test.act.2a").Eligible);
    }

    [Fact]
    public void AcceptedAdvance_WithNoActAvailable_ReservesTheRouteProducer()
    {
        var route = Route("brief.slip-away");
        var flirt = Flirt("wife.flirt.test");
        var blockedAct = BandAct("test.act.2a", preconditions: "false");

        var result = Select(
            [route, flirt, blockedAct],
            [Answer(AdvanceResponse.Accept, stepIndex: 1)]);

        var routeRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.slip-away");
        var flirtRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.flirt.test");

        Assert.True(routeRow.Eligible);
        Assert.False(flirtRow.Eligible);
        Assert.Contains("plan:needed", flirtRow.Failed);
        Assert.Equal("brief.slip-away", result.Storylet.Id);
    }

    [Fact]
    public void AcceptedAdvance_WithAnImmediateActEligible_DoesNotReserveTheRoute()
    {
        var route = Route("brief.slip-away");
        var act = BandAct("test.act.2a");

        var result = Select([act, route], [Answer(AdvanceResponse.Accept, stepIndex: 1)]);

        var routeRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.slip-away");
        var actRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "test.act.2a");

        Assert.True(routeRow.Eligible);
        Assert.DoesNotContain("plan:needed", routeRow.Failed);
        Assert.True(actRow.Eligible);
    }

    private static SelectionResult Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var cast = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(
            agents: cast,
            facts: facts,
            clockMinute: 300,
            stepIndex: 2);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);
        var request = new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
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
            Scene: new SceneSelectionContext(false, true, false) { Phase = EncounterPhase.None });
        return StoryletSelector.Select(request);
    }

    private static StoryletEntry BandAct(string id, string preconditions = "true")
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            preconditions: preconditions,
            interest: "10",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '" + id[(id.LastIndexOf('.') + 1)..] + "', scene: world.scene.number}, channel: 'Private')"]);

    private static StoryletEntry Route(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            preconditions: "present(wife) and present(other)",
            interest: "10",
            tags: ["agenda:conceal", "content:relocation", "theme:brief-disappearance"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

    private static StoryletEntry Flirt(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            preconditions: "present(wife) and present(other)",
            interest: "10",
            tags: ["agenda:opportunity", "agenda:attention-seeking", "content:flirt"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

    private static Fact Answer(string verdict, int stepIndex)
        => DramaFixtures.MakeFact(
            "f-" + verdict,
            AdvanceResponse.FactType,
            0,
            ("a", "becky"),
            ("b", "dean"),
            ("kind", AdvanceResponse.Formal),
            ("beat", "test.formal"),
            ("verdict", verdict),
            ("score", 0.5m)) with
        {
            StepIndex = stepIndex,
        };
}
