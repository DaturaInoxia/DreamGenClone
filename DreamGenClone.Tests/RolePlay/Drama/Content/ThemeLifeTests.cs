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
/// THEME-ARC (2026-11-21): the two rules that replaced the theme machine's stage chain.
/// <list type="number">
/// <item><b>Part 1, the chain is retired.</b> The 40 <c>content:theme</c> stage entries are excluded from the draw with
/// the named <c>theme:chain-retired</c> failure; the family's own act (<c>display.kneel</c>) is the beat.</item>
/// <item><b>Part 2, the act reservation.</b> While a theme is live, one beat slot is reserved for one of its acts. LIVENESS
/// (2026-11-22): the window is armed FROM THE IGNITION BEAT and re-arms every beat until the theme acts or duds; the
/// retired rule's three-beat wait and three-beat expiry are gone. The act itself is still drawn by salience, the
/// reservation only takes the slot, and the family's arc milestone commits with the act (part 3).</item>
/// </list>
/// </summary>
public sealed class ThemeLifeTests
{
    private const string ExhibitionSpark = "theme.exhibitionism.spark";
    private const string ExhibitionPattern = "theme.exhibitionism.pattern";
    private const string DisplayKneel = "display.kneel";
    private const string Ordinary = "wife.socialize";

    private static ThemeState LiveThemeStage(string stage, int ignitedStep)
        => ThemeState.None with
        {
            Live =
            [
                new LiveTheme("exhibitionism", ThemeSlot.Dominant, "scene-transforming", ignitedStep, stage, ignitedStep),
            ],
        };

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        bool sceneOpen,
        int step,
        decimal wifeArousal = 20m)
    {
        var agents = new List<AgentRuntime>
        {
            With(DramaFixtures.Agent("becky", "wife", arousal: wifeArousal), ("affect.thrill", 30m), ("disposition.exhibitionism", 60m)),
            With(DramaFixtures.Agent("dean", "other"), ("affect.thrill", 20m), ("drive.pursuit", 60m)),
            DramaFixtures.Agent("ken", "husband"),
        };
        var dyad = new DyadRuntime(
            "becky",
            "dean",
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 30m,
                ["concealment"] = 10m,
                ["opportunity"] = 50m,
            });
        // D-115 (2026-11-28, operator ruling): a DISPLAY is legal only where the husband cannot see it - he is elsewhere, or she is
        // out of his sight. These fixtures keep all three in one room, so the wife is hidden here; without this the display acts are
        // correctly ineligible and the ordinary beat wins, which is the behaviour the assertions below were written before.
        var state = DramaFixtures.State(
            agents: agents,
            dyads: [dyad],
            facts: [DramaFixtures.MakeFact("hidden-wife", "concealed", 100, ("agent", "becky"), ("cover", "curtain"))]);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [new TendencyBundleEntry("tendency.exhibitionism", new TendencyBundle([new TagWeight("theme:exhibitionism", 0.5m)], [], null))],
            DramaFixtures.Settings(
                tendencies: [new TendencySetting("tendency.exhibitionism", 1m)],
                tendencyInfluence: 0.5m),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(sceneOpen, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes));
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
