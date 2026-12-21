using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-089 (2026-11-27): THE LADDER ABOVE 1x IS RETIRED; THE ACTS ARE THE ESCALATION. The retired family carried a five-level
/// intensity scale with its own band-authoring invariants (`LadderIntensityBandTests`, parked with the rungs). What still has to
/// hold is simpler and belongs to the acts: every act declares a usable band, the band never inverts, and the deeper the act the
/// later it may be rendered - so a tier-8 act can never be scheduled at the envelope's first level.
/// </summary>
public sealed class ActBandTests
{
    [Fact]
    public void EveryAct_DeclaresANonDegenerateBand()
    {
        foreach (var (id, band) in Bands())
        {
            Assert.InRange(band.Min, 1, 8);
            Assert.InRange(band.Max, 1, 8);
            Assert.True(band.Min <= band.Max, $"{id}: band {band.Min}-{band.Max} is inverted");
        }
    }

    [Fact]
    public void TheDeepestActs_AreNeverAuthoredAtTheOpeningLevels()
    {
        // A tier-7/8 act (penetrative) must not be renderable inside the envelope's first bands; the acts below it may be.
        foreach (var (id, band) in Bands())
        {
            if (id.Contains("penetrative", StringComparison.Ordinal))
            {
                // D-132 (2026-11-28): the INTENSITY rungs are 1..5 (the catalog validator rejects 6+), so a tier-7/8 act lives at the
                // top of the five-level scale - the tier itself is carried by the act code (7a/8g), not by the band.
                Assert.True(band.Min >= 4, $"{id}: tier-7/8 act authored at band {band.Min}-{band.Max}");
            }
        }
    }

    private static IReadOnlyList<(string Id, IntensityBand Band)> Bands()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var bands = new List<(string, IntensityBand)>();
        foreach (var file in Directory.EnumerateFiles(directory, "act.*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            var storylet = Assert.IsType<Storylet>(payload);
            bands.Add((entry.EntryId, storylet.IntensityBand));
        }

        return bands;
    }
}
