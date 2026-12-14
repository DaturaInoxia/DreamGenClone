using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-305 (2026-12-11): the find is a find, not the affair. `discovered` names what was learned (`what` is required, a
/// witnessed scene is `found-out`/`watched`), the find's own contract says what it is and is not, and a neutral line is
/// not a `confronts` stance.
/// </summary>
public sealed class DiscoveryChainTests
{
    [Fact]
    public void Discovered_RequiresWhat()
    {
        var fact = Payload<FactType>("FactType", "discovered");

        Assert.True(fact.Args.Single(arg => string.Equals(arg.Name, "what", StringComparison.Ordinal)).Required);
        Assert.Contains("found-out", fact.ExtractionHint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFind_NamesTheFind_AndForbidsTheAffairDiscovery()
    {
        var storylet = Payload<Storylet>("Storylet", "husband.look-for-wife");

        Assert.Contains(
            storylet.Contract.MustInclude,
            clause => clause.Contains("comes upon her with the other man", StringComparison.Ordinal));
        Assert.Contains(
            storylet.Contract.MustNot,
            clause => clause.Contains("a discovery of the affair", StringComparison.Ordinal));
    }

    [Fact]
    public void TheNeutralLineIsNotAConfrontation()
    {
        var stance = Payload<FactType>("FactType", "husband-stance");

        Assert.Contains("neutral line", stance.ExtractionHint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNearCatch_NeedsAnActInTheScene()
    {
        var storylet = Payload<Storylet>("Storylet", "discovery.near-catch");

        Assert.Contains("act-in-progress", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("sexual-contact", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("scene-open", storylet.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNearCatch_IsIneligibleAfterTheFind()
    {
        var storylet = Payload<Storylet>("Storylet", "discovery.near-catch");

        foreach (var known in new[] { "found-out", "watched", "discovered", "evidence-found" })
        {
            Assert.Contains(
                "not exists(fact('" + known + "'",
                storylet.Preconditions,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheNearCatch_KeepsHimOutsideTheRoom()
    {
        var storylet = Payload<Storylet>("Storylet", "discovery.near-catch");

        Assert.Contains(
            storylet.Contract.MustNot,
            clause => clause.Contains("him inside the room with them", StringComparison.Ordinal));
    }

    [Fact]
    public void NearCatch_MovesHer_NotHim_AndRecordsWhat()
    {
        var fact = Payload<FactType>("FactType", "near-discovery");

        Assert.Contains(fact.Effects, effect => effect.Contains("agent(b)", StringComparison.Ordinal));
        Assert.Contains(fact.Effects, effect => effect.Contains("thrill", StringComparison.Ordinal));
        Assert.DoesNotContain(fact.Effects, effect => effect.Contains("agent(a)", StringComparison.Ordinal));
        Assert.True(fact.Args.Single(arg => string.Equals(arg.Name, "what", StringComparison.Ordinal)).Required);

        var storylet = Payload<Storylet>("Storylet", "discovery.near-catch");
        Assert.Contains(
            storylet.Effects,
            effect => effect.Contains("near-discovery", StringComparison.Ordinal)
                && effect.Contains("what:", StringComparison.Ordinal));
    }

    private static T Payload<T>(string kind, string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", kind, entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        return Assert.IsType<T>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
