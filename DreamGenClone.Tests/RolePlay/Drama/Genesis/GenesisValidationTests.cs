using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>B-193 8.3: one crafted setup per GEN code, plus the two warnings.</summary>
public sealed class GenesisValidationTests
{
    [Fact]
    public void Gen001_NoStartingCast_Blocks()
    {
        var setup = GenesisTestData.Setup() with { Cast = [] };
        var input = GenesisTestData.Input() with { Setup = setup };

        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-001", ex.Code);
    }

    [Fact]
    public void Gen002_BoundRoleNotInCast_Blocks()
    {
        var input = GenesisTestData.Input();
        input = input with { BoundRoleIds = ["wife", "husband", "other", "intruder"] };

        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-002", ex.Code);
        Assert.Contains("intruder", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Gen003_MissingPersonalityPresetOptions_Blocks()
    {
        var characters = GenesisTestData.Characters();
        var becky = characters["char.becky"];
        characters["char.becky"] = becky with
        {
            Presets = new CharacterPresets(
                new PresetOptions([]),
                new PresetOptions([new PresetOption(GenesisTestData.SexualSelfPreset, 1m)]),
                null),
        };

        var input = GenesisTestData.Input(characters: characters);
        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-003", ex.Code);
    }

    [Fact]
    public void Gen004_OpenPairWithoutOrigin_BlocksAfterProposalStage()
    {
        var input = GenesisTestData.Input(openPair: true);
        var draft = GenesisDraftBuilder.Build(input);

        Assert.Contains(draft.Gaps, g => g.Code == "GEN-004");

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, draft.Seed, allowOpenPairs: false));
        Assert.Equal("GEN-004", ex.Code);
        Assert.Contains(GenesisTestData.Becky, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Gen005_MissingCoupleSeed_Blocks()
    {
        var input = GenesisTestData.Input();
        var draft = GenesisDraftBuilder.Build(input);
        var seed = draft.Seed with { Couples = [] };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, seed, allowOpenPairs: true));
        Assert.Equal("GEN-005", ex.Code);
    }

    [Fact]
    public void Gen006_HardLimitsNotDeclared_Blocks()
    {
        var characters = GenesisTestData.Characters();
        characters["char.becky"] = characters["char.becky"] with { HardLimits = null! };

        var input = GenesisTestData.Input(characters: characters);
        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-006", ex.Code);
    }

    [Fact]
    public void Gen007_PresetRangeOutsideRegistry_Blocks()
    {
        var presets = GenesisTestData.Presets();
        var personality = presets[GenesisTestData.WifePreset];
        var ranges = new List<DimensionRange>();
        foreach (var range in personality.Ranges)
        {
            ranges.Add(string.Equals(range.Path, "disposition.warmth", StringComparison.Ordinal)
                ? new DimensionRange(range.Path, 150m, 160m)
                : range);
        }

        presets[GenesisTestData.WifePreset] = personality with { Ranges = ranges };

        var input = GenesisTestData.Input(presets: presets);
        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-007", ex.Code);
    }

    [Fact]
    public void Gen008_UnexplainedContradiction_Blocks()
    {
        var rules = GenesisTestData.SeedRules();
        rules["contradiction.test"] = new GenesisRule(
            GenesisRuleKind.Contradiction,
            null,
            null,
            "agent(cast.role('husband')).disposition.attentiveness >= 0",
            "GEN-008",
            "A caring husband needs a backstory that explains the neglect.",
            ["backstory.recent-change"]);

        var input = GenesisTestData.Input(genesisRules: rules);
        var ex = Assert.Throws<DramaConfigurationException>(() => GenesisDraftBuilder.Build(input));
        Assert.Equal("GEN-008", ex.Code);
    }

    [Fact]
    public void Gen009_ProposalOutsideAllowedSets_Blocks()
    {
        var input = GenesisTestData.Input(openPair: true);
        var context = GenesisProposalContext.Create(input);
        var proposal = new GenesisProposal(
            [new GenesisProposalOrigin(GenesisTestData.Becky, GenesisTestData.Dean, "origin.not-in-catalog", "because")],
            [],
            [],
            null,
            "A quiet evening.");

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisProposalValidator.EnsureValid(context, proposal));
        Assert.Equal("GEN-009", ex.Code);
        Assert.Contains("origin.not-in-catalog", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Gen010_TamperedHardLimits_Blocks()
    {
        var input = GenesisTestData.Input();
        var draft = GenesisDraftBuilder.Build(input);
        var agents = draft.Seed.Agents.ToList();
        for (var i = 0; i < agents.Count; i++)
        {
            if (!string.Equals(agents[i].AgentId, GenesisTestData.Becky, StringComparison.Ordinal))
            {
                continue;
            }

            var softOnly = agents[i].Limits.Where(l => !l.Hard).ToList();
            agents[i] = agents[i] with { Limits = softOnly };
        }

        var seed = draft.Seed with { Agents = agents };
        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, seed, allowOpenPairs: true));
        Assert.Equal("GEN-010", ex.Code);
    }

    [Fact]
    public void Gen011_InventedAgent_Blocks()
    {
        var input = GenesisTestData.Input();
        var draft = GenesisDraftBuilder.Build(input);
        var agents = draft.Seed.Agents.ToList();
        agents.Add(agents[0] with { AgentId = "intruder", DisplayName = "intruder" });
        var seed = draft.Seed with { Agents = agents };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, seed, allowOpenPairs: true));
        Assert.Equal("GEN-011", ex.Code);
    }

    [Fact]
    public void GenW01_NoActiveReason_IsAWarningThatDoesNotBlock()
    {
        var input = GenesisTestData.Input(includeReasons: false);
        var draft = GenesisDraftBuilder.Build(input);

        Assert.Contains(draft.Seed.Diagnostics, d => d.Code == "GEN-W01" && !d.BlocksStart);
        Assert.DoesNotContain(draft.Seed.Diagnostics, d => d.BlocksStart);
    }

    [Fact]
    public void GenW02_NoAttractionAtAll_IsAWarningThatDoesNotBlock()
    {
        // GEN-W02 now means "nobody present is attractive to anyone" (ARCHITECTURE-V2 10.1): the only way to reach it
        // on this fixture is zero appeal and zero spread, not simply a zero independent click roll.
        var presets = GenesisTestData.Presets();
        foreach (var id in presets.Keys.ToList())
        {
            var preset = presets[id];
            if (preset.Layer != PresetLayer.Personality)
            {
                continue;
            }

            presets[id] = preset with
            {
                Ranges = preset.Ranges
                    .Select(range => string.Equals(range.Path, "appeal", StringComparison.Ordinal)
                        ? new DimensionRange(range.Path, 0m, 0m)
                        : range)
                    .ToList(),
            };
        }

        var input = GenesisTestData.Input(clickSpread: 0m, clickAmount: 0m, presets: presets);
        var draft = GenesisDraftBuilder.Build(input);

        Assert.Contains(draft.Seed.Diagnostics, d => d.Code == "GEN-W02" && !d.BlocksStart);
        Assert.DoesNotContain(draft.Seed.Diagnostics, d => d.BlocksStart);
    }

    [Fact]
    public void ValidDraft_HasNoBlockingDiagnosticsAndCopiesTheCast()
    {
        var input = GenesisTestData.Input();
        var draft = GenesisDraftBuilder.Build(input);

        Assert.Empty(draft.Gaps);
        Assert.DoesNotContain(draft.Seed.Diagnostics, d => d.BlocksStart);
        Assert.Equal(4, draft.Seed.Agents.Count);
        Assert.All(draft.Seed.Agents, agent => Assert.Contains(input.Setup.Cast, m => m.AgentId == agent.AgentId));
        Assert.Single(draft.Seed.Couples);
        Assert.Equal(5, draft.Seed.Dyads.Count);
    }
}
