using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>B-193 11: same seed = same draft, hard limits fixed over 50 runs, no cast invention, and the proposal fills
/// only the open origin it is allowed to fill.</summary>
public sealed class GenesisDeterminismTests
{
    [Fact]
    public void SameSeed_ReproducesTheSameDraftExactly()
    {
        var input = GenesisTestData.Input(seedValue: 1234567);
        var first = GenesisDraftBuilder.Build(input);
        var second = GenesisDraftBuilder.Build(input);

        Assert.Equal(Serialize(first.Seed), Serialize(second.Seed));
        Assert.Equal(first.Seed.Draws.Count, second.Seed.Draws.Count);
        Assert.Equal(
            string.Join('|', first.Seed.Draws.Select(d => $"{d.StreamName}:{d.Index}:{d.Value}")),
            string.Join('|', second.Seed.Draws.Select(d => $"{d.StreamName}:{d.Index}:{d.Value}")));
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentDrafts()
    {
        var first = GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 1));
        var second = GenesisDraftBuilder.Build(GenesisTestData.Input(seedValue: 2));

        Assert.NotEqual(Serialize(first.Seed), Serialize(second.Seed));
    }

    [Fact]
    public void HardLimits_AreCopiedUnchangedOver50Seeds()
    {
        var characters = GenesisTestData.Characters();

        for (long seed = 1; seed <= 50; seed++)
        {
            var input = GenesisTestData.Input(seedValue: seed);
            var draft = GenesisDraftBuilder.Build(input);

            foreach (var agent in draft.Seed.Agents)
            {
                var definition = characters[agent.CharacterDefinitionId];
                var hard = agent.Limits.Where(l => l.Hard).Select(l => l.Tag).ToList();
                Assert.Equal(definition.HardLimits, hard);
            }
        }
    }

    [Fact]
    public void Genesis_DoesNotInventAgentsOver50Seeds()
    {
        var input = GenesisTestData.Input();
        var cast = input.Setup.Cast.Select(m => m.AgentId).ToHashSet(StringComparer.Ordinal);

        for (long seed = 1; seed <= 50; seed++)
        {
            var draft = GenesisDraftBuilder.Build(input with { SeedValue = seed });
            foreach (var agent in draft.Seed.Agents)
            {
                Assert.Contains(agent.AgentId, cast);
            }
        }
    }

    [Fact]
    public void Proposal_FillsTheOpenOriginAndKeepsHardLimits()
    {
        var input = GenesisTestData.Input(openPair: true);
        var draft = GenesisDraftBuilder.Build(input);
        var context = GenesisProposalContext.Create(input);

        var proposal = new GenesisProposal(
            [new GenesisProposalOrigin(GenesisTestData.Becky, GenesisTestData.Dean, GenesisTestData.OriginPreset, "They know each other from the party.")],
            [],
            [],
            new GenesisProposalArrangement("none", "The couple arrives with no arrangement."),
            "A quiet evening at the party.");

        var assembled = GenesisSeedAssembler.Apply(input, draft, proposal, ["call-1"]);

        Assert.Equal("A quiet evening at the party.", assembled.Climate);
        Assert.DoesNotContain(assembled.Diagnostics, d => d.Code == "GEN-004");
        var forward = assembled.Dyads.Single(d => d.A == GenesisTestData.Becky && d.B == GenesisTestData.Dean);
        Assert.Equal(GenesisTestData.OriginPreset, forward.OriginTypeId);

        foreach (var agent in assembled.Agents)
        {
            var definition = input.Characters[agent.CharacterDefinitionId];
            Assert.Equal(definition.HardLimits, agent.Limits.Where(l => l.Hard).Select(l => l.Tag).ToList());
        }
    }

    private static string Serialize(GenesisSeed seed) => JsonSerializer.Serialize(seed, DramaJson.Options);
}
