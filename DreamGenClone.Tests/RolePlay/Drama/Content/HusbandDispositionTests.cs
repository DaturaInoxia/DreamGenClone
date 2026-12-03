using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using ArcRecognizerPass = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// HUSBAND-DISPOSITION (2026-11-21): the two husband-side dimensions, the two act families that make them visible, and the
/// knowledge mechanism that keeps the wife's belief separate from his own record.
/// <para>
/// The pack is the assertion target throughout: the content is generated (P9), so the tests read
/// <c>content/drama</c> and check the SHAPE the design claims — who initiates, what is written, which agent the fact
/// names and therefore who perceives it.
/// </para>
/// </summary>
public sealed class HusbandDispositionTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    private static readonly IReadOnlyDictionary<string, object> Bindings =
        new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Becky,
            ["other"] = Dean,
            ["husband"] = Ken,
        };

    /// <summary>The view request's bindings are role -> agent id (strings), not CEL values.</summary>
    private static readonly IReadOnlyDictionary<string, string> ViewBindings =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Becky,
            ["other"] = Dean,
            ["husband"] = Ken,
        };

    // ── the dimensions ──────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheTwoDispositions_AreNumbersInTheRegistry_AndDefinitionsInThePack()
    {
        Assert.Equal(CelType.Number, DimensionRegistry.Resolve("agent", ["disposition.humiliation"]));
        Assert.Equal(CelType.Number, DimensionRegistry.Resolve("agent", ["disposition.encouragement"]));

        var definitions = LoadPayloads(CatalogKinds.DimensionDefinition);
        foreach (var path in new[] { "agent.disposition.humiliation", "agent.disposition.encouragement" })
        {
            Assert.True(definitions.TryGetValue(path, out var raw), $"the pack must define '{path}'.");
            var definition = Assert.IsType<DimensionDefinition>(raw);
            Assert.Equal(0m, definition.Min);
            Assert.Equal(100m, definition.Max);
            // Effect and Genesis are the two writers that matter: a humiliation beat moves it, and genesis samples it from
            // the husband preset. Drift is allowed too, like every other disposition.
            Assert.Contains(WriteContext.Effect, definition.WritableBy);
            Assert.Contains(WriteContext.Genesis, definition.WritableBy);
        }
    }

    [Fact]
    public void TheDimensionHelp_StatesTheBandsTheContentUses()
    {
        var definitions = LoadPayloads(CatalogKinds.DimensionDefinition);

        var humiliation = Assert.IsType<DimensionDefinition>(definitions["agent.disposition.humiliation"]);
        Assert.Contains("0-25 none", humiliation.Help, StringComparison.Ordinal);
        Assert.Contains("26-55 mild", humiliation.Help, StringComparison.Ordinal);
        Assert.Contains("56-100 extreme", humiliation.Help, StringComparison.Ordinal);

        var encouragement = Assert.IsType<DimensionDefinition>(definitions["agent.disposition.encouragement"]);
        Assert.Contains("0-25", encouragement.Help, StringComparison.Ordinal);
        Assert.Contains("56-100", encouragement.Help, StringComparison.Ordinal);
    }

    // ── the two act families ───────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheFacilitatorActs_AreHisBeats_AndEachWritesFacilitated()
    {
        var storylets = Storylets("facilitate.");

        // HUSBAND-DISPOSITION (2026-11-21): seven facilitator beats. EROTIC-ARC PHASE 3 (2026-12-02) adds four opposed
        // register rows — the `eager`/`reluctant` halves of the handover and of the look-away — so it is eleven.
        Assert.Equal(11, storylets.Count);
        foreach (var (id, payload) in storylets)
        {
            Assert.True(
                string.Equals(payload.Initiator.Role, "husband", StringComparison.Ordinal),
                $"{id} must be the husband's beat; its initiator is '{payload.Initiator.Role}'.");
            Assert.Contains("content:facilitate", payload.Tags);
            // The facts the beat writes: exactly one facilitated line, on the Private channel.
            var facilitated = payload.Effects
                .Where(effect => effect.Contains("fact('facilitated'", StringComparison.Ordinal))
                .ToList();
            Assert.Single(facilitated);
            Assert.Contains("channel: 'Private'", facilitated[0], StringComparison.Ordinal);
        }

        // The register rows are the SAME beat as their base: they write the base's `what`, which is what makes them
        // alternatives for one moment (whichever fired, the base's one-shot guard `not exists(facilitated {what})` closes
        // the other) rather than a second, differently-named act.
        foreach (var (register, baseWhat) in new[]
                 {
                     ("facilitate.give-the-room.eager", "give-the-room"),
                     ("facilitate.give-the-room.reluctant", "give-the-room"),
                     ("facilitate.look-away.eager", "look-away"),
                     ("facilitate.look-away.reluctant", "look-away"),
                 })
        {
            var payload = storylets[register];
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains($"what: '{baseWhat}'", StringComparison.Ordinal));
            Assert.Contains(
                $"not exists(fact('facilitated', {{a: husband, what: '{baseWhat}'}}))",
                payload.Preconditions,
                StringComparison.Ordinal);
            // The register is named in the contract, so the page shows HOW he did it.
            Assert.Contains("The register is ", string.Join(" ", payload.Contract.MustInclude), StringComparison.Ordinal);
        }

        // The one disclosure: ask-for-it writes the encouragement-known fact too, and no other facilitator act does.
        Assert.Contains(
            storylets["facilitate.ask-for-it"].Effects,
            effect => effect.Contains("fact('encouragement-known'", StringComparison.Ordinal));
        foreach (var (id, payload) in storylets.Where(pair => pair.Key != "facilitate.ask-for-it"))
        {
            Assert.DoesNotContain(
                payload.Effects,
                effect => effect.Contains("fact('encouragement-known'", StringComparison.Ordinal));
            _ = id;
        }
    }

    [Fact]
    public void TheCuckoldActs_AreHerRegisterBeatsPlusHisAdmission_AndEachWritesWhatItClaims()
    {
        var storylets = Storylets("humiliate.");

        // CUCKOLD COMPLETE (2026-11-23, changed expectation): the family grew from five acts to ten. EROTIC-ARC PHASE 3
        // (2026-12-02) adds six opposed register rows, so it is sixteen. Fifteen are HER register beats (the wife initiates
        // and both she and the husband render); the sixteenth, `humiliate.admit-it`, is HIS confession — the family's own
        // disclosure, the beat that writes `encouragement-known` so the deliberate register can start. It carries the
        // family's theme tag but no `content:humiliate` tag: it is not a humiliation yet.
        Assert.Equal(16, storylets.Count);
        var admission = storylets["humiliate.admit-it"];
        Assert.Equal("husband", admission.Initiator.Role);
        Assert.Contains("theme:threesome-exclusion", admission.Tags);
        Assert.DoesNotContain("content:humiliate", admission.Tags);
        Assert.Contains(
            admission.Effects,
            effect => effect.Contains("fact('encouragement-known'", StringComparison.Ordinal));
        Assert.Contains(
            admission.Effects,
            effect => effect.Contains("what: 'admit-it'", StringComparison.Ordinal));
        Assert.DoesNotContain(
            admission.Effects,
            effect => effect.Contains("fact('humiliation'", StringComparison.Ordinal));

        foreach (var (id, payload) in storylets.Where(pair => pair.Key != "humiliate.admit-it"))
        {
            Assert.True(
                string.Equals(payload.Initiator.Role, "wife", StringComparison.Ordinal),
                $"{id} must be the wife's act; its initiator is '{payload.Initiator.Role}'.");
            Assert.Contains("content:humiliate", payload.Tags);
            Assert.Contains(
                payload.Effects,
                effect => effect.Contains("fact('humiliation'", StringComparison.Ordinal)
                          && (effect.Contains("kind: 'mild'", StringComparison.Ordinal)
                              || effect.Contains("kind: 'extreme'", StringComparison.Ordinal)));

            // The register is decided by BOTH of his numbers, not by the prose: the humiliation band and the net desire.
            Assert.Contains("agent(husband).disposition.humiliation", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains("agent(wife).disposition.assertiveness", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains(
                "agent(husband).disposition.humiliation >= agent(husband).disposition.compersion",
                payload.Preconditions,
                StringComparison.Ordinal);
        }

        // The extreme acts require the 56 band, the net desire over his compersion, AND a committed mild act: the register
        // is earned, not merely sampled.
        foreach (var id in new[]
                 {
                     "humiliate.listen-at-the-door", "humiliate.watch-not-touch", "humiliate.serve-them",
                     "humiliate.watch-and-dismiss", "humiliate.tell-him",
                 })
        {
            var preconditions = storylets[id].Preconditions;
            Assert.Contains("agent(husband).disposition.humiliation >= 56", preconditions, StringComparison.Ordinal);
            Assert.Contains(
                "(agent(husband).disposition.humiliation - agent(husband).disposition.compersion) >= 30",
                preconditions,
                StringComparison.Ordinal);
            Assert.Contains("exists(fact('humiliation', {b: husband, kind: 'mild'}))", preconditions, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheFacilitatedFact_DoesNotNameTheWifeAsAnAgent_SoSheCannotPerceiveIt()
    {
        var factTypes = LoadPayloads(CatalogKinds.FactType);

        var facilitated = Assert.IsType<FactType>(factTypes["facilitated"]);
        Assert.Equal(FactArgType.Agent, facilitated.Args.Single(arg => arg.Name == "a").Type);
        // Text, not Agent: a named agent is a perceiver (ViewBuilder.Perceives), and this fact must stay HIS record.
        Assert.Equal(FactArgType.Text, facilitated.Args.Single(arg => arg.Name == "b").Type);

        var humiliation = Assert.IsType<FactType>(factTypes["humiliation"]);
        Assert.Equal(FactArgType.Agent, humiliation.Args.Single(arg => arg.Name == "b").Type);
        Assert.Equal(2, humiliation.Args.Count(arg => arg.Type == FactArgType.Agent));
    }

    // ── perception and knowledge ──────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AFacilitatedFact_IsInTheHusbandsHistory_AndNotTheWifes()
    {
        var state = DramaFixtures.State(
            facts:
            [
                FactAt(
                    "f-facilitated",
                    "facilitated",
                    FactChannels.Private,
                    ("a", Ken),
                    ("b", "wife"),
                    ("what", "give-the-room"),
                    ("mode", "arranged")),
            ],
            stepIndex: 2,
            clockMinute: 300);

        var views = BuildViews(state);
        var ken = views.Single(view => view.AgentId == Ken);
        var becky = views.Single(view => view.AgentId == Becky);

        Assert.Contains(ken.PerceivedHistory, segment => IsFact(segment, "f-facilitated"));
        // The act he did is not handed to her as a fact line: her knowledge is the encouragement-known belief, below.
        Assert.DoesNotContain(becky.PerceivedHistory, segment => IsFact(segment, "f-facilitated"));
    }

    [Fact]
    public void AHumiliationFact_IsInTheHusbandsHistory_AndInHers()
    {
        var state = DramaFixtures.State(
            facts:
            [
                FactAt(
                    "f-humiliation",
                    "humiliation",
                    FactChannels.Private,
                    ("a", Becky),
                    ("b", Ken),
                    ("kind", "mild"),
                    ("what", "thank-him")),
            ],
            stepIndex: 2,
            clockMinute: 300);

        var views = BuildViews(state);
        var ken = views.Single(view => view.AgentId == Ken);
        var becky = views.Single(view => view.AgentId == Becky);
        var dean = views.Single(view => view.AgentId == Dean);

        Assert.Contains(ken.PerceivedHistory, segment => IsFact(segment, "f-humiliation"));
        // She did it, so she perceives it; the other man was not named and does not.
        Assert.Contains(becky.PerceivedHistory, segment => IsFact(segment, "f-humiliation"));
        Assert.DoesNotContain(dean.PerceivedHistory, segment => IsFact(segment, "f-humiliation"));
    }

    [Fact]
    public void EncouragementKnown_WritesTheWifesBelief_AtTheObservedConfidence()
    {
        var factTypes = LoadPayloads(CatalogKinds.FactType);
        var known = Assert.IsType<FactType>(factTypes["encouragement-known"]);
        var influence = Assert.Single(known.Influence);
        Assert.Equal("b", influence.Perceiver);
        var effect = Assert.Single(influence.Effects);

        var state = new FakeCelState();
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = Ken,
            ["b"] = Becky,
            ["perceiver"] = Becky,
        };
        var counter = 0;
        var context = new EffectContext(1, 0, "Engine", () => $"f{++counter}");

        var delta = CelEffects.Apply(
            [CelParser.Parse(effect)],
            state,
            bindings,
            context,
            DimensionRegistry.ResolveNumericSpec);

        var belief = Assert.Single(delta.BeliefUpdates);
        Assert.Equal(Becky, belief.HolderId);
        Assert.Equal("encouragement-known(a=ken,b=becky)", belief.PropositionKey);
        Assert.True(belief.BelievedValue);
        Assert.Equal(0.9m, belief.Confidence);
        // The authored influence and the commit's evidence stamp agree: this is an observed event (0.9, level 2). The
        // committer's WithEvidence re-stamps both fields from EvidenceScale, so a mismatch here would be invisible in the
        // render and would only show up as a wrong belief row.
        Assert.Equal(2, belief.Level);

        // The husband is not the holder of this belief: the knowledge is HERS, which is the asymmetry.
        Assert.NotEqual(Ken, belief.HolderId);
    }

    // ── the presets ──────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheHusbandPresets_DeclareBothDimensions_AndSeparateTheFourStates()
    {
        var presets = LoadPayloads(CatalogKinds.CharacterPreset);
        var husbandPresets = presets
            .ToDictionary(pair => pair.Key, pair => Assert.IsType<CharacterPreset>(pair.Value))
            .Where(pair => pair.Value.Layer == PresetLayer.Personality
                           && pair.Value.Roles.Contains("role.husband", StringComparer.Ordinal))
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        // Every husband preset must seed both: a CEL read of a missing agent dimension throws inside a precondition and
        // the selector does not catch it, so an unseeded husband would kill every beat in the session.
        foreach (var (id, preset) in husbandPresets)
        {
            Assert.Contains(preset.Ranges, range => range.Path == "disposition.humiliation");
            Assert.Contains(preset.Ranges, range => range.Path == "disposition.encouragement");
            _ = id;
        }

        static DimensionRange Range(CharacterPreset preset, string path)
            => preset.Ranges.Single(range => range.Path == path);

        // The four points are distinguishable on the two new dimensions alone.
        var oblivious = husbandPresets["husband.oblivious"];
        Assert.True(Range(oblivious, "disposition.encouragement").Max <= 15m);
        Assert.True(Range(oblivious, "disposition.humiliation").Max <= 15m);

        var observer = husbandPresets["husband.observer"];
        Assert.InRange(Range(observer, "disposition.encouragement").Min, 20m, 30m);
        Assert.True(Range(observer, "disposition.encouragement").Max < 56m);

        var proud = husbandPresets["husband.proud"];
        Assert.True(Range(proud, "disposition.encouragement").Min >= 70m);
        Assert.True(Range(proud, "disposition.humiliation").Max <= 30m);

        var yielding = husbandPresets["husband.yielding"];
        Assert.True(Range(yielding, "disposition.humiliation").Min >= 55m);
        Assert.True(Range(yielding, "disposition.encouragement").Min >= 55m);
        Assert.True(Range(yielding, "disposition.voyeurism").Min >= 70m);

        // Pairwise, the midpoints of (humiliation, encouragement) are all distinct.
        static (decimal Humiliation, decimal Encouragement) Midpoint(CharacterPreset preset)
            => ((Range(preset, "disposition.humiliation").Min + Range(preset, "disposition.humiliation").Max) / 2m,
                (Range(preset, "disposition.encouragement").Min + Range(preset, "disposition.encouragement").Max) / 2m);

        var points = new[] { oblivious, observer, proud, yielding }.Select(Midpoint).ToList();
        Assert.Equal(points.Count, points.Distinct().Count());
    }

    [Fact]
    public void ThePartyHusbandCanDrawTheYieldingRegion()
    {
        var definitions = LoadPayloads(CatalogKinds.CharacterDefinition);
        var husband = Assert.IsType<CharacterDefinition>(definitions["char.party-husband"]);
        Assert.Contains(husband.Presets.Personality.Options, option => option.PresetId == "husband.yielding");
    }

    // ── the gates ────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AnObliviousHusband_CannotReachEitherFamily_AndAFacilitatingOneCan()
    {
        var oblivious = HusbandState(encouragement: 10m, humiliation: 10m, voyeurism: 20m);
        foreach (var (id, storylet) in Storylets("facilitate."))
        {
            Assert.False(Evaluate(storylet, oblivious), $"{id} must not be eligible for an oblivious husband.");
        }

        foreach (var (id, storylet) in Storylets("humiliate."))
        {
            Assert.False(Evaluate(storylet, oblivious), $"{id} must not be eligible for an oblivious husband.");
        }

        var facilitating = HusbandState(encouragement: 80m, humiliation: 70m, voyeurism: 80m);
        var eligible = Storylets("facilitate.")
            .Where(pair => Evaluate(pair.Value, facilitating))
            .Select(pair => pair.Key)
            .ToList();
        Assert.Contains("facilitate.look-away", eligible);
        Assert.Contains("facilitate.stay-the-night", eligible);
        Assert.Contains("facilitate.ask-for-it", eligible);
    }

    [Fact]
    public void TheExtremeHumiliationRegister_RequiresACommittedMildAct_AndTheNetDesireOverHisCompersion()
    {
        // CUCKOLD COMPLETE (2026-11-23, changed expectation): the extreme register reads humiliation AND compersion. This
        // fixture is the man the register is FOR: humiliation 90, compersion 55 (dominant, net 35), the encounter under
        // way, the disclosure and an exclusion already committed.
        var state = HusbandState(encouragement: 80m, humiliation: 90m, voyeurism: 80m);
        state.SetAgentDimension(Ken, "disposition.compersion", 55m);
        AddFact(state, "encouragement-known", ("a", Ken), ("b", Becky));
        AddFact(state, "excluded", ("a", Becky), ("b", Ken), ("how", "hall"));

        var thankHim = Storylets("humiliate.")["humiliate.thank-him"];
        Assert.True(Evaluate(thankHim, state), "his 90 band admits the mild register");

        var tellHim = Storylets("humiliate.")["humiliate.tell-him"];
        Assert.False(Evaluate(tellHim, state), "the extreme register is not reachable before a mild act");

        AddFact(state, "humiliation", ("b", Ken), ("kind", "mild"), ("what", "compare"));
        Assert.True(Evaluate(tellHim, state), "a committed mild act earns the extreme register");

        // The same humiliation with a compersion that keeps the net under 30 is the MILD register: her pleasure still
        // counts for him, so the denial/dismissal/service forms are not his. This is the term the humiliation-only band
        // could not state.
        var grateful = HusbandState(encouragement: 80m, humiliation: 90m, voyeurism: 80m);
        grateful.SetAgentDimension(Ken, "disposition.compersion", 65m);
        AddFact(grateful, "encouragement-known", ("a", Ken), ("b", Becky));
        AddFact(grateful, "excluded", ("a", Becky), ("b", Ken), ("how", "hall"));
        AddFact(grateful, "humiliation", ("b", Ken), ("kind", "mild"), ("what", "compare"));
        Assert.True(Evaluate(thankHim, grateful), "the grateful husband still gets the mild register");
        Assert.False(Evaluate(tellHim, grateful), "net 25 must not reach the extreme register");

        // And a man whose compersion DOMINATES him is not theme 7's at all, whatever his humiliation: the boundary is the
        // same comparison every cuckold act carries.
        var compersive = HusbandState(encouragement: 80m, humiliation: 90m, voyeurism: 80m);
        compersive.SetAgentDimension(Ken, "disposition.compersion", 95m);
        AddFact(compersive, "encouragement-known", ("a", Ken), ("b", Becky));
        AddFact(compersive, "humiliation", ("b", Ken), ("kind", "mild"), ("what", "compare"));
        Assert.False(Evaluate(thankHim, compersive), "a compersion-dominant husband is not eligible for any cuckold act");
    }

    [Fact]
    public void TheSanctionedArcRecognizesBothNewMilestones()
    {
        var recognizers = LoadPayloads(CatalogKinds.ArcRecognizer)
            .Select(pair => new ArcRecognizerEntry(
                pair.Key,
                1,
                Assert.IsType<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(pair.Value)))
            .ToList();
        var facts = new[]
        {
            FactAt("f-fac", "facilitated", FactChannels.Private, ("a", Ken), ("b", "wife"), ("what", "give-the-room"), ("mode", "arranged")),
            FactAt("f-hum", "humiliation", FactChannels.Private, ("a", Becky), ("b", Ken), ("kind", "mild"), ("what", "thank-him")),
        };
        var state = DramaFixtures.State(
            agents: [DramaFixtures.Agent(Becky, "wife"), DramaFixtures.Agent(Dean, "other"), DramaFixtures.Agent(Ken, "husband")],
            facts: facts,
            stepIndex: 3,
            clockMinute: 300);
        // `arc.sanctioned`'s own premise milestone reads compersion, so the fixture needs it: a fixture agent has no preset
        // sample and a missing dimension throws DRAMA-CEL-003 inside the recognition pass.
        state.Agents[Ken].Dims["disposition.compersion"] = 80m;

        var result = ArcRecognizerPass.Recognize(
            [],
            recognizers,
            new List<AgentRuntime>(state.Agents.Values),
            facts,
            DramaFixtures.View(state),
            [],
            timelineEnded: false);

        var sanctioned = Assert.Single(result.Arcs, arc => arc.RecognizerId == "arc.sanctioned");
        Assert.Contains("husband-facilitates", sanctioned.Milestones.Keys);
        Assert.Contains("husband-humiliated", sanctioned.Milestones.Keys);
        // The closing predicates are untouched: no basin is reached from these two facts alone.
        Assert.Null(sanctioned.Basin);
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────

    private static FakeCelState HusbandState(decimal encouragement, decimal humiliation, decimal voyeurism)
    {
        var state = new FakeCelState { StepIndex = 3, ClockMinute = 300 };
        foreach (var agent in new[] { Becky, Dean, Ken })
        {
            state.SetPresence(agent, DramaFixtures.LivingRoom);
        }

        state.SetAgentDimension(Ken, "disposition.encouragement", encouragement);
        state.SetAgentDimension(Ken, "disposition.humiliation", humiliation);
        state.SetAgentDimension(Ken, "disposition.voyeurism", voyeurism);
        state.SetAgentDimension(Ken, "disposition.jealousy", 20m);
        state.SetAgentDimension(Ken, "disposition.compersion", 60m);
        state.SetAgentDimension(Ken, "disposition.assertiveness", 50m);
        state.SetAgentDimension(Ken, "disposition.discretion", 40m);
        state.SetAgentDimension(Ken, "affect.tension", 40m);
        state.SetAgentDimension(Ken, "affect.arousal", 40m);
        state.SetAgentDimension(Becky, "disposition.assertiveness", 60m);
        state.SetAgentDimension(Becky, "disposition.selfRegard", 60m);
        state.SetAgentDimension(Becky, "affect.thrill", 40m);
        state.SetAgentDimension(Becky, "affect.arousal", 40m);
        state.SetAgentDimension(Dean, "drive.pursuit", 50m);
        AddIntimacyStep(state);
        // CUCKOLD COMPLETE (2026-11-23): the cuckold acts are theme 7's own, so they gate on the family's ignition marker
        // exactly like the stag acts gate on theme 6's. A fixture without it would make every act ineligible for a reason
        // that has nothing to do with the band the test is reading.
        AddFact(
            state,
            "theme-ignited",
            ("theme", "threesome-exclusion"),
            ("slot", "dominant"),
            ("class", "scene-transforming"),
            ("step", 1m));
        return state;
    }

    private static void AddIntimacyStep(FakeCelState state)
        => AddFact(state, "intimacy-step", ("a", Becky), ("b", Dean));

    private static void AddFact(FakeCelState state, string type, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        state.AddFact(type, values, state.ClockMinute);
    }

    private static bool Evaluate(Storylet storylet, FakeCelState state)
        => CelEvaluator.Evaluate(CelParser.Parse(storylet.Preconditions), state, Bindings) is true;

    /// <summary>Every storylet of one family, keyed by entry id, read from the generated pack.</summary>
    private static Dictionary<string, Storylet> Storylets(string prefix)
        => LoadPayloads(CatalogKinds.Storylet)
            .Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(pair => pair.Key, pair => Assert.IsType<Storylet>(pair.Value));

    private static IReadOnlyList<ActorView> BuildViews(DramaState state)
    {
        var request = new ViewRequest(
            state,
            [Position(Becky), Position(Dean), Position(Ken)],
            [],
            [],
            ViewBindings,
            [],
            DramaFixtures.Intentions(),
            DramaFixtures.LivingRoom,
            new HistoryWindow(12, 6),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup());

        return ViewBuilder.Build(request);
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

    private static Fact FactAt(string factId, string factTypeId, string channel, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(factId, factTypeId, values, "Engine", channel, true, 300, 2, false, null, null);
    }

    private static bool IsFact(ViewSegment segment, string factId)
        => segment is ViewFactSegment fact && string.Equals(fact.Fact.FactId, factId, StringComparison.Ordinal);

    private static Dictionary<string, object> LoadPayloads(string kind)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var payloads = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(packDirectory, kind), "*.md")
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            payloads[entry.EntryId] = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        return payloads;
    }
}
