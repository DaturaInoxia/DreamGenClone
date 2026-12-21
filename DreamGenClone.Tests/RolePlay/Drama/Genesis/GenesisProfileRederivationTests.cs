using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// FIX-1: the draft edit re-derives an agent's preset-drawn stats when the preset selection changes. These tests use the
/// crafted B-193 fixture (two extra presets, so a selection change is a real pool change) and drive the same
/// <see cref="GenesisProfileRederivation"/> call the review service runs before validation.
/// </summary>
public sealed class GenesisProfileRederivationTests
{
    private const string WildWife = "wife.wild";
    private const string DutifulWife = "wife.dutiful";
    private const string HotLover = "sexself.hot";
    private const string ColdLover = "sexself.cold";
    private const string OverlappingLover = "sexself.overlapping";

    [Fact]
    public void ChangedSelection_RederivesEveryDimensionTheNewPresetsDeclare_AndKeepsTheOthers()
    {
        var input = InputWithProfilePresets();
        var draft = GenesisDraftBuilder.Build(input);
        var stale = WithWifePresets(draft.Seed, WildWife, HotLover);

        var rederived = GenesisProfileRederivation.Apply(input, stale, draft.Seed);
        var wife = RequireAgent(rederived, GenesisTestData.Becky);

        // The new personality declares warmth/conscience, the new sexual self declares libido. Every one is re-sampled
        // into its new range; the old fixture values were all 40-60.
        Assert.InRange(wife.Dimensions["disposition.warmth"], 0m, 10m);
        Assert.InRange(wife.Dimensions["disposition.conscience"], 0m, 10m);
        Assert.InRange(wife.Dimensions["sex.libido"], 70m, 90m);

        // A dimension the new selection does not declare keeps the value it had (here the fixture's 40-60 warmth pool).
        Assert.InRange(wife.Dimensions["disposition.attentiveness"], 40m, 60m);

        // The rest of the preset-drawn profile follows the selection too.
        Assert.Equal(new[] { "boldness" }, wife.TraitTags);
        Assert.Equal(new[] { "confidence" }, wife.Attractions);
        Assert.Equal(new[] { "kissing" }, wife.Desires);
        Assert.Equal(new[] { "praise" }, wife.Fantasies);

        // The other agents are untouched: re-derivation is per agent, not a whole-draft redraw.
        AssertSameDimensions(
            RequireAgent(draft.Seed, GenesisTestData.Ken),
            RequireAgent(rederived, GenesisTestData.Ken));
        AssertSameDimensions(
            RequireAgent(draft.Seed, GenesisTestData.Dean),
            RequireAgent(rederived, GenesisTestData.Dean));

        // The repaired seed passes the blocking validator the review service runs next.
        GenesisValidator.Validate(input, rederived, allowOpenPairs: true);
    }

    [Fact]
    public void SameSeedAndSelection_IsDeterministic_AndARepeatedSaveIsIdempotent()
    {
        var input = InputWithProfilePresets();
        var draft = GenesisDraftBuilder.Build(input);
        var stale = WithWifePresets(draft.Seed, WildWife, HotLover);

        var first = GenesisProfileRederivation.Apply(input, stale, draft.Seed);
        var second = GenesisProfileRederivation.Apply(input, stale, draft.Seed);

        AssertSameDimensions(
            RequireAgent(first, GenesisTestData.Becky),
            RequireAgent(second, GenesisTestData.Becky));

        // The new selection decides the declared values, not whatever the draft happened to hold before the save.
        var tamperedWife = RequireAgent(stale, GenesisTestData.Becky);
        var tamperedDimensions = new SortedDictionary<string, decimal>(tamperedWife.Dimensions, StringComparer.Ordinal)
        {
            ["disposition.warmth"] = 42m,
            ["disposition.conscience"] = 42m,
            ["sex.libido"] = 42m,
        };
        var tampered = stale with
        {
            Agents = stale.Agents
                .Select(agent => agent.AgentId == GenesisTestData.Becky
                    ? agent with { Dimensions = tamperedDimensions }
                    : agent)
                .ToList(),
        };
        AssertSameDimensions(
            RequireAgent(first, GenesisTestData.Becky),
            RequireAgent(GenesisProfileRederivation.Apply(input, tampered, draft.Seed), GenesisTestData.Becky));

        // Saving the already-re-derived draft again compares equal refs, so nothing is re-sampled and the values hold.
        var repeat = GenesisProfileRederivation.Apply(input, first, first);
        AssertSameDimensions(
            RequireAgent(first, GenesisTestData.Becky),
            RequireAgent(repeat, GenesisTestData.Becky));
        Assert.Equal(first.Draws, repeat.Draws);
    }

    [Fact]
    public void DifferentSelection_DrawsDifferentStats()
    {
        var input = InputWithProfilePresets();
        var draft = GenesisDraftBuilder.Build(input);

        var wild = GenesisProfileRederivation.Apply(
            input,
            WithWifePresets(draft.Seed, WildWife, HotLover),
            draft.Seed);
        var dutiful = GenesisProfileRederivation.Apply(
            input,
            WithWifePresets(draft.Seed, DutifulWife, ColdLover),
            draft.Seed);

        var wildWife = RequireAgent(wild, GenesisTestData.Becky);
        var dutifulWife = RequireAgent(dutiful, GenesisTestData.Becky);

        Assert.InRange(dutifulWife.Dimensions["disposition.warmth"], 80m, 90m);
        Assert.InRange(dutifulWife.Dimensions["disposition.conscience"], 80m, 90m);
        Assert.InRange(dutifulWife.Dimensions["sex.libido"], 0m, 10m);
        Assert.NotEqual(
            wildWife.Dimensions["disposition.warmth"],
            dutifulWife.Dimensions["disposition.warmth"]);
        Assert.NotEqual(wildWife.Dimensions["sex.libido"], dutifulWife.Dimensions["sex.libido"]);
    }

    /// <summary>
    /// FIX-1 item 2: a value the new selection does not declare cannot be re-derived. A genuinely invalid one fails
    /// GEN-007 and the message names it as a previous draw or a manual override and names the operator's two actions.
    /// </summary>
    [Fact]
    public void RetainedValueOutsideTheRegistry_NamesItsSourceAndTheOperatorAction()
    {
        var input = InputWithProfilePresets();
        var draft = GenesisDraftBuilder.Build(input);

        // disposition.receptivity is declared by the fixture personality but not by the new wild/dutiful presets, so it
        // is retained rather than re-sampled. 150 is outside the registry bounds.
        var stale = WithWifePresets(draft.Seed, WildWife, HotLover);
        var wife = RequireAgent(stale, GenesisTestData.Becky);
        var dimensions = new SortedDictionary<string, decimal>(wife.Dimensions, StringComparer.Ordinal)
        {
            ["disposition.receptivity"] = 150m,
        };
        wife = wife with { Dimensions = dimensions };
        stale = stale with
        {
            Agents = stale.Agents.Select(agent => agent.AgentId == GenesisTestData.Becky ? wife : agent).ToList(),
        };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisProfileRederivation.Apply(input, stale, draft.Seed));

        Assert.Equal("GEN-007", ex.Code);
        Assert.Contains("disposition.receptivity", ex.Message, StringComparison.Ordinal);
        Assert.Contains("manual override", ex.Message, StringComparison.Ordinal);
        Assert.Contains("previous preset selection", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Re-roll the Cast section", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A manual value the selected presets still declare is a genuine range violation: the validator keeps GEN-007 and
    /// names the recorded source and the action instead of reporting a bare number.
    /// </summary>
    [Fact]
    public void ManualValueOutsideTheSelectedRange_KeepsGen007WithANamedSource()
    {
        var input = GenesisTestData.Input();
        var draft = GenesisDraftBuilder.Build(input);
        var wife = RequireAgent(draft.Seed, GenesisTestData.Becky);
        var dimensions = new SortedDictionary<string, decimal>(wife.Dimensions, StringComparer.Ordinal)
        {
            ["disposition.attentiveness"] = 70m, // the fixture preset declares 40-60
        };
        wife = wife with { Dimensions = dimensions };
        var seed = draft.Seed with
        {
            Agents = draft.Seed.Agents.Select(agent => agent.AgentId == GenesisTestData.Becky ? wife : agent).ToList(),
        };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, seed, allowOpenPairs: true));

        Assert.Equal("GEN-007", ex.Code);
        Assert.Contains("outside the preset range [40, 60]", ex.Message, StringComparison.Ordinal);
        Assert.Contains("records its source as Preset", ex.Message, StringComparison.Ordinal);
        Assert.Contains("manual override", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Re-roll the Cast section", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A dimension declared by more than one selected preset follows the layer precedence (B-193 section 2, operator
    /// decision 2026-11-21): the sexual-self preset owns a value it shares with the personality preset, and the seed's
    /// provenance names the sexual-self preset, not the personality one.
    /// </summary>
    [Fact]
    public void ASharedDimension_ReDerivesFromTheHigherPrecedenceLayer()
    {
        var input = InputWithProfilePresets();
        var draft = GenesisDraftBuilder.Build(input);
        var stale = WithWifePresets(draft.Seed, WildWife, OverlappingLover);

        var rederived = GenesisProfileRederivation.Apply(input, stale, draft.Seed);
        var wife = RequireAgent(rederived, GenesisTestData.Becky);

        // Both selected presets declare disposition.warmth: WildWife puts it at 0-10, OverlappingLover at 80-90.
        Assert.InRange(wife.Dimensions["disposition.warmth"], 80m, 90m);
        Assert.Equal(
            OverlappingLover,
            rederived.Provenance["agent." + GenesisTestData.Becky + ".dimensions.disposition.warmth"].Ref);

        GenesisValidator.Validate(input, rederived, allowOpenPairs: true);
    }

    private static GenesisInput InputWithProfilePresets()
    {
        var presets = GenesisTestData.Presets();
        presets[WildWife] = PersonalityPreset(WildWife, 0m, 10m, 0m, 10m);
        presets[DutifulWife] = PersonalityPreset(DutifulWife, 80m, 90m, 80m, 90m);
        presets[HotLover] = SexualSelfPreset(HotLover, 70m, 90m);
        presets[ColdLover] = SexualSelfPreset(ColdLover, 0m, 10m);
        presets[OverlappingLover] = OverlappingSexualSelfPreset(OverlappingLover);
        return GenesisTestData.Input(presets: presets);
    }

    private static CharacterPreset PersonalityPreset(
        string id,
        decimal warmthMin,
        decimal warmthMax,
        decimal conscienceMin,
        decimal conscienceMax)
        => new(
            PresetLayer.Personality,
            ["wife"],
            [
                new DimensionRange("disposition.warmth", warmthMin, warmthMax),
                new DimensionRange("disposition.conscience", conscienceMin, conscienceMax),
            ],
            ["boldness"],
            ["confidence"],
            null,
            null,
            null,
            null,
            "voice " + id);

    private static CharacterPreset SexualSelfPreset(string id, decimal libidoMin, decimal libidoMax)
        => new(
            PresetLayer.SexualSelf,
            ["wife", "husband", "other", "background"],
            [new DimensionRange("sex.libido", libidoMin, libidoMax)],
            null,
            ["confidence"],
            new PoolAndCount([new TagWeight("kissing", 1m)], new CountRange(1, 1)),
            new PoolAndCount([new TagWeight("praise", 1m)], new CountRange(1, 1)),
            null,
            null,
            "voice " + id);

    /// <summary>A sexual-self preset that overlaps the personality layer on <c>disposition.warmth</c>.</summary>
    private static CharacterPreset OverlappingSexualSelfPreset(string id)
        => new(
            PresetLayer.SexualSelf,
            ["wife", "husband", "other", "background"],
            [
                new DimensionRange("sex.libido", 70m, 90m),
                new DimensionRange("disposition.warmth", 80m, 90m),
            ],
            null,
            ["confidence"],
            new PoolAndCount([new TagWeight("kissing", 1m)], new CountRange(1, 1)),
            new PoolAndCount([new TagWeight("praise", 1m)], new CountRange(1, 1)),
            null,
            null,
            "voice " + id);

    private static GenesisSeed WithWifePresets(GenesisSeed seed, string personality, string sexualSelf)
    {
        return seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId == GenesisTestData.Becky
                    ? agent with { PresetRefs = new GenesisPresetRefs(personality, sexualSelf, null) }
                    : agent)
                .ToList(),
        };
    }

    private static AgentSeed RequireAgent(GenesisSeed seed, string agentId)
        => seed.Agents.Single(agent => string.Equals(agent.AgentId, agentId, StringComparison.Ordinal));

    private static void AssertSameDimensions(AgentSeed expected, AgentSeed actual)
    {
        Assert.Equal(expected.Dimensions.Count, actual.Dimensions.Count);
        foreach (var pair in expected.Dimensions)
        {
            Assert.True(
                actual.Dimensions.TryGetValue(pair.Key, out var value),
                $"'{actual.AgentId}' lost dimension '{pair.Key}'.");
            Assert.Equal(pair.Value, value);
        }
    }
}
