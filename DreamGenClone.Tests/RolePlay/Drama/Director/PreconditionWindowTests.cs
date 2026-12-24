using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// 2026-12-02 (the b27823f8 read): a private act is judged where it takes the pair, not where they stand. The window arm
/// asks for the privacy the act's own relocation creates; judged against the origin room it refused the act in exactly
/// the state the move exists for. These proofs pin the arm's shape and the strip that lets the destination satisfy it;
/// the selector-level behaviour is the step path's, and the acceptance is a night.
/// </summary>
public sealed class PreconditionWindowTests
{
    [Fact]
    public void TheBareGrind_CarriesTheArm_AndLosesItForADestinationEvaluation()
    {
        var payload = Load("act.grind.bare");

        Assert.True(PreconditionWindow.HasArm(payload.Preconditions));
        var stripped = PreconditionWindow.WithoutArm(payload.Preconditions);

        Assert.DoesNotContain("slipped-away", stripped, StringComparison.Ordinal);
        Assert.DoesNotContain("'cover'", stripped, StringComparison.Ordinal);
        // The rest of the gate survives the strip and is still a readable expression.
        Assert.NotNull(CelParser.Parse(stripped));
        Assert.Contains("boundary-asserted", stripped, StringComparison.Ordinal);
    }

    [Fact]
    public void AnActWithoutTheArm_IsUnchanged()
    {
        var payload = Load("act.grind.through-cloth");

        Assert.False(PreconditionWindow.HasArm(payload.Preconditions));
        Assert.Equal(payload.Preconditions, PreconditionWindow.WithoutArm(payload.Preconditions));
    }

    [Fact]
    public void EveryPrivateAct_CarriesTheArmItsRelocationNeeds()
    {
        // The invariant the strip relies on: a private-relocating act has the arm, and the strip removes exactly it.
        foreach (var id in new[] { "act.grind.bare", "act.grind.her", "act.manual.her", "act.oral.her" })
        {
            var payload = Load(id);
            Assert.True(PreconditionWindow.HasArm(payload.Preconditions), $"{id} should carry the window arm");
            Assert.DoesNotContain(
                "privacy >= 50",
                PreconditionWindow.WithoutArm(payload.Preconditions),
                StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(StoryletRelocations.PrivateIfNeeded)]
    [InlineData(StoryletRelocations.PrivateRoom)]
    public void SatisfiedByRelocation_SucceedsWithPlacementSettings_AndFailsFastWithout(string relocation)
    {
        var storylet = Load("act.grind.bare") with { Relocation = relocation };
        var wife = DramaFixtures.Agent("becky", "wife", arousal: 75m, location: DramaFixtures.LivingRoom);
        var other = DramaFixtures.Agent("dean", "other", arousal: 60m, location: DramaFixtures.LivingRoom);
        var husband = DramaFixtures.Agent("ken", "husband", arousal: 10m, location: DramaFixtures.Kitchen);
        var agents = new[] { wife, other, husband };
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = wife.AgentId,
            ["other"] = other.AgentId,
        };
        var places = LocationMap.From(RelocationLocations());
        var ambient = AffairPlacement.Ambient(agents, window: null, traffic: null, placement: DramaFixtures.PlacementPolicy());
        var affair = AffairPlacement.ForBeat(ambient, bindings);

        Assert.True(PreconditionWindow.SatisfiedByRelocation(storylet, bindings, agents, places, "act.grind.bare", affair));

        var missingAffair = Assert.Throws<DramaConfigurationException>(
            () => PreconditionWindow.SatisfiedByRelocation(storylet, bindings, agents, places, "act.grind.bare"));
        Assert.Equal("DRAMA-CFG-002", missingAffair.Code);
    }

    [Theory]
    [InlineData(StoryletRelocations.PrivateIfNeeded)]
    [InlineData(StoryletRelocations.PrivateRoom)]
    public void Selector_ThreadsAffairContextIntoPreconditionWindow_ForPrivateRelocation(string relocation)
    {
        var storylet = Load("act.grind.bare") with { Relocation = relocation };
        var entry = new StoryletEntry("act.grind.bare", 1, storylet);
        var wifeBase = DramaFixtures.Agent("becky", "wife", arousal: 85m, location: DramaFixtures.LivingRoom);
        var wife = wifeBase with
        {
            Dims = new SortedDictionary<string, decimal>(wifeBase.Dims, StringComparer.Ordinal)
            {
                ["disposition.exhibitionism"] = 80m,
                ["affect.thrill"] = 70m,
            },
        };
        var other = DramaFixtures.Agent("dean", "other", arousal: 60m, location: DramaFixtures.LivingRoom);
        var husband = DramaFixtures.Agent("ken", "husband", arousal: 10m, location: DramaFixtures.Kitchen);
        var agents = new[] { wife, other, husband };
        var locations = RelocationLocations();
        var privacy = locations.ToDictionary(location => location.Id, location => location.Privacy, StringComparer.Ordinal);
        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad("becky", "dean", trust: 50m, attraction: 60m)],
            clockMinute: 120);
        var settings = DramaFixtures.Settings();
        var view = new StateCelView(state, settings, privacy, new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));
        var intentions = IntentionCalculator.Compute(agents, [entry], view);
        var ambient = AffairPlacement.Ambient(agents, window: null, traffic: null, placement: DramaFixtures.PlacementPolicy());

        var setup = DramaFixtures.ExposureSetup() with { Locations = locations };
        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [entry],
            agents,
            intentions,
            view,
            state.Cooldowns,
            [],
            [],
            settings,
            0.5m,
            new IntensityWindow(1, 5),
            "scenario.test",
            null,
            1,
            42UL,
            0L,
            0L,
            locations,
            Affair: ambient,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            Setup: setup,
            ExposureRisk: DramaFixtures.ExposureRisk()));

        var candidate = Assert.Single(outcome.Report.Candidates);
        Assert.True(outcome.Result is not null, string.Join(", ", candidate.Failed));
        Assert.Equal("act.grind.bare", outcome.Result!.Storylet.Id);
        Assert.Equal("den", outcome.Result.SceneLocationId);
    }

    private static IReadOnlyList<LocationDefinition> RelocationLocations() =>
    [
        new(
            DramaFixtures.LivingRoom,
            "Living room",
            null,
            30m,
            [DramaFixtures.Kitchen, "den"],
            "Public sitting room.",
            Surfaces: ["floor", "seat"],
            UndressLimit: "partial",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            EncounterRisk: 45m),
        new(
            DramaFixtures.Kitchen,
            "Kitchen",
            null,
            15m,
            [DramaFixtures.LivingRoom],
            "Tiled kitchen.",
            Surfaces: ["counter", "floor"],
            UndressLimit: "none",
            Facilities: ["water"],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            EncounterRisk: 60m),
        new(
            "den",
            "Den",
            null,
            80m,
            [DramaFixtures.LivingRoom],
            "His quiet room off the hall.",
            Surfaces: ["bed", "floor"],
            UndressLimit: "full",
            Facilities: ["lock"],
            Sound: "muffled",
            WalkIn: false,
            Opportunity: "long",
            OwnerRole: "other",
            EncounterRisk: 15m),
    ];

    private static Storylet Load(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
