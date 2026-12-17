using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Slice 2 content invariant: every encounter act carries both authored exposure fields, every non-encounter row carries
/// neither, and the register variants inherit the base act's metadata unless the variant explicitly re-authors it.
/// </summary>
public sealed class EncounterExposureMetadataTests
{
    private static readonly string[] RegisterSuffixes = [".hesitant", ".hungry", ".performative"];

    [Fact]
    public void EncounterActs_RequireMetadata_AndNonEncounterRows_CarryNone()
    {
        foreach (var (id, payload) in Storylets())
        {
            var isEncounter = ActExposure.IsEncounterAct(payload);
            if (isEncounter)
            {
                Assert.NotNull(payload.ExposureTier);
                Assert.NotNull(payload.PublicContact);
                var reading = ActExposure.For(payload, id);
                Assert.NotNull(reading);
                if (payload.ExposureTier == ExposureTier.None)
                {
                    Assert.Null(reading!.RequiredCap);
                }
                else
                {
                    Assert.NotNull(reading!.RequiredCap);
                }
            }
            else
            {
                Assert.Null(payload.ExposureTier);
                Assert.Null(payload.PublicContact);
                Assert.Null(ActExposure.For(payload, id));
            }
        }
    }

    [Fact]
    public void RegisterVariants_InheritTheBaseEncounterExposure()
    {
        var all = Storylets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal);
        foreach (var (id, payload) in all)
        {
            var suffix = RegisterSuffixes.FirstOrDefault(candidate =>
                id.EndsWith(candidate, StringComparison.Ordinal));
            if (suffix is null)
            {
                continue;
            }

            var baseId = id[..^suffix.Length];
            if (!all.TryGetValue(baseId, out var basePayload)
                || !ActExposure.IsEncounterAct(basePayload)
                || !ActExposure.IsEncounterAct(payload))
            {
                continue;
            }

            Assert.Equal(basePayload.ExposureTier, payload.ExposureTier);
            Assert.Equal(basePayload.PublicContact, payload.PublicContact);
        }
    }

    private static IEnumerable<(string Id, Storylet Payload)> Storylets()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.TopDirectoryOnly)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            yield return (
                entry.EntryId,
                Assert.IsType<Storylet>(
                    PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)));
        }
    }
}
