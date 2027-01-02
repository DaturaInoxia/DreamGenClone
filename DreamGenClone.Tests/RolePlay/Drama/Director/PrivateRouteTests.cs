using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-379 S2 (2026-12-15): the private route is a selected beat, once per open encounter. The frame's own route fields
/// are the one trigger source, the producer is the frame's named route beat (the slip-away for a Brief encounter, the
/// private-room commitment for a Private one), and a committed route appends the successor <c>encounter-frame</c> that
/// every later reader takes. These tests pin the reservation, the once-only rule, and the reachability sequence the
/// design's §13 gate demands before any route code may be called complete.
/// </summary>
public sealed class PrivateRouteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string Slip = "brief.slip-away";
    private const string Commitment = "world.commit.a-private-room";

    // ── the reachability gate (design §13: probe first, no code claim before it passes) ─────────────────────────────

    /// <summary>
    /// THE LEGAL OPENING SEQUENCE for a public-start Private intent, proved against the real pack and the real
    /// derivation. The route is what makes a Private frame reachable: the private-room commitment is state-gated only
    /// (no intimacy-step, no open scene required), it moves the pair into a room, and the FIRST intimate act there
    /// opens the scene and derives <c>Private</c> — the frame then opens in the room the route delivered, with the
    /// room as both the open and the current place. In the public living room the same first act derives
    /// <c>Open</c>: without the route there is no Private frame from a public start.
    /// </summary>
    [Fact]
    public void ReachabilityProbe_MapsTheLegalOpeningTransitions()
    {
        // (1) The Private packet's one selected cell is the RouteRequired cell: the frame a Private encounter opens
        //     carries the route policy the design's producer model serves.
        var packet = (ActBudgetPolicyPacket)Validate("ActBudgetPolicyPacket", "budgetpacket.private");
        Assert.Equal("actbudget.private.ordinary", packet.DefaultSelector);
        var cell = (ActBudgetPolicy)Validate("ActBudgetPolicy", "actbudget.private.ordinary");
        Assert.True(cell.RouteRequired);
        Assert.True(cell.MayRouteToPrivate);
        Assert.Equal(67m, cell.PrivacyFloor);

        // (2) The route producer is state-gated only: no intimacy-step, no scene-open, no open act appears in its
        //     preconditions, so the commitment can be selected BEFORE any scene exists (the pair's scene opens later,
        //     at the first act in the room the commitment delivered).
        var commitment = (Storylet)Validate("Storylet", Commitment);
        Assert.Equal(StoryletRelocations.PrivateRoom, commitment.Relocation);
        Assert.DoesNotContain("intimacy-step", commitment.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("scene-open", commitment.Preconditions, StringComparison.Ordinal);

        // (3) The first intimate act in the room the route delivered derives PRIVATE (the real ActSituation row's
        //     floor, nobody else visibly present, no cover, no slip), while the same act in the public living room
        //     derives OPEN. The route is therefore the exact legal transition from a public start to a Private frame.
        var situations = ActSituationTable.From(RealActSituations());
        foreach (var (place, privacy) in new[] { ("garden", 90m), ("den", 80m), ("guest-room", 75m), ("living-room", 20m) })
        {
            var expected = privacy >= situations.Private.PrivacyFloor
                ? ActSituationKind.Private
                : ActSituationKind.Open;
            var derived = ActSituationDerivation.Derive(
                situations,
                new ActSituationFacts(
                    CoverInForce: false,
                    SlippedAway: false,
                    LocationPrivacy: privacy,
                    NobodyElsePresent: true,
                    HusbandPresent: false,
                    PublicCovered: false));
            Assert.Equal(expected, derived);
        }

        // (4) The frame the opening act resolves in the routed room carries the route policy and the routed place as
        //     both its open and current place — the route "opens the frame" in exactly this sense.
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 3,
            sceneNumber: 3,
            openSceneLocationId: "guest-room",
            currentLocationId: "guest-room");
        Assert.Equal(EncounterLocationPolicy.RouteRequired, frame.LocationPolicy);
        Assert.Equal("guest-room", frame.OpenSceneLocationId);
        Assert.Equal("guest-room", frame.CurrentLocationId);
        Assert.Null(frame.RouteDestinationId);
        Assert.Null(frame.RouteCompletedAtStep);

        // (5) The pack's private-policy storylets are exactly the two authored producer families: the route is the
        //     producers' beat and nothing else (S2c retired the acts' legacy declaration), so there is no parallel
        //     ambient path and no second router's content.
        Assert.Equal(
            new[] { Slip, $"{Slip}.escaping", $"{Slip}.hungry", $"{Slip}.talk", Commitment },
            PrivatePolicyStorylets().Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// A required frame whose current place is below its own floor reserves its named producer — and only it: every
    /// other candidate carries the route's named exclusion and the commitment takes the beat.
    /// </summary>
    [Fact]
    public void RequiredPrivateFrame_ReservesTheNamedProducer_Only()
    {
        var outcome = Select(
            frame: PrivateFrame(pairPlace: DramaFixtures.LivingRoom),
            storylets: [LoadStorylet(Commitment), OrdinaryWorldBeat()]);

        var reserved = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Commitment);
        Assert.True(reserved.Eligible, string.Join(",", reserved.Failed));
        Assert.DoesNotContain(StoryletSelector.PrivateRouteFailure, reserved.Failed);
        Assert.Equal(Commitment, outcome.Result?.Storylet.Id);

        var other = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.ordinary");
        Assert.False(other.Eligible);
        Assert.Contains(StoryletSelector.PrivateRouteFailure, other.Failed);
    }

    /// <summary>
    /// The reservation never promotes an ineligible route: a producer the state cannot select (its own preconditions
    /// fail) is not substituted and not promoted — the encounter's continuation then fails loudly by name (D-372's
    /// invariant), with the route's own failure in the report, never a fallback to another beat.
    /// </summary>
    [Fact]
    public void AnIneligibleProducer_IsNotPromoted_AndTheStuckEncounterFailsByName()
    {
        // The real commitment needs arousal >= 45, tension >= 35, attraction >= 55 and riskTolerance >= 45; the cold
        // fixture pair fails them, so the route is not a candidate and the stuck open encounter fails with the report.
        var error = Assert.Throws<DramaConfigurationException>(() => Select(
            frame: PrivateFrame(pairPlace: DramaFixtures.LivingRoom),
            storylets: [LoadStorylet(Commitment), OrdinaryWorldBeat()],
            warmPair: false));

        Assert.Contains("DRAMA-SEL-002", error.Message, StringComparison.Ordinal);
        Assert.Contains("'world.commit.a-private-room'", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(StoryletSelector.PrivateRouteFailure, error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The stuck branch: a Brief encounter mid-budget with no eligible real ladder act reserves the slip — the frame's
    /// own named producer — and the pass runs only while the route has not completed. A frame whose route already ran
    /// excludes the producers from the draw instead of reserving a second one.
    /// </summary>
    [Fact]
    public void StuckBriefEncounter_ReservesTheSlip_Once()
    {
        var outcome = Select(
            frame: BriefFrame(),
            storylets: [LoadStorylet(Slip), LoadStorylet("act.bare-skin"), OrdinaryWorldBeat()],
            ladderActEligible: false);

        var reserved = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Slip);
        Assert.True(reserved.Eligible, string.Join(",", reserved.Failed));
        Assert.Equal(Slip, outcome.Result?.Storylet.Id);

        // The same state with the route already completed: the producers are excluded by name, never selected again,
        // and the stuck encounter fails loudly (D-372) instead of running a second route or substituting one.
        var error = Assert.Throws<DramaConfigurationException>(() => Select(
            frame: BriefFrame(completedAtStep: 9),
            storylets: [LoadStorylet(Slip), LoadStorylet("act.bare-skin"), OrdinaryWorldBeat()],
            ladderActEligible: false));
        Assert.Contains("DRAMA-SEL-002", error.Message, StringComparison.Ordinal);
        Assert.Contains("'brief.slip-away' failed [route:completed]", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A Brief encounter whose current place already hosts its acts is not forced anywhere: an eligible ladder act
    /// owns the beat (D-363's rule), and nothing is excluded by the route.
    /// </summary>
    [Fact]
    public void OptionalBriefRoute_DoesNotForceTheSlip_WhenHereIsPrivateEnough()
    {
        // D-385: the old act.bare-skin probe in the unlocked living-room is now refused by the walk-in hard ceiling.
        // A legal low-band act (the D-187 gaze) is the right proof that a place that hosts its acts is not forced to
        // route.
        var outcome = Select(
            frame: BriefFrame(),
            storylets: [LoadStorylet(Slip), LoadStorylet("act.kiss")],
            ladderActEligible: false);

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.DoesNotContain(StoryletSelector.PrivateRouteFailure, act.Failed);
        Assert.Equal("act.kiss", outcome.Result?.Storylet.Id);
    }

    /// <summary>
    /// The route never beats the finish: a pending finish's reservation runs before the route pass, so the beat is the
    /// finish and the slip carries the finish's own exclusion — the route is not hidden by the reservation, it yields
    /// to it.
    /// </summary>
    [Fact]
    public void TheRoute_DoesNotBeatTheFinishReservation()
    {
        var outcome = Select(
            frame: BriefFrame(),
            storylets: [LoadStorylet(Slip), LoadStorylet("finish.him")],
            ladderActEligible: false,
            finishPending: true);

        Assert.NotEqual(Slip, outcome.Result?.Storylet.Id);
        Assert.StartsWith("finish.", outcome.Result?.Storylet.Id ?? "", StringComparison.Ordinal);
        var reservedSlip = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Slip);
        Assert.False(reservedSlip.Eligible);
        Assert.DoesNotContain(StoryletSelector.PrivateRouteFailure, reservedSlip.Failed);
    }

    /// <summary>
    /// D-284 stays the cannot-finish route-out and does not treat a healthy private encounter as unfinishable: with a
    /// real ladder act still available the ladder owns the beat (D-363), the exit pass reserves nothing, and neither
    /// D-284's nor the S2 route's exclusion lands on the route producer.
    /// </summary>
    [Fact]
    public void D284_DoesNotTreatAHealthyPrivateEncounter_AsUnfinishable()
    {
        var outcome = Select(
            frame: PrivateFrame(pairPlace: DramaFixtures.Garden),
            storylets: [LoadStorylet("act.bare-skin"), LoadStorylet(Commitment)],
            warmPair: true,
            ladderActEligible: true,
            finishPending: true);

        // A real act is available, so the act owns the beat — the encounter is not routed out of a place it can play in.
        Assert.Equal("act.bare-skin", outcome.Result?.Storylet.Id);
        var commitment = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Commitment);
        Assert.DoesNotContain(StoryletSelector.SceneExitFailure, commitment.Failed);
        Assert.DoesNotContain(StoryletSelector.PrivateRouteFailure, commitment.Failed);
    }

    /// <summary>
    /// THE NO-SECOND-ROUTER RULE: the route is produced only by the beat's own relocation through the existing
    /// placement path. The private policies are the only route sources, an act never moves the pair (W6b), and the
    /// pack's route producers are exactly the two authored beats.
    /// </summary>
    [Fact]
    public void NoSecondRouter_OnlyPrivatePolicies_AreRoutes()
    {
        Assert.False(StoryletRelocations.IsPrivatePolicy(StoryletRelocations.BelievedPlace));
        Assert.False(StoryletRelocations.IsPrivatePolicy(null));
        Assert.True(StoryletRelocations.IsPrivatePolicy(StoryletRelocations.Private));
        Assert.True(StoryletRelocations.IsPrivatePolicy(StoryletRelocations.PrivateIfNeeded));
        Assert.True(StoryletRelocations.IsPrivatePolicy(StoryletRelocations.PrivateRoom));

        // An act never moves the pair (W6b): its declared policy is never a route, whichever policy it declares.
        var act = DramaFixtures.MakeStorylet(
            "act.manual.him",
            tags: ["ladder", "content:om", "agenda:pursue"],
            relocation: StoryletRelocations.PrivateIfNeeded);
        Assert.True(StoryletRelocations.IsActThatNeverMoves(act.Payload));

        // The pack's route producers are exactly the two authored producer families; S2c retired the acts' legacy
        // declaration, so no act carries a private policy either.
        Assert.Equal(
            new[] { Slip, $"{Slip}.escaping", $"{Slip}.hungry", $"{Slip}.talk", Commitment },
            PrivatePolicyStorylets().Order(StringComparer.Ordinal).ToArray());
    }

    // ── the fixtures ────────────────────────────────────────────────────────────────────────────────────────────────

    private static EncounterFrame PrivateFrame(string pairPlace, int? completedAtStep = null)
        => Frame(ActSituationKind.Private, pairPlace, completedAtStep);

    private static EncounterFrame BriefFrame(int? completedAtStep = null)
        => Frame(ActSituationKind.Brief, DramaFixtures.LivingRoom, completedAtStep);

    private static EncounterFrame Frame(ActSituationKind kind, string pairPlace, int? completedAtStep)
    {
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            kind,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: pairPlace,
            currentLocationId: pairPlace);
        return completedAtStep is { } step ? frame.Routed(pairPlace, step) : frame;
    }

    private static SelectionOutcome Select(
        EncounterFrame frame,
        IReadOnlyList<StoryletEntry> storylets,
        bool warmPair = true,
        bool ladderActEligible = false,
        bool finishPending = false)
    {
        var encounterId = EncounterId.ForOpening(5, frame.SceneNumber);
        var axes = frame.SituationKind == ActSituationKind.Private
            ? new EncounterAxes(EncounterSetting.Private, EncounterExposure.None, EncounterHusbandRole.Absent,
                EncounterTime.Some, EncounterOrigin.Planned, EncounterOtherManBand.One)
            : new EncounterAxes(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.Absent,
                EncounterTime.Brief, EncounterOrigin.Planned, EncounterOtherManBand.One);
        frame = frame with
        {
            EncounterId = encounterId,
            MaterialChangeSeq = 0,
            Axes = axes,
            Disposition = EncounterDisposition.Active,
        };
        // The pair are in the frame's live place. A fixture that put them in another room made the frame's privacy floor
        // and the new exposure gate disagree (D-379 correction: the frame floor is authoritative, so act.bare-skin was
        // excluded from a "healthy private encounter" that was actually a living-room encounter under a Garden frame).
        var pairPlace = frame.CurrentLocationId;
        var agents = new List<AgentRuntime>
        {
            warmPair ? WarmWife(pairPlace) : DramaFixtures.Agent(Wife, DramaRoles.Wife, location: pairPlace),
            warmPair ? WarmOther(pairPlace) : DramaFixtures.Agent(Other, DramaRoles.Other, location: pairPlace),
            // He is out of the pair's room, so the finish's unobservable gate and the route's room scan see him away.
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.Kitchen),
        };
        var candidates = new List<StoryletEntry>(storylets);
        if (ladderActEligible && !storylets.Any(entry => entry.Id == "act.bare-skin"))
        {
            candidates.Add(LoadStorylet("act.bare-skin"));
        }

        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            Encounter = new EncounterIdentity(frame.EncounterNumber, true, frame.SceneNumber),
            ActKind = frame.SituationKind.ToString().ToLowerInvariant(),
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            ActsLanded = finishPending ? frame.ActBudget : 0,
            OpenActCode = "2a",
            FinishPending = finishPending && frame.FinishAllowed,
            Frame = frame,
        };

        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 60m)],
            facts:
            [
                DramaFixtures.MakeFact(
                    "open-private-route-test",
                    "scene-open",
                    5,
                    ("encounter", encounterId.Value),
                    ("scene", (decimal)frame.SceneNumber),
                    ("participants", Wife + ";" + Other)),
                ..(warmPair
                    ? [
                        DramaFixtures.MakeFact("private-courted", "courted", 10, ("a", Other), ("b", Wife)),
                        DramaFixtures.MakeFact("private-desire", "desire-spoken", 10, ("a", Wife), ("b", Other)),
                    ]
                    : Array.Empty<Fact>()),
            ],
            stepIndex: 10);
        return StoryletSelector.TrySelect(new SelectionRequest(
            candidates,
            agents,
            IntentionCalculator.Compute(agents, candidates, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            10,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene,
            Affair: AffairPlacement.Ambient(agents, null, null, placement: DramaFixtures.PlacementPolicy()),
            Setup: DramaFixtures.ExposureSetup() with { MaxOtherMen = 2 },
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy()));
    }

    /// <summary>
    /// A warm pair the real commitment's preconditions admit (arousal 60, tension 40, attraction 60, risk 60) and the
    /// real slip's readings are total on (<c>need.novelty</c> is its intention's term).
    /// </summary>
    private static AgentRuntime WarmWife(string location)
        => WithDims(
            DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 60m, location: location),
            ("affect.tension", 40m),
            ("need.novelty", 50m),
            ("disposition.riskTolerance", 60m),
            ("disposition.exhibitionism", 80m),
            ("sex.libido", 80m),
            ("affect.thrill", 70m),
            ("disposition.receptivity", 70m),
            ("disposition.boundaryFirmness", 30m));

    private static AgentRuntime WarmOther(string location)
        => DramaFixtures.Agent(Other, DramaRoles.Other, location: location);

    /// <summary>An ordinary world beat the route must not silently displace when it does not owe the beat.</summary>
    private static StoryletEntry OrdinaryWorldBeat()
        => DramaFixtures.MakeStorylet(
            "world.ordinary",
            initiatorRole: null,
            world: true,
            roles: [DramaFixtures.Role("wife")],
            interest: "40");

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] additions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in additions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static object Validate(string kind, string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", kind, entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    /// <summary>The shipped ActSituation rows, read from the pack (the derivation's floors are pack data).</summary>
    private static IReadOnlyDictionary<string, ActSituation> RealActSituations()
    {
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ActSituation");
        var entries = new Dictionary<string, ActSituation>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            entries[entry.EntryId] = (ActSituation)PayloadSchemaValidator.Validate(
                entry.Kind,
                entry.EntryId,
                entry.PayloadJson);
        }

        return entries;
    }

    /// <summary>Every pack storylet that declares a private relocation policy, for the no-parallel-path scan.</summary>
    private static IReadOnlyList<string> PrivatePolicyStorylets()
    {
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var ids = new List<string>();
        foreach (var file in Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is not Storylet storylet)
            {
                continue;
            }

            if (StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
            {
                ids.Add(entry.EntryId);
            }
        }

        return ids;
    }
}
