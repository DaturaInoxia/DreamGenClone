using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// A (2026-12-10, operator ruling after session `b7ed8b7b`): the `husband.watchful` preset authored perceptiveness
/// 35-55 and attentiveness 15-35 while the engine's two awareness gates read those dims ABOVE its ceiling —
/// `discovery.someone-notices` needs BOTH >= 45 (D-016, `DECISIONS.md:170-176`) and `display.pretends` needs
/// attentiveness >= 40 (D-032, the complement of `display.unaware`'s <= 39). A watchful husband could therefore never
/// notice or discover anything, and behaved exactly like an oblivious one: seeded at 38.00 / 16.21 on `b7ed8b7b`, every
/// step failed those clauses (`failedClauses: perceptiveness`, `attentiveness`) and no `noticed`/`missed` fact was
/// written all night.
/// <para>
/// The ruling's calibration is CONTENT ONLY (the preset's own ranges): the gates keep their numbers, the preset clears
/// them, and the ladder of husband personalities stays ordered — oblivious below, watchful in the middle, observer
/// above. These are the proofs.
/// </para>
/// </summary>
public sealed class HusbandWatchfulCalibrationTests
{
    /// <summary>`discovery.someone-notices` reads it on BOTH dims (pack v6 preconditions).</summary>
    private const decimal DiscoveryAbilityFloor = 45m;

    /// <summary>`display.pretends` reads it as the complement of `display.unaware`'s `attentiveness &lt;= 39`.</summary>
    private const decimal DisplaySightFloor = 40m;

    [Fact]
    public void TheWatchfulHusband_ClearsTheDiscoveryGate_OnBothDims()
    {
        var preset = Preset("husband.watchful");
        var perceptiveness = Range(preset, "disposition.perceptiveness");
        var attentiveness = Range(preset, "disposition.attentiveness");

        Assert.True(
            perceptiveness.Min >= DiscoveryAbilityFloor,
            $"husband.watchful perceptiveness starts at {perceptiveness.Min} but discovery.someone-notices needs "
            + $">= {DiscoveryAbilityFloor}: a watchful husband could never awaken.");
        Assert.True(
            attentiveness.Min >= DiscoveryAbilityFloor,
            $"husband.watchful attentiveness starts at {attentiveness.Min} but discovery.someone-notices needs "
            + $">= {DiscoveryAbilityFloor}: a watchful husband could never awaken.");
    }

    [Fact]
    public void TheWatchfulHusband_SeesTheDisplay_AndIsNeverTheUnawareVariant()
    {
        var attentiveness = Range(Preset("husband.watchful"), "disposition.attentiveness");

        Assert.True(
            attentiveness.Min >= DisplaySightFloor,
            $"husband.watchful attentiveness starts at {attentiveness.Min} but display.pretends opens at "
            + $">= {DisplaySightFloor}: the watchful husband could never see a display and pretend.");
        Assert.True(
            attentiveness.Min > 39m,
            "husband.watchful must not sit inside display.unaware's `attentiveness <= 39` band: the 'he did not see "
            + "it' variant would be the one selected for him.");
    }

    /// <summary>
    /// The calibration must not flatten the husband family into one character: the watchful preset stays strictly
    /// below the observer (who is the most aware husband) and strictly above the oblivious (who misses everything).
    /// </summary>
    [Fact]
    public void TheCalibration_KeepsTheHusbandsOrdered()
    {
        var watchful = Preset("husband.watchful");
        var observer = Preset("husband.observer");
        var oblivious = Preset("husband.oblivious");

        Assert.True(
            Range(watchful, "disposition.perceptiveness").Max
                < Range(observer, "disposition.perceptiveness").Min,
            "husband.watchful perceptiveness now overlaps husband.observer's: the two personalities would read the "
            + "same things.");
        Assert.True(
            Range(watchful, "disposition.attentiveness").Min
                > Range(oblivious, "disposition.attentiveness").Max,
            "husband.watchful attentiveness now overlaps husband.oblivious's: the calibration would have erased the "
            + "preset it was meant to make real.");
    }

    private static CharacterPreset Preset(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        Assert.Equal(CatalogKinds.CharacterPreset, entry.Kind);
        Assert.Equal(entryId, entry.EntryId);

        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<CharacterPreset>(payload);
    }

    private static DimensionRange Range(CharacterPreset preset, string path)
        => preset.Ranges.Single(range => string.Equals(range.Path, path, StringComparison.Ordinal));
}
