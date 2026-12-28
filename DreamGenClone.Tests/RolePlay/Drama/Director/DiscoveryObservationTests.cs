using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-592 (2026-12-27): observable discovery grounding.
/// <list type="bullet">
/// <item>A directed public wife–other-man exchange with response qualifies without physical contact, when an authored
/// sightline or sound path proves the husband could observe it.</item>
/// <item>Private, backstory, genesis, presence-only (<c>seen</c>), trace-only (<c>evidence-found</c>), and bare
/// co-location without spatial proof never write <c>observed-interaction</c>.</item>
/// <item>Noticing (<c>discovery.someone-notices*</c>) requires <c>observed-interaction</c> + husband awareness.</item>
/// <item>Evidence/certainty (<c>discovery.evidence-appears*</c>) requires <c>observed-interaction</c> so traces
/// corroborate only.</item>
/// <item>Near-catch (<c>discovery.near-catch</c>) requires an actually OPEN act (<see cref="ActContinuity.Open"/>) and
/// an authored adjacent sound path (<see cref="DiscoveryObservation.HasAudibleActPath"/>), staying unseen.</item>
/// </list>
/// </summary>
public sealed class DiscoveryObservationTests
{
    private const string Wife = "agent-wife";
    private const string Husband = "agent-husband";
    private const string Other = "agent-other";

    [Fact]
    public void PublicExchange_WithAuthoredSightline_WritesObservedInteraction_WithNoPhysicalContact()
    {
        var storylet = LoadStorylet("om.public-banter");
        var room = RoomWithSightline("living-room", sound: "quiet", sightlineState: "partial");
        var locations = LocationMap.From([room]);
        var state = BuildState(husbandLoc: "living-room", wifeLoc: "living-room", otherLoc: "living-room");
        var working = WorkingLocations("living-room", "living-room", "living-room");
        var courted = DramaFixtures.MakeFact(
            "f5:1",
            "courted",
            args: [("a", Other), ("b", Wife), ("what", "public-exchange")]) with { Channel = FactChannels.Public };

        var written = DiscoveryObservation.Apply(
            state,
            [courted],
            PlanFor("om.public-banter", "living-room", stepIndex: 5),
            storylet.Payload,
            locations,
            working,
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());

        var obs = Assert.Single(written);
        Assert.Equal(DiscoveryObservation.FactTypeId, obs.FactTypeId);
        Assert.Equal(Husband, obs.Args["a"]);
        Assert.Equal(Wife, obs.Args["b"]);
        Assert.Equal(Other, obs.Args["c"]);
        Assert.Equal(DiscoveryObservation.Saw, obs.Args["how"]);
        Assert.Equal("f5:1", obs.Args["source"]);
        Assert.Equal("courted", obs.Args["kind"]);
        Assert.Equal(FactChannels.Backstory, obs.Channel);
    }

    [Fact]
    public void PublicExchange_WithBlockedSightlineAndQuietRoom_DoesNotWriteObservedInteraction()
    {
        var storylet = LoadStorylet("om.public-banter");
        var room = RoomWithSightline("living-room", sound: "quiet", sightlineState: "blocked");
        var locations = LocationMap.From([room]);
        var state = BuildState("living-room", "living-room", "living-room");
        var courted = DramaFixtures.MakeFact(
            "f5:1",
            "courted",
            args: [("a", Other), ("b", Wife), ("what", "public-exchange")]) with { Channel = FactChannels.Public };

        var written = DiscoveryObservation.Apply(
            state,
            [courted],
            PlanFor("om.public-banter", "living-room", stepIndex: 5),
            storylet.Payload,
            locations,
            WorkingLocations("living-room", "living-room", "living-room"),
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());

        Assert.Empty(written);
    }

    [Fact]
    public void PublicExchange_WithUnrelatedSightlineOnly_DoesNotFakeSaw_AndUsesSoundWhenAudible()
    {
        var storylet = LoadStorylet("om.public-banter");
        var courted = DramaFixtures.MakeFact(
            "f5:1",
            "courted",
            args: [("a", Other), ("b", Wife), ("what", "public-exchange")]) with { Channel = FactChannels.Public };
        var state = BuildState("living-room", "living-room", "living-room");
        var working = WorkingLocations("living-room", "living-room", "living-room");

        // Room has a clear sightline from husband to a cover zone, but NO wife/other vantage and NO active cover zone.
        var quietRoom = RoomWithUnrelatedSightline("living-room", sound: "quiet");
        var quietWritten = DiscoveryObservation.Apply(
            state,
            [courted],
            PlanFor("om.public-banter", "living-room", stepIndex: 5),
            storylet.Payload,
            LocationMap.From([quietRoom]),
            working,
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());
        Assert.Empty(quietWritten);

        // Same room with sound=muffled resolves honestly via `heard`, never `saw`.
        var muffledRoom = RoomWithUnrelatedSightline("living-room", sound: "muffled");
        var muffledWritten = DiscoveryObservation.Apply(
            state,
            [courted],
            PlanFor("om.public-banter", "living-room", stepIndex: 5),
            storylet.Payload,
            LocationMap.From([muffledRoom]),
            working,
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());
        var obs = Assert.Single(muffledWritten);
        Assert.Equal(DiscoveryObservation.Heard, obs.Args["how"]);
    }

    [Fact]
    public void OmFlirt_WhichForbidsHusbandHearing_NeverWritesObservedInteraction()
    {
        var storylet = LoadStorylet("om.flirt");
        var room = RoomWithSightline("living-room", sound: "carries", sightlineState: "clear");
        var locations = LocationMap.From([room]);
        var state = BuildState("living-room", "living-room", "living-room");
        var courted = DramaFixtures.MakeFact(
            "f5:1",
            "courted",
            args: [("a", Other), ("b", Wife)]) with { Channel = FactChannels.Public };

        var written = DiscoveryObservation.Apply(
            state,
            [courted],
            PlanFor("om.flirt", "living-room", stepIndex: 5),
            storylet.Payload,
            locations,
            WorkingLocations("living-room", "living-room", "living-room"),
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());

        Assert.Empty(written);
    }

    [Fact]
    public void PrivateBackstoryGenesisPresenceAndTraceFacts_NeverWriteObservedInteraction()
    {
        var storylet = LoadStorylet("om.public-banter");
        var room = RoomWithSightline("living-room", sound: "carries", sightlineState: "clear");
        var locations = LocationMap.From([room]);
        var state = BuildState("living-room", "living-room", "living-room");
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "courted", args: [("a", Other), ("b", Wife)]) with { Channel = FactChannels.Private },
            DramaFixtures.MakeFact("f2", "intimacy-step", args: [("a", Wife), ("b", Other)]) with { Channel = FactChannels.Backstory },
            DramaFixtures.MakeFact("f3", "intimacy-step", args: [("a", Wife), ("b", Other)]) with { Provenance = "Genesis", Channel = FactChannels.Public },
            DramaFixtures.MakeFact("f4", "seen", args: [("a", Husband), ("b", Wife), ("loc", "living-room")]) with { Channel = FactChannels.Public },
            DramaFixtures.MakeFact("f5", "evidence-found", args: [("a", Husband), ("b", Wife)]) with { Channel = FactChannels.Public },
        };

        var written = DiscoveryObservation.Apply(
            state,
            facts,
            PlanFor("om.public-banter", "living-room", stepIndex: 5),
            storylet.Payload,
            locations,
            WorkingLocations("living-room", "living-room", "living-room"),
            ConcealmentState.InForce([], 5),
            DramaFixtures.FactIds());

        Assert.Empty(written);
    }

    [Fact]
    public void DiscoveryNoticing_RequiresObservedInteraction_AndHusbandAwareness()
    {
        foreach (var id in new[]
                 {
                     "discovery.someone-notices",
                     "discovery.someone-notices.suspicious",
                     "discovery.someone-notices.wounded",
                 })
        {
            var storylet = LoadStorylet(id);

            // No observed interaction, high awareness -> ineligible.
            Assert.False(EvaluatePreconditions(storylet.Payload.Preconditions, awareness: 60m, facts: []));

            // Observed interaction, low awareness -> ineligible (husband awareness governs noticing subtle signs).
            var obs = ObservedFact();
            Assert.False(EvaluatePreconditions(storylet.Payload.Preconditions, awareness: 30m, facts: [obs]));

            // Observed interaction + awareness >= 45 -> eligible.
            Assert.True(EvaluatePreconditions(storylet.Payload.Preconditions, awareness: 60m, facts: [obs]));
        }
    }

    [Fact]
    public void DiscoveryEvidence_CorroboratesObservedInteractionOnly_NeverTriggersAlone()
    {
        var noticed = DramaFixtures.MakeFact("f3:1", "noticed", args: [("a", Husband), ("b", Wife)]);
        var obs = ObservedFact();

        foreach (var id in new[]
                 {
                     "discovery.evidence-appears",
                     "discovery.evidence-appears.certain",
                     "discovery.evidence-appears.unbelieving",
                 })
        {
            var storylet = LoadStorylet(id);

            // Noticed without observed-interaction -> ineligible.
            Assert.False(EvaluatePreconditions(storylet.Payload.Preconditions, awareness: 60m, facts: [noticed]));

            // Observed-interaction + noticed + awareness -> eligible.
            Assert.True(EvaluatePreconditions(storylet.Payload.Preconditions, awareness: 60m, facts: [obs, noticed]));
        }
    }

    [Fact]
    public void NearCatch_RequiresActuallyOpenAct_AndAuthoredAudibleSoundPath()
    {
        var nearCatch = LoadStorylet("discovery.near-catch");
        var openActFact = DramaFixtures.MakeFact(
            "f6:1",
            "act-in-progress",
            args: [("a", Wife), ("b", Other), ("code", "4a"), ("what", "manual"), ("started", 6m), ("scene", 1m)]);
        var closedActFact = DramaFixtures.MakeFact(
            "f7:1",
            "act-closed",
            args: [("a", Wife), ("b", Other), ("code", "4a"), ("how", "finished")]);

        // 1. Open act + adjacent room with sound=muffled at rung 4 (Audibility -> Carries) -> eligible.
        var audibleOutcome = SelectNearCatch(
            nearCatch,
            husbandLoc: "hallway",
            pairLoc: "guest-room",
            pairSound: "muffled",
            adjacent: true,
            facts: [openActFact]);
        Assert.True(audibleOutcome.Report.Candidates.Single().Eligible);

        // 2. Closed historical act-in-progress -> excluded by near-catch:no-open-act.
        var closedOutcome = SelectNearCatch(
            nearCatch,
            husbandLoc: "hallway",
            pairLoc: "guest-room",
            pairSound: "carries",
            adjacent: true,
            facts: [openActFact, closedActFact]);
        var closedRow = closedOutcome.Report.Candidates.Single();
        Assert.False(closedRow.Eligible);
        Assert.Contains("near-catch:no-open-act", closedRow.Failed);

        // 3. Open act + adjacent room with sound=quiet at rung 4 (Audibility -> Muffled, not Carries) -> excluded.
        var quietOutcome = SelectNearCatch(
            nearCatch,
            husbandLoc: "hallway",
            pairLoc: "guest-room",
            pairSound: "quiet",
            adjacent: true,
            facts: [openActFact]);
        var quietRow = quietOutcome.Report.Candidates.Single();
        Assert.False(quietRow.Eligible);
        Assert.Contains("near-catch:no-sound-path", quietRow.Failed);

        // 4. Open act + non-adjacent room even with sound=carries -> excluded.
        var farOutcome = SelectNearCatch(
            nearCatch,
            husbandLoc: "living-room",
            pairLoc: "guest-room",
            pairSound: "carries",
            adjacent: false,
            facts: [openActFact]);
        var farRow = farOutcome.Report.Candidates.Single();
        Assert.False(farRow.Eligible);
        Assert.Contains("near-catch:no-sound-path", farRow.Failed);
    }

    private static SelectionOutcome SelectNearCatch(
        StoryletEntry nearCatch,
        string husbandLoc,
        string pairLoc,
        string pairSound,
        bool adjacent,
        IReadOnlyList<Fact> facts)
    {
        var hallway = new LocationDefinition(
            "hallway",
            "Hallway",
            null,
            10m,
            adjacent ? [pairLoc] : [],
            "The hall.",
            Surfaces: ["wall"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared");
        var living = new LocationDefinition(
            "living-room",
            "Living Room",
            null,
            20m,
            ["hallway"],
            "The living room.",
            Surfaces: ["couch"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared");
        var guest = new LocationDefinition(
            pairLoc,
            "Guest Room",
            null,
            80m,
            adjacent ? ["hallway"] : [],
            "The guest room.",
            Surfaces: ["bed"],
            UndressLimit: "full",
            Facilities: ["lock"],
            Sound: pairSound,
            WalkIn: true,
            Opportunity: "long",
            OwnerRole: "other",
            EncounterRisk: 40m);

        var locations = new[] { hallway, living, guest };
        var agents = new[]
        {
            SeedAgent(DramaFixtures.Agent(Wife, "wife", location: pairLoc), 60m),
            SeedAgent(DramaFixtures.Agent(Other, "other", location: pairLoc), 60m),
            SeedAgent(DramaFixtures.Agent(Husband, "husband", location: husbandLoc), 60m),
        };
        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: 8);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [nearCatch], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [nearCatch],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            8,
            42UL,
            0,
            0,
            locations,
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)));
    }

    private static bool EvaluatePreconditions(string preconditions, decimal awareness, IReadOnlyList<Fact> facts)
    {
        var husband = SeedAgent(DramaFixtures.Agent(Husband, "husband", location: "living-room"), awareness);
        var wife = SeedAgent(DramaFixtures.Agent(Wife, "wife", location: "living-room"), 60m);
        var other = SeedAgent(DramaFixtures.Agent(Other, "other", location: "living-room"), 60m);
        var state = DramaFixtures.State(agents: [husband, wife, other], facts: facts, stepIndex: 5);
        var view = DramaFixtures.View(state);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["husband"] = Husband,
            ["wife"] = Wife,
            ["other"] = Other,
        };
        return Convert.ToBoolean(CelEvaluator.Evaluate(CelParser.Parse(preconditions), view, bindings));
    }

    private static Fact ObservedFact() => DramaFixtures.MakeFact(
        "f4:1",
        DiscoveryObservation.FactTypeId,
        args:
        [
            ("a", Husband),
            ("b", Wife),
            ("c", Other),
            ("how", DiscoveryObservation.Saw),
            ("source", "f3:1"),
            ("kind", "courted"),
        ]) with { Channel = FactChannels.Backstory };

    private static LocationDefinition RoomWithSightline(string id, string sound, string sightlineState) =>
        new(
            id,
            "Living Room",
            null,
            20m,
            [],
            "Shared party room.",
            Surfaces: ["table"],
            UndressLimit: "none",
            Facilities: [],
            Sound: sound,
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            CoverZones:
            [
                new CoverZone("table", "the dining table", "table", "waist", "opaque", "fixed", ["lap"], "by the window"),
            ],
            Vantages:
            [
                new Vantage("hearth", "the hearth couch", "seat", "seated", ["husband"], "the room", "west wall"),
                new Vantage("table-side", "beside the dining table", "standing", "standing", ["wife", "other"], "the room", "by the window"),
            ],
            Sightlines:
            [
                new Sightline("hearth->table-side", "hearth", "table-side", sightlineState == "clear" ? [] : ["table"], sightlineState, "faces above the table"),
            ]);

    private static LocationDefinition RoomWithUnrelatedSightline(string id, string sound) =>
        new(
            id,
            "Living Room",
            null,
            20m,
            [],
            "Shared party room.",
            Surfaces: ["table"],
            UndressLimit: "none",
            Facilities: [],
            Sound: sound,
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            CoverZones:
            [
                new CoverZone("table", "the dining table", "table", "waist", "opaque", "fixed", ["lap"], "by the window"),
            ],
            Vantages:
            [
                new Vantage("hearth", "the hearth couch", "seat", "seated", ["husband"], "the room", "west wall"),
            ],
            Sightlines:
            [
                new Sightline("hearth->table", "hearth", "table", [], "clear", "the table"),
            ]);

    private static DramaState BuildState(string husbandLoc, string wifeLoc, string otherLoc) =>
        DramaFixtures.State(
            agents:
            [
                SeedAgent(DramaFixtures.Agent(Husband, "husband", location: husbandLoc), 60m),
                SeedAgent(DramaFixtures.Agent(Wife, "wife", location: wifeLoc), 60m),
                SeedAgent(DramaFixtures.Agent(Other, "other", location: otherLoc), 60m),
            ],
            stepIndex: 5);

    private static SortedDictionary<string, string?> WorkingLocations(string husbandLoc, string wifeLoc, string otherLoc) =>
        new(StringComparer.Ordinal)
        {
            [Husband] = husbandLoc,
            [Wife] = wifeLoc,
            [Other] = otherLoc,
        };

    private static StepPlan PlanFor(string storyletId, string locationId, int stepIndex) =>
        DramaFixtures.Plan(storyletId, stepIndex: stepIndex) with
        {
            SceneLocationId = locationId,
            RoleBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["husband"] = Husband,
                ["wife"] = Wife,
                ["other"] = Other,
            },
        };

    private static AgentRuntime SeedAgent(AgentRuntime agent, decimal awareness)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.perceptiveness"] = awareness,
            ["disposition.attentiveness"] = awareness,
            ["affect.thrill"] = 50m,
            ["affect.tension"] = 50m,
            ["affect.jealousy"] = 40m,
        };
        return agent with { Dims = dims };
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, Assert.IsType<Storylet>(payload));
    }
}
