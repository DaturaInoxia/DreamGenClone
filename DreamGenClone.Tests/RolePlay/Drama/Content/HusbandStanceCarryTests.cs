using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using Xunit;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-124 first slice (2026-11-29): the husband's stance is carried by the beats that change it, and the unaware act
/// cannot overwrite a stance the night has already established. Before this, `affair.near-miss` recorded the doubt and
/// his tension but not `suspects`; `husband.confront` recorded the question but not `confronts`; and
/// `husband.interrupt-unaware` had no guard, so it happily wrote `unaware` after a `refuses`/`watches` (the measured
/// b8141d12 beats 3/11/12 flip).
/// </summary>
public sealed class HusbandStanceCarryTests
{
    private const string StoryletDirectory = "content/drama/Storylet";
    private const string Husband = "ken";
    private const string Wife = "becky";

    [Fact]
    public void TheAlibiDoubt_RecordsSuspects()
    {
        var effects = LandsEffects(ReadStorylet("affair.near-miss"));

        Assert.Contains(
            effects,
            effect => effect.Contains("fact('husband-stance'", StringComparison.Ordinal)
                && effect.Contains("stance: 'suspects'", StringComparison.Ordinal));
    }

    [Fact]
    public void TheConfrontation_RecordsConfronts()
    {
        var effects = LandsEffects(ReadStorylet("husband.confront"));

        Assert.Contains(
            effects,
            effect => effect.Contains("fact('husband-stance'", StringComparison.Ordinal)
                && effect.Contains("stance: 'confronts'", StringComparison.Ordinal));
    }

    /// <summary>
    /// The guard is not a hand-written list that can drift from the content: every stance the pack actually records is
    /// read back out of the payloads, and each non-unaware value must appear in the unaware act's precondition.
    /// </summary>
    [Fact]
    public void InterruptUnaware_ExcludesEveryStanceThePackRecords()
    {
        var recorded = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(
                     Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "*.md"))
        {
            foreach (var effect in AllEffects(ReadFile(file)))
            {
                var match = Regex.Match(effect, "fact\\('husband-stance'.*?stance: '([^']+)'");
                if (match.Success)
                {
                    recorded.Add(match.Groups[1].Value);
                }
            }
        }

        // The night's own vocabulary must be represented, not just the two we touched.
        Assert.Contains("suspects", recorded);
        Assert.Contains("confronts", recorded);
        Assert.Contains("watches", recorded);
        Assert.Contains("refuses", recorded);

        recorded.Remove("unaware");
        var precondition = ReadStorylet("husband.interrupt-unaware").Preconditions;
        foreach (var stance in recorded)
        {
            Assert.Contains(
                $"not exists(fact('husband-stance', {{a: husband, stance: '{stance}'}}))",
                precondition,
                StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The real precondition, evaluated through CEL: he is present, perceptive enough, and together with her, so the act
    /// is eligible — until the night has recorded a stance other than `unaware`.
    /// </summary>
    [Fact]
    public void TheUnawareAct_PlaysOnlyWhileTheRecordedStanceIsUnaware()
    {
        Assert.True(Eligible(State()));

        var unaware = State();
        AddStance(unaware, "unaware");
        Assert.True(Eligible(unaware));

        foreach (var stance in new[] { "suspects", "confronts", "watches", "refuses" })
        {
            var changed = State();
            AddStance(changed, stance);
            Assert.False(Eligible(changed), $"interrupt-unaware must not play after '{stance}'.");
        }
    }

    private static bool Eligible(FakeCelState state)
        => CelEvaluator.Evaluate(
            CelParser.Parse(ReadStorylet("husband.interrupt-unaware").Preconditions),
            state,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["husband"] = Husband,
                ["wife"] = Wife,
            }) is true;

    private static FakeCelState State()
    {
        var state = new FakeCelState { ClockMinute = 300 };
        state.AddAgent(Husband);
        state.AddAgent(Wife);
        state.SetPresence(Husband, "living-room");
        state.SetPresence(Wife, "living-room");
        state.SetAgentDimension(Husband, "disposition.perceptiveness", 20m);
        return state;
    }

    private static void AddStance(FakeCelState state, string stance)
    {
        state.AddFact(
            "husband-stance",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Husband,
                ["b"] = Wife,
                ["stance"] = stance,
            },
            clockMinute: 200);
    }

    private static IReadOnlyList<string> LandsEffects(Storylet payload)
        => payload.Checks
            .SelectMany(check => check.Outcomes)
            .Single(outcome => string.Equals(outcome.Id, "lands", StringComparison.Ordinal))
            .Effects;

    private static IEnumerable<string> AllEffects(Storylet payload)
    {
        foreach (var effect in payload.Effects)
        {
            yield return effect;
        }

        foreach (var outcome in payload.Checks.SelectMany(check => check.Outcomes))
        {
            foreach (var effect in outcome.Effects)
            {
                yield return effect;
            }
        }
    }

    private static Storylet ReadStorylet(string entryId)
        => ReadFile(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory, entryId + ".md"));

    private static Storylet ReadFile(string file)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
