using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// T-S2-56 / B-193 8.2: a section re-roll changes only its own section. The test builds two drafts from the same scenario
/// input on two seeds, re-rolls each section in turn, and asserts that every other section is byte-identical to the
/// current draft while the chosen section holds the re-drafted values. The session seed value never changes.
/// </summary>
public sealed class GenesisSectionRerollTests
{
    private static readonly GenesisReviewSection[] Sections = Enum.GetValues<GenesisReviewSection>();

    [Fact]
    public void Reroll_ChangesOnlyItsSection()
    {
        var input = GenesisTestData.Input(seedValue: 42);
        var current = GenesisDraftBuilder.Build(input).Seed;
        var redraft = GenesisDraftBuilder.Build(input with { SeedValue = 99 }).Seed;

        foreach (var section in Sections)
        {
            var merged = GenesisSectionReroll.Apply(input, current, redraft, section, GenesisSectionReroll.FirstAttempt);

            foreach (var other in Sections)
            {
                if (other == section)
                {
                    continue;
                }

                // The dyads' history links follow the backstory facts, so a backstory re-roll legitimately re-points them.
                if (section == GenesisReviewSection.Backstory && other == GenesisReviewSection.Dyads)
                {
                    Assert.Equal(DyadVectorJson(current), DyadVectorJson(merged));
                    continue;
                }

                Assert.Equal(SectionJson(current, other), SectionJson(merged, other));
            }

            if (section == GenesisReviewSection.Backstory)
            {
                Assert.Equal(SectionJson(redraft, GenesisReviewSection.Backstory), SectionJson(merged, GenesisReviewSection.Backstory));
            }
            else
            {
                Assert.Equal(SectionJson(redraft, section), SectionJson(merged, section));
            }

            Assert.Equal(current.SeedValue, merged.SeedValue);
            Assert.Equal(current.SessionId, merged.SessionId);
            Assert.Equal(current.Mode, merged.Mode);
            Assert.Equal(current.PinnedCatalog.Count, merged.PinnedCatalog.Count);
        }
    }

    [Fact]
    public void Reroll_RecordsItsAttemptOnTheSectionsOwnStream()
    {
        var input = GenesisTestData.Input(seedValue: 42);
        var current = GenesisDraftBuilder.Build(input).Seed;
        var redraft = GenesisDraftBuilder.Build(input with { SeedValue = 99 }).Seed;

        var once = GenesisSectionReroll.Apply(input, current, redraft, GenesisReviewSection.Agents, GenesisSectionReroll.FirstAttempt);
        var rerollDraws = once.Draws.Where(draw => draw.StreamName == GenesisSectionReroll.StreamName(GenesisReviewSection.Agents)).ToList();
        var draw = Assert.Single(rerollDraws);
        Assert.Equal(0L, draw.Index);
        Assert.Equal("reroll:agents", draw.Purpose);

        // The next attempt for the same section advances; another section still starts at the first attempt.
        Assert.Equal(GenesisSectionReroll.FirstAttempt + 1, GenesisSectionReroll.NextAttempt(once, GenesisReviewSection.Agents));
        Assert.Equal(GenesisSectionReroll.FirstAttempt, GenesisSectionReroll.NextAttempt(once, GenesisReviewSection.Couples));
        Assert.Equal(GenesisSectionReroll.FirstAttempt, GenesisSectionReroll.NextAttempt(current, GenesisReviewSection.Agents));
    }

    [Fact]
    public void RerollSeed_IsSectionAndAttemptSpecific_AndTheOriginalIsNotAnAttempt()
    {
        var agentsTwo = GenesisSectionReroll.RerollSeedValue(42, GenesisReviewSection.Agents, 2);
        var agentsThree = GenesisSectionReroll.RerollSeedValue(42, GenesisReviewSection.Agents, 3);
        var dyadsTwo = GenesisSectionReroll.RerollSeedValue(42, GenesisReviewSection.Dyads, 2);

        Assert.NotEqual(agentsTwo, agentsThree);
        Assert.NotEqual(agentsTwo, dyadsTwo);
        Assert.NotEqual(42L, agentsTwo);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisSectionReroll.RerollSeedValue(42, GenesisReviewSection.Agents, 1));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public void Reroll_IsDeterministicForTheSameDraftAndAttempt()
    {
        var input = GenesisTestData.Input(seedValue: 42);
        var current = GenesisDraftBuilder.Build(input).Seed;
        var redraft = GenesisDraftBuilder.Build(input with { SeedValue = 99 }).Seed;

        var first = GenesisSectionReroll.Apply(input, current, redraft, GenesisReviewSection.Dyads, 2);
        var second = GenesisSectionReroll.Apply(input, current, redraft, GenesisReviewSection.Dyads, 2);

        Assert.Equal(
            JsonSerializer.Serialize(first, DramaJson.Options),
            JsonSerializer.Serialize(second, DramaJson.Options));
    }

    [Fact]
    public void EverySectionHasADisplayTitleAndAStream()
    {
        foreach (var section in Sections)
        {
            Assert.False(string.IsNullOrWhiteSpace(GenesisReviewSectionInfo.Title(section)));
            Assert.StartsWith(GenesisSectionReroll.StreamPrefix, GenesisSectionReroll.StreamName(section), StringComparison.Ordinal);
        }

        Assert.Equal(
            Sections.Length,
            Sections.Select(GenesisSectionReroll.StreamName).Distinct(StringComparer.Ordinal).Count());
    }

    private static string SectionJson(GenesisSeed seed, GenesisReviewSection section) => section switch
    {
        GenesisReviewSection.Agents => JsonSerializer.Serialize(seed.Agents, DramaJson.Options),
        GenesisReviewSection.Dyads => JsonSerializer.Serialize(seed.Dyads, DramaJson.Options),
        GenesisReviewSection.Couples => JsonSerializer.Serialize(seed.Couples, DramaJson.Options),
        GenesisReviewSection.Backstory => JsonSerializer.Serialize(seed.Backstory, DramaJson.Options),
        GenesisReviewSection.Arrangement => JsonSerializer.Serialize(seed.Arrangement, DramaJson.Options),
        GenesisReviewSection.Reasons => JsonSerializer.Serialize(seed.Reasons, DramaJson.Options),
        _ => throw new InvalidOperationException($"Unknown section '{section}'."),
    };

    /// <summary>The dyads without their history links (the links belong to the backstory section).</summary>
    private static string DyadVectorJson(GenesisSeed seed)
        => JsonSerializer.Serialize(
            seed.Dyads.Select(dyad => new { dyad.A, dyad.B, dyad.OriginTypeId, dyad.Vector }).ToList(),
            DramaJson.Options);
}
