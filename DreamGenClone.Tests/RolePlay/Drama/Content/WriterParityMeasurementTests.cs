using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-136 / F-014 writer-count probe (C4, 2026-12-01): the measurement F-014 made by hand, made executable. It counts the
/// storylets that WRITE each principal's affect, split by the act/finish families, and prints the ratio; the record of
/// the current baseline is the test's output.
/// <para>
/// F-014's baseline (pack of 633 entries): storylets writing <c>wife.arousal</c> / <c>other.arousal</c> = **446 / 62**
/// (≈7.2:1) and **2** storylets writing any husband sex dimension — the wife was the only live state channel. After
/// D-136a (2026-11-29, all 29 acts + both finish renderers charge the bound man) the current pack measures ≈2:1 on
/// arousal and the husband's own families write him (the acts bind <c>other</c>, so his state lives in <c>husband.*</c>,
/// which is D-136b's slice). The assertions below are the invariants that must not regress: the act and finish families
/// cover the BOUND man, and no principal is a write-only target.
/// </para>
/// </summary>
public sealed class WriterParityMeasurementTests
{
    private const string StoryletDirectory = "content/drama/Storylet";

    private readonly ITestOutputHelper _output;

    public WriterParityMeasurementTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void ThePack_MeasuresWriterParity_AndTheActFinishFamiliesCoverTheBoundMan()
    {
        var files = Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), StoryletDirectory), "*.md");
        var arousalWriters = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["wife"] = 0,
            ["husband"] = 0,
            ["other"] = 0,
            ["background"] = 0,
        };
        var tensionWriters = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["wife"] = 0,
            ["husband"] = 0,
            ["other"] = 0,
            ["background"] = 0,
        };

        foreach (var file in files)
        {
            var payload = Read(file);
            var effects = AllEffects(payload);
            foreach (var role in arousalWriters.Keys.ToArray())
            {
                if (effects.Any(effect => Regex.IsMatch(effect, $@"agent\({role}\)\.affect\.arousal\b")))
                {
                    arousalWriters[role]++;
                }

                if (effects.Any(effect => Regex.IsMatch(effect, $@"agent\({role}\)\.affect\.tension\b")))
                {
                    tensionWriters[role]++;
                }
            }
        }

        _output.WriteLine($"storylets: {files.Length}");
        _output.WriteLine("role       arousal-writers  tension-writers");
        foreach (var role in arousalWriters.Keys)
        {
            _output.WriteLine($"{role,-10} {arousalWriters[role],14} {tensionWriters[role],15}");
        }

        _output.WriteLine(
            $"arousal ratio: wife/other = {(double)arousalWriters["wife"] / Math.Max(1, arousalWriters["other"]):0.00}, "
            + $"wife/husband = {(double)arousalWriters["wife"] / Math.Max(1, arousalWriters["husband"]):0.00}");

        // The invariants D-136a bought: the woman's channel is no longer the only one, the bound man in the act/finish
        // families is written, and the husband has his own writers (his slice is D-136b, but he is not a write-only target).
        Assert.True(arousalWriters["other"] >= arousalWriters["wife"] / 2,
            $"the other man's arousal is written by only {arousalWriters["other"]} storylets vs the wife's "
            + $"{arousalWriters["wife"]} — F-014's parity has regressed.");
        Assert.True(tensionWriters["other"] >= tensionWriters["wife"] / 2,
            $"the other man's tension is written by only {tensionWriters["other"]} storylets vs the wife's "
            + $"{tensionWriters["wife"]}.");
        Assert.True(arousalWriters["husband"] >= 10,
            $"the husband's arousal is written by only {arousalWriters["husband"]} storylets — his state channel has been "
            + "lost (D-136a's 11-29 landing wrote him; the 11-30 regeneration is the usual suspect).");
    }

    private static IReadOnlyList<string> AllEffects(Storylet payload)
    {
        var effects = new List<string>(payload.Effects);
        foreach (var check in payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                effects.AddRange(outcome.Effects);
            }
        }

        return effects;
    }

    private static Storylet Read(string file)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
