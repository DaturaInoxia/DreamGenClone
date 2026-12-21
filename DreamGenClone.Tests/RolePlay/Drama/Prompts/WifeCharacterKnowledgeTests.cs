using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-494 (operator, 2026-12-19): the wife's two-men knowledge block carries BOTH men's full physical descriptions -
/// endowment and sexual-performance bands included - once she has crossed with the other man. Before that crossing she
/// knows her husband in full and only what she can see of the other man; his bands are not handed to her.
/// </summary>
public sealed class WifeCharacterKnowledgeTests
{
    [Fact]
    public void BeforeTheCrossing_OnlyTheHusbandIsKnownInFull()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: false,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"));

        var otherLine = Line(block, "Dean (other):");
        Assert.Contains("6'1", otherLine, StringComparison.Ordinal);
        Assert.Contains("Caucasian", otherLine, StringComparison.Ordinal);
        Assert.Contains("has not yet been with Dean", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("a long, thick cock", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("sexual skill", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("stamina", otherLine, StringComparison.Ordinal);

        var husbandLine = Line(block, "Ken (husband):");
        Assert.Contains("a below average length, slender cock", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual skill Below average", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Shyly submissive", husbandLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Below average", husbandLine, StringComparison.Ordinal);
    }

    [Fact]
    public void AfterTheCrossing_BothMenAreKnownInFull()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: true,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"));

        var otherLine = Line(block, "Dean (other):");
        Assert.Contains("a long, thick cock", otherLine, StringComparison.Ordinal);
        Assert.Contains("sexual skill Virtuoso", otherLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Confidently assertive", otherLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Exceptional", otherLine, StringComparison.Ordinal);
        Assert.Contains("stamina Tireless", otherLine, StringComparison.Ordinal);
        Assert.Contains("recovery Near-instant", otherLine, StringComparison.Ordinal);
        Assert.Contains("ejaculation Massive", otherLine, StringComparison.Ordinal);
        Assert.DoesNotContain("has not yet been with", block, StringComparison.Ordinal);

        var husbandLine = Line(block, "Ken (husband):");
        Assert.Contains("a below average length, slender cock", husbandLine, StringComparison.Ordinal);
        Assert.Contains("sexual confidence Shyly submissive", husbandLine, StringComparison.Ordinal);
        Assert.Contains("oral skill Below average", husbandLine, StringComparison.Ordinal);
    }

    [Fact]
    public void AfterTheCrossing_ThePairInstructionCarriesBothBodiesAndHerOrgams()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: true,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"),
            wife: Load("char.becky"));

        Assert.Contains("When Dean and Becky are together", block, StringComparison.Ordinal);
        Assert.Contains("he feels how tight and wet she is and knows what a good pussy she has", block, StringComparison.Ordinal);
        Assert.Contains("she can come easily and again and again with a lover this skilled", block, StringComparison.Ordinal);
    }

    [Fact]
    public void BeforeTheCrossing_ThePairInstructionIsAbsent()
    {
        var block = WifeCharacterKnowledge.Build(
            crossed: false,
            wifeDisplayName: "Becky",
            otherDisplayName: "Dean",
            other: Load("char.dean"),
            husbandDisplayName: "Ken",
            husband: Load("char.party-husband"),
            wife: Load("char.becky"));

        Assert.DoesNotContain("When Dean and Becky are together", block, StringComparison.Ordinal);
    }

    private static string Line(string block, string prefix)
        => block.Split('\n').Single(line => line.StartsWith(prefix, StringComparison.Ordinal));

    private static CharacterDefinition Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
