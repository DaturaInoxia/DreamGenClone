using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-569 (session <c>14f907b0</c>): the camera view was ungated by a prior generic evidence-found and still required the
/// wife/other to be present. The engine now uses the camera's own viewed marker and treats the pair as reference roles.
/// These tests select the real pack storylet against the exact eligibility shape that blocked the night.
/// </summary>
public sealed class CameraViewSelectionTests
{
    [Fact]
    public void ACameraView_IsEligible_AfterAnUnrelatedEvidenceFound_WhenThePairAreElsewhere()
    {
        var view = LoadStorylet("frame.camera.found");
        var cast = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
            Husband(),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact("camera-1", "camera-planted", 1200, ("holder", "ken"), ("loc", DramaFixtures.LivingRoom)),
            DramaFixtures.MakeFact(
                "footage-1",
                "recorded",
                1200,
                ("a", "becky"),
                ("b", "dean"),
                ("how", "camera"),
                ("holder", "ken"),
                ("loc", DramaFixtures.LivingRoom),
                ("source", "camera-1")),
            // The night's step-5 note: a prior evidence-found exists, so the old generic gate would refuse the view.
            DramaFixtures.MakeFact("evidence-1", "evidence-found", 1200, ("a", "ken"), ("b", "becky")),
        };

        var outcome = Select(view, cast, facts);

        var candidate = outcome.Report.Candidates.Single(row => row.StoryletId == "frame.camera.found");
        Assert.True(candidate.Eligible, string.Join(",", candidate.FailedClauses));
        Assert.DoesNotContain("presence:wife", candidate.FailedClauses);
        Assert.DoesNotContain("presence:other", candidate.FailedClauses);
        Assert.DoesNotContain("fact:evidence-found", candidate.FailedClauses);
        Assert.DoesNotContain("fact:camera-viewed", candidate.FailedClauses);
    }

    [Fact]
    public void ACameraPlant_TargetsTheKnownPublicMeeting_AndMovesTheHusbandThere()
    {
        var plant = LoadStorylet("frame.camera.plant");
        var cast = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
            Husband(),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact(
                "meeting-1",
                "secret-meeting",
                1200,
                ("a", "dean"),
                ("b", "becky"),
                ("place", "garden"),
                ("atMinute", 400m)),
            DramaFixtures.MakeFact("seen-1", "seen", 1200, ("observer", "ken"), ("target", "becky")),
        };

        var outcome = Select(plant, cast, facts, picked: "frame.camera.plant");

        Assert.NotNull(outcome.Result);
        Assert.Equal(DramaFixtures.Garden, outcome.Result!.SceneLocationId);
        Assert.Contains("ken", outcome.Result.ArrivedAgentIds);
    }

    [Fact]
    public void ACameraView_IsNotEligibleTwice_AfterItsOwnViewedMarker()
    {
        var view = LoadStorylet("frame.camera.found");
        var cast = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
            Husband(),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact("camera-1", "camera-planted", 1200, ("holder", "ken"), ("loc", DramaFixtures.LivingRoom)),
            DramaFixtures.MakeFact(
                "footage-1",
                "recorded",
                1200,
                ("a", "becky"),
                ("b", "dean"),
                ("how", "camera"),
                ("holder", "ken"),
                ("loc", DramaFixtures.LivingRoom),
                ("source", "camera-1")),
            DramaFixtures.MakeFact("viewed-1", "camera-viewed", 1200, ("holder", "ken")),
        };

        var outcome = Select(view, cast, facts);

        var candidate = outcome.Report.Candidates.Single(row => row.StoryletId == "frame.camera.found");
        Assert.False(candidate.Eligible);
        Assert.Contains("fact:camera-viewed", candidate.FailedClauses);
    }

    private static AgentRuntime Husband()
    {
        var husband = DramaFixtures.Agent("ken", "husband");
        var dims = new SortedDictionary<string, decimal>(husband.Dims, StringComparer.Ordinal)
        {
            ["affect.jealousy"] = 30m,
            ["affect.tension"] = 20m,
        };
        return husband with { Dims = dims };
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        var storylet = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return new StoryletEntry(entry.EntryId, 1, storylet);
    }

    private static SelectionOutcome Select(
        StoryletEntry storylet,
        IReadOnlyList<AgentRuntime> cast,
        IReadOnlyList<Fact> facts,
        string? picked = null)
    {
        var state = DramaFixtures.State(agents: cast, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, [storylet], view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            cast,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            picked,
            2,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            SceneSelectionContext.None,
            null,
            null,
            null,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }
}
