using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// 2026-11-21, defect 2(b): the refractory. After a committed <c>finish(a=other)</c> the finish family requires a
/// recovery, expressed in BEATS (committed steps) over <c>agent(other).sex.recovery</c>, never in minutes. The measured
/// night committed nine ladder beats with no finish fact while the prose narrated him finishing repeatedly; the fix
/// counts the climax and then holds the next one back for the man's own recovery.
/// </summary>
public sealed class RefractoryTests
{
    /// <summary>
    /// The expression, evaluated for the six authored recovery levels: 100 -> 2.0 beats, 85 -> 3.05, 70 -> 4.1, 50 -> 5.5,
    /// 25 -> 7.25, 5 -> 8.0 (the floor and ceiling clamp). The floor is 2: the measured default night finished at beats
    /// 18, 21 and 23 because the old curve gave a 1.0-beat gap at recovery 100. It is the numbers table the decision
    /// records.
    /// </summary>
    [Theory]
    [InlineData(100, 2.0)]
    [InlineData(85, 3.05)]
    [InlineData(70, 4.10)]
    [InlineData(50, 5.5)]
    [InlineData(25, 7.25)]
    [InlineData(5, 8.0)]
    public void RefractoryBeats_DeriveFromRecovery(decimal recovery, decimal expected)
    {
        var state = new FakeCelState();
        state.SetAgentDimension("dean", "sex.recovery", recovery);

        var value = CelEvaluator.Evaluate(
            CelParser.Parse(DreamGenClone.Infrastructure.RolePlay.Drama.Migration.FinishStoryletConverter.RefractoryBeatsExpression),
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["other"] = "dean" });

        Assert.Equal(expected, Assert.IsType<decimal>(value));
    }

    /// <summary>
    /// <c>beats_since</c> counts COMMITTED STEPS, not minutes: a finish at step 35 read at step 36 is 1 beat however long
    /// the clock moved. This is the operator's ruling ("a 30-minute encounter is 30 minutes however many beats it takes").
    /// </summary>
    [Fact]
    public void BeatsSince_CountsStepsNotMinutes()
    {
        var state = new FakeCelState { ClockMinute = 900, StepIndex = 36 };
        state.AddFactAtStep(
            "finish",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "dean",
                ["b"] = "becky",
            },
            clockMinute: 300,
            stepIndex: 35);

        var pattern = CelEvaluator.Evaluate(
            CelParser.Parse("fact('finish', {a: other})"),
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["other"] = "dean" });

        Assert.Equal(
            1m,
            CelFunctions.BeatsSince(state, Assert.IsType<FactPattern>(pattern), 9999m));
        Assert.Equal(
            600m,
            CelFunctions.Since(state, Assert.IsType<FactPattern>(pattern), 9999m));
    }

    /// <summary>
    /// The finish renderers (D-146: <c>finish.him</c> and <c>finish.her</c>; the orchestrator writes the <c>finish</c>
    /// fact from the selected move) carry the recovery refractory on HIS finish only. Her finish carries her own
    /// 2-beat refractory, never his <c>sex.recovery</c> gate.
    /// </summary>
    [Fact]
    public void EveryHisFinishStorylet_CarriesTheRefractory_AndNoHerFinishDoes()
    {
        var his = 0;
        var her = 0;
        foreach (var path in Directory.GetFiles(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
            "finish.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            var payload = Assert.IsType<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

            var isHer = payload.Tags.Contains("finish-her", StringComparer.Ordinal)
                || payload.Effects.Any(effect => effect.Contains("a: wife", StringComparison.Ordinal)
                    && effect.Contains("fact('finish'", StringComparison.Ordinal));
            if (isHer)
            {
                her++;
                Assert.DoesNotContain("fact('finish', {a: other})", payload.Preconditions, StringComparison.Ordinal);
                Assert.DoesNotContain("agent(other).sex.recovery", payload.Preconditions, StringComparison.Ordinal);
                continue;
            }

            his++;
            Assert.Contains("beats_since(fact('finish', {a: other}), none: 9999)", payload.Preconditions, StringComparison.Ordinal);
            Assert.Contains(
                "clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8)",
                payload.Preconditions,
                StringComparison.Ordinal);
        }

        Assert.Equal(1, his);
        Assert.Equal(1, her);
    }

    /// <summary>
    /// The gate's shape, in one sentence: no finish has happened, OR the beats since his finish are at least his
    /// recovery. A very-slow man (recovery 5, 8 beats) is ineligible on the next seven beats; a near-instant one
    /// (recovery 100, 2 beats) is ineligible only on the immediately following beat. This evaluates the SAME predicate
    /// the storylet carries, over the same fake state.
    /// </summary>
    [Theory]
    [InlineData(5, 1, false)]
    [InlineData(5, 7, false)]
    [InlineData(5, 8, true)]
    [InlineData(100, 1, false)]
    [InlineData(100, 2, true)]
    public void TheRefractoryGate_HoldsTheSlowManAndReleasesTheFastOne(
        decimal recovery,
        int beatsSince,
        bool eligible)
    {
        var state = new FakeCelState { StepIndex = 30 };
        state.SetAgentDimension("dean", "sex.recovery", recovery);
        state.AddFactAtStep(
            "finish",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = "dean", ["b"] = "becky" },
            clockMinute: 100,
            stepIndex: 30 - beatsSince);

        var predicate =
            "count(fact('finish', {a: other})) == 0 or beats_since(fact('finish', {a: other}), none: 9999) "
            + ">= clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8)";
        var value = CelEvaluator.Evaluate(
            CelParser.Parse(predicate),
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["other"] = "dean" });

        Assert.Equal(eligible, Assert.IsType<bool>(value));
    }

    /// <summary>The type checker accepts the new function and still requires its named <c>none:</c> (V-009).</summary>
    [Fact]
    public void BeatsSince_TypeChecks_AndRequiresNone()
    {
        var context = new CelContext(CelContextKind.Storylet, new HashSet<string>(StringComparer.Ordinal) { "other" });
        CelTypeChecker.Check(CelParser.Parse("beats_since(fact('finish', {a: other}), none: 9999) >= 1"), context);

        var error = Assert.Throws<DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException>(
            () => CelTypeChecker.Check(CelParser.Parse("beats_since(fact('finish', {a: other}))"), context));
        Assert.Contains("beats_since", error.Message, StringComparison.Ordinal);
        Assert.Contains("none", error.Message, StringComparison.Ordinal);
    }
}
