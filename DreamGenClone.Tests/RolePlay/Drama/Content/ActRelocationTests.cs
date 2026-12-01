using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// A WARM-UP ACT DOES NOT WALK THE PAIR OUT OF THE ROOM (2026-11-29, from the operator's session
/// <c>8df71e24-d0af-4d33-a698-ed8bd1361054</c>).
/// <para>
/// The session's beat 3 drew <c>act.touch.clothed</c> — an act fired. The beat then failed verification on
/// <c>mustIncludeMissing: "Becky leaves where this beat started and goes to The Den … show the leaving, the walk and the
/// moment of arriving there"</c>, so the rung was withheld and no scene opened: a clothed touch had been relocated to a
/// bedroom, and the writer was required to stage a walk the beat never needed.
/// </para>
/// <para>
/// The rule this pins is the pack's own: <b>an act relocates if and only if its precondition carries the window arm</b>
/// (<c>cover</c>/<c>slipped-away</c>/<c>privacy ≥ 50</c>). The 3x+ acts carry it, because that is how a private act becomes
/// legal; the 1x/2x warm-ups do not, so they happen where the pair already are. Before this fix six warm-ups carried
/// <c>relocation: private-if-needed</c> with no window arm — the mismatch that failed the operator's beat.
/// </para>
/// </summary>
public sealed class ActRelocationTests
{
    private static readonly IReadOnlyDictionary<string, Storylet> Acts = LoadActs();

    /// <summary>Every act: relocation exactly when the act's own precondition requires the window.</summary>
    [Fact]
    public void AnActRelocates_IfAndOnlyIf_ItsPreconditionCarriesTheWindowArm()
    {
        var mismatched = new List<string>();
        foreach (var (id, storylet) in Acts)
        {
            var needsWindow = storylet.Preconditions.Contains("slipped-away", StringComparison.Ordinal)
                || storylet.Preconditions.Contains("cover", StringComparison.Ordinal)
                || storylet.Preconditions.Contains("location(wife).privacy", StringComparison.Ordinal);
            var relocates = storylet.Relocation is not null;

            if (needsWindow != relocates)
            {
                mismatched.Add($"{id}: relocation={relocates}, windowArm={needsWindow}");
            }
        }

        Assert.True(
            mismatched.Count == 0,
            "an act relocates only when its own precondition needs the window (a warm-up act stays in the room): "
            + string.Join("; ", mismatched));
    }

    /// <summary>
    /// The six warm-ups that were changed are the ones without the window arm, and the acts that DO need a private place
    /// kept their relocation — so the fix cannot silently strip it from the 3x+ family.
    /// </summary>
    [Fact]
    public void TheWarmUps_StayInTheRoom_AndThePrivateActsStillRelocate()
    {
        foreach (var id in new[]
                 {
                     "act.bare-skin", "act.breast", "act.grind.clothed", "act.grind.naked", "act.touch.clothed",
                     "act.undress",
                 })
        {
            Assert.True(Acts.ContainsKey(id), $"missing act {id}");
            Assert.Null(Acts[id].Relocation);
        }

        foreach (var id in new[] { "act.manual.him", "act.manual.her", "act.oral.him", "act.penetrative.missionary" })
        {
            Assert.NotNull(Acts[id].Relocation);
        }
    }

    private static IReadOnlyDictionary<string, Storylet> LoadActs()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var result = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "act.*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            result[entry.EntryId] = payload;
        }

        return result;
    }
}
