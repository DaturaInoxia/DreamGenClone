using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// A5-01 / A5-02 / A5-08: every scene and position render prompt carries the scenario's standing setting anchor and the
/// current story time, derived from the state clock and the timeframe � never guessed. The prologue is step 1 of the same
/// night, so it carries the clock too. The style may not tell the writer to advance time: the clock is the engine's.
/// </summary>
public sealed class SettingAndTimePromptTests
{
    private const string PartyAnchor = "A small party of friends and co-workers; the evening is just beginning.";

    private const string PartyTimeLine =
        "It is 19:22 \u2014 early evening; the night runs 19:00 to 10:00, 22 minutes in.";

    [Theory]
    // A5-01: the display is the state clock resolved through the timeframe, not the raw elapsed-minute offset. The four
    // values are the ones the review measured in session 4b0f8da4: 22, 33, 140, and the prologue's own start.
    [InlineData(22, "It is 19:22 \u2014 early evening; the night runs 19:00 to 10:00, 22 minutes in.")]
    [InlineData(33, "It is 19:33 \u2014 early evening; the night runs 19:00 to 10:00, 33 minutes in.")]
    [InlineData(140, "It is 21:20 \u2014 evening; the night runs 19:00 to 10:00, about two hours in.")]
    [InlineData(0, "It is 19:00 \u2014 early evening; the night runs 19:00 to 10:00, at its very start.")]
    public void TimeLine_RendersTheStateClockAtTheMeasuredSteps(int clockMinute, string expected)
    {
        Assert.Equal(expected, SettingAndTime.TimeLine(DramaFixtures.Timeframe(), clockMinute));
    }

    [Theory]
    [InlineData(1, "It is 19:01 \u2014 early evening; the night runs 19:00 to 10:00, 1 minute in.")]
    [InlineData(60, "It is 20:00 \u2014 evening; the night runs 19:00 to 10:00, about an hour in.")]
    [InlineData(480, "It is 03:00 \u2014 the small hours; the night runs 19:00 to 10:00, about eight hours in.")]
    // The number word/digit threshold, on both sides: twelve hours is spelled, thirteen is not.
    [InlineData(720, "It is 07:00 \u2014 early morning; the night runs 19:00 to 10:00, about twelve hours in.")]
    [InlineData(780, "It is 08:00 \u2014 morning; the night runs 19:00 to 10:00, about 13 hours in.")]
    [InlineData(900, "It is 10:00 \u2014 morning; the night runs 19:00 to 10:00, about 15 hours in.")]
    public void TimeLine_CoversTheWholeSpan(int clockMinute, string expected)
    {
        Assert.Equal(expected, SettingAndTime.TimeLine(DramaFixtures.Timeframe(), clockMinute));
    }

    [Fact]
    public void TimeLine_MultiDaySpan_StatesTheDayOfTheStay()
    {
        // Campground Intimacy: 09:00 start, a 14-day span.
        var timeframe = DramaFixtures.Timeframe(startMinuteOfDay: 540, spanMinutes: 20160);

        Assert.Contains("It is 09:00 on day 1 of 14", SettingAndTime.TimeLine(timeframe, 0), StringComparison.Ordinal);
        Assert.Contains(
            "the stay runs 09:00 on day 1 to 09:00 on day 14",
            SettingAndTime.TimeLine(timeframe, 0),
            StringComparison.Ordinal);
        Assert.Contains("It is 09:00 on day 2 of 14", SettingAndTime.TimeLine(timeframe, 1440), StringComparison.Ordinal);
    }

    [Fact]
    public void Body_CarriesTheAnchorAndTheClockLine()
    {
        var body = SettingAndTime.Body(DramaFixtures.Setup(), DramaFixtures.Timeframe(), 22);

        Assert.Contains("Setting: " + PartyAnchor, body, StringComparison.Ordinal);
        Assert.Contains(PartyTimeLine, body, StringComparison.Ordinal);
        // A5-08: the prompt says the clock is the engine's business, in the same section as the time.
        Assert.Contains("The clock is the engine's business", body, StringComparison.Ordinal);
        Assert.Contains("Do not advance, skip or compress time inside this moment", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Body_WithoutAnAnchor_FailsFastNamingTheField_NoDefaultAndNoFallback()
    {
        var setup = DramaFixtures.Setup() with { SettingAnchor = "   " };

        var exception = Assert.Throws<DramaConfigurationException>(
            () => SettingAndTime.Body(setup, DramaFixtures.Timeframe(), 22));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("settingAnchor", exception.Message, StringComparison.Ordinal);
        Assert.Contains("never defaulted or derived", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TimeLine_WithoutAPositiveSpan_FailsFastSayingWhatIsMissing()
    {
        var exception = Assert.Throws<DramaConfigurationException>(
            () => SettingAndTime.TimeLine(DramaFixtures.Timeframe(spanMinutes: 0), 0));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("spanMinutes", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TimeLine_WithAClockOutsideTheSpan_FailsFastInsteadOfInventingATime()
    {
        var exception = Assert.Throws<DramaConfigurationException>(
            () => SettingAndTime.TimeLine(DramaFixtures.Timeframe(), 901));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("outside the span", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionPrompt_CarriesTheSettingAndTimeSectionInItsOwnBudget()
    {
        var prompt = DramaPromptBuilder.Build(Request(isPrologue: false));

        var section = Assert.Single(prompt.Sections, candidate => candidate.Section == DramaPromptSection.Anchor);
        Assert.Equal(SettingAndTime.Heading, section.Heading);
        Assert.Equal(BigBudgets().Anchor, section.Budget);
        Assert.Contains(PartyAnchor, section.Body, StringComparison.Ordinal);
        Assert.Contains(PartyTimeLine, section.Body, StringComparison.Ordinal);
        Assert.Contains("## " + SettingAndTime.Heading, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ProloguePositionPrompt_AlsoCarriesTheClock_BecauseItIsStepOneOfTheSameNight()
    {
        var prompt = DramaPromptBuilder.Build(Request(isPrologue: true));

        Assert.Contains("This is the prologue.", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains(PartyTimeLine, prompt.Text, StringComparison.Ordinal);
        Assert.Contains(PartyAnchor, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenePrompt_CarriesTheSettingAndTimeSectionInItsOwnBudget()
    {
        var prompt = DramaScenePromptBuilder.Build(SceneRequest());

        var section = Assert.Single(prompt.Sections, candidate => candidate.Section == DramaPromptSection.Anchor);
        Assert.Equal(SettingAndTime.Heading, section.Heading);
        Assert.Equal(BigBudgets().Anchor, section.Budget);
        Assert.Contains(PartyAnchor, prompt.Text, StringComparison.Ordinal);
        Assert.Contains(PartyTimeLine, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionPrompt_AnchorSectionOverBudget_FailsFastNamingTheSection()
    {
        var budgets = BigBudgets() with { Anchor = 5 };
        var request = Request(isPrologue: false) with { Settings = Engine(budgets) };

        var exception = Assert.Throws<DramaConfigurationException>(() => DramaPromptBuilder.Build(request));

        Assert.Equal("DRAMA-BUD-001", exception.Code);
        Assert.Contains("'anchor'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("EngineSettings.sectionBudgets.anchor", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScenePrompt_AnchorSectionOverBudget_FailsFastNamingTheSection()
    {
        var budgets = BigBudgets() with { Anchor = 5 };
        var request = SceneRequest() with { Settings = Engine(budgets) };

        var exception = Assert.Throws<DramaConfigurationException>(() => DramaScenePromptBuilder.Build(request));

        Assert.Equal("DRAMA-BUD-001", exception.Code);
        Assert.Contains("'anchor'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("EngineSettings.sectionBudgets.anchor", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RealPackStyle_DoesNotTellTheWriterToAdvanceTime()
    {
        // A5-08: the legacy Sultry directive said "advance time when appropriate", directly against the same prompt's
        // contract. The Drama conversion drops the clock instruction; this asserts the committed pack the session seeds.
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "WritingStyle");
        var path = Path.Combine(directory, "style.sultry.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var style = Assert.IsType<WritingStyle>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var directives = string.Join(" | ", style.Directives);
        Assert.DoesNotContain("advance time", directives, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Escalate the dynamic", directives, StringComparison.OrdinalIgnoreCase);

        // And the same style, rendered into a real prompt, leaves the clock entirely to the engine.
        var prompt = DramaPromptBuilder.Build(Request(isPrologue: false) with { Style = style });

        Assert.DoesNotContain("advance time", prompt.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("The clock is the engine's business", prompt.Text, StringComparison.Ordinal);
    }

    private static RenderPromptRequest Request(bool isPrologue, SectionBudgets? budgets = null, WritingStyle? style = null)
        => new(
            View(),
            Contract(),
            Engine(budgets ?? BigBudgets()),
            style ?? new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            "warm, guarded, dry",
            isPrologue,
            DramaFixtures.Timeframe(),
            22,
            ActorMemory.Empty("becky"),
            DimensionBands: DramaFixtures.DimensionBands());

    private static ScenePromptRequest SceneRequest()
        => new(
            Contract(),
            DramaFixtures.Setup(),
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            Engine(BigBudgets()),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            null,
            DramaFixtures.Timeframe(),
            22);

    private static ActorView View()
    {
        var frame = new ActorFrame(
            "becky",
            "wife",
            "Becky",
            "character.becky",
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["affect.arousal"] = 20m },
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            [],
            [],
            [],
            [],
            [],
            []);

        return new ActorView(
            "becky",
            AgentControl.Engine,
            frame,
            DramaFixtures.LivingRoom,
            [new PresentAgent("ken", "Ken", "husband")],
            [],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky" },
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.Setup(),
            8,
            [new BelievedPresence("ken", "Ken", DramaFixtures.LivingRoom, 100m, PresenceSources.Sight, null, null)]);
    }

    private static EngineSettings Engine(SectionBudgets budgets)
        => new(
            1,
            10,
            3,
            0.5m,
            0.1m,
            2,
            budgets,
            new ChannelFormat("public", "covert", "private"),
            [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
            new AutoPlay(10),
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
            Commitments: CommitmentFixtures.Settings,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy());

    private static SectionBudgets BigBudgets() => new(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 2000);

    private static IntensityRung Rung()
        => new(
            3,
            "heated",
            new IntensityDirectives("the room narrows", "short sentences", "breathy", "urgent", "hands", "high"),
            ["stay in the moment"],
            ["melodrama"],
            "Climax");

    private static BeatContract Contract()
        => new(
            "becky",
            ["her hand settles on his"],
            ["explicit anatomy"],
            "stop at the touch",
            "tempo.steady",
            3,
            new WordRange(200, 400),
            [],
            [],
            [],
            PrivateWordTarget: DramaFixtures.PrivateTargetPolicy().WordRange(),
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());
}
