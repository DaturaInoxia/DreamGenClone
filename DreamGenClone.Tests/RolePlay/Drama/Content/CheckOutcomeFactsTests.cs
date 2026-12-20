using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-455: session `123e86c7` step 16 — the extractor returned the check id `composure` as a factTypeId (not a fact type),
/// so the `wife.composes` composure check stayed unconfirmed and its `alibi`/`returned-composed` effects were withheld.
/// The extraction request now carries the fact types the resolved branch writes, read from the storylet's own effects.
/// </summary>
public sealed class CheckOutcomeFactsTests
{
    [Fact]
    public void TheComposureLandsBranch_NamesAlibiAndReturnedComposed()
    {
        var storylet = Load("wife.composes");
        var check = new ResolvedCheck(
            "composure",
            OutcomeClass.Disclosure,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            0.3m,
            "lands");

        var map = CheckOutcomeFacts.ForPlan(storylet, [check]);

        Assert.Equal(["alibi", "returned-composed"], map["composure"]);
    }

    [Fact]
    public void TheFallsFlatBranch_AdvertisesItsOwnFactOnly()
    {
        var storylet = Load("wife.composes");
        var check = new ResolvedCheck(
            "composure",
            OutcomeClass.Disclosure,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            0.3m,
            "falls-flat");

        var map = CheckOutcomeFacts.ForPlan(storylet, [check]);

        Assert.Equal(["noticed"], map["composure"]);
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }
}
