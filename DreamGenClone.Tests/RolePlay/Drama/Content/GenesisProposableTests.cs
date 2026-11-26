using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// GENESIS-PROPOSABLE (2026-11-24): genesis may propose only a character's HISTORY. The pack flags the fourteen history
/// fact types <c>genesisProposable</c>; every engine-written and in-scene type stays false, and both the prompt and the
/// proposal assembly filter on the flag. The operator's failure — <c>lovers-before.hidden is a boolean (true)</c> — is
/// prevented because <c>lovers-before</c> is never offered, and is dropped with GEN-W04 if a model proposes it anyway.
/// </summary>
public sealed class GenesisProposableTests
{
    private static readonly string[] ExpectedProposable =
    [
        "danced",
        "drink-taken",
        "husband-attentive",
        "husband-neglect-felt",
        "otherman-charmer",
        "otherman-competent",
        "otherman-confidante",
        "otherman-dominant",
        "otherman-mysterious",
        "otherman-protector",
        "otherman-situational",
        "otherman-tease",
        "wife-desire-other",
        "wife-desire-others",
    ];

    /// <summary>The engine bookkeeping and in-scene types the operator named (and the ones the sweep proposed).</summary>
    private static readonly string[] NeverProposable =
    [
        "lovers-before", "theme-window", "theme-ignited", "theme-step", "prologue-aspect", "arrived", "noticed",
        "suspected", "hides-knows", "intimacy-attempt", "tension-spike", "betrayal-act", "self-justified", "group-act",
        "group-scene", "activity-passed", "activity-skipped", "collection-step", "courted", "excluded", "facade-display",
        "facade-held", "watched", "encouragement-known", "accepted", "awakening-drift",
    ];

    [Fact]
    public void ThePackFlagsExactlyTheFourteenHistoryTypes_AndNoEngineOrSceneType()
    {
        var factTypes = LoadPackFactTypes();

        var proposable = factTypes
            .Where(pair => pair.Value.GenesisProposable)
            .Select(pair => pair.Key)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(ExpectedProposable.Order(StringComparer.Ordinal), proposable);

        foreach (var id in NeverProposable)
        {
            Assert.True(factTypes.ContainsKey(id), $"{id} is not a pack fact type; the forbidden list is stale.");
            Assert.False(factTypes[id].GenesisProposable, $"{id} must not be genesis-proposable.");
        }

        // A proposable type describes a person's history, never an engine write: none of them carries an
        // "Never extracted" hint (the engine-written convention) and each names a character.
        foreach (var pair in factTypes.Where(pair => pair.Value.GenesisProposable))
        {
            var type = pair.Value;
            Assert.DoesNotContain("Never extracted", type.ExtractionHint, StringComparison.Ordinal);
            Assert.Contains(
                type.Args,
                arg => arg.Type == FactArgType.Agent
                    && (string.Equals(arg.Name, "a", StringComparison.Ordinal)
                        || string.Equals(arg.Name, "b", StringComparison.Ordinal)));
            Assert.Null(type.PresenceEffect);
        }
    }

    [Fact]
    public void TheGenesisPrompt_OffersOnlyTheProposableTypes_AndTheProposalContextMatches()
    {
        var factTypes = LoadPackFactTypes();
        var input = GenesisTestData.Input(openPair: true) with { FactTypes = factTypes };
        var context = GenesisProposalContext.Create(input);
        var draft = GenesisDraftBuilder.Build(GenesisTestData.Input(openPair: true));
        var request = new DramaGenesisProposalRequest(
            input.SessionId,
            "genesis:" + input.SessionId,
            input.ScenarioId,
            input.SeedValue,
            draft.Seed,
            context);

        Assert.Equal(ExpectedProposable.Order(StringComparer.Ordinal), context.ProposableFactTypeIds.Order(StringComparer.Ordinal));
        Assert.Equal(factTypes.Count, context.KnownFactTypeIds.Count);

        var prompt = GenesisPromptTemplate.BuildUserPrompt(request);

        // The surface is the flag, not the whole catalog: the engine record the operator hit is absent, and a history
        // type_genesis already proposed in the real drafts is present.
        Assert.DoesNotContain("\"lovers-before\"", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"theme-window\"", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"theme-ignited\"", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"group-scene\"", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"betrayal-act\"", prompt, StringComparison.Ordinal);
        Assert.Contains("\"husband-neglect-felt\"", prompt, StringComparison.Ordinal);
        Assert.Contains("\"otherman-charmer\"", prompt, StringComparison.Ordinal);
        Assert.Contains("\"genesisProposableFactTypes\"", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void AProposableTypeMustNameACharacter_AndMustNotMoveOne()
    {
        // The schema guard: the flag cannot be used on a type genesis must not assert about a person.
        var noCharacter = """
            {"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"x","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"hint","genesisProposable":true}
            """;
        var ex = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.FactType, "bad.proposable", noCharacter));
        Assert.Contains("genesisProposable", ex.Message, StringComparison.Ordinal);

        var moving = """
            {"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"loc","type":"Location","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"hint","presenceEffect":"Move","genesisProposable":true}
            """;
        var movingEx = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.FactType, "bad.moving", moving));
        Assert.Contains("genesisProposable", movingEx.Message, StringComparison.Ordinal);
    }

    private static SortedDictionary<string, FactType> LoadPackFactTypes()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType");
        var factTypes = new SortedDictionary<string, FactType>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            factTypes[entry.EntryId] = Assert.IsType<FactType>(payload);
        }

        return factTypes;
    }
}
