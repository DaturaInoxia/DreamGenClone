using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-379 S2 (2026-12-15): the committed route's frame write. A beat whose own private relocation policy actually fired
/// appends the successor <c>encounter-frame</c> beside the open scene it happened in — the route destination, the
/// current place, the completion step — with every policy field copied exactly from the frame it succeeds. A refused,
/// suppressed or non-private movement writes nothing, so a failed route leaves the frame unchanged and a retry can run
/// the same route fresh.
/// </summary>
public sealed class PrivateRouteFrameTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Garden = "garden";
    private const string Commitment = "world.commit.a-private-room";

    [Fact]
    public void ACommittedRoute_AppendsOneSuccessorFrame_AndCopiesEveryPolicyField()
    {
        var openFrame = DramaFixtures.MakeFrameFact("open-frame", sceneNumber: 2, locationId: Garden);
        var step = new List<Fact>
        {
            SceneStepFact("beat", "scene-beat", ("a", Wife), ("code", Commitment)),
        };

        var result = Apply(
            step,
            prior: [OpenFact(2m, Garden), openFrame],
            sceneLocationId: "guest-room",
            routeRelocation: StoryletRelocations.PrivateRoom,
            routeApplied: true);

        // Exactly ONE successor frame, written beside the scene the route happened in.
        var successors = result.NewFacts.Where(fact => fact.FactTypeId == EncounterFrame.FactType).ToList();
        var successor = Assert.Single(successors);
        Assert.Equal(2m, successor.Args[EncounterFrame.Args.Scene]);

        // The latest reader takes the successor; the earlier frame stays in history.
        var facts = new List<Fact> { OpenFact(2m, Garden), openFrame };
        facts.AddRange(result.NewFacts);
        var latest = EncounterFrame.LatestFor(facts, sceneNumber: 2);
        Assert.NotNull(latest);
        Assert.Equal("guest-room", latest!.RouteDestinationId);
        Assert.Equal("guest-room", latest.CurrentLocationId);
        Assert.Equal(1, latest.RouteCompletedAtStep);

        // Every S1 policy field is copied exactly: no second policy resolution, no re-budget, and the open place
        // stays the opening place for identity/history.
        var opened = EncounterFrame.FromFact(openFrame)!;
        Assert.Equal(opened.SituationKind, latest.SituationKind);
        Assert.Equal(opened.DurationIntent, latest.DurationIntent);
        Assert.Equal(opened.PolicyId, latest.PolicyId);
        Assert.Equal(opened.ActBudget, latest.ActBudget);
        Assert.Equal(opened.FinishAllowed, latest.FinishAllowed);
        Assert.Equal(opened.BudgetReason, latest.BudgetReason);
        Assert.Equal(opened.StartRungMode, latest.StartRungMode);
        Assert.Equal(opened.LocationPolicy, latest.LocationPolicy);
        Assert.Equal(opened.RouteRequired, latest.RouteRequired);
        Assert.Equal(opened.MayRouteToPrivate, latest.MayRouteToPrivate);
        Assert.Equal(opened.PrivacyFloor, latest.PrivacyFloor);
        Assert.Equal(opened.OpenSceneLocationId, latest.OpenSceneLocationId);
        Assert.Equal(Garden, latest.OpenSceneLocationId);
        Assert.Equal(opened.SceneNumber, latest.SceneNumber);
        Assert.Equal(opened.EncounterNumber, latest.EncounterNumber);
    }

    /// <summary>A refused or interrupted route (the beat's own placement did not record the relocation) writes nothing.</summary>
    [Fact]
    public void AFailedRoute_DoesNotAdvanceTheFrame()
    {
        var openFrame = DramaFixtures.MakeFrameFact("open-frame", sceneNumber: 1, locationId: Garden);
        var step = new List<Fact>
        {
            SceneStepFact("beat", "scene-beat", ("a", Wife), ("code", Commitment)),
        };

        var result = Apply(
            step,
            prior: [OpenFact(1m, Garden), openFrame],
            sceneLocationId: Garden,
            routeRelocation: StoryletRelocations.PrivateRoom,
            routeApplied: false);

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
        var facts = new List<Fact> { OpenFact(1m, Garden), openFrame };
        facts.AddRange(result.NewFacts);
        var latest = EncounterFrame.LatestFor(facts, sceneNumber: 1);
        Assert.NotNull(latest);
        Assert.Null(latest!.RouteDestinationId);
        Assert.Null(latest.RouteCompletedAtStep);
        Assert.Equal(Garden, latest.CurrentLocationId);
    }

    /// <summary>A route beat whose pair's scene is not open (pre-scene) carries no frame to succeed and writes none.</summary>
    [Fact]
    public void ARouteBeforeTheSceneOpens_WritesNoSuccessor()
    {
        var step = new List<Fact>
        {
            SceneStepFact("beat", "scene-beat", ("a", Wife), ("code", Commitment)),
        };

        var result = Apply(
            step,
            prior: [],
            sceneLocationId: "guest-room",
            routeRelocation: StoryletRelocations.PrivateRoom,
            routeApplied: true);

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
    }

    /// <summary>
    /// THE COMMIT'S ONE MOVE: the route's rendered movement is the authoritative location change (the plan's
    /// ArrivedAgentIds applied at stage 0), and the successor frame's destination is exactly the place the beat
    /// committed in — one story for the plan, the commit and the frame.
    /// </summary>
    [Fact]
    public void TheCommittedRoute_MovesThePair_AndNamesThatPlaceOnTheSuccessorFrame()
    {
        var state = DramaFixtures.State(stepIndex: 1);
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: DramaFixtures.LivingRoom,
            currentLocationId: DramaFixtures.LivingRoom);
        state = state with
        {
            Facts =
            [
                // The pair's open scene: the route succeeds the frame this scene carries.
                SceneStepFact(
                    "open-1",
                    SceneBoundary.OpenFactType,
                    ("a", Wife),
                    ("b", Other),
                    ("scene", 1m),
                    ("loc", DramaFixtures.LivingRoom)),
                EncounterFrame.ToFact("frame-1", frame, 1m, StateCommitter.Provenance, 300, 1),
            ],
        };

        var route = DramaFixtures.MakeStorylet(
            Commitment,
            initiatorRole: null,
            world: true,
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "30",
            tags: ["content:world", "content:relocation"],
            relocation: StoryletRelocations.PrivateRoom);

        var result = StateCommitter.Commit(new CommitInput(
            state,
            DramaFixtures.Plan(
                Commitment,
                checks: [],
                sceneLocationId: "guest-room",
                arrivedAgentIds: [Wife, Other],
                routeRelocation: StoryletRelocations.PrivateRoom,
                routeApplied: true),
            route,
            [],
            Array.Empty<ArcRecognizerEntry>(),
            [route],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 20m,
                ["guest-room"] = 75m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            "guest-room",
            DramaFixtures.FactIds(),
            Verified: true),
            []);

        // The pair moved with the beat's own movement, and the successor frame names the same place.
        Assert.Equal("guest-room", result.State.Agents[Wife].LocationId);
        Assert.Equal("guest-room", result.State.Agents[Other].LocationId);
        var successor = Assert.Single(result.NewFacts, fact => fact.FactTypeId == EncounterFrame.FactType);
        var read = EncounterFrame.FromFact(successor)!;
        Assert.Equal("guest-room", read.RouteDestinationId);
        Assert.Equal("guest-room", read.CurrentLocationId);
        Assert.Equal(DramaFixtures.LivingRoom, read.OpenSceneLocationId);
        Assert.Equal(1, read.RouteCompletedAtStep);
        // The route changed the place, never the budget or the finish permission.
        Assert.Equal(frame.ActBudget, read.ActBudget);
        Assert.Equal(frame.FinishAllowed, read.FinishAllowed);
        Assert.Equal(frame.PolicyId, read.PolicyId);
    }

    private static Fact SceneStepFact(string id, string type, params (string Key, object Value)[] args)
    {
        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            sorted[pair.Key] = pair.Value;
        }

        return new Fact(id, type, sorted, "Engine", "Public", true, 300, 1, false, null, null);
    }

    /// <summary>The scene-open fact that makes the pair's scene open for the boundary's counting and for the route.</summary>
    private static Fact OpenFact(decimal scene, string location)
        => SceneStepFact(
            "open-" + scene,
            SceneBoundary.OpenFactType,
            ("a", Wife),
            ("b", Other),
            ("scene", scene),
            ("loc", location));

    private static SceneBoundaryResult Apply(
        IReadOnlyList<Fact> step,
        IReadOnlyList<Fact>? prior = null,
        string? sceneLocationId = null,
        string? routeRelocation = null,
        bool routeApplied = false)
    {
        var factId = 0;
        return SceneBoundary.Apply(new SceneBoundaryRequest(
            prior ?? [],
            step,
            new Dictionary<string, string?> { [Wife] = sceneLocationId ?? Garden, [Other] = sceneLocationId ?? Garden },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            null,
            null,
            EndsEncounter: false,
            StepIndex: 1,
            ClockMinute: 300,
            NextFactId: () => "boundary-" + (++factId),
            SceneLocationId: sceneLocationId,
            RouteRelocation: routeRelocation,
            RouteApplied: routeApplied));
    }
}
