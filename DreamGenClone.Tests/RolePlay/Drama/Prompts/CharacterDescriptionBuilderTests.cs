using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-171 (2026-12-04, operator: "we also need the character description, i mean what does dean look like? he has a large
/// thick very nice penis"). The character's authored definition carries the appearance and the observable body; the scene
/// prompt's CHARACTERS block composes it, in prose, from exactly those fields.
/// </summary>
public sealed class CharacterDescriptionBuilderTests
{
    [Fact]
    public void DeansDescription_CarriesWhatHeLooksLike_AndTheEndowment()
    {
        var text = CharacterDescriptionBuilder.Text(Load("char.campground-dean"));

        Assert.Contains("45", text, StringComparison.Ordinal);
        Assert.Contains("6'1", text, StringComparison.Ordinal);
        Assert.Contains("Caucasian", text, StringComparison.Ordinal);
        Assert.Contains("brown", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("green", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a long, thick cock", text, StringComparison.Ordinal);
        Assert.Contains("tireless", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("massive", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BeckysDescription_CarriesHerAppearanceAndBody()
    {
        var text = CharacterDescriptionBuilder.Text(Load("char.campground-becky"));

        Assert.Contains("50", text, StringComparison.Ordinal);
        Assert.Contains("5'8", text, StringComparison.Ordinal);
        Assert.Contains("an extremely tight cunt", text, StringComparison.Ordinal);
        Assert.Contains("highly sensitive", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("very wet", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("multi-orgasmic", text, StringComparison.OrdinalIgnoreCase);
    }

    private static CharacterDefinition Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
