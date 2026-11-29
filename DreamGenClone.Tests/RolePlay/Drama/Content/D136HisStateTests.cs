using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-136a (2026-11-29): THE MAN IS A LIVE STATE CHANNEL, NOT A PROP. Before this slice the acts and finishes wrote her
/// intimacy-step, her arousal and her wet, and almost nothing wrote his — so his state could not erode, feed selection or
/// reach a prompt. These proofs are deliberately mechanical: every one of the 29 acts and 12 finishes writes his arousal
/// and tension, every finish of HIS reads his readiness (FINISH-SYSTEM-DESIGN A.4), and the authored content is the
/// generated finish payload (so the converter and the pack cannot drift).
/// </summary>
public sealed class D136HisStateTests
{
    private const string StoryletDirectory = "content/drama/Storylet";
    private const string Other = "other";

    private static readonly Regex HisArousal = new(@"^add\(agent\(other\)\.affect\.arousal, (\d+)\)$", RegexOptions.Compiled);
    private static readonly Regex HisTension = new(@"^add\(agent\(other\)\.affect\.tension, (\d+)\)$", RegexOptions.Compiled);

    [Fact]
    public void EveryAct_WritesTheCounterpartsArousalAndTension()
    {
        var acts = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "act.*.md");
        Assert.Equal(29, acts.Length);

        foreach (var file in acts)
        {
            var payload = Read(file);
            var id = Path.GetFileNameWithoutExtension(file);
            var arousal = SingleValue(payload.Effects, HisArousal, id, "arousal");
            var tension = SingleValue(payload.Effects, HisTension, id, "tension");

            // The early acts are charged rather than hot (tension 4, arousal 3-5); the explicit ones are the reverse.
            Assert.InRange(arousal, 3, 9);
            Assert.InRange(tension, 1, 4);
        }
    }

    [Fact]
    public void EveryFinish_WritesTheCounterpartsArousalAndTension()
    {
        var finishes = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "finish.*.md");
        Assert.Equal(12, finishes.Length);

        foreach (var file in finishes)
        {
            var payload = Read(file);
            var id = Path.GetFileNameWithoutExtension(file);
            var arousal = SingleValue(payload.Effects, HisArousal, id, "arousal");
            var tension = SingleValue(payload.Effects, HisTension, id, "tension");

            Assert.InRange(arousal, 4, 6);
            Assert.InRange(tension, 2, 4);
        }
    }

    [Fact]
    public void EveryFinishOfHis_ReadsHisReadiness_AndNoFinishOfHersDoes()
    {
        var finishes = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "finish.*.md")
            .Select(Read)
            .ToList();

        var his = 0;
        var hers = 0;
        foreach (var payload in finishes)
        {
            var finish = Assert.Single(
                payload.Effects,
                effect => effect.StartsWith("fact('finish'", StringComparison.Ordinal));

            if (finish.Contains("a: wife", StringComparison.Ordinal))
            {
                // Her climax is not gated on whether he is at the edge; he is the one doing it to her.
                Assert.DoesNotContain(FinishStoryletConverter.HisReadinessExpression, payload.Preconditions);
                hers++;
            }
            else
            {
                // His finish is: FINISH-SYSTEM-DESIGN A.4's readiness, armed by the acts' arousal writes.
                Assert.Contains(FinishStoryletConverter.HisReadinessExpression, payload.Preconditions);
                his++;
            }
        }

        Assert.Equal(8, his);
        Assert.Equal(4, hers);
    }

    [Fact]
    public void TheReadinessGate_RisesWithStamina()
    {
        var expression = CelParser.Parse(FinishStoryletConverter.HisReadinessExpression);

        // A high-stamina man needs more arousal to be at the edge: 45 + 0.35 * 100 = 80.
        Assert.True(Evaluate(expression, arousal: 80m, stamina: 100m));
        Assert.False(Evaluate(expression, arousal: 79m, stamina: 100m));

        // A low-stamina man is at the edge much sooner: 45 + 0.35 * 20 = 52.
        Assert.True(Evaluate(expression, arousal: 52m, stamina: 20m));
        Assert.False(Evaluate(expression, arousal: 51m, stamina: 20m));
    }

    /// <summary>
    /// One source, two surfaces: the finish storylets in the pack are the converter's output. Without this, a payload
    /// edit would pass the content tests while a later `convert` silently reverted it.
    /// </summary>
    [Fact]
    public void TheFinishPack_IsTheConvertersOutput()
    {
        var generated = FinishStoryletConverter.Convert()
            .ToDictionary(entry => entry.EntryId, StringComparer.Ordinal);

        foreach (var file in Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "finish.*.md"))
        {
            var authored = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.True(generated.TryGetValue(authored.EntryId, out var generatedEntry), $"no generated '{authored.EntryId}'.");

            var authoredPayload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(authored.Kind, authored.EntryId, authored.PayloadJson));
            var generatedPayload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(generatedEntry!.Kind, generatedEntry.EntryId, generatedEntry.PayloadJson));

            Assert.Equal(generatedPayload.Effects, authoredPayload.Effects);

            // The authored preconditions and the converter's differ in the ORDER of the two absence guards (the pack's
            // 41-file boundary restore put `boundary-asserted` after `advance-refused`; the converter appends them the
            // other way). What must not drift is D-136a's term: the readiness gate is present on his finishes in both.
            Assert.Equal(
                generatedPayload.Preconditions.Contains(FinishStoryletConverter.HisReadinessExpression, StringComparison.Ordinal),
                authoredPayload.Preconditions.Contains(FinishStoryletConverter.HisReadinessExpression, StringComparison.Ordinal));
        }
    }

    private static bool Evaluate(CelExpression expression, decimal arousal, decimal stamina)
    {
        var state = new FakeCelState { ClockMinute = 0 };
        state.AddAgent(Other);
        state.SetAgentDimension(Other, "affect.arousal", arousal);
        state.SetAgentDimension(Other, "sex.stamina", stamina);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { [Other] = Other };
        return CelEvaluator.Evaluate(expression, state, bindings) is true;
    }

    private static int SingleValue(
        IReadOnlyList<string> effects,
        Regex pattern,
        string entryId,
        string what)
    {
        var matches = effects
            .Select(effect => pattern.Match(effect))
            .Where(match => match.Success)
            .Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))
            .ToList();

        Assert.True(matches.Count == 1, $"{entryId}: expected one his {what} effect, found {matches.Count}.");
        return matches[0];
    }

    private static Storylet Read(string file)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
