using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FIX 1 (iteration 2, operator standard "there should be explicit hardcore scenes in the prose"): a ladder beat's
/// <c>intensityBand</c> states how explicit its CONTENT is, not its ordinal position in the 32-rung chain.
/// <para>
/// The measured defect: the old converter mapped stage -> rung (stages 1-2 -> 1, 6-7 -> 4, 8 -> 5) with a degenerate
/// band, so every rung of a 20-25 beat night rendered at rung 1 (session <c>c2f7fa00</c>: 22 beats, deepest beat 1e,
/// every escalation at rung 1, prose chaste by construction). Rung 4 needed storylet #22 of 32, which the night cannot
/// reach. These tests pin the authored table, the heat-driven rung inside it, and the fact that the timeframe envelope
/// still caps the night (A-41: the envelope permits, it never commands).
/// </para>
/// </summary>
public sealed class LadderIntensityBandTests
{
    /// <summary>
    /// The authored band table. The level is the least explicit register the code's content can honestly be written in
    /// (rung 1 chaste, 2 suggestive, 3 sensual without graphic anatomy, 4 explicit erotica, 5 hardcore) and the ceiling is
    /// two rungs above it: the register span over which the same act is described more explicitly, never a new act.
    /// </summary>
    [Theory]
    [InlineData("1a", 1, 3)]
    [InlineData("1b", 1, 3)]
    [InlineData("1c", 2, 4)]
    [InlineData("1d", 2, 4)]
    [InlineData("1e", 2, 4)]
    [InlineData("1f", 2, 4)]
    [InlineData("1g", 2, 4)]
    [InlineData("2a", 3, 5)]
    [InlineData("2b", 3, 5)]
    [InlineData("2c", 3, 5)]
    [InlineData("2d", 3, 5)]
    [InlineData("2e", 3, 5)]
    [InlineData("3a", 4, 5)]
    [InlineData("3b", 4, 5)]
    [InlineData("3c", 4, 5)]
    [InlineData("4d", 4, 5)]
    [InlineData("5a", 5, 5)]
    [InlineData("5b", 5, 5)]
    [InlineData("6a", 5, 5)]
    [InlineData("8b", 5, 5)]
    [InlineData("8g", 5, 5)]
    public void LadderBeat_IsAuthoredByContentLevelNotByChainPosition(string code, int min, int max)
    {
        var band = Storylet("ladder." + code).Payload.IntensityBand;

        Assert.Equal(min, band.Min);
        Assert.Equal(max, band.Max);
    }

    /// <summary>
    /// The floor is what the content IS and the ceiling is the register it can be written in, so no ladder beat below
    /// the top content level may have a degenerate band - that would make its rung a property of the chain again. The
    /// oral and penetrative beats are level 5 with a <c>[5,5]</c> band, which is the scale's top and not a degenerate
    /// authoring: there is no rung 6.
    /// </summary>
    [Fact]
    public void NoLadderBeatBelowTheTopLevel_HasADegenerateBand()
    {
        foreach (var file in LadderFiles())
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var band = Storylet(id).Payload.IntensityBand;
            if (band.Min >= 5)
            {
                Assert.Equal(5, band.Max);
                continue;
            }

            Assert.True(
                band.Max > band.Min,
                $"{id} has the degenerate band [{band.Min}, {band.Max}]; a ladder rung's intensity would again be its "
                + "position in the chain rather than its content.");
        }
    }

    /// <summary>
    /// The band's floor rises with the content: the escalation's levels are non-decreasing along the chain, so a later
    /// code can never be authored as LESS explicit than an earlier one.
    /// </summary>
    [Fact]
    public void LadderBands_AreNonDecreasingAlongTheChain()
    {
        var previous = 0;
        foreach (var file in LadderFiles())
        {
            var band = Storylet(Path.GetFileNameWithoutExtension(file)).Payload.IntensityBand;
            Assert.True(
                band.Min >= previous,
                $"{Path.GetFileNameWithoutExtension(file)} is authored at level {band.Min}, below the previous rung's "
                + $"level {previous}.");
            previous = band.Min;
        }
    }

    /// <summary>
    /// The measured acceptance: a CHARGED beat - arousal 100, privacy 100, three prior rungs, no inhibiting affect
    /// (<c>heat = 1</c>) - renders at the top of its band. 1c (the first kiss) reaches rung 4, 2b (tops removed) and 3a
    /// (first intimate touch) reach the envelope's 4, and 5a (first oral) is rung 5. Under the old map every one of the
    /// reachable codes was rung 1.
    /// </summary>
    [Theory]
    [InlineData("1c", 4)]
    [InlineData("2b", 4)]
    [InlineData("3a", 4)]
    [InlineData("5a", 5)]
    public void ChargedLadderBeat_RendersAtTheEnvelopesCeiling_NotAtItsChainPosition(string code, int expected)
    {
        // The party's 12.5%-50% window (clock 300 of 960) permits every rung through 4; the band tops above that are
        // capped by the envelope, which is the night's ceiling and stays.
        var decision = Resolve(Storylet("ladder." + code).Payload.IntensityBand, clockMinute: 300, envelopeMax: 4, FullyCharged);

        Assert.Equal(expected, decision.Rung);
    }

    /// <summary>
    /// The same beat in a cold situation (public, unaroused, guilty and tense, no history: <c>heat = 0</c>) sits at the
    /// bottom of its band. The band PERMITS; the situation decides.
    /// </summary>
    [Fact]
    public void ColdLadderBeat_StaysAtItsContentFloor()
    {
        var band = Storylet("ladder.1c").Payload.IntensityBand;
        var cold = new RungContext(Privacy: 0m, Arousal: 0m, IntimacySteps: 0, Guilt: 100m, Tension: 100m);

        var decision = Resolve(band, clockMinute: 300, envelopeMax: 4, cold);

        Assert.Equal(band.Min, decision.Rung);
    }

    /// <summary>
    /// A-41's ceiling still wins: at clock 30 the party's first window permits rung 2 only, so the charged first kiss -
    /// which can render at 4 later in the evening - renders at 2. The envelope is not lowered, removed or bypassed.
    /// </summary>
    [Fact]
    public void ChargedLadderBeat_IsStillCappedByTheEnvelope()
    {
        var decision = Resolve(Storylet("ladder.1c").Payload.IntensityBand, clockMinute: 300, envelopeMax: 2, FullyCharged);

        Assert.Equal(2, decision.Rung);
    }

    /// <summary>Every A-41 input at its hottest: aroused, established, alone, unconflicted. <c>heat = 1</c>.</summary>
    private static readonly RungContext FullyCharged =
        new(Privacy: 100m, Arousal: 100m, IntimacySteps: 3, Guilt: 0m, Tension: 0m);

    private static IntensityDecision Resolve(IntensityBand band, int clockMinute, int envelopeMax, RungContext context)
        => IntensityExecutor.Resolve(
            DramaFixtures.Timeframe(envelope: [new IntensityEnvelopePoint(0m, 1m, envelopeMax)]),
            clockMinute,
            DramaFixtures.Settings(floor: 1, ceiling: 5).Intensity,
            band,
            Rungs(),
            context);

    private static IReadOnlyList<IntensityRungEntry> Rungs()
        =>
        [
            Rung(1),
            Rung(2),
            Rung(3),
            Rung(4),
            Rung(5),
        ];

    private static IntensityRungEntry Rung(int rung)
        => new(
            rung,
            new IntensityRung(
                rung,
                $"rung.{rung}",
                new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                [],
                [],
                "BuildUp"));

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(StoryletPath(id)));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static IReadOnlyList<string> LadderFiles()
        => Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"), "ladder.*.md")
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();

    private static string StoryletPath(string id)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
}
