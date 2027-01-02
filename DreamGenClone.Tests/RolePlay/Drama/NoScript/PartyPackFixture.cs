using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.NoScript;

/// <summary>One catalog entry the in-memory Party pack seeds into a temp database for the harness test.</summary>
internal sealed record HeadlessCatalogSeed(string Kind, string EntryId, string Scope, object Payload);

/// <summary>
/// A small in-memory "Party"-shaped pack for T-S2-45: four characters, six situations from three character agendas plus
/// the world, four endings, and the intensity/timeframe/tendency/role catalogs they need. It is intentionally built in
/// code (no pack files, no database) so the no-script checks can run without content migration or a live model.
/// </summary>
internal sealed class PartyPack
{
    internal const string ScenarioId = "the-party";
    internal const string SessionId = "headless-the-party";
    internal const string TempoId = "tempo.steady";
    internal const string TimeframeId = "timeframe.party";
    internal const string SceneLocationId = "living-room";
    internal const decimal TendencyInfluenceCap = 0.5m;

    /// <summary>
    /// The scenario's declared places (ARCHITECTURE-V2 section 16.1): co-presence, plan location resolution and prose
    /// moves all read this one map. Living room is the hub; kitchen and garden open off it, so a prose move between the
    /// two side rooms is a two-step route rather than a teleport.
    /// </summary>
    internal static IReadOnlyList<LocationDefinition> LocationDefinitions() =>
    [
        new LocationDefinition(
            DramaFixtures.LivingRoom,
            "Living room",
            null,
            30m,
            [DramaFixtures.Kitchen, DramaFixtures.Garden],
            "A long low room with the good sofa at one end.",
            Opportunity: "brief", EncounterRisk: 40m),
        new LocationDefinition(
            DramaFixtures.Kitchen,
            "Kitchen",
            null,
            15m,
            [DramaFixtures.LivingRoom],
            "Bright, tiled, bottles in ranks on the counter.",
            Opportunity: "brief", EncounterRisk: 60m),
        new LocationDefinition(
            DramaFixtures.Garden,
            "Garden",
            null,
            80m,
            [DramaFixtures.LivingRoom],
            "Gravel, a lit path, and the cold coming up off the ground.",
            Opportunity: "some", EncounterRisk: 20m),
    ];

    private PartyPack(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<ArcRecognizerEntry> recognizers,
        IReadOnlyList<FactTypeEntry> factTypes,
        IReadOnlyList<BoundaryRuleEntry> boundaryRules,
        IReadOnlyList<TendencyBundleEntry> tendencies,
        IReadOnlyList<IntensityRungEntry> rungs,
        IReadOnlyList<RoleDefinition> roles,
        IReadOnlyList<HeadlessCatalogSeed> seedEntries,
        TimeframeProfile timeframe,
        TempoBounds tempo,
        SessionSettings settings,
        DramaState initialState,
    IReadOnlyDictionary<string, decimal> locationPrivacy,
        AdvanceResponseSettings advanceResponsePolicy,
        RouteSettings routePolicy)
    {
        Storylets = storylets;
        Recognizers = recognizers;
        FactTypes = factTypes;
        BoundaryRules = boundaryRules;
        Tendencies = tendencies;
        Rungs = rungs;
        Roles = roles;
        SeedEntries = seedEntries;
        Timeframe = timeframe;
        Tempo = tempo;
        Settings = settings;
        InitialState = initialState;
        LocationPrivacy = locationPrivacy;
        AdvanceResponsePolicy = advanceResponsePolicy;
        RoutePolicy = routePolicy;
        Setup = BuildSetup(initialState);
    }

    internal IReadOnlyList<StoryletEntry> Storylets { get; }

    internal IReadOnlyList<ArcRecognizerEntry> Recognizers { get; }

    internal IReadOnlyList<FactTypeEntry> FactTypes { get; }

    internal IReadOnlyList<BoundaryRuleEntry> BoundaryRules { get; }

    internal IReadOnlyList<TendencyBundleEntry> Tendencies { get; }

    internal IReadOnlyList<IntensityRungEntry> Rungs { get; }

    internal IReadOnlyList<RoleDefinition> Roles { get; }

    internal IReadOnlyList<HeadlessCatalogSeed> SeedEntries { get; }

    internal TimeframeProfile Timeframe { get; }

    internal TempoBounds Tempo { get; }

    internal SessionSettings Settings { get; }

    internal DramaState InitialState { get; }

    internal IReadOnlyDictionary<string, decimal> LocationPrivacy { get; }

    /// <summary>D-513: the headless fixture's authored per-band response policy (the pack's rows).</summary>
    internal AdvanceResponseSettings AdvanceResponsePolicy { get; }

    internal RouteSettings RoutePolicy { get; }

    internal ScenarioSetup Setup { get; }

    internal static PartyPack Build()
    {
        var storylets = BuildStorylets();
        var recognizers = BuildRecognizers();
        var factTypes = BuildFactTypes();
        var boundaries = new List<BoundaryRuleEntry>
        {
            DramaFixtures.Boundary("boundary.global.blocked", BoundaryKind.Tag, tags: ["content:blocked"]),
        };
        var tendencies = new List<TendencyBundleEntry>
        {
            new(
                "tendency.infidelity",
                new TendencyBundle(
                    [new TagWeight("tendency:infidelity", 0.5m), new TagWeight("tendency:recommitment", -0.5m)],
                    ["arc.affair"],
                    null)),
        };
        var rungs = BuildRungs();
        var roles = BuildRoles();
        var timeframe = new TimeframeProfile(
            new TimeOfDay(0, 1140),
            240,
            EndBehavior.Close,
            [new IntensityEnvelopePoint(0m, 1m, 5)],
            new HistoryWindow(4, 2, new MemoryWindow(1, 4, 2, 400)),
            TimeframeProfile.ChapterUnitNight,
            1);
        var tempo = new TempoBounds(TempoMode.Scene, new WordRange(200, 400));
        var settings = DramaFixtures.Settings(tendencies: [], tendencyInfluence: 0m, crossingScale: 1m, floor: 1, ceiling: 5);
        var initialState = BuildInitialState();
        var locationPrivacy = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            [DramaFixtures.LivingRoom] = 30m,
            [DramaFixtures.Kitchen] = 60m,
            [DramaFixtures.Garden] = 80m,
        };

        var seeds = new List<HeadlessCatalogSeed>();
        AddSeeds(seeds, CatalogKinds.Storylet, "Scenario:" + ScenarioId, storylets.ConvertAll(entry => ((object)entry.Id, (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.ArcRecognizer, "Scenario:" + ScenarioId, recognizers.ConvertAll(entry => ((object)entry.Id, (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.FactType, "Global", factTypes.ConvertAll(entry => ((object)entry.Id, (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.BoundaryRule, "Global", boundaries.ConvertAll(entry => ((object)entry.Id, (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.TendencyBundle, "Global", tendencies.ConvertAll(entry => ((object)entry.Id, (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.IntensityRung, "Global", rungs.ConvertAll(entry => ((object)entry.Rung.ToString(System.Globalization.CultureInfo.InvariantCulture), (object)entry.Payload)));
        AddSeeds(seeds, CatalogKinds.TimeframeProfile, "Global", [((object)TimeframeId, (object)timeframe)]);
        AddSeeds(seeds, CatalogKinds.TempoBounds, "Global", [((object)TempoId, (object)tempo)]);
        // S2: the authored pacing table.
        foreach (var (id, payload) in DramaFixtures.PacingBudgets())
        {
            seeds.Add(new HeadlessCatalogSeed(CatalogKinds.PacingBudget, id, "Global", payload));
        }

        // D-142: the scene-kind table.
        foreach (var (id, payload) in DramaFixtures.ActSituations())
        {
            seeds.Add(new HeadlessCatalogSeed(CatalogKinds.ActSituation, id, "Global", payload));
        }

        return new PartyPack(
            storylets,
            recognizers,
            factTypes,
            boundaries,
            tendencies,
            rungs,
            roles,
            seeds,
            timeframe,
            tempo,
            settings,
            initialState,
            locationPrivacy,
            DramaFixtures.AdvanceResponsePolicy(),
            DramaFixtures.RoutePolicy());
    }

    private static void AddSeeds(
        List<HeadlessCatalogSeed> seeds,
        string kind,
        string scope,
        IReadOnlyList<(object EntryId, object Payload)> entries)
    {
        foreach (var entry in entries)
        {
            seeds.Add(new HeadlessCatalogSeed(kind, (string)entry.EntryId, scope, entry.Payload));
        }
    }

    private static List<StoryletEntry> BuildStorylets()
    {
        var storylets = new List<StoryletEntry>
        {
            DramaFixtures.MakeStorylet(
                "becky.seek-attention",
                initiatorRole: "wife",
                intentionPredicate: "agent(wife).need.attention > 0",
                intentionStrength: "agent(wife).need.attention",
                interest: "20",
                tags: ["agenda:attention", "tendency:infidelity"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
                checks:
                [
                    DramaFixtures.Check(
                        "crossing",
                        subjectRole: "wife",
                        outcomeClass: OutcomeClass.Crossing,
                        propensity: "0.5",
                        outcomes:
                        [
                            DramaFixtures.Outcome(
                                "cross",
                                effects:
                                [
                                    "add(agent(wife).affect.arousal, 5)",
                                    "add(dyad(wife, other).attraction, 10)",
                                    "fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')",
                                ]),
                            DramaFixtures.Outcome("resist", effects: ["add(agent(wife).affect.guilt, 4)"]),
                        ]),
                ],
                effects: ["add(agent(wife).need.attention, 2)"],
                milestones:
                [
                    new StoryletMilestone("arc.affair", "engaged", null),
                    new StoryletMilestone("arc.affair", "crossing", "cross"),
                    new StoryletMilestone("arc.affair", "resisted", "resist"),
                ],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "becky.keep-distance",
                initiatorRole: "wife",
                intentionPredicate: "agent(wife).need.attention > 0",
                intentionStrength: "5",
                interest: "8",
                tags: ["agenda:distance", "tendency:recommitment"],
                roles: [DramaFixtures.Role("wife")],
                effects: ["add(agent(wife).affect.guilt, 1)"],
                milestones: [new StoryletMilestone("arc.affair", "engaged", null)],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "dean.pursue",
                initiatorRole: "other",
                intentionPredicate: "agent(other).affect.arousal >= 0",
                intentionStrength: "agent(other).affect.arousal + 5",
                interest: "15",
                tags: ["agenda:pursue", "tendency:infidelity"],
                roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)],
                effects: ["add(dyad(other, wife).attraction, 3)"],
                milestones: [new StoryletMilestone("arc.affair", "engaged", null)],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "dean.befriend",
                initiatorRole: "other",
                intentionPredicate: "agent(other).affect.arousal >= 0",
                intentionStrength: "5",
                interest: "8",
                tags: ["agenda:befriend", "tendency:recommitment"],
                roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)],
                effects: ["add(dyad(other, wife).trust, 3)"],
                milestones: [new StoryletMilestone("arc.affair", "engaged", null)],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "ken.check-in",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention > 0",
                intentionStrength: "agent(husband).need.attention",
                interest: "12",
                tags: ["agenda:check-in", "tendency:recommitment"],
                roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
                checks:
                [
                    DramaFixtures.Check(
                        "spot",
                        subjectRole: "husband",
                        outcomeClass: OutcomeClass.Perception,
                        propensity: "0.5",
                        outcomes:
                        [
                            DramaFixtures.Outcome(
                                "notice",
                                effects: ["fact('discovery', {a: husband, b: wife}, channel: 'Public')"]),
                            DramaFixtures.Outcome("miss"),
                        ]),
                ],
                effects: ["add(agent(husband).affect.guilt, 1)"],
                milestones:
                [
                    new StoryletMilestone("arc.affair", "engaged", null),
                    new StoryletMilestone("arc.affair", "spotted", "notice"),
                    new StoryletMilestone("arc.affair", "missed", "miss"),
                ],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "ken.enjoy",
                initiatorRole: "husband",
                intentionPredicate: "agent(husband).need.attention > 0",
                intentionStrength: "5",
                interest: "6",
                tags: ["agenda:enjoy", "tendency:recommitment"],
                roles: [DramaFixtures.Role("husband")],
                effects: ["add(agent(husband).affect.arousal, 1)"],
                milestones: [new StoryletMilestone("arc.affair", "engaged", null)],
                cooldown: new StoryletCooldown(null, 1, new StoryletScope())),
            DramaFixtures.MakeStorylet(
                "world.party-game",
                initiatorRole: null,
                world: true,
                preconditions: "world.clock.hour >= 0",
                interest: "6",
                tags: ["content:world"],
                roles: [DramaFixtures.Role("host", renders: false)],
                effects: ["add(agent(host).need.attention, 2)"],
                milestones: [new StoryletMilestone("arc.affair", "engaged", null)],
                cooldown: new StoryletCooldown(30, null, new StoryletScope())),
        };

        storylets.Add(Closing("closing.arc.affair.crossed", "arc.affair:crossed"));
        storylets.Add(Closing("closing.arc.affair.discovered", "arc.affair:discovered"));
        storylets.Add(Closing("closing.arc.affair.recommitted", "arc.affair:recommitted"));
        storylets.Add(Closing("closing.arc.affair.unnamed", "arc.affair:unnamed"));

        return storylets;
    }

    private static StoryletEntry Closing(string id, params string[] closesBasins)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: null,
            world: true,
            preconditions: "true",
            tags: ["content:closing"],
            roles: [DramaFixtures.Role("wife", renders: false)],
            closesBasins: closesBasins,
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    private static List<ArcRecognizerEntry> BuildRecognizers()
    {
        const string crossingPattern = "exists(fact('intimacy-step', {a: wife, b: other, code: '2b'}))";
        const string discoveryPattern = "exists(fact('discovery', {a: husband, b: wife}))";

        return
        [
            DramaFixtures.MakeRecognizer(
                "arc.affair",
                roles: [new ArcRole("wife", "true"), new ArcRole("other", "true"), new ArcRole("husband", "true")],
                milestones:
                [
                    new Milestone("engaged", "engaged", false, "true"),
                    new Milestone("crossing", "crossed a line", false, crossingPattern),
                    new Milestone("resisted", "resisted", false, "agent(wife).affect.guilt >= 4"),
                    new Milestone("spotted", "spotted", false, discoveryPattern),
                    new Milestone("missed", "missed", false, "agent(wife).affect.guilt >= 0"),
                ],
                basins:
                [
                    new Basin("crossed", "crossed", "ending.crossed", crossingPattern, ["closing:crossed"]),
                    new Basin("discovered", "discovered", "ending.discovered", discoveryPattern, ["closing:discovered"]),
                    new Basin("recommitted", "recommitted", "ending.recommitted", "agent(wife).affect.guilt >= 8", ["closing:recommitted"]),
                ],
                unnamed: new UnnamedBasin("nothing happened", ["closing:unnamed"])),
        ];
    }

    private static List<FactTypeEntry> BuildFactTypes()
        => [
            DramaFixtures.MakeFactType("intimacy-step", category: FactCategory.LoadBearing, outcomeClass: OutcomeClass.Crossing),
            DramaFixtures.MakeFactType("discovery", category: FactCategory.LoadBearing, outcomeClass: OutcomeClass.Perception),
            // D-590: the route beat opens the encounter, so the pack must declare the route fact it commits.
            DramaFixtures.MakeFactType("slipped-away", category: FactCategory.LoadBearing, outcomeClass: OutcomeClass.Perception),
        ];

    private static List<IntensityRungEntry> BuildRungs()
    {
        var rungs = new List<IntensityRungEntry>();
        for (var rung = 1; rung <= 5; rung++)
        {
            var label = "rung " + rung.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var phase = "phase-" + rung.ToString(System.Globalization.CultureInfo.InvariantCulture);
            rungs.Add(new IntensityRungEntry(
                rung,
                new IntensityRung(
                    rung,
                    label,
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    [],
                    [],
                    phase)));
        }

        return rungs;
    }

    private static List<RoleDefinition> BuildRoles()
        => [
            new RoleDefinition("wife", ["agenda:attention", "agenda:distance"], ["agenda:attention"], [], []),
            new RoleDefinition("other", ["agenda:pursue", "agenda:befriend"], ["agenda:pursue"], [], []),
            new RoleDefinition("husband", ["agenda:check-in", "agenda:enjoy"], ["agenda:check-in"], [], []),
        ];

    private static DramaState BuildInitialState()
    {
        var host = DramaFixtures.Agent("host", "host", attention: 10m, arousal: 0m) with { Principal = false };
        var dean = DramaFixtures.Agent("dean", "other", attention: 20m, arousal: 30m);

        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", attention: 60m, arousal: 20m),
                dean with
                {
                    Dims = new SortedDictionary<string, decimal>(dean.Dims, StringComparer.Ordinal)
                    {
                        ["drive.pursuit"] = 40m,
                    },
                },
                DramaFixtures.Agent("ken", "husband", attention: 40m, arousal: 10m, control: AgentControl.Operator),
                host,
            ],
            dyads: [DramaFixtures.Dyad("becky", "dean", trust: 40m, attraction: 30m)],
            clockMinute: 0,
            stepIndex: 0);

        return state with { SessionId = SessionId };
    }

    private static ScenarioSetup BuildSetup(DramaState state)
    {
        var castOrder = new[] { "becky", "ken", "dean", "host" };
        var cast = castOrder.Select(agentId =>
        {
            var agent = state.Agents[agentId];
            return new CastMember(
                agent.AgentId,
                agent.DisplayName,
                $"character:{agent.AgentId}",
                agent.Role,
                CastControl.Engine,
                agent.Principal,
                []);
        }).ToList();
        var locations = LocationDefinitions()
            .Select(location => location with { UndressLimit = "full" })
            .ToList();
        var presence = state.Agents.Values
            .Where(agent => agent.LocationId is not null)
            .Select(agent => new Presence(agent.AgentId, agent.LocationId!))
            .ToList();

        return new ScenarioSetup(
            TimeframeId,
            "style.party",
            cast,
            [],
            [],
            null,
            locations,
            presence,
            [],
            [],
            [],
            null,
            "The cast gathers at a party.",
            Environments: [new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true")],
            DefaultEnvironmentId: "party",
            MaxOtherMen: 1);
    }
}

