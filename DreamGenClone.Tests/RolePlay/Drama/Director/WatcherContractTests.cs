using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-313 (2026-12-10) and D-315 (2026-12-11): the husband's concealed-watcher family is six storylets, and every one of
/// them must name the BOUND husband on his own position. Session `6b17084d` step 11 gave the take to Marcus because the
/// contract only said "He"; the follow at step 14 repeated it.
/// </summary>
public sealed class WatcherContractTests
{
    public static TheoryData<string> WatcherStorylets => new()
    {
        "conceal.watcher.take",
        "conceal.watcher.take.reluctant",
        "conceal.watcher.take.predatory",
        "conceal.watcher.follow",
        "conceal.watcher.follow.ashamed",
        "conceal.watcher.follow.hunting",
    };

    [Theory]
    [MemberData(nameof(WatcherStorylets))]
    public void EveryWatcherStorylet_NamesTheBoundHusband_AndForbidsABackgroundSubstitute(string id)
    {
        var storylet = LoadStorylet(id);

        var positions = Build(storylet).Positions;

        var husband = positions.Single(position => position.AgentId == "ken");
        Assert.Contains(
            husband.Contract.MustInclude,
            clause => clause.Contains("Ken is the watcher", StringComparison.Ordinal));
        Assert.Contains(
            husband.Contract.MustNot,
            clause => clause.Contains("background guest", StringComparison.Ordinal));
    }

    private static ContractSet Build(StoryletEntry storylet)
        => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            DramaFixtures.Settings().AgentControl,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken",
                ["becky"] = "Becky",
                ["dean"] = "Dean",
            },
            SceneLocationLabel: "Garden"));

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
