using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THE APPROACH NAMES THE WANT (2026-12-04, session c8bc01b4 step 3). The operator heard the model write "So I'm
/// starting it" — starting WHAT? The old contract said "the beginning" and "the first move" and never named the
/// object, so the prose stayed vague. The approach is a sexual proposition: it must say what she wants, in her own
/// appetite, and forbid the vague "it".
/// </summary>
public sealed class ApproachContentTests
{
    [Fact]
    public void TheApproach_NamesTheSexualWant_AndForbidsAVagueStart()
    {
        var storylet = Load("fling.approach");
        var contract = storylet.Contract;
        var mustInclude = string.Join(" ", contract.MustInclude);

        Assert.Contains("what she wants", mustInclude, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tonight", mustInclude, StringComparison.OrdinalIgnoreCase);
        Assert.True(
            mustInclude.Contains("fucked", StringComparison.OrdinalIgnoreCase)
            || mustInclude.Contains("sex", StringComparison.OrdinalIgnoreCase),
            "the approach must name the sexual object, not a vague 'start'.");

        // Her own appetite is on the page: the character's desires and the attraction that drives it.
        Assert.Contains("kissing", mustInclude, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("confidence", mustInclude, StringComparison.OrdinalIgnoreCase);

        var mustNot = string.Join(" ", contract.MustNot);
        Assert.Contains("vague", mustNot, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("with no object", mustNot, StringComparison.OrdinalIgnoreCase);
    }

    private static Storylet Load(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
