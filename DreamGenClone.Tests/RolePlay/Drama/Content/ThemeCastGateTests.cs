using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-108 (2026-12-04): "the theme ignites while its cast is absent". The capability gate's <c>Expected</c> branch used to
/// treat a bound role that is not in the beat's room as TABLEAU (people move, rooms empty), so a family whose every act
/// needs a man who is in another room still counted as "expected to become playable" and took a slot it could not use.
/// The gate now holds CAST readings at their current value: an act whose only remaining failure is a
/// <c>presence:&lt;role&gt;</c> placement is not expected, it is blocked by the cast. The family is refused
/// <c>no-act-available</c> and the slot stays free.
/// <para>
/// The two controls keep the rule honest: the same facade family DOES ignite when the husband is in the room, and the
/// fling family still ignites with the husband away, because its acts bind only wife + other (THEME-MODEL §2 #4: "the
/// husband is present, absent, or indifferent — he isn't what makes it possible"). The rule is per-act, not a blanket
/// "a theme needs every role its whole family ever binds".
/// </para>
/// </summary>
public sealed class ThemeCastGateTests
{
    private const string FacadeSpark = "theme.public-facade.spark";
    private const string FacadeDisplay = "facade.facade-display";
    private const string FacadeUnderCover = "publicfacade.under-cover";
    private const string FacadeSlipAside = "publicfacade.slip-aside";
    private const string FlingSpark = "theme.fling.spark";
    private const string FlingApproach = "fling.approach";
    private const string Ordinary = "wife.socialize";

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>An ordinary beat that binds only the wife, so a test about a man in another room still has a beat to play.</summary>
    private static StoryletEntry OrdinaryBeat()
        => DramaFixtures.MakeStorylet(
            "test.ordinary",
            roles: [DramaFixtures.Role("wife")],
            preconditions: "present(wife)",
            interest: "5");

    /// <summary>
    /// The first beat in [1, 200) whose FIRST spark's roll catches, evaluated exactly as the selector would. The roll is
    /// per spark id and per beat, so the same step can then be run with a different room for the husband and answer the
    /// same question with the same draw.
    /// </summary>
    private static int FirstCatchingStep(
        IReadOnlyList<StoryletEntry> storylets,
        string husbandLocation = DramaFixtures.LivingRoom,
        decimal husbandAttentiveness = 50m)
    {
        for (var step = 1; step < 200; step++)
        {
            var outcome = Select(storylets, husbandLocation, step, husbandAttentiveness: husbandAttentiveness);
            var spark = Assert.Single(outcome.Result!.Ignition!.Sparks);
            if (spark.Roll < spark.Probability)
            {
                return step;
            }
        }

        throw new InvalidOperationException("no spark roll caught in the searched beats");
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        string husbandLocation,
        int step,
        string otherLocation = DramaFixtures.LivingRoom,
        decimal husbandAttentiveness = 50m)
    {
        var agents = new List<AgentRuntime>
        {
            With(
                DramaFixtures.Agent("becky", "wife", arousal: 40m),
                ("affect.thrill", 80m),
                ("disposition.exhibitionism", 60m),
                ("disposition.boundaryFirmness", 10m),
                ("disposition.riskTolerance", 80m),
                ("disposition.impulseControl", 20m),
                ("need.novelty", 80m),
                ("need.attention", 60m),
                // The real pack's facade/fling interests read these; a missing dimension is a CEL error, not a low score.
                ("need.validation", 60m),
                ("need.sexual", 60m)),
            With(DramaFixtures.Agent("dean", "other", location: otherLocation), ("affect.thrill", 20m), ("drive.pursuit", 60m)),
            // 50 (the default) is high enough that `publicfacade.slip-aside` (attentiveness <= 45) is refused for its
            // CAST reading, so the only remaining facade acts are the ones that need him in the room. The adjacent-mode
            // test lowers it to 30, where that act opens.
            With(
                DramaFixtures.Agent("ken", "husband", location: husbandLocation),
                ("disposition.attentiveness", husbandAttentiveness),
                ("disposition.perceptiveness", 50m),
                ("disposition.jealousy", 10m),
                ("affect.jealousy", 10m)),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: ThemeState.None));
    }

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
