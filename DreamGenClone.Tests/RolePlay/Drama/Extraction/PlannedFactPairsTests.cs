using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// The pair rule's reader (S1b-11b follow-up, 2026-11-20). Content writes fact args as bare identifiers
/// (<c>{a: wife, b: other}</c>); the reader used to accept only string literals, so it returned no planned pairs and the
/// reconciler's "a fact for a different pair is a contradiction" rule never fired. Session <c>4c4cf8b1</c> shows the
/// consequence: a ladder beat staged for Becky + Dean had <c>intimacy-step(Becky, Ken)</c> extracted and committed,
/// opening a false scene. This pins the identifier form.
/// </summary>
public sealed class PlannedFactPairsTests
{
    [Fact(Skip = "D-132: retired-ladder fixture - loads ladder.1c; the rung pair split is retired")]
    public void IdentifierRoleArgs_ResolveToThePlannedPair_AndADifferentPairContradicts()
    {
        var storylet = Storylet("ladder.1c");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var pairs = PlannedFactPairs.Of(storylet.Payload, bindings);

        var intimacy = Assert.Single(
            pairs.Where(pair => string.Equals(pair.FactTypeId, "intimacy-step", StringComparison.Ordinal)));
        Assert.Equal("becky", intimacy.AgentA);
        Assert.Equal("dean", intimacy.AgentB);

        var otherPair = Claim("intimacy-step", "becky", "ken");
        Assert.True(PlannedFactPairs.Contradicts(pairs, otherPair, out var planned));
        Assert.Equal("intimacy-step", planned.FactTypeId);

        var samePair = Claim("intimacy-step", "dean", "becky");
        Assert.False(PlannedFactPairs.Contradicts(pairs, samePair, out _));
    }

    private static ExtractedFact Claim(string factTypeId, string a, string b)
        => new(
            "becky",
            factTypeId,
            FactProvenance.Prose,
            FactChannels.Public,
            PlannedCheckId: null,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = a, ["b"] = b },
            0.8m,
            "evidence");

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
