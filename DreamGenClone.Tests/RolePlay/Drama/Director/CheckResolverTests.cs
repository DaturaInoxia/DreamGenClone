using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class CheckResolverTests
{
    private const ulong Seed = 0xA11CEUL;

    private static readonly SortedDictionary<string, string> Bindings = new(StringComparer.Ordinal)
    {
        ["wife"] = "becky",
        ["other"] = "dean",
        ["husband"] = "ken",
    };

    [Fact]
    public void Resolve_TakesTheFirstOutcomeWhenTheDrawIsBelowThePropensity()
    {
        var result = Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "1")));

        var check = Assert.Single(result.Checks);
        Assert.Equal("cross", check.OutcomeId);
        Assert.Equal("becky", check.SubjectAgentId);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        var draw = Assert.Single(result.Draws);
        Assert.Equal(CheckResolver.ChecksStream, draw.StreamName);
        Assert.True(draw.Value < check.Propensity.Effective);
    }

    [Fact]
    public void Resolve_TakesTheSecondOutcomeWhenTheDrawIsNotBelowThePropensity()
    {
        var result = Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "0")));

        var check = Assert.Single(result.Checks);
        Assert.Equal("resist", check.OutcomeId);
        Assert.Equal(0m, check.Propensity.Effective);
    }

    [Fact]
    public void Resolve_ScalesCrossingPropensitiesByTheSessionControl()
    {
        var result = Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "1")), crossingScale: 0.5m);

        var check = Assert.Single(result.Checks);
        Assert.Equal(1m, check.Propensity.Raw);
        Assert.Equal(0.5m, check.Propensity.Scale);
        Assert.Equal(0.5m, check.Propensity.Effective);
    }

    [Fact]
    public void Resolve_DoesNotScaleNonCrossingPropensities()
    {
        var result = Resolve(Storylet(DramaFixtures.Check("disclosure", outcomeClass: OutcomeClass.Disclosure, propensity: "0.5")), crossingScale: 0.5m);

        var check = Assert.Single(result.Checks);
        Assert.Equal(0.5m, check.Propensity.Raw);
        Assert.Equal(1m, check.Propensity.Scale);
        Assert.Equal(0.5m, check.Propensity.Effective);
    }

    [Fact]
    public void Resolve_IsDeterministicForTheSameSeedAndIndex()
    {
        var first = Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "0.5")));
        var second = Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "0.5")));

        Assert.Equal(first.Checks, second.Checks);
        Assert.Equal(first.Draws, second.Draws);
    }

    [Fact]
    public void Resolve_PropensityOutsideZeroToOneIsARuntimeError()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => Resolve(Storylet(DramaFixtures.Check("crossing", propensity: "1.5"))));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void Resolve_RequiresExactlyTwoOutcomes()
    {
        var check = DramaFixtures.Check(
            "crossing",
            outcomes: [DramaFixtures.Outcome("cross"), DramaFixtures.Outcome("resist"), DramaFixtures.Outcome("interrupted")]);

        var ex = Assert.Throws<DramaConfigurationException>(() => Resolve(Storylet(check)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("outcomes", ex.Message);
    }

    [Fact]
    public void Resolve_RequiresTheSubjectRoleToBeBound()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => CheckResolver.Resolve(new CheckRequest(
                Storylet(DramaFixtures.Check("crossing", subjectRole: "other")),
                new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" },
                DramaFixtures.View(DramaFixtures.State()),
                1m,
                Seed,
                0,
                0)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("other", ex.Message);
    }

    [Fact]
    public void Resolve_DrawsNoticingOnItsOwnStream()
    {
        var contract = new StoryletContract([], [], "stop", [DramaFixtures.Covert("knee", "other", noticing: [new Noticing("husband", "1")])]);
        var result = Resolve(Storylet(check: null, contract: contract));

        Assert.Empty(result.Checks);
        var noticing = Assert.Single(result.Noticing);
        Assert.Equal("knee", noticing.ActionId);
        Assert.Equal("ken", noticing.ObserverAgentId);
        Assert.True(noticing.Noticed);
        var draw = Assert.Single(result.Draws);
        Assert.Equal(CheckResolver.NoticingStream, draw.StreamName);
        Assert.Equal("noticing:knee:ken", draw.Purpose);
    }

    [Fact]
    public void Resolve_ExpandsAnyPresentToEveryoneAtTheSceneExceptTheActor()
    {
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Kitchen),
        };
        var contract = new StoryletContract([], [], "stop", [DramaFixtures.Covert("knee", "other", noticing: [new Noticing("AnyPresent", "1")])]);

        var result = CheckResolver.Resolve(new CheckRequest(
            Storylet(check: null, contract: contract),
            Bindings,
            DramaFixtures.View(DramaFixtures.State(agents: agents)),
            1m,
            Seed,
            0,
            0));

        var noticing = Assert.Single(result.Noticing);
        Assert.Equal("becky", noticing.ObserverAgentId);
    }

    private static StoryletEntry Storylet(
        StoryletCheck? check,
        StoryletContract? contract = null)
        => DramaFixtures.MakeStorylet(
            "ladder.1c",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            checks: check is null ? [] : [check],
            contract: contract);

    private static CheckResolution Resolve(
        StoryletEntry storylet,
        decimal crossingScale = 1m)
        => CheckResolver.Resolve(new CheckRequest(
            storylet,
            Bindings,
            DramaFixtures.View(DramaFixtures.State()),
            crossingScale,
            Seed,
            0,
            0));
}
