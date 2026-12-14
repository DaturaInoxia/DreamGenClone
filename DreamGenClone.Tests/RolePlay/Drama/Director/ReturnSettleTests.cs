using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-289 (2026-12-09, session `a3290526` steps 13-14): the finish-return beat brought her back beside Ken at step 13,
/// and the next beat was `om.follow-her` - the pair left before she had composed and the husband's read never had a
/// beat. The engine must let the return SETTLE: while her composure (or, with an attentive husband, his read) is
/// eligible, that beat owns the beat before any pursuit. The tag is <c>content:return-settle</c>; the entries' own gates
/// bound the window.
/// </summary>
public sealed class ReturnSettleTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheReturnSettle_ReservesTheBeat_AndExcludesThePursuit()
    {
        var settle = DramaFixtures.MakeStorylet(
            "wife.composes",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).need.attention > 0",
            intentionStrength: "agent(wife).need.attention",
            tags: ["content:return-settle", "agenda:aftermath", "agenda:conceal"],
            preconditions: "true",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)]);
        var pursuit = DramaFixtures.MakeStorylet(
            "om.follow-her",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            tags: ["agenda:pursue"],
            preconditions: "true",
            roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)]);

        var facts = new[]
        {
            DramaFixtures.MakeFact("x-1", "crossed", 1200, ("a", Wife), ("b", Other)),
            DramaFixtures.MakeFact("x-2", "aftermath", 1200, ("a", Wife), ("kind", "return")),
        };

        var outcome = Select([settle, pursuit], facts);

        Assert.NotNull(outcome.Result);
        Assert.Equal("wife.composes", outcome.Result!.Storylet.Id);
        Assert.Contains(
            StoryletSelector.ReturnSettleFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "om.follow-her").Failed);
    }

    [Fact]
    public void WithNoSettleObligation_NothingIsReserved()
    {
        var pursuit = DramaFixtures.MakeStorylet(
            "om.follow-her",
            initiatorRole: "other",
            intentionPredicate: "agent(other).need.attention > 0",
            intentionStrength: "agent(other).need.attention",
            tags: ["agenda:pursue"],
            preconditions: "true",
            roles: [DramaFixtures.Role("other"), DramaFixtures.Role("wife", order: 1)]);

        var outcome = Select([pursuit], []);

        Assert.NotNull(outcome.Result);
        Assert.Equal("om.follow-her", outcome.Result!.Storylet.Id);
    }

    [Fact]
    public void TheSettleEntries_CarryTheTag()
    {
        foreach (var id in new[] { "wife.composes", "husband.reads" })
        {
            var payload = Load(id);
            Assert.Contains(StoryletSelector.ReturnSettleTag, payload.Payload.Tags, StringComparer.Ordinal);
        }
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }

    private static SelectionOutcome Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<Fact> facts)
    {
        var agents = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }
}
