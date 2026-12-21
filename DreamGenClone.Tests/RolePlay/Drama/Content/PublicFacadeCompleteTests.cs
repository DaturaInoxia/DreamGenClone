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
            Themes: themes));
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
