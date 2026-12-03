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

    // ── level proof (a): the spark ignites from the cast ───────────────────────────────────────────────────────────

    [Fact]
    public void LevelProofA_TheSparkIgnitesForAProudEncouragingHusband_AndNotForAJealousOne_SameSeedAndWife()
    {
        var formula = SparkFormulas.For("stag-vixen");
        var spark = Spark("theme.stag-vixen.spark", "stag-vixen", "scene-transforming", "Both men are present.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["stag-vixen"] = 1m };

        // The SAME wife in all three casts: the only numbers that change are his.
        var proud = Cast(compersion: 70m, encouragement: 70m, jealousy: 0m);
        var jealous = Cast(compersion: 10m, encouragement: 10m, jealousy: 85m);
        // A husband who is glad of it but does not make it happen: he passes the sanctioned gate (compersion >= 40) and
        // still must not ignite, because the husband's half needs BOTH of the model's terms.
        var passive = Cast(compersion: 55m, encouragement: 0m, jealousy: 20m);

        var proudW = formula.WifeScore(proud, Bindings());
        Assert.Equal(proudW, formula.WifeScore(jealous, Bindings()));
        Assert.Equal(proudW, formula.WifeScore(passive, Bindings()));

        var proudH = formula.HusbandScore(proud, Bindings());
        var jealousH = formula.HusbandScore(jealous, Bindings());
        var passiveH = formula.HusbandScore(passive, Bindings());
        Assert.True(proudH > passiveH, "compersion without encouragement must score lower");
        Assert.True(proudH > jealousH, "the jealous husband must score lower");

        // LEVEL PROOF (a), part 1: a humiliation-free husband at compersion 10 is refused by NAME (the sanctioned gate the
        // model gives this family: compersion >= 40), deterministically, before any roll is considered.
        var refused = ThemeIgnition.Plan([spark], ThemeState.None, jealous, sceneOpen: false, weights, 5, 4242UL);
        Assert.Equal("arc-gate:state:disposition.compersion", refused.Report.Sparks[0].Blocked);
        Assert.Null(refused.Report.IgnitedTheme);

        // LEVEL PROOF (a), part 2: same seed, same wife, same beat — the proud husband catches and the passive one misses
        // on HIS OWN roll. The streams are id-keyed, so the roll cannot be the reason they differ.
        ThemeIgnitionReport? caught = null;
        ThemeIgnitionReport? missed = null;
        for (var beat = 1; beat <= 120; beat++)
        {
            var first = ThemeIgnition.Plan([spark], ThemeState.None, proud, sceneOpen: false, weights, beat, 4242UL);
            if (first.Report.IgnitedTheme is null)
            {
                continue;
            }

            var second = ThemeIgnition.Plan([spark], ThemeState.None, passive, sceneOpen: false, weights, beat, 4242UL);
            if (second.Report.IgnitedTheme is not null)
            {
                continue;
            }

            caught = first.Report;
            missed = second.Report;
            break;
        }

        Assert.NotNull(caught);
        Assert.NotNull(missed);
        var proudLine = caught!.Sparks[0];
        var passiveLine = missed!.Sparks[0];
        Assert.True(proudLine.Caught);
        Assert.False(passiveLine.Caught);
        Assert.Equal(proudLine.Roll, passiveLine.Roll);
        Assert.True(proudLine.Product > passiveLine.Product);
        Assert.True(passiveLine.Roll >= passiveLine.Probability, "the passive cast must have MISSED on its own roll");
        Assert.Equal(ThemeSlot.Dominant, caught.IgnitedSlot);
    }

    // ── level proof (b): the acts are reachable and selected ───────────────────────────────────────────────────────

    [Fact]
    public void LevelProofB_AskHerAndJoins_AreReachableFromState_AndSelectedOnALiveDominantStagTheme()
    {
        var askHer = Act("stag.ask-her");
        var watches = Act("stag.watches");
        var joins = Act("stag.joins");
        var after = Act("stag.after");

        // THE PROPOSAL: the proposal state has no encounter yet (nothing has happened between her and the other man), so
        // the two later modes are ineligible and the proposal is the only stag act that can play.
        var proposeState = GateState(compersion: 60m, encouragement: 60m, voyeurism: 20m, encounter: false);
        Assert.True(Evaluate(askHer.Preconditions, proposeState), "the proposal must be reachable from state");
        Assert.False(Evaluate(joins.Preconditions, proposeState), "the join must not precede the encounter");
        Assert.False(Evaluate(watches.Preconditions, proposeState), "the watch must not precede the encounter");
        Assert.False(Evaluate(after.Preconditions, proposeState), "the after must not precede the night");

        // THE WATCHING MODE: he wants to see it and he is NOT in the joining band (tension above the joining ceiling).
        var watchState = GateState(compersion: 50m, encouragement: 60m, voyeurism: 70m, tension: 40m);
        Assert.True(Evaluate(watches.Preconditions, watchState), "the watching mode must be reachable from state");
        Assert.False(Evaluate(joins.Preconditions, watchState), "a man above the joining ceiling must not join");

        // THE JOINING MODE: the same voyeurism, the joining band met — the two modes are mutually exclusive BY THE GATE.
        var joinState = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, tension: 10m);
        Assert.True(Evaluate(joins.Preconditions, joinState), "the joining mode must be reachable from state");
        Assert.False(Evaluate(watches.Preconditions, joinState), "a man in the joining band must not be given the watch");

        // THE AFTER: it follows a mode fact, and it needs the couple, not the live theme (a joined night has already
        // released the theme through the sanctioned arc's `husband-joins` milestone).
        var afterState = GateState(compersion: 65m, encouragement: 60m, voyeurism: 20m, tension: 10m, joined: true);
        Assert.True(Evaluate(after.Preconditions, afterState), "the after must be reachable once the mode happened");

        // THE SELECTION: the real selector, the real pack's acts, a live dominant stag theme. The reservation hands the
        // beat to the family, and the state picks which of its acts.
        var proposal = Select(
            [Entry("theme.stag-vixen.spark"), Entry("stag.ask-her"), Entry("stag.watches"), Entry("stag.joins"), Entry("stag.after"), Entry("husband.couple-time")],
            LiveStag(),
            facts: StagFacts(encounter: false),
            step: 4);
        Assert.True(proposal.Result is not null, "the proposal must be selectable on a live stag night: " + Report(proposal.Report));
        Assert.Equal("stag.ask-her", proposal.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, proposal.Result.Ignition!.Reservation!.Decision);
        Assert.Contains("stag-vixen", proposal.Result.Ignition.ActFamilies);

        var joining = Select(
            [Entry("theme.stag-vixen.spark"), Entry("stag.ask-her"), Entry("stag.watches"), Entry("stag.joins"), Entry("stag.after"), Entry("husband.couple-time")],
            LiveStag(),
            facts: StagFacts(encounter: true, proposed: true),
            step: 6,
            husbandTension: 10m,
            husbandCompersion: 65m,
            husbandVoyeurism: 70m);
        Assert.True(joining.Result is not null, "the join must be selectable on a live stag night: " + Report(joining.Report));
        Assert.Equal("stag.joins", joining.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, joining.Result.Ignition!.Reservation!.Decision);

        // And the proposal is not selected once it has happened: the join is, in the same pool and the same night.
        Assert.DoesNotContain(
            joining.Report.Candidates.Where(candidate => candidate.StoryletId == "stag.ask-her"),
            candidate => candidate.Eligible);
    }

    // ── STAG START FIX (2026-11-24): the husband can propose before anything has happened ─────────────────────────

    [Fact]
    public void LevelProof_ProposeStartsTheNight_BeforeIntimacy_AndWritesTheKnowledgePair()
    {
        var propose = Act("stag.propose");

        // No theme ignition and no prior intimacy: the START is eligible.
        var start = GateState(
            compersion: 60m,
            encouragement: 60m,
            disclosure: false,
            accepted: false,
            encounter: false,
            ignite: false);
        Assert.True(Evaluate(propose.Preconditions, start), "stag.propose must start the night, not follow it");
        Assert.DoesNotContain("theme-ignited", propose.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("intimacy-step", propose.Preconditions, StringComparison.Ordinal);
        Assert.Contains("encouragement-known", string.Join(" ", propose.Effects), StringComparison.Ordinal);
        Assert.Contains("accepted", string.Join(" ", propose.Effects), StringComparison.Ordinal);

        // The act writes the pair the later acts read.
        start.AddFact("encouragement-known", Args(("a", Husband), ("b", Wife)), 30);
        start.AddFact("accepted", Args(("a", Husband), ("b", Wife)), 30);
        Assert.True(Evaluate("exists(fact('encouragement-known', {a: husband, b: wife}))", start));
        Assert.True(Evaluate("exists(fact('accepted', {a: husband, b: wife}))", start));

        // The old ask-her still needs the theme; the proposal alone does not ignite it.
        Assert.False(Evaluate(Act("stag.ask-her").Preconditions, start));
    }

    [Fact]
    public void LevelProof_AfterPropose_AskHerIsSelectableOnTheDominantStagTheme()
    {
        var proposed = GateState(compersion: 60m, encouragement: 60m, encounter: false);
        Assert.True(Evaluate(Act("stag.ask-her").Preconditions, proposed), "the post-propose state must unlock ask-her");

        // The real selector, the real pack, a live dominant stag theme. The reservation is the family's, and the state
        // picks ask-her (the START's own knowledge-pair guard keeps stag.propose closed once it has been said).
        var selection = Select(
            [
                Entry("theme.stag-vixen.spark"), Entry("stag.propose"), Entry("stag.ask-her"), Entry("stag.watches"),
                Entry("stag.joins"), Entry("stag.after"), Entry("husband.couple-time"),
            ],
            LiveStag(),
            facts: StagFacts(encounter: false),
            step: 4);
        Assert.True(selection.Result is not null, "ask-her must be selectable after the proposal: " + Report(selection.Report));
        Assert.Equal("stag.ask-her", selection.Result!.Storylet.Id);
        Assert.Contains(
            selection.Report.Candidates.Where(candidate => candidate.StoryletId == "stag.propose"),
            candidate => !candidate.Eligible);
    }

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

    // ── level proof (d): the Cuckold boundary ────────────────────────────────────────────────────────────────────

    [Fact]
    public void LevelProofD_AVHumiliationDominantHusband_GetsCuckoldEligibility_NotStag()
    {
        // The husband the model gives theme 7: humiliation 80, compersion 10, encouragement 20. Same wife, same night,
        // same knowledge pair — the ONLY thing that is different is what he wants.
        var humiliationDominant = GateState(
            compersion: 10m,
            encouragement: 20m,
            voyeurism: 20m,
            humiliation: 80m,
            tension: 10m,
            joined: true,
            igniteCuckold: true,
            wifeAssertiveness: 60m);

        // (i) The STAG acts are all ineligible: his humiliation is not below his compersion, and the stag numbers are low.
        foreach (var id in new[] { "stag.ask-her", "stag.watches", "stag.joins", "stag.after" })
        {
            Assert.False(Evaluate(Act(id).Preconditions, humiliationDominant), $"{id} must be ineligible for a humiliation-dominant husband");
        }

        // (ii) The SPARK is refused by name for the same reason, while the cuckold family's own gate admits him.
        var view = humiliationDominant;
        Assert.Equal(
            "arc-gate:state:disposition.compersion",
            ThemeArc.IgnitionBlock("stag-vixen", null, Husband, view));
        Assert.Null(ThemeArc.IgnitionBlock("threesome-exclusion", null, Husband, view));

        var stagSpark = Spark("theme.stag-vixen.spark", "stag-vixen", "scene-transforming", "Both men are present.");
        var cuckoldSpark = Spark("theme.threesome-exclusion.spark", "threesome-exclusion", "scene-transforming", "The husband is outside.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["stag-vixen"] = 1m,
            ["threesome-exclusion"] = 1m,
        };
        var plan = ThemeIgnition.Plan([stagSpark, cuckoldSpark], ThemeState.None, view, sceneOpen: false, weights, 5, 4242UL);
        var stagLine = plan.Report.Sparks.Single(spark => spark.Theme == "stag-vixen");
        var cuckoldLine = plan.Report.Sparks.Single(spark => spark.Theme == "threesome-exclusion");
        Assert.Equal("arc-gate:state:disposition.compersion", stagLine.Blocked);
        Assert.False(stagLine.Caught);
        Assert.Null(cuckoldLine.Blocked);
        Assert.True(cuckoldLine.Probability > 0m);

        // (iii) The CUCKOLD acts are eligible in the same state: `humiliate.thank-him` needs his humiliation >= 26 and her
        // assertiveness >= 30, and the arrangement in play (the encounter is committed).
        var thankHim = Act("humiliate.thank-him");
        Assert.True(Evaluate(thankHim.Preconditions, humiliationDominant), "the humiliation-dominant husband must be playable by theme 7");

        // (iv) The two themes can never hold the two slots at once, so they cannot both fire on the same night for the
        // same reason: the pair is an explicit incompatibility, and the stag acts are ineligible while the humiliate ones
        // are not — one state cannot satisfy both act tables.
        Assert.False(ThemeIgnition.Compatible("stag-vixen", "threesome-exclusion"));
        Assert.Contains("stag-vixen|threesome-exclusion", ThemeIgnition.IncompatibleTable());
        Assert.Contains("disposition.humiliation", Act("stag.ask-her").Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            "agent(husband).disposition.humiliation >= 26",
            thankHim.Preconditions,
            StringComparison.Ordinal);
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

    // ── the act table ───────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheActTable_IsFourHusbandActs_EachWithAFactAThreadKindAndAConsumerOutsideItsWriter()
    {
        var expected = new (string Id, string Thread, string Fact, string Consumer)[]
        {
            ("stag.ask-her", SceneThread.Facilitate, "accepted", "facilitate.arrange-to-watch"),
            ("stag.watches", SceneThread.Watch, "watched-openly", "stag.after"),
            ("stag.joins", SceneThread.Facilitate, "no-exclusion", "stag.after"),
            ("stag.after", SceneThread.Social, "shared-pleasure", "arc.sanctioned:husband-joins"),
        };

        foreach (var (id, thread, fact, consumer) in expected)
        {
            var entry = Entry(id);
            var payload = entry.Payload;

            // The initiator: all four are HIS acts (the theme's husband component is the one that acts).
            Assert.Equal("husband", payload.Initiator.Role);
            Assert.Null(payload.Initiator.World);
            Assert.Contains("theme:stag-vixen", payload.Tags);
            Assert.Contains(payload.Tags, tag => tag.StartsWith("agenda:", StringComparison.Ordinal));
            Assert.DoesNotContain(ThemeArc.StageTag, payload.Tags);

            // The thread kind the tags declare.
            Assert.Equal(thread, SceneThread.KindOf(entry));

            // The fact it writes.
            Assert.Contains(fact, WrittenFactTypes(payload));

            // The consumer outside the writer, structurally, through the real pack text.
            if (consumer == "arc.sanctioned:husband-joins")
            {
                var milestone = ArcRecognizer("arc.sanctioned").Milestones
                    .Single(candidate => candidate.Id == "husband-joins");
                Assert.Contains(fact, milestone.FactPattern, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains(
                    fact,
                    Act(consumer).Preconditions,
                    StringComparison.Ordinal);
            }
        }

        // The proposal is the only one that writes `accepted`; the other three read it.
        foreach (var id in new[] { "stag.watches", "stag.joins", "stag.after" })
        {
            Assert.Contains("accepted", Act(id).Preconditions, StringComparison.Ordinal);
            Assert.DoesNotContain("fact('accepted'", string.Join(" ", Act(id).Effects), StringComparison.Ordinal);
        }

        // The after is the only one with a check, and its two outcomes are the "it went well for him, or it did not" pair.
        var after = Act("stag.after");
        var check = Assert.Single(after.Checks);
        Assert.Equal(OutcomeClass.Perception, check.Class);
        Assert.Equal("husband", check.SubjectRole);
        Assert.Equal(new[] { "lands", "falls-flat" }, check.Outcomes.Select(outcome => outcome.Id).ToArray());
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

    // ── the party's arenas ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheActsAreReachableInThePartysArenas_InAnyOrder_AndDependOnNoRetiredBeat()
    {
        // The gates name no place and no clock: presence and co-location only, so the timetable cannot strand them.
        foreach (var id in new[] { "stag.ask-her", "stag.watches", "stag.joins", "stag.after" })
        {
            var gate = Act(id).Preconditions;
            Assert.DoesNotContain("location(", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("world.", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("arena", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("requiresSurface", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("scene-beat", gate, StringComparison.Ordinal);
            Assert.DoesNotContain("at-the-table", gate, StringComparison.Ordinal);
        }

        // Every arena the Party declares can host each mode: the private rooms (the den, the guest room), the hot tub, the
        // garden and the shared rooms. Same numbers, only the place changes.
        string[] partyArenas = ["living-room", "hot-tub", "guest-room", "den", "bunkies", "garden"];
        foreach (var location in partyArenas)
        {
            Assert.True(Evaluate(Act("stag.ask-her").Preconditions, GateState(compersion: 60m, encouragement: 60m, encounter: false, location: location)), "ask-her in " + location);
            Assert.True(Evaluate(Act("stag.watches").Preconditions, GateState(compersion: 50m, encouragement: 60m, voyeurism: 70m, tension: 40m, location: location)), "watches in " + location);
            Assert.True(Evaluate(Act("stag.joins").Preconditions, GateState(compersion: 65m, encouragement: 60m, tension: 10m, location: location)), "joins in " + location);
            Assert.True(Evaluate(Act("stag.after").Preconditions, GateState(compersion: 65m, encouragement: 60m, joined: true, location: location)), "after in " + location);
        }

        // ...and those really are the PARTY's places: the scenario declares them, so the proof above is about the party's
        // own arenas and not about invented ids.
        var party = PartyScenario();
        var declared = party.Locations.Select(location => location.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var location in partyArenas)
        {
            Assert.Contains(location, declared);
        }

        var arenaLocations = (party.Activities ?? []).Select(activity => activity.LocationId).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("hot-tub", arenaLocations);
        Assert.Contains("guest-room", arenaLocations);
        Assert.Contains("living-room", arenaLocations);

        // No act names a party place either: the reach above is presence, not a room id that could go stale.
        foreach (var id in new[] { "hot-tub", "guest-room", "living-room", "game-room", "bunkies" })
        {
            foreach (var act in new[] { "stag.ask-her", "stag.watches", "stag.joins", "stag.after" })
            {
                Assert.DoesNotContain(id, Act(act).Preconditions, StringComparison.Ordinal);
            }
        }

        // The marriage dyad's love — the wife half's first term — is a dimension genesis seeds for every dyad, so the read
        // is total in a real session (the fixture above sets it directly; a real session gets it from the marriage preset).
        Assert.Contains("love", GenesisDimensions.DirectedDyadDimensions);

        // A separate room is NOT enough: his mode acts need all three together, so a husband in another room is refused
        // by state rather than by a place id.
        var apart = GateState(compersion: 65m, encouragement: 60m, voyeurism: 70m, tension: 10m);
        apart.SetPresence(Husband, "hallway");
        Assert.False(Evaluate(Act("stag.watches").Preconditions, apart));
        Assert.False(Evaluate(Act("stag.joins").Preconditions, apart));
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
