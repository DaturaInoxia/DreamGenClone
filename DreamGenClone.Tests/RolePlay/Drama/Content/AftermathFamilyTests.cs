using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// EROTIC-ARC PHASE 2 (2026-12-02, EROTIC-ARC-PLAN.md §4 Phase 2): THE AFTERMATH HAS ITS OWN BEATS.
/// <para>
/// The gap the family closes (the plan's Gap C): a night ended AT the act — the ladder crossed, the finish closed the
/// encounter, and nothing afterwards changed the marriage. The four generated rows are the post-crossing family: he is
/// glad for her (<c>after.glad</c>), he regrets it (<c>after.regret</c>), she justifies it to herself
/// (<c>after.justifies</c>), and the new terms of the marriage (<c>after.terms</c>). Each requires a LANDED crossing (a
/// refused beat writes no <c>intimacy-step</c>, D-122 4) and writes one <c>aftermath{kind}</c> record.
/// </para>
/// <para>
/// The husband-POV half (EROTIC-ARC-PLAN §11): the scene prompt forbids interiority and the crossing <c>act.*</c> beats do
/// not render him, so his side of the night can only be rendered afterwards. The three husband beats therefore bind him
/// as a RENDERING role; the other man is bound (the crossing fact names him) but never rendered; and
/// <c>after.justifies</c> is hers alone, so it binds no husband at all.
/// </para>
/// </summary>
public sealed class AftermathFamilyTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>The family, with the <c>aftermath.kind</c> each row writes.</summary>
    private static readonly (string Id, string Kind)[] Family =
    [
        ("after.glad", "glad"),
        ("after.regret", "regret"),
        ("after.justifies", "justified"),
        ("after.terms", "terms"),
    ];

    /// <summary>The three rows that render the husband: his side of the night, on the page.</summary>
    private static readonly string[] HusbandBeats = ["after.glad", "after.regret", "after.terms"];

    [Fact]
    public void TheFourAftermathBeats_Exist_AsTheFamilysOwnRows()
    {
        Assert.Equal(4, Family.Length);

        foreach (var (id, _) in Family)
        {
            var beat = Storylet(id);

            // The family's own tags: the aftermath tag and the need it serves (the couple's time).
            Assert.Contains("aftermath", beat.Tags, StringComparer.Ordinal);
            Assert.Contains("agenda:couple-time", beat.Tags, StringComparer.Ordinal);

            // Modest band, steady tempo, and the aftermath is not a decided check: it writes its record on the page.
            Assert.Equal(1, beat.IntensityBand.Min);
            Assert.Equal(3, beat.IntensityBand.Max);
            Assert.Equal("tempo.steady", beat.Tempo);
            Assert.Empty(beat.Checks);

            // One must-include, and it names the aftermath (the house style of BetrayalGravity.JustificationClause).
            Assert.Single(beat.Contract.MustInclude);
            Assert.False(string.IsNullOrWhiteSpace(beat.Contract.MustInclude[0]));
            Assert.False(string.IsNullOrWhiteSpace(beat.Contract.StopCondition));
            Assert.NotEmpty(beat.Contract.MustNot);
        }

        // The family's own direction: the husband's three beats start from him; hers starts from her.
        foreach (var id in HusbandBeats)
        {
            Assert.Equal("husband", Storylet(id).Initiator.Role);
        }

        Assert.Equal("wife", Storylet("after.justifies").Initiator.Role);
    }

    [Fact]
    public void TheFamilysTwoFacts_AreDeclaredInThePack()
    {
        var aftermath = FactType("aftermath");
        Assert.Equal(FactCategory.LoadBearing, aftermath.Category);
        Assert.Equal(FactObservability.Observable, aftermath.Observability);
        Assert.Equal(OutcomeClass.Perception, aftermath.OutcomeClass);
        Assert.Equal(["a", "b", "kind"], aftermath.Args.Select(arg => arg.Name));

        var a = Assert.Single(aftermath.Args, arg => arg.Name == "a");
        Assert.Equal(FactArgType.Agent, a.Type);
        Assert.True(a.Required, "the aftermath is always the wife's record");

        // `b` is the husband and it is OPTIONAL: the wife-only `after.justifies` row writes the record without him.
        var b = Assert.Single(aftermath.Args, arg => arg.Name == "b");
        Assert.Equal(FactArgType.Agent, b.Type);
        Assert.False(b.Required, "the record is hers alone on the beat where she justifies it to herself");

        var kind = Assert.Single(aftermath.Args, arg => arg.Name == "kind");
        Assert.Equal(FactArgType.Text, kind.Type);
        Assert.True(kind.Required);

        var terms = FactType("marriage-terms");
        Assert.Equal(FactCategory.LoadBearing, terms.Category);
        Assert.Equal(FactObservability.Observable, terms.Observability);
        Assert.Equal(OutcomeClass.Commitment, terms.OutcomeClass);
        Assert.Equal(["a", "b", "what"], terms.Args.Select(arg => arg.Name));
    }

    [Fact]
    public void EachBeat_WritesItsOwnAftermathKind_AndIsOneShot()
    {
        foreach (var (id, kind) in Family)
        {
            var beat = Storylet(id);

            // The record the family exists to write: ONE fact, on the Private channel, with this row's kind.
            Assert.Contains(
                beat.Effects,
                effect => effect.Contains(
                    "fact('aftermath', {a: wife" + (id == "after.justifies" ? string.Empty : ", b: husband")
                        + ", kind: '" + kind + "'}",
                    StringComparison.Ordinal));

            // One showing of this aftermath per session: the guard reads the same kind back.
            Assert.Contains(
                "not exists(fact('aftermath', {a: wife, kind: '" + kind + "'}))",
                beat.Preconditions,
                StringComparison.Ordinal);
        }

        // The terms beat also writes the permission fact a later night may read.
        Assert.Contains(
            Storylet("after.terms").Effects,
            effect => effect.Contains("fact('marriage-terms', {a: wife, b: husband, what:", StringComparison.Ordinal));
    }

    [Fact]
    public void TheThreeHusbandBeats_BindHimAsARenderingRole_TheOtherManNeverRenders()
    {
        foreach (var id in HusbandBeats)
        {
            var beat = Storylet(id);

            var husband = Assert.Single(beat.Roles, role => role.Name == "husband");
            Assert.True(husband.Renders, id + " must render the husband: his side of the night is the point (§11)");

            var wife = Assert.Single(beat.Roles, role => role.Name == "wife");
            Assert.True(wife.Renders, id + " must render the wife");

            // The other man is bound (the landing fact names him) and is never a position: no interiority, no rendering.
            var other = Assert.Single(beat.Roles, role => role.Name == "other");
            Assert.False(other.Renders, id + " must not render the other man");

            // The couple are together, so the rendered husband is where the beat is; the other man is deliberately kept
            // out of the room (the engine's apart-role rule exempts him from placement).
            Assert.Contains("present(husband)", beat.Preconditions, StringComparison.Ordinal);
            Assert.Contains("together(husband, wife)", beat.Preconditions, StringComparison.Ordinal);
            Assert.Contains("not together(other, wife)", beat.Preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("present(other)", beat.Preconditions, StringComparison.Ordinal);
        }

        // Her justification is her interior: no husband in the beat at all.
        Assert.DoesNotContain(Storylet("after.justifies").Roles, role => role.Name == "husband");
    }

    /// <summary>
    /// The plan's own gate: "the family is eligible only after a crossing". No committed <c>intimacy-step</c>, no
    /// aftermath — the gate is the landed record, not the scene or the theme.
    /// </summary>
    [Fact]
    public void BeforeAnyLandedCrossing_NoAftermathIsEligible()
    {
        foreach (var (id, _) in Family)
        {
            var state = StateFor(id, crossing: false);

            Assert.False(Evaluate(Storylet(id).Preconditions, state, BindingsFor(id)), id + " must wait for a landed crossing");
        }
    }

    /// <summary>With a landing and its own condition, each row is eligible — the family is reachable after the act.</summary>
    [Fact]
    public void WithALandedCrossingAndItsCondition_EachBeatIsEligible()
    {
        foreach (var (id, _) in Family)
        {
            var state = StateFor(id);

            Assert.True(Evaluate(Storylet(id).Preconditions, state, BindingsFor(id)), id + " must be eligible once the crossing landed");
        }
    }

    /// <summary>
    /// Glad and regret are the complement of one another on his own numbers: <c>compersion &gt;= humiliation</c> versus
    /// <c>humiliation &gt; compersion</c>. One state can satisfy only one of them, so a night cannot be glad AND regretful.
    /// </summary>
    [Fact]
    public void GladAndRegret_AreMutuallyExclusiveOnTheSameState()
    {
        // Glad: his compersion leads.
        var gladState = StateFor("after.glad");
        Assert.True(Evaluate(Storylet("after.glad").Preconditions, gladState, BindingsFor("after.glad")));
        Assert.False(Evaluate(Storylet("after.regret").Preconditions, gladState, BindingsFor("after.regret")));

        // Regret: his humiliation leads.
        var regretState = StateFor("after.regret");
        Assert.False(Evaluate(Storylet("after.glad").Preconditions, regretState, BindingsFor("after.glad")));
        Assert.True(Evaluate(Storylet("after.regret").Preconditions, regretState, BindingsFor("after.regret")));

        // The boundary itself: equality is GLAD (compersion >= humiliation), never both.
        var equalState = StateFor("after.glad", compersion: 55m, humiliation: 55m);
        Assert.True(Evaluate(Storylet("after.glad").Preconditions, equalState, BindingsFor("after.glad")));
        Assert.False(Evaluate(Storylet("after.regret").Preconditions, equalState, BindingsFor("after.regret")));
    }

    /// <summary>Once its own kind is recorded, a row stays out — the family is one aftermath per kind, not a loop.</summary>
    [Fact]
    public void AfterItsKindIsRecorded_TheRowIsSpent()
    {
        foreach (var (id, kind) in Family)
        {
            var state = StateFor(id, aftermathKind: kind);

            Assert.False(
                Evaluate(Storylet(id).Preconditions, state, BindingsFor(id)),
                id + " must not repeat after its own aftermath was written");
        }
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02, §8's downstream read): her justification reads WHICH register the pivotal act took.
    /// A hesitant register (she did it and hated herself a little) brings her own reason back at guilt 25; without that
    /// register — or with a hungry / performative one — the family's original 40 bar stands.
    /// </summary>
    [Fact]
    public void HerJustification_ReadsTheHesitantRegister()
    {
        // Guilt 30 with no register: the original bar holds, so the beat is out.
        var noRegister = StateFor("after.justifies", wifeGuilt: 30m);
        Assert.False(Evaluate(Storylet("after.justifies").Preconditions, noRegister, BindingsFor("after.justifies")));

        // The hesitant register is the reason nearer the surface: guilt 30 is enough.
        var hesitant = StateFor("after.justifies", wifeGuilt: 30m, register: "hesitant");
        Assert.True(Evaluate(Storylet("after.justifies").Preconditions, hesitant, BindingsFor("after.justifies")));

        // It is the REGISTER that matters: another register does not open the lower bar.
        var hungry = StateFor("after.justifies", wifeGuilt: 30m, register: "hungry");
        Assert.False(Evaluate(Storylet("after.justifies").Preconditions, hungry, BindingsFor("after.justifies")));

        // Above the original bar the register is irrelevant (no regression of the Phase 2 gate).
        var highGuilt = StateFor("after.justifies", wifeGuilt: 55m, register: "performative");
        Assert.True(Evaluate(Storylet("after.justifies").Preconditions, highGuilt, BindingsFor("after.justifies")));
    }

    // ── the fixture ────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The state each row needs to be eligible. The three marriage rows have the couple together and the other man out of
    /// the room (the crossing fact still names him); her justification is hers alone, with only the wife on stage. The
    /// husband's numbers default to the row's own band — glad reads compersion above humiliation, regret the reverse — and
    /// every reading can be pinned for a proof.
    /// </summary>
    private static FakeCelState StateFor(
        string entryId,
        bool crossing = true,
        decimal? compersion = null,
        decimal? humiliation = null,
        decimal acceptance = 50m,
        decimal husbandTension = 20m,
        decimal wifeGuilt = 55m,
        decimal wifeConscience = 40m,
        string? aftermathKind = null,
        string? register = null)
    {
        // Regret is the humiliation-leading state; every other row defaults to the compersion-leading one.
        var regretRow = string.Equals(entryId, "after.regret", StringComparison.Ordinal);
        var resolvedCompersion = compersion ?? (regretRow ? 30m : 60m);
        var resolvedHumiliation = humiliation ?? (regretRow ? 70m : 30m);

        var state = new FakeCelState();
        state.SetPresence(Wife, "living-room");
        // The other man is out of the room (he left, or he is elsewhere in the house): the aftermath is the couple's.
        state.SetPresence(Other, "garden");
        state.SetPresence(Husband, "living-room");

        if (crossing)
        {
            state.AddFact(
                "intimacy-step",
                Args(("a", Wife), ("b", Other), ("code", "2b"), ("scene", 1m)),
                60);
        }

        state.SetAgentDimension(Other, "sex.libido", 60m);
        state.SetAgentDimension(Husband, "disposition.compersion", resolvedCompersion);
        state.SetAgentDimension(Husband, "disposition.humiliation", resolvedHumiliation);
        state.SetAgentDimension(Husband, "disposition.acceptance", acceptance);
        state.SetAgentDimension(Husband, "affect.tension", husbandTension);
        state.SetAgentDimension(Husband, "affect.confidence", 50m);
        state.SetAgentDimension(Wife, "affect.guilt", wifeGuilt);
        state.SetAgentDimension(Wife, "disposition.conscience", wifeConscience);
        state.SetDyadDimension(Husband, Wife, "trust", 60m);

        if (aftermathKind is not null)
        {
            state.AddFact(
                "aftermath",
                Args(("a", Wife), ("b", Husband), ("kind", aftermathKind)),
                80);
        }

        if (register is not null)
        {
            // The act-register record a Phase 3 act variant writes.
            state.AddFact(
                "act-register",
                Args(("a", Wife), ("b", Other), ("kind", register)),
                80);
        }

        return state;
    }

    private static SortedDictionary<string, object> BindingsFor(string entryId)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["wife"] = Wife };

        // Her justification binds only the wife; the marriage rows bind the husband and the man it happened with.
        if (entryId != "after.justifies")
        {
            bindings["other"] = Other;
            bindings["husband"] = Husband;
        }

        return bindings;
    }

    private static bool Evaluate(string precondition, FakeCelState state, SortedDictionary<string, object> bindings)
        => (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static Storylet Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static FactType FactType(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        return (FactType)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }
}
