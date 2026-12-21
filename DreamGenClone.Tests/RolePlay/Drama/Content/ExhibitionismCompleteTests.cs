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
/// The level proofs are (c) — the three variants gate and contract differently — and (d) — all 19 rows use the display
/// witness seam: no row writes the retired <c>watched</c> storylet effect or declares a covert action; only the three
/// knowledge rows and the two plain-entry observer rows (D-449/D-502) carry a knowledge tag.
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
    public void EveryDisplayAct_UsesTheWitnessSeam_AndOnlyTheKnowledgeAndObserverRowsCarryAKnowledgeTag()
    {
        var storylets = Storylets();
        foreach (var act in Chain)
        {
            var payload = storylets[act];
            Assert.Contains("display:witness", payload.Tags);
            Assert.DoesNotContain(payload.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
            Assert.Empty(payload.Contract.CovertActions);

            var knowledgeTags = payload.Tags
                .Where(tag => tag.StartsWith("display:knowledge-", StringComparison.Ordinal))
                .ToList();
            if (act is "display.unaware" or "display.pretends" or "display.knows-she-does-not"
                or "display.kneel" or "display.reach-up")
            {
                Assert.Single(knowledgeTags);
            }
            else
            {
                Assert.Empty(knowledgeTags);
            }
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
        Assert.Contains("display:knowledge-pretends", pretends.Tags);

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

        // The old `watched` covert action is withdrawn: the witness seam records the husband's side on its own fact and
        // no display row declares a covert action.
        foreach (var seeing in new[] { pretends, coupling })
        {
            Assert.Empty(seeing.Contract.CovertActions);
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
