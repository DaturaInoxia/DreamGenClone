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
        // D-494: every authored physical trait reaches the prompt, not only the old subset.
        Assert.Contains("sexual confidence Confidently assertive", text, StringComparison.Ordinal);
        Assert.Contains("oral skill Exceptional", text, StringComparison.Ordinal);
        Assert.Contains("clothing style: Rugged/Casual", text, StringComparison.Ordinal);
        Assert.Contains("attractiveness: 10", text, StringComparison.Ordinal);
        Assert.Contains("How to show these traits", text, StringComparison.Ordinal);
        Assert.Contains("He has a long, thick cock", text, StringComparison.Ordinal);
    }

    [Fact]
    public void DeansObservableAppearance_OmitsTheBodyUntilHeIsKnown()
    {
        var definition = Load("char.campground-dean");
        var appearance = CharacterDescriptionBuilder.AppearanceText(definition);
        var full = CharacterDescriptionBuilder.Text(definition);

        Assert.Contains("6'1", appearance, StringComparison.Ordinal);
        Assert.Contains("Caucasian", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("a long, thick cock", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual skill", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("stamina", appearance, StringComparison.Ordinal);
        Assert.DoesNotContain("How to show these traits", appearance, StringComparison.Ordinal);

        Assert.Contains("a long, thick cock", full, StringComparison.Ordinal);
        Assert.Contains("sexual skill", full, StringComparison.Ordinal);
        Assert.Contains("stamina", full, StringComparison.Ordinal);
        Assert.Contains("How to show these traits", full, StringComparison.Ordinal);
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
        Assert.Contains("sexual confidence Passively receptive", text, StringComparison.Ordinal);
        Assert.Contains("clothing style: Casual", text, StringComparison.Ordinal);
        Assert.Contains("attractiveness: 7", text, StringComparison.Ordinal);
        Assert.Contains("How to show these traits", text, StringComparison.Ordinal);
        Assert.Contains("Her cunt is extremely tight", text, StringComparison.Ordinal);
        Assert.Contains("comes easily and can come again and again", text, StringComparison.Ordinal);
    }

    [Fact]
    public void PartyBecky_CarriesHerPerformanceTraitsToo()
    {
        // D-494: the Party's Becky authors sexual skill, drive and oral skill; the campground Becky does not, and an
        // unauthored field is omitted rather than invented. The Party definition is the one the app session runs.
        var text = CharacterDescriptionBuilder.Text(Load("char.becky"));

        Assert.Contains("sexual skill Skilled", text, StringComparison.Ordinal);
        Assert.Contains("sexual drive High", text, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Passively receptive", text, StringComparison.Ordinal);
        Assert.Contains("oral skill Skilled", text, StringComparison.Ordinal);
        Assert.Contains("good in bed", text, StringComparison.Ordinal);
        Assert.Contains("wants sex regularly and is eager for it", text, StringComparison.Ordinal);
    }

    private static CharacterDefinition Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
