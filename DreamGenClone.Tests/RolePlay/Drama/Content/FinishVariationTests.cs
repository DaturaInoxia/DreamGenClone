using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The finish-variation rule (2026-11-21 night): the same finish variant may not repeat within a scene while another
/// admitted variant is available, and a repeat that is the ONLY admitted variant rotates its landing place. The measured
/// night chose <c>finish.grinding / On Thighs / Standing</c> at beats 18, 21 and 23; these tests pin both halves of the
/// rule against the real generated pack and against the selector's own draw.
/// </summary>
public sealed class FinishVariationTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void TheGeneratedPlaceRotatesAcrossTheScenesFinishes()
    {
        var storylet = Load("finish.grinding");
        var state = new FakeCelState { StepIndex = 40 };
        state.AddFactAtStep(
            "scene-open",
            Args(("a", Wife), ("b", Other), ("scene", 1m)),
            clockMinute: 200,
            stepIndex: 20);

        // No finish yet in scene 1: the primary landing.
        Assert.Equal("On Thighs", FinishVariation.PlannedPlace(storylet, state, Bindings()));

        // One finish in scene 1: the first admitted alternative.
        state.AddFactAtStep(
            "finish",
            Args(("a", Other), ("b", Wife), ("place", "On Thighs"), ("act", "grinding"), ("willingness", "will"), ("scene", 1m)),
            clockMinute: 300,
            stepIndex: 38);
        Assert.Equal("On Stomach", FinishVariation.PlannedPlace(storylet, state, Bindings()));

        // Two finishes: the second alternative. The same variant may repeat, but never at the same place twice running.
        state.AddFactAtStep(
            "finish",
            Args(("a", Other), ("b", Wife), ("place", "On Stomach"), ("act", "grinding"), ("willingness", "will"), ("scene", 1m)),
            clockMinute: 310,
            stepIndex: 39);
        Assert.Equal("On Pussy", FinishVariation.PlannedPlace(storylet, state, Bindings()));
    }

    [Fact]
    public void ASceneFinish_ExcludesTheSameVariant_WhenAnotherAdmittedVariantRemains()
    {
        var manual = Finish("finish.manual.him", "manual");
        var grinding = Finish("finish.grinding", "grinding");

        // The first draw is unconstrained; whichever variant it picks is then recorded as this scene's finish.
        var first = Select([manual, grinding], finishes: []);
        var firstIsManual = string.Equals(first.Storylet.Id, "finish.manual.him", StringComparison.Ordinal);
        Assert.True(firstIsManual || string.Equals(first.Storylet.Id, "finish.grinding", StringComparison.Ordinal));

        var repeated = firstIsManual ? "manual" : "grinding";
        var other = firstIsManual ? "grinding" : "manual";
        var second = Select(
            [manual, grinding],
            finishes: [new SceneFinish(repeated, "will", "On Thighs")]);

        // The repeat variant is not admitted; the other one is drawn.
        Assert.Equal(firstIsManual ? "finish.grinding" : "finish.manual.him", second.Storylet.Id);
        var repeatRow = second.Report.Candidates.Single(row => row.StoryletId == (firstIsManual ? "finish.manual.him" : "finish.grinding"));
        Assert.False(repeatRow.Eligible);
        Assert.Contains(FinishVariation.VariantRepeatFailure, repeatRow.Failed);
    }

    [Fact]
    public void ASceneFinish_AllowsTheRepeat_WhenItIsTheOnlyAdmittedVariant()
    {
        var grinding = Finish("finish.grinding", "grinding");

        var result = Select([grinding], finishes: [new SceneFinish("grinding", "will", "On Thighs")]);

        Assert.Equal("finish.grinding", result.Storylet.Id);
        var row = Assert.Single(result.Report.Candidates);
        Assert.True(row.Eligible);
    }

    private static StoryletEntry Finish(string id, string act)
        => DramaFixtures.MakeStorylet(
            id,
            tags: ["finish", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
            interest: "10",
            // The generated effect is reused verbatim so the variant key and the rotating place are the pack's own (the
            // test measures the rule, not a hand-written copy of the effect).
            effects: Load(id).Payload.Effects);

    private static SelectionResult Select(IReadOnlyList<StoryletEntry> storylets, IReadOnlyList<SceneFinish> finishes)
    {
        var cast = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: cast, clockMinute: 300, stepIndex: 40);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(cast, storylets, view);
        var request = new SelectionRequest(
            storylets,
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
            null,
            40,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(true, true, false) { Finishes = finishes });
        return StoryletSelector.Select(request);
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            args[pair.Key] = pair.Value;
        }

        return args;
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
