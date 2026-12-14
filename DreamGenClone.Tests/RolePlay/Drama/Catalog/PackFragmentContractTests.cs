using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Catalog;

/// <summary>
/// D-355 (2026-12-13, the operator: "it is YOUR responsibility to ENSURE THIS DOES NOT HAPPEN"): a storylet's contract may
/// not be a fragment. A clause like "Stop pretending and ask." names no subject, no place and no knowledge, so the beat can
/// be selected into a state it has nothing to be continuous with and the page stands beside the scene (session
/// `16ca3505` step 11). The floor is a measured, mechanical one: the must-include must carry at least 15 words - enough for a
/// situation (who, where, what), not an intention.
/// <para>
/// The known fragments at the time of the guard are listed below as debt. A NEW fragment fails this test; a fixed one is
/// removed from the list in the same pass that rewrites it, so the list cannot drift.
/// </para>
/// </summary>
public sealed class PackFragmentContractTests
{
    private const int MinWords = 15;

    private static readonly string[] KnownFragments =
    [
            "ambient.more-guests",
            "bg.games",
            "bg.gossip",
            "bg.host",
            "bg.retire",
            "campground.ambient.pine-smoke",
            "closing.arc.affair.fling-ended",
            "closing.arc.affair.hidden-ongoing",
            "closing.arc.affair.recommits",
            "closing.arc.affair.unnamed",
            "closing.arc.discovery.confronted",
            "closing.arc.discovery.pretends",
            "closing.arc.discovery.unnamed",
            "closing.arc.sanctioned.joins",
            "closing.arc.sanctioned.open",
            "closing.arc.sanctioned.unnamed",
            "closing.arc.session.unnamed",
            "husband.check-in",
            "husband.couple-time",
            "husband.drink",
            "husband.encourage",
            "husband.games",
            "husband.reads",
            "husband.socialize",
            "om.asks-again",
            "om.back-off",
            "om.befriend",
            "om.brag",
            "om.claim",
            "om.claim.tender",
            "om.hovers",
            "om.more-time",
            "om.pursue",
            "om.pursue.patient",
            "om.socialize",
            "wife.catches-him",
            "wife.composes",
            "wife.conceal",
            "wife.confess",
            "wife.couple-time",
            "wife.get-air",
            "wife.meet-me",
            "wife.retire",
            "wife.seek-attention",
            "wife.socialize",
            "world.arrival",
            "world.bedtime",
            "world.drinks-flow",
            "world.games-start",
            "world.guests-thin-out",
            "world.hot-tub-opens",
            "world.morning",
            "world.overnight",
            "world.someone-leaves-the-room",
    ];

    [Fact]
    public void NoNewStorylet_MayShipAFragmentContract()
    {
        var dir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var newFragments = new List<string>();
        var fragments = new List<string>();

        foreach (var path in Directory.GetFiles(dir, "*.md"))
        {
            var text = File.ReadAllText(path);
            var entry = ContentPackFormat.ReadEntry(text);
            if (!string.Equals(entry.Kind, "Storylet", StringComparison.Ordinal))
            {
                continue;
            }

            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (payload is not Storylet storylet)
            {
                continue;
            }

            var words = storylet.Contract.MustInclude
                .SelectMany(clause => clause.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .Count();
            if (words >= MinWords || storylet.Contract.MustInclude.Count == 0)
            {
                continue;
            }

            var id = Path.GetFileNameWithoutExtension(path);
            fragments.Add(id);
            if (!KnownFragments.Contains(id, StringComparer.Ordinal))
            {
                newFragments.Add(id + ": " + words + " words");
            }
        }

        // The list is the debt and must stay honest: fixing a fragment without removing it from the list fails here, and so
        // does a fragment that the list does not name. This is also the proof that the detector sees the whole set.
        Assert.Equal(
            KnownFragments.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            fragments.OrderBy(id => id, StringComparer.Ordinal).ToList());

        Assert.True(
            newFragments.Count == 0,
            "A storylet's must-include is a fragment (under " + MinWords + " words) and is not on the known-fragment list. "
            + "Name the situation (the subject, the place, what is already true) before it can ship: "
            + string.Join("; ", newFragments));
    }
}