using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 option A (operator ruling 2026-12-11): the catch-up beat a slip-first night needs. Session `9ca16636` slipped
/// away at step 6 (`slipped-away`, unnoticed), he heard them at step 8 (`overheard "her laugh, and then a man answering
/// it"`), and the designed order Ã¢â‚¬â€ take while together, then follow when they leave Ã¢â‚¬â€ could never start: the take
/// requires `together(husband, wife)` and the follow requires `concealed(husband)`, and nothing ever makes him hidden.
/// <see cref="Trail"/> is the pre-act sibling: he crosses to where they went and hides there, so the ACT that follows is
/// one he is in the room for (and, with D-316, one the reader gets his POV of).
/// </summary>
public sealed class WatcherTrailTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Trail = "conceal.watcher.trail";

    [Fact]
    public void TheTrailStorylet_IsThePreActCatchUp()
    {
        var storylet = LoadStorylet(Trail);

        // Only the watcher renders: the pair are bound (their ids feed the effects and the CEL) but have no position, so
        // no pair-side prompt can carry his contract.
        Assert.Equal([DramaRoles.Husband], storylet.Payload.Roles.Where(role => role.Renders).Select(role => role.Name));

        // The cue: they left (a slip-away) or he heard them Ã¢â‚¬â€ and it is a PRE-ACT beat, so no intimacy-step is required.
        Assert.Contains("not together(husband, wife)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("slipped-away", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("overheard", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("intimacy-step", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('concealed'", storylet.Payload.Preconditions, StringComparison.Ordinal);

        // What it does: he hides (the fact the follow and the POV predicate both need) and moves to where they are.
        Assert.Contains(storylet.Payload.Effects, effect => effect.Contains("fact('concealed'", StringComparison.Ordinal));
        Assert.Contains(storylet.Payload.Effects, effect => effect.Contains("move_to('husband', 'wife')", StringComparison.Ordinal));

        // The contract stays place-agnostic: the pair may be in a garden, a hall or a room, and it never stages a
        // discovery (that is the decided `watch.confront` beat's business).
        Assert.DoesNotContain("room", string.Join(" ", storylet.Payload.Contract.MustInclude), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            storylet.Payload.Contract.MustInclude,
            clause => clause.Contains("first new movement is Ken's", StringComparison.Ordinal));
        Assert.Contains(storylet.Payload.Contract.MustNot, clause => clause.Contains("discovery", StringComparison.Ordinal));
    }

    [Fact]
    public void ASlippedAwayPair_LeavesTheTrailEligible_BeforeAnyAct()
    {
        var outcome = Select(trailPending: true);

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Trail);
        Assert.True(trail.Eligible, string.Join(",", trail.Failed));
        Assert.DoesNotContain(trail.Failed, failure => failure.StartsWith("thread:", StringComparison.Ordinal));

        // A+B: he is still free and the pair left last step, so the catch-up takes the beat. Without it the party/act
        // draw wins (the probe below) and he stays in the living room â€” session 9ca16636 steps 7-9.
        Assert.Equal(Trail, outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void ASlippedAwayPair_WithAnOpenAct_StillGetsTheTrail()
    {
        // D-397 (session f093d9bb steps 12-13): the pair slipped away while an act was open. The trail was eligible,
        // but D-363/D-365's open-act ownership ran before the one-shot catch-up and zeroed it; the trail did not fire
        // until after the second encounter. The specific post-slip catch-up must run before the open-act ownership.
        var outcome = Select(trailPending: true, openAct: true);

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Trail);
        Assert.True(trail.Eligible, string.Join(",", trail.Failed));
        Assert.Equal(Trail, outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void WithoutThePendingFlag_TheTrailTakesNoBeat()
    {
        // The reservation is one-shot and cue-driven: with no slip on the previous step the catch-up is an ordinary
        // candidate (eligible here, because the state still shows the slip), and nothing else is excluded by the watcher.
        var outcome = Select(trailPending: false);

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.DoesNotContain(StoryletSelector.WatcherTrailFailure, party.Failed);
        Assert.NotEqual(Trail, outcome.Result?.Storylet.Id);
    }

    private static SelectionOutcome Select(bool trailPending, bool openAct = false)
    {
        var agents = new List<AgentRuntime>
        {
            WithTension(DramaFixtures.Agent(Wife, DramaRoles.Wife, location: DramaFixtures.Garden), 20m),
            WithTension(DramaFixtures.Agent(Dean, DramaRoles.Other, location: DramaFixtures.Garden), 30m),
            // 9ca16636's husband: voyeurism 84.01, attentiveness 77.5 â€” far above the trail's 20/25.
            WithTension(
                DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.LivingRoom) with
                {
                    Dims = WithDims(
                        DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.LivingRoom).Dims,
                        ("disposition.voyeurism", 84.01m),
                        ("disposition.attentiveness", 77.5m)),
                },
                40m),
        };

        var facts = new List<Fact>
        {
            // Step 6 of 9ca16636: the pair left the party unnoticed.
            DramaFixtures.MakeFact("slip", "slipped-away", 1200, ("a", Wife), ("b", Dean), ("how", "unnoticed")),
            // Step 8: he heard them.
            DramaFixtures.MakeFact("heard", "overheard", 1200, ("a", Wife), ("by", Husband), ("what", "her laugh")),
        };

        var state = DramaFixtures.State(agents: agents, facts: facts, stepIndex: 7);
        var storylets = new List<StoryletEntry>
        {
            LoadStorylet(Trail),
            // The competition that matters: the first act is LEGAL in this state (the pair are together in the garden),
            // so the pre-scene stand-down must not silence the watcher's catch-up.
            LoadStorylet("act.gaze"),
            DramaFixtures.MakeStorylet(
                "party.smalltalk",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "50"),
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            7,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: openAct, PairTogether: openAct, GapActive: false)
            {
                Phase = EncounterPhase.None,
                OpenActCode = openAct ? "1g" : null,
            },
            WatcherTrailPending: trailPending));
    }

    /// <summary>The fixture carries no <c>affect.tension</c>; the trail's interest reads it (and the packet's tension is real).</summary>
    private static AgentRuntime WithTension(AgentRuntime agent, decimal tension)
        => agent with { Dims = WithDims(agent.Dims, ("affect.tension", tension)) };

    private static SortedDictionary<string, decimal> WithDims(
        SortedDictionary<string, decimal> dims,
        params (string Path, decimal Value)[] additions)
    {
        var copy = new SortedDictionary<string, decimal>(dims, StringComparer.Ordinal);
        foreach (var (path, value) in additions)
        {
            copy[path] = value;
        }

        return copy;
    }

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
