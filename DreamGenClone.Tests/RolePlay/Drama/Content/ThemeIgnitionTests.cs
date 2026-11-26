using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEMES-IGNITE (operator-approved 2026-11-21): the ignition model's own tables and rules Ã¢â‚¬â€ the probability expression
/// and its hot/cold numbers, the class table for every shipped theme, the compatibility table, the two-slot lifetime and
/// the deadline decay, and the separate ignition RNG streams. All read from the committed pack where the model is
/// content-driven, so a hand edit of a generated theme entry fails these tests.
/// </summary>
public sealed class ThemeIgnitionTests
{
    private const string PackRoot = "content/drama";

    private readonly ITestOutputHelper _output;

    public ThemeIgnitionTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void TheProbabilityExpression_IsTheWifeScoreTimesTheHusbandScore()
    {
        // EMERGENT-SELECTION (2026-11-23, changed expectation): p = clamp(0.75 * W * H * (1 + 0.15*T), 0, 0.92).
        // Hot: W 0.7, H 0.8, T 0.5 -> 0.75 * 0.56 * 1.075 = 0.4515.
        Assert.Equal(0.4515m, ThemeIgnition.Probability(0.7m, 0.8m, 0.5m));
        // Cold: W 0.2, H 0.4, T 0.2 -> 0.75 * 0.08 * 1.03 = 0.0618.
        Assert.Equal(0.0618m, ThemeIgnition.Probability(0.2m, 0.4m, 0.2m));

        // MULTIPLICATION, so neither side alone can produce a theme: a zero on either half is a zero whatever the
        // tendency says. The old additive expression gave 0.06+0.60*T for a family absent from the list.
        Assert.Equal(0m, ThemeIgnition.Probability(0m, 1m, 1m));
        Assert.Equal(0m, ThemeIgnition.Probability(1m, 0m, 1m));
        Assert.Equal(0m, ThemeIgnition.Probability(0m, 1m, -1m));

        // The limiting side is what the journal's `why` names.
        Assert.Equal("wife", ThemeIgnition.DominantSide(0.2m, 0.8m));
        Assert.Equal("husband", ThemeIgnition.DominantSide(0.8m, 0.2m));
        Assert.Equal("neither", ThemeIgnition.DominantSide(0m, 0m));

        // The nudge is small and symmetric: an empty tendency list is exactly factor 1, and the extremes are ±15%.
        Assert.Equal(1m, ThemeIgnition.TendencyNudge(0m));
        Assert.Equal(1.15m, ThemeIgnition.TendencyNudge(1m));
        Assert.Equal(0.85m, ThemeIgnition.TendencyNudge(-1m));
        Assert.Equal(0.15m, ThemeIgnition.SparkTendencyNudge);
    }

    [Fact]
    public void TheExhibitionismFormula_IsTheReportedCelAndThePlaceholdersAreProductsOfBothSides()
    {
        // Theme 1 is complete in this slice, and its exact CEL is what the journal prints and the decisions record states.
        // SPARK CALIBRATION (2026-11-24, changed expectation): 0.40/0.35/0.25 -> 0.50/0.30/0.20, so the theme's own
        // dimension dominates the flat thrill default; the family prior is 1.20.
        var exhibition = SparkFormulas.For("exhibitionism");
        Assert.False(exhibition.Provisional);
        Assert.Equal(
            "clamp(0.50 * agent(wife).disposition.exhibitionism / 100"
            + " + 0.30 * agent(wife).affect.thrill / 100"
            + " + 0.20 * agent(wife).disposition.selfRegard / 100, 0, 1)",
            exhibition.WifeCel);
        Assert.Equal(
            "(present(husband) ? clamp(1 - agent(husband).disposition.attentiveness / 100, 0, 1) : 0)",
            exhibition.HusbandCel);
        Assert.Equal(1.20m, exhibition.Prior);

        // Every shipped family has a formula, and after the THEME-MODEL MIGRATION (2026-11-24) that is exactly the model's
        // NINE themes. All nine are final: the three provisional placeholders were the deleted families
        // (brief-disappearance, public-discovery, public-facade-exhibition), so no placeholder remains.
        Assert.Equal(9, SparkFormulas.All.Count);
        string[] completed =
        [
            "exhibitionism", "public-facade", "stag-vixen", "threesome-exclusion", "wife-reawakening", "affair", "fling",
            "competition", "collection",
        ];
        foreach (var formula in SparkFormulas.All)
        {
            Assert.Contains("agent(wife)", formula.WifeCel, StringComparison.Ordinal);
            Assert.Contains("agent(husband)", formula.HusbandCel, StringComparison.Ordinal);

            // CHANGED EXPECTATION (THE AFFAIR AND THE FLING, 2026-11-23): every family's husband half is a PRESENCE
            // reading except the two concealment themes, whose husband component is "not looking" rather than "there".
            // THEME-MODEL §2 #4: "present, absent, or indifferent — he isn't what makes it possible" (and the operator's
            // correction: at a party he may be "not there yet"); THEME-MODEL §2b: his absence is a mode of the Affair (the
            // double life). The exceptions are named here rather than dropped, and both halves are asserted in their own
            // tests to score the same with him in the room and off stage.
            if (formula.Family is "fling" or "affair")
            {
                Assert.DoesNotContain("present(husband)", formula.HusbandCel, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains("present(husband)", formula.HusbandCel, StringComparison.Ordinal);
            }

            Assert.Contains(formula.Family, completed, StringComparer.Ordinal);
            Assert.False(formula.Provisional, $"{formula.Family} is complete but still marked provisional");
        }

        // The three deleted families have no formula at all: they cannot be in the pool.
        Assert.DoesNotContain(SparkFormulas.All, formula => formula.Family == "brief-disappearance");
        Assert.DoesNotContain(SparkFormulas.All, formula => formula.Family == "public-discovery");
        Assert.DoesNotContain(SparkFormulas.All, formula => formula.Family == "public-facade-exhibition");

        // A husband absent from the room scores 0 on every family whose husband half is a presence reading, so no
        // placeholder can ignite without him. THE TWO CONCEALMENT THEMES ARE THE EXCEPTION (changed expectation,
        // 2026-11-23): their husband component is not-looking, and absence is its strongest form, so their halves are
        // unchanged off stage.
        var absent = View();
        absent.RemovePresence("ken");
        foreach (var formula in SparkFormulas.All)
        {
            if (formula.Family is "fling" or "affair")
            {
                Assert.Equal(
                    formula.HusbandScore(View(), Bindings()),
                    formula.HusbandScore(absent, Bindings()));
                continue;
            }

            Assert.Equal(0m, formula.HusbandScore(absent, Bindings()));
        }

        // The wife's half is exactly her own state: exhibitionism 40, thrill 60, self-regard 50 -> 0.20 + 0.18 + 0.10.
        var warm = View();
        warm.SetAgentDimension("becky", "disposition.exhibitionism", 40m);
        warm.SetAgentDimension("becky", "affect.thrill", 60m);
        warm.SetAgentDimension("becky", "disposition.selfRegard", 50m);
        warm.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        Assert.Equal(0.48m, exhibition.WifeScore(warm, Bindings()));
        Assert.Equal(0.8m, exhibition.HusbandScore(warm, Bindings()));
    }

    [Fact]
    public void ThePublicFacadeFormula_IsTheModelsNerveThrillDangerTimesPresenceWithoutAttention()
    {
        // UNDER-HIS-NOSE (2026-11-23): the provisional theme-2 formula is audited and FINAL. THEME-MODEL §2 #2 names the
        // wife component as nerve, thrill, appetite for danger and the husband component as presence without attention; in
        // this pack those are boundaryFirmness inverted (nerve), affect.thrill, riskTolerance (appetite for danger), and
        // the shared present-and-inattentive reading. The exact CEL was already right; the correction this slice makes is
        // the status (placeholder -> the family's own formula), and the CEL is now pinned verbatim here and in the
        // decisions record.
        // SPARK CALIBRATION (2026-11-24, changed expectation): 0.45/0.35/0.20 -> 0.40/0.35/0.25; the nerve term is still
        // the largest, but it no longer outruns the exhibitionism family on an exhibitionist wife. Family prior 0.70.
        var facade = SparkFormulas.For("public-facade");
        Assert.False(facade.Provisional);
        Assert.Equal(
            "clamp(0.40 * (100 - agent(wife).disposition.boundaryFirmness) / 100"
            + " + 0.35 * agent(wife).affect.thrill / 100"
            + " + 0.25 * agent(wife).disposition.riskTolerance / 100, 0, 1)",
            facade.WifeCel);
        Assert.Equal(
            "(present(husband) ? clamp(1 - agent(husband).disposition.attentiveness / 100, 0, 1) : 0)",
            facade.HusbandCel);
        Assert.Equal(0.70m, facade.Prior);

        // The three wife terms are each a named reading of the model's component: a wife with boundaryFirmness 40, thrill
        // 60 and riskTolerance 50 scores 0.40*0.60 + 0.35*0.60 + 0.25*0.50 = 0.24 + 0.21 + 0.125 = 0.575.
        var view = View();
        view.SetAgentDimension("becky", "disposition.boundaryFirmness", 40m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("becky", "disposition.riskTolerance", 50m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        Assert.Equal(0.575m, facade.WifeScore(view, Bindings()));
        Assert.Equal(0.8m, facade.HusbandScore(view, Bindings()));

        // Neither side alone can produce it: her number with him absent is 0, his inattention with her at zero nerve,
        // thrill and risk tolerance is 0.
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0m, facade.HusbandScore(absent, Bindings()));
        // The formula is a product in the engine: ThemeIgnition.Probability(W, 0, T) is exactly 0 whatever T says.
        Assert.Equal(0m, ThemeIgnition.Probability(facade.WifeScore(view, Bindings()), 0m, 1m));
    }

    [Fact]
    public void TheStagFormula_IsTheMarriagesLoveAndHerOpennessAppetite_TimesHisCompersionAndEncouragement()
    {
        // STAG COMPLETE (2026-11-23): theme 6's provisional formula is audited and FINAL. THEME-MODEL §2 #6 names the wife
        // component openness, trust, appetite and the husband component compersion + encouragement. The wife's half reads
        // the pack's three numbers for that: the marriage dyad's own `love` (the seeded reading of the trust the model
        // names — genesis seeds `love` for the couple and leaves `trust` at 0, so a trust term would be a constant zero),
        // her `receptivity` (openness) and her `thrill` (appetite). The husband's half keeps the two dimensions the model
        // names, unchanged. The exact CEL is pinned here and in the decisions record.
        // SPARK CALIBRATION (2026-11-24, changed expectation): the love term is 0.15, not 0.40, and her receptivity and
        // appetite carry the half; the husband half is 0.70/0.30. Family prior 0.77 (the control's warm, attentive
        // couple must stay below the catch threshold).
        var stag = SparkFormulas.For("stag-vixen");
        Assert.False(stag.Provisional);
        Assert.Equal(
            "clamp(0.15 * dyad(wife, husband).love / 100"
            + " + 0.45 * agent(wife).disposition.receptivity / 100"
            + " + 0.40 * agent(wife).affect.thrill / 100, 0, 1)",
            stag.WifeCel);
        Assert.Equal(
            "(present(husband) ? clamp(0.70 * agent(husband).disposition.compersion / 100"
            + " + 0.30 * agent(husband).disposition.encouragement / 100, 0, 1) : 0)",
            stag.HusbandCel);
        Assert.Equal(0.77m, stag.Prior);

        // The three wife terms are each a named reading: love 60, receptivity 50, thrill 60 -> 0.15*0.60 + 0.45*0.50 +
        // 0.40*0.60 = 0.09 + 0.225 + 0.24 = 0.555. Compersion 60 and encouragement 60 give 0.60 on his half.
        var view = View();
        view.SetDyadDimension("becky", "ken", "love", 60m);
        view.SetAgentDimension("becky", "disposition.receptivity", 50m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("ken", "disposition.compersion", 60m);
        view.SetAgentDimension("ken", "disposition.encouragement", 60m);
        Assert.Equal(0.555m, stag.WifeScore(view, Bindings()));
        Assert.Equal(0.60m, stag.HusbandScore(view, Bindings()));

        // THE PRODUCT FORMULA IS UNCHANGED: p = clamp(0.75 * W * H * (1 + 0.15*T), 0, 0.92) -> 0.75*0.555*0.60 = 0.24975.
        Assert.Equal(0.24975m, ThemeIgnition.Probability(stag.WifeScore(view, Bindings()), stag.HusbandScore(view, Bindings()), 0m));

        // Neither side alone can produce it: the wife's half with him absent is 0, and his half with her at zero love,
        // openness and appetite is 0.
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0m, stag.HusbandScore(absent, Bindings()));
        var cold = View();
        cold.SetDyadDimension("becky", "ken", "love", 0m);
        cold.SetAgentDimension("becky", "disposition.receptivity", 0m);
        cold.SetAgentDimension("becky", "affect.thrill", 0m);
        Assert.Equal(0m, stag.WifeScore(cold, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(0m, stag.HusbandScore(view, Bindings()), 1m));
    }

    [Fact]
    public void TheCuckoldFormula_IsHerAssertivenessColdnessAppetite_TimesHisHumiliationDesire()
    {
        // CUCKOLD COMPLETE (2026-11-23): theme 7's provisional formula is audited and FINAL. THEME-MODEL §2 #7 names the
        // wife component assertiveness, coldness and appetite for power, and the husband component HUMILIATION DESIRE.
        // The wife's half already read the pack's three numbers for that (assertiveness, warmth inverted as coldness, and
        // thrill as the appetite) and was not changed. The husband's half had a second term, `(1 - attentiveness)`, which
        // is theme 1's and theme 2's "whether he notices at all" — NOT a humiliation reading: a merely distracted husband
        // would have scored as a humiliated one. Theme 7's component is humiliation and nothing else, so the half is
        // exactly `humiliation / 100` while he is present. The exact CEL is pinned here and in the decisions record.
        var cuckold = SparkFormulas.For("threesome-exclusion");
        Assert.False(cuckold.Provisional);
        Assert.Equal(
            "clamp(0.50 * agent(wife).disposition.assertiveness / 100"
            + " + 0.30 * (100 - agent(wife).disposition.warmth) / 100"
            + " + 0.20 * agent(wife).affect.thrill / 100, 0, 1)",
            cuckold.WifeCel);
        Assert.Equal(
            "(present(husband) ? clamp(agent(husband).disposition.humiliation / 100, 0, 1) : 0)",
            cuckold.HusbandCel);
        // The husband's half no longer reads attentiveness, and it never reads compersion: the dominance boundary is the
        // arc gate's and every act's, not a term of the model's two sides.
        Assert.DoesNotContain("attentiveness", cuckold.HusbandCel, StringComparison.Ordinal);
        Assert.DoesNotContain("compersion", cuckold.HusbandCel, StringComparison.Ordinal);

        // The three wife terms: assertiveness 60, warmth 50 -> coldness 0.50, thrill 60 -> 0.50*0.60 + 0.30*0.50 +
        // 0.20*0.60 = 0.30 + 0.15 + 0.12 = 0.57. His humiliation 80 gives 0.80 — the numbers the decisions record reports.
        var view = View();
        view.SetAgentDimension("becky", "disposition.assertiveness", 60m);
        view.SetAgentDimension("becky", "disposition.warmth", 50m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("ken", "disposition.humiliation", 80m);
        view.SetAgentDimension("ken", "disposition.compersion", 10m);
        Assert.Equal(0.57m, cuckold.WifeScore(view, Bindings()));
        Assert.Equal(0.80m, cuckold.HusbandScore(view, Bindings()));

        // p = 0.75 * 0.57 * 0.80 = 0.342 (the product formula, unchanged).
        Assert.Equal(0.342m, ThemeIgnition.Probability(0.57m, 0.80m, 0m));

        // Neither side alone can produce it, and his half is only humiliation: an absent husband is 0, a humiliation of 0
        // is 0, and a husband with high humiliation but zero attending score is NOT the old formula's 0.25 floor.
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0m, cuckold.HusbandScore(absent, Bindings()));
        var unhumiliated = View();
        unhumiliated.SetAgentDimension("ken", "disposition.humiliation", 0m);
        Assert.Equal(0m, cuckold.HusbandScore(unhumiliated, Bindings()));
        var inattentive = View();
        inattentive.SetAgentDimension("ken", "disposition.humiliation", 40m);
        inattentive.SetAgentDimension("ken", "disposition.attentiveness", 0m);
        Assert.Equal(0.40m, cuckold.HusbandScore(inattentive, Bindings()));
        var attentive = View();
        attentive.SetAgentDimension("ken", "disposition.humiliation", 40m);
        attentive.SetAgentDimension("ken", "disposition.attentiveness", 100m);
        Assert.Equal(0.40m, cuckold.HusbandScore(attentive, Bindings()));

        // Her side alone is 0 without her: assertiveness/coldness/thrill at zero.
        var cold = View();
        cold.SetAgentDimension("becky", "disposition.assertiveness", 0m);
        cold.SetAgentDimension("becky", "disposition.warmth", 100m);
        cold.SetAgentDimension("becky", "affect.thrill", 0m);
        Assert.Equal(0m, cuckold.WifeScore(cold, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(0m, cuckold.HusbandScore(view, Bindings()), 1m));
    }

    [Fact]
    public void TheAwakeningFormula_IsHerReceptivityTheLoversSkillHerLooseningStandardsAndNeed_TimesHisNeglect()
    {
        // AWAKENING COMPLETE (2026-11-23): theme 5's provisional formula is audited and FINAL. THEME-MODEL §2 #5 names the
        // wife component "receptivity + a skilled lover; then self-reinforcing" and the husband component "neglect, or poor
        // sex, as the CAUSE". SPARK CALIBRATION (2026-11-24, changed expectation): the first wife term is her GUILT, not
        // receptivity. The measured matrix showed every old term (receptivity, (100 - standards), need.climax) rises with
        // the uninhibited wife and the lover's skill is a constant, so a devoted wife could never rank on her own theme by
        // any weighting. Guilt is the good wife's resistance — the wall the skilled lover breaks through — and it is the
        // one number that is high for the devoted wife and low for the uninhibited one. The other three terms stay: the
        // lover's skill, (100 - her standards) as the SELF-REINFORCING term and her need.climax. His half is neglect where
        // the engine records it: his inattention while present plus the neglect deficit SHE has accumulated. The exact
        // CEL is pinned here and in the decisions record; the family prior is 0.80.
        var awakening = SparkFormulas.For("wife-reawakening");
        Assert.False(awakening.Provisional);
        Assert.True(awakening.ReadsOther);
        Assert.Equal(
            "clamp(0.40 * agent(wife).disposition.guiltProneness / 100"
            + " + 0.20 * (agent(other).sex.oralSkill + agent(other).sex.sexualConfidence) / 200"
            + " + 0.20 * (100 - agent(wife).disposition.standards) / 100"
            + " + 0.20 * agent(wife).need.climax / 100, 0, 1)",
            awakening.WifeCel);
        Assert.Equal(
            "(present(husband) ? clamp(0.85 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.15 * agent(wife).need.attentionDeficit / 100, 0, 1) : 0)",
            awakening.HusbandCel);
        Assert.Equal(0.82m, awakening.Prior);

        // The fixture: guilt 50, standards 80, need.climax 50, the lover 60/60 -> 0.40*0.50 + 0.20*0.60 +
        // 0.20*0.20 + 0.20*0.50 = 0.20 + 0.12 + 0.04 + 0.10 = 0.46. His half: attentiveness 20 -> 0.85*0.80 = 0.68.
        var view = View();
        Assert.Equal(0.46m, awakening.WifeScore(view, Bindings()));
        Assert.Equal(0.68m, awakening.HusbandScore(view, Bindings()));

        // p = 0.75 * 0.46 * 0.68 = 0.2346 (the product formula, unchanged).
        Assert.Equal(0.2346m, ThemeIgnition.Probability(0.46m, 0.68m, 0m));

        // THE SELF-REINFORCING TERM. The drift lowers her standards, and the same state with standards 56 (one good night:
        // 80 - 24) scores HIGHER on the same night's cast: 0.20 * 0.44 instead of 0.20 * 0.20, so W = 0.508 and the
        // probability rises to 0.25908. That is how one good lover makes the next one likelier.
        var afterOneNight = View();
        afterOneNight.SetAgentDimension("becky", "disposition.standards", 56m);
        Assert.Equal(0.508m, awakening.WifeScore(afterOneNight, Bindings()));
        Assert.True(
            ThemeIgnition.Probability(awakening.WifeScore(afterOneNight, Bindings()), awakening.HusbandScore(afterOneNight, Bindings()), 0m)
            > ThemeIgnition.Probability(awakening.WifeScore(view, Bindings()), awakening.HusbandScore(view, Bindings()), 0m));

        // HIS HALF IS NEGLECT, BOTH NUMBERS. A husband who does notice everything he does scores 0 on his inattention
        // term, and the deficit she has accumulated is the other half: a full deficit adds 0.15 and nothing more.
        var attentive = View();
        attentive.SetAgentDimension("ken", "disposition.attentiveness", 100m);
        Assert.Equal(0m, awakening.HusbandScore(attentive, Bindings()));
        var neglected = View();
        neglected.SetAgentDimension("becky", "need.attentionDeficit", 40m);
        Assert.Equal(0.74m, awakening.HusbandScore(neglected, Bindings()));
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0m, awakening.HusbandScore(absent, Bindings()));

        // Neither side alone can produce it, and the lover must exist: a candidate with no `other` bound scores 0 on the
        // wife half rather than throwing inside selection (the spark's own cast always binds him).
        var cold = View();
        cold.SetAgentDimension("becky", "disposition.guiltProneness", 0m);
        cold.SetAgentDimension("becky", "disposition.standards", 100m);
        cold.SetAgentDimension("becky", "need.climax", 0m);
        cold.SetAgentDimension("dean", "sex.oralSkill", 0m);
        cold.SetAgentDimension("dean", "sex.sexualConfidence", 0m);
        Assert.Equal(0m, awakening.WifeScore(cold, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(0m, awakening.HusbandScore(view, Bindings()), 1m));

        var spark = Spark("theme.wife-reawakening.spark", "wife-reawakening", "ambient", null);
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["wife-reawakening"] = 0.5m };
        var noLover = ThemeIgnition.Plan(
            [spark with { OtherAgentId = null }],
            ThemeState.None,
            view,
            sceneOpen: false,
            weights,
            5,
            7UL);
        Assert.Equal(0m, noLover.Report.Sparks[0].WifeScore);
        Assert.Equal(0m, noLover.Report.Sparks[0].Probability);
    }

    [Fact]
    public void TheAffairFormula_IsHerAppetiteAndWillingnessToLieAndTheHabit_TimesHisInattentionAndGrowingSuspicion()
    {
        // THE AFFAIR AND THE FLING (2026-11-23): theme 3's provisional formula (the legacy brief-disappearance family's)
        // is replaced by the family the theme is built on, `affair`. THEME-MODEL §2 #3 names her component "appetite +
        // willingness to lie, and the habit of it" and his "his absence or his inattention; his suspicion if it grows".
        // In the pack's numbers:
        //   appetite             = need.sexual,
        //   willingness to lie   = disposition.manipulativeness,
        //   the habit of it      = count(fact('lied', {a: wife, b: husband})) / 2, capped at 1 — a FACT, because a habit
        //                          is a history and the pack keeps histories in facts,
        //   his inattention      = attentiveness inverted (absence is not a state the pack records; this is its body),
        //   his suspicion        = affect.jealousy (tonight's, not the kind of man he is), and
        //   the suspicion grown  = count(fact('suspected', {a: husband, b: wife})) / 3, capped at 1 — the term that moves.
        // The exact CEL is pinned here and in the decisions record.
        var affair = SparkFormulas.For("affair");
        Assert.False(affair.Provisional);
        Assert.Equal(
            "clamp(0.45 * agent(wife).need.sexual / 100"
            + " + 0.35 * agent(wife).disposition.manipulativeness / 100"
            + " + 0.20 * min(count(fact('lied', {a: wife, b: husband})) / 2, 1), 0, 1)",
            affair.WifeCel);
        Assert.Equal(
            "clamp(0.55 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.25 * agent(husband).affect.jealousy / 100"
            + " + 0.20 * min(count(fact('suspected', {a: husband, b: wife})) / 3, 1), 0, 1)",
            affair.HusbandCel);

        // The fixture: need.sexual 55, manipulativeness 50, no lies yet -> 0.45*0.55 + 0.35*0.50 + 0 = 0.2475 + 0.175 =
        // 0.4225. His half: attentiveness 20 -> 0.55*0.80, affect.jealousy 10 -> 0.25*0.10, no suspicions -> 0.44 + 0.025
        // = 0.465. The product: p = 0.75 * 0.4225 * 0.465 = 0.147346875.
        var view = View();
        Assert.Equal(0.4225m, affair.WifeScore(view, Bindings()));
        Assert.Equal(0.465m, affair.HusbandScore(view, Bindings()));
        Assert.Equal(0.147346875m, ThemeIgnition.Probability(0.4225m, 0.465m, 0m));

        // THE HABIT OF IT IS A FACT. Two lies she has already told him fill the term: W = 0.4225 + 0.20 = 0.6225.
        var liar = View();
        liar.AddFact("lied", Args(("a", "becky"), ("b", "ken")), 100);
        liar.AddFact("lied", Args(("a", "becky"), ("b", "ken")), 200);
        Assert.Equal(0.6225m, affair.WifeScore(liar, Bindings()));

        // HIS SUSPICION GROWS WITH THE NIGHT. One suspicion is a third of the term, three fill it: H moves 0.465 ->
        // 0.5316666... -> 0.665. This is the term that makes his side change over time.
        var watched = View();
        watched.AddFact("suspected", Args(("a", "ken"), ("b", "becky")), 300);
        Assert.Equal(0.5317m, Math.Round(affair.HusbandScore(watched, Bindings()), 4));
        var certain = View();
        for (var index = 0; index < 3; index++)
        {
            certain.AddFact("suspected", Args(("a", "ken"), ("b", "becky")), 300 + index);
        }

        Assert.Equal(0.665m, affair.HusbandScore(certain, Bindings()));

        // No presence guard: the affair's husband may be away (THEME-MODEL §2b "the double life"), so his half is the
        // same reading wherever he is.
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0.465m, affair.HusbandScore(absent, Bindings()));
    }

    [Fact]
    public void TheFlingFormula_IsHerFreedomNoveltyDisinhibition_TimesHisNotWatching_WithNoPresenceGuard()
    {
        // THE AFFAIR AND THE FLING (2026-11-23): theme 4 is the same situation with no history, and THEME-MODEL §2 #4
        // names her component "freedom, novelty, disinhibition" and his "present, absent, or indifferent — he isn't what
        // makes it possible". In the pack's numbers:
        //   freedom       = disposition.riskTolerance,
        //   novelty       = need.novelty,
        //   disinhibition = disposition.impulseControl inverted,
        //   his half      = attentiveness inverted (not looking) + affect.jealousy inverted (indifferent), with NO
        //                   present(husband) guard: absence is the strongest form of not-watching, so the half is the
        //                   same off stage. A man who is attentive AND jealous still scores 0 — the fling cannot happen
        //                   in front of him — and that is where the product rule keeps its bite.
        // SPARK CALIBRATION (2026-11-24, changed expectation): the wife half is 0.40/0.30/0.30 (novelty/freedom/
        // disinhibition, the model's order) and the husband half is 0.85/0.15, so an attentive husband who is not jealous
        // is a small term rather than 40% of the half. Family prior 1.00.
        var fling = SparkFormulas.For("fling");
        Assert.False(fling.Provisional);
        Assert.Equal(
            "clamp(0.40 * agent(wife).need.novelty / 100"
            + " + 0.30 * agent(wife).disposition.riskTolerance / 100"
            + " + 0.30 * (100 - agent(wife).disposition.impulseControl) / 100, 0, 1)",
            fling.WifeCel);
        Assert.Equal(
            "(0.85 * (1 - agent(husband).disposition.attentiveness / 100)"
            + " + 0.15 * (1 - agent(husband).affect.jealousy / 100))",
            fling.HusbandCel);
        Assert.Equal(1.00m, fling.Prior);

        // The fixture: novelty 55, riskTolerance 50, impulseControl 40 -> 0.40*0.55 + 0.30*0.50 + 0.30*0.60 = 0.22 +
        // 0.15 + 0.18 = 0.55. His half: attentiveness 20 and affect.jealousy 10 -> 0.85*0.80 + 0.15*0.90 = 0.68 +
        // 0.135 = 0.815. The product: p = 0.75 * 0.55 * 0.815 = 0.3361875.
        var view = View();
        Assert.Equal(0.55m, fling.WifeScore(view, Bindings()));
        Assert.Equal(0.815m, fling.HusbandScore(view, Bindings()));
        Assert.Equal(0.3361875m, ThemeIgnition.Probability(0.55m, 0.815m, 0m));

        // THE ONE HUSBAND HALF THAT ABSENCE FEEDS: off stage, the half is unchanged, and the spark still has a product.
        var absent = View();
        absent.RemovePresence("ken");
        Assert.Equal(0.815m, fling.HusbandScore(absent, Bindings()));
        Assert.True(ThemeIgnition.Probability(fling.WifeScore(absent, Bindings()), 0.815m, 0m) > 0m);

        // A husband who watches everything and fears losing her scores 0 — the fling still needs BOTH sides.
        var watching = View();
        watching.SetAgentDimension("ken", "disposition.attentiveness", 100m);
        watching.SetAgentDimension("ken", "affect.jealousy", 100m);
        Assert.Equal(0m, fling.HusbandScore(watching, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(fling.WifeScore(view, Bindings()), 0m, 1m));
    }

    [Fact]
    public void TheClassTable_CoversEveryShippedTheme_WithTheOperatorsExamples()
    {
        var classes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var stages = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        var conditions = new SortedDictionary<string, string?>(StringComparer.Ordinal);

        foreach (var file in Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Storylet"), "theme.*.md"))
        {
            var payload = Load(Path.GetFileNameWithoutExtension(file));
            var family = ThemeIgnition.FamilyOf(payload);
            Assert.NotNull(family);
            var classLabel = Assert.IsType<string>(payload.ThemeClass);
            var stage = Assert.IsType<string>(payload.ThemeStage);

            if (classes.TryGetValue(family!, out var existing))
            {
                Assert.Equal(existing, classLabel);
            }
            else
            {
                classes[family!] = classLabel;
                conditions[family!] = payload.ThemeCondition;
            }

            if (!stages.TryGetValue(family!, out var set))
            {
                set = new SortedSet<string>(StringComparer.Ordinal);
                stages[family!] = set;
            }

            set.Add(stage);
        }

        // MULTIPLE OTHER MEN / COMPETITION (2026-11-23): theme 8 has its own family; GROUPED SCENES / THE COLLECTION adds
        // theme 9 (a group is a SCENE SHAPE, not a theme). THEME-MODEL MIGRATION (2026-11-24, changed expectation): the
        // three deleted families are gone, so the class table covers exactly the NINE themes and has no scene-opening
        // family at all (discovery was the only one, and it is the branch now).
        Assert.Equal(9, classes.Count);
        Assert.False(classes.ContainsKey("scene-opening"));
        Assert.Equal("scene-transforming", classes["public-facade"]);
        Assert.Equal("scene-transforming", classes["threesome-exclusion"]);
        Assert.Equal("scene-transforming", classes["exhibitionism"]);
        Assert.Equal("ambient", classes["wife-reawakening"]);
        Assert.Equal("scene-transforming", classes["affair"]);
        Assert.Equal("scene-transforming", classes["fling"]);
        Assert.Equal("scene-transforming", classes["competition"]);
        Assert.Equal("scene-transforming", classes["collection"]);
        Assert.False(classes.ContainsKey("group"));
        Assert.False(classes.ContainsKey("brief-disappearance"));
        Assert.False(classes.ContainsKey("public-discovery"));
        Assert.False(classes.ContainsKey("public-facade-exhibition"));

        foreach (var pair in stages)
        {
            // A family's stages are the FIRST N of the chain's codes, in order: the five legacy families carry all five
            // chain entries, while a family that only ever had a spark (themes 3 and 4, whose chain was never converted)
            // carries just `spark`. The assertion is the order and the absence of gaps, which is what the class table is
            // for, rather than a fixed five.
            Assert.Equal(
                ThemeIgnition.StageCodes.Take(pair.Value.Count),
                pair.Value.OrderBy(stage => ThemeIgnition.StageCodes.ToList().IndexOf(stage)));
        }

        // Every transforming theme carries the additive condition its mid-scene ignition prints; a scene-opening/ambient
        // theme ignites between scenes and declares none.
        foreach (var pair in classes)
        {
            if (string.Equals(pair.Value, "scene-transforming", StringComparison.Ordinal))
            {
                Assert.False(string.IsNullOrWhiteSpace(conditions[pair.Key]), $"{pair.Key} has no ignition condition.");
            }
            else
            {
                Assert.True(string.IsNullOrWhiteSpace(conditions[pair.Key]));
            }
        }
    }

    [Fact]
    public void TheCompatibilityTable_MatchesTheOperatorsExamples()
    {
        Assert.True(ThemeIgnition.Compatible("public-facade", "exhibitionism"));
        Assert.False(ThemeIgnition.Compatible("threesome-exclusion", "public-facade"));
        Assert.Contains("exhibitionism|public-facade", ThemeIgnition.CompatibleTable());
        Assert.Contains("public-facade|threesome-exclusion", ThemeIgnition.IncompatibleTable());

        // NTR Open World was removed (2026-11-21): no pair names it, and the ambient constant is gone.
        Assert.DoesNotContain(
            ThemeIgnition.CompatibleTable(),
            pair => pair.Contains("ntr-open-world", StringComparison.Ordinal));
        Assert.DoesNotContain(
            ThemeIgnition.IncompatibleTable(),
            pair => pair.Contains("ntr-open-world", StringComparison.Ordinal));

        // THEME-MODEL MIGRATION (2026-11-24): the deleted families are gone from BOTH tables. Discovery is a branch, not a
        // theme, so it cannot be a live companion; public-facade-exhibition is not a theme at all.
        foreach (var deleted in new[] { "public-discovery", "public-facade-exhibition", "brief-disappearance" })
        {
            Assert.DoesNotContain(
                ThemeIgnition.CompatibleTable(),
                pair => pair.Contains(deleted, StringComparison.Ordinal));
            Assert.DoesNotContain(
                ThemeIgnition.IncompatibleTable(),
                pair => pair.Contains(deleted, StringComparison.Ordinal));
        }

        Assert.False(ThemeIgnition.Compatible("affair", "public-discovery"));
        Assert.False(ThemeIgnition.Compatible("stag-vixen", "public-discovery"));
    }

    [Fact]
    public void TheTendencySplit_ReadsOneTableAtSixtyForty()
    {
        var bundles = new[]
        {
            new TendencyBundleEntry("tendency.public-facade", new TendencyBundle([new TagWeight("theme:public-facade", 0.5m)], [], null)),
        };
        var settings = Settings([new TendencySetting("tendency.public-facade", 1m)]);

        var weights = ThemeIgnition.ThemeWeights(bundles, settings);

        // One table: the raw theme weight (0.5). EMERGENT-SELECTION (2026-11-23, changed expectation): ignition reads it
        // as a ±0.15 nudge on the wife x husband product (it no longer reads a 60% share); the live theme's beats still
        // read the 40% share as their tendency bias.
        Assert.Equal(0.5m, weights["public-facade"]);
        Assert.Equal(0.15m, ThemeIgnition.SparkTendencyNudge);
        Assert.Equal(0.40m, ThemeIgnition.LiveTendencyShare);
        // influence 0.5: live tendency bias = 1 + 0.5 * 0.4 * 0.5 = 1.1
        Assert.Equal(1.1m, ThemeIgnition.LiveTendencyBias(0.5m, 0.5m));
    }

    [Fact]
    public void TheArcGate_ReleasesALiveTheme_WhenItsOwnArcHasMovedPastIt()
    {
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the fixture family is public-facade, the discovery-facing
        // theme that still has an arc rule. The deleted `public-discovery` family had the same rule; it is not a theme now.
        var facts = new List<Fact>
        {
            Ignited("public-facade", "dominant", 1),
        };

        var live = ThemeIgnition.Read(facts, 1);
        Assert.Single(live.Live);
        Assert.Equal(ThemeIgnition.IgnitedStage, live.Live[0].Stage);

        // LIVENESS (2026-11-22, changed expectation): theme life is no longer "until its arc moves past it" without a
        // clock. A theme that lands no act within ThemeArc.DudBeats = 6 beats of ignition is released `dud` â€” here at
        // step 7 (ignited at 1) â€” and the slot is free. Before liveness a hundred beats with no arc movement left the
        // theme holding its slot, which is exactly the measured defect: an ignited theme that did nothing all night.
        var dud = ThemeIgnition.Read(facts, 1 + ThemeArc.DudBeats);
        Assert.Empty(dud.Live);
        Assert.Equal(new[] { "public-facade" }, dud.DudReleases);
        Assert.Equal(1 + ThemeArc.DudBeats + ThemeIgnition.CooldownBeats, dud.CooldownUntil["public-facade"]);
        // The beat before the deadline it is still live: the theme has its six beats.
        Assert.Single(ThemeIgnition.Read(facts, ThemeArc.DudBeats).Live);

        // Its own arc recording a past milestone releases it; the cooldown runs from the beat the release was read.
        var past = ThemeIgnition.Read(facts, 4, [Arc("arc.discovery", ("discovery", "fact:1"))]);
        Assert.Empty(past.Live);
        Assert.Contains("public-facade", past.Decayed);
        Assert.Equal(4 + ThemeIgnition.CooldownBeats, past.CooldownUntil["public-facade"]);

        // A different family's arc does not touch it.
        Assert.Single(ThemeIgnition.Read(facts, 4, [Arc("arc.affair", ("confession", "fact:2"))]).Live);

        // The after stage still releases on its own.
        var released = ThemeIgnition.Read([.. facts, Step("public-facade", "after", 5)], 6);
        Assert.Empty(released.Live);
        Assert.Equal(5 + ThemeIgnition.CooldownBeats, released.CooldownUntil["public-facade"]);
    }

    [Fact]
    public void AnExhaustedThemeFreesItsSlot_AndTheNextThemeTakesIt()
    {
        // EXHAUSTION (2026-11-24): A (fling) has committed four acts and its scene closed at the fourth. The release is
        // deterministic: releaseAt = max(last act, scene close), so it lands on step 5, not on a later read.
        var facts = new List<Fact>
        {
            Ignited("fling", "dominant", 1),
            Scene(SceneBoundary.OpenFactType, "becky", "dean", 1),
        };
        for (var step = 2; step <= 5; step++)
        {
            facts.Add(ActWindow("fling", step));
            facts.Add(StepWithPair("fling", "pattern", "becky", "dean", step));
        }

        facts.Add(Scene(SceneBoundary.CloseFactType, "becky", "dean", 5));

        var release = ThemeIgnition.ReleaseReport(facts, 5);
        Assert.NotNull(release);
        Assert.Equal(["fling"], release!.ExhaustedReleases);
        _output.WriteLine("release: " + release.Summary());

        var state = ThemeIgnition.Read(facts, 5);
        Assert.Empty(state.Live);
        Assert.Equal(5 + ThemeIgnition.CooldownBeats, state.CooldownUntil["fling"]);

        // The event is one beat; the release is still in force afterwards (slot free, same cooldown), but not re-journaled.
        var later = ThemeIgnition.Read(facts, 6);
        Assert.Empty(later.Live);
        Assert.Empty(later.ExhaustedReleases);
        Assert.Equal(5 + ThemeIgnition.CooldownBeats, later.CooldownUntil["fling"]);

        // B ignites into the freed dominant slot and acts (the spark is the real theme.exhibitionism.spark).
        var spark = Spark("theme.exhibitionism.spark", "exhibitionism", "scene-transforming", null);
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["exhibitionism"] = 1m };
        var postRelease = ThemeIgnition.Read(facts, 6);
        ThemeIgnitionPlan? plan = null;
        for (var beat = 6; beat <= 30; beat++)
        {
            plan = ThemeIgnition.Plan([spark], postRelease, View(), false, weights, beat, 4242UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                break;
            }
        }

        Assert.NotNull(plan);
        Assert.Equal("exhibitionism", plan!.Report.IgnitedTheme);
        _output.WriteLine("ignition: " + plan.Report.Summary());

        // Before N (three acts) the theme is never released early.
        var early = new List<Fact>
        {
            Ignited("fling", "dominant", 1),
            Scene(SceneBoundary.OpenFactType, "becky", "dean", 1),
        };
        for (var step = 2; step <= 4; step++)
        {
            early.Add(ActWindow("fling", step));
            early.Add(StepWithPair("fling", "pattern", "becky", "dean", step));
        }

        early.Add(Scene(SceneBoundary.CloseFactType, "becky", "dean", 4));
        var beforeN = ThemeIgnition.Read(early, 5);
        Assert.Single(beforeN.Live);
        Assert.Empty(beforeN.ExhaustedReleases);

        // Four acts but the scene is still open: the idle clause waits K beats and then releases.
        var open = new List<Fact>
        {
            Ignited("fling", "dominant", 1),
            Scene(SceneBoundary.OpenFactType, "becky", "dean", 1),
        };
        for (var step = 2; step <= 5; step++)
        {
            open.Add(ActWindow("fling", step));
            open.Add(StepWithPair("fling", "pattern", "becky", "dean", step));
        }

        var oneIdleBeat = ThemeIgnition.Read(open, 6);
        Assert.Single(oneIdleBeat.Live);
        Assert.Empty(oneIdleBeat.ExhaustedReleases);

        var idleRelease = ThemeIgnition.Read(open, 5 + ThemeArc.ExhaustedIdleBeats);
        Assert.Empty(idleRelease.Live);
        Assert.Equal(["fling"], idleRelease.ExhaustedReleases);
        _output.WriteLine(
            "idle release: step=" + (5 + ThemeArc.ExhaustedIdleBeats)
            + " released=" + string.Join(",", idleRelease.ExhaustedReleases)
            + " cooldown=" + idleRelease.CooldownUntil["fling"]);
    }

    [Fact]
    public void TheLiveSlots_StopAThirdTheme_ButNotALaterIgnitionAfterASlotFrees()
    {
        var spark = Spark("theme.exhibitionism.spark", "exhibitionism", "scene-transforming", "Someone is watching.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["exhibitionism"] = 1m };

        // SECONDARY-THEMES (2026-11-23, changed expectation): the retired per-session cap (`ignition-cap`, two ignitions
        // a night) is gone. What refuses a third theme is the SLOT count: with the dominant and the secondary live, the
        // spark is blocked `slots-full`. The roll is found first so the refusal cannot be "the roll simply missed".
        var bothLive = ThemeState.None with
        {
            IgnitionCount = 2,
            Live =
            [
                new LiveTheme("exhibitionism", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1),
                new LiveTheme("wife-reawakening", ThemeSlot.Secondary, "ambient", 1, "ignited", 1),
            ],
        };
        var facade = Spark("theme.public-facade.spark", "public-facade", "scene-transforming", "Someone is watching.");
        var facadeWeights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["public-facade"] = 1m };
        var thirdBlocked = false;
        for (var beat = 1; beat < 60 && !thirdBlocked; beat++)
        {
            var plan = ThemeIgnition.Plan([facade], bothLive, View(), sceneOpen: true, facadeWeights, beat, 7UL);
            thirdBlocked = string.Equals(plan.Report.Sparks[0].Blocked, "slots-full", StringComparison.Ordinal);
        }

        Assert.True(thirdBlocked, "a third theme must be refused by the slot count while both slots are live");

        // The other half of the change: a session that has ALREADY spent two ignitions may still ignite again once a slot
        // is free (the count is an observation, not a budget). The same spark, the same state, no live themes: it ignites
        // on the first beat its roll catches — and its journal line no longer names `ignition-cap`.
        var freed = ThemeState.None with { IgnitionCount = 2 };
        ThemeIgnitionReport? ignited = null;
        for (var beat = 1; beat < 60 && ignited is null; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], freed, View(), sceneOpen: true, weights, beat, 11UL);
            Assert.NotEqual("ignition-cap", plan.Report.Sparks[0].Blocked);
            if (plan.Report.IgnitedTheme is not null)
            {
                ignited = plan.Report;
            }
        }

        Assert.NotNull(ignited);
        Assert.Equal(ThemeSlot.Dominant, ignited!.IgnitedSlot);
    }

    [Fact]
    public void TheSanctionedAndArcGates_RefuseASparkByFamily()
    {
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["stag-vixen"] = 1m,
            ["public-facade"] = 1m,
        };
        var stag = Spark("theme.stag-vixen.spark", "stag-vixen", "scene-transforming", "Both men are present.");

        // Â§4b: a sanctioned family cannot ignite before the husband's state supports it.
        var cold = View();
        cold.SetAgentDimension("ken", "disposition.compersion", 30m);
        var refused = ThemeIgnition.Plan([stag], ThemeState.None, cold, sceneOpen: true, weights, 5, 7UL);
        Assert.Equal("arc-gate:state:disposition.compersion", refused.Report.Sparks[0].Blocked);

        var warm = View();
        warm.SetAgentDimension("ken", "disposition.compersion", 55m);
        var supported = ThemeIgnition.Plan([stag], ThemeState.None, warm, sceneOpen: true, weights, 5, 7UL);
        Assert.Null(supported.Report.Sparks[0].Blocked);

        // Without a bound husband there is nothing to support it: refused by name, never guessed.
        var unbound = ThemeIgnition.Plan(
            [stag with { HusbandAgentId = null }],
            ThemeState.None,
            warm,
            sceneOpen: true,
            weights,
            5,
            7UL);
        Assert.Equal("arc-gate:state:disposition.compersion:no-husband", unbound.Report.Sparks[0].Blocked);

        // Â§4a: a discovery-facing family is refused once its arc has moved past it (here: confronted). THEME-MODEL
        // MIGRATION (2026-11-24): public-facade is the family this fixture uses; the deleted public-discovery had the same
        // rule and is not a theme any more.
        var facade = Spark("theme.public-facade.spark", "public-facade", "scene-transforming", null);
        var past = ThemeIgnition.Plan(
            [facade],
            ThemeState.None,
            View(),
            sceneOpen: false,
            weights,
            5,
            7UL,
            [Arc("arc.discovery", ("confrontation", "fact:1"))]);
        Assert.Equal("arc-gate:arc.discovery:past", past.Report.Sparks[0].Blocked);
    }

    [Fact]
    public void ThePlan_UsesItsOwnSelectIgniteStream_AndIsDeterministic()
    {
        var spark = Spark("theme.public-facade.spark", "public-facade", "scene-transforming", "Someone is watching.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["public-facade"] = 0.5m };
        var view = View();

        var first = ThemeIgnition.Plan([spark], ThemeState.None, view, sceneOpen: true, weights, 9, 42UL);
        var second = ThemeIgnition.Plan([spark], ThemeState.None, view, sceneOpen: true, weights, 9, 42UL);

        var draw = Assert.Single(first.Draws);
        Assert.Equal("select.ignite.9.theme.public-facade.spark", draw.StreamName);
        Assert.Equal(0L, draw.Index);
        Assert.DoesNotContain(first.Draws, d => d.StreamName == StoryletSelector.SelectStream);
        Assert.Equal(first.Report.Sparks[0].Roll, second.Report.Sparks[0].Roll);
        Assert.Equal(first.Report.Sparks[0].Caught, second.Report.Sparks[0].Caught);
        Assert.Equal(StoryletSelector.SelectStream, "director.select");
    }

    [Fact]
    public void TheSlots_GateTheClass_AndAllowASecondCompatibleTheme()
    {
        var dominant = ThemeState.None with
        {
            Live = [new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", 3, "pattern", 4)],
        };
        var compatible = Spark("theme.exhibitionism.spark", "exhibitionism", "scene-transforming", "Someone is watching.");
        var incompatible = Spark("theme.threesome-exclusion.spark", "threesome-exclusion", "scene-transforming", "The husband is outside.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["exhibitionism"] = 1m,
            ["threesome-exclusion"] = 1m,
        };

        // A transforming spark cannot ignite while a scene is open AND the second slot is blocked by compatibility: the
        // dominant facade theme is not compatible with threesome-exclusion.
        var midScene = ThemeIgnition.Plan([incompatible], dominant, View(),
            sceneOpen: true, weights, 5, 7UL);
        Assert.Equal("slots-full", midScene.Report.Sparks[0].Blocked);

        // Between scenes the exhibitionism spark may take the secondary slot beside the dominant facade theme
        // (compatible). The roll is a real stream draw, so try a few beats until it catches and then assert the slot.
        ThemeIgnitionReport? secondary = null;
        for (var beat = 5; beat < 30 && secondary is null; beat++)
        {
            var between = ThemeIgnition.Plan([compatible], dominant, View(),
                sceneOpen: false, weights, beat, 7UL);
            if (between.Report.IgnitedTheme is not null)
            {
                secondary = between.Report;
            }
        }

        Assert.NotNull(secondary);
        Assert.Equal("exhibitionism", secondary!.IgnitedTheme);
        Assert.Equal(ThemeSlot.Secondary, secondary.IgnitedSlot);

        // The exclusion theme is blocked by the compatibility table even though a slot is free.
        var rejected = ThemeIgnition.Plan([incompatible], dominant, View(),
            sceneOpen: false, weights, 5, 7UL);
        Assert.Null(rejected.Report.IgnitedTheme);
        Assert.Contains("slots-full", rejected.Report.Sparks[0].Blocked);
    }

    [Fact]
    public void TheAmbientClass_StillCannotIgniteMidScene()
    {
        var ambient = Spark("theme.wife-reawakening.spark", "wife-reawakening", "ambient", null);
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["wife-reawakening"] = 0.5m };

        var blocked = ThemeIgnition.Plan([ambient], ThemeState.None, View(), sceneOpen: true, weights, 5, 7UL);
        Assert.Equal("class-gate:between-scenes", blocked.Report.Sparks[0].Blocked);

        var between = ThemeIgnition.Plan([ambient], ThemeState.None, View(), sceneOpen: false, weights, 5, 7UL);
        Assert.Null(between.Report.Sparks[0].Blocked);
    }

    [Fact]
    public void TheDeadline_PausesWhileTheThemeCannotAct_UpToTheCap()
    {
        // LIVENESS (2026-11-22, changed expectation): the pause/deadline pair was retired with the chain, and the theme's
        // life is now bounded by its own act. A hundred paused beats no longer leave the theme holding the slot: at the
        // dud deadline (ignition + 6) it is released with the named reason and the slot comes back. The release is still
        // derived from the same facts plus the beat index; the paused window facts are not consulted.
        var facts = new List<Fact> { Ignited("public-facade", "dominant", 1) };
        for (var step = 2; step <= 101; step++)
        {
            facts.Add(Window("public-facade", ThemeIgnition.WindowPaused, step));
        }

        var deadline = ThemeIgnition.Read(facts, 1 + ThemeArc.DudBeats);
        Assert.Empty(deadline.Live);
        Assert.Equal(new[] { "public-facade" }, deadline.DudReleases);
        Assert.Equal(1 + ThemeArc.DudBeats + ThemeIgnition.CooldownBeats, deadline.CooldownUntil["public-facade"]);

        // The release is idempotent but the EVENT is the deadline beat: a later read releases it again (it is not live)
        // without re-listing the dud, so a per-beat counter cannot inflate.
        var later = ThemeIgnition.Read(facts, 102);
        Assert.Empty(later.Live);
        Assert.Empty(later.DudReleases);
        Assert.Equal(1 + ThemeArc.DudBeats + ThemeIgnition.CooldownBeats, later.CooldownUntil["public-facade"]);
    }

    [Fact]
    public void AnAmbientTheme_DudsAtTheDeadline_AndStillReleasesAtItsAfterStage()
    {
        var facts = new List<Fact> { Ignited("wife-reawakening", "dominant", 1, "ambient") };

        // LIVENESS (2026-11-22, changed expectation): the ambient class no longer gets an unbounded slow burn. An ambient
        // theme is still released at its after stage (below), but an ignited theme that lands no act within 6 beats gives
        // the slot back like every other class â€” the ambient theme is the one most likely to ignite into an empty night,
        // and holding the dominant slot for a hundred beats is the defect the liveness rule answers.
        var live = ThemeIgnition.Read(facts, ThemeArc.DudBeats);
        Assert.Single(live.Live);
        Assert.Empty(live.DudReleases);

        var dud = ThemeIgnition.Read(facts, 1 + ThemeArc.DudBeats);
        Assert.Empty(dud.Live);
        Assert.Equal(new[] { "wife-reawakening" }, dud.DudReleases);
        Assert.Equal(1 + ThemeArc.DudBeats + ThemeIgnition.CooldownBeats, dud.CooldownUntil["wife-reawakening"]);

        // Its after stage still releases it and starts the normal cooldown.
        var released = ThemeIgnition.Read([.. facts, Step("wife-reawakening", "after", 4)], 5);
        Assert.Empty(released.Live);
        Assert.Empty(released.DudReleases);
        Assert.Equal(4 + ThemeIgnition.CooldownBeats, released.CooldownUntil["wife-reawakening"]);
    }

    private static SparkCandidate Spark(string id, string theme, string themeClass, string? condition, string? husband = "ken")
    {
        var storylet = new StoryletEntry(
            id,
            1,
            new Storylet(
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
                ThemeCondition: condition));
        return new SparkCandidate(storylet, theme, themeClass, condition, true, null, "becky", "dean", husband);
    }

    private static DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState View()
    {
        var view = new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState();
        // EMERGENT-SELECTION (2026-11-23): the spark formulas read the husband's PRESENCE, so the fixture puts the three
        // in one room; without it every formula's husband half is 0 by design.
        view.SetPresence("becky", "living-room");
        view.SetPresence("dean", "living-room");
        view.SetPresence("ken", "living-room");
        view.SetAgentDimension("becky", "affect.arousal", 80m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("becky", "need.attention", 70m);
        view.SetAgentDimension("becky", "disposition.exhibitionism", 40m);
        view.SetAgentDimension("becky", "disposition.selfRegard", 50m);
        view.SetAgentDimension("becky", "disposition.receptivity", 40m);
        // Every dimension the eight spark formulas read: a FakeCelState throws on a missing key, so the fixture is total.
        view.SetAgentDimension("becky", "disposition.boundaryFirmness", 40m);
        view.SetAgentDimension("becky", "disposition.riskTolerance", 50m);
        view.SetAgentDimension("becky", "disposition.manipulativeness", 50m);
        view.SetAgentDimension("becky", "disposition.assertiveness", 50m);
        view.SetAgentDimension("becky", "disposition.warmth", 50m);
        // AWAKENING COMPLETE (2026-11-23): the awakening spark reads her standards and her need to come (the
        // self-reinforcing terms) and the lover's two technique numbers, and its husband half reads her neglect deficit.
        view.SetAgentDimension("becky", "disposition.standards", 80m);
        view.SetAgentDimension("becky", "need.climax", 50m);
        view.SetAgentDimension("becky", "need.toGive", 50m);
        view.SetAgentDimension("becky", "need.attentionDeficit", 0m);
        // SPARK CALIBRATION (2026-11-24): the awakening wife half now reads her guilt (the resistance the lover breaks
        // through), so the total fixture carries the number.
        view.SetAgentDimension("becky", "disposition.guiltProneness", 50m);
        // THE AFFAIR AND THE FLING (2026-11-23): theme 3 reads her appetite (`need.sexual`) and the habit of lying (the
        // count of `lied`); theme 4 reads her novelty and her disinhibition (`impulseControl` inverted). The fixture is
        // total for them, at the same neutral values the other formulas use.
        view.SetAgentDimension("becky", "need.sexual", 55m);
        view.SetAgentDimension("becky", "need.novelty", 55m);
        view.SetAgentDimension("becky", "disposition.impulseControl", 40m);
        view.SetAgentDimension("dean", "sex.oralSkill", 60m);
        view.SetAgentDimension("dean", "sex.sexualConfidence", 60m);
        view.SetAgentDimension("dean", "drive.pursuit", 70m);
        // The husband the sanctioned families read: warm enough for both gates, so a test that is about another gate
        // (the slots) is not refused by this one. A test about the gates overrides these. Attentiveness 20 makes the
        // inattention half 0.8, so the exhibitionism spark has a real product in the slot tests.
        // CUCKOLD COMPLETE (2026-11-23, changed expectation): humiliation is 60, not 30. Theme 7's ignition gate now
        // requires humiliation DOMINANT over compersion, and this fixture's compersion is 50, so the old 30 would have
        // made every fixture state refuse the cuckold spark by name before the gate the test is about.
        view.SetAgentDimension("ken", "disposition.compersion", 50m);
        view.SetAgentDimension("ken", "disposition.humiliation", 60m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        view.SetAgentDimension("ken", "disposition.encouragement", 0m);
        view.SetAgentDimension("ken", "disposition.voyeurism", 0m);
        view.SetAgentDimension("ken", "disposition.jealousy", 0m);
        view.SetAgentDimension("ken", "disposition.perceptiveness", 50m);
        view.SetAgentDimension("ken", "affect.jealousy", 10m);
        // GROUPED SCENES / THE COLLECTION (2026-11-23): theme 9's husband half reads his helplessness (assertiveness
        // inverted) as the alternative to his unawareness, so the fixture carries the number.
        view.SetAgentDimension("ken", "disposition.assertiveness", 50m);
        // STAG COMPLETE (2026-11-23): the stag spark's wife half reads the marriage dyad's own `love` (the model's
        // "trust" reading for the couple), so the fixture carries the couple dyad the genesis seed always creates.
        view.SetDyadDimension("becky", "ken", "love", 60m);
        return view;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static Fact Ignited(string theme, string slot, int step, string themeClass = "scene-transforming")
        => new(
            "fact:" + theme + ":" + step,
            ThemeIgnition.IgnitedFactType,
            Args(("theme", theme), ("slot", slot), ("class", themeClass), ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static Fact Window(string theme, string window, int step)
        => new(
            "fact:" + theme + ":window:" + step,
            ThemeIgnition.WindowFactType,
            Args(("theme", theme), ("window", window), ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    /// <summary>An HONOURED act window: the committed record that the theme's act landed on this step.</summary>
    private static Fact ActWindow(string theme, int step)
        => new(
            "fact:" + theme + ":act:" + step,
            ThemeIgnition.WindowFactType,
            Args(
                ("theme", theme),
                ("window", "act"),
                ("reservation", ThemeIgnition.ReservationHonoured),
                ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    /// <summary>A theme stage fact, carrying the dyad the release's scene check reads.</summary>
    private static Fact StepWithPair(string theme, string code, string a, string b, int step)
        => new(
            "fact:" + theme + ":step:" + step,
            ThemeIgnition.StepFactType,
            Args(("theme", theme), ("code", code), ("a", a), ("b", b)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static Fact Scene(string factType, string a, string b, int step)
        => new(
            "fact:" + factType + ":" + step,
            factType,
            Args(("a", a), ("b", b), ("scene", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static Fact Step(string theme, string code, int step)
        => new(
            "fact:" + theme + ":" + code + ":" + step,
            ThemeIgnition.StepFactType,
            Args(("theme", theme), ("code", code)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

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

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            args[pair.Key] = pair.Value;
        }

        return args;
    }

    private static SessionSettings Settings(IReadOnlyList<TendencySetting> tendencies)
        => DramaFixtures.Settings(tendencies: tendencies, tendencyInfluence: 0.5m);

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }
}
