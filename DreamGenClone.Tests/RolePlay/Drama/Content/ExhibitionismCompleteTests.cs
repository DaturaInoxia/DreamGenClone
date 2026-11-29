using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// EXHIBITIONISM COMPLETE (2026-11-23, THEME-MODEL §2b): the entry acts and the plain/deniable/unmistakable chain are
/// reachable end to end from state, and the three knowledge variants (he is unaware; he pretends not to know; he knows and
/// she does not know he knows) each change what the display may do.
/// <para>
/// The level proofs are (c) — the three variants gate and contract differently — and (d) — <c>watched</c> is written only
/// when he saw unseen (the two seeing variants, on the Covert channel with him as the beat's covert actor), never by the
/// unaware variant or the original display acts.
/// </para>
/// </summary>
public sealed class ExhibitionismCompleteTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    private static readonly string[] Chain =
    [
        "display.kneel",
        "display.reach-up",
        "display.down-blouse",
        "display.bend",
        "display.upskirt",
        "display.flash.ass",
        "display.unaware",
        "display.pretends",
        "display.knows-she-does-not",
        "display.flash.tits",
        "display.flash.pussy",
        "display.self-touch",
    ];

    [Fact]
    public void TheEntryActsFireFromStateAndTheChainIsReachableEndToEnd()
    {
        // THE DEFINITION OF DONE, C.2: the first display fires from state alone, and every later act's precondition is
        // satisfiable by facts the earlier acts write. The walk below proves each act eligible in turn and records any act
        // that could not fire; the list is asserted empty.
        var state = BaseState();
        var storylets = Storylets();
        var reached = new List<string>();
        var unreachable = new List<string>();

        foreach (var act in Chain)
        {
            // The two seeing variants need the husband's knowledge state, which the acceptance ladder writes before a
            // display variant can read it. Supplying it is part of "the precondition is satisfiable by state", not a test
            // shortcut: the ladder's own path is proved in HusbandKnowledgeTests.
            if (string.Equals(act, "display.pretends", StringComparison.Ordinal)
                && !state.AllFacts().Any(fact => fact.FactTypeId == "hides-knows"))
            {
                state.AddFact("hides-knows", Args(("a", Ken), ("b", Becky)), clockMinute: 45);
            }

            if (string.Equals(act, "display.knows-she-does-not", StringComparison.Ordinal)
                && !state.AllFacts().Any(fact => fact.FactTypeId == "knows-she-does-not"))
            {
                state.AddFact("knows-she-does-not", Args(("a", Ken), ("b", Becky)), clockMinute: 46);
            }

            // D-115 (2026-11-27): THE NINE CARRY A SIGHTLINE. A display whose aim is the other man is legal when he cannot see
            // it - he is elsewhere, or she is out of his sight. The three knowledge variants keep him present, because they ARE
            // about what he sees. So the walk hides her for the nine and leaves him looking for the three.
            var knowledgeVariant = string.Equals(act, "display.pretends", StringComparison.Ordinal)
                || string.Equals(act, "display.knows-she-does-not", StringComparison.Ordinal)
                || string.Equals(act, "display.unaware", StringComparison.Ordinal);
            if (!knowledgeVariant && !state.AllFacts().Any(fact => fact.FactTypeId == "concealed"))
            {
                state.AddFact("concealed", Args(("agent", Becky), ("cover", "curtain")), clockMinute: 47);
            }

            var payload = storylets[act];
            if (!Evaluate(payload.Preconditions, state))
            {
                unreachable.Add(act);
                continue;
            }

            reached.Add(act);

            // Commit the fact the act writes, exactly as the effects would: this is what the next act in the chain reads.
            state.AddFact(
                "displayed",
                Args(
                    ("a", Becky),
                    ("b", Dean),
                    ("what", act["display.".Length..]),
                    ("deniability", Deniability(payload)),
                    ("aim", Aim(payload))),
                clockMinute: 30 + reached.Count);
        }

        Assert.Empty(unreachable);
        Assert.Equal(Chain.Length, reached.Count);

        // The entry acts read no displayed fact at all; the first deniable act reads the plain fact the entry committed.
        Assert.DoesNotContain("deniability: '", storylets["display.kneel"].Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("deniability: '", storylets["display.reach-up"].Preconditions, StringComparison.Ordinal);
        Assert.Contains("deniability: 'plain'", storylets["display.bend"].Preconditions, StringComparison.Ordinal);
        Assert.Contains("deniability: 'deniable'", storylets["display.flash.tits"].Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryDisplayAct_NamesItsKnowledgeVariant_AndTheUnawareOneWritesNoWatched()
    {
        var storylets = Storylets();
        foreach (var act in Chain)
        {
            var payload = storylets[act];
            var sees = payload.Effects.Any(effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
            if (!sees)
            {
                Assert.DoesNotContain(payload.Contract.MustNot, clause =>
                    clause.Contains("giving any sign", StringComparison.Ordinal));
                continue;
            }

            // LEVEL PROOF (d): watched exists only on the variants where he saw and she did not know it.
            Assert.Contains(act, new[] { "display.pretends", "display.knows-she-does-not" });
            var watched = Assert.Single(
                payload.Effects,
                effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
            Assert.Contains("a: husband", watched, StringComparison.Ordinal);
            Assert.Contains("b: wife", watched, StringComparison.Ordinal);
            Assert.Contains("channel: 'Covert'", watched, StringComparison.Ordinal);
            Assert.Contains(payload.Contract.CovertActions, action => action.ActorRole == "husband");
        }
    }

    [Fact]
    public void TheThreeKnowledgeVariants_EachChangeWhatTheDisplayMayDo()
    {
        var storylets = Storylets();
        var unaware = storylets["display.unaware"];
        var pretends = storylets["display.pretends"];
        var coupling = storylets["display.knows-she-does-not"];

        // Plain entry committed, three present, wife in the band: the ignorant husband is the default.
        var state = BaseState();
        state.AddFact("displayed", Displayed("kneel", "plain", "direct"), clockMinute: 30);

        // (i) unaware: eligible because he is present and absorbed; the contract forbids his seeing the display.
        Assert.True(Evaluate(unaware.Preconditions, state));
        Assert.False(Evaluate(pretends.Preconditions, state));
        Assert.False(Evaluate(coupling.Preconditions, state));
        Assert.Contains(unaware.Contract.MustNot, clause => clause.Contains("the husband seeing the display", StringComparison.Ordinal));

        // (ii) pretends: the exists(hides-knows) fact opens it; he sees and gives no sign.
        var pretendsState = BaseState();
        pretendsState.AddFact("displayed", Displayed("kneel", "plain", "direct"), clockMinute: 30);
        pretendsState.AddFact("hides-knows", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        Assert.True(Evaluate(pretends.Preconditions, pretendsState));
        Assert.Contains(pretends.Contract.MustNot, clause => clause.Contains("the husband giving any sign", StringComparison.Ordinal));
        Assert.Contains(pretends.Contract.MustInclude, clause => clause.Contains("gives no sign", StringComparison.OrdinalIgnoreCase));

        // (iii) knows-she-does-not: the coupling fact opens it; the contract must not tell her, in any line.
        var couplingState = BaseState();
        couplingState.AddFact("displayed", Displayed("kneel", "plain", "direct"), clockMinute: 30);
        couplingState.AddFact("knows-she-does-not", Args(("a", Ken), ("b", Becky)), clockMinute: 40);
        Assert.True(Evaluate(coupling.Preconditions, couplingState));
        Assert.False(Evaluate(pretends.Preconditions, couplingState));
        Assert.Contains(
            coupling.Contract.MustNot,
            clause => clause.Contains("any line that tells her he is watching or that he knows", StringComparison.Ordinal));
        Assert.Contains(
            coupling.Contract.MustNot,
            clause => clause.Contains("her behaving as though she knows she has an audience", StringComparison.Ordinal));

        // She must never be a perceiver of `watched`: the beat's covert action names the husband, and the Covert channel's
        // perceivers are its covert actors.
        foreach (var seeing in new[] { pretends, coupling })
        {
            Assert.Contains(seeing.Contract.CovertActions, action => action.ActorRole == "husband");
            Assert.DoesNotContain(seeing.Contract.CovertActions, action => action.ActorRole == "wife");
        }
    }

    [Fact]
    public void TheUnawareVariant_RequiresHisAttentionToBeElsewhere()
    {
        var unaware = Storylets()["display.unaware"];
        var state = BaseState();
        state.AddFact("displayed", Displayed("kneel", "plain", "direct"), clockMinute: 30);
        Assert.True(Evaluate(unaware.Preconditions, state));

        state.SetAgentDimension(Ken, "disposition.attentiveness", 80m);
        Assert.False(Evaluate(unaware.Preconditions, state), "an attentive husband does not make the display unseen");
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FakeCelState BaseState()
    {
        var state = new FakeCelState();
        state.SetPresence(Becky, "living-room");
        state.SetPresence(Dean, "living-room");
        state.SetPresence(Ken, "living-room");
        state.SetLocationPrivacy(Becky, 60m);
        state.SetDyadDimension(Becky, Dean, "concealment", 0m);
        state.SetAgentDimension(Becky, "disposition.exhibitionism", 70m);
        state.SetAgentDimension(Becky, "affect.thrill", 60m);
        state.SetAgentDimension(Becky, "disposition.selfRegard", 50m);
        state.SetAgentDimension(Ken, "disposition.attentiveness", 20m);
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

    private static SortedDictionary<string, object> Displayed(string what, string deniability, string aim)
        => Args(("a", Becky), ("b", Dean), ("what", what), ("deniability", deniability), ("aim", aim));

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static string Deniability(Storylet payload)
        => Marker(payload, "deniability: '");

    private static string Aim(Storylet payload)
        => Marker(payload, "aim: '");

    private static string Marker(Storylet payload, string marker)
    {
        var effect = Assert.Single(payload.Effects, candidate => candidate.Contains("fact('displayed'", StringComparison.Ordinal));
        var start = effect.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        return effect[start..effect.IndexOf('\'', start)];
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
                     "display.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            storylets[entry.EntryId] = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        return storylets;
    }
}
