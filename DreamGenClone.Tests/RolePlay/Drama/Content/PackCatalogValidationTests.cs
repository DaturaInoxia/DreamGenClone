using DreamGenClone.Domain.RolePlay.Drama.Catalog;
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
    public void Pack_PassesTheCrossEntryCatalogValidator()
    {
        var entries = LoadPack();
        Assert.NotEmpty(entries);

        var exception = Record.Exception(() => CatalogValidator.Validate(entries));
        Assert.True(
            exception is null,
            $"The content pack failed the catalog validator: {exception?.Message}");
    }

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
