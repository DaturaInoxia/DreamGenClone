using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-321 (operator 2026-12-13: "Defect 3 is a defect"): the husband-noticing discovery family cannot fire once he has
/// watched. Session `0b4c33f8` step 12 committed `discovery.someone-notices` ("her husband notices a sign and cannot
/// un-notice it") after step 11 had already written `hides-knows` and the `watch-response` — the page said he *noticed*
/// the affair the reader had just watched him witness, and the beat rendered him as a Scene position beside the wife.
/// Both husband-noticing beats now refuse a pair that has already been watched.
/// </summary>
public sealed class DiscoveryAfterWatchTests
{
    public static TheoryData<string> HusbandNoticingBeats => new()
    {
        "discovery.someone-notices",
        "discovery.evidence-appears",
        // D-336 (2026-12-13, session 45e7a979 step 13): the husband-noticing family is wider than the discovery rows. A
        // husband who has already watched (`hides-knows`) must not be given a "hears something in the next room" or
        // "goes looking for her" beat: the beat's premise is that he does not know.
        "husband.hears-something",
        "husband.look-for-wife",
    };

    [Theory]
    [MemberData(nameof(HusbandNoticingBeats))]
    public void AHusbandNoticingBeat_RefusesAPairHeAlreadyWatches(string id)
    {
        var storylet = LoadStorylet(id);

        // The knowledge he gained by watching (`hides-knows`) and the engine's own record of the response both close
        // this family: he does not "notice a sign" of something he saw.
        Assert.Contains("not exists(fact('hides-knows'", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('watch-response'", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("a: husband", storylet.Preconditions, StringComparison.Ordinal);
    }

    private static Storylet LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }
}
