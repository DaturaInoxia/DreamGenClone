using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.SessionHarness;
using DreamGenClone.SessionHarness.Drama;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Harness;

/// <summary>
/// CUCKOLD COMPLETE (2026-11-23): the two cast-control flags a validation sweep needs — <c>--husband-personality</c> and
/// <c>--other-character <scenarioCharId></c>, mirroring <c>--wife-personality</c> — and the pin rule they make possible:
/// <c>--husband-dimension</c> is validated against the CHOSEN preset's own range, before anything runs, with the range and
/// the preset named in the refusal.
/// <para>
/// This is level proof (f): the flags resolve the chosen presets, and the same pin gets a different verdict under a
/// different chosen husband — which is exactly the failure the operator hit ("my earlier pins failed at GEN-007 because the
/// drawn preset differed"). It needs no drama state, so it lives with the harness tests.
/// </para>
/// </summary>
public sealed class HarnessPresetPinTests
{
    // ── level proof (f) ─────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void LevelProofF_TheHusbandFlagsResolveTheChosenPreset_AndThePinIsCheckedAgainstItsRange()
    {
        // The operator's command line: a humiliating husband, a dominant other man, and a humiliation pin.
        var command = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(new[]
        {
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "30",
            "--husband-personality", "husband.yielding",
            "--other-character", "dean",
            "--husband-dimension", "disposition.humiliation=85",
            "--husband-dimension", "disposition.compersion=45",
        }));

        Assert.Equal("husband.yielding", command.HusbandPersonality);
        Assert.Equal(["dean"], command.OtherCharacters);
        Assert.NotNull(command.HusbandDimensions);
        Assert.Equal(2, command.HusbandDimensions!.Count);
        Assert.Equal(new DramaDimensionPin("disposition.humiliation", 85m), command.HusbandDimensions![0]);

        // The chosen preset resolves to its own range: humiliation [55, 85] on husband.yielding, compersion [45, 65].
        var yielding = Selections("husband.yielding", "sexself.balanced");
        Assert.Equal(new DimensionRange("disposition.humiliation", 55m, 85m), GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.humiliation", 85m, yielding));
        Assert.Equal(new DimensionRange("disposition.compersion", 45m, 65m), GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.compersion", 45m, yielding));

        // The SAME pin under the DRAWN preset would have failed: husband.proud's humiliation is [5, 25]. The error names the
        // range, the preset and the layer, so the operator knows which draw (or which flag) produced it.
        var proud = Selections("husband.proud", "sexself.balanced");
        var refusal = Assert.Throws<DramaConfigurationException>(() => GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.humiliation", 85m, proud));
        Assert.Equal("GEN-007", refusal.Code);
        Assert.Contains("[5, 25]", refusal.Message, StringComparison.Ordinal);
        Assert.Contains("husband.proud", refusal.Message, StringComparison.Ordinal);
        Assert.Contains("--husband-personality", refusal.Message, StringComparison.Ordinal);
        Assert.Contains("85", refusal.Message, StringComparison.Ordinal);

        // And a value inside the chosen preset's range is accepted for the proud husband too: the check is the RANGE, not a
        // hard-coded band.
        Assert.Equal(new DimensionRange("disposition.humiliation", 5m, 25m), GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.humiliation", 20m, proud));

        // A dimension the chosen presets do not declare has no range to be valid in: named, with the declared paths.
        var missing = Assert.Throws<DramaConfigurationException>(() => GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "other", "disposition.humiliation", 30m,
            Selections("om.dominant", "sexself.balanced")));
        Assert.Equal("GEN-007", missing.Code);
        Assert.Contains("om.dominant", missing.Message, StringComparison.Ordinal);
        Assert.Contains("declare no range", missing.Message, StringComparison.Ordinal);

        // The preset choice is on the profile line, and therefore in the session title and the run header: the sweep can
        // say which husband and which other man it validated.
        var profile = DramaCreateRunner.DescribeProfile(command);
        Assert.Contains("husband husband.yielding", profile, StringComparison.Ordinal);
        Assert.Contains("other characters dean", profile, StringComparison.Ordinal);
        Assert.Contains("pinned husband disposition.humiliation=85", profile, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGenesisLine_PrintsTheResolvedPresets_OfTheChosenCast()
    {
        // The transcript's `## Genesis` line reads the ACCEPTED seed's preset refs. The draft edit the flags drive is what
        // writes those refs, so a run with the two flags reports the husband and the other man it actually cast — the
        // operator asked for this line specifically, because a sweep that cannot see the preset cannot trust the night.
        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["sex.libido"] = 55m,
            ["disposition.conscience"] = 60m,
            ["disposition.boundaryFirmness"] = 55m,
            ["disposition.impulseControl"] = 55m,
            ["disposition.selfRegard"] = 55m,
            ["affect.tension"] = 20m,
        };
        var genesis = new ReviewGenesis(
            "Accepted",
            "operator",
            "warm",
            [
                new ReviewWifeProfile("becky", "Becky", "wife.uninhibited", "sexself.balanced", dimensions),
                new ReviewWifeProfile("ken", "Ken", "husband.yielding", "sexself.balanced", dimensions),
                new ReviewWifeProfile("dean", "Dean", "om.dominant", "sexself.high-libido", dimensions),
            ],
            []);
        var run = new ReviewRun(
            0, "session-1", 1L, "Completed", Completed: true, LimitReached: false, MaxSteps: 10, StepsPlayed: 2,
            CommittedSteps: 3, WallMilliseconds: 1, LlmCalls: 0, LlmCallFailures: 0,
            LlmCallsByRole: new SortedDictionary<string, int>(StringComparer.Ordinal),
            FailedAtStep: null, FailureCode: null, FailureStage: null, FailureMessage: null, Crash: null,
            Genesis: genesis, Beats: [], IsolationWarnings: [], G2: []);

        var transcript = DramaCreateRunner.BuildTranscript(run);
        Assert.Contains("- Ken (`ken`): husband.yielding + sexself.balanced;", transcript, StringComparison.Ordinal);
        Assert.Contains("- Dean (`dean`): om.dominant + sexself.high-libido;", transcript, StringComparison.Ordinal);
    }

    [Fact]
    public void TheHelp_NamesBothNewFlags_AndTheyDefaultToTheDrawnPresets()
    {
        Assert.Contains("--husband-personality <id>", HarnessCommandLine.Usage, StringComparison.Ordinal);
        Assert.Contains("--other-character <scenarioCharId>", HarnessCommandLine.Usage, StringComparison.Ordinal);
        Assert.Contains("validated against the CHOSEN personality preset's range", HarnessCommandLine.Usage, StringComparison.Ordinal);

        var plain = Assert.IsType<DramaCreateCommand>(HarnessCommandLine.Parse(new[]
        {
            "drama-create", "--source-db", "db.db", "--out", "out", "--max-steps", "5",
        }));
        Assert.Null(plain.HusbandPersonality);
        Assert.Empty(plain.OtherCharacters!);

        // The profile line is unchanged when the flags are absent: a drawn husband is reported as the scenario default.
        Assert.DoesNotContain("husband ", DramaCreateRunner.DescribeProfile(plain), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ThePinMerge_ReadsTheHigherPrecedenceLayer_SoTheSexualSelfCanNarrowThePersonality()
    {
        // A personality that declares compersion [45, 65] and a sexual-self that declares [70, 90]: the sexual-self wins
        // (the B-193 layer order), and the pin is checked against the range the agent will actually be sampled from.
        var selections = Selections("husband.yielding", "sexself.cuckold");
        Assert.Equal(new DimensionRange("disposition.compersion", 70m, 90m), GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.compersion", 85m, selections));
        var refused = Assert.Throws<DramaConfigurationException>(() => GenesisPresetRanges.RequireOperatorPin(
            "--husband-dimension", "--husband-personality", "husband", "disposition.compersion", 60m, selections));
        Assert.Contains("[70, 90]", refused.Message, StringComparison.Ordinal);
        Assert.Contains("sexself.cuckold", refused.Message, StringComparison.Ordinal);
    }

    private static IReadOnlyList<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)> Selections(
        string personalityId,
        string sexualSelfId)
        => new (string, PresetLayer, IReadOnlyList<DimensionRange>)[]
        {
            (personalityId, PresetLayer.Personality, Preset(personalityId)),
            (sexualSelfId, PresetLayer.SexualSelf, Preset(sexualSelfId)),
        };

    private static IReadOnlyList<DimensionRange> Preset(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<CharacterPreset>(payload).Ranges;
    }
}
