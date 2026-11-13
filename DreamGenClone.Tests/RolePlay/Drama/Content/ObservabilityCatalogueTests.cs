using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the committed catalogue classifies every fact type. The engine's gate
/// depends on this classification being explicit in the pack, so the pack itself is the assertion target: all 52 active
/// load-bearing types declare <c>observability</c>, and the interpretive set is exactly the design's list - the ones a
/// model reading prose can only guess at, and which therefore may never reject a step as a prose-originated fact.
/// </summary>
public sealed class ObservabilityCatalogueTests
{
    private const string PackRelativePath = "content/drama/FactType";

    [Fact]
    public void EveryFactTypeInThePack_DeclaresItsObservability()
    {
        var payloads = ReadPayloads();
        Assert.Equal(74, payloads.Count);
        Assert.All(payloads.Values, payload => Assert.NotNull(payload.Observability));
        Assert.Equal(52, payloads.Values.Count(payload => payload.Category == FactCategory.LoadBearing));
        Assert.Equal(22, payloads.Values.Count(payload => payload.Category == FactCategory.Texture));
    }

    /// <summary>
    /// The load-bearing interpretive types. Each names a reading of a scene rather than an event: attentiveness,
    /// neglect, arousal, a desire, a suspicion, hidden knowledge, a pretence, a listener's belief about an alibi, consent,
    /// degradation, surrender, transference, a broken resistance, reclaimed agency, or the absence of exclusion.
    /// </summary>
    [Fact]
    public void TheInterpretiveLoadBearingTypes_AreExactlyTheDesignList()
    {
        var payloads = ReadPayloads();
        var interpretive = payloads
            .Where(pair => pair.Value.Category == FactCategory.LoadBearing
                && pair.Value.Observability == FactObservability.Interpretive)
            .Select(pair => pair.Key)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[]
            {
                "alibi-believed",
                "alibi-doubted",
                "consensual-corruption",
                "degraded",
                "emotional-surrender",
                "emotional-transference",
                "feigns-innocence",
                "hides-knows",
                "husband-arousal",
                "husband-attentive",
                "husband-neglect-felt",
                "no-exclusion",
                "resistance-breaks",
                "self-reclamation",
                "suspected",
                "wife-desire-other",
                "wife-desire-others",
            },
            interpretive);
    }

    /// <summary>
    /// The live failure (session <c>adfcc9a2</c> step 3) and its mirror, at the catalogue level: the interpretation that
    /// stopped three sessions in a row is Interpretive, and the visible touch the gate must still reject is Observable.
    /// </summary>
    [Fact]
    public void TheLiveCaseAndItsMirror_AreClassifiedOppositeWays()
    {
        var payloads = ReadPayloads();

        Assert.Equal(FactObservability.Interpretive, payloads["husband-attentive"].Observability);
        Assert.Equal(FactObservability.Interpretive, payloads["husband-neglect-felt"].Observability);
        Assert.Equal(FactObservability.Observable, payloads["forbidden-touch"].Observability);
        Assert.Equal(FactObservability.Observable, payloads["noticed"].Observability);
    }

    private static SortedDictionary<string, FactType> ReadPayloads()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        Assert.True(Directory.Exists(packDir), $"The content pack is missing: {packDir}");

        var payloads = new SortedDictionary<string, FactType>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.TopDirectoryOnly))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.Equal(CatalogKinds.FactType, entry.Kind);
            payloads[entry.EntryId] =
                Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        }

        return payloads;
    }
}
