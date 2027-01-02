using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-284 (2026-12-09, session `9e544698`): THE PAIR'S ROUTE OUT OF A SCENE THAT CANNOT END. The night sat in a facade
/// scene whose cover admitted only the clothed rungs: every manual/oral/penetrative act was `facade:no-cover`, the open
/// bare-skin act was not finishable (`finish:no-permitted-move`), and the slip-away / private-room route was excluded
/// (`thread:escalation`, `scene-continuity`). The ladder cycled 1g/2a for seven beats. This class pins the fix:
/// <list type="bullet">
/// <item>the route entries are tagged `content:relocation` and are the ESCALATION's continuation (not a competing
/// Conceal thread);</item>
/// <item>when the scene's budget is spent with no finish and no finishable act eligible, the route owns the beat
/// (the scene-exit reservation) and every act carries `scene:route-out`;</item>
/// <item>when a finish or a finishable act IS eligible the reservation does nothing (it is a route, not a forced
/// scene);</item>
/// <item>the manager's phase policy lets the route serve (otherwise the director would block it as
/// `phase:not-the-encounter`).</item>
/// </list>
/// </summary>
public sealed class EncounterRouteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void TheRouteEntries_CarryTheTag_AndAreTheEscalationsContinuation()
    {
        foreach (var id in new[]
                 {
                     "brief.slip-away",
                     "brief.slip-away.hungry",
                     "brief.slip-away.escaping",
                     "world.commit.a-private-room",
                 })
        {
            var payload = Load(id);
            Assert.Contains(StoryletSelector.RelocationTag, payload.Tags);
            Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(payload));
        }

        // The private-room commitment was a kindless world beat; the escape is still a world beat, but it now continues
        // the escalation thread instead of being excluded by it.
        Assert.Equal(SceneThread.Escalation, SceneThread.KindOf(Load("world.commit.a-private-room")));
    }

    [Fact]
    public void AFacadeWhoseCoverAdmitsNoFinishableAct_TakesTheRoute()
    {
        // The fixture living-room carries no cover zone, so the facade cover pass refuses the contact act itself (the
        // real Party room admits 1g/2a; both are non-finishable there). Either way the scene cannot reach a finish.
        var act = Beat("act.bare-skin", "2a", interest: 30m);
        var route = Route();
        var world = WorldBeat();

        var outcome = Select([act, route, world], scene: SpentFinishedScene(), moves: ManualMoves());

        Assert.NotNull(outcome.Result);
        Assert.Equal("brief.slip-away", outcome.Result!.Storylet.Id);
        Assert.False(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Eligible);
        Assert.False(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.somewhere").Eligible);
    }

    [Fact]
    public void AClothedAct_AtTheSpentScene_DoesNotOwnTheBeatAgainstTheD284Route()
    {
        // Session 64fcc280 evidence: the budget was spent, the only eligible act was the clothed 1g, the finish was not
        // eligible, and every route producer was marked `encounter:the-open-act-owns-the-beat`. The ladder then looped
        // act.gaze/act.grind.through-cloth. The open-act pass must preserve the D-284 route out in that state. This
        // uses a brief scene so the fixture's no-cover living room does not hide the open-act pass behind facade:no-cover.
        var act = Beat("act.grind.through-cloth", "1g", interest: 30m);
        var route = Route();

        var outcome = Select([act, route], scene: SpentFinishedScene() with { ActKind = "brief" }, moves: ManualMoves());

        Assert.NotNull(outcome.Result);
        Assert.Equal("brief.slip-away", outcome.Result!.Storylet.Id);
        Assert.Contains(
            StoryletSelector.SceneExitFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.grind.through-cloth").Failed);
    }

    [Fact]
    public void AFacadeCoverBlockedEscalation_ReservesTheSlipRoute()
    {
        // D-535 (session 9f3b8f38): the sofa hides the lap, not the oral; when the pair are eligible for an oral act the
        // cover cannot host, the facade frame's own route producer (brief.slip-away) takes the beat instead of a lower
        // lap act (D-242: when the cover cannot support the next escalation, the pair slip).
        var grind = Beat("act.grind.through-cloth", "1g", interest: 40m);
        grind = grind with { Payload = grind.Payload with { PublicContact = PublicContact.Covered } };
        var oral = Beat("act.oral.her", "5a", interest: 80m);
        oral = oral with { Payload = oral.Payload with { PublicContact = PublicContact.Covered } };
        var route = Route();
        var encounterId = EncounterId.ForOpening(16, 1);
        var frame = new EncounterFrame(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Facade,
            DurationIntent: DurationIntentKind.Urgent,
            PolicyId: "policy.public.covered.brief",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.RouteIfNeeded,
            RouteRequired: false,
            MayRouteToPrivate: true,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "living-room",
            CurrentLocationId: "living-room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            EncounterId: encounterId,
            MaterialChangeSeq: 0,
            Axes: new EncounterAxes(
                EncounterSetting.Public,
                EncounterExposure.Covered,
                EncounterHusbandRole.Outsider,
                EncounterTime.Brief,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "living-room|Public/Covered/Outsider/Brief/Spontaneous/One|ken|becky;dean||bar",
            FinishPolicy: EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation: true,
            Disposition: EncounterDisposition.Active);
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            ActKind = "facade",
            Frame = frame,
            EncounterId = encounterId,
            ActBudget = 2,
            ActsLanded = 1,
            ActFinishAllowed = true,
            OpenActCode = "1g",
            BeatsInScene = 2,
        };

        var outcome = Select(
            [grind, oral, route],
            scene,
            ManualMoves(),
            facts: [OpenFact(encounterId)],
            agents: AcceptingCast(),
            locations: CoveredLivingRoomLocations());

        Assert.Equal("brief.slip-away", outcome.Result?.Storylet.Id);
        var oralRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.oral.her");
        Assert.Contains("facade:no-cover", oralRow.Failed);
    }

    [Fact]
    public void ASceneWithNoFinishableAct_ReservesTheRoute_AndNamesTheExclusion()
    {
        // The RESERVATION itself, isolated from the room's cover (a brief-kind scene: the cover pass does not run, so the
        // non-finishable act is eligible and the exit reservation is what excludes it).
        var act = Beat("act.bare-skin", "2a", interest: 30m);
        var route = Route();
        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            initiatorRole: "wife",
            interest: "8",
            tags: ["agenda:socialize"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife")]);

        var acceptingTarget = DramaFixtures.Agent(Other, "other");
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
        var agents = new[]
        {
            DramaFixtures.Agent(Wife, "wife"),
            acceptingTarget,
            DramaFixtures.Agent("ken", "husband"),
        };
        var outcome = Select(
            [act, route, ordinary],
            scene: SpentFinishedScene() with { ActKind = "brief" },
            moves: ManualMoves(),
            agents: agents,
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 100m)]);

        Assert.NotNull(outcome.Result);
        Assert.Equal("brief.slip-away", outcome.Result!.Storylet.Id);
        Assert.Contains(
            StoryletSelector.SceneExitFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.bare-skin").Failed);
        Assert.Contains(
            StoryletSelector.SceneExitFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize").Failed);
    }

    [Fact]
    public void AWatchedScene_StillLetsThePairLeave()
    {
        // The husband watching is a concurrent lane (D-241): the route is the escalation continuing elsewhere, not a
        // competing thread, so the watch must not exclude it on the beat the scene cannot finish.
        var act = Beat("act.bare-skin", "2a", interest: 30m);
        var route = Route();
        var watch = new SceneThreadState(
            new LiveSceneThread(SceneThread.Watch, 1, "ken", Wife, null, StartedAtStep: 14, BeatsInThread: 2),
            EndReason: null);

        var outcome = Select([act, route], scene: SpentFinishedScene(), moves: ManualMoves(), threads: watch);

        Assert.NotNull(outcome.Result);
        Assert.Equal("brief.slip-away", outcome.Result!.Storylet.Id);
        Assert.DoesNotContain(
            SceneThread.MismatchFailurePrefix + SceneThread.Watch,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.slip-away").Failed);
    }

    [Fact]
    public void AFinishableAct_KeepsTheBeat_AndTheRouteIsNotForced()
    {
        var nonFinishable = Beat("act.bare-skin", "2a", interest: 30m);
        var finishable = Beat("act.manual.mutual", "3c", interest: 30m);
        var route = Route();

        var outcome = Select([nonFinishable, finishable, route], scene: SpentFinishedScene(), moves: ManualMoves());

        Assert.NotNull(outcome.Result);
        // No scene-exit exclusions: the scene can still reach a finish through the manual act.
        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.SceneExitFailure));
        // The finishable act is in the pool (the escalation reservation may hold it for this beat, which is not a
        // route-out); the scene has a way to finish.
        Assert.DoesNotContain(
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.mutual").Failed,
            failure => failure == StoryletSelector.SceneExitFailure);
    }

    [Fact]
    public void AnEligibleHisFinish_KeepsTheBeat_AndTheRouteIsNotForced()
    {
        var act = Beat("act.bare-skin", "2a", interest: 30m);
        var route = Route();
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            interest: "60",
            tags: ["finish", "finish-him", "agenda:intimacy"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var outcome = Select([act, route, finish], scene: SpentFinishedScene(), moves: ManualMoves());

        Assert.DoesNotContain(
            outcome.Report.Candidates,
            candidate => candidate.Failed.Contains(StoryletSelector.SceneExitFailure));
        Assert.True(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.him").Eligible);
    }

    [Fact]
    public void TheRoute_ServesThePhase_SoTheManagerDoesNotBlockIt()
    {
        var route = Route();
        var act = Beat("act.grind.through-cloth", "1g", interest: 30m);
        var ordinary = DramaFixtures.MakeStorylet("wife.socialize", interest: "8", tags: ["agenda:socialize"]);
        var state = new EncounterState(EncounterPhase.Act, ActAvailable: true, Intent: Intent());

        Assert.True(EncounterPhasePolicy.Serves(Candidate(route), state));
        Assert.False(EncounterPhasePolicy.Serves(Candidate(ordinary), state));
        Assert.True(EncounterPhasePolicy.Serves(Candidate(act), state));

        // In the pre-scene the route serves as well: the pair may go somewhere private before the act.
        Assert.True(EncounterPhasePolicy.Serves(Candidate(route), new EncounterState(EncounterPhase.None, ActAvailable: true, Intent: Intent())));
    }

    [Fact]
    public void RouteOrBlockPolicy_ExcludesContactAndFinishWhileLeavingTheRouteAvailable()
    {
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "living-room",
            currentLocationId: "living-room") with
        {
            Disposition = EncounterDisposition.RouteOrBlock,
            ActBudget = 0,
            FinishAllowed = false,
            LocationPolicy = EncounterLocationPolicy.CurrentOnly,
            RouteRequired = false,
            MayRouteToPrivate = false,
        };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            ActKind = "brief",
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            Frame = frame,
        };
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            interest: "60",
            tags: ["finish", "finish-him", "agenda:intimacy"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var outcome = Select([Beat("act.grind.through-cloth", "1g", 30m), finish, Route()],
            scene, ManualMoves());

        Assert.False(outcome.Report.Candidates.Single(candidate =>
            candidate.StoryletId == "act.grind.through-cloth").Eligible);
        Assert.Contains(StoryletSelector.EncounterPolicyRouteOrBlockFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.grind.through-cloth").Failed);
        Assert.False(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.him").Eligible);
        Assert.Contains(StoryletSelector.EncounterPolicyFinishNotAllowedFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.him").Failed);
        Assert.True(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.slip-away").Eligible);
    }

    [Fact]
    public void ActivePolicyWithFinishDisabled_DoesNotSuppressLegalContact()
    {
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Brief,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: "living-room",
            currentLocationId: "living-room") with
        {
            Disposition = EncounterDisposition.Active,
            ActBudget = 2,
            FinishAllowed = false,
        };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            ActKind = "brief",
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            Frame = frame,
        };
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            interest: "60",
            tags: ["finish", "finish-him", "agenda:intimacy"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

        var outcome = Select([Beat("act.grind.through-cloth", "1g", 30m), finish],
            scene, ManualMoves());

        Assert.True(outcome.Report.Candidates.Single(candidate =>
            candidate.StoryletId == "act.grind.through-cloth").Eligible);
        Assert.False(outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.him").Eligible);
        Assert.Contains(StoryletSelector.EncounterPolicyFinishNotAllowedFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.him").Failed);
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static EncounterIntent Intent()
        => new("encounter", "other", "finish", "conceal", 1m, []);

    private static AgentCandidate Candidate(StoryletEntry entry)
        => new(entry, [], 10m, 1m, 10m);

    private static StoryletEntry Beat(string id, string code, decimal interest)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            interest: interest.ToString(System.Globalization.CultureInfo.InvariantCulture),
            tags: ["ladder", "content:om", "agenda:pursue"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '" + code + "'}, channel: 'Public')"]);

    private static StoryletEntry Route()
        => DramaFixtures.MakeStorylet(
            "brief.slip-away",
            initiatorRole: "wife",
            interest: "12",
            tags: ["agenda:conceal", StoryletSelector.RelocationTag],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('slipped-away', {a: wife, b: other, how: 'unnoticed'}, channel: 'Public')"],
            relocation: "private-if-needed");

    private static StoryletEntry WorldBeat()
        => DramaFixtures.MakeStorylet(
            "world.somewhere",
            initiatorRole: null,
            world: true,
            interest: "8",
            tags: ["content:world"],
            preconditions: "true",
            location: DramaFixtures.LivingRoom);

    /// <summary>The journal's step-16 shape: an open facade scene, two acts landed against a budget of two, no finish.</summary>
    private static SceneSelectionContext SpentFinishedScene()
        => new(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Phase = EncounterPhase.Act,
            ActKind = "facade",
            ActBudget = 2,
            ActsLanded = 2,
            ActFinishAllowed = true,
            FinishPending = true,
            BeatsInScene = 3,
        };

    private static IReadOnlyList<FinishMove> ManualMoves()
        => [new FinishMove("finish-locations", "On Her", ["manual"], "nothing", 1, false, "Leads", null, null)];

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        SceneSelectionContext scene,
        IReadOnlyList<FinishMove> moves,
        SceneThreadState? threads = null,
        IReadOnlyList<Fact>? facts = null,
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<DyadRuntime>? dyads = null,
        IReadOnlyList<LocationDefinition>? locations = null)
    {
        var cast = agents ?? DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: cast, dyads: dyads, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);

        var request = new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            StepIndex: 17,
            SessionSeed: 42UL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: locations ?? DramaFixtures.Locations(),
            Scene: scene,
            Affair: AffairPlacement.Ambient(cast, null, null, placement: DramaFixtures.PlacementPolicy()),
            Threads: threads,
            FinishMoves: moves,
            Setup: DramaFixtures.Setup() with { MaxOtherMen = 2 },
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy());

        return StoryletSelector.TrySelect(request);
    }

    private static IReadOnlyList<AgentRuntime> AcceptingCast()
    {
        var other = DramaFixtures.Agent("dean", "other");
        other = other with
        {
            Dims = new SortedDictionary<string, decimal>(other.Dims, StringComparer.Ordinal)
            {
                ["sex.libido"] = 100m,
                ["affect.arousal"] = 100m,
                ["disposition.conscience"] = 0m,
                ["disposition.boundaryFirmness"] = 0m,
                ["affect.guilt"] = 0m,
            },
        };
        return
        [
            DramaFixtures.Agent("becky", "wife"),
            other,
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        ];
    }

    private static Fact OpenFact(EncounterId id)
        => DramaFixtures.MakeFact(
            "open-1", SceneBoundary.OpenFactType, 100,
            ("a", "becky"), ("b", "dean"), ("participants", "becky;dean"),
            ("scene", 1m), (EncounterFrame.Args.Encounter, id.Value)) with { StepIndex = 5 };

    /// <summary>D-535: the fixture living room with a lap-level bar cover, the husband and guest vantages both partial.</summary>
    private static IReadOnlyList<LocationDefinition> CoveredLivingRoomLocations()
    {
        var zone = new CoverZone(
            "bar", "The bar", "bar", "waist", "opaque", "fixed",
            ["standing-grope", "lap", "lower-body"], "behind the bar", MaxCoveredParticipants: 2);
        var vantages = new List<Vantage>
        {
            new("husband-chair", "The chair", "chair", "seated", ["husband"], "the bar", "by the fire"),
            new("guests-table", "The table", "table", "standing", ["guests"], "the room", "by the door"),
        };
        var sightlines = new List<Sightline>
        {
            new("chair-bar", "husband-chair", "bar", [], "partial", "the bar hides her hands"),
            new("guests-bar", "guests-table", "bar", [], "partial", "the guests see the bar"),
        };
        var living = new LocationDefinition(
            "living-room",
            "Living room",
            null,
            40m,
            [DramaFixtures.Kitchen, DramaFixtures.Garden],
            "A long low room with the good sofa at one end.",
            UndressLimit: "none",
            Facilities: [],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "some",
            OwnerRole: "shared",
            Surfaces: ["floor", "seat", "wall"],
            EncounterRisk: 20m,
            RiskNote: "Fixture public room.",
            CoverZones: [zone],
            Vantages: vantages,
            Sightlines: sightlines);
        return DramaFixtures.Locations()
            .Select(location => location.Id == DramaFixtures.LivingRoom ? living : location)
            .ToList();
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
