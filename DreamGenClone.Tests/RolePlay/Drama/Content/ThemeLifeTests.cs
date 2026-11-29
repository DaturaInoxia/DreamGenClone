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

    [Fact]
    public void TheRetiredChain_IsNotACandidate_ButTheFamilysActIs()
    {
        var outcome = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveThemeStage("ignited", ignitedStep: 1),
            sceneOpen: true,
            step: 2);

        var spark = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == ExhibitionSpark);
        var display = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == DisplayKneel);
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Ordinary);

        // Part 1: the chain entry is excluded by TAG with the named reason, whatever its stage.
        Assert.False(spark.Eligible);
        Assert.Contains(ThemeArc.ChainRetiredFailure, spark.Failed);

        // The family's act is the live theme's beat. LIVENESS (changed expectation): the reservation is armed from the
        // ignition beat, so step 2 IS a reserved act beat and the ordinary pool is excluded by the reservation
        // (`theme:reserved:exhibitionism`) instead of by the scene-continuity pass — the continuity pass never gets the
        // chance, because the theme act already owns the beat.
        Assert.True(display.Eligible, string.Join(",", display.Failed));
        Assert.False(ordinary.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("exhibitionism"), ordinary.Failed);
        Assert.Equal(DisplayKneel, outcome.Result!.Storylet.Id);
    }

    [Fact]
    public void TheWindowIsArmedFromTheIgnitionBeat_AndReArmsEveryBeatUntilTheActLands()
    {
        // LIVENESS (2026-11-22, changed expectation): the retired window opened at ignition + 3 and expired at + 5. The
        // window is now armed ON the ignition beat and re-arms every beat, so a theme that ignited at 1 can act at 2 —
        // and its act owns the beat rather than waiting three beats for the chance.
        var honouring = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveThemeStage("ignited", ignitedStep: 1),
            sceneOpen: false,
            step: 2);

        // The reservation takes the slot: the act is the beat even though the ordinary candidate is eligible too.
        Assert.Equal(DisplayKneel, honouring.Result!.Storylet.Id);
        var reservation = honouring.Result.Ignition!.Reservation!;
        Assert.Equal(ThemeReservationDecision.Honoured, reservation.Decision);
        Assert.Contains(DisplayKneel, reservation.ActIds);
        // The window is the whole dud window, not a three-beat slice: 1..1+ThemeArc.DudBeats-1.
        Assert.Equal(1, reservation.WindowOpens);
        Assert.Equal(1 + ThemeArc.DudBeats - 1, reservation.WindowEnds);
        var ordinary = honouring.Report.Candidates.Single(candidate => candidate.StoryletId == Ordinary);
        Assert.False(ordinary.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("exhibitionism"), ordinary.Failed);

        // The honoured reservation is committed as the window fact, and the act commits its family's arc milestone.
        Assert.Contains(
            honouring.Result.IgnitionEffects!,
            effect => effect.Contains("theme-window", StringComparison.Ordinal)
                && effect.Contains("reservation: 'honoured'", StringComparison.Ordinal));
        Assert.Contains(
            honouring.Result.IgnitionEffects!,
            effect => effect.Contains("milestone('arc.discovery', 'suspicion')", StringComparison.Ordinal));
    }

    [Fact]
    public void TheWindowStaysArmedPastTheRetiredExpiry_AndIsFulfilledByALandedAct()
    {
        // LIVENESS (changed expectation): a beat with no act in the pool keeps the window ARMED (decision `open`) on every
        // beat of the theme's life. The retired rule journaled `waiting` at +1 and +2 and `expired` from +3 on; there is no
        // expiry decision any more — only the dud deadline (read from the facts, see ThemeIgnitionTests) ends the theme.
        for (var step = 2; step <= 1 + ThemeArc.DudBeats - 1; step++)
        {
            var open = Select(
                [Storylet(ExhibitionSpark), Storylet(Ordinary)],
                LiveThemeStage("ignited", ignitedStep: 1),
                sceneOpen: false,
                step: step);
            Assert.Equal(ThemeReservationDecision.Open, open.Result!.Ignition!.Reservation!.Decision);
            Assert.Equal(Ordinary, open.Result.Storylet.Id);
        }

        // An act that becomes eligible on the LAST beat of the window still owns the beat: the window is armed, not spent
        // at the retired +3. This is the beat the measured nights lost.
        var late = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveThemeStage("ignited", ignitedStep: 1),
            sceneOpen: false,
            step: 1 + ThemeArc.DudBeats - 1);
        Assert.Equal(DisplayKneel, late.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, late.Result.Ignition!.Reservation!.Decision);

        // A landed act fulfils it: with a committed honoured window the reservation does not fire again.
        var fulfilled = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveThemeStage("ignited", ignitedStep: 1) with { LastActStep = new SortedDictionary<string, int>(StringComparer.Ordinal) { ["exhibitionism"] = 2 } },
            sceneOpen: false,
            step: 5);
        Assert.Equal(ThemeReservationDecision.Fulfilled, fulfilled.Result!.Ignition!.Reservation!.Decision);
        Assert.True(
            fulfilled.Report.Candidates.Single(candidate => candidate.StoryletId == Ordinary).Eligible,
            "a fulfilled reservation must not reserve the beat");
    }

    [Fact]
    public void ALandedAct_IsRecordedAsTheHonouredWindow_AndTheChainNeverIs()
    {
        var outcome = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel)],
            LiveThemeStage("ignited", ignitedStep: 1),
            sceneOpen: true,
            step: 4);

        Assert.Equal(DisplayKneel, outcome.Result!.Storylet.Id);
        var window = Assert.Single(
            outcome.Result.IgnitionEffects!.Where(effect => effect.Contains("theme-window", StringComparison.Ordinal)));
        Assert.Contains("theme: 'exhibitionism'", window, StringComparison.Ordinal);
        Assert.Contains("window: 'active'", window, StringComparison.Ordinal);
        Assert.Contains("reservation: 'honoured'", window, StringComparison.Ordinal);

        // The retired chain entry never lands, whatever the draw.
        Assert.DoesNotContain(
            Enumerable.Range(1, 6).Select(step => Select(
                [Storylet(ExhibitionSpark), Storylet(DisplayKneel)],
                LiveThemeStage("ignited", ignitedStep: 1),
                sceneOpen: true,
                step: step).Result!.Storylet.Id),
            id => id == ExhibitionSpark || id == ExhibitionPattern);
    }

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
