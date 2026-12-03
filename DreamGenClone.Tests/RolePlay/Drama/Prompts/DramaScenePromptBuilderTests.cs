using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// ARCHITECTURE-V2 12.1a: the shared scene prompt is the ONE writer of the public channel. It asks for exactly one
/// public segment, says covert and private belong to the character renders, and carries the place's own words.
/// </summary>
public sealed class DramaScenePromptBuilderTests
{
    [Fact]
    public void Build_EmitsOnlyThePublicChannelAndCarriesThePlacesOwnDescription()
    {
        var prompt = DramaScenePromptBuilder.Build(new ScenePromptRequest(
            Contract("becky"),
            DramaFixtures.Setup(),
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            Engine(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            null,
            DramaFixtures.Timeframe(),
            300));

        Assert.Contains("<public>", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Do not emit covert or private segments", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("<private>", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("<covert", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("A long low room with the good sofa at one end.", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-137 (2026-12-01): the mood section is neutral-headed and every line arrives NAMED, because the orchestrator now
    /// passes <c>AffectMood.Line</c> per bound agent (tested in <c>D137MoodVoiceTests</c>). The defect this pins: the
    /// heading said "HER STATE RIGHT NOW" above lines that described the husband and the other man in the wife's voice.
    /// </summary>
    [Fact]
    public void Build_RendersTheNamedMoodLinesUnderANeutralHeading()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            MoodNotes = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["ken"] = "Ken: He is already aroused and it is not hiding - he is hard and knows it.",
                ["becky"] = "Becky: She is warm and getting warmer; it would not take much now.",
            },
        });

        var state = Section(prompt, "STATE RIGHT NOW");
        Assert.Contains("Ken: He is already aroused", state, StringComparison.Ordinal);
        Assert.Contains("Becky: She is warm", state, StringComparison.Ordinal);
        Assert.DoesNotContain("HER STATE RIGHT NOW", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// F-003 point 1 (operator ruling 2026-11-29, ARCHITECTURE-V2 §25): the scene render — the ONE writer of Public — may
    /// know the genesis selection, but only as AUTHORED VOICE: the present agent's personality description, never the
    /// preset id and never a number.
    /// </summary>
    [Fact]
    public void Build_NamesEachPresentAgentsGenesisPersonality_AsAuthoredVoice()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            PresetNotes = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["becky"] =
                [
                    "Personality (wife.curious): Curious wife: wants to know what the evening could be.",
                    "Sexual self (sexself.balanced): Balanced.",
                ],
            },
        });

        var present = Section(prompt, "PRESENT");
        Assert.Contains("Becky: Curious wife: wants to know what the evening could be.", present, StringComparison.Ordinal);
        Assert.DoesNotContain("wife.curious", present, StringComparison.Ordinal);
        Assert.DoesNotContain("Sexual self", present, StringComparison.Ordinal);
    }

    /// <summary>An agent with no genesis selection gets no line — the block is silent, never invented.</summary>
    [Fact]
    public void Build_WithNoPresetNotes_AddsNoGenesisLine()
    {
        var present = Section(DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup())), "PRESENT");

        Assert.DoesNotContain("Personality (", present, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-124 / D-090 (C3, 2026-12-01): the scene prompt states the husband's current stance, named, in the PRESENT block —
    /// "the page follows the man, not the acts". The composer decides whether he is in the scene; the builder renders the
    /// line verbatim.
    /// </summary>
    [Fact]
    public void Build_RendersTheHusbandStanceLine_WhenSupplied()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            StanceNote = "Ken's stance right now: unaware.",
        });

        Assert.Contains("Ken's stance right now: unaware.", Section(prompt, "PRESENT"), StringComparison.Ordinal);
    }

    /// <summary>No stance line for a caller that supplies none (no husband in the scene, a fixture, a preview).</summary>
    [Fact]
    public void Build_WithNoStanceNote_AddsNoStanceLine()
    {
        var present = Section(DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup())), "PRESENT");

        Assert.DoesNotContain("stance right now", present, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_SaysTheSceneIsAnInteraction_NotANarratedTableau()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        Assert.Contains("This is an exchange, not a narrated tableau", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// PART 2 acceptance (operator measurements on session a227cf3b): a reader could not tell who was in the scene or who
    /// was speaking. The SCENE rules must require an opening clause that establishes who is present and where, and every
    /// line of dialogue must name its speaker in the sentence itself.
    /// </summary>
    [Fact]
    public void Build_RequiresSpeakerAttributionAndAPresenceEstablishingOpeningClause()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));
        var scene = Section(prompt, "SCENE");

        Assert.Contains(
            "Every line of dialogue names its speaker in the sentence itself",
            scene,
            StringComparison.Ordinal);
        Assert.Contains("never a bare quoted line", scene, StringComparison.Ordinal);
        Assert.Contains("A reader must never have to infer who spoke", scene, StringComparison.Ordinal);
        Assert.Contains(
            "Open the scene by establishing, in one clause, who is present and where they are",
            scene,
            StringComparison.Ordinal);
        Assert.Contains("One clause, not a paragraph of setting", scene, StringComparison.Ordinal);

        // The requirement is restated in the STYLE lines where the voice and heat rules live, so the model does not have
        // to remember the system block.
        var style = Section(prompt, "STYLE");
        Assert.Contains(
            "every line of dialogue names its speaker in the sentence itself",
            style,
            StringComparison.Ordinal);
        Assert.Contains(
            "Open the scene by establishing, in one clause, who is present and where they are",
            style,
            StringComparison.Ordinal);

        // And in the contract's format lines, beside what the beat must contain.
        var contract = Section(prompt, "CONTRACT");
        Assert.Contains(
            "Format: every line of dialogue names its speaker in the sentence itself",
            contract,
            StringComparison.Ordinal);
        Assert.Contains(
            "the scene opens by establishing, in one clause, who is present and where they are",
            contract,
            StringComparison.Ordinal);
    }

    private static readonly string[] Goals =
    [
        "Make something of a night that will not come again in the same shape.",
        "Let the evening be more than a schedule.",
        "Say yes once more than usual.",
    ];

    [Fact]
    public void Build_CarriesTheScenariosGoalsAsOrientation_NotAsAContractClause()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(Setup(Goals, [])));

        var scene = Section(prompt, "SCENE");
        Assert.Contains("What this evening is reaching for", scene, StringComparison.Ordinal);
        foreach (var goal in Goals)
        {
            Assert.Contains(goal, scene, StringComparison.Ordinal);
        }

        // Orientation is disposition, never a deliverable: it must not reach the CONTRACT the verifier grades.
        var contract = Section(prompt, "CONTRACT");
        foreach (var goal in Goals)
        {
            Assert.DoesNotContain(goal, contract, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("What this evening is reaching for", contract, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WhenConflictsAreEmpty_OmitsThePressuresBlock()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(Setup(Goals, [])));

        Assert.DoesNotContain("Pressures in the situation", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WhenConflictsAreAuthored_RendersThemAsPressure()
    {
        const string conflict = "The evening is already slipping away from them.";

        var prompt = DramaScenePromptBuilder.Build(Request(Setup([], [conflict])));

        var scene = Section(prompt, "SCENE");
        Assert.Contains("Pressures in the situation", scene, StringComparison.Ordinal);
        Assert.Contains(conflict, scene, StringComparison.Ordinal);
        Assert.DoesNotContain("What this evening is reaching for", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(conflict, Section(prompt, "CONTRACT"), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithSceneMemory_CarriesThePreviousSceneAndCloseUnderTheContinuityHeading()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory("The door clicked shut and the party dropped to a hum.", "She stayed by the window."),
        });

        var memory = MemorySection(prompt);
        Assert.Contains("The door clicked shut and the party dropped to a hum.", memory.Body, StringComparison.Ordinal);
        Assert.Contains("Then it closed: She stayed by the window.", memory.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, Section(prompt, "SCENE"), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_LongSceneMemory_BuildsInItsOwnHistorySectionWithoutDramaBud001()
    {
        var scene = new string('x', 5000) + " the end of the previous scene";

        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory(scene, "She stayed by the window."),
        });

        var memory = MemorySection(prompt);
        Assert.Equal(DramaPromptSection.History, memory.Section);
        Assert.Contains("the end of the previous scene", memory.Body, StringComparison.Ordinal);
        Assert.Contains("Then it closed: She stayed by the window.", memory.Body, StringComparison.Ordinal);
        Assert.True(memory.Body.Length <= 8000, $"memory body was {memory.Body.Length} characters.");
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, Section(prompt, "SCENE"), StringComparison.Ordinal);

        // The long-memory fixture still carries the bounded SETTING AND TIME section (no DRAMA-BUD-001 in a long prompt).
        Assert.Contains("## " + SettingAndTime.Heading, prompt.Text, StringComparison.Ordinal);
        Assert.Contains("A small party of friends and co-workers; the evening is just beginning.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(SettingAndTime.TimeLine(DramaFixtures.Timeframe(), 300), prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_SceneMemoryOverItsHistoryBudget_KeepsTheTailAndMarksTruncation()
    {
        var scene = "START-OF-THE-SCENE " + new string('x', 9000) + " END-OF-THE-SCENE";

        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory(scene, null),
        });

        var body = MemorySection(prompt).Body;
        Assert.StartsWith(DramaScenePromptBuilder.SceneMemoryTruncatedMarker, body, StringComparison.Ordinal);
        Assert.Contains("END-OF-THE-SCENE", body, StringComparison.Ordinal);
        Assert.DoesNotContain("START-OF-THE-SCENE", body, StringComparison.Ordinal);
        Assert.True(body.Length <= 8000, $"memory body was {body.Length} characters.");
    }

    [Fact]
    public void Build_WithoutSceneMemory_HasNoContinuityBlock()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("WHAT HAS ALREADY HAPPENED", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(prompt.Sections, section => section.Section == DramaPromptSection.History);
    }

    [Fact]
    public void Build_WithEmptySceneMemory_EmitsNoEmptyContinuityBlock()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory(string.Empty, null),
        });

        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(prompt.Sections, section => section.Section == DramaPromptSection.History);
    }

    private static PromptSection MemorySection(ScenePrompt prompt)
        => prompt.Sections.Single(section => section.Section == DramaPromptSection.History);

    private static string Section(ScenePrompt prompt, string heading)
        => prompt.Sections.Single(section => string.Equals(section.Heading, heading, StringComparison.Ordinal)).Body;

    private static ScenePromptRequest Request(ScenarioSetup setup)
        => new(
            Contract("becky"),
            setup,
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            Engine(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            null,
            DramaFixtures.Timeframe(),
            300);

    /// <summary>The shared fixture with the authored plot orientation the scenario row now carries.</summary>
    private static ScenarioSetup Setup(IReadOnlyList<string> goals, IReadOnlyList<string> conflicts)
    {
        var setup = DramaFixtures.Setup();
        return setup with
        {
            Premise = setup.Premise! with { Goals = goals, Conflicts = conflicts },
        };
    }

    private static BeatContract Contract(string agentId)
        => new(
            agentId,
            [],
            [],
            "stop at the touch",
            "tempo.steady",
            2,
            new WordRange(200, 400),
            [],
            [],
            []);

    private static EngineSettings Engine()
        => new(
            1,
            10,
            3,
            0.5m,
            0.1m,
            2,
            new SectionBudgets(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000),
            new ChannelFormat("public", "covert", "private"),
            [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
            new AutoPlay(10),
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review));

    /// <summary>
    /// The operator's acceptance criterion: at a high rung the WRITER must be told to be explicit. The seeded
    /// <c>rung.4</c> and <c>rung.5</c> payloads are the authored source of truth for that instruction, so this test loads
    /// them from the real pack and asserts their directive text reaches the scene prompt - the label alone ("Erotic") is
    /// not an instruction. This is the prompt path the A-41 rung feeds; the rung is the only thing that decides whether
    /// the writer is asked for a suggestive scene or a hardcore one.
    /// </summary>
    [Theory]
    [InlineData("rung.4", "Deliver direct erotic content with clear descriptions of physical intimacy and sexual acts")]
    [InlineData("rung.5", "Pure explicit hardcore erotica")]
    public void Build_CarriesTheSeededRungDirectiveTextForEveryHighRung(string rungId, string distinctive)
    {
        var rung = SeededRung(rungId);
        Assert.Contains(distinctive, rung.Directives.Scene, StringComparison.Ordinal);

        var prompt = DramaScenePromptBuilder.Build(new ScenePromptRequest(
            Contract("becky"),
            DramaFixtures.Setup(),
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            Engine(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            rung,
            null,
            DramaFixtures.Timeframe(),
            600));

        // The directive text itself, not just the rung's label or number.
        Assert.Contains(distinctive, prompt.Text, StringComparison.Ordinal);
        Assert.Contains(rung.Directives.Heat, prompt.Text, StringComparison.Ordinal);
        Assert.Contains($"Rung {rung.Rung}", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>Loads one <c>IntensityRung</c> payload from the shipped content pack.</summary>
    private static IntensityRung SeededRung(string rungId)
    {
        var path = Path.Combine(
            DreamGenClone.Tests.Architecture.TestRepositoryRoot.Find(),
            "content",
            "drama",
            "IntensityRung",
            rungId + ".md");
        var entry = DreamGenClone.Infrastructure.RolePlay.Drama.Catalog.ContentPackFormat.ReadEntry(
            File.ReadAllText(path));
        return System.Text.Json.JsonSerializer.Deserialize<IntensityRung>(
            entry.PayloadJson,
            DreamGenClone.Domain.RolePlay.Drama.State.DramaJson.Options)!;
    }

    private static IntensityRung Rung()
        => new(
            3,
            "heated",
            new IntensityDirectives("the room narrows", "short sentences", "breathy", "urgent", "hands", "high"),
            ["stay in the moment"],
            ["melodrama"],
            "Climax");
}
