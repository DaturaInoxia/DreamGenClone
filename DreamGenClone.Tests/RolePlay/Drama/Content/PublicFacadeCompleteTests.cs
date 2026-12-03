using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// UNDER HIS NOSE, COMPLETE (2026-11-23; THEME-MODEL §2 #2 and §2b). Theme 2's definition of done, as four deterministic
/// proofs (a rendered sweep is the operator's job):
/// <list type="number">
/// <item><b>The cast ignites it.</b> The spark formula is the model's nerve/thrill/danger × presence-without-attention, and
/// a present-but-inattentive husband ignites it where an attentive one does not on the same beat and roll; once live, the
/// reservation hands the beat to <c>publicfacade.under-cover</c>. The attentive husband produces no facade act.</item>
/// <item><b>The tableau happens in the party's arenas.</b> <c>world.at-the-table</c> is gated on the arena model's
/// <c>gathered</c> fact (not the retired <c>world.gather</c> engine), so the concealed act is reachable at the table in a
/// default night; and the adjacent-space chain (slip-aside → composed-return → <c>facade-held</c>) is reachable through the
/// arena movements and the gather-back.</item>
/// <item><b>The knowledge variants.</b> (i) unaware is the default; (ii) <c>hides-knows</c> opens the pretends variant (he
/// sees, gives no sign; <c>watched</c> is written); (iii) <c>knows-she-does-not</c> opens the coupling variant, whose
/// contract forbids any line that tells her. Each variant writes <c>facade-seen</c>, and the composure closes all three.</item>
/// <item><b>The discovery branch.</b> A notice closes the unaware acts (the act-level gate) but does NOT refuse the spark or
/// the arc: <c>ThemeArc.Past</c> maps the family past a discovery or a confrontation, never a suspicion, and the discovery
/// family's evidence/question beats become reachable. Once he has openly discovered, the variants close too.</item>
/// </list>
/// </summary>
public sealed class PublicFacadeCompleteTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    // ── 1. the cast ignites it, and the two casts differ ─────────────────────────────────────────────────────────────

    [Fact]
    public void APresentButInattentiveHusband_IgnitesTheFacadeAndTheReservationProducesItsAct_AnAttentiveOneDoesNot()
    {
        var pool = new List<StoryletEntry>
        {
            Storylet("theme.public-facade.spark"),
            Storylet("publicfacade.under-cover"),
            Storylet("wife.socialize"),
        };

        // Same beat, same seed, same cast numbers: ONLY the husband's attentiveness differs (10 = present but inattentive,
        // 90 = attentive). Find the step whose roll separates the two products.
        SparkIgnition? inattentive = null;
        SparkIgnition? attentive = null;
        var separatedAt = 0;
        for (var step = 1; step <= 120 && inattentive is null; step++)
        {
            var low = Select(pool, husbandAttentiveness: 10m, ThemeState.None, step, []);
            var high = Select(pool, husbandAttentiveness: 90m, ThemeState.None, step, []);
            var lowSpark = low.Result?.Ignition?.Sparks.SingleOrDefault(spark => spark.Theme == "public-facade");
            var highSpark = high.Result?.Ignition?.Sparks.SingleOrDefault(spark => spark.Theme == "public-facade");
            if (lowSpark is { Caught: true, Blocked: null } && highSpark is { Caught: false })
            {
                inattentive = lowSpark;
                attentive = highSpark;
                separatedAt = step;
            }
        }

        Assert.NotNull(inattentive);
        Assert.NotNull(attentive);
        Assert.Equal("public-facade", inattentive!.Theme);
        Assert.True(inattentive.Probability > attentive!.Probability, "the inattentive husband's product must be the larger");
        Assert.True(
            inattentive.Roll < inattentive.Probability && attentive.Roll >= attentive.Probability,
            $"beat {separatedAt}: the same roll must sit between the two probabilities");
        // The journal names the limiting side honestly: with these cast numbers her nerve/thrill/danger score (0.58) is
        // the smaller half, and his attention is what the formula multiplies it by.
        Assert.Equal("wife", inattentive.Dominant);

        // The ACT gate is deterministic as well: the unaware variant reads the husband's attention. The same state is
        // eligible for the present-but-inattentive husband and ineligible for the attentive one, so no lucky roll can hand
        // an attentive husband the act. (The attentive man who has already SEEN is the knowledge variants' case, not this
        // one.)
        var unawareAct = Storylets()["publicfacade.under-cover"];
        Assert.True(Evaluate(unawareAct.Preconditions, PublicFacadeState()));
        var attentiveState = PublicFacadeState();
        attentiveState.SetAgentDimension(Ken, "disposition.attentiveness", 90m);
        Assert.False(
            Evaluate(unawareAct.Preconditions, attentiveState),
            "an attentive husband's attention is not elsewhere: the unaware act must close");

        // Once the theme is live, the act reservation is what turns the ignition into a facade ACT: with the same state and
        // the same inattentive husband, the selector returns publicfacade.under-cover and journals the reservation honoured.
        var live = ThemeState.None with
        {
            Live = [new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1)],
        };
        // The spark itself must be in the pool for the ignition pass to run at all (it returns no reservation when the
        // pool has no chain entry); it is already live, so it is blocked `already-live` and the reservation is free to
        // hand the beat to the act.
        var acted = Select(
            [Storylet("theme.public-facade.spark"), Storylet("publicfacade.under-cover"), Storylet("wife.socialize")],
            husbandAttentiveness: 10m,
            live,
            2,
            [IgnitionFact(step: 1)]);
        Assert.True(
            acted.Result is not null,
            "no act selected: " + string.Join(
                "; ",
                acted.Report.Candidates.Select(candidate =>
                    $"{candidate.StoryletId} eligible={candidate.Eligible} failed=[{string.Join(",", candidate.Failed)}] "
                    + $"interest={candidate.Interest} salience={candidate.Salience}")));
        Assert.Equal("publicfacade.under-cover", acted.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, acted.Result.Ignition!.Reservation!.Decision);

        // A husband who NOTICES moves the night to discovery: the same unaware act is no longer eligible, while the
        // discovery branch's evidence beat is — with no discovery theme live, because discovery is the branch now.
        var noticed = PublicFacadeState();
        noticed.AddFact("noticed", Args(("a", Ken), ("b", Becky)), clockMinute: 50);
        Assert.False(Evaluate(Storylets()["publicfacade.under-cover"].Preconditions, noticed));
        var discover = PublicFacadeState();
        discover.AddFact("noticed", Args(("a", Ken), ("b", Becky)), clockMinute: 50);
        Assert.True(Evaluate(Storylets()["discovery.evidence-appears"].Preconditions, discover));
    }

    // ── 2. the party's arenas ────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheTableau_RunsInsideTheArenaModel_AndTheConcealedActIsReachableAtTheTable()
    {
        var storylets = Storylets();

        // The tableau beat reads the state the arena arrival writes, not the ordered evening's scene-beat — and, since
        // TABLEAU-REACH (2026-11-23), it is not clock-gated at all: a party night has a table at 00:30.
        var table = storylets["world.at-the-table"];
        Assert.Contains("fact('gathered'", table.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("world.gather", table.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("world.clock.minute", table.Preconditions, StringComparison.Ordinal);
        Assert.Equal("table", table.RequiresSurface);

        var state = PublicFacadeState();
        state.ClockMinute = 30;   // 00:30 — the old clock floor was 01:00; the gate is the room now, not the hour
        Assert.False(Evaluate(table.Preconditions, state), "without the arena gather there is no tableau");

        state.AddFact("gathered", Args(("a", Becky), ("b", Dean), ("c", Ken)), clockMinute: 110);
        Assert.True(Evaluate(table.Preconditions, state), "the arena gather makes the tableau eligible");

        // The tableau commits `at-table`; with no concealment and no cover fact, that fact alone is the concealed act's
        // physical gate — the tableau happens in the party's arena, so the concealed tableau happens there too.
        var atTable = PublicFacadeState(concealment: 0m);
        atTable.AddFact("gathered", Args(("a", Becky), ("b", Dean), ("c", Ken)), clockMinute: 110);
        atTable.AddFact("at-table", Args(("a", Becky), ("b", Dean), ("c", Ken)), clockMinute: 120);
        Assert.True(Evaluate(storylets["publicfacade.under-cover"].Preconditions, atTable));

        // The adjacent-space mode needs a separation the arena movements actually create (she is in the garden, the other
        // man follows her there, the husband is still in the living room), and the gather-back restores the pair so the
        // composed return can close it.
        var slip = storylets["publicfacade.slip-aside"];
        var returned = storylets["publicfacade.composed-return"];
        var scattered = PublicFacadeState();
        scattered.SetPresence(Becky, "garden");
        scattered.SetPresence(Dean, "garden");
        scattered.SetPresence(Ken, "living-room");
        scattered.SetLocationPrivacy(Becky, 80m);
        Assert.True(Evaluate(slip.Preconditions, scattered), "the garden separation is the adjacent-space gate");

        // The gather-back brings all three to the living room; the slip's fact is the return's other half.
        var back = PublicFacadeState();
        back.AddFact("facade-stepped-aside", Args(("a", Becky), ("b", Dean), ("where", "the garden")), clockMinute: 55);
        Assert.True(Evaluate(returned.Preconditions, back), "the composed return fires once the pair are back together");
        Assert.Contains(
            returned.Effects,
            effect => effect.Contains("fact('facade-held'", StringComparison.Ordinal));
    }

    // ── 3. the three knowledge variants ─────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheThreeKnowledgeVariants_EachChangeWhatTheConcealedActsMayDo_AndOnlyTheSeeingOnesWriteWatched()
    {
        var storylets = Storylets();
        var unaware = storylets["publicfacade.under-cover"];
        var pretends = storylets["publicfacade.pretends"];
        var coupling = storylets["publicfacade.knows-she-does-not"];
        var composure = storylets["publicfacade.composure"];

        // (i) the default: he is present and unaware. The unaware act is eligible; both variants are not.
        var ignorant = PublicFacadeState();
        Assert.True(Evaluate(unaware.Preconditions, ignorant));
        Assert.False(Evaluate(pretends.Preconditions, ignorant));
        Assert.False(Evaluate(coupling.Preconditions, ignorant));

        // (ii) pretends not to know: he has seen it and hides the knowing. The unaware act closes, the pretends variant
        // opens; it writes `watched` (Covert: he sees, she never perceives it) and the `facade-seen` act record.
        var pretending = PublicFacadeState();
        pretending.AddFact("hides-knows", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        pretending.AddFact("evidence-found", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        Assert.False(Evaluate(unaware.Preconditions, pretending), "the unaware act closes once he knows");
        Assert.True(Evaluate(pretends.Preconditions, pretending));
        Assert.False(Evaluate(coupling.Preconditions, pretending));
        Assert.Contains(pretends.Contract.MustNot, clause => clause.Contains("the husband giving any sign that he saw", StringComparison.Ordinal));
        Assert.Contains(pretends.Contract.MustInclude, clause => clause.Contains("gives no sign", StringComparison.OrdinalIgnoreCase));
        var pretendsWatched = Assert.Single(
            pretends.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
        Assert.Contains("channel: 'Covert'", pretendsWatched, StringComparison.Ordinal);
        Assert.Contains(pretends.Contract.CovertActions, action => action.ActorRole == "husband");

        // The composure closes the pretending register too.
        var pretendingClosed = PublicFacadeState();
        pretendingClosed.AddFact("hides-knows", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        pretendingClosed.AddFact("facade-seen", Args(("a", Becky), ("b", Dean), ("how", "under the table")), clockMinute: 45);
        Assert.True(Evaluate(composure.Preconditions, pretendingClosed));

        // (iii) knows and she does not know he knows: the coupling fact opens the third variant; the contract must forbid
        // any line that tells her, and she must not be a perceiver of `watched`.
        var coupled = PublicFacadeState();
        coupled.AddFact("knows-she-does-not", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        Assert.False(Evaluate(unaware.Preconditions, coupled));
        Assert.False(Evaluate(pretends.Preconditions, coupled));
        Assert.True(Evaluate(coupling.Preconditions, coupled));
        Assert.Contains(
            coupling.Contract.MustNot,
            clause => clause.Contains("any line that tells her he is watching or that he knows", StringComparison.Ordinal));
        Assert.Contains(
            coupling.Contract.MustNot,
            clause => clause.Contains("her behaving as though she knows she has an audience", StringComparison.Ordinal));
        Assert.Contains(coupling.Contract.CovertActions, action => action.ActorRole == "husband");
        Assert.DoesNotContain(coupling.Contract.CovertActions, action => action.ActorRole == "wife");
        var couplingWatched = Assert.Single(
            coupling.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
        Assert.Contains("channel: 'Covert'", couplingWatched, StringComparison.Ordinal);

        // The composure closes the coupling register as well.
        var coupledClosed = PublicFacadeState();
        coupledClosed.AddFact("knows-she-does-not", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        coupledClosed.AddFact("facade-seen", Args(("a", Becky), ("b", Dean), ("how", "under the table")), clockMinute: 45);
        Assert.True(Evaluate(composure.Preconditions, coupledClosed));

        // Only the two seeing variants write `watched`; the unaware acts never do.
        Assert.DoesNotContain(unaware.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
    }

    // ── 4. the discovery branch ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ANoticeClosesTheUnawareActs_ButDoesNotRefuseTheSparkOrTheArc_AndDiscoveryBecomesReachable()
    {
        var storylets = Storylets();

        // A bare notice: every unaware act is ineligible (the act-level gate), including the composure.
        var noticed = PublicFacadeState();
        noticed.AddFact("noticed", Args(("a", Ken), ("b", Becky)), clockMinute: 50);
        foreach (var id in new[]
        {
            "publicfacade.under-cover",
            "publicfacade.slip-aside",
            "publicfacade.composed-return",
            "publicfacade.display-unseen",
            "publicfacade.composure",
            // EROTIC-ARC PHASE 3 (2026-12-02): the unaware acts' opposed registers carry the same unaware-husband gate, so
            // a notice closes them exactly as it closes the base rows.
            "publicfacade.under-cover.composed",
            "publicfacade.under-cover.shaken",
            "publicfacade.display-unseen.composed",
            "publicfacade.display-unseen.shaken",
        })
        {
            Assert.False(Evaluate(storylets[id].Preconditions, noticed), $"{id} must be ineligible after a notice");
        }

        // ... but the SPARK is not gated on the husband's knowledge: its preconditions are presence and her state, and a
        // notice is not one of its gates. This is the "gate at the act, not the spark" rule.
        Assert.True(Evaluate(storylets["theme.public-facade.spark"].Preconditions, noticed));

        // The ARC is not past for a suspicion either: only a discovery or a confrontation releases the family. So a single
        // notice cannot refuse the theme outright for the night.
        var suspicion = Arc("arc.discovery", ("suspicion", "fact:suspicion"));
        var discovery = Arc("arc.discovery", ("discovery", "fact:discovered"));
        Assert.False(ThemeArc.Past("public-facade", [suspicion]));
        Assert.Null(ThemeArc.IgnitionBlock("public-facade", [suspicion], Ken, noticed));
        Assert.True(ThemeArc.Past("public-facade", [discovery]));

        // The discovery side owns the investigation once he has noticed: the evidence beat accepts the notice (or a held
        // facade) and the question follows the evidence, with no discovery theme live — it is the branch, not a theme.
        var investigating = PublicFacadeState();
        investigating.AddFact("noticed", Args(("a", Ken), ("b", Becky)), clockMinute: 50);
        Assert.True(Evaluate(storylets["discovery.evidence-appears"].Preconditions, investigating));
        investigating.AddFact("evidence-found", Args(("a", Ken), ("b", Becky)), clockMinute: 60);
        Assert.True(Evaluate(storylets["discovery.the-question"].Preconditions, investigating));

        // An OPEN discovery closes the knowledge variants too: once it is said out loud the concealment is over.
        var open = PublicFacadeState();
        open.AddFact("hides-knows", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        open.AddFact("discovered", Args(("a", Ken), ("b", Becky)), clockMinute: 60);
        Assert.False(Evaluate(storylets["publicfacade.pretends"].Preconditions, open));
        Assert.False(Evaluate(storylets["publicfacade.composure"].Preconditions, open));
        var openCoupling = PublicFacadeState();
        openCoupling.AddFact("knows-she-does-not", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        openCoupling.AddFact("discovered", Args(("a", Ken), ("b", Becky)), clockMinute: 60);
        Assert.False(Evaluate(storylets["publicfacade.knows-she-does-not"].Preconditions, openCoupling));
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// One selection run over the real pack's storylets. The wife can carry a facade (boundaryFirmness/thrill/risk
    /// tolerance), the other man is present, and ONLY the husband's attentiveness changes between the two casts.
    /// </summary>
    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        decimal husbandAttentiveness,
        ThemeState themes,
        int step,
        IReadOnlyList<Fact> extraFacts)
    {
        var agents = new List<AgentRuntime>
        {
            With(
                DramaFixtures.Agent(Becky, "wife", arousal: 60m),
                ("disposition.boundaryFirmness", 40m),
                ("affect.thrill", 60m),
                ("disposition.riskTolerance", 50m),
                ("disposition.exhibitionism", 40m),
                ("disposition.receptivity", 40m),
                ("affect.confidence", 50m)),
            With(DramaFixtures.Agent(Dean, "other"), ("affect.arousal", 40m)),
            With(
                DramaFixtures.Agent(Ken, "husband", control: AgentControl.Operator),
                ("disposition.attentiveness", husbandAttentiveness),
                ("affect.tension", 10m)),
        };
        var dyad = new DyadRuntime(
            Becky,
            Dean,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 60m,
                ["concealment"] = 30m,
            });
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact(
                "at-table-1", "at-table", clockMinute: 120, ("a", Becky), ("b", Dean), ("c", Ken)),
            DramaFixtures.MakeFact(
                "gathered-1", "gathered", clockMinute: 110, ("a", Becky), ("b", Dean), ("c", Ken)),
        };
        facts.AddRange(extraFacts);

        var state = DramaFixtures.State(agents: agents, dyads: [dyad], facts: facts, clockMinute: 120);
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
            new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes,
            Arcs: null));
    }

    private static Fact IgnitionFact(int step)
        => DramaFixtures.MakeFact(
            "ignited-" + step,
            "theme-ignited",
            clockMinute: 120,
            ("theme", "public-facade"),
            ("slot", "dominant"),
            ("class", "scene-transforming"),
            ("step", (decimal)step));

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static FakeCelState PublicFacadeState(decimal concealment = 30m)
    {
        var state = new FakeCelState();
        state.SetPresence(Becky, "living-room");
        state.SetPresence(Dean, "living-room");
        state.SetPresence(Ken, "living-room");
        state.SetLocationPrivacy(Becky, 20m);
        state.ClockMinute = 80;
        state.SetSession("scene.number", 0m);
        state.SetAgentDimension(Becky, "affect.arousal", 40m);
        state.SetAgentDimension(Becky, "affect.thrill", 30m);
        state.SetAgentDimension(Becky, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Becky, "disposition.receptivity", 24m);
        state.SetAgentDimension(Becky, "need.novelty", 45m);
        state.SetAgentDimension(Becky, "affect.confidence", 50m);
        state.SetAgentDimension(Becky, "affect.guilt", 20m);
        state.SetAgentDimension(Becky, "need.attention", 50m);
        state.SetAgentDimension(Ken, "affect.tension", 15m);
        // The model's husband component: the unaware variant is the man whose attention is elsewhere.
        state.SetAgentDimension(Ken, "disposition.attentiveness", 20m);
        state.SetDyadDimension(Becky, Dean, "concealment", concealment);
        state.AddFact(
            "theme-ignited",
            Args(("theme", "public-facade"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
            clockMinute: 30);
        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Becky,
            ["other"] = Dean,
            ["husband"] = Ken,
        };
        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static ArcInstance Arc(string recognizerId, params (string Id, string FactId)[] milestones)
    {
        var recorded = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var milestone in milestones)
        {
            recorded[milestone.Id] = milestone.FactId;
        }

        return new ArcInstance(
            "arc:" + recognizerId,
            recognizerId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            1,
            recorded,
            null);
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.Storylet && entry.Payload is Storylet payload)
            {
                storylets[entry.EntryId] = payload;
            }
        }

        return storylets;
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
