using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// D-166 (2026-12-03): the lean's stat vocabulary meets the Drama state's dimension vocabulary in exactly one place.
/// Session <c>ada39f9f</c> proved the defect: exhibitionism 94.52 matched no rule (the rule names "Exhibitionism", the
/// state carried "disposition.exhibitionism"), so the lean was silently None and the outfit fell to link order.
/// </summary>
public sealed class WardrobeLeanStatMapTests
{
    [Fact]
    public void FromDimensions_ExposesTheCanonicalAliasAlongsideTheRawDimension()
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["disposition.exhibitionism"] = 94.52m,
            ["disposition.selfRegard"] = 29.97m,
            ["affect.arousal"] = 25m,
        };

        var stats = WardrobeLeanStatMap.FromDimensions(dims);

        Assert.Equal(95, stats["Exhibitionism"]);
        Assert.Equal(30, stats["SelfRespect"]);
        // The raw spelling still resolves, so a rule authored against the state's own name also works.
        Assert.Equal(95, stats["disposition.exhibitionism"]);
        // No invented equivalence: a dimension with no same-concept stat is not aliased to one.
        Assert.False(stats.ContainsKey("Desire"));
    }

    [Fact]
    public void TheSeededExhibitionismRule_MatchesThroughTheMap()
    {
        var rules = new[]
        {
            new WardrobeLeanRule
            {
                Id = "r1",
                TargetRole = "Wife",
                StatName = "Exhibitionism",
                Comparison = WardrobeLeanComparison.AtOrAbove,
                Threshold = 50,
                PreferHints = WardrobeGarmentHint.Revealing,
                SortOrder = 0,
                CreatedUtc = DateTime.UtcNow,
            },
        };
        var state = new WardrobeLeanCharacterState(
            "wife",
            WardrobeLeanStatMap.FromDimensions(new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["disposition.exhibitionism"] = 94.52m,
            }),
            EncounterStats: null);

        var lean = WardrobeLeanRuleEvaluator.EvaluateDetailed(rules, state);

        Assert.Equal(WardrobeGarmentHint.Revealing, lean.PreferredHints);
        var matched = Assert.Single(lean.MatchedStats);
        Assert.Equal("Exhibitionism", matched.StatName);
        Assert.Equal(95, matched.Value);
    }

    [Fact]
    public void AStatTheDramaStateDoesNotCarry_DoesNotMatch()
    {
        var rules = new[]
        {
            new WardrobeLeanRule
            {
                Id = "r2",
                TargetRole = "Wife",
                StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrAbove,
                Threshold = 50,
                PreferHints = WardrobeGarmentHint.Revealing,
                SortOrder = 0,
                CreatedUtc = DateTime.UtcNow,
            },
        };
        var state = new WardrobeLeanCharacterState(
            "wife",
            WardrobeLeanStatMap.FromDimensions(new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["affect.arousal"] = 80m,
            }),
            EncounterStats: null);

        var lean = WardrobeLeanRuleEvaluator.EvaluateDetailed(rules, state);

        Assert.Equal(WardrobeGarmentHint.None, lean.PreferredHints);
        Assert.Empty(lean.MatchedStats);
    }
}
