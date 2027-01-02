using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Rendering;

/// <summary>
/// T-S2-34: the view builder. Every test starts from the shared Party-shaped fixtures and asserts one perception rule of
/// ARCHITECTURE-V2 sections 12.1-12.2.
/// </summary>
public sealed class ViewBuilderTests
{
    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = "becky",
        ["other"] = "dean",
        ["husband"] = "ken",
    };

    [Fact]
    public void Displayed_PrivateFact_IsPerceivedByTheWifeAndOtherMan_NotTheHusband()
    {
        // The display act's fact names exactly the wife and the other man on the Private channel. Private perceivers are
        // the agents its args name, so the husband present in the same room has no line for it: he is blind to the act
        // while the other man's view carries it.
        var state = PartyState(stepIndex: 2, clockMinute: 300);
        var displayed = FactAt(
            "f-display",
            "displayed",
            FactChannels.Private,
            clockMinute: 295,
            stepIndex: 2,
            ("a", "becky"),
            ("b", "dean"),
            ("what", "flash.tits"),
            ("deniability", "unmistakable"),
            ("aim", "direct"));

        var views = Build(state, [Position("becky"), Position("dean"), Position("ken")], [displayed]);

        var becky = views.Single(view => view.AgentId == "becky");
        var dean = views.Single(view => view.AgentId == "dean");
        var ken = views.Single(view => view.AgentId == "ken");

        Assert.Contains(becky.PerceivedHistory, segment => IsFact(segment, "f-display"));
        Assert.Contains(dean.PerceivedHistory, segment => IsFact(segment, "f-display"));
        Assert.DoesNotContain(ken.PerceivedHistory, segment => IsFact(segment, "f-display"));
    }

    [Fact]
    public void Covert_IsAbsentFromANonNoticingObserversView()
    {
        var state = PartyState(stepIndex: 2, clockMinute: 300);
        var covert = FactAt("f-covert", "kiss", FactChannels.Covert, clockMinute: 280, stepIndex: 2, ("a", "becky"), ("b", "dean"));

        var views = Build(
            state,
            [Position("becky"), Position("dean"), Position("ken"), Position("host")],
            [covert],
            noticing: [new ResolvedNoticing("touch", "ken", 0.5m, 0.9m, false)],
            covertActions: [new CovertAction("touch", "other", "a hand on a knee", [new Noticing("husband", "0.5")])]);

        var ken = views.Single(view => view.AgentId == "ken");
        var host = views.Single(view => view.AgentId == "host");

        Assert.DoesNotContain(ken.PerceivedHistory, segment => IsFact(segment, "f-covert"));
        Assert.DoesNotContain(host.PerceivedHistory, segment => IsFact(segment, "f-covert"));
    }

    [Fact]
    public void Covert_IsVisibleToItsActorAndToTheObserverThatNoticed()
    {
        var state = PartyState(stepIndex: 2, clockMinute: 300);
        var covert = FactAt("f-covert", "kiss", FactChannels.Covert, clockMinute: 280, stepIndex: 2, ("a", "becky"), ("b", "dean"));

        var views = Build(
            state,
            [Position("becky"), Position("dean"), Position("ken"), Position("host")],
            [covert],
            noticing: [new ResolvedNoticing("touch", "ken", 0.5m, 0.1m, true)],
            covertActions: [new CovertAction("touch", "other", "a hand on a knee", [new Noticing("husband", "0.5")])]);

        var dean = views.Single(view => view.AgentId == "dean");
        var ken = views.Single(view => view.AgentId == "ken");
        var becky = views.Single(view => view.AgentId == "becky");

        Assert.Contains(dean.PerceivedHistory, segment => IsFact(segment, "f-covert"));
        Assert.Contains(ken.PerceivedHistory, segment => IsFact(segment, "f-covert"));

        // The fact names becky in its args, but a current-step covert fact is visible only to an actor or a noticing
        // observer, so a present non-participant stays excluded.
        Assert.DoesNotContain(becky.PerceivedHistory, segment => IsFact(segment, "f-covert"));
    }

    [Fact]
    public void Public_IsVisibleOnlyAtTheSceneLocation()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
            ],
            stepIndex: 2,
            clockMinute: 300);
        var publicFact = FactAt("f-public", "greeting", FactChannels.Public, clockMinute: 290, stepIndex: 2);

        var views = Build(state, [Position("becky"), Position("dean")], [publicFact]);

        var becky = views.Single(view => view.AgentId == "becky");
        var dean = views.Single(view => view.AgentId == "dean");

        Assert.Contains(becky.PerceivedHistory, segment => IsFact(segment, "f-public"));
        Assert.DoesNotContain(dean.PerceivedHistory, segment => IsFact(segment, "f-public"));
    }

    [Fact]
    public void HistoryWindow_IsBoundedByTheStepCount()
    {
        var facts = new List<Fact>();
        for (var step = 1; step <= 10; step++)
        {
            facts.Add(FactAt($"f{step}", "beat", FactChannels.Public, clockMinute: step * 60, stepIndex: step));
        }

        var state = DramaFixtures.State(facts: facts, stepIndex: 10, clockMinute: 600);

        var view = Assert.Single(Build(state, [Position("becky")], [], window: new HistoryWindow(3, 100, new MemoryWindow(1, 4, 2, 400))));

        var perceived = view.PerceivedHistory.OfType<ViewFactSegment>().Select(segment => segment.Fact.FactId).ToList();
        Assert.Equal(new[] { "f8", "f9", "f10" }, perceived);
        Assert.Equal(2, view.PerceivedHistory.OfType<ViewClockMarker>().Count());
    }

    [Fact]
    public void HistoryWindow_IsBoundedByTheStoryHours()
    {
        var state = DramaFixtures.State(
            facts:
            [
                FactAt("f300", "beat", FactChannels.Public, clockMinute: 300, stepIndex: 8),
                FactAt("f480", "beat", FactChannels.Public, clockMinute: 480, stepIndex: 9),
                FactAt("f590", "beat", FactChannels.Public, clockMinute: 590, stepIndex: 10),
            ],
            stepIndex: 10,
            clockMinute: 600);

        var view = Assert.Single(Build(state, [Position("becky")], [], window: new HistoryWindow(100, 2, new MemoryWindow(1, 4, 2, 400))));

        var perceived = view.PerceivedHistory.OfType<ViewFactSegment>().Select(segment => segment.Fact.FactId).ToList();
        Assert.Equal(new[] { "f480", "f590" }, perceived);
    }

    [Fact]
    public void HistoryWindow_UsesTheSmallerOfTheStepAndHourBounds()
    {
        var state = DramaFixtures.State(
            facts:
            [
                FactAt("f-outside-steps", "beat", FactChannels.Public, clockMinute: 590, stepIndex: 8),
                FactAt("f-inside", "beat", FactChannels.Public, clockMinute: 500, stepIndex: 9),
                FactAt("f-outside-hours", "beat", FactChannels.Public, clockMinute: 300, stepIndex: 9),
            ],
            stepIndex: 10,
            clockMinute: 600);

        var view = Assert.Single(Build(state, [Position("becky")], [], window: new HistoryWindow(2, 2, new MemoryWindow(1, 4, 2, 400))));

        var perceived = view.PerceivedHistory.OfType<ViewFactSegment>().Select(segment => segment.Fact.FactId).ToList();
        Assert.Equal(new[] { "f-inside" }, perceived);
    }

    [Fact]
    public void PrivateAndBackstory_AreIsolatedToTheAgentsTheyName()
    {
        var state = DramaFixtures.State(
            facts:
            [
                FactAt("f-becky-private", "thought", FactChannels.Private, clockMinute: 120, stepIndex: 1, ("owner", "becky")),
                FactAt("f-dean-private", "thought", FactChannels.Private, clockMinute: 120, stepIndex: 1, ("owner", "dean")),
                FactAt("f-backstory", "met-before", FactChannels.Backstory, clockMinute: 0, stepIndex: 0, ("a", "dean"), ("b", "ken")),
            ],
            stepIndex: 2,
            clockMinute: 300);

        var views = Build(state, [Position("becky"), Position("dean"), Position("ken")], []);
        var becky = views.Single(view => view.AgentId == "becky");
        var dean = views.Single(view => view.AgentId == "dean");
        var ken = views.Single(view => view.AgentId == "ken");

        Assert.Contains(becky.PerceivedHistory, segment => IsFact(segment, "f-becky-private"));
        Assert.DoesNotContain(becky.PerceivedHistory, segment => IsFact(segment, "f-dean-private"));
        Assert.DoesNotContain(becky.PerceivedHistory, segment => IsFact(segment, "f-backstory"));

        Assert.Contains(dean.PerceivedHistory, segment => IsFact(segment, "f-dean-private"));
        Assert.DoesNotContain(dean.PerceivedHistory, segment => IsFact(segment, "f-becky-private"));
        Assert.Contains(dean.PerceivedHistory, segment => IsFact(segment, "f-backstory"));

        Assert.Contains(ken.PerceivedHistory, segment => IsFact(segment, "f-backstory"));
        Assert.DoesNotContain(ken.PerceivedHistory, segment => IsFact(segment, "f-becky-private"));
        Assert.DoesNotContain(ken.PerceivedHistory, segment => IsFact(segment, "f-dean-private"));
    }

    [Fact]
    public void View_CarriesOnlyTheHoldersStateSliceBeliefsAndIntentions()
    {
        var becky = DramaFixtures.Agent("becky", "wife", attention: 70m);
        var state = DramaFixtures.State(
            agents: [becky, DramaFixtures.Agent("dean", "other")],
            stepIndex: 2,
            clockMinute: 300) with
        {
            Beliefs = new SortedDictionary<string, Belief>(StringComparer.Ordinal)
            {
                ["becky|affair"] = new Belief("becky", "affair", true, 0.8m, 2, "dean", string.Empty, "f-backstory"),
                ["dean|affair"] = new Belief("dean", "affair", false, 0.4m, 1, "becky", string.Empty, null),
            },
        };
        var intentions = DramaFixtures.Intentions(new AgentIntention("becky", "storylet.crossing", "agenda:crossing", 12m));

        var request = new ViewRequest(
            state,
            [Position("becky"), Position("dean")],
            [],
            [],
            Bindings,
            [],
            intentions,
            DramaFixtures.LivingRoom,
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal), [],
            DramaFixtures.Setup());

        var views = ViewBuilder.Build(request);
        var beckyView = views.Single(view => view.AgentId == "becky");
        var deanView = views.Single(view => view.AgentId == "dean");

        Assert.Equal(70m, beckyView.Self.Dims["need.attention"]);
        Assert.Equal("becky", beckyView.Self.AgentId);
        var belief = Assert.Single(beckyView.Beliefs);
        Assert.Equal("affair", belief.PropositionKey);
        Assert.Equal("dean", belief.AboutAgentId);
        Assert.Equal(12m, Assert.Single(beckyView.Self.Intentions).Strength);
        var deanBelief = Assert.Single(deanView.Beliefs);
        Assert.Equal("becky", deanBelief.AboutAgentId);
        Assert.Empty(deanView.Self.Intentions);
    }

    [Fact]
    public void Build_ThrowsWhenAPositionAgentIsNotInTheState()
    {
        var state = PartyState(stepIndex: 2, clockMinute: 300);

        var exception = Assert.Throws<DramaConfigurationException>(
            () => Build(state, [Position("nobody")], []));

        Assert.Equal("DRAMA-CEL-003", exception.Code);
        Assert.Contains("nobody", exception.Message);
    }

    [Fact]
    public void Build_ThrowsWhenACovertActorRoleIsNotBound()
    {
        var state = PartyState(stepIndex: 2, clockMinute: 300);

        var exception = Assert.Throws<DramaConfigurationException>(
            () => Build(
                state,
                [Position("becky")],
                [],
                covertActions: [new CovertAction("touch", "intruder", "a hand on a knee", [])]));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("intruder", exception.Message);
    }

    [Fact]
    public void WitnessResponse_IsPerceivedOnlyByTheHusbandHolder_NotByNameArguments()
    {
        // D-621 Slice 1: b/c name the wife and the other man, but a Private/Backstory witness record belongs to the
        // husband (a). The wife must never receive his hidden perception.
        var state = PartyState(stepIndex: 2, clockMinute: 300);
        var witness = FactAt(
            "f-witness",
            "witness-response",
            FactChannels.Private,
            clockMinute: 300,
            stepIndex: 2,
            ("a", "ken"),
            ("b", "becky"),
            ("c", "dean"),
            ("what", "om.public-banter"),
            ("perception", "sees"),
            ("knowledge", "knows"),
            ("response", "thrills"),
            ("missReason", ""),
            ("sourceKind", "public-surface"));

        var views = Build(state, [Position("becky"), Position("dean"), Position("ken")], [witness]);

        Assert.Contains(views.Single(view => view.AgentId == "ken").PerceivedHistory,
            segment => IsFact(segment, "f-witness"));
        Assert.DoesNotContain(views.Single(view => view.AgentId == "becky").PerceivedHistory,
            segment => IsFact(segment, "f-witness"));
        Assert.DoesNotContain(views.Single(view => view.AgentId == "dean").PerceivedHistory,
            segment => IsFact(segment, "f-witness"));
    }

    private static DramaState PartyState(int stepIndex, int clockMinute)
        => DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
                DramaFixtures.Agent("host", "background"),
            ],
            stepIndex: stepIndex,
            clockMinute: clockMinute);

    [Fact]
    public void Build_CarriesTheCharactersAuthoredVoiceIntoItsSelfFrame()
    {
        var state = DramaFixtures.State(agents: [DramaFixtures.Agent("becky", role: "wife", characterDefinitionId: "char.becky")]);
        var voices = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["char.becky"] = "Warm, careful, and more tired than she lets on.",
        };

        var views = Build(state, [Position("becky")], [], voices: voices);

        var becky = views.Single(view => view.AgentId == "becky");
        Assert.Equal("Warm, careful, and more tired than she lets on.", becky.Self.Voice);
    }

    /// <summary>
    /// LIVE DEFECT 2026-11-19 (session <c>0ebe1b6b</c>, step 3): Dean's position prompt said "Location: guest-room /
    /// Present: no one else" while the beat placed him beside Becky in the living-room. The view is built BEFORE the
    /// step commits, so the state still held him at the place he was selected in; the plan's arrival commits with the
    /// beat, and the view must be built for the place the beat commits in. The old private thought is still his memory
    /// (it happened), but the view's PRESENT location is the destination.
    /// </summary>
    [Fact]
    public void AnArrivingAgent_IsViewedAtTheScene_NotAtThePlaceHeLeft()
    {
        var originThought = FactAt(
            "f-dean-kitchen",
            "thought",
            FactChannels.Private,
            clockMinute: 20,
            stepIndex: 1,
            ("owner", "dean"),
            ("thought", "I came up here for a minute of quiet"));
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("host", "background", location: DramaFixtures.LivingRoom),
            ],
            facts: [originThought],
            stepIndex: 2,
            clockMinute: 29);

        var views = Build(
            state,
            [Position("becky"), Position("dean")],
            [],
            arrivedAgentIds: ["dean"]);
        var dean = views.Single(view => view.AgentId == "dean");

        // The beat commits in the living-room, so that is where he is and who is with him.
        Assert.Equal(DramaFixtures.LivingRoom, dean.LocationId);
        Assert.Contains(dean.Present, present => present.AgentId == "becky");
        Assert.Contains(dean.Present, present => present.AgentId == "host");
        Assert.DoesNotContain(dean.Present, present => present.AgentId == "dean");

        // The thought he had in the kitchen is memory, not a second present location; it stays in the history.
        Assert.Contains(dean.PerceivedHistory, segment => IsFact(segment, "f-dean-kitchen"));
    }

    /// <summary>
    /// S4b (2026-11-20): the cover-change is a ROOM-VISIBLE event while the cover itself stays private. A concealed
    /// watcher in the room sees them go under the table (the Public `cover-change` is in his history) and still cannot
    /// see them under it (the Private `cover` is not his, and the pair are absent from his PRESENT). That is the
    /// near-miss hook, without making the pair's cover transparent.
    /// </summary>
    [Fact]
    public void AConcealedWatcher_SeesTheCoverTaken_ButNotThePairUnderIt()
    {
        var concealed = FactAt(
            "f-concealed",
            "concealed",
            FactChannels.Private,
            clockMinute: 280,
            stepIndex: 2,
            ("agent", "ken"),
            ("cover", "dark"));
        var cover = FactAt(
            "f-cover",
            "cover",
            FactChannels.Private,
            clockMinute: 290,
            stepIndex: 3,
            ("a", "becky"),
            ("b", "dean"),
            ("kind", "table"));
        var coverChange = FactAt(
            "f-cover-change",
            "cover-change",
            FactChannels.Public,
            clockMinute: 290,
            stepIndex: 3,
            ("a", "becky"),
            ("b", "dean"),
            ("to", "table"),
            ("how", "taken"));

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
                DramaFixtures.Agent("ken", "husband"),
            ],
            facts: [concealed, cover, coverChange],
            stepIndex: 3,
            clockMinute: 300);

        var views = Build(state, [Position("ken"), Position("becky")], []);
        var ken = views.Single(view => view.AgentId == "ken");
        var becky = views.Single(view => view.AgentId == "becky");

        // He sees the cover taken...
        Assert.Contains(ken.PerceivedHistory, segment => IsFact(segment, "f-cover-change"));
        // ...but not the fact of the cover, and neither of the pair is in his PRESENT while it holds.
        Assert.DoesNotContain(ken.PerceivedHistory, segment => IsFact(segment, "f-cover"));
        Assert.DoesNotContain(ken.Present, present => present.AgentId == "becky" || present.AgentId == "dean");

        // The pair's own PRESENT stays clean: Becky is with Dean under the cover, and the concealed watcher is not named.
        Assert.Contains(becky.Present, present => present.AgentId == "dean");
        Assert.DoesNotContain(becky.Present, present => present.AgentId == "ken");
    }

    [Fact]
    public void OffRoomNotTogetherPosition_WhenArrivalsAreExplicit_StaysInActualRoomAndOutOfScenePresent()
    {
        // D-641 (session c477a2ba step 8): when an adjacent/not-together storylet stages at Kitchen (Ken's room)
        // with no movement (arrivedAgentIds: []), an off-room Scene position (Becky in LivingRoom) stays in LivingRoom
        // with Dean and is not projected into Ken's Kitchen PRESENT list.
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Kitchen),
            ],
            stepIndex: 7,
            clockMinute: 114);

        var request = new ViewRequest(
            state,
            [Position("ken"), Position("becky")],
            [],
            [],
            Bindings,
            [],
            DramaFixtures.Intentions(),
            DramaFixtures.Kitchen,
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup(),
            ArrivedAgentIds: []);

        var views = ViewBuilder.Build(request);
        var ken = views.Single(view => view.AgentId == "ken");
        var becky = views.Single(view => view.AgentId == "becky");

        Assert.Equal(DramaFixtures.Kitchen, ken.LocationId);
        Assert.Empty(ken.Present);

        Assert.Equal(DramaFixtures.LivingRoom, becky.LocationId);
        Assert.Contains(becky.Present, present => present.AgentId == "dean");
        Assert.DoesNotContain(becky.Present, present => present.AgentId == "ken");
    }

    private static IReadOnlyList<ActorView> Build(
        DramaState state,
        IReadOnlyList<PositionPlan> positions,
        IReadOnlyList<Fact> stepFacts,
        IReadOnlyList<ResolvedNoticing>? noticing = null,
        IReadOnlyList<CovertAction>? covertActions = null,
        HistoryWindow? window = null,
        IReadOnlyDictionary<string, string>? voices = null,
        IReadOnlyList<string>? arrivedAgentIds = null)
    {
        var request = new ViewRequest(
            state,
            positions,
            stepFacts,
            noticing ?? [],
            Bindings,
            covertActions ?? [],
            DramaFixtures.Intentions(),
            DramaFixtures.LivingRoom,
            window ?? new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            voices ?? new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup(),
            arrivedAgentIds);

        return ViewBuilder.Build(request);
    }

    private static PositionPlan Position(string agentId, AgentControl control = AgentControl.Engine)
        => new(
            agentId,
            control,
            new BeatContract(
                agentId,
                [],
                [],
                "stop at the touch",
                "tempo.steady",
                2,
                new WordRange(200, 400),
                [],
                [],
                []));

    private static Fact FactAt(
        string factId,
        string factTypeId,
        string channel,
        int clockMinute,
        int stepIndex,
        params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(factId, factTypeId, values, "Engine", channel, true, clockMinute, stepIndex, false, null, null);
    }

    private static bool IsFact(ViewSegment segment, string factId)
        => segment is ViewFactSegment fact && string.Equals(fact.Fact.FactId, factId, StringComparison.Ordinal);
}
