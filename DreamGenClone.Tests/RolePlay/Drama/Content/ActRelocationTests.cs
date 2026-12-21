using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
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

    /// <summary>
    /// An act relocates ONLY when its own precondition needs the window; the window no longer implies a relocation.
    /// 2026-12-03: the window is the CIRCUMSTANCE (cover, slip-away, privacy, or being alone), and an act whose window
    /// can be satisfied in place (the undress act's `alone(wife, other)`: the living-room with everyone in bed) stays in
    /// the room. The reverse direction — a relocation with no window — is still the defect this test exists for.
    /// </summary>
    [Fact]
    public void AnActRelocates_OnlyIf_ItsPreconditionCarriesTheWindowArm()
    {
        var mismatched = new List<string>();
        foreach (var (id, storylet) in Acts)
        {
            var needsWindow = storylet.Preconditions.Contains("slipped-away", StringComparison.Ordinal)
                || storylet.Preconditions.Contains("cover", StringComparison.Ordinal)
                || storylet.Preconditions.Contains("location(wife).privacy", StringComparison.Ordinal);
            var relocates = storylet.Relocation is not null;

            if (relocates && !needsWindow)
            {
                mismatched.Add($"{id}: relocation={relocates}, windowArm={needsWindow}");
            }
        }

        Assert.True(
            mismatched.Count == 0,
            "an act relocates only when its own precondition needs the window: "
            + string.Join("; ", mismatched));
    }

    /// <summary>
    /// D-379 S2c (2026-12-15): NO act declares a relocation any more — the route is the producers' beat
    /// (<c>world.commit.a-private-room</c>, the slip-away family), and an act happens where the pair already are.
    /// The warm-ups stay in the room exactly as before; the exposed acts lost their legacy
    /// <c>private-if-needed</c> declaration (W6b already suppressed its movement), so the pack's own rule is now
    /// uniform: an act never moves the pair.
    /// </summary>
    [Fact]
    public void NoAct_DeclaresARelocation_TheRouteIsTheProducers()
    {
        foreach (var id in new[]
                 {
                     "act.bare-skin", "act.breast", "act.grind.through-cloth", "act.touch.clothed",
                     "act.undress",
                     // EROTIC-ARC PHASE 3 (2026-12-02): every register variant of a warm-up keeps the base's warm-up
                     // shape (no window arm, no relocation), so the same rule is asserted for all of them.
                     "act.kiss.hesitant", "act.kiss.hungry", "act.kiss.performative",
                     "act.grind.through-cloth.hesitant", "act.grind.through-cloth.hungry", "act.grind.through-cloth.performative",
                     // The exposed acts carried the legacy `private-if-needed` declaration; S2c retired it.
                     "act.manual.him", "act.manual.her", "act.oral.him", "act.penetrative.missionary",
                     "act.grind.bare", "act.grind.bare.hesitant", "act.grind.bare.hungry", "act.grind.bare.performative",
                     "act.penetrative.ride.hesitant", "act.penetrative.ride.hungry", "act.penetrative.ride.performative",
                     "act.penetrative.missionary.hesitant", "act.penetrative.missionary.hungry",
                     "act.penetrative.missionary.performative",
                     "act.penetrative.behind.hesitant", "act.penetrative.behind.hungry", "act.penetrative.behind.performative",
                 })
        {
            Assert.True(Acts.ContainsKey(id), $"missing act {id}");
            Assert.Null(Acts[id].Relocation);
        }
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3, final batch (2026-12-02); D-379 S2c (2026-12-15): every register variant of the WHOLE ladder
    /// keeps its base's destination policy — which is now "none" for every act (the route is the producers' beat), so
    /// a variant can never silently re-declare the relocation its base retired. Derived from the converter's own
    /// table, so the rule cannot fall behind the rows.
    /// </summary>
    [Fact]
    public void EveryRegisterVariant_KeepsItsBasesDestinationPolicy()
    {
        foreach (var baseAct in ActRegisterConverter.AllBaseActs)
        {
            var baseRelocation = Acts[baseAct.Id].Relocation;
            foreach (var register in ActRegisterConverter.RegisterSpecs)
            {
                var id = ActRegisterConverter.EntryIdOf(baseAct, register);
                Assert.True(Acts.ContainsKey(id), $"missing act register variant {id}");
                Assert.Equal(baseRelocation, Acts[id].Relocation);
            }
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
