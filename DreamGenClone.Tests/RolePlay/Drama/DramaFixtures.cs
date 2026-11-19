using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using ArcRecognizerPayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>Shared fixtures for the T-S2-29..33 table-driven tests: small, explicit "Party"-shaped state.</summary>
internal static class DramaFixtures
{
    /// <summary>The scenario setup the view and prompt tests build against: one room, described once.</summary>
    internal static ScenarioSetup Setup() => new(
        "timeframe.test",
        "style.test",
        [],
        [],
        [],
        null,
        [
            new LocationDefinition("living-room", "Living room", null, 40m, [], "A long low room with the good sofa at one end."),
            new LocationDefinition("kitchen", "Kitchen", null, 15m, [], "Bright, tiled, bottles in ranks on the counter."),
        ],
        [],
        [],
        [],
        [],
        null,
        "A small party of friends and co-workers; the evening is just beginning.",
        new ScenarioPremise(
            "A small party of friends and co-workers, staying the night.",
            "A house with a garden and a hot tub.",
            "An evening, a night, and a morning."));

    internal const string ScenarioId = "the-party";
    internal const string LivingRoom = "living-room";
    internal const string Kitchen = "kitchen";
    internal const string Garden = "garden";

    internal static AgentRuntime Agent(
        string agentId,
        string role,
        decimal attention = 50m,
        decimal arousal = 20m,
        string? location = LivingRoom,
        AgentControl control = AgentControl.Engine,
        IReadOnlyList<Limit>? limits = null,
        string? characterDefinitionId = null,
        bool principal = true)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["need.attention"] = attention,
            ["need.intimacy"] = 40m,
            ["affect.arousal"] = arousal,
            ["affect.guilt"] = 0m,
            ["affect.tension"] = 0m,
            ["affect.confidence"] = 0m,
            ["disposition.impulsivity"] = 30m,
            // The resistance pair the crossing gate reads (the ladder and the temptation both read it): 30 + 40 averages
            // 0.35, i.e. below the gate's low band, so a fixture wife's resistance is OPEN unless a test says otherwise.
            ["disposition.boundaryFirmness"] = 30m,
            ["disposition.conscience"] = 40m,
        };

        return new AgentRuntime(
            agentId,
            role,
            control,
            principal,
            agentId,
            characterDefinitionId,
            location,
            dims,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["circumstance"] = "party" },
            [],
            [],
            limits ?? [],
            [],
            []);
    }

    /// <summary>
    /// The dyad the fixture world always has: the pair the ladder and the temptation beat both read
    /// (<c>dyad(wife, other).attraction</c>). It is a directed record under <c>a|b</c>, exactly as genesis builds it, so
    /// content that reads the pair's attraction is evaluable in a fixture - a missing dyad is <c>DRAMA-CEL-003</c> at
    /// selection, which is a step failure, not a low interest.
    /// </summary>
    internal static DyadRuntime Dyad(string a, string b, decimal trust = 40m, decimal attraction = 30m)
        => new(
            a,
            b,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = trust,
                ["attraction"] = attraction,
            });

    internal static CoupleRuntime Couple(string a, string b, decimal frequency = 30m)
        => new(
            a,
            b,
            "married",
            frequency,
            20m,
            50m,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [a] = 40m,
                [b] = 45m,
            });

    internal static SessionSettings Settings(
        IReadOnlyList<TendencySetting>? tendencies = null,
        decimal tendencyInfluence = 0m,
        decimal crossingScale = 1m,
        int floor = 1,
        int ceiling = 5,
        int? pin = null)
        => new(
            tendencies ?? [],
            tendencyInfluence,
            crossingScale,
            new IntensitySettings(floor, ceiling, pin),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Operator,
                ["host"] = AgentControl.Engine,
            },
            "monogamous",
            GenesisMode.AutoAccept,
            false);

    internal static TimeframeProfile Timeframe(
        int startMinuteOfDay = 1140,
        int spanMinutes = 900,
        IReadOnlyList<IntensityEnvelopePoint>? envelope = null)
        => new(
            new TimeOfDay(0, startMinuteOfDay),
            spanMinutes,
            EndBehavior.Close,
            envelope ?? [new IntensityEnvelopePoint(0m, 1m, 5)],
            new HistoryWindow(12, 6));

    internal static TempoBounds Tempo(TempoMode mode = TempoMode.Scene, int minWords = 200, int maxWords = 400)
        => new(mode, new WordRange(minWords, maxWords));

    /// <summary>A scene's story duration. Tempo carries no minutes; the storylet does.</summary>
    internal static MinuteRange Duration(int min = 10, int max = 30) => new(min, max);

    /// <summary>No gap before the beat, which is the common case.</summary>
    internal static MinuteRange NoGap => new(0, 0);

    internal static DramaState State(
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<DyadRuntime>? dyads = null,
        IReadOnlyList<CoupleRuntime>? couples = null,
        IReadOnlyList<Fact>? facts = null,
        IReadOnlyList<ArcInstance>? arcs = null,
        IReadOnlyDictionary<string, Cooldown>? cooldowns = null,
        int clockMinute = 300,
        int stepIndex = 1,
        Completion? completion = null)
    {
        var agentList = agents is null ? DefaultAgents() : agents;
        var agentMap = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in agentList)
        {
            agentMap[agent.AgentId] = agent;
        }

        // The fixture world's pair is Becky and Dean, the two agents every fixture selection test uses. It carries the
        // dyad genesis would build for a declared pair, because the ladder's first rungs and the temptation beat read
        // dyad(wife, other).attraction and a missing dyad is DRAMA-CEL-003 (a step failure) rather than a low interest.
        // A test that wants a specific attraction passes `dyads:` itself.
        var dyadList = dyads ?? (agentMap.ContainsKey("becky") && agentMap.ContainsKey("dean")
            ? [Dyad("becky", "dean")]
            : Array.Empty<DyadRuntime>());
        var dyadMap = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal);
        foreach (var dyad in dyadList)
        {
            dyadMap[$"{dyad.A}|{dyad.B}"] = dyad;
        }

        var coupleList = couples is null ? Array.Empty<CoupleRuntime>() : couples;
        var coupleMap = new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal);
        foreach (var couple in coupleList)
        {
            coupleMap[StateCelView.CoupleKey(couple.A, couple.B)] = couple;
        }

        IReadOnlyDictionary<string, Cooldown> cooldownList = cooldowns is null
            ? new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
            : cooldowns;
        var cooldownMap = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal);
        foreach (var pair in cooldownList)
        {
            cooldownMap[pair.Key] = pair.Value;
        }

        var factList = facts is null ? Array.Empty<Fact>() : facts;
        var arcList = arcs is null ? Array.Empty<ArcInstance>() : arcs;

        return new DramaState(
            "session-1",
            stepIndex,
            new WorldClock(clockMinute),
            agentMap,
            dyadMap,
            coupleMap,
            new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal),
            new SortedDictionary<string, Belief>(StringComparer.Ordinal),
            factList,
            arcList,
            cooldownMap,
            new SortedDictionary<string, long>(StringComparer.Ordinal),
            "monogamous",
            completion);
    }

    internal static IReadOnlyList<AgentRuntime> DefaultAgents()
        => [Agent("becky", "wife"), Agent("dean", "other"), Agent("ken", "husband", control: AgentControl.Operator)];

    internal static StateCelView View(
        DramaState state,
        SessionSettings? settings = null,
        decimal recentTension = 0m,
        IReadOnlyList<string>? recentTags = null,
        IReadOnlyDictionary<string, decimal>? locationPrivacy = null)
    {
        var privacy = locationPrivacy ?? new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            [LivingRoom] = 30m,
            [Kitchen] = 60m,
            [Garden] = 80m,
        };

        var tags = new HashSet<string>(StringComparer.Ordinal);
        if (recentTags is not null)
        {
            foreach (var tag in recentTags)
            {
                tags.Add(tag);
            }
        }

        return new StateCelView(
            state,
            settings ?? Settings(),
            privacy,
            new RecentBeatWindow(recentTension, tags));
    }

    internal static StoryletEntry MakeStorylet(
        string id,
        string? initiatorRole = "wife",
        bool world = false,
        string intentionPredicate = "agent(wife).need.attention > 0",
        string intentionStrength = "agent(wife).need.attention",
        string preconditions = "true",
        string interest = "10",
        IReadOnlyList<string>? tags = null,
        IReadOnlyList<StoryletRole>? roles = null,
        IReadOnlyList<StoryletCheck>? checks = null,
        IReadOnlyList<string>? effects = null,
        StoryletContract? contract = null,
        StoryletCooldown? cooldown = null,
        IReadOnlyList<StoryletMilestone>? milestones = null,
        IReadOnlyList<string>? closesBasins = null,
        IntensityBand? band = null,
        string tempo = "tempo.steady",
        int version = 1,
        string? location = null,
        string? relocation = null)
        => new(
            id,
            version,
            new Storylet(
                Initiator: new StoryletInitiator(initiatorRole, world ? true : null),
                Intention: world || initiatorRole is null
                    ? null
                    : new StoryletIntention(intentionPredicate, intentionStrength),
                Roles: roles ?? [],
                Preconditions: preconditions,
                Interest: interest,
                Tags: tags ?? ["agenda:socialize"],
                Checks: checks ?? [],
                Effects: effects ?? [],
                Contract: contract ?? new StoryletContract([], [], "stop when the beat is done", []),
                Tempo: tempo,
                Duration: Duration(),
                Gap: NoGap,
                IntensityBand: band ?? new IntensityBand(1, 2),
                Cooldown: cooldown ?? new StoryletCooldown(60, null, new StoryletScope()),
                Milestones: milestones ?? [],
                ClosesBasins: closesBasins,
                Location: location,
                Relocation: relocation));

    internal static StoryletRole Role(string name, string eligibility = "true", bool renders = true, int order = 0)
        => new(name, eligibility, renders, order);

    internal static StoryletCheck Check(
        string id,
        string subjectRole = "wife",
        OutcomeClass outcomeClass = OutcomeClass.Crossing,
        string propensity = "0.5",
        IReadOnlyList<StoryletOutcome>? outcomes = null)
        => new(id, outcomeClass, subjectRole, propensity, outcomes ?? [Outcome("cross"), Outcome("resist")]);

    internal static StoryletOutcome Outcome(
        string id,
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<string>? mustInclude = null,
        IReadOnlyList<string>? mustNot = null)
        => new(id, effects ?? [], new OutcomeContract(mustInclude ?? [], mustNot ?? []), false);

    internal static CovertAction Covert(
        string id,
        string actorRole,
        string description = "a hand on a knee under the table",
        IReadOnlyList<Noticing>? noticing = null)
        => new(id, actorRole, description, noticing ?? [new Noticing("husband", "0.5")]);

    internal static BoundaryRuleEntry Boundary(
        string id,
        BoundaryKind kind,
        BoundaryScope? scope = null,
        IReadOnlyList<string>? tags = null,
        string? predicate = null,
        IReadOnlyList<string>? lexicon = null)
        => new(id, new BoundaryRule(scope ?? new GlobalBoundaryScope(), kind, tags, predicate, lexicon));

    internal static FactTypeEntry MakeFactType(
        string id,
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<FactInfluence>? influence = null,
        FactCategory category = FactCategory.LoadBearing,
        OutcomeClass? outcomeClass = OutcomeClass.Perception,
        FactObservability observability = FactObservability.Observable)
        => new(
            id,
            new FactType(
                category,
                observability,
                outcomeClass,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                effects ?? [],
                influence ?? [],
                false,
                "test fact"));

    internal static Fact MakeFact(string factId, string factTypeId, int clockMinute = 1200, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var arg in args)
        {
            values[arg.Key] = arg.Value;
        }

        return new Fact(factId, factTypeId, values, "Engine", "Public", true, clockMinute, 1, false, null, null);
    }

    internal static ArcRecognizerEntry MakeRecognizer(
        string id,
        IReadOnlyList<ArcRole>? roles = null,
        IReadOnlyList<Milestone>? milestones = null,
        Episode? episode = null,
        IReadOnlyList<Basin>? basins = null,
        UnnamedBasin? unnamed = null,
        int version = 1)
        => new(
            id,
            version,
            new ArcRecognizerPayload(
                roles ?? [new ArcRole("wife", "true"), new ArcRole("other", "true")],
                milestones ?? [],
                episode,
                basins ?? [],
                unnamed ?? new UnnamedBasin("nothing happened", ["closing:unnamed"])));

    internal static IntentionsSnapshot Intentions(params AgentIntention[] intentions)
        => new(intentions);

    /// <summary>A deterministic fact-id sequence ("f1", "f2", ...) for the committer.</summary>
    internal static Func<string> FactIds()
    {
        var next = 0;
        return () =>
        {
            next++;
            return $"f{next}";
        };
    }

    internal static StoryletEntry Closing(
        string id,
        params string[] closesBasins)
        => MakeStorylet(
            id,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            closesBasins: closesBasins,
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    internal static StepPlan Plan(
        string storyletId,
        IReadOnlyList<ResolvedCheck>? checks = null,
        IReadOnlyList<RngDraw>? draws = null,
        int clockStart = 240,
        int clockEnd = 300,
        int stepIndex = 1,
        int rung = 2,
        string tempoId = "tempo.steady",
        string sceneLocationId = LivingRoom,
        IReadOnlyList<string>? arrivedAgentIds = null)
        => new(
            "step-1",
            stepIndex,
            clockStart,
            clockEnd,
            storyletId,
            1,
            sceneLocationId,
            arrivedAgentIds ?? Array.Empty<string>(),
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            checks ?? [],
            [],
            rung,
            tempoId,
            draws ?? []);

    /// <summary>
    /// The scenario's declared places for the test fixtures (ARCHITECTURE-V2 section 16.1): the living room is the hub,
    /// the kitchen and the garden open off it. Selection needs the map to resolve each beat's recorded location and to
    /// judge co-presence, so every fixture that runs the selector passes this list rather than inventing a place.
    /// </summary>
    internal static IReadOnlyList<LocationDefinition> Locations() =>
    [
        new LocationDefinition(LivingRoom, "Living room", null, 40m, [Kitchen, Garden], "A long low room with the good sofa at one end."),
        new LocationDefinition(Kitchen, "Kitchen", null, 15m, [LivingRoom], "Bright, tiled, bottles in ranks on the counter."),
        new LocationDefinition(Garden, "Garden", null, 80m, [LivingRoom], "Gravel, a lit path, and the cold coming up off the ground."),
    ];

    /// <summary>The same declaration as the committer's map, which presence validation reads.</summary>
    internal static DreamGenClone.Domain.RolePlay.Drama.World.LocationMap LocationMap()
        => DreamGenClone.Domain.RolePlay.Drama.World.LocationMap.From(Locations());
}
