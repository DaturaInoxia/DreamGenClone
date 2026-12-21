using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-136a (2026-11-29): THE MAN IS A LIVE STATE CHANNEL, NOT A PROP. Before this slice the acts and finishes wrote her
/// intimacy-step, her arousal and her wet, and almost nothing wrote his — so his state could not erode, feed selection or
/// reach a prompt. These proofs are mechanical: every act writes his arousal and tension, and every finish writes BOTH
/// partners' (2026-11-30, D-146: the finishes are now the two renderers, and each still charges both).
/// </summary>
public sealed class D136HisStateTests
{
    private const string StoryletDirectory = "content/drama/Storylet";

    private static readonly Regex HisArousal = new(@"^add\(agent\(other\)\.affect\.arousal, (\d+)\)$", RegexOptions.Compiled);
    private static readonly Regex HisTension = new(@"^add\(agent\(other\)\.affect\.tension, (\d+)\)$", RegexOptions.Compiled);
    private static readonly Regex HerArousal = new(@"^add\(agent\(wife\)\.affect\.arousal, (\d+)\)$", RegexOptions.Compiled);

    [Fact]
    public void EveryAct_WritesTheCounterpartsArousalAndTension()
    {
        var acts = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "act.*.md");
        // EROTIC-ARC PHASE 3 (2026-12-02): the 30 authored acts plus the 90 generated register variants (3 registers x 30
        // acts), all carrying the same mechanical deltas as their base, so his state stays live on every one.
        Assert.Equal(120, acts.Length);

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

    /// <summary>
    /// The two ending renderers (2026-11-30): each one charges BOTH partners — his arousal/tension on his finish, hers on
    /// hers and his reaction to it, so the man's state stays live through the ending and hers is not a one-way street.
    /// </summary>
    [Fact]
    public void EveryFinish_WritesBothPartnersArousalAndTension()
    {
        var finishes = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "finish.*.md");
        Assert.Equal(2, finishes.Length);

        foreach (var file in finishes)
        {
            var payload = Read(file);
            var id = Path.GetFileNameWithoutExtension(file);
            var arousal = SingleValue(payload.Effects, HisArousal, id, "arousal");
            var tension = SingleValue(payload.Effects, HisTension, id, "tension");

            Assert.InRange(arousal, 4, 6);
            Assert.InRange(tension, 2, 4);

            // Her arousal is written by both renderers: his finish charges her, hers is the event itself.
            Assert.True(
                payload.Effects.Any(effect => HerArousal.IsMatch(effect)),
                $"{id}: expected her arousal to move with the finish.");
        }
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
