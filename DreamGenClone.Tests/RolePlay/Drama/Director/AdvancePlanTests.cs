using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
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
    public void GenesisEstablishedPairWithoutLiveAdvance_DoesNotExcludeFlirtOrDisplayWithPlanNeeded()
    {
        var route = Route("brief.slip-away");
        var flirt = Flirt("wife.flirt.test");
        var overture = Overture("om.flirt");
        var blockedAct = BandAct("test.act.2a", preconditions: "false");
        var backstory = new[]
        {
            DramaFixtures.MakeFact("g0", "lovers-before", 0, ("a", "becky"), ("b", "dean")) with { StepIndex = 0 },
            DramaFixtures.MakeFact("g1", "crossed", 0, ("a", "becky"), ("b", "dean")) with { StepIndex = 0 },
        };

        var result = Select([route, flirt, overture, blockedAct], backstory);

        var flirtRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.flirt.test");
        var overtureRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");

        Assert.True(flirtRow.Eligible, string.Join(",", flirtRow.Failed));
        Assert.DoesNotContain("plan:needed", flirtRow.Failed);
        Assert.True(overtureRow.Eligible, string.Join(",", overtureRow.Failed));
        Assert.DoesNotContain("plan:needed", overtureRow.Failed);
    }

    /// <summary>
    /// D-516 (session 9d5555aa step 9): the old formal accept is history. A later taken display still owes the other
    /// man's own overture, so the route may not be reserved under `plan:needed` and consume the slip before he answers.
    /// </summary>
    [Fact]
    public void AcceptedFormalAdvance_LaterTakenDisplay_DoesNotReserveTheRouteWhileTheOvertureIsOwed()
    {
        var route = Route("brief.slip-away");
        var overture = Overture("om.flirt");
        var blockedAct = BandAct("test.act.2a", preconditions: "false");

        var result = Select(
            [route, overture, blockedAct],
            [Answer(AdvanceResponse.Accept, stepIndex: 1), Displayed(step: 5), DisplayAnswer(step: 5)]);

        var routeRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.slip-away");
        var overtureRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "om.flirt");

        Assert.True(routeRow.Eligible);
        Assert.DoesNotContain("plan:needed", routeRow.Failed);
        Assert.True(overtureRow.Eligible, string.Join(",", overtureRow.Failed));
        Assert.DoesNotContain("plan:needed", overtureRow.Failed);
    }

    [Fact]
    public void AcceptedFormalAdvance_LaterTakenDisplay_WhenTheWifeActed_TheManagerPicksTheOverture()
    {
        var storylets = new[]
        {
            Route("brief.slip-away"),
            Overture("om.flirt"),
            BandAct("test.act.2a", preconditions: "false"),
        };
        var facts = new[] { Answer(AdvanceResponse.Accept, stepIndex: 1), Displayed(step: 5), DisplayAnswer(step: 5) };
        var cast = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: cast, facts: facts, clockMinute: 300, stepIndex: 6);
        var scene = SceneSelectionContext.For(facts, cast, stepIndex: 6, DramaFixtures.PostEncounterPolicy());
        Assert.NotNull(scene);
        Assert.False(scene!.MayPreferAct);

        var request = new SelectionRequest(
            storylets,
            cast,
            IntentionCalculator.Compute(cast, storylets, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            6,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene,
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
        var outcome = StoryletSelector.TrySelect(request);
        var drawable = outcome.Report.Candidates
            .Where(candidate => candidate.Eligible && candidate.Salience > 0m)
            .ToList();

        Assert.Contains(drawable, candidate => candidate.StoryletId == "brief.slip-away");
        Assert.Contains(drawable, candidate => candidate.StoryletId == "om.flirt");

        var turn = AgentDirector.Decide(
            new AgentTurnInput(
                storylets,
                drawable,
                cast,
                PlaceUndressLimit: "full",
                CoLocatedAgentIds: ["becky", "dean", "ken"],
                Intent: new EncounterIntent(
                    "encounter", "other", "finish", "concealed", 1m,
                    [EncounterManager.Privacy]),
                Policy: DramaFixtures.DirectorPolicy(),
                Phase: scene.Phase,
                DisplayResponse: scene.DisplayResponse,
                MayPreferAct: scene.MayPreferAct),
            agentsActedThisRound: new HashSet<string>(["becky"], StringComparer.Ordinal));

        Assert.NotNull(turn.Proposal);
        Assert.Equal("om.flirt", turn.Proposal!.Candidate.Entry.Id);
        Assert.Equal("dean", turn.Proposal.AgentId);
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
            Scene: new SceneSelectionContext(false, true, false) { Phase = EncounterPhase.None },
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy());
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

    private static StoryletEntry Overture(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            preconditions: "true",
            interest: "10",
            tags: ["agenda:pursue", "content:flirt"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('advance-started', {a: other, b: wife, kind: 'overture', beat: 'om.flirt'}, channel: 'Private')"]);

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

    private static Fact Displayed(int step)
        => DramaFixtures.MakeFact(
            "f-display", "displayed", step,
            ("a", "becky"), ("b", "dean"), ("what", "kneel")) with { StepIndex = step };

    private static Fact DisplayAnswer(int step)
        => DramaFixtures.MakeFact(
            "f-display-answer", DisplayResponseState.DisplayAnsweredFactType, step,
            ("a", "becky"), ("b", "dean"), ("what", "kneel"), ("how", "taken")) with { StepIndex = step };
}
