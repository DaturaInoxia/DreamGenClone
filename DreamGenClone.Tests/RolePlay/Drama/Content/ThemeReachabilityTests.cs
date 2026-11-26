using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Every theme situation must be reachable. The test evaluates each of the forty storylet preconditions (eight families
/// x five stages, after NTR Open World was removed on 2026-11-21) against a state in which all three principals are in
/// the same place, their relevant dimensions are high, and the family's own prior fact exists. That proves the
/// preconditions are not dead code caused by a typo, a role name, or a gate that can never be true; selection salience is
/// a separate question.
/// </summary>
public sealed class ThemeReachabilityTests
{
    private static readonly string[] StageOrder = ["spark", "pattern", "risk", "peak", "after"];

    private static readonly string[] Dimensions =
    [
        "affect.arousal", "affect.thrill", "affect.jealousy", "affect.tension", "affect.confidence",
        "affect.guilt", "need.attention", "need.novelty", "need.sexual", "disposition.receptivity",
        "drive.pursuit",
    ];

    [Fact]
    public void EveryThemeSituationPreconditionIsReachable()
    {
        var storylets = LoadThemeStorylets();

        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the pack carries 29 `theme.*` situations — the FIVE
        // converted families' five chain stages (25) plus the four newer families' single sparks (`affair`, `fling`,
        // `competition`, `collection`). The three deleted families' fifteen chain entries are gone. The four single sparks'
        // preconditions are proven in `AffairFlingCompleteTests.LevelProofA`, `MultiOtherMenCompleteTests.LevelProofE`,
        // `GroupCollectionCompleteTests.LevelProofF` and `ThemeCalibrationMatrixTests`.
        Assert.Equal(29, storylets.Count);
        Assert.Equal(
            25,
            storylets.Count(entry => entry.Family is not ("affair" or "fling" or "competition" or "collection")));

        foreach (var (family, stage, payload) in storylets)
        {
            var state = BuildState(family, stage);
            if (string.Equals(family, "affair", StringComparison.Ordinal))
            {
                state.AddFact(
                    "lovers-before",
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "wife-agent",
                        ["b"] = "other-agent",
                    },
                    clockMinute: 10);
            }

            if (string.Equals(family, "collection", StringComparison.Ordinal))
            {
                // The collection spark needs ONE lover already established: she cannot juggle a collection of one.
                state.AddFact(
                    "lovers-before",
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = "wife-agent",
                        ["b"] = "other-agent",
                    },
                    clockMinute: 10);
            }

            var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["wife"] = "wife-agent",
                ["other"] = "other-agent",
                ["other2"] = "other2-agent",
                ["husband"] = "husband-agent",
            };

            var value = CelEvaluator.Evaluate(CelParser.Parse(payload.Preconditions), state, bindings);
            Assert.True(
                value is bool reachable && reachable,
                $"theme.{family}.{stage} precondition is unreachable: {payload.Preconditions} (value {value})");
        }
    }

    [Fact]
    public void EveryThemeSituationUsesTheThemeFactAndAnAgendaTag()
    {
        foreach (var (family, stage, payload) in LoadThemeStorylets())
        {
            Assert.Contains("theme:" + family, payload.Tags);
            Assert.Contains(payload.Tags, tag => tag.StartsWith("agenda:", StringComparison.Ordinal));
            if (stage != "spark")
            {
                Assert.Contains("theme-step", payload.Preconditions, StringComparison.Ordinal);
            }
        }
    }

    private static FakeCelState BuildState(string family, string stage)
    {
        var state = new FakeCelState();
        foreach (var agent in new[] { "wife-agent", "other-agent", "other2-agent", "husband-agent" })
        {
            state.SetPresence(agent, "room");
            foreach (var dimension in Dimensions)
            {
                state.SetAgentDimension(agent, dimension, 100m);
            }
        }

        var stageIndex = Array.IndexOf(StageOrder, stage);
        if (stageIndex > 0)
        {
            state.AddFact(
                "theme-step",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = "wife-agent",
                    ["b"] = "other-agent",
                    ["theme"] = family,
                    ["code"] = StageOrder[stageIndex - 1],
                },
                clockMinute: 0);
        }

        return state;
    }

    private static IReadOnlyList<(string Family, string Stage, Storylet Payload)> LoadThemeStorylets()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var result = new List<(string, string, Storylet)>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(packDir, "Storylet"), "theme.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            var parts = entry.EntryId.Split('.');
            result.Add((parts[1], parts[^1], payload));
        }

        result.Sort(static (a, b) => string.CompareOrdinal(a.Item1 + "." + a.Item2, b.Item1 + "." + b.Item2));
        return result;
    }
}
