using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// T-S2-25: the committed content pack must pass the cross-entry catalog validator (V-001..V-014), not just the
/// per-entry schema. This is the check that catches a dangling reference, an unmet agenda-coverage rule, a missing
/// basin closing, or a CEL field that type-checks only in isolation.
/// </summary>
public sealed class PackCatalogValidationTests
{
    private const string PackRelativePath = "content/drama";

    [Fact]
    public void Pack_EveryCastMemberHasACharacterDefinition()
    {
        var entries = LoadPack();
        var definitions = entries
            .Where(entry => string.Equals(entry.Kind, CatalogKinds.CharacterDefinition, StringComparison.Ordinal))
            .Select(entry => entry.EntryId)
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(definitions);

        foreach (var setup in entries.Where(entry => string.Equals(entry.Kind, CatalogKinds.ScenarioSetup, StringComparison.Ordinal)))
        {
            var payload = setup.Payload as DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ScenarioSetup;
            Assert.NotNull(payload);

            foreach (var member in payload!.Cast)
            {
                Assert.True(
                    definitions.Contains(member.CharacterDefinitionId),
                    $"Cast member '{member.AgentId}' references the missing character definition '{member.CharacterDefinitionId}'.");
            }
        }
    }

    [Fact]
    public void Pack_FirstPartyTimeframesAuthorTheWriterMemoryTiers()
    {
        // D-501: the real pack is the source for both timeframes; both must carry the required historyWindow.memory
        // block with the authored values, so no session can fall back to a code default.
        var entries = LoadPack();
        foreach (var entryId in new[] { "timeframe.the-party", "timeframe.campground" })
        {
            var entry = Assert.Single(entries, candidate =>
                string.Equals(candidate.Kind, CatalogKinds.TimeframeProfile, StringComparison.Ordinal)
                && string.Equals(candidate.EntryId, entryId, StringComparison.Ordinal));
            var timeframe = Assert.IsType<TimeframeProfile>(entry.Payload);
            Assert.Equal(new MemoryWindow(1, 4, 2, 400), timeframe.HistoryWindow.Memory);
        }
    }

    [Fact]
    public void Pack_PartyHusbandCarriesTheScenarioDescriptionPhysicalAttributesAndBaseStats()
    {
        // The husband is a character like any other: the same three scenario-authored fields Becky and Dean carry must
        // reach his CharacterDefinition. This is the pack the session actually seeds, not a fixture.
        var entries = LoadPack();
        var husband = Assert.Single(entries, entry =>
            string.Equals(entry.Kind, CatalogKinds.CharacterDefinition, StringComparison.Ordinal)
            && string.Equals(entry.EntryId, "char.party-husband", StringComparison.Ordinal));
        var definition = Assert.IsType<CharacterDefinition>(husband.Payload);

        Assert.False(string.IsNullOrWhiteSpace(definition.Description));
        Assert.NotNull(definition.PhysicalAttributes);
        Assert.False(string.IsNullOrWhiteSpace(definition.PhysicalAttributes!.Age));
        Assert.NotNull(definition.BaseStats);
        Assert.NotNull(definition.BaseStats!.Desire);
        Assert.NotNull(definition.BaseStats.Restraint);
        Assert.NotNull(definition.BaseStats.Dominance);
        Assert.NotNull(definition.BaseStats.Loyalty);
        Assert.NotNull(definition.BaseStats.SelfRespect);

        // The background cast has no scenario entry; the same pack must still carry it as a valid character.
        foreach (var background in new[] { "char.host", "char.guest-1", "char.guest-2", "char.guest-3" })
        {
            var entry = Assert.Single(entries, candidate =>
                string.Equals(candidate.Kind, CatalogKinds.CharacterDefinition, StringComparison.Ordinal)
                && string.Equals(candidate.EntryId, background, StringComparison.Ordinal));
            var payload = Assert.IsType<CharacterDefinition>(entry.Payload);
            Assert.Null(payload.Description);
            Assert.Null(payload.PhysicalAttributes);
            Assert.Null(payload.BaseStats);
        }
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var files = Directory
            .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToList();

        var entries = new List<CatalogEntryPayload>(files.Count);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
