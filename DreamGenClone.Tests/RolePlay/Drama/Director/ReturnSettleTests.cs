using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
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

    [Fact]
    public void TheBriefReturn_NeedsALiveSlip_NotAFinishedReturn()
    {
        // D-456: session 123e86c7 step 17 ran brief.return-composed after step 15's finish-return had already closed the
        // slip (D-291: aftermath{return} closes it), because the storylet still read the session-wide slipped-away fact.
        // With a live slip only (no finish-return), the brief return remains eligible; after the return it is refused.
        var briefReturn = Load("brief.return-composed");
        var slip = DramaFixtures.MakeFact("slip-1", "slipped-away", 100, ("a", Wife));
        var finishReturn = DramaFixtures.MakeFact("return-1", "aftermath", 120, ("a", Wife), ("kind", "return"));

        var live = Select([briefReturn], [slip]);

        Assert.NotNull(live.Result);
        Assert.Equal("brief.return-composed", live.Result!.Storylet.Id);

        var afterReturn = Select([briefReturn], [slip, finishReturn]);

        Assert.Null(afterReturn.Result);
        Assert.Contains(
            "preconditions",
            afterReturn.Report.Candidates.Single(candidate => candidate.StoryletId == "brief.return-composed").Failed);
    }

    [Fact]
    public void WatcherReturnPending_ReservesTheRenderedReturn_AndHoldsTheWifeReturn()
    {
        var watcherReturn = Load("conceal.watcher.return");
        var wifeReturn = Load("finishresolve.return");
        var facts = new[]
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("a", Wife), ("b", Other), ("scene", 1m)),
            DramaFixtures.MakeFact("finish-1", "finish", 1200, ("a", Other), ("b", Wife), ("place", "Creampie"), ("act", "intercourse")),
            DramaFixtures.MakeFact("close-1", "scene-close", 1200, ("a", Wife), ("b", Other), ("scene", 1m)),
            DramaFixtures.MakeFact("resolve-1", "finish-resolved", 1210, ("a", Wife), ("b", Other), ("how", "hold")),
            DramaFixtures.MakeFact("seen-1", "seen", 1100, ("observer", Wife), ("target", Husband), ("loc", DramaFixtures.LivingRoom)),
            DramaFixtures.MakeFact("concealed-1", "concealed", 1150, ("agent", Husband), ("cover", "dark")),
        };

        var scene = SceneSelectionContext.ForLegacy(facts, DramaFixtures.DefaultAgents(), stepIndex: 3, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        Assert.True(scene!.WatcherReturnPending);
        Assert.False(scene.FinishReturnPending);

        var outcome = Select(
            [watcherReturn, wifeReturn],
            facts,
            scene,
            stepIndex: 3,
            husbandLocation: DramaFixtures.Garden);

        Assert.True(outcome.Result is not null, string.Join(" | ", outcome.Report.Candidates.Select(candidate =>
            $"{candidate.StoryletId}: eligible={candidate.Eligible} salience={candidate.Salience} failed=[{string.Join(",", candidate.Failed)}]")));
        Assert.Equal("conceal.watcher.return", outcome.Result!.Storylet.Id);
        Assert.Equal(DramaFixtures.LivingRoom, outcome.Result.SceneLocationId);
        Assert.Equal([Husband], outcome.Result.ArrivedAgentIds);
        Assert.Contains(
            StoryletSelector.WatcherReturnFailure,
            outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finishresolve.return").Failed);
    }

    [Fact]
    public void WatcherReturnedMarker_ResumesTheWifeReturn()
    {
        var watcherReturn = Load("conceal.watcher.return");
        var wifeReturn = Load("finishresolve.return");
        var facts = new[]
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("a", Wife), ("b", Other), ("scene", 1m)),
            DramaFixtures.MakeFact("finish-1", "finish", 1200, ("a", Other), ("b", Wife), ("place", "Creampie"), ("act", "intercourse"), ("scene", 1m)),
            DramaFixtures.MakeFact("close-1", "scene-close", 1200, ("a", Wife), ("b", Other), ("scene", 1m)),
            DramaFixtures.MakeFact("resolve-1", "finish-resolved", 1210, ("a", Wife), ("b", Other), ("how", "hold")),
            DramaFixtures.MakeFact("seen-1", "seen", 1100, ("observer", Wife), ("target", Husband), ("loc", DramaFixtures.LivingRoom)),
            DramaFixtures.MakeFact("concealed-1", "concealed", 1150, ("agent", Husband), ("cover", "dark")),
            DramaFixtures.MakeFact("returned-1", WatcherReturnFacts.ReturnedFactType, 1220, ("a", Husband)),
        };

        var scene = SceneSelectionContext.ForLegacy(facts, DramaFixtures.DefaultAgents(), stepIndex: 4, DramaFixtures.PostEncounterPolicy());

        Assert.NotNull(scene);
        Assert.False(scene!.WatcherReturnPending);
        Assert.True(scene.FinishReturnPending);

        var outcome = Select([watcherReturn, wifeReturn], facts, scene, stepIndex: 4);

        Assert.NotNull(outcome.Result);
        Assert.Equal("finishresolve.return", outcome.Result!.Storylet.Id);
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, payload);
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<Fact> facts,
        SceneSelectionContext? scene = null,
        int stepIndex = 1,
        string? husbandLocation = null)
    {
        var agents = new List<AgentRuntime>(DramaFixtures.DefaultAgents());
        // D-378: conceal.watcher.return's intention strength is the husband's tension; the generic fixture sets it to 0,
        // which is correct for most selector tests but would zero this beat's salience before the reservation can draw.
        foreach (var agent in agents)
        {
            agent.Dims["affect.tension"] = 50m;
            // D-456: the real brief.return-composed reads the wife's need.validation in its intention/interest.
            agent.Dims["need.validation"] = 50m;
        }
        if (husbandLocation is not null)
        {
            for (var i = 0; i < agents.Count; i++)
            {
                if (string.Equals(agents[i].Role, DramaRoles.Husband, StringComparison.Ordinal))
                {
                    agents[i] = agents[i] with { LocationId = husbandLocation };
                }
            }
        }
        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: stepIndex);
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
            stepIndex,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: scene));
    }
}
