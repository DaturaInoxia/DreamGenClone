using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-508 content contract: the three other-man overtures write their own advance-started fact, and no storylet writes
/// display-answered (that exchange belongs to the display-response resolver, not to a later contact beat).
/// </summary>
public sealed class DisplayOvertureContentTests
{
    [Theory]
    [InlineData("om.flirt", DisplayResponseState.Overture)]
    [InlineData("om.leading-question", DisplayResponseState.Overture)]
    [InlineData("om.proposition", DisplayResponseState.Formal)]
    public void Overture_WritesAdvanceStarted(string storyletId, string kind)
    {
        var storylet = LoadStorylet(storyletId);

        Assert.Contains(
            storylet.Effects,
            effect => effect.Contains("'advance-started'", StringComparison.Ordinal)
                && effect.Contains($"kind: '{kind}'", StringComparison.Ordinal)
                && effect.Contains($"beat: '{storyletId}'", StringComparison.Ordinal));
    }

    [Fact]
    public void NoStorylet_WritesDisplayAnswered()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var path in Directory.EnumerateFiles(directory, "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            if (entry.Kind != "Storylet")
            {
                continue;
            }

            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            var effects = payload.Effects
                .Concat(payload.Checks.SelectMany(check => check.Outcomes).SelectMany(outcome => outcome.Effects));
            Assert.DoesNotContain(
                effects,
                effect => effect.Contains("fact('display-answered'", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void AdvanceStarted_HasAValidFactType()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", "advance-started.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var factType = Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Equal("advance-started", entry.EntryId);
        Assert.Contains(factType.Args, arg => arg.Name == "kind" && arg.Required);
        Assert.Contains(factType.Args, arg => arg.Name == "beat" && arg.Required);
    }

    private static Storylet LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}