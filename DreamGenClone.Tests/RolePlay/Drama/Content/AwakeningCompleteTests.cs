using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// AWAKENING COMPLETE (2026-11-23, THEME-MODEL Â§2 #5, its "Awakening's transformation â€” what actually moves" subsection
/// and Â§5's "Awakening's missing dimensions" row): theme 5 is a TRANSFORMATION, not an affair with a good lover.
/// <para>
/// The six level proofs the brief asks for are the six tests named after them; the rest pin the act table, the drift table,
/// the discovery branch and the party-arena reach. Every proof is deterministic: the acts are evaluated through the real
/// CEL engine against the real generated pack, the drift runs through the real <see cref="StateCommitter"/>, and selection
/// is driven through the real <see cref="StoryletSelector"/>.
/// </para>
/// </summary>
public sealed class AwakeningCompleteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>The nine movements of the model's table (ten dimension writes: conscience and guiltProneness move as one pair).</summary>
    private static readonly string[] NineMovements =
    [
        "disposition.standards",
        "disposition.boundaryFirmness",
        "disposition.conscience",
        "disposition.guiltProneness",
        "disposition.riskTolerance",
        "need.sexual",
        "need.climax",
        "need.toGive",
        "need.novelty",
        "disposition.exhibitionism",
    ];

    // â”€â”€ level proof (c): the acts are reachable from the new state, ineligible before it â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofC_TheWifeInitiatedActsAreReachableFromTheNewState_AndIneligibleBeforeIt()
    {
        // BEFORE: the committed profile of a devoted wife as genesis samples her (standards 70-90, climax 25-35,
        // toGive 25-35, need.sexual seeded 50, novelty 45). None of the five acts is eligible.
        var before = GateState(standards: 80m, needSexual: 50m, needClimax: 27m, needToGive: 30m, needNovelty: 45m);
        foreach (var id in ActIds)
        {
            Assert.False(Evaluate(Act(id).Preconditions, before), $"{id} must be ineligible before the drift");
        }

        // AFTER ONE NIGHT of three good encounters (the cap): standards 68, climax 39, toGive 42, need.sexual 62,
        // novelty 54 â€” the values the drift actually produces (asserted in proof (a)/(b)).
        var afterOne = GateState(standards: 68m, needSexual: 62m, needClimax: 39m, needToGive: 42m, needNovelty: 54m);
        Assert.True(Evaluate(Act("awaken.initiates").Preconditions, afterOne), "she initiates once her need has moved");
        Assert.False(Evaluate(Act("awaken.asks-for-it").Preconditions, afterOne), "asking is the next rung, not the first");
        Assert.True(Evaluate(
            Act("awaken.asks-for-it").Preconditions,
            GateState(standards: 68m, needSexual: 62m, needClimax: 39m, needToGive: 42m, needNovelty: 54m, firstMove: true)));
        Assert.True(Evaluate(
            Act("awaken.offers-to-give").Preconditions,
            GateState(standards: 68m, needSexual: 62m, needClimax: 39m, needToGive: 42m, needNovelty: 54m, firstMove: true)));
        Assert.False(Evaluate(Act("awaken.seeks-a-stranger").Preconditions, afterOne), "standards 68 is still the top band");
        Assert.False(Evaluate(Act("awaken.directs-him").Preconditions, afterOne), "her need to come is not there yet");

        // AFTER TWO NIGHTS: standards 56 (out of the top band) and climax 51 (past the want floor). The stranger opens
        // (no intimacy with him in the dyad yet) and the direction opens (the encounter is under way).
        var afterTwo = GateState(standards: 56m, needSexual: 74m, needClimax: 51m, needToGive: 54m, needNovelty: 63m);
        Assert.True(Evaluate(Act("awaken.seeks-a-stranger").Preconditions, afterTwo));
        Assert.True(Evaluate(
            Act("awaken.directs-him").Preconditions,
            GateState(standards: 56m, needSexual: 74m, needClimax: 51m, needToGive: 54m, needNovelty: 63m, asksForHer: true, encounter: true)));

        // ...and every act reads its new dimension BY NAME in the shipped gate, so the reach is the dimension's, not an
        // accident of the fixture.
        Assert.Contains("need.sexual >= 55", Act("awaken.initiates").Preconditions, StringComparison.Ordinal);
        Assert.Contains("need.climax >= 34", Act("awaken.asks-for-it").Preconditions, StringComparison.Ordinal);
        Assert.Contains("need.toGive >= 34", Act("awaken.offers-to-give").Preconditions, StringComparison.Ordinal);
        Assert.Contains("disposition.standards <= 66", Act("awaken.seeks-a-stranger").Preconditions, StringComparison.Ordinal);
        Assert.Contains("need.climax >= 50", Act("awaken.directs-him").Preconditions, StringComparison.Ordinal);
    }

    // â”€â”€ level proof (d): the stranger rule â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofD_TheStrangerActRequiresNoPriorIntimacyInTheDyad()
    {
        var cold = GateState(standards: 10m, needSexual: 80m, needClimax: 60m, needToGive: 60m, needNovelty: 90m);
        Assert.True(Evaluate(Act("awaken.seeks-a-stranger").Preconditions, cold), "with no history with him she can choose him");

        // ANY prior intimacy with this man closes it, whatever the scene and whatever her numbers: the dyad has a
        // history now, so he is not a stranger.
        Assert.False(Evaluate(
            Act("awaken.seeks-a-stranger").Preconditions,
            GateState(standards: 10m, needSexual: 80m, needClimax: 60m, needToGive: 60m, needNovelty: 90m, encounter: true)));

        // The gate says it in words: the session-scoped absence of an intimacy-step with THIS man.
        Assert.Contains(
            "not exists(fact('intimacy-step', {a: wife, b: other}))",
            Act("awaken.seeks-a-stranger").Preconditions,
            StringComparison.Ordinal);

        // The other four acts do not carry the rule: they are about what she does with a man she already has, and a
        // second night with the same cast must not close them.
        foreach (var id in new[] { "awaken.initiates", "awaken.asks-for-it", "awaken.offers-to-give", "awaken.directs-him" })
        {
            Assert.DoesNotContain(
                "not exists(fact('intimacy-step'",
                Act(id).Preconditions,
                StringComparison.Ordinal);
        }
    }

    // â”€â”€ level proof (f): bands, presets and the view â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LevelProofF_TheThreeDimensionsHaveBandsPresetsAndAppearInTheView()
    {
        // THE PACK DECLARES THEM, with the bands stated in the editor's help.
        var expected = new Dictionary<string, (string Label, string Band)>(StringComparer.Ordinal)
        {
            ["agent.disposition.standards"] = ("Standards", "<=33 anyone, 34-66 a certain kind of man, >=67 only certain men"),
            ["agent.need.climax"] = ("Need to come", "<=33 rarely, 34-66 often, >=67 she needs it"),
            ["agent.need.toGive"] = ("Need to make him come", "<=33 rarely, 34-66 she wants to, >=67 it is its own appetite"),
        };

        foreach (var pair in expected)
        {
            var payload = Dimension(pair.Key);
            Assert.Equal(DimensionOwner.Agent, payload.Owner);
            Assert.Equal(0m, payload.Min!.Value);
            Assert.Equal(100m, payload.Max!.Value);
            Assert.Equal(pair.Value.Label, payload.Label);
            Assert.Contains(pair.Value.Band, payload.Help, StringComparison.Ordinal);
            Assert.False(payload.Symmetric);

            // ...and the registry agrees, so a CEL read resolves and an effect may write it.
            var path = pair.Key["agent.".Length..];
            Assert.NotNull(DimensionRegistry.Resolve("agent", [path]));
            Assert.NotNull(DimensionRegistry.ResolveNumericSpec("agent", [path]));
            Assert.Contains(path, GenesisDimensions.RequiredAgentDimensions);
        }

        // THE WIFE PRESETS RANGE THEM, so the transformation has somewhere to go: the devoted wife starts far from the
        // acts' bands and the uninhibited one starts inside them. Every wife preset declares all three.
        var devoted = Preset("wife.devoted").Ranges.ToDictionary(range => range.Path, StringComparer.Ordinal);
        Assert.Equal(70m, devoted["disposition.standards"].Min);
        Assert.Equal(90m, devoted["disposition.standards"].Max);
        Assert.Equal(25m, devoted["need.climax"].Min);
        Assert.Equal(35m, devoted["need.climax"].Max);
        Assert.Equal(25m, devoted["need.toGive"].Min);
        Assert.Equal(35m, devoted["need.toGive"].Max);

        var uninhibited = Preset("wife.uninhibited").Ranges.ToDictionary(range => range.Path, StringComparer.Ordinal);
        Assert.Equal(10m, uninhibited["disposition.standards"].Min);
        Assert.Equal(30m, uninhibited["disposition.standards"].Max);
        Assert.Equal(65m, uninhibited["need.climax"].Min);
        Assert.Equal(85m, uninhibited["need.climax"].Max);
        Assert.Equal(55m, uninhibited["need.toGive"].Min);
        Assert.Equal(75m, uninhibited["need.toGive"].Max);

        foreach (var file in Directory.EnumerateFiles(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset"), "wife.*.md"))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var paths = Preset(id).Ranges.Select(range => range.Path).ToHashSet(StringComparer.Ordinal);
            foreach (var dimension in new[] { "disposition.standards", "need.climax", "need.toGive" })
            {
                Assert.Contains(dimension, paths);
            }
        }

        // GENESIS SAMPLES THEM FROM THE PRESET: a draft built with the REAL devoted wife preset draws each value inside
        // its authored range and records the preset as the provenance source.
        var presets = GenesisTestData.Presets();
        presets[GenesisTestData.WifePreset] = Preset("wife.devoted");
        // The real preset OWNS disposition.warmth (65-85); the synthetic seed rules also seed it at 50, and one dimension
        // cannot have two sources. Drop that one rule so the rest of the draft runs on the real preset's ranges.
        var seedRules = GenesisTestData.SeedRules();
        seedRules.Remove("seed.disposition.warmth");
        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input(presets: presets, genesisRules: seedRules));
        var seedWife = draft.Seed.Agents.Single(agent => string.Equals(agent.AgentId, "becky", StringComparison.Ordinal));
        Assert.InRange(seedWife.Dimensions["disposition.standards"], 70m, 90m);
        Assert.InRange(seedWife.Dimensions["need.climax"], 25m, 35m);
        Assert.InRange(seedWife.Dimensions["need.toGive"], 25m, 35m);
        foreach (var dimension in new[] { "disposition.standards", "need.climax", "need.toGive" })
        {
            var provenance = draft.Seed.Provenance["agent.becky.dimensions." + dimension];
            Assert.Equal(GenesisSource.Preset, provenance.Source);
            Assert.Equal(GenesisTestData.WifePreset, provenance.Ref);
        }

        // THE VIEW CARRIES THEM: the actor frame the SELF prompt is built from holds the three numbers as the state has
        // them (so a rendered night's writer sees the sampled / drifted value, not a separate copy).
        var state = World(standards: 56m, boundary: 78m, conscience: 86m, guilt: 81m, risk: 29m,
            needSexual: 62m, needClimax: 39m, needToGive: 42m, needNovelty: 54m, exhibitionism: 11m);
        var views = ViewBuilder.Build(new ViewRequest(
            state,
            [Position(Wife), Position(Other)],
            [],
            [],
            Names,
            [],
            DramaFixtures.Intentions(),
            DramaFixtures.LivingRoom,
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup()));
        var wifeView = views.Single(view => string.Equals(view.AgentId, Wife, StringComparison.Ordinal));
        Assert.Equal(56m, wifeView.Self.Dims["disposition.standards"]);
        Assert.Equal(39m, wifeView.Self.Dims["need.climax"]);
        Assert.Equal(42m, wifeView.Self.Dims["need.toGive"]);
    }

    // â”€â”€ helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static readonly string[] ActIds =
    [
        "awaken.initiates",
        "awaken.asks-for-it",
        "awaken.offers-to-give",
        "awaken.seeks-a-stranger",
        "awaken.directs-him",
    ];

    /// <summary>The committed profile: the devoted wife near every extreme the drift moves, the other man, the husband.</summary>
    private static DramaState World(
        decimal standards,
        decimal boundary,
        decimal conscience,
        decimal guilt,
        decimal risk,
        decimal needSexual,
        decimal needClimax,
        decimal needToGive,
        decimal needNovelty,
        decimal exhibitionism)
    {
        var wife = WithDims(
            DramaFixtures.Agent(Wife, "wife", arousal: 20m),
            // D-064 part 3: the affect decay rests on a point derived from disposition, so these are read.
            ("sex.libido", 50m),
            ("disposition.receptivity", 50m),
            ("disposition.attachment", 50m),
            ("disposition.standards", standards),
            ("disposition.boundaryFirmness", boundary),
            ("disposition.conscience", conscience),
            ("disposition.guiltProneness", guilt),
            ("disposition.riskTolerance", risk),
            ("need.sexual", needSexual),
            ("need.climax", needClimax),
            ("need.toGive", needToGive),
            ("need.novelty", needNovelty),
            ("disposition.exhibitionism", exhibitionism),
            // The real her-finish effect writes this one-number memory, so the fixture owns it as genesis does.
            ("memory.lastFinishIntensity", 0m),
            // `shared-pleasure`'s own effects add libido to `a` and shave impulse control, so whichever side of the pair
            // the fact names needs both. The bookkeeping pass reads intoxication when it decides whether a beat was
            // attended.
            ("sex.libido", 50m),
            ("disposition.impulseControl", 50m),
            ("affect.intoxication", 0m));

        var other = WithDims(
            DramaFixtures.Agent(Other, "other"),
            ("disposition.standards", 50m),
            // The his-finish effect writes `volume: agent(other).sex.ejaculationIntensity` and the one-number finish
            // memory on the finisher; genesis projects both for every man.
            ("sex.ejaculationIntensity", 50m),
            ("memory.lastFinishIntensity", 0m),
            ("sex.libido", 50m),
            // D-064 part 3: read by the affect resting points.
            ("disposition.receptivity", 50m),
            ("disposition.attachment", 50m));
        var husband = WithDims(
            DramaFixtures.Agent(Husband, "husband"),
            // D-064 part 3: read by the affect resting points.
            ("disposition.receptivity", 50m),
            ("disposition.attachment", 50m),
            ("disposition.standards", 50m),
            // The shared-pleasure effect (the shared husband case) adds libido and shaves impulse control on `a`.
            ("sex.libido", 50m),
            ("disposition.impulseControl", 50m));

        var dyad = WithDims(
            DramaFixtures.Dyad(Wife, Other, trust: 40m, attraction: 50m),
            ("peakFinishIntensity", 0m),
            // The bookkeeping pass reads the pair's closeness, and the pack's drift rules read the three frame
            // dimensions. Genesis seeds all of them for every dyad.
            ("closeness", 20m),
            ("noise", 0m),
            ("opportunity", 50m),
            ("concealment", 0m));

        return DramaFixtures.State(
            agents: [wife, other, husband],
            dyads: [dyad],
            couples: [DramaFixtures.Couple(Wife, Husband)],
            clockMinute: 300);
    }

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var map = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            map[path] = value;
        }

        return agent with { Dims = map };
    }

    private static DyadRuntime WithDims(DyadRuntime dyad, params (string Path, decimal Value)[] dims)
    {
        var map = new SortedDictionary<string, decimal>(dyad.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            map[path] = value;
        }

        return dyad with { Dims = map };
    }

    /// <summary>Commits one beat through the real committer, so the drift is proven where the engine runs it.</summary>
    private static CommitResult Commit(DramaState state, StoryletEntry storylet, int clockMinute, int stepIndex)
    {
        var plan = DramaFixtures.Plan(
            storylet.Id,
            clockStart: clockMinute - 30,
            clockEnd: clockMinute,
            stepIndex: stepIndex);
        return StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            FactTypes(),
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));
    }

    /// <summary>A synthetic storylet whose only content is one effect, for the trigger-shape proofs.</summary>
    private static StoryletEntry Synthetic(string id, string effect)
        => DramaFixtures.MakeStorylet(
            id,
            preconditions: "true",
            effects: [effect],
            tags: ["agenda:intimacy"]);

    private static IReadOnlyList<FactTypeEntry> FactTypes()
        =>
        [
            LoadFactType("finish"),
            LoadFactType("shared-pleasure"),
            LoadFactType("intimacy-step"),
            LoadFactType("theme-ignited"),
        ];

    private static FactTypeEntry LoadFactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.DimensionDefinition Dimension(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "DimensionDefinition", id + ".md")));
        return (DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.DimensionDefinition)PayloadSchemaValidator.Validate(
            entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static CharacterPreset Preset(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", id + ".md")));
        return (CharacterPreset)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static StoryletEntry Entry(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static Storylet Act(string id) => Entry(id).Payload;

    private static ScenarioSetup PartyScenario()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup");
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (string.Equals(payload.TimeframeId, "timeframe.the-party", StringComparison.Ordinal))
            {
                return payload;
            }
        }

        throw new InvalidOperationException("the pack has no Party scenario");
    }

    private static IReadOnlyList<DriftRuleEntry> LoadDriftRules()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "DriftRule");
        var rules = new List<DriftRuleEntry>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            rules.Add(new DriftRuleEntry(entry.EntryId, (DriftRule)payload));
        }

        return rules;
    }

    /// <summary>
    /// The state every gate proof starts from: the pair in one room, the live theme, and the three new dimensions at the
    /// numbers the named night leaves them. The optional facts are the ladder's own, so a proof changes ONE thing.
    /// </summary>
    private static FakeCelState GateState(
        decimal standards = 80m,
        decimal needSexual = 50m,
        decimal needClimax = 27m,
        decimal needToGive = 30m,
        decimal needNovelty = 45m,
        string location = "living-room",
        bool encounter = false,
        bool firstMove = false,
        bool asksForHer = false,
        bool offersToGive = false)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, location);
        }

        state.SetSession("scene.number", 1m);
        // The scene identity is DERIVED (count of scene-open facts), so the fixture opens one: the direction act reads the
        // encounter in `world.scene.number`.
        state.AddFact("scene-open", Args(), clockMinute: 20);
        state.SetAgentDimension(Wife, "disposition.standards", standards);
        state.SetAgentDimension(Wife, "need.sexual", needSexual);
        state.SetAgentDimension(Wife, "need.climax", needClimax);
        state.SetAgentDimension(Wife, "need.toGive", needToGive);
        state.SetAgentDimension(Wife, "need.novelty", needNovelty);
        state.SetAgentDimension(Wife, "need.attention", 50m);
        state.SetAgentDimension(Wife, "affect.arousal", 60m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "affect.confidence", 50m);
        state.SetAgentDimension(Wife, "affect.guilt", 20m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension(Wife, "disposition.riskTolerance", 50m);
        state.SetAgentDimension(Wife, "disposition.assertiveness", 50m);
        state.SetAgentDimension(Other, "affect.arousal", 50m);
        // The discovery spark (evaluated in the discovery proof) reads his jealousy and perceptiveness.
        state.SetAgentDimension(Husband, "disposition.jealousy", 50m);
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 50m);
        state.SetAgentDimension(Husband, "affect.jealousy", 10m);

        state.AddFact(
            "theme-ignited",
            Args(("theme", "wife-reawakening"), ("slot", "dominant"), ("class", "ambient"), ("step", 1m)),
            clockMinute: 30);

        if (encounter)
        {
            state.AddFact(
                "intimacy-step",
                Args(("a", Wife), ("b", Other), ("code", "1c"), ("scene", 1m)),
                clockMinute: 290);
        }

        if (firstMove)
        {
            state.AddFact("initiative-taken", Args(("a", Wife), ("b", Other), ("what", "first-move")), clockMinute: 280);
        }

        if (asksForHer)
        {
            state.AddFact("initiative-taken", Args(("a", Wife), ("b", Other), ("what", "asks-for-her")), clockMinute: 285);
        }

        if (offersToGive)
        {
            state.AddFact("initiative-taken", Args(("a", Wife), ("b", Other), ("what", "offers-to-give")), clockMinute: 285);
        }

        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, Bindings());

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

    private static readonly SortedDictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        [Wife] = "Becky",
        [Other] = "Dean",
        [Husband] = "Ken",
    };

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    /// <summary>The gate state an act needs to be eligible in a given room (the party-arena proof).</summary>
    private static FakeCelState StateFor(string id, string location)
        => id switch
        {
            "awaken.asks-for-it" or "awaken.offers-to-give" => GateState(
                standards: 56m, needSexual: 74m, needClimax: 51m, needToGive: 54m, needNovelty: 63m, location: location,
                firstMove: true),
            "awaken.directs-him" => GateState(
                standards: 56m, needSexual: 74m, needClimax: 51m, needToGive: 54m, needNovelty: 63m, location: location,
                asksForHer: true, encounter: true),
            _ => GateState(
                standards: 56m, needSexual: 74m, needClimax: 51m, needToGive: 54m, needNovelty: 63m, location: location),
        };

    private static IReadOnlyList<string> WrittenFactTypes(Storylet payload)
    {
        var types = new List<string>();
        foreach (var effect in payload.Effects)
        {
            types.AddRange(Facts(effect));
        }

        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    types.AddRange(Facts(effect));
                }
            }
        }

        return types;
    }

    private static IEnumerable<string> Facts(string expression)
    {
        foreach (var type in FactCalls(CelParser.Parse(expression)))
        {
            yield return type;
        }
    }

    private static IEnumerable<string> FactCalls(CelExpression expression)
    {
        switch (expression)
        {
            case CelCall call:
                if (call.Target is CelIdentifier { Name: "fact" }
                    && call.Arguments.Count > 0
                    && call.Arguments[0].Value is CelString factType)
                {
                    yield return factType.Value;
                }

                foreach (var argument in call.Arguments)
                {
                    foreach (var nested in FactCalls(argument.Value))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelMember member:
                foreach (var nested in FactCalls(member.Target))
                {
                    yield return nested;
                }

                break;
            case CelUnary unary:
                foreach (var nested in FactCalls(unary.Operand))
                {
                    yield return nested;
                }

                break;
            case CelBinary binary:
                foreach (var nested in FactCalls(binary.Left).Concat(FactCalls(binary.Right)))
                {
                    yield return nested;
                }

                break;
            case CelConditional conditional:
                foreach (var nested in FactCalls(conditional.Condition)
                    .Concat(FactCalls(conditional.WhenTrue))
                    .Concat(FactCalls(conditional.WhenFalse)))
                {
                    yield return nested;
                }

                break;
            case CelList list:
                foreach (var item in list.Items)
                {
                    foreach (var nested in FactCalls(item))
                    {
                        yield return nested;
                    }
                }

                break;
            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    foreach (var nested in FactCalls(field.Value))
                    {
                        yield return nested;
                    }
                }

                break;
        }
    }

    private static DramaState Append(DramaState state, IReadOnlyList<DimensionUpdate> updates)
    {
        if (updates.Count == 0)
        {
            return state;
        }

        return StateCommitter.ApplyDelta(
            state,
            new StateDelta(updates, [], [], [], [], []),
            state.StepIndex + 1,
            state.Clock.Minute,
            state.Completion,
            []);
    }

    /// <summary>
    /// The real selector on one state: the five awakening acts plus an ordinary couple beat, with the awakening theme
    /// live as the dominant. The reservation is what turns the eligibility difference into a different selected beat.
    /// </summary>
    private static SelectionOutcome Select(DramaState state, int step)
    {
        var storylets = new List<StoryletEntry> { Entry("husband.couple-time"), Entry("theme.wife-reawakening.spark") };
        foreach (var id in ActIds)
        {
            storylets.Add(Entry(id));
        }

        var agents = new List<AgentRuntime>(state.Agents.Values);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);
        var live = ThemeState.None with
        {
            Live = [new LiveTheme("wife-reawakening", ThemeSlot.Dominant, "ambient", 1, "ignited", 1)],
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            1,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: live));
    }

    private static PositionPlan Position(string agentId)
        => new(
            agentId,
            AgentControl.Engine,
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

    private static SparkCandidate Spark(string id, string theme, string themeClass)
    {
        var storylet = new Storylet(
            new StoryletInitiator("wife", null),
            new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
            [new StoryletRole("wife", "true", true, 0), new StoryletRole("other", "true", true, 1), new StoryletRole("husband", "true", true, 2)],
            "true",
            "7",
            ["theme:" + theme, "content:theme", "agenda:attention-seeking"],
            [],
            [],
            new StoryletContract([], [], "stop", []),
            "tempo.steady",
            new MinuteRange(10, 20),
            new MinuteRange(0, 0),
            new IntensityBand(1, 3),
            new StoryletCooldown(null, 3, new StoryletScope()),
            [],
            null,
            ThemeClass: themeClass,
            ThemeStage: "spark");
        return new SparkCandidate(new StoryletEntry(id, 1, storylet), theme, themeClass, null, true, null, Wife, Other, Husband);
    }
}
