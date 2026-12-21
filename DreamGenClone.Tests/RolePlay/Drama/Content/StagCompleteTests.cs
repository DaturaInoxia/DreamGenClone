using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// STAG COMPLETE (2026-11-23, THEME-MODEL §2 #6 and §2b): theme 6's five acts (the START plus the four original acts),
/// the knowledge pair that gates them, the mode rule that picks between proposing, watching and joining, the Cuckold
/// boundary, the party-arena reach and the fact that the discovery branch does not apply.
/// <para>
/// The five level proofs the brief asks for are the five tests named after them; the rest pin the act table and the
/// spark's own numbers. Every proof is deterministic: the acts are evaluated through the real CEL engine against the real
/// generated pack, and selection is driven through the real <see cref="StoryletSelector"/>.
/// </para>
/// </summary>
public sealed class StagCompleteTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void LevelProof_HumiliationDominantHusband_CannotPropose_HisRouteStaysCuckold()
    {
        var propose = Act("stag.propose");
        var humiliationDominant = GateState(
            compersion: 20m,
            encouragement: 70m,
            humiliation: 60m,
            disclosure: false,
            accepted: false,
            ignite: false,
            igniteCuckold: true);
        Assert.False(
            Evaluate(propose.Preconditions, humiliationDominant),
            "the humiliation-dominant husband must not use the stag START");
        Assert.True(
            Evaluate(Act("humiliate.admit-it").Preconditions, humiliationDominant),
            "his route stays cuckold: the admission is the cuckold disclosure");

        var compersive = GateState(
            compersion: 60m,
            encouragement: 60m,
            humiliation: 10m,
            disclosure: false,
            accepted: false,
            ignite: false);
        Assert.True(Evaluate(propose.Preconditions, compersive));
    }

    // ── level proof (c): the knowledge pair is the gate ───────────────────────────────────────────────────────────

    [Fact]
    public void LevelProofC_EveryStagActIsIneligibleWhenHeDoesNotKnow()
    {
        // Each act's own eligible state (the mode numbers it needs), plus the SAME state with the husband's knowledge
        // withheld. The mode numbers, the encounter and the mode fact are identical between the two halves; the only
        // difference is whether he knows.
        var cases = new (string Id, FakeCelState Knowing, FakeCelState Blind)[]
        {
            (
                "stag.ask-her",
                GateState(compersion: 60m, encouragement: 60m, encounter: false),
                GateState(compersion: 60m, encouragement: 60m, encounter: false, disclosure: false, accepted: false)),
            (
                "stag.watches",
                GateState(compersion: 50m, encouragement: 60m, voyeurism: 70m, tension: 40m),
                GateState(compersion: 50m, encouragement: 60m, voyeurism: 70m, tension: 40m, disclosure: false, accepted: false)),
            (
                "stag.joins",
                GateState(compersion: 65m, encouragement: 60m, tension: 10m),
                GateState(compersion: 65m, encouragement: 60m, tension: 10m, disclosure: false, accepted: false)),
            (
                "stag.after",
                GateState(compersion: 65m, encouragement: 60m, joined: true),
                GateState(compersion: 65m, encouragement: 60m, joined: true, disclosure: false, accepted: false)),
        };

        foreach (var (id, knowing, blind) in cases)
        {
            Assert.True(Evaluate(Act(id).Preconditions, knowing), $"{id} must be reachable once the knowledge pair is present");
            Assert.False(Evaluate(Act(id).Preconditions, blind), $"{id} must be ineligible when he does not know");
        }

        // The disclosure alone: she knows he knows, so the PROPOSAL becomes possible — and nothing after it does, because
        // the arrangement has not been accepted yet.
        var disclosed = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, tension: 10m, accepted: false, joined: true);
        Assert.True(Evaluate(Act("stag.ask-her").Preconditions, disclosed), "the proposal starts from the disclosure");
        Assert.False(Evaluate(Act("stag.watches").Preconditions, disclosed));
        Assert.False(Evaluate(Act("stag.joins").Preconditions, disclosed));
        Assert.False(Evaluate(Act("stag.after").Preconditions, disclosed));

        // Both halves: he knows AND she knows he knows, and the arrangement is accepted.
        var knowingState = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, tension: 10m, joined: true);
        Assert.True(Evaluate(Act("stag.ask-her").Preconditions, knowingState));

        // The pair is IN the gate, verbatim: no act reads attentiveness (the unaware husband's number) and every act that
        // follows the proposal reads both facts.
        foreach (var id in new[] { "stag.ask-her", "stag.watches", "stag.joins", "stag.after" })
        {
            var gate = Act(id).Preconditions;
            Assert.Contains("encouragement-known", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("attentiveness", gate, StringComparison.Ordinal);
        }

        foreach (var id in new[] { "stag.watches", "stag.joins", "stag.after" })
        {
            Assert.Contains(
                "exists(fact('accepted', {a: husband, b: wife}))",
                Act(id).Preconditions,
                StringComparison.Ordinal);
        }

        // A husband who knows but has NOT accepted cannot play the night either: the tolerance step is part of the pair.
        var knowsNotAccepted = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, tension: 10m, accepted: false, joined: true);
        Assert.False(Evaluate(Act("stag.watches").Preconditions, knowsNotAccepted));
        Assert.False(Evaluate(Act("stag.joins").Preconditions, knowsNotAccepted));
    }

    // ── level proof (e): the discovery branch does not apply ─────────────────────────────────────────────────────

    [Fact]
    public void LevelProofE_TheDiscoveryBranch_CannotFireOnAStagNight()
    {
        // (i) THEME-MODEL MIGRATION (2026-11-24, changed expectation): discovery is a BRANCH, not a theme, so there is no
        // discovery spark to refuse slots-full and no pair to allowlist. The branch acts are refused by their own knowledge
        // gate instead: a stag night commits `encouragement-known` (she has been told), so no discovery act can fire.
        foreach (var id in new[]
        {
            "discovery.someone-notices", "discovery.evidence-appears", "discovery.near-catch", "discovery.the-question",
        })
        {
            Assert.Contains(
                "not exists(fact('encouragement-known', {a: husband, b: wife}))",
                Act(id).Preconditions,
                StringComparison.Ordinal);
            Assert.DoesNotContain("theme-ignited", Act(id).Preconditions, StringComparison.Ordinal);
        }

        Assert.False(ThemeIgnition.Compatible("stag-vixen", "public-discovery"));
        Assert.DoesNotContain(
            ThemeIgnition.CompatibleTable(),
            pair => pair.Contains("public-discovery", StringComparison.Ordinal));

        // (ii) The stag acts write no discovery fact: nothing in the family can make a notice, evidence or a discovery.
        string[] discoveryFacts =
        [
            "noticed", "suspected", "evidence-found", "discovered", "hides-knows", "knows-she-does-not", "near-discovery",
        ];
        foreach (var id in new[] { "stag.ask-her", "stag.watches", "stag.joins", "stag.after" })
        {
            var written = WrittenFactTypes(Act(id));
            foreach (var discovery in discoveryFacts)
            {
                Assert.DoesNotContain(discovery, written);
            }
        }

        // (iii) The discovery acts are ineligible in the stag state itself: the knowledge gate fails because the stag
        // state has committed `encouragement-known`.
        var stagState = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, joined: true, wifeJealousy: 10m);
        foreach (var id in new[]
        {
            "discovery.someone-notices", "discovery.evidence-appears", "discovery.the-question",
        })
        {
            Assert.False(Evaluate(Act(id).Preconditions, stagState), $"{id} must be ineligible on a stag night");
        }
    }

    // ── the mode rule and the boundary, in one table ───────────────────────────────────────────────────────────

    [Fact]
    public void TheModeRule_IsThreeDispositionBands_AndTheJoinBandIsNegatedInTheWatchGate()
    {
        // proposed: encouragement high + compersion high.
        Assert.True(Evaluate(Act("stag.ask-her").Preconditions, GateState(compersion: 60m, encouragement: 60m, encounter: false)));
        Assert.False(Evaluate(Act("stag.ask-her").Preconditions, GateState(compersion: 60m, encouragement: 59m, encounter: false)));

        // watched: compersion high + voyeurism high + NOT the joining band.
        var voyeur = GateState(compersion: 50m, encouragement: 60m, voyeurism: 55m, tension: 40m);
        Assert.True(Evaluate(Act("stag.watches").Preconditions, voyeur));
        Assert.False(Evaluate(Act("stag.watches").Preconditions, GateState(compersion: 50m, encouragement: 60m, voyeurism: 54m, tension: 40m)));

        // joined: compersion high + tension low + encouragement in the making-it-happen band.
        Assert.True(Evaluate(Act("stag.joins").Preconditions, GateState(compersion: 60m, encouragement: 45m, tension: 35m)));
        Assert.False(Evaluate(Act("stag.joins").Preconditions, GateState(compersion: 60m, encouragement: 45m, tension: 36m)));

        // The watch gate carries the join band NEGATED, verbatim: one state cannot be both modes.
        Assert.Contains("not (agent(husband).disposition.compersion >= 60", Act("stag.watches").Preconditions, StringComparison.Ordinal);
        for (var compersion = 40m; compersion <= 90m; compersion += 5m)
        {
            for (var tension = 0m; tension <= 60m; tension += 5m)
            {
                var state = GateState(compersion: compersion, encouragement: 60m, voyeurism: 70m, tension: tension);
                Assert.False(
                    Evaluate(Act("stag.watches").Preconditions, state) && Evaluate(Act("stag.joins").Preconditions, state),
                    $"watch and join were both eligible at compersion {compersion} tension {tension}");
            }
        }
    }

    // ── helpers ────────────────────────────────────────────────────────────────────────────────────────────────

    private static string Report(EligibilityReport report)
        => string.Join("; ", report.Candidates.Select(candidate =>
            candidate.StoryletId + (candidate.Eligible ? "=eligible" : "=[" + string.Join(",", candidate.Failed) + "]")));

    /// <summary>The Party's own declaration: its places and its activity arenas, read from the generated pack.</summary>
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

    private static StoryletEntry Entry(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static Storylet Act(string id) => Entry(id).Payload;

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer ArcRecognizer(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ArcRecognizer", id + ".md")));
        return (DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    /// <summary>
    /// The state every proof starts from: the three in one room, the marriage dyad's love, and the knowledge pair. The
    /// parameters are exactly the numbers the mode rule reads, so a proof changes ONE of them at a time.
    /// </summary>
    private static FakeCelState GateState(
        decimal compersion = 60m,
        decimal encouragement = 60m,
        decimal voyeurism = 20m,
        decimal humiliation = 10m,
        decimal tension = 10m,
        bool disclosure = true,
        bool accepted = true,
        bool encounter = true,
        bool proposed = false,
        bool joined = false,
        string location = "living-room",
        bool ignite = true,
        // CUCKOLD COMPLETE (2026-11-23): the cuckold family's acts are theme 7's own and gate on its ignition marker, so a
        // proof that reads CUCKOLD eligibility needs it committed alongside the stag one.
        bool igniteCuckold = false,
        decimal wifeAssertiveness = 50m,
        decimal wifeJealousy = 0m,
        // D-156 (2026-12-01): the sanctioned modes are the OTHER MAN'S to accept. The mode-rule proofs describe HIS
        // (the husband's) numbers, so the fixture carries his answered proposition by default; the offer's own gating
        // (one-shot, and the family's refusal before his yes) is proved in StagOfferTests with this flag off.
        bool offerAnswered = true)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, location);
        }

        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetDyadDimension(Wife, Other, "attraction", 50m);
        state.SetLocationPrivacy(Wife, 50m);
        state.SetSession("scene.number", 1m);

        state.SetAgentDimension(Wife, "disposition.receptivity", 60m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "affect.arousal", 40m);
        state.SetAgentDimension(Wife, "affect.guilt", 20m);
        state.SetAgentDimension(Wife, "affect.tension", 10m);
        state.SetAgentDimension(Wife, "disposition.assertiveness", wifeAssertiveness);
        state.SetAgentDimension(Wife, "disposition.warmth", 50m);
        state.SetAgentDimension(Wife, "affect.jealousy", wifeJealousy);
        // The other six families' spark halves are evaluated in the discovery proof (the pool is every theme), so the
        // fixture is total for them too: a missing dimension is a CEL runtime error, not a low score.
        state.SetAgentDimension(Wife, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Wife, "disposition.selfRegard", 50m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension(Wife, "disposition.riskTolerance", 50m);
        state.SetAgentDimension(Wife, "disposition.manipulativeness", 50m);
        state.SetAgentDimension(Wife, "need.attention", 50m);
        state.SetAgentDimension(Other, "affect.arousal", 50m);
        state.SetAgentDimension(Other, "need.intimacy", 50m);
        state.SetAgentDimension(Husband, "disposition.compersion", compersion);
        state.SetAgentDimension(Husband, "disposition.encouragement", encouragement);
        state.SetAgentDimension(Husband, "disposition.voyeurism", voyeurism);
        state.SetAgentDimension(Husband, "disposition.humiliation", humiliation);
        state.SetAgentDimension(Husband, "disposition.jealousy", 0m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 50m);
        state.SetAgentDimension(Husband, "affect.tension", tension);
        state.SetAgentDimension(Husband, "affect.confidence", 50m);
        state.SetAgentDimension(Husband, "affect.jealousy", 0m);

        if (ignite)
        {
            state.AddFact("theme-ignited", Args(("theme", "stag-vixen"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)), 30);
        }

        if (igniteCuckold)
        {
            state.AddFact("theme-ignited", Args(("theme", "threesome-exclusion"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)), 31);
        }

        if (disclosure)
        {
            state.AddFact("encouragement-known", Args(("a", Husband), ("b", Wife)), 30);
        }

        if (accepted)
        {
            state.AddFact("accepted", Args(("a", Husband), ("b", Wife)), 30);
        }

        if (encounter)
        {
            state.AddFact("intimacy-step", Args(("a", Wife), ("b", Other), ("code", "1c"), ("scene", 1m)), 40);
        }

        if (proposed)
        {
            state.AddFact("facilitated", Args(("a", Husband), ("b", "wife"), ("what", "ask-her"), ("mode", "asked")), 40);
        }

        if (joined)
        {
            state.AddFact("no-exclusion", Args(("a", Husband), ("b", Wife)), 60);
        }

        if (offerAnswered)
        {
            // D-156: the couple's proposition, answered and accepted - the other man's own decision.
            state.AddFact(
                "offer-answered",
                Args(("a", Other), ("b", Wife), ("c", Husband), ("answer", "accepted")),
                50);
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

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    /// <summary>The three-cast scripted state the spark proofs read (all three present, the marriage dyad's love set).</summary>
    private static FakeCelState Cast(decimal compersion, decimal encouragement, decimal jealousy)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Other, Husband })
        {
            state.SetPresence(agent, "living-room");
        }

        state.SetDyadDimension(Wife, Husband, "love", 60m);
        state.SetAgentDimension(Wife, "disposition.receptivity", 60m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "affect.arousal", 40m);
        state.SetAgentDimension(Husband, "disposition.compersion", compersion);
        state.SetAgentDimension(Husband, "disposition.encouragement", encouragement);
        state.SetAgentDimension(Husband, "disposition.jealousy", jealousy);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 60m);
        state.SetAgentDimension(Husband, "disposition.voyeurism", 20m);
        state.SetAgentDimension(Husband, "disposition.humiliation", 10m);
        state.SetAgentDimension(Husband, "affect.tension", 10m);
        return state;
    }

    private static SparkCandidate Spark(string id, string theme, string themeClass, string? condition, string? husband = Husband)
    {
        var storylet = new Storylet(
            new StoryletInitiator("wife", null),
            new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
            [new StoryletRole("wife", "true", true, 0), new StoryletRole("other", "true", true, 1)],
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
            ThemeStage: "spark",
            ThemeCondition: condition);
        return new SparkCandidate(new StoryletEntry(id, 1, storylet), theme, themeClass, condition, true, null, Wife, Other, husband);
    }

    private static ThemeState LiveStag()
        => ThemeState.None with
        {
            Live = [new LiveTheme("stag-vixen", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1)],
        };

    /// <summary>The committed facts of the stag night the selector reads: the ignition marker and the knowledge pair.</summary>
    private static List<Fact> StagFacts(bool encounter, bool proposed = false, bool offerAnswered = true)
    {
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("f-ignite", "theme-ignited", clockMinute: 30, ("theme", "stag-vixen"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
            DramaFixtures.MakeFact("f-known", "encouragement-known", clockMinute: 30, ("a", Husband), ("b", Wife)),
            DramaFixtures.MakeFact("f-accepted", "accepted", clockMinute: 30, ("a", Husband), ("b", Wife)),
        };
        if (encounter)
        {
            facts.Add(DramaFixtures.MakeFact("f-step", "intimacy-step", clockMinute: 40, ("a", Wife), ("b", Other), ("code", "1c"), ("scene", 1m)));
        }

        if (proposed)
        {
            facts.Add(DramaFixtures.MakeFact("f-asked", "facilitated", clockMinute: 35, ("a", Husband), ("b", "wife"), ("what", "ask-her"), ("mode", "asked")));
        }

        // D-156 (2026-12-01): the modes are the other man's to accept. The selection proofs describe the state AFTER the
        // couple put it to him and he said yes; the offer's own gating is proved in StagOfferTests with this flag off.
        if (offerAnswered)
        {
            facts.Add(DramaFixtures.MakeFact(
                "f-offer",
                "offer-answered",
                clockMinute: 45,
                ("a", Other), ("b", Wife), ("c", Husband), ("answer", "accepted")));
        }

        return facts;
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        IReadOnlyList<Fact> facts,
        int step,
        decimal husbandTension = 10m,
        decimal husbandCompersion = 65m,
        decimal husbandVoyeurism = 20m)
    {
        var agents = new List<AgentRuntime>
        {
            With(DramaFixtures.Agent(Wife, "wife", arousal: 40m), ("affect.thrill", 60m), ("affect.guilt", 20m), ("disposition.receptivity", 60m), ("disposition.assertiveness", 50m), ("need.novelty", 50m)),
            With(DramaFixtures.Agent(Other, "other"), ("affect.arousal", 50m), ("affect.thrill", 40m), ("drive.pursuit", 60m)),
            With(
                DramaFixtures.Agent(Husband, "husband"),
                ("disposition.compersion", husbandCompersion),
                ("disposition.encouragement", 60m),
                ("disposition.voyeurism", husbandVoyeurism),
                ("disposition.humiliation", 10m),
                ("disposition.jealousy", 0m),
                ("disposition.attentiveness", 60m),
                ("affect.tension", husbandTension),
                ("affect.confidence", 50m),
                // The retired chain's spark intention reads the husband's novelty (the pack's own theme entries do), so the
                // fixture carries it: a missing dimension is a CEL error, not a low intention.
                ("need.novelty", 50m)),
        };

        var wifeOther = new DyadRuntime(
            Wife,
            Other,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["trust"] = 40m, ["attraction"] = 50m, ["concealment"] = 10m, ["opportunity"] = 50m });
        var marriage = DramaFixtures.Dyad(Wife, Husband);

        var state = DramaFixtures.State(agents: agents, dyads: [wifeOther, marriage], facts: facts, clockMinute: 300, stepIndex: step);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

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
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes));
    }

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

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
        var parsed = CelParser.Parse(expression);
        foreach (var type in FactCalls(parsed))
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
}
