using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// D-379 S2b (2026-12-15): ONE visible-occupancy rule for the route decisions. D-317's <see cref="ConcealmentState"/>
/// is the truth that feeds <see cref="AffairContext"/>, so a husband hidden under an in-force concealment is never an
/// occupant of the room he hides in (the pair believe they are alone â€” session <c>b1ed44a5</c>'s measured
/// <c>presence:scene</c>), while a VISIBLE husband still blocks a private destination (D-179) and a hidden husband's
/// proximity is still priced, with the reason naming the treatment.
/// </summary>
public sealed class OccupancyTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string HiddenCover = "dark";

    // â”€â”€ case 1: same room + concealed â†’ not an occupant, no `presence:scene` â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// The b1ed44a5 shape: the pair in the garden, the husband moved in and hid there. He is not an occupant, so the
    /// pair may STAY (a `private-if-needed` relocation keeps them) and a `private-room` commitment may even take the
    /// room he hides in; the hidden-husband reason names the treatment.
    /// </summary>
    [Fact]
    public void AConcealedHusband_IsNotAnOccupant_ForStayAndForRoute()
    {
        var map = LocationMap.From(PartyRooms());
        var context = AmbientWith(husbandIn: "garden", husbandHidden: true);

        var garden = map.Require("garden", "test");
        Assert.False(AffairPlacement.OccupiedByHusband(garden, context, map));

        // The pair may stay where they are (their place is private enough and no longer "occupied").
        var choice = AffairPlacement.Choose(map, "garden", context, "test");
        Assert.NotNull(choice);
        Assert.Equal("garden", choice!.LocationId);
        Assert.False(choice.Relocates);
        Assert.Contains(
            choice.Reasons,
            reason => reason.Contains("hidden in the room", StringComparison.Ordinal));

        // And the room he hides in is rankable as a private-room destination for a committed route.
        var room = AffairPlacement.ChooseRoom(map, "hallway", context, "test");
        Assert.NotNull(room);
    }

    /// <summary>
    /// The same state through the SELECTION: an exposed act in the garden with the hidden husband is placed in the
    /// garden â€” the destination resolution no longer returns nowhere, so no `presence:scene` is produced by the
    /// occupancy reading.
    /// </summary>
    [Fact]
    public void AConcealedHusband_DoesNotProducePresenceScene()
    {
        var outcome = SelectExposedActFrom(
            wifePlace: "garden",
            husbandIn: "garden",
            husbandHidden: true);

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.manual.him");
        Assert.True(act.Eligible, string.Join(",", act.Failed));
        Assert.DoesNotContain("presence:scene", act.Failed);
        Assert.Equal("garden", outcome.Result?.SceneLocationId);
    }

    // â”€â”€ case 2: same room + visible â†’ blocks the destination â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>A VISIBLE husband still blocks the room he stands in, for the stay and for the route (D-179).</summary>
    [Fact]
    public void AVisibleHusband_StillBlocksHisRoom()
    {
        var map = LocationMap.From(PartyRooms());
        var context = AmbientWith(husbandIn: "garden", husbandHidden: false);

        var garden = map.Require("garden", "test");
        Assert.True(AffairPlacement.OccupiedByHusband(garden, context, map));

        // The pair in the hallway cannot be routed to his garden: it is skipped despite outscoring every free place.
        var choice = AffairPlacement.Choose(map, "hallway", context, "test");
        Assert.NotNull(choice);
        Assert.NotEqual("garden", choice!.LocationId);

        // And a private-room commitment never takes the den he stands in.
        var room = AffairPlacement.ChooseRoom(map, "hallway", AmbientWith(husbandIn: "den", husbandHidden: false), "test");
        Assert.NotNull(room);
        Assert.NotEqual("den", room!.LocationId);
    }

    // â”€â”€ case 3: all destinations visible-husband-occupied â†’ no destination, explicit named result â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// When the pair's own place holds a VISIBLE husband and no private place outscores it, the relocation answers
    /// "nowhere" (null) — session <c>b1ed44a5</c>'s measured shape — and a committed private-room route whose only room
    /// he stands in carries that answer by name in the selection: `presence:scene`, never a shadow placement in his
    /// room and never a fallback the design forbids.
    /// </summary>
    [Fact]
    public void AllDestinationsVisibleHusbandOccupied_YieldNoDestination_AndNamePresenceScene()
    {
        var map = LocationMap.From(PartyRooms());
        var context = AmbientWith(husbandIn: "garden", husbandHidden: false);

        // The garden (the highest-scoring private place) holds him: there is nowhere the pair may be routed.
        Assert.Null(AffairPlacement.Choose(map, "garden", context, "test"));

        // One room only, and he stands in it: the commitment's room scan answers "nowhere", and the selection names it.
        var twoRooms = new[]
        {
            new LocationDefinition("living-room", "Living room", null, 20m, ["guest-room"], "The party room.", OwnerRole: "shared"),
            new LocationDefinition("guest-room", "Guest room", null, 75m, ["living-room"], "The only room.", OwnerRole: "other"),
        };
        var roomContext = AmbientWith(husbandIn: "guest-room", husbandHidden: false);
        Assert.Null(AffairPlacement.ChooseRoom(LocationMap.From(twoRooms), "living-room", roomContext, "test"));

        var outcome = SelectExposedActFrom(
            wifePlace: "living-room",
            husbandIn: "guest-room",
            husbandHidden: false,
            storyletId: "world.commit.a-private-room",
            locations: twoRooms);

        var report = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "world.commit.a-private-room");
        Assert.False(report.Eligible, string.Join(",", report.Failed));
        Assert.Contains("presence:scene", report.Failed);
    }

    // â”€â”€ case 4: concealment does not change situation-kind or watcher-POV behaviour â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// The D-317 readings stay exactly what they were: the derivation's visible cast ignores the concealed watcher (the
    /// pair are alone to themselves), and the watcher POV still names him on an act beat he hides in â€” the occupancy
    /// change reaches route placement only, never the kind, never the POV.
    /// </summary>
    [Fact]
    public void AConcealedHusband_DoesNotChangeTheSituationKind_OrTheWatcherPov()
    {
        var agents = AgentsIn("garden", husbandIn: "garden", husbandHidden: true);
        var state = StateOf(agents, husbandHidden: true);
        var concealment = ConcealmentState.InForce(state);
        var presence = AgentPresence.ForState(state, "garden", concealment: concealment);

        // The pair's alone-reading: a concealed watcher is not "an audience" and not "in the room" for the pair.
        var facts = ActSituationDerivation.Facts(
            Wife,
            Other,
            Husband,
            presence,
            concealment,
            locationPrivacy: 90m,
            coverInForce: false,
            slippedAway: false);
        Assert.True(facts.NobodyElsePresent);
        Assert.False(facts.HusbandPresent);

        // And the POV predicate is untouched: he hides, he is in the place, the act is an encounter beat, he sees her.
        var gaze = LoadStorylet("act.gaze");
        var watcher = WatcherPov.AgentId(state, "garden", gaze, new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other }, concealment);
        Assert.Equal(Husband, watcher);
    }

    // â”€â”€ case 5: pair cover and self-concealment remain distinct â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// A DYAD cover hides the PAIR, never the husband; the husband's own <c>concealed</c> hides him, never the pair.
    /// The occupancy read follows the husband's own fact only: a covered pair does not unblock his room, and his hiding
    /// does not create a pair cover.
    /// </summary>
    [Fact]
    public void PairCover_IsNotConfusedWithSelfConcealment()
    {
        var map = LocationMap.From(PartyRooms());

        // The pair under one cover in the garden, the husband visible in the garden: he still blocks it.
        var coveredPair = AmbientWith(husbandIn: "garden", husbandHidden: false);
        Assert.True(AffairPlacement.OccupiedByHusband(map.Require("garden", "test"), coveredPair, map));

        // The husband hiding under his own fact: he is the concealed one, the pair are not covered by his fact.
        var state = StateOf(AgentsIn("garden", husbandIn: "garden", husbandHidden: true), husbandHidden: true);
        var concealment = ConcealmentState.InForce(state);
        Assert.True(concealment.IsConcealed(Husband));
        Assert.False(concealment.IsConcealed(Wife));
        Assert.False(concealment.IsConcealed(Other));
        Assert.False(concealment.SharesGroupWith(Wife, Other));
        Assert.False(concealment.SharesGroupWith(Husband, Wife));

        // The ambient context carries the husband's visibility from that same read.
        var context = AffairPlacement.Ambient(
            state.Agents.Values.ToList(),
            null,
            null,
            concealment: concealment);
        Assert.False(context.HusbandVisible);
    }

    /// <summary>
    /// The ambient read without a concealment fact keeps the husband visible â€” the empty-fact derivation, exactly what
    /// a world with no concealment facts means.
    /// </summary>
    [Fact]
    public void NoConcealmentFacts_KeepTheHusbandVisible()
    {
        var state = StateOf(AgentsIn("garden", husbandIn: "kitchen", husbandHidden: false), husbandHidden: false);
        var context = AffairPlacement.Ambient(state.Agents.Values.ToList(), null, null, concealment: ConcealmentState.InForce(state));
        Assert.True(context.HusbandVisible);
    }

    /// <summary>
    /// The hidden-husband treatment is priced, not silent: a co-located hidden husband keeps the co-present risk factor
    /// and the reasons name exactly how the score treated him.
    /// </summary>
    [Fact]
    public void RouteReasons_NameTheHiddenHusbandTreatment()
    {
        var map = LocationMap.From(PartyRooms());
        var context = AmbientWith(husbandIn: "garden", husbandHidden: true);
        var score = AffairPlacement.Score(map.Require("garden", "test"), context, map);

        Assert.Contains(
            score.Reasons,
            reason => reason.Contains("husband hidden in the room (concealed)", StringComparison.Ordinal));
        // The proximity factor is the co-present one â€” a hidden husband is not silently treated as absent.
        Assert.Contains(
            score.Reasons,
            reason => reason.Contains("husband 1.25", StringComparison.Ordinal));
    }

    // â”€â”€ the fixtures â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>The party's own authored numbers: the garden (90, shared), the den (80), the guest room (75, the couple's), the hallway (10).</summary>
    private static IReadOnlyList<LocationDefinition> PartyRooms()
    {
        var hallway = new LocationDefinition("hallway", "Hallway", null, 10m, ["garden", "den", "guest-room"], "The spine.",
            UndressLimit: "none", OwnerRole: "shared");
        return
        [
            hallway,
            new LocationDefinition("garden", "Secluded Garden", null, 90m, ["hallway"], "The hot tub overlook.",
                UndressLimit: "full", OwnerRole: "shared"),
            new LocationDefinition("den", "The Den", null, 80m, ["hallway"], "His overnight room.",
                UndressLimit: "full", OwnerRole: "other"),
            new LocationDefinition("guest-room", "Guest room", null, 75m, ["hallway"], "The couple's room.",
                UndressLimit: "full", OwnerRole: "husband-wife"),
        ];
    }

    /// <summary>The ambient context the production builder assembles, with the husband hidden or visible.</summary>
    private static AffairContext AmbientWith(string husbandIn, bool husbandHidden)
    {
        var agents = AgentsIn("garden", husbandIn: husbandIn, husbandHidden: husbandHidden);
        var state = StateOf(agents, husbandHidden: husbandHidden);
        return AffairPlacement.Ambient(
            state.Agents.Values.ToList(),
            null,
            null,
            concealment: ConcealmentState.InForce(state));
    }

    /// <summary>The cast: the pair in <paramref name="wifePlace"/>, the husband where he is, hidden under his own fact.</summary>
    private static List<AgentRuntime> AgentsIn(string wifePlace, string husbandIn, bool husbandHidden)
    {
        // The wife is warm enough that the exposed act's own state gates pass, so a failure here is the placement
        // reading under test, never her arousal.
        var agents = new List<AgentRuntime>
        {
            WarmWife(wifePlace),
            DramaFixtures.Agent(Other, DramaRoles.Other, location: wifePlace),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: husbandIn),
        };
        return agents;
    }

    private static AgentRuntime WarmWife(string location)
    {
        var dims = new SortedDictionary<string, decimal>(DramaFixtures.Agent(Wife, DramaRoles.Wife).Dims, StringComparer.Ordinal);
        dims["affect.tension"] = 40m;
        return DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 60m, location: location);
    }

    private static DramaState StateOf(IReadOnlyList<AgentRuntime> agents, bool husbandHidden)
    {
        var facts = new List<Fact>();
        if (husbandHidden)
        {
            facts.Add(DramaFixtures.MakeFact(
                "conceal-1",
                ConcealmentState.AgentConcealmentFactType,
                1200,
                ("agent", Husband),
                ("cover", HiddenCover)));
        }

        return DramaFixtures.State(agents: agents, facts: facts, stepIndex: 8);
    }

    /// <summary>
    /// A selection whose pool is the named beat, assembled the way the engine does: the concealment feeding the
    /// ambient affair context.
    /// </summary>
    private static SelectionOutcome SelectExposedActFrom(
        string wifePlace,
        string husbandIn,
        bool husbandHidden,
        string storyletId = "act.manual.him",
        IReadOnlyList<LocationDefinition>? locations = null)
    {
        var agents = AgentsIn(wifePlace, husbandIn: husbandIn, husbandHidden: husbandHidden);
        var state = DramaFixtures.State(
            agents: agents,
            facts: husbandHidden
                ? [DramaFixtures.MakeFact("conceal-1", ConcealmentState.AgentConcealmentFactType, 1200, ("agent", Husband), ("cover", HiddenCover))]
                : [],
            stepIndex: 8);
        var beat = LoadStorylet(storyletId);
        var candidates = new List<StoryletEntry> { beat };
        var affairAmbient = AffairPlacement.Ambient(
            agents,
            null,
            null,
            concealment: ConcealmentState.InForce(state));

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
            8,
            42UL,
            0,
            0,
            locations ?? PartyRooms(),
            Affair: affairAmbient));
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
