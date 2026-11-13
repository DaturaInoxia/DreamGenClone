using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;
using SelectionRequest = DreamGenClone.Domain.RolePlay.Drama.Director.SelectionRequest;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// Cooldowns are a half-open window: the committed <c>UntilStep</c> is the first step at which the storylet is ALLOWED
/// again, so a <c>steps: N</c> cooldown blocks S+1..S+N after a commit at step S. This class proves the two sides agree
/// end-to-end (commit writes the window, selection reads it) and pins the live regression where <c>husband.watchful</c>
/// fired on three consecutive beats because a 1-step cooldown blocked nothing.
/// </summary>
public sealed class CooldownWindowTests
{
    [Fact]
    public void StepsOne_BlocksTheImmediatelyFollowingStepAndNotTheOneAfter()
    {
        var storylet = Synthetic("cooldown.step-one", steps: 1);

        var committed = Commit(storylet, stepIndex: 5);

        // UntilStep is the first allowed step: commit at 5 with steps: 1 blocks only step 6.
        Assert.Equal(7, committed.State.Cooldowns["storylet:cooldown.step-one"].UntilStep);
        AssertBlocked(Select([storylet], committed.State, stepIndex: 6), storylet.Id);
        AssertAllowed(Select([storylet], committed.State, stepIndex: 7), storylet.Id);
    }

    [Fact]
    public void StepsTwo_BlocksTwoFollowingSteps()
    {
        var storylet = Synthetic("cooldown.step-two", steps: 2);

        var committed = Commit(storylet, stepIndex: 5);

        Assert.Equal(8, committed.State.Cooldowns["storylet:cooldown.step-two"].UntilStep);
        AssertBlocked(Select([storylet], committed.State, stepIndex: 6), storylet.Id);
        AssertBlocked(Select([storylet], committed.State, stepIndex: 7), storylet.Id);
        AssertAllowed(Select([storylet], committed.State, stepIndex: 8), storylet.Id);
    }

    [Fact]
    public void HusbandWatchful_CannotFireOnTheVeryNextBeat()
    {
        // The live regression: seed 15 played husband.watchful three consecutive beats. Its payload declares
        // cooldown: { steps: 1 }. Commit it once, then ask the real selector at the next two steps.
        var storylet = RealStorylet("husband.watchful");
        Assert.Equal(1, storylet.Payload.Cooldown.Steps);

        var committed = Commit(
            storylet,
            stepIndex: 1,
            checks:
            [
                new ResolvedCheck(
                    "beat",
                    OutcomeClass.Perception,
                    "ken",
                    new PropensityTerms(1m, 1m, 1m),
                    0.1m,
                    "falls-flat"),
            ]);

        Assert.Equal(3, committed.State.Cooldowns["storylet:husband.watchful"].UntilStep);
        AssertBlocked(Select([storylet], committed.State, stepIndex: 2), "husband.watchful");
        AssertAllowed(Select([storylet], committed.State, stepIndex: 3), "husband.watchful");
    }

    /// <summary>The cast the real husband.watchful payload needs: its flat branch writes tension and confidence.</summary>
    private static IReadOnlyList<AgentRuntime> Agents()
        =>
        [
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            WithDims(DramaFixtures.Agent("ken", "husband"), ("affect.tension", 0m), ("affect.confidence", 50m)),
        ];

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var values = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            values[path] = value;
        }

        return agent with { Dims = values };
    }

    private static StoryletEntry Synthetic(string id, int steps)
        => DramaFixtures.MakeStorylet(
            id,
            roles: [DramaFixtures.Role("wife")],
            cooldown: new StoryletCooldown(null, steps, new StoryletScope()));

    /// <summary>The real pack's W3 fact type, read from content/drama exactly as the seeder would.</summary>
    private static FactTypeEntry AdvanceRefusedFactType()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", "advance-refused.md")));
        var payload = (FactType)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry("advance-refused", payload);
    }

    private static void AssertBlocked(SelectionOutcome outcome, string storyletId)
    {
        Assert.Null(outcome.Result);
        var row = Assert.Single(outcome.Report.Candidates);
        Assert.False(row.Eligible);
        Assert.Contains($"cooldown:storylet:{storyletId}", row.Failed);
    }

    private static void AssertAllowed(SelectionOutcome outcome, string storyletId)
        => Assert.Equal(storyletId, Assert.IsType<SelectionResult>(outcome.Result).Storylet.Id);

    private static CommitResult Commit(
        StoryletEntry storylet,
        int stepIndex,
        IReadOnlyList<ResolvedCheck>? checks = null)
        => StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(agents: Agents()),
            DramaFixtures.Plan(storylet.Id, checks: checks, stepIndex: stepIndex),
            storylet,
            // W3: husband.watchful's falls-flat branch now commits an advance-refused fact, so the pinned catalog must
            // carry the type the live pack carries.
            [AdvanceRefusedFactType()],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 30m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

    private static SelectionOutcome Select(IReadOnlyList<StoryletEntry> storylets, DramaState state, int stepIndex)
    {
        var agents = state.Agents.Values.ToList();
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            state.Cooldowns,
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            stepIndex,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));
    }

    private static StoryletEntry RealStorylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
