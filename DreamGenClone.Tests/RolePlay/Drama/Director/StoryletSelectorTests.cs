using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class StoryletSelectorTests
{
    [Fact]
    public void Select_ReportsEveryCandidate_WithThePredicatesItFailed()
    {
        var eligible = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var blocked = DramaFixtures.MakeStorylet("wife.blocked", preconditions: "false", roles: [DramaFixtures.Role("wife")]);

        var result = Select([eligible, blocked]);

        Assert.Equal("wife.socialize", result.Storylet.Id);
        Assert.Equal(2, result.Report.Candidates.Count);
        Assert.Equal("wife.socialize", result.Report.Drawn);

        var blockedRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.blocked");
        Assert.False(blockedRow.Eligible);
        Assert.Contains("preconditions", blockedRow.Failed);

        var eligibleRow = result.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.True(eligibleRow.Eligible);
        Assert.Empty(eligibleRow.Failed);
    }

    [Fact]
    public void Select_SalienceIsTheProductOfItsTerms()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            intentionStrength: "agent(wife).need.attention",
            interest: "10",
            band: new IntensityBand(1, 2),
            roles: [DramaFixtures.Role("wife")]);

        var row = Assert.Single(Select([storylet]).Report.Candidates);

        Assert.Equal(50m, row.IntentionStrength);
        Assert.Equal(10m, row.Interest);
        Assert.Equal(1m, row.EnvelopeFit);
        Assert.Equal(1m, row.TendencyBias);
        Assert.Equal(500m, row.Salience);
    }

    [Theory]
    [InlineData("false", "intention")]
    [InlineData("agent(wife).need.attention > 0 and false", "intention")]
    public void Select_AnIntentionThatDoesNotHoldMakesTheStoryletIneligible(string predicate, string failed)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            intentionPredicate: predicate,
            roles: [DramaFixtures.Role("wife")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains(failed, ex.Message);
        Assert.Contains("wife.socialize", ex.Message);
    }

    [Fact]
    public void Select_PreconditionsThatDoNotHoldMakeTheStoryletIneligible()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", preconditions: "false", roles: [DramaFixtures.Role("wife")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("preconditions", ex.Message);
    }

    [Fact]
    public void Select_HardBoundaryRulesFilterTheCandidate()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.explicit",
            tags: ["agenda:socialize", "content:explicit"],
            roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary("boundary.no-explicit", BoundaryKind.Tag, tags: ["content:explicit"]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-explicit", ex.Message);
    }

    [Fact]
    public void Select_PredicateBoundaryRulesFilterTheCandidate()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary(
            "boundary.no-attention",
            BoundaryKind.Predicate,
            predicate: "agent(wife).need.attention > 10");

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-attention", ex.Message);
    }

    [Fact]
    public void Select_LexiconBoundaryRulesFilterAStoryletWhoseContractUsesTheTerm()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            roles: [DramaFixtures.Role("wife")],
            contract: new StoryletContract(["a kiss"], [], "stop", []));
        var boundary = DramaFixtures.Boundary("boundary.no-kiss", BoundaryKind.Lexicon, lexicon: ["kiss"]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], boundaries: [boundary]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("boundary:boundary.no-kiss", ex.Message);
    }

    [Fact]
    public void Select_AnAppliedBoundaryThatDoesNotBlockIsReportedOnTheSelection()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var boundary = DramaFixtures.Boundary("boundary.no-explicit", BoundaryKind.Tag, tags: ["content:explicit"]);

        var result = Select([storylet], boundaries: [boundary]);

        Assert.Equal(new[] { "boundary.no-explicit" }, result.BoundaryRuleIds);
    }

    [Fact]
    public void Select_AgentHardLimitsFilterByTag()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.blood",
            tags: ["agenda:socialize", "blood"],
            roles: [DramaFixtures.Role("wife")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", limits: [new Limit("blood", true)]),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], agents: agents));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("hard-limit:blood", ex.Message);
    }

    [Fact]
    public void Select_AnActiveCooldownSuppressesTheStorylet()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
        {
            ["storylet:wife.socialize"] = new Cooldown(400, null),
        };

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], cooldowns: cooldowns));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
        Assert.Contains("cooldown:storylet:wife.socialize", ex.Message);
    }

    [Fact]
    public void Select_AnExpiredCooldownDoesNotSuppress()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
        {
            ["storylet:wife.socialize"] = new Cooldown(200, null),
        };

        var result = Select([storylet], cooldowns: cooldowns);

        Assert.Equal("wife.socialize", result.Storylet.Id);
    }

    [Fact]
    public void Select_BindingHonoursRoleEligibility()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            roles: [DramaFixtures.Role("wife", eligibility: "agent(wife).need.attention > 40")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", attention: 50m),
            DramaFixtures.Agent("lisa", "wife", attention: 10m),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var result = Select([storylet], agents: agents);

        Assert.Equal("becky", result.Bindings["wife"]);
        Assert.DoesNotContain(result.Draws, draw => draw.StreamName == StoryletSelector.TiebreakStream);
    }

    [Fact]
    public void Select_BindingTiesAreBrokenOnTheTiebreakStream()
    {
        var storylet = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", attention: 50m),
            DramaFixtures.Agent("lisa", "wife", attention: 40m),
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };

        var result = Select([storylet], agents: agents);

        Assert.Contains(result.Draws, draw => draw.StreamName == StoryletSelector.TiebreakStream);
    }

    [Fact]
    public void Select_WeightedDrawFavoursTheHigherSalience()
    {
        var low = DramaFixtures.MakeStorylet("wife.low", interest: "10", roles: [DramaFixtures.Role("wife")]);
        var high = DramaFixtures.MakeStorylet("wife.high", interest: "20", roles: [DramaFixtures.Role("wife")]);

        var lowCount = 0;
        var highCount = 0;
        for (ulong seed = 0; seed < 100; seed++)
        {
            var result = Select([low, high], seed: seed);
            if (result.Storylet.Id == "wife.low")
            {
                lowCount++;
            }
            else
            {
                highCount++;
            }
        }

        Assert.True(highCount > lowCount, $"the higher-salience storylet must be drawn more often ({highCount} vs {lowCount})");
    }

    [Fact]
    public void Select_UsesTheDirectorSelectStream()
    {
        var result = Select([DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")])]);

        var draw = Assert.Single(result.Draws);
        Assert.Equal(StoryletSelector.SelectStream, draw.StreamName);
        Assert.Equal(0L, draw.Index);
        Assert.InRange(draw.Value, 0m, 0.9999999999999999999999999999m);
    }

    [Fact]
    public void Select_TendencyBiasIsCappedByTheSessionInfluence()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 2)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 0.5m);

        var row = Assert.Single(Select([storylet], tendencies: [tendency], settings: settings).Report.Candidates);

        Assert.Equal(1.5m, row.TendencyBias);
        Assert.Equal(750m, row.Salience);
    }

    [Fact]
    public void Select_TendencyInfluenceCapBoundsTheSessionSetting()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 2)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 0.9m);

        var row = Assert.Single(Select([storylet], tendencies: [tendency], settings: settings, tendencyInfluenceCap: 0.3m).Report.Candidates);

        Assert.Equal(1.3m, row.TendencyBias);
    }

    [Fact]
    public void Select_TendencyNeverMakesAnIneligibleStoryletEligible()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "wife.blocked",
            preconditions: "false",
            tags: ["agenda:socialize"],
            roles: [DramaFixtures.Role("wife")]);
        var tendency = new TendencyBundleEntry(
            "tendency.brief-disappearance",
            new TendencyBundle([new TagWeight("agenda:socialize", 5)], [], null));
        var settings = DramaFixtures.Settings(
            tendencies: [new TendencySetting("tendency.brief-disappearance", 1m)],
            tendencyInfluence: 1m);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Select([storylet], tendencies: [tendency], settings: settings));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void Select_ABandOutsideThePermittedWindowGetsZeroSalience()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "ladder.8b",
            band: new IntensityBand(5, 5),
            roles: [DramaFixtures.Role("wife")]);
        var window = new IntensityWindow(1, 2);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([storylet], window: window));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void Select_APickedStoryletIsChosenWithoutADraw()
    {
        var picked = DramaFixtures.MakeStorylet("wife.socialize", roles: [DramaFixtures.Role("wife")]);
        var other = DramaFixtures.MakeStorylet("wife.other", interest: "99", roles: [DramaFixtures.Role("wife")]);

        var result = Select([picked, other], picked: "wife.socialize");

        Assert.Equal("wife.socialize", result.Storylet.Id);
        Assert.Empty(result.Draws);
    }

    [Fact]
    public void Select_APickedIneligibleStoryletFailsWithTheReport()
    {
        var picked = DramaFixtures.MakeStorylet("wife.blocked", preconditions: "false", roles: [DramaFixtures.Role("wife")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Select([picked], picked: "wife.blocked"));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void Select_NoCandidatesFailsWithSEL001()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Select([]));

        Assert.Equal("DRAMA-SEL-001", ex.Code);
    }

    [Fact]
    public void Select_IsDeterministicForTheSameSeed()
    {
        var storylets = new[]
        {
            DramaFixtures.MakeStorylet("wife.a", interest: "10", roles: [DramaFixtures.Role("wife")]),
            DramaFixtures.MakeStorylet("wife.b", interest: "20", roles: [DramaFixtures.Role("wife")]),
            DramaFixtures.MakeStorylet("wife.c", interest: "30", roles: [DramaFixtures.Role("wife")]),
        };

        var first = Select(storylets, seed: 7);
        var second = Select(storylets, seed: 7);

        Assert.Equal(first.Storylet.Id, second.Storylet.Id);
        Assert.Equal(first.Draws, second.Draws);
        Assert.Equal(first.Report.Candidates.Select(row => row.Salience), second.Report.Candidates.Select(row => row.Salience));
    }

    private static SelectionResult Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<AgentRuntime>? agents = null,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null,
        IReadOnlyList<TendencyBundleEntry>? tendencies = null,
        SessionSettings? settings = null,
        IntensityWindow? window = null,
        string? picked = null,
        IReadOnlyDictionary<string, Cooldown>? cooldowns = null,
        decimal tendencyInfluenceCap = 1m,
        ulong seed = 42UL,
        int clockMinute = 300,
        int stepIndex = 1)
    {
        var cast = agents is null ? DramaFixtures.DefaultAgents() : agents;
        var state = DramaFixtures.State(
            agents: cast,
            cooldowns: cooldowns,
            clockMinute: clockMinute,
            stepIndex: stepIndex);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);
        var cooldownMap = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal);
        if (cooldowns is not null)
        {
            foreach (var pair in cooldowns)
            {
                cooldownMap[pair.Key] = pair.Value;
            }
        }

        return StoryletSelector.Select(new SelectionRequest(
            storylets,
            cast,
            intentions,
            view,
            cooldownMap,
            boundaries is null ? Array.Empty<BoundaryRuleEntry>() : boundaries,
            tendencies is null ? Array.Empty<TendencyBundleEntry>() : tendencies,
            settings is null ? DramaFixtures.Settings() : settings,
            tendencyInfluenceCap,
            window is null ? new IntensityWindow(1, 5) : window,
            DramaFixtures.ScenarioId,
            picked,
            stepIndex,
            seed,
            0,
            0));
    }
}
