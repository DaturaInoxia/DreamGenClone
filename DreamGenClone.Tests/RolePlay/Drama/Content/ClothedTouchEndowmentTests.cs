using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-475 (operator, session c3bc9d81 step 4, 2026-12-19): when the wife's palm is on the front of his trousers the
/// clothed-touch family must show her reaction to the size and weight of him through the cloth and make her want to
/// see and touch it out of the cloth. The private half is the target actor's own endowment bands in
/// <c>ContractBuilder.WifeClothedTouchEndowmentClause</c>; these tests cover all base/register/other variants.
/// </summary>
public sealed class ClothedTouchEndowmentTests
{
    public static TheoryData<string> ClothedTouches => new()
    {
        "act.touch.clothed",
        "act.touch.clothed.hesitant",
        "act.touch.clothed.hungry",
        "act.touch.clothed.performative",
        "act.touch.clothed.other",
        "act.touch.clothed.other.hesitant",
        "act.touch.clothed.other.hungry",
        "act.touch.clothed.other.performative",
    };

    [Theory]
    [MemberData(nameof(ClothedTouches))]
    public void TheClothedTouch_CarriesHerReactionToHisEndowmentAndTheWantToSeeItBare(string id)
    {
        var storylet = LoadStorylet(id);

        Assert.Contains(
            storylet.Payload.Contract.MustInclude,
            clause => clause.Contains("shape and size of him through the cloth", StringComparison.Ordinal)
                && clause.Contains("want to see it and touch it bare", StringComparison.Ordinal));
        Assert.Contains("size and weight of him through the cloth", storylet.Payload.Mechanics.Response, StringComparison.Ordinal);
        Assert.Contains("want to see it and touch it bare", storylet.Payload.Mechanics.Response, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ClothedTouches))]
    public void TheClothedTouch_IsNotClothedInWater_AndNotAfterHisTrousersAreOff(string id)
    {
        // D-481 (D-475 follow-up, runs 773fd699/cd8461b5/b6dd11df): the family is a CLOTHED touch. In the hot tub the
        // prose went bare; after Dean's trousers were recorded removed the "clothed" act still selected. A venue or
        // wardrobe that makes the touch bare is not this act's to play.
        var storylet = LoadStorylet(id);

        Assert.Contains("not location(wife).water", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains(
            "not exists(fact('garment-removed', {agent: other, article: 'trousers'}))",
            storylet.Payload.Preconditions,
            StringComparison.Ordinal);
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }
}
