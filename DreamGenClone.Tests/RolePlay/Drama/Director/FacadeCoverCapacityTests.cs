using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-242 (2026-12-08, operator's facade brainstorm): the cover is the capacity, not a wall. A facade contact act is
/// drawable only when the room's authored cover hides its family from the husband's vantage; when no cover fits, the act
/// carries `facade:no-cover` and the pair's route is the cover/slip. The check is the selection's half of the same room
/// reading the brief prints and the verifier's `facadeInPlainSight` enforces.
/// </summary>
public sealed class FacadeCoverCapacityTests
{
    [Fact]
    public void AFacadeContactAct_IsNotDrawable_WhenTheRoomHasNoCoverThatFits()
    {
        var outcome = Select([Act()], [Room(withCover: false)], facade: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.False(row.Eligible, string.Join(",", row.Failed));
        Assert.Contains("facade:no-cover", row.Failed);
    }

    [Fact]
    public void AFacadeContactAct_IsDrawable_WhenTheCoverHidesItFromTheHusbandsVantage()
    {
        var outcome = Select([Act()], [Room(withCover: true)], facade: true);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
        Assert.True(row.Salience > 0m);
    }

    [Fact]
    public void TheSameAct_OutsideAFacadeScene_IsNotAskedForACover()
    {
        var outcome = Select([Act()], [Room(withCover: false)], facade: false);

        var row = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.touch.clothed");
        Assert.True(row.Eligible, string.Join(",", row.Failed));
        Assert.DoesNotContain("facade:no-cover", row.Failed);
    }

    private static StoryletEntry Act()
        => DramaFixtures.MakeStorylet(
            "act.touch.clothed",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other) and together(wife, other)",
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1f'}, channel: 'Private')"],
            location: "living-room");

    private static LocationDefinition Room(bool withCover)
    {
        var zone = new CoverZone(
            "bar",
            "The bar",
            "bar",
            "waist",
            "opaque",
            "fixed",
            ["standing-grope", "lap", "lower-body"],
            "behind the bar");
        var vantage = new Vantage("husband-chair", "The chair", "chair", "seated", ["husband"], "the bar", "by the fire");
        var sightline = new Sightline("chair-bar", "husband-chair", "bar", [], "partial", "the bar hides her hands");
        return new LocationDefinition(
            "living-room",
            "Living room",
            null,
            20m,
            [],
            "A long low room.",
            Surfaces: ["floor", "seat"],
            UndressLimit: "partial",
            Facilities: [],
            Sound: "muffled",
            WalkIn: true,
            Opportunity: "some",
            OwnerRole: "shared",
            CoverZones: withCover ? [zone] : [],
            Vantages: withCover ? [vantage] : [],
            Sightlines: withCover ? [sightline] : []);
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> candidates,
        IReadOnlyList<LocationDefinition> locations,
        bool facade)
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent("becky", "wife"),
            DramaFixtures.Agent("dean", "other"),
            DramaFixtures.Agent("ken", "husband"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, candidates, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            candidates,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            2,
            42UL,
            0,
            0,
            locations,
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                ActKind = facade ? "facade" : "private",
                BeatsInScene = 2,
            }));
    }
}
