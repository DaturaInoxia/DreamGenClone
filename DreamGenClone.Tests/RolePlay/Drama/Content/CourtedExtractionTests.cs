using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Session 6a017606 step 6: the extractor wrote `courted {a: wife, b: Sam}` while the FactType contract is "a is the
/// other man, b the wife". The extraction prompt carries only the FactType's extractionHint (plus its argument names and
/// types), not its Description, so the hint itself must state the orientation. These tests pin the hint and prove that
/// the rendered extraction prompt the model actually receives carries it.
/// </summary>
public sealed class CourtedExtractionTests
{
    [Fact]
    public void TheCourtedHint_StatesTheAuthoredArgumentOrientation()
    {
        var hint = LoadFactType("courted").Payload.ExtractionHint;

        Assert.Contains("a is the other man", hint, StringComparison.Ordinal);
        Assert.Contains("b is the wife", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCourtedHint_ReachesTheRenderedExtractionPrompt()
    {
        const string wife = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
        const string page = "Sam did not look away, and neither did she.";
        var request = new ExtractionRequest(
            "session",
            "live-step-6",
            6,
            200,
            [new ExtractionPosition(wife, "Becky", AgentControl.Engine, page, string.Empty, page)],
            [],
            LoadFactTypes(),
            SceneText: page,
            Locations: DramaFixtures.Locations());

        var prompt = ExtractionPromptTemplate.BuildUserPrompt(request)
            .Replace("\\u0027", "'", StringComparison.Ordinal);

        Assert.Contains("\"factTypeId\":\"courted\"", prompt, StringComparison.Ordinal);
        Assert.Contains("a is the other man", prompt, StringComparison.Ordinal);
        Assert.Contains("b is the wife", prompt, StringComparison.Ordinal);
    }

    private static FactTypeEntry LoadFactType(string entryId)
        => LoadFactTypes().Single(entry => entry.Id == entryId);

    private static IReadOnlyList<FactTypeEntry> LoadFactTypes()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<FactTypeEntry>();
        foreach (var file in Directory
                     .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.FactType, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = Assert.IsType<FactType>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            entries.Add(new FactTypeEntry(entry.EntryId, payload));
        }

        return entries;
    }
}
