using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// SPARK CALIBRATION (2026-11-24): the deterministic before/after matrix the operator asked for instead of another
/// rendered sweep. It builds one archetypal cast per intended theme from the REAL pack (the presets' range midpoints, the
/// engine's seed defaults and seed rules, the character definitions' projected body/technique attributes, the marriage
/// preset's dyad love and the derived directional attraction), evaluates every family's real CEL halves through
/// <see cref="SparkFormulas"/>, and ranks the products.
/// <para>
/// <b>What is deterministic here.</b> No RNG: every preset value is the midpoint of the range the pack declares, the
/// need/affect values are the pack's own <c>seed.*</c> GenesisRule values, the body/technique numbers are the character
/// definition's projected attributes (a blank attribute is <see cref="PhysicalAttributesMapping.BlankDefault"/>), and the
/// marriage dyad's love is the midpoint of the marriage preset's role range. The tendency list is EMPTY, which is the
/// <c>--no-tendencies</c> base mode: <c>T = 0</c>, so the probability is exactly
/// <c>0.75 * W * H</c>. The cast table is the operator's eight archetypes; the control must not reach the catch
/// threshold and no theme may be a guaranteed pick.
/// </para>
/// <para>
/// <b>Why a test and not a tool.</b> The matrix reads the shipped pack and the shipped formulas through the same loaders
/// and evaluator the engine uses, so it cannot drift into a second implementation of the formula. The table it prints is
/// the measurement; the assertions are the level proofs (a)-(d): the intended family is rank 1-2 in every cast and clears
/// the catch threshold, the control stays below it, exhibitionism outranks fling and cuckold outranks stag, and no theme
/// is near-certain.
/// </para>
/// </summary>
public sealed class ThemeCalibrationMatrixTests
{
    /// <summary>
    /// The calibration's catch bar: a family at or above this p is a real chance on a beat (roughly one catch in five
    /// rolls, so a 30-beat night is expected to see it), and one below it is a lottery. The control's ceiling is
    /// deliberately below it.
    /// </summary>
    public const decimal CatchThreshold = 0.18m;

    /// <summary>The control's ceiling: a cast of a devoted wife and an attentive husband must stay under this p.</summary>
    public const decimal ControlCeiling = 0.10m;

    /// <summary>No theme may approach certainty: the product scale's own ceiling is 0.92, but a calibrated family stops far below it.</summary>
    public const decimal NoGuaranteedPick = 0.70m;

    private readonly ITestOutputHelper _output;

    public ThemeCalibrationMatrixTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void TheMatrix_PrintsEveryThemeAndRanksTheIntendedFamily()
    {
        var matrix = Build();

        foreach (var cast in matrix)
        {
            _output.WriteLine("== " + cast.Cast.Name + " (intended: " + (cast.Cast.Intended ?? "nothing") + ")");
            _output.WriteLine("   rank  reach  family                     W       H       p       reachRank");
            foreach (var row in cast.Rows)
            {
                _output.WriteLine(
                    $"   {row.Rank,4}  {(row.Reachable ? "yes" : "no "),5}  {row.Family,-26} {row.WifeScore:0.0000}  "
                    + $"{row.HusbandScore:0.0000}  {row.Probability:0.0000}  {row.ReachRank,4}");
            }

            _output.WriteLine("   values:");
            foreach (var line in cast.Inputs)
            {
                _output.WriteLine("     " + line);
            }
        }
    }

    [Fact]
    public void LevelProofA_TheIntendedFamilyRanksTopTwoInEveryCast_AndClearsTheCatchThreshold()
    {
        foreach (var cast in Build())
        {
            if (cast.Cast.Intended is null)
            {
                continue;
            }

            var intended = cast.Rows.Single(row => row.Family == cast.Cast.Intended);
            var alternative = cast.Cast.Alternative is null
                ? null
                : cast.Rows.Single(row => row.Family == cast.Cast.Alternative);
            var best = alternative is not null && alternative.Reachable
                && (!intended.Reachable || alternative.ReachRank < intended.ReachRank)
                ? alternative
                : intended;

            Assert.True(
                best.Reachable,
                $"{cast.Cast.Name}: the intended family ('{best.Family}') is not reachable on the cast's spark "
                + $"precondition:\n{Table(cast)}");
            Assert.True(
                best.ReachRank <= 2,
                $"{cast.Cast.Name}: the intended family ('{best.Family}') ranks {best.ReachRank} among reachable "
                + $"families, not 1-2:\n{Table(cast)}");
            Assert.True(
                best.Probability >= CatchThreshold,
                $"{cast.Cast.Name}: the intended family ('{best.Family}') p={best.Probability:0.0000} does not clear "
                + $"{CatchThreshold:0.00}:\n{Table(cast)}");
        }
    }

    [Fact]
    public void LevelProofB_TheControlCast_StaysBelowTheControlCeiling()
    {
        var control = Build().Single(cast => cast.Cast.Name == "control");
        var top = control.Rows[0];
        Assert.True(
            top.Probability < ControlCeiling,
            $"the control cast reaches p={top.Probability:0.0000} on '{top.Family}', at or above the "
            + $"{ControlCeiling:0.00} ceiling:\n{Table(control)}");
        Assert.True(
            control.Cast.Intended is null,
            "the control cast must not declare an intended theme");
    }

    [Fact]
    public void LevelProofC_NoThemeIsAGuaranteedPick_AndTheIntendedFieldSpreads()
    {
        foreach (var cast in Build())
        {
            var top = cast.Rows[0];
            Assert.True(
                top.Probability < NoGuaranteedPick,
                $"{cast.Cast.Name}: '{top.Family}' is p={top.Probability:0.0000}, a near-certain pick:\n{Table(cast)}");

            // The ranking must be a RANKING: the top family is strictly ahead of the second, so the table is not a
            // field of ties that only a draw order separates.
            Assert.True(
                cast.Rows[0].Probability > cast.Rows[1].Probability,
                $"{cast.Cast.Name}: the top two families tie at p={top.Probability:0.0000}:\n{Table(cast)}");

            var reachable = cast.Rows.Where(row => row.Reachable).ToList();
            Assert.True(
                reachable.Count >= 2,
                $"{cast.Cast.Name}: fewer than two reachable families, so the theme field is empty:\n{Table(cast)}");
            Assert.True(
                reachable[0].Probability > reachable[1].Probability,
                $"{cast.Cast.Name}: the top two REACHABLE families tie at p={reachable[0].Probability:0.0000}:\n{Table(cast)}");
        }
    }

    [Fact]
    public void LevelProofD_ExhibitionismOutranksFling_AndCuckoldOutranksStag()
    {
        var matrix = Build();

        var exhibitionist = matrix.Single(cast => cast.Cast.Name == "exhibitionist");
        var exhibitionism = exhibitionist.Rows.Single(row => row.Family == "exhibitionism");
        var fling = exhibitionist.Rows.Single(row => row.Family == "fling");
        Assert.True(
            exhibitionism.Probability > fling.Probability,
            $"exhibitionism p={exhibitionism.Probability:0.0000} must outrank fling p={fling.Probability:0.0000} "
            + $"for the exhibitionist cast:\n{Table(exhibitionist)}");

        var humiliating = matrix.Single(cast => cast.Cast.Name == "cuckold");
        var cuckold = humiliating.Rows.Single(row => row.Family == "threesome-exclusion");
        var stag = humiliating.Rows.Single(row => row.Family == "stag-vixen");
        Assert.True(
            cuckold.Probability > stag.Probability,
            $"cuckold p={cuckold.Probability:0.0000} must outrank stag p={stag.Probability:0.0000} for the "
            + $"humiliating cast:\n{Table(humiliating)}");
    }

    [Fact]
    public void TheProbabilityExpression_IsStillTheProductOfTheTwoHalves_NoTendency()
    {
        // The calibration moves TERM WEIGHTS, never the expression: with the empty tendency list the factor is 1 and p is
        // exactly 0.75 * W * H (the product scale), clamped by the ceiling. This pins the formula the matrix measures.
        Assert.Equal(1m, ThemeIgnition.TendencyNudge(0m));
        Assert.Equal(0.75m * 0.44m * 0.60m, ThemeIgnition.Probability(0.44m, 0.60m, 0m));
        Assert.Equal(0m, ThemeIgnition.Probability(0m, 1m, 0m));
        Assert.Equal(0m, ThemeIgnition.Probability(1m, 0m, 0m));
    }

    [Fact]
    public void LevelProofE_CompetitionClearsTheCatchBarForTheCuriousTwoSuitorCast()
    {
        // COMPETITION START FIX (2026-11-24): the measured two-suitor night is `wife.curious` + the two suitors, with
        // one suitor in the room and the second off stage. The spark still reads BOTH men (ReadsSecondOther), but the
        // ENTRY is one-on-one; the p must clear the catch bar. The 8-cast matrix (whose competition cast is the reserved
        // wife) is asserted separately and is unchanged.
        var cast = new CalibrationCast(
            "competition-curious",
            "wife.curious",
            "sexself.balanced",
            "husband.distracted",
            "om.charmer",
            "om.rival",
            "marriage.routine",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "competition",
            null);
        var result = Measure(cast);
        var competition = result.Rows.Single(row => row.Family == "competition");
        _output.WriteLine(
            $"competition-curious: W={competition.WifeScore:0.0000} H={competition.HusbandScore:0.0000} "
            + $"p={competition.Probability:0.0000} reach={competition.Reachable} rank={competition.Rank}");
        Assert.True(
            competition.Probability >= CatchThreshold,
            $"the curious two-suitor competition p={competition.Probability:0.0000} does not clear "
            + $"{CatchThreshold:0.00}:\n{Table(result)}");
        Assert.True(competition.Probability > 0m);
    }

    // ── the matrix ────────────────────────────────────────────────────────────────────────────────────────────────

    internal static IReadOnlyList<CastResult> Build()
    {
        var result = new List<CastResult>(Casts.Length);
        foreach (var cast in Casts)
        {
            result.Add(Measure(cast));
        }

        return result;
    }

    private static CastResult Measure(CalibrationCast cast)
    {
        var wife = Profile(cast.WifePersonality, cast.WifeSexualSelf, cast.WifeCharacter);
        var husband = Profile(cast.HusbandPersonality, null, cast.HusbandCharacter);
        var other = Profile(cast.OtherPersonality, null, cast.OtherCharacter);
        var other2 = Profile(cast.Other2Personality, null, cast.Other2Character);
        var love = MarriageLove(cast.Marriage);

        var state = new FakeCelState();
        foreach (var agent in new[] { Wife, Husband, Other, Other2 })
        {
            state.SetPresence(agent, "living-room");
            state.SetLocationPrivacy(agent, 50m);
        }

        if (string.Equals(cast.OtherPersonality, "om.old-flame", StringComparison.Ordinal))
        {
            // THE AFFAIR AND THE FLING: the old flame starts the night with the dyad's history already in place. It is
            // the one fact that makes the affair spark reachable and the fling spark ineligible, so the matrix's
            // reachability column is the same state the engine's own spark precondition reads.
            state.AddFact(
                "lovers-before",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Wife,
                    ["b"] = Other,
                },
                clockMinute: 0);
        }

        foreach (var pair in wife)
        {
            state.SetAgentDimension(Wife, pair.Key, pair.Value);
        }

        foreach (var pair in husband)
        {
            state.SetAgentDimension(Husband, pair.Key, pair.Value);
        }

        foreach (var pair in other)
        {
            state.SetAgentDimension(Other, pair.Key, pair.Value);
        }

        foreach (var pair in other2)
        {
            state.SetAgentDimension(Other2, pair.Key, pair.Value);
        }

        state.SetDyadDimension(Wife, Husband, "love", love);
        // The engine's own derivation of the directional click, without the seeded spread and the compatibility
        // chemistry: the matrix's state is an archetype, so the mean click is the honest reading of the pack's inputs.
        state.SetDyadDimension(
            Wife,
            Other,
            "attraction",
            GenesisAttraction.BaseAttraction(
                Seed(Wife, "wife", cast.WifePersonality, cast.WifeSexualSelf, wife),
                Seed(Other, "other", cast.OtherPersonality, "sexself.balanced", other)));
        state.SetDyadDimension(
            Wife,
            Other2,
            "attraction",
            GenesisAttraction.BaseAttraction(
                Seed(Wife, "wife", cast.WifePersonality, cast.WifeSexualSelf, wife),
                Seed(Other2, "other2", cast.Other2Personality, "sexself.balanced", other2)));

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["husband"] = Husband,
            ["other"] = Other,
            ["other2"] = Other2,
        };

        var rows = new List<ThemeRow>(SparkFormulas.All.Count);
        foreach (var formula in SparkFormulas.All)
        {
            var wifeScore = formula.WifeScore(state, bindings);
            var husbandScore = formula.HusbandScore(state, bindings);
            rows.Add(new ThemeRow(
                formula.Family,
                0,
                0,
                wifeScore,
                husbandScore,
                ThemeIgnition.PriorProbability(wifeScore, husbandScore, 0m, formula.Prior),
                Reachable(formula.Family, state, bindings)));
        }

        rows.Sort(static (left, right) =>
        {
            var probability = right.Probability.CompareTo(left.Probability);
            return probability != 0 ? probability : string.CompareOrdinal(left.Family, right.Family);
        });
        for (var index = 0; index < rows.Count; index++)
        {
            rows[index] = rows[index] with { Rank = index + 1 };
        }

        // The engine ranks only reachable sparks (the spark's own precondition is the first gate), so the calibration's
        // "rank 1-2" is the REACHABLE rank: a family with a high product but an ineligible spark cannot take a slot.
        var reachable = rows
            .Where(row => row.Reachable)
            .OrderByDescending(row => row.Probability)
            .ThenBy(row => row.Family, StringComparer.Ordinal)
            .ToList();
        for (var index = 0; index < reachable.Count; index++)
        {
            var reachRank = index + 1;
            rows[rows.FindIndex(row => row.Family == reachable[index].Family)] =
                rows[rows.FindIndex(row => row.Family == reachable[index].Family)] with { ReachRank = reachRank };
        }

        var inputs = new List<string>();
        foreach (var (role, profile) in new[]
                 {
                     ("wife", wife), ("husband", husband), ("other", other), ("other2", other2),
                 })
        {
            inputs.Add(role + ": " + string.Join(
                ", ",
                profile.Select(pair => pair.Key + "=" + pair.Value.ToString("0.##", CultureInfo.InvariantCulture))));
        }

        inputs.Add("dyad(wife,husband).love=" + love.ToString("0.##", CultureInfo.InvariantCulture));
        inputs.Add("dyad(wife,other).attraction=" + state.DyadDimension(Wife, Other, "attraction").ToString("0.##", CultureInfo.InvariantCulture));
        inputs.Add("dyad(wife,other2).attraction=" + state.DyadDimension(Wife, Other2, "attraction").ToString("0.##", CultureInfo.InvariantCulture));

        return new CastResult(cast, rows, inputs);
    }

    private static SortedDictionary<string, decimal> Profile(
        string personality,
        string? sexualSelf,
        string characterId)
    {
        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var range in Preset(personality).Ranges)
        {
            dimensions[range.Path] = Midpoint(range);
        }

        if (sexualSelf is not null)
        {
            // B-193 section 2 precedence: the sexual self is the more specific statement about a sexual dimension.
            foreach (var range in Preset(sexualSelf).Ranges)
            {
                dimensions[range.Path] = Midpoint(range);
            }
        }

        var definition = Character(characterId);
        foreach (var scale in PhysicalAttributesMapping.All)
        {
            if (!dimensions.ContainsKey(scale.Dimension))
            {
                dimensions[scale.Dimension] = PhysicalAttributesMapping
                    .Project(scale.Dimension, definition.PhysicalAttributes)
                    .Value;
            }
        }

        foreach (var pair in NeutralDefaults)
        {
            if (!dimensions.ContainsKey(pair.Key))
            {
                dimensions[pair.Key] = pair.Value;
            }
        }

        // The pack's seed rules are applied AFTER the preset sample by GenesisDraftBuilder.ApplySeedRules, so they win.
        foreach (var pair in SeedRules)
        {
            dimensions[pair.Key] = pair.Value;
        }

        return dimensions;
    }

    private static decimal Midpoint(DimensionRange range) => (range.Min + range.Max) / 2m;

    private static decimal MarriageLove(string marriageId)
    {
        var preset = Preset(marriageId);
        var couple = preset.Couple
            ?? throw new InvalidOperationException($"'{marriageId}' is not a Marriage preset.");
        foreach (var role in couple.Love)
        {
            if (string.Equals(role.Role, "wife", StringComparison.Ordinal))
            {
                return Midpoint(new DimensionRange("love", role.Range.Min, role.Range.Max));
            }
        }

        throw new InvalidOperationException($"'{marriageId}' declares no wife love range.");
    }

    /// <summary>
    /// The family's spark precondition on the matrix's state, evaluated by the real CEL evaluator. It is the selector's
    /// first gate (the spark is not even tested when it is false), so the calibration ranks only the families that could
    /// take a slot; the printed table still shows every family's p, reachable or not.
    /// </summary>
    private static bool Reachable(
        string family,
        FakeCelState state,
        IReadOnlyDictionary<string, object> bindings)
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", "theme." + family + ".spark.md");
        if (!File.Exists(path))
        {
            return false;
        }

        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var spark = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        var value = CelEvaluator.Evaluate(CelParser.Parse(spark.Preconditions), state, bindings);
        return value is bool reachable && reachable;
    }

    private static CharacterPreset Preset(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", id + ".md")));
        return (CharacterPreset)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static CharacterDefinition Character(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", id + ".md")));
        return (CharacterDefinition)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static AgentSeed Seed(
        string agentId,
        string role,
        string personality,
        string sexualSelf,
        SortedDictionary<string, decimal> dimensions)
        => new(
            agentId,
            role,
            AgentControl.Engine,
            true,
            agentId,
            "char." + agentId,
            new GenesisPresetRefs(personality, sexualSelf, null),
            dimensions,
            [],
            [],
            [],
            [],
            [],
            "voice");

    private static string Table(CastResult cast)
        => string.Join(
            "\n",
            cast.Rows.Select(row =>
                $"  {row.Rank}. {row.Family,-26} reach={(row.Reachable ? "yes" : "no ")} reachRank={row.ReachRank} "
                + $"W={row.WifeScore:0.0000} H={row.HusbandScore:0.0000} p={row.Probability:0.0000}"));

    // ── the engine defaults the matrix follows ───────────────────────────────────────────────────────────────────

    private const string Wife = "wife";
    private const string Husband = "husband";
    private const string Other = "other";
    private const string Other2 = "other2";

    /// <summary>
    /// GenesisDraftBuilder's neutral seed defaults: the value written when no preset range and no body attribute supplies
    /// the path. The zero values are the ones that switch a theme's optional side OFF (0 compersion, encouragement,
    /// humiliation, voyeurism, jealousy, exhibitionism, attention deficit), never a state the night was not given.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, decimal> NeutralDefaults =
        new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.attentiveness"] = 50m,
            ["disposition.perceptiveness"] = 50m,
            ["disposition.jealousy"] = 0m,
            ["disposition.compersion"] = 0m,
            ["disposition.voyeurism"] = 0m,
            ["disposition.encouragement"] = 0m,
            ["disposition.humiliation"] = 0m,
            ["disposition.exhibitionism"] = 0m,
            ["disposition.warmth"] = 50m,
            ["disposition.riskTolerance"] = 50m,
            ["disposition.manipulativeness"] = 50m,
            ["disposition.receptivity"] = 50m,
            ["disposition.discretion"] = 50m,
            ["disposition.assertiveness"] = 50m,
            ["disposition.boundaryFirmness"] = 50m,
            ["disposition.conscience"] = 50m,
            ["disposition.selfRegard"] = 50m,
            ["disposition.standards"] = 50m,
            ["need.climax"] = 50m,
            ["need.toGive"] = 50m,
            ["need.attentionDeficit"] = 0m,
            ["refusalBump"] = 0m,
            ["betrayalGravity"] = 0m,
            ["disposition.acceptance"] = 0m,
            ["affect.oversensitivity"] = 0m,
            ["memory.lastFinishIntensity"] = 0m,
        };

    /// <summary>
    /// D-064 (2026-11-26): the fixed affect baseline this matrix uses for its synthetic casts. The pack's affect seeds are now
    /// CEL expressions over the agent's own dimensions, which this calibration harness cannot evaluate; the matrix exists to
    /// rank the THEME formulas, and genesis derivation is covered by the genesis tests.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, decimal> CalibrationAffectBaseline =
        new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["affect.arousal"] = 25m,
            ["affect.tension"] = 25m,
            ["affect.thrill"] = 30m,
            ["affect.guilt"] = 10m,
            ["affect.jealousy"] = 10m,
            ["affect.intoxication"] = 0m,
            ["affect.confidence"] = 50m,
        };

    /// <summary>The pack's seed rules: the real <c>target -&gt; value</c> pairs GenesisDraftBuilder applies to every agent.</summary>
    private static readonly IReadOnlyDictionary<string, decimal> SeedRules = LoadSeedRules();

    private static IReadOnlyDictionary<string, decimal> LoadSeedRules()
    {
        var result = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "GenesisRule");
        foreach (var file in Directory.EnumerateFiles(directory, "seed.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var rule = (GenesisRule)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (rule.RuleKind is not (GenesisRuleKind.NeedSeed or GenesisRuleKind.AffectSeed))
            {
                continue;
            }

            if (rule.Target is null || rule.Value is null)
            {
                throw new InvalidOperationException($"seed rule '{entry.EntryId}' has no target/value.");
            }

            // D-064 (2026-11-26): the affect seeds are CEL expressions over the agent's own dimensions, so this matrix cannot
            // read them as numbers. The matrix calibrates the THEME-RANKING formulas on synthetic casts, so it uses the fixed
            // baseline these seeds used to be; genesis derives affect from disposition and is covered by the genesis tests.
            if (decimal.TryParse(rule.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var literal))
            {
                result[rule.Target] = literal;
                continue;
            }

            if (!CalibrationAffectBaseline.TryGetValue(rule.Target, out var baseline))
            {
                throw new InvalidOperationException(
                    $"seed rule '{entry.EntryId}' is an expression ('{rule.Value}') and the calibration matrix has no "
                    + "baseline for it; add one deliberately rather than letting the matrix invent a value.");
            }

            result[rule.Target] = baseline;
        }

        return result;
    }

    // ── the eight archetypal casts ───────────────────────────────────────────────────────────────────────────────

    internal static readonly CalibrationCast[] Casts =
    [
        new(
            "exhibitionist",
            "wife.uninhibited",
            "sexself.exhibitionist",
            "husband.oblivious",
            "om.charmer",
            "om.rival",
            "marriage.routine",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "exhibitionism",
            "public-facade"),
        new(
            "affair",
            "wife.drifting",
            "sexself.high-libido",
            "husband.distracted",
            "om.old-flame",
            "om.rival",
            "marriage.neglected",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "affair",
            null),
        new(
            "fling",
            "wife.curious",
            "sexself.balanced",
            "husband.distracted",
            "om.charmer",
            "om.rival",
            "marriage.routine",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "fling",
            null),
        new(
            "awakening",
            "wife.devoted",
            "sexself.high-libido",
            "husband.distracted",
            "om.experienced",
            "om.rival",
            "marriage.neglected",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "wife-reawakening",
            null),
        new(
            "stag",
            "wife.uninhibited",
            "sexself.swinger",
            "husband.participant",
            "om.charmer",
            "om.rival",
            "marriage.warm",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "stag-vixen",
            null),
        new(
            "cuckold",
            "wife.calculating",
            "sexself.cuckold",
            "husband.yielding",
            "om.dominant",
            "om.rival",
            "marriage.cold-war",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "threesome-exclusion",
            null),
        new(
            "competition",
            "wife.reserved",
            "sexself.balanced",
            "husband.oblivious",
            "om.charmer",
            "om.rival",
            "marriage.routine",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            "competition",
            "collection"),
        new(
            "control",
            "wife.devoted",
            "sexself.balanced",
            "husband.caring",
            "om.nice-guy",
            "om.awkward",
            "marriage.warm",
            "char.becky",
            "char.party-husband",
            "char.dean",
            "char.dean",
            null,
            null),
    ];

    internal sealed record CalibrationCast(
        string Name,
        string WifePersonality,
        string WifeSexualSelf,
        string HusbandPersonality,
        string OtherPersonality,
        string Other2Personality,
        string Marriage,
        string WifeCharacter,
        string HusbandCharacter,
        string OtherCharacter,
        string Other2Character,
        string? Intended,
        string? Alternative);

    internal sealed record ThemeRow(
        string Family,
        int Rank,
        int ReachRank,
        decimal WifeScore,
        decimal HusbandScore,
        decimal Probability,
        bool Reachable);

    internal sealed record CastResult(
        CalibrationCast Cast,
        IReadOnlyList<ThemeRow> Rows,
        IReadOnlyList<string> Inputs);
}
