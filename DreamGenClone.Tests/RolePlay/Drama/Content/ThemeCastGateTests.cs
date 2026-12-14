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

    [Fact]
    public void FacadeSpark_IsRefusedNoActAvailable_WhenTheHusbandIsInAnotherRoom()
    {
        var pool = new List<StoryletEntry>
        {
            Storylet(FacadeSpark),
            Storylet(FacadeDisplay),
            Storylet(FacadeUnderCover),
            Storylet(FacadeSlipAside),
            Storylet(Ordinary),
        };
        var beat = FirstCatchingStep(pool);

        // The husband is in the kitchen. `facade-display` and `under-cover` need `together(wife, husband)`, so the
        // placement gate reports `presence:husband`; the adjacent `slip-aside` is refused by its own cast reading
        // (`attentiveness <= 45`, and he is 50). No act of the family is playable, so the spark must not take the slot.
        var refused = Select(pool, DramaFixtures.Kitchen, beat);
        var spark = Assert.Single(refused.Result!.Ignition!.Sparks);
        Assert.Equal(ThemeIgnition.NoActFailure, spark.Blocked);
        Assert.Null(refused.Result.Ignition.IgnitedTheme);
        Assert.Empty(refused.Result.IgnitionEffects!);
        Assert.True(spark.Roll < spark.Probability, "the beat must be one whose roll would have ignited");

        // Control: the SAME beat, the same roll, the husband in the room. The family is playable and the spark ignites.
        var capable = Select(pool, DramaFixtures.LivingRoom, beat);
        var caught = Assert.Single(capable.Result!.Ignition!.Sparks);
        Assert.Null(caught.Blocked);
        Assert.Equal("public-facade", capable.Result.Ignition.IgnitedTheme);
        Assert.Contains(
            capable.Result.IgnitionEffects!,
            effect => effect.Contains("theme-ignited", StringComparison.Ordinal)
                && effect.Contains("public-facade", StringComparison.Ordinal));
    }

    [Fact]
    public void FlingSpark_StillIgnites_WhenTheHusbandIsAway_BecauseItsActsBindOnlyWifeAndOther()
    {
        // THEME-MODEL §2 #4: the fling's husband half is "present, absent, or indifferent". Its acts bind wife + other and
        // need `together(wife, other)`; the husband's room is not part of the family's cast. The cast gate must not turn
        // the facade rule into "no theme may ignite unless the husband is in the room".
        var pool = new List<StoryletEntry>
        {
            Storylet(FlingSpark),
            Storylet(FlingApproach),
            Storylet(Ordinary),
        };
        var beat = FirstCatchingStep(pool, DramaFixtures.Kitchen);

        var ignited = Select(pool, DramaFixtures.Kitchen, beat);
        var spark = Assert.Single(ignited.Result!.Ignition!.Sparks);
        Assert.Null(spark.Blocked);
        Assert.Equal("fling", ignited.Result.Ignition.IgnitedTheme);
        Assert.Contains(
            ignited.Result.IgnitionEffects!,
            effect => effect.Contains("theme-ignited", StringComparison.Ordinal)
                && effect.Contains("fling", StringComparison.Ordinal));
    }

    [Fact]
    public void FlingSpark_IsRefusedNoActAvailable_WhenTheOtherManIsInAnotherRoom()
    {
        // The original D-108 shape: `fling` dominant with the other man not in her scene. Every fling act needs
        // `together(wife, other)`, so the placement gate reports `presence:other`; the capability gate must answer None
        // instead of promising that he will walk in.
        var pool = new List<StoryletEntry>
        {
            Storylet(FlingSpark),
            Storylet(FlingApproach),
            OrdinaryBeat(),
        };
        var beat = FirstCatchingStep(pool);

        var refused = Select(pool, DramaFixtures.LivingRoom, beat, otherLocation: DramaFixtures.Kitchen);
        Assert.NotNull(refused.Result);
        Assert.NotNull(refused.Result!.Ignition);
        var spark = Assert.Single(refused.Result.Ignition!.Sparks);
        Assert.Equal(ThemeIgnition.NoActFailure, spark.Blocked);
        Assert.Null(refused.Result.Ignition.IgnitedTheme);
        Assert.Empty(refused.Result.IgnitionEffects!);
        Assert.True(spark.Roll < spark.Probability, "the beat must be one whose roll would have ignited");
    }

    [Fact]
    public void FacadeSpark_StillIgnitesViaTheAdjacentMode_WhenTheHusbandIsOneRoomAwayButItsActIsPlayable()
    {
        // "The family's cast" is the cast of the act that would play. `publicfacade.slip-aside` is the adjacent-space
        // mode: the husband is present in the next room, not with her, and its own gate (`attentiveness <= 45`) opens.
        // The family can act, so the spark is not refused; the rule is not the union of every role the family binds.
        var pool = new List<StoryletEntry>
        {
            Storylet(FacadeSpark),
            Storylet(FacadeDisplay),
            Storylet(FacadeUnderCover),
            Storylet(FacadeSlipAside),
            OrdinaryBeat(),
        };
        var beat = FirstCatchingStep(pool, DramaFixtures.Kitchen, husbandAttentiveness: 30m);

        var ignited = Select(pool, DramaFixtures.Kitchen, beat, husbandAttentiveness: 30m);
        var spark = Assert.Single(ignited.Result!.Ignition!.Sparks);
        Assert.Null(spark.Blocked);
        Assert.Equal("public-facade", ignited.Result.Ignition.IgnitedTheme);
    }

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
