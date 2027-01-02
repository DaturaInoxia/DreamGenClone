using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-379 S2c (2026-12-15): the content half of "route once". The exposed acts no longer carry the legacy
/// `private-if-needed` declaration (an act never moves the pair — the route is the producers' beat), the undress gate
/// reads the PLACE (privacy/cover/being alone) instead of a bare `slipped-away` fact, and a continuation act in a
/// public room without a window is ineligible — the route is what makes it legal.
/// </summary>
public sealed class PrivateRouteContentTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void PrivateRoomCommit_IsScenarioGenericAndPreservesConcealment()
    {
        var storylet = LoadStorylet("world.commit.a-private-room");
        var contract = string.Join(" ", storylet.Payload.Contract.MustInclude);
        var mustNot = string.Join(" ", storylet.Payload.Contract.MustNot);

        Assert.Contains("leave the shared scene together", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("leave the shared scene together", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("wife", storylet.Payload.Initiator.Role);
        Assert.Contains("private-room-committed", string.Join(" ", storylet.Payload.Effects), StringComparison.Ordinal);
        Assert.Contains("desire-spoken", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("the party", contract, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("hand-held or visible public departure", mustNot, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("world.clock.minute", storylet.Payload.Preconditions, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>No act row carries a private relocation policy; the two producer families are the pack's only routes.</summary>
    [Fact]
    public void Content_AllActRows_NoLongerCarryPrivateIfNeeded_ExceptExplicitRouteProducers()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var offenders = new List<string>();
        var producers = new List<string>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is not Storylet storylet)
            {
                continue;
            }

            if (!StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
            {
                continue;
            }

            if (entry.EntryId.StartsWith("act.", StringComparison.Ordinal))
            {
                offenders.Add(entry.EntryId);
            }
            else
            {
                producers.Add(entry.EntryId);
            }
        }

        Assert.Empty(offenders);
        Assert.Equal(
            new[] { "brief.slip-away", "brief.slip-away.escaping", "brief.slip-away.hungry", "brief.slip-away.talk", "world.commit.a-private-room" },
            producers.Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// The undress gate reads the place, not the slip fact: in a public room a bare `slipped-away` fact does not open
    /// the act ("an open garden is never enough because of a slipped-away fact"), while the place's own privacy (or a
    /// cover, or being alone together) does.
    /// </summary>
    [Theory]
    [InlineData(20, true, false, false, false)]   // the public room, only the slip fact: NOT enough
    [InlineData(20, false, false, false, false)]  // the public room, nothing: NOT eligible
    [InlineData(90, false, false, false, true)]   // the routed private destination: eligible
    [InlineData(20, false, true, false, true)]    // the pair under a cover: eligible
    [InlineData(20, false, false, true, true)]    // the pair alone in the quiet house: eligible
    public void Undress_IsGatedOnThePlace_NotOnABareSlippedAwayFact(
        decimal privacy,
        bool slippedAway,
        bool covered,
        bool alone,
        bool expected)
    {
        Assert.Equal(expected, UndressEligible(privacy, slippedAway, covered, alone));
    }

    /// <summary>
    /// A continuation act does not resolve a private route on its own: the exposed act's placement in a public room
    /// without a window is INELIGIBLE by its own precondition — the pair's route (a producer beat) is the only thing
    /// that makes it legal — and the act declares no relocation to re-run.
    /// </summary>
    [Fact]
    public void ContinuationAct_NoLongerResolvesPrivateRouteOnItsOwn()
    {
        var act = LoadStorylet("act.manual.him");
        Assert.Null(act.Payload.Relocation);

        var outcome = SelectInPublicPlace(window: false);
        var report = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.False(report.Eligible, string.Join(",", report.Failed));
        Assert.Contains("preconditions", report.Failed);

        // D-379 S3: a bare slip-away fact is not a window either; the pair's own cover (or a private place, or being
        // visibly alone) is the window that makes the act eligible again.
        var afterSlip = SelectInPublicPlace(window: false, slippedAway: true);
        var slippedReport = afterSlip.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.False(slippedReport.Eligible, string.Join(",", slippedReport.Failed));

        var afterWindow = SelectInPublicPlace(window: true);
        var revived = afterWindow.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.True(revived.Eligible, string.Join(",", revived.Failed));
    }

    /// <summary>
    /// A subsequent act reads the ROUTED location, not its own relocation: with the frame's route completed and the
    /// pair at the destination, the act's beat is the routed place and nobody arrives — no per-act private resolution,
    /// no second walk.
    /// </summary>
    [Fact]
    public void SubsequentAct_ReadsTheRoutedLocation_NotItsOwnPrivateIfNeeded()
    {
        var routedPlace = DramaFixtures.Garden;
        var frame = EncounterFrameResolver.Resolve(
            DramaFixtures.BudgetPolicyTable(),
            ActSituationKind.Private,
            encounterNumber: 1,
            sceneNumber: 1,
            openSceneLocationId: DramaFixtures.LivingRoom,
            currentLocationId: routedPlace)
            .Routed(routedPlace, routeCompletedAtStep: 9)
            with
            {
                EncounterId = EncounterId.ForOpening(1, 1),
                Axes = new EncounterAxes(
                    EncounterSetting.Private,
                    EncounterExposure.None,
                    EncounterHusbandRole.Absent,
                    EncounterTime.Some,
                    EncounterOrigin.Planned,
                    EncounterOtherManBand.One),
                FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
                AllowPartialDepartureContinuation = true,
                Disposition = EncounterDisposition.Active,
            };
        var acceptingWife = WarmWife(routedPlace);
                acceptingWife.Dims["disposition.conscience"] = 0m;
                acceptingWife.Dims["disposition.boundaryFirmness"] = 0m;
                acceptingWife.Dims["affect.guilt"] = 0m;
                var acceptingOther = DramaFixtures.Agent(Other, DramaRoles.Other, location: routedPlace);
                acceptingOther.Dims["sex.libido"] = 100m;
                acceptingOther.Dims["affect.arousal"] = 100m;
                acceptingOther.Dims["disposition.conscience"] = 0m;
                acceptingOther.Dims["disposition.boundaryFirmness"] = 0m;
                acceptingOther.Dims["affect.guilt"] = 0m;
                var agents = new List<AgentRuntime>
        {
                    acceptingWife,
                    acceptingOther,
            DramaFixtures.Agent("ken", DramaRoles.Husband, location: DramaFixtures.Kitchen),
        };
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                // D-554: the pre-first-encounter pacing precondition on the ladder acts is satisfied here; the test
                // exercises the routed location.
                DramaFixtures.MakeFact("pacing-courted", "courted", 50, ("a", Other), ("b", Wife)),
                DramaFixtures.MakeFact("pacing-desire", "desire-spoken", 50, ("a", Wife), ("b", Other)),
                DramaFixtures.MakeFact(
                    "scene-open-routed",
                    "scene-open",
                    50,
                    ("a", Wife),
                    ("b", Other),
                    ("encounter", frame.EncounterId!.Value),
                    ("scene", (decimal)frame.SceneNumber),
                    ("participants", Wife + ";" + Other)),
            ],
            stepIndex: 10);
        var candidates = new List<StoryletEntry> { LoadStorylet("act.manual.him") };
        var scene = new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
        {
            ActKind = "private",
            ActBudget = frame.ActBudget,
            ActFinishAllowed = frame.FinishAllowed,
            ActsLanded = 0,
            OpenActCode = "3c",
            Frame = frame,
        };

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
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
            Setup: DramaFixtures.ExposureSetup() with { MaxOtherMen = 2 },
                        ExposureRisk: DramaFixtures.ExposureRisk(),
                        AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.True(act.Eligible, string.Join(",", act.Failed));
        Assert.Equal(routedPlace, outcome.Result?.SceneLocationId);
        Assert.Empty(outcome.Result?.ArrivedAgentIds ?? []);
    }

    // ── the fixtures ────────────────────────────────────────────────────────────────────────────────────────────────

    private static bool UndressEligible(decimal privacy, bool slippedAway, bool covered, bool alone)
    {
        var facts = new List<Fact>
        {
            // D-554: the pre-first-encounter pacing precondition on the ladder acts is satisfied here; the test
            // exercises the place gate, not the pacing.
            DramaFixtures.MakeFact("pacing-courted", "courted", 50, ("a", Other), ("b", Wife)),
            DramaFixtures.MakeFact("pacing-desire", "desire-spoken", 50, ("a", Wife), ("b", Other)),
        };
        if (slippedAway)
        {
            facts.Add(DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")));
        }

        if (covered)
        {
            facts.Add(DramaFixtures.MakeFact("cover", "cover", 55, ("a", Wife), ("b", Other), ("kind", "blanket")));
        }

        var agents = new List<AgentRuntime>
        {
            WarmWife(alone ? "garden" : "living-room"),
            DramaFixtures.Agent(Other, DramaRoles.Other, location: alone ? "garden" : "living-room"),
            // The husband stands in the pair's room unless the case is the pair-alone one — the alone clause is the
            // quiet-house reading, and a co-located husband is what defeats it.
            alone
                ? DramaFixtures.Agent("ken", DramaRoles.Husband, location: "kitchen")
                : DramaFixtures.Agent("ken", DramaRoles.Husband, location: alone ? "garden" : "living-room"),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts, clockMinute: 60, stepIndex: 5);
        var view = DramaFixtures.View(
            state,
            locationPrivacy: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = privacy,
                [DramaFixtures.Garden] = privacy,
                [DramaFixtures.Kitchen] = privacy,
            });
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        return CelEvaluator.Evaluate(
            CelParser.Parse(UndressPayload().Preconditions),
            view,
            bindings) is true;
    }

    private static Storylet UndressPayload()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", "act.undress.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SelectionOutcome SelectInPublicPlace(bool window, bool slippedAway = false)
    {
        var facts = new List<Fact>
        {
            // D-554: the pre-first-encounter pacing precondition on the ladder acts is satisfied here; the test
            // exercises the exposure window / private route.
            DramaFixtures.MakeFact("pacing-courted", "courted", 50, ("a", Other), ("b", Wife)),
            DramaFixtures.MakeFact("pacing-desire", "desire-spoken", 50, ("a", Wife), ("b", Other)),
        };
        if (slippedAway)
        {
            facts.Add(DramaFixtures.MakeFact("slip", "slipped-away", 55, ("a", Wife), ("b", Other), ("how", "unnoticed")));
        }

        if (window)
        {
            facts.Add(DramaFixtures.MakeFact("cover", "cover", 55, ("a", Wife), ("b", Other), ("kind", "table")));
            // The window proof keeps the husband concealed (D-317 visible occupancy); a visible husband is the separate
            // D-385 hard ceiling and is exercised by ExposureStateTests.
            facts.Add(DramaFixtures.MakeFact("hidden", "concealed", 55, ("agent", "ken"), ("cover", "dark")));
        }

        var agents = new List<AgentRuntime>
        {
            WarmWife(DramaFixtures.LivingRoom),
            WarmAcceptingOther(DramaFixtures.LivingRoom),
            // A visible husband in the room: the public living room is not "visibly alone" for the pair.
            DramaFixtures.Agent("ken", DramaRoles.Husband, location: DramaFixtures.LivingRoom),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts, clockMinute: 180, stepIndex: 5);
        var candidates = new List<StoryletEntry> { LoadStorylet("act.manual.him") };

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
            5,
            42UL,
            0,
            0,
            PublicLocations(),
            Setup: DramaFixtures.ExposureSetup(),
                        ExposureRisk: DramaFixtures.ExposureRisk(),
                        AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }

    /// <summary>
    /// The public test room with a closed/lockable door: the window arm is the gate under test here, while the D-385
    /// unlocked-walk-in hard ceiling is proved separately in ExposureStateTests.
    /// </summary>
    private static IReadOnlyList<LocationDefinition> PublicLocations()
        => DramaFixtures.Locations()
            .Select(location => location.Id == DramaFixtures.LivingRoom
                ? location with { WalkIn = false, Facilities = ["lock"] }
                : location)
            .ToList();

    private static AgentRuntime WarmWife(string location)
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 60m, location: location);
        wife.Dims["disposition.exhibitionism"] = 80m;
        wife.Dims["sex.libido"] = 80m;
        wife.Dims["affect.thrill"] = 70m;
        wife.Dims["disposition.receptivity"] = 70m;
        wife.Dims["disposition.boundaryFirmness"] = 30m;
        return wife;
    }

    private static AgentRuntime WarmAcceptingOther(string location)
    {
        var other = DramaFixtures.Agent(Other, DramaRoles.Other, arousal: 80m, location: location);
        other.Dims["disposition.assertiveness"] = 50m;
        other.Dims["drive.pursuit"] = 80m;
        other.Dims["sex.libido"] = 80m;
        return other;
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
}
