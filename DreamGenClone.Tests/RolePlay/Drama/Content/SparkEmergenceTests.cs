using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// EMERGENT-SELECTION (2026-11-23, THEME-MODEL §1 principles 2-3): the spark pool is every theme bundle, each probability
/// is the wife score multiplied by the husband score, and the session's tendency list is only a small nudge. These are the
/// slice's level proofs (a) and (b) at the ignition pass's own API.
/// </summary>
public sealed class SparkEmergenceTests
{
    private const string ExhibitionSpark = "theme.exhibitionism.spark";

    [Fact]
    public void AHighProductIgnites_AndTheSameCastWithLowExhibitionismDoesNot_SameSeed()
    {
        // The same seed, the same beat, the same husband: only HER exhibitionism changes. The high cast must catch on a
        // beat whose roll the low cast misses; the streams are id-keyed, so the roll cannot be the reason they differ.
        var high = Cast(exhibitionism: 90m, thrill: 70m, selfRegard: 70m, attentiveness: 10m);
        var low = Cast(exhibitionism: 5m, thrill: 30m, selfRegard: 50m, attentiveness: 10m);
        var weights = Weights(("exhibitionism", 0.5m));
        var spark = Spark(ExhibitionSpark, "exhibitionism", "scene-transforming");

        for (var beat = 1; beat <= 120; beat++)
        {
            var caught = ThemeIgnition.Plan([spark], ThemeState.None, high, sceneOpen: false, weights, beat, 4242UL);
            if (caught.Report.IgnitedTheme is null)
            {
                continue;
            }

            var missed = ThemeIgnition.Plan([spark], ThemeState.None, low, sceneOpen: false, weights, beat, 4242UL);
            if (missed.Report.IgnitedTheme is not null)
            {
                continue;
            }

            // LEVEL PROOF (a): the high-product cast ignites and the low-exhibitionism cast does not, same seed/beat.
            var highSpark = caught.Report.Sparks[0];
            var lowSpark = missed.Report.Sparks[0];
            Assert.True(highSpark.Caught);
            Assert.False(lowSpark.Caught);
            Assert.True(highSpark.Product > lowSpark.Product);
            Assert.True(highSpark.Probability > lowSpark.Probability);
            Assert.True(lowSpark.Roll >= lowSpark.Probability, "the low cast must have MISSED on its own roll");
            Assert.NotNull(caught.Report.IgnitedTheme);
            return;
        }

        Assert.Fail("no beat in 120 had between-probability rolls, so the proof could not be measured");
    }

    [Fact]
    public void AnEmptyTendencyList_DoesNotPreventIgnition_AndIsExactlyFactorOne()
    {
        // LEVEL PROOF (b): no tendency selected is an empty list. The pool and the formula are unchanged; the nudge is 1.
        var cast = Cast(exhibitionism: 90m, thrill: 70m, selfRegard: 70m, attentiveness: 10m);
        var spark = Spark(ExhibitionSpark, "exhibitionism", "scene-transforming");
        var empty = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var zeroWeight = Weights(("exhibitionism", 0m));

        ThemeIgnitionReport? caught = null;
        for (var beat = 1; beat <= 120 && caught is null; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], ThemeState.None, cast, sceneOpen: false, empty, beat, 77UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                caught = plan.Report;
            }
        }

        Assert.NotNull(caught);
        var journaled = caught!.Sparks[0];
        Assert.True(journaled.Caught);
        Assert.True(journaled.Probability > 0m);
        // The empty list and an explicit zero weight are the same probability: T is 0 either way.
        var withZero = ThemeIgnition.Plan([spark], ThemeState.None, cast, sceneOpen: false, zeroWeight, 3, 77UL);
        var withEmpty = ThemeIgnition.Plan([spark], ThemeState.None, cast, sceneOpen: false, empty, 3, 77UL);
        Assert.Equal(withEmpty.Report.Sparks[0].Probability, withZero.Report.Sparks[0].Probability);
        Assert.Equal(1m, ThemeIgnition.TendencyNudge(0m));
    }

    [Fact]
    public void ThePoolIsEveryThemeBundle_WhateverTheTendencyListHolds()
    {
        // THEME-MODEL MIGRATION (2026-11-24): the model's NINE themes, one spark each, an EMPTY tendency list: every
        // family is still tested (and therefore can ignite). The Party's (now empty) list is not the pool and cannot be
        // the reason a family is absent.
        string[] families =
        [
            "exhibitionism", "public-facade", "affair", "fling", "wife-reawakening", "stag-vixen",
            "threesome-exclusion", "competition", "collection",
        ];
        var sparks = new List<SparkCandidate>(families.Length);
        foreach (var family in families)
        {
            var themeClass = family == "wife-reawakening" ? "ambient" : "scene-transforming";
            sparks.Add(Spark("theme." + family + ".spark", family, themeClass));
        }

        var plan = ThemeIgnition.Plan(
            sparks,
            ThemeState.None,
            Cast(90m, 70m, 70m, 10m),
            sceneOpen: false,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            9,
            2026UL);

        Assert.Equal(families.Length, plan.Report.Sparks.Count);
        foreach (var family in families)
        {
            Assert.Contains(
                plan.Report.Sparks,
                spark => string.Equals(spark.Theme, family, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TheJournalCarriesTheWifeScoreTheHusbandScoreTheProductTheRollAndTheCatch()
    {
        var spark = Spark(ExhibitionSpark, "exhibitionism", "scene-transforming");
        var weights = Weights(("exhibitionism", 0.5m));
        var cast = Cast(exhibitionism: 80m, thrill: 60m, selfRegard: 50m, attentiveness: 20m);

        ThemeIgnitionReport? report = null;
        for (var beat = 1; beat <= 120 && report is null; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], ThemeState.None, cast, sceneOpen: false, weights, beat, 99UL);
            report = plan.Report.Sparks[0].Caught ? plan.Report : null;
        }

        Assert.NotNull(report);
        var line = report!.Sparks[0];
        Assert.True(line.WifeScore > 0m);
        Assert.True(line.HusbandScore > 0m);
        Assert.Equal(line.WifeScore * line.HusbandScore, line.Product);
        // SPARK CALIBRATION (2026-11-24, changed expectation): the journaled probability is the product times the
        // family's prior (p = Prior * 0.75 * W * H * nudge); the raw product and the two halves are unchanged.
        Assert.Equal(
            ThemeIgnition.PriorProbability(
                line.WifeScore,
                line.HusbandScore,
                0.5m,
                SparkFormulas.For("exhibitionism").Prior),
            line.Probability);
        Assert.InRange(line.Roll, 0m, 1m);
        Assert.True(line.Caught);
        Assert.NotNull(line.WifeCel);
        Assert.NotNull(line.HusbandCel);
        Assert.Contains("wife=", report.Summary(), StringComparison.Ordinal);
        Assert.Contains("husband=", report.Summary(), StringComparison.Ordinal);
        Assert.Contains("product=", report.Summary(), StringComparison.Ordinal);
        Assert.Contains("roll=", report.Summary(), StringComparison.Ordinal);
        Assert.Contains("caught", report.Summary(), StringComparison.Ordinal);
    }

    [Fact]
    public void AHusbandWhoIsAbsent_OrPerfectlyAttentive_IsAZeroOnTheExhibitionismHalf()
    {
        var formula = SparkFormulas.For("exhibitionism");

        var absent = Cast(90m, 70m, 70m, 10m);
        absent.RemovePresence("ken");
        Assert.Equal(0m, formula.HusbandScore(absent, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(0.9m, 0m, 1m));

        var attentive = Cast(90m, 70m, 70m, attentiveness: 100m);
        Assert.Equal(0m, formula.HusbandScore(attentive, Bindings()));
        Assert.Equal(0m, ThemeIgnition.Probability(formula.WifeScore(attentive, Bindings()), 0m, 1m));
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FakeCelState Cast(decimal exhibitionism, decimal thrill, decimal selfRegard, decimal attentiveness)
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");
        state.SetPresence("dean", "living-room");
        state.SetPresence("ken", "living-room");
        state.SetAgentDimension("becky", "disposition.exhibitionism", exhibitionism);
        state.SetAgentDimension("becky", "affect.thrill", thrill);
        state.SetAgentDimension("becky", "disposition.selfRegard", selfRegard);
        state.SetAgentDimension("becky", "disposition.receptivity", 50m);
        state.SetAgentDimension("becky", "disposition.boundaryFirmness", 40m);
        state.SetAgentDimension("becky", "disposition.riskTolerance", 50m);
        state.SetAgentDimension("becky", "disposition.manipulativeness", 50m);
        state.SetAgentDimension("becky", "disposition.assertiveness", 50m);
        state.SetAgentDimension("becky", "disposition.warmth", 50m);
        // AWAKENING COMPLETE (2026-11-23): the awakening spark's wife half reads her standards and her need to come, its
        // husband half reads her neglect deficit, and its "skilled lover" term reads the other man's technique numbers.
        state.SetAgentDimension("becky", "disposition.standards", 80m);
        state.SetAgentDimension("becky", "need.climax", 50m);
        state.SetAgentDimension("becky", "need.toGive", 50m);
        state.SetAgentDimension("becky", "need.attentionDeficit", 0m);
        // SPARK CALIBRATION (2026-11-24): the awakening wife half now reads her guilt (the wall the lover breaks through).
        state.SetAgentDimension("becky", "disposition.guiltProneness", 50m);
        // THE AFFAIR AND THE FLING (2026-11-23): theme 3 reads her appetite and theme 4 her novelty and disinhibition;
        // the fixture is total for both, as it is for every other family's readings.
        state.SetAgentDimension("becky", "need.sexual", 55m);
        state.SetAgentDimension("becky", "need.novelty", 55m);
        state.SetAgentDimension("becky", "disposition.impulseControl", 40m);
        // SPARK PRESENCE FIX / COMPETITION CALIBRATION (2026-11-24): the competition wife half reads her pursuit drive.
        state.SetAgentDimension("becky", "drive.pursuit", 55m);
        state.SetAgentDimension("dean", "sex.oralSkill", 60m);
        state.SetAgentDimension("dean", "sex.sexualConfidence", 60m);
        state.SetAgentDimension("ken", "disposition.attentiveness", attentiveness);
        state.SetAgentDimension("ken", "disposition.compersion", 50m);
        state.SetAgentDimension("ken", "disposition.encouragement", 0m);
        state.SetAgentDimension("ken", "disposition.humiliation", 30m);
        state.SetAgentDimension("ken", "disposition.jealousy", 0m);
        state.SetAgentDimension("ken", "disposition.perceptiveness", 50m);
        // COLLECTION (theme 9): its husband half reads helplessness as the alternative to unawareness, and the pool test
        // now evaluates every theme's halves even when the second suitor is unbound.
        state.SetAgentDimension("ken", "disposition.assertiveness", 50m);
        state.SetAgentDimension("ken", "affect.jealousy", 10m);
        // STAG COMPLETE (2026-11-23): the stag spark's wife half reads the marriage dyad's own `love`, so the fixture
        // carries the couple dyad genesis always creates (a missing one is a CEL runtime error, not a low score).
        state.SetDyadDimension("becky", "ken", "love", 60m);
        return state;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static SortedDictionary<string, decimal> Weights(params (string Family, decimal Weight)[] weights)
    {
        var map = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (family, weight) in weights)
        {
            map[family] = weight;
        }

        return map;
    }

    private static SparkCandidate Spark(string id, string theme, string themeClass)
    {
        var storylet = new StoryletEntry(
            id,
            1,
            new Storylet(
                new StoryletInitiator("wife", null),
                new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
                [
                    new StoryletRole("wife", "true", true, 0),
                    new StoryletRole("other", "true", true, 1),
                    new StoryletRole("husband", "true", true, 2),
                ],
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
                ThemeCondition: "Someone is watching."));
        return new SparkCandidate(storylet, theme, themeClass, "Someone is watching.", true, null, "becky", "dean", "ken");
    }
}
