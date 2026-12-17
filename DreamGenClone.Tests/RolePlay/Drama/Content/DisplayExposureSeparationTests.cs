using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Slice 1 separation proof: the display is not an encounter exposure act. It carries no encounter exposure metadata,
/// never enters ExposurePolicy, and its witness/risk/audience code never mentions the encounter router or exposure
/// configuration. The only names allowed here are the display's own.
/// </summary>
public sealed class DisplayExposureSeparationTests
{
    private static readonly string[] ForbiddenTokens =
    [
        "ExposurePolicy",
        "ExposureRoutePlanner",
        "exposureTier",
        "publicContact",
        "exposureRisk",
    ];

    private static readonly string[] DisplaySourceFiles =
    [
        Path.Combine("DreamGenClone.Domain", "RolePlay", "Drama", "Director", "DisplayWitness.cs"),
        Path.Combine("DreamGenClone.Domain", "RolePlay", "Drama", "Director", "DisplayRisk.cs"),
        Path.Combine("DreamGenClone.Domain", "RolePlay", "Drama", "Director", "DisplayAudience.cs"),
        Path.Combine("DreamGenClone.Infrastructure", "RolePlay", "Drama", "Migration", "DisplayStoryletConverter.cs"),
    ];

    [Fact]
    public void DisplayRows_CarryNoEncounterExposureMetadata_AndExposurePolicyDoesNotGateThem()
    {
        foreach (var (entryId, payload) in DisplayStorylets())
        {
            foreach (var token in ForbiddenTokens)
            {
                Assert.DoesNotContain(token, payload.Preconditions, StringComparison.Ordinal);
                Assert.DoesNotContain(token, string.Join(" ", payload.Effects), StringComparison.Ordinal);
                Assert.DoesNotContain(token, string.Join(" ", payload.Tags), StringComparison.Ordinal);
            }

            Assert.Null(payload.ExposureTier);
            Assert.Null(payload.PublicContact);
            Assert.Null(ExposurePolicy.RequiredCap(new StoryletEntry(entryId, 1, payload)));
        }
    }

    [Fact]
    public void DisplaySource_DoesNotUseTheEncounterExposurePolicyOrRoutePlanner()
    {
        var root = TestRepositoryRoot.Find();
        foreach (var relative in DisplaySourceFiles)
        {
            var source = File.ReadAllText(Path.Combine(root, relative));
            foreach (var token in ForbiddenTokens)
            {
                Assert.DoesNotContain(token, source, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void DisplayWitness_DoesNotUseTheConcealedWatcherPov()
    {
        var source = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Domain",
            "RolePlay",
            "Drama",
            "Director",
            "DisplayWitness.cs"));
        Assert.DoesNotContain("WatcherPov", source, StringComparison.Ordinal);
    }

    private static IEnumerable<(string EntryId, Storylet Payload)> DisplayStorylets()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        foreach (var file in Directory.EnumerateFiles(packDir, "display*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            if (!file.Contains($"{Path.DirectorySeparatorChar}Storylet{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (entry.Kind == CatalogKinds.Storylet
                && entry.EntryId.StartsWith("display.", StringComparison.Ordinal))
            {
                yield return (
                    entry.EntryId,
                    Assert.IsType<Storylet>(
                        PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)));
            }
        }
    }
}
