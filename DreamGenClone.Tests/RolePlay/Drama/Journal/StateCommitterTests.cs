using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

public sealed class StateCommitterTests
{
    private const string StepPattern = "exists(fact('intimacy-step', {a: wife, b: other, code: '2b'}))";

    [Fact]
    public void Commit_AppliesTheStoryletAndOutcomeEffects()
    {
        var result = Commit();

        var attention = result.DimensionUpdates.Single(update => update.Path == "agent.becky.need.attention");
        Assert.Equal(50m, attention.Before);
        Assert.Equal(55m, attention.After);

        var arousal = result.DimensionUpdates.Single(update => update.Path == "agent.becky.affect.arousal");
        Assert.Equal(30m, arousal.After);

        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    [Fact]
    public void Commit_RunsTheStagesInTheFixedArchOrder()
    {
        var result = Commit();

        var stages = result.Steps.Select(step => step.Stage).Distinct().ToList();

        Assert.Equal(new[] { "effects", "perception", "influence", "milestone", "cooldown" }, stages);
    }

    [Fact]
    public void Commit_UpdatesPerceiverBeliefsBeforeInfluence()
    {
        var result = Commit();

        var factId = result.NewFacts[0].FactId;
        var detail = $"{factId}:becky";
        var perception = result.Steps.Select((step, index) => (step, index))
            .First(pair => pair.step.Stage == "perception" && pair.step.Detail == detail).index;
        var influence = result.Steps.Select((step, index) => (step, index))
            .First(pair => pair.step.Stage == "influence" && pair.step.Detail == detail).index;

        Assert.True(perception < influence, "the belief update must be applied before the influence effects");

        var belief = result.BeliefUpdates.Single(update => update.HolderId == "becky");
        Assert.Equal("intimacy-step(a=becky,b=dean,code=2b)", belief.PropositionKey);
        Assert.True(belief.BelievedValue);
        Assert.Equal(1m, belief.Confidence);
        Assert.Equal(2, belief.Level);

        var guilt = result.DimensionUpdates.Single(update => update.Path == "agent.becky.affect.guilt");
        Assert.Equal(4m, guilt.After);
        Assert.Equal(4m, result.State.Agents["becky"].Dims["affect.guilt"]);
    }

    [Fact]
    public void Commit_RecordsTheDeclaredMilestoneFact()
    {
        var result = Commit();

        var milestone = result.Milestones.Single(update => update.MilestoneId == "crossing");
        Assert.Equal("arc.affair", milestone.RecognizerId);

        var fact = result.NewFacts.Single(candidate => candidate.FactId == milestone.FactId);
        Assert.True(fact.IsMilestone);
        Assert.Equal(StateCommitter.MilestoneFactType, fact.FactTypeId);
    }

    [Fact]
    public void Commit_SkipsAMilestoneBoundToAnOutcomeThatWasNotTaken()
    {
        var storylet = Storylet(milestones: [new StoryletMilestone("arc.affair", "resisted", "resist")]);

        var result = Commit(storylet);

        Assert.DoesNotContain(result.Milestones, update => update.MilestoneId == "resisted");
    }

    [Fact]
    public void Commit_RecognizesTheBasinAndSchedulesTheClosing()
    {
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.affair",
            milestones: [new Milestone("crossing", "crossing", false, StepPattern)],
            basins: [new Basin("crossed", "crossed", "ending.crossed", StepPattern, ["closing:crossed"])]);
        var closing = DramaFixtures.Closing("closing.arc.affair.crossed", "arc.affair:crossed");

        var result = Commit(recognizers: [recognizer], storylets: [Storylet(), closing]);

        var instance = Assert.Single(result.Arcs);
        Assert.Equal("crossed", instance.Basin);
        Assert.NotNull(result.Completion);
        Assert.Equal("closing.arc.affair.crossed", result.Completion!.ClosingStoryletId);
        Assert.Contains(result.Steps, step => step.Stage == "completion");
    }

    [Fact]
    public void Commit_WritesTheDeclaredCooldownKeys()
    {
        var result = Commit();

        var cooldown = Assert.Single(result.Cooldowns);
        Assert.Equal("storylet:ladder.2b", cooldown.Key);
        Assert.Equal(360, cooldown.UntilMinute);
        Assert.Null(cooldown.UntilStep);
        Assert.Equal(360, result.State.Cooldowns["storylet:ladder.2b"].UntilMinute);
    }

    [Fact]
    public void Commit_BindingScopedCooldownUsesTheInitiator()
    {
        var storylet = Storylet(cooldown: new StoryletCooldown(null, 2, new BindingScope()));

        var result = Commit(storylet);

        var cooldown = Assert.Single(result.Cooldowns);
        Assert.Equal("binding:ladder.2b:becky", cooldown.Key);
        Assert.Equal(3, cooldown.UntilStep);
    }

    [Fact]
    public void Commit_AppliesMoveEffectsToPresence()
    {
        var storylet = Storylet(effects: ["move(other, 'garden')"]);

        var result = Commit(storylet);

        Assert.Equal(DramaFixtures.Garden, result.State.Agents["dean"].LocationId);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents["becky"].LocationId);
    }

    [Fact]
    public void Commit_LeavesTheInputStateUntouched()
    {
        var state = DramaFixtures.State();
        var factsBefore = state.Facts.Count;

        Commit(state: state);

        Assert.Equal(50m, state.Agents["becky"].Dims["need.attention"]);
        Assert.Equal(factsBefore, state.Facts.Count);
        Assert.Empty(state.Cooldowns);
    }

    [Fact]
    public void Commit_AdvancesTheRngIndexesFromThePlanDraws()
    {
        var plan = DramaFixtures.Plan("ladder.2b", draws: [new RngDraw("director.select", 4, 0.5m, "select")]);

        var result = Commit(plan: plan);

        Assert.Equal(5L, result.State.Rng["director.select"]);
    }

    [Fact]
    public void Commit_ThrowsWhenACommittedFactTypeIsNotInTheCatalog()
    {
        var storylet = Storylet(
            effects: ["fact('unknown-type', {a: wife}, channel: 'Public')"],
            checks: []);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Commit(storylet, plan: DramaFixtures.Plan("ladder.2b")));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    [Fact]
    public void Commit_ThrowsWhenAnEffectWritesLocationPrivacy()
    {
        var storylet = Storylet(effects: ["set(location(wife).privacy, 10)"], checks: []);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Commit(storylet, plan: DramaFixtures.Plan("ladder.2b")));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void Commit_ThrowsWhenTheStoryletDeclaresNoCooldownEnd()
    {
        var storylet = Storylet(cooldown: new StoryletCooldown(null, null, new StoryletScope()));

        var ex = Assert.Throws<DramaConfigurationException>(() => Commit(storylet));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    private static CommitResult Commit(
        StoryletEntry? storylet = null,
        IReadOnlyList<ArcRecognizerEntry>? recognizers = null,
        IReadOnlyList<StoryletEntry>? storylets = null,
        IReadOnlyList<FactTypeEntry>? factTypes = null,
        DramaState? state = null,
        StepPlan? plan = null)
    {
        var resolved = storylet ?? Storylet();
        var resolvedPlan = plan ?? DramaFixtures.Plan("ladder.2b", checks: [Crossed()]);

        return StateCommitter.Commit(new CommitInput(
            state ?? DramaFixtures.State(),
            resolvedPlan,
            resolved,
            factTypes ?? [FactType()],
            recognizers ?? Array.Empty<ArcRecognizerEntry>(),
            storylets ?? [resolved],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 30m,
                [DramaFixtures.Garden] = 80m,
            },
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));
    }

    private static ResolvedCheck Crossed()
        => new("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(1m, 1m, 1m), 0.1m, "cross");

    private static StoryletEntry Storylet(
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<StoryletMilestone>? milestones = null,
        StoryletCooldown? cooldown = null,
        IReadOnlyList<StoryletCheck>? checks = null)
        => DramaFixtures.MakeStorylet(
            "ladder.2b",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: effects ?? ["add(agent(wife).need.attention, 5)"],
            checks: checks ?? [CrossingCheck()],
            milestones: milestones ?? [new StoryletMilestone("arc.affair", "crossing", "cross")],
            cooldown: cooldown ?? new StoryletCooldown(60, null, new StoryletScope()));

    private static StoryletCheck CrossingCheck()
        => DramaFixtures.Check(
            "crossing",
            outcomes:
            [
                DramaFixtures.Outcome(
                    "cross",
                    effects:
                    [
                        "add(agent(wife).affect.arousal, 10)",
                        "fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')",
                    ]),
                DramaFixtures.Outcome("resist"),
            ]);

    private static FactTypeEntry FactType()
        => DramaFixtures.MakeFactType(
            "intimacy-step",
            influence:
            [
                new FactInfluence(
                    "AnyPerceiver",
                    [
                        "believe(perceiver, fact('intimacy-step', {a: a, b: b, code: code}), value: true, confidence: 1, level: 2, pretence: 'None')",
                        "add(agent(perceiver).affect.guilt, 4)",
                    ]),
            ]);
}
