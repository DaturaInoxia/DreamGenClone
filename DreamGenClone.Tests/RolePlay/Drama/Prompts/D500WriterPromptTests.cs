using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// D-500 (2026-12-19) writer-prompt acceptance tests: the position prompt carries prose MEMORY and natural BELIEFS, never
/// the state tables or extraction vocabulary, while the verifier's separate structured view reference keeps the complete
/// raw facts and beliefs.
/// </summary>
public sealed class D500WriterPromptTests
{
    private const string SourceFactId = "11111111-2222-3333-4444-555555555555";
    private const string InternalFactId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

    [Fact]
    public void AWriterPromptWith400Facts_LeaksNoStateTableVocabulary()
    {
        var facts = new List<ViewSegment>();
        for (var i = 0; i < 400; i++)
        {
            facts.Add(new ViewFactSegment(new Fact(
                InternalFactId + "-" + i.ToString("D4"),
                i % 2 == 0 ? "intimacy-step" : "speech-mode",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = "becky",
                    ["b"] = "dean",
                    ["speech-mode"] = "unrestrained",
                },
                "Engine",
                i % 3 == 0 ? FactChannels.Private : FactChannels.Public,
                true,
                300,
                2,
                false,
                null,
                null)));
        }

        var view = View(
            history: facts,
            beliefs:
            [
                new BeliefView("told(a=dean,b=becky)", true, 0.7m, 2, null, string.Empty, SourceFactId),
                new BeliefView("suspected(a=becky,b=dean)", false, 0.7m, 2, "dean", "he knows and shows nothing", SourceFactId),
                new BeliefView("discovered(a=becky,b=dean)", true, 0.7m, 2, "dean", string.Empty, SourceFactId),
            ],
            hints: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["intimacy-step"] = "Extracted when a character says something explicit. Never extracted otherwise.",
                ["speech-mode"] = "Extracted when the speech mode changes.",
            });

        var memory = new ActorMemory(
            "becky",
            [
                new MemoryEntry(
                    2,
                    300,
                    "Becky sits across the table and remembers the party.",
                    null,
                    ["She brushed his wrist out of sight."],
                    "I am still here.",
                    []),
            ]);
        var prompt = DramaPromptBuilder.Build(Request(view, memory));

        Assert.Contains("## MEMORY", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("## BELIEFS", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Becky sits across the table and remembers the party.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("You believe that Dean told you the truth about what was hidden.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("learned what", prompt.Text, StringComparison.Ordinal);

        foreach (var forbidden in new[]
        {
            "Extracted when",
            "Never extracted",
            "speech-mode",
            "intimacy-step",
            "(step ",
            "[private]",
            "[covert]",
            "[backstory]",
            InternalFactId,
            SourceFactId,
            " = true",
            " = false",
            ", level ",
            "source f",
            "confidence",
            "told(",
            "suspected(",
            "## PERCEIVED HISTORY",
            "## RELEVANT BELIEFS",
        })
        {
            Assert.DoesNotContain(forbidden, prompt.Text, StringComparison.Ordinal);
        }

        // The same fixture's verifier reference still carries the complete structured permitted view: the full raw
        // perceived fact segments (the extraction-hint sentence, the carried argument, the step/channel metadata) and the
        // raw beliefs. The writer prompt gets none of that vocabulary.
        Assert.Contains("Extracted when", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains("unrestrained", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains("told(a=dean,b=becky)", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains(SourceFactId, prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains("(step 2 @ 300)", prompt.ViewReference, StringComparison.Ordinal);
    }

    [Fact]
    public void WriterMemoryIsCondensed_WhileTheVerifierStillSeesTheFullPermittedView()
    {
        var view = View(
            history:
            [
                new ViewFactSegment(Fact(
                    InternalFactId,
                    "intimacy-step",
                    FactChannels.Public,
                    200,
                    1)),
            ],
            beliefs: [new BeliefView("told(a=dean,b=becky)", true, 0.7m, 2, null, string.Empty, SourceFactId)]);
        var memory = new ActorMemory(
            "becky",
            [
                new MemoryEntry(2, 300, "The newest beat in full.", null, [], "A present thought.", []),
                new MemoryEntry(
                    1,
                    200,
                    "Older first sentence. Older second sentence. Older third sentence.",
                    null,
                    [],
                    "An old thought.",
                    []),
            ]);

        var prompt = DramaPromptBuilder.Build(Request(view, memory));

        Assert.Contains("Most recent beat (full):", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("The newest beat in full.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Earlier memory (condensed): Older first sentence. Older second sentence.\u2026", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Older third sentence.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("An old thought.", prompt.Text, StringComparison.Ordinal);
        // The verifier reference still carries the raw fact segment for step 1 (its extraction hint, its cast names and
        // its step/clock metadata); the writer prompt carries the condensed prose instead.
        Assert.Contains("intimacy-step", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains("Becky and Dean: intimacy-step", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains("(step 1 @ 200)", prompt.ViewReference, StringComparison.Ordinal);
        Assert.DoesNotContain("intimacy-step", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void PositionSelf_RendersStateInWords_AndNoRawAffectOrNeedKeys()
    {
        var prompt = DramaPromptBuilder.Build(Request(View(), ActorMemory.Empty("becky")));
        var self = prompt.Sections.Single(section => section.Section == DramaPromptSection.Self).Body;

        Assert.Contains("State in words:", self, StringComparison.Ordinal);
        Assert.Contains("Arousal - cold to it", self, StringComparison.Ordinal);
        Assert.DoesNotContain("affect.", self, StringComparison.Ordinal);
        Assert.DoesNotContain("need.", self, StringComparison.Ordinal);
        Assert.DoesNotContain("affect.arousal=", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("need.attention=", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void AWatcherPromptWithAMatchingPreviousCover_PrintsTheHandoffOnce()
    {
        var cover = "I stayed low in the dark and watched them through the gap.";
        var watcherContract = new BeatContract(
            "becky",
            [],
            [],
            "stop",
            "tempo.steady",
            3,
            new WordRange(200, 400),
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            PrivateWordTarget: ContractBuilder.WatcherPrivateWordTarget,
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());
        var memory = new ActorMemory(
            "becky",
            [new MemoryEntry(1, 300, "The pair's scene.", null, ["An older covert line."], "My private.", [])]);

        var prompt = DramaPromptBuilder.Build(Request(View(), memory) with
        {
            Contract = watcherContract,
            PreviousWatcherCover = cover,
        });

        Assert.Equal(1, prompt.Text.Split(cover, StringSplitOptions.None).Length - 1);
        Assert.Contains("An older covert line.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("My private.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(DramaPromptBuilder.PreviousWatcherCoverHeading, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveredBeliefWithConcreteEvidence_RendersInWriterBeliefsAndVerifierRawBeliefs()
    {
        var view = View(
            beliefs:
            [
                new BeliefView("discovered(a=becky,b=dean)", true, 0.9m, 2, "dean", string.Empty, SourceFactId, "his note on the nightstand"),
            ]);

        var prompt = DramaPromptBuilder.Build(Request(view, ActorMemory.Empty("becky")));

        Assert.Contains("You believe that you discovered about Dean: his note on the nightstand.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("discovered(", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(SourceFactId, prompt.Text, StringComparison.Ordinal);
        Assert.Contains("discovered(a=becky,b=dean) = true", prompt.ViewReference, StringComparison.Ordinal);
        Assert.Contains(", evidence: his note on the nightstand)", prompt.ViewReference, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingMemoryObject_FailsExplicitly_NotEmptyMemory()
    {
        var request = Request(View(), ActorMemory.Empty("becky")) with { Memory = null! };

        var error = Assert.Throws<DramaConfigurationException>(() => DramaPromptBuilder.Build(request));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("no ActorMemory", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyMemoryAtTheFirstRenderedBeat_IsValid()
    {
        var prompt = DramaPromptBuilder.Build(Request(View(), ActorMemory.Empty("becky")));

        Assert.Contains("## MEMORY", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Most recent beat (full):", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void AMemorySectionOverBudget_FailsBud001NamingTheMemorySection()
    {
        var longMemory = new ActorMemory(
            "becky",
            [new MemoryEntry(1, 240, new string('x', 800), null, [], null, [])]);
        var budgets = BigBudgets() with { History = 50 };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaPromptBuilder.Build(Request(View(), longMemory, budgets: budgets)));

        Assert.Equal("DRAMA-BUD-001", error.Code);
        Assert.Contains("'memory'", error.Message, StringComparison.Ordinal);
        Assert.Contains("sectionBudgets.history", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OlderExcerptsThatDoNotFit_AreOmittedWithAnHonestMarker()
    {
        var memory = new ActorMemory(
            "becky",
            [
                new MemoryEntry(3, 300, "The newest beat.", null, [], null, []),
                new MemoryEntry(2, 250, "Older one.", null, [], null, []),
                new MemoryEntry(1, 200, "Older two.", null, [], null, []),
            ]);
        // Full recent beat (1) is kept in full; older excerpts are trimmed when the budget cannot hold them all.
        var budgets = BigBudgets() with { History = 120 };

        var prompt = DramaPromptBuilder.Build(Request(View(), memory, budgets: budgets));

        Assert.Contains("Most recent beat (full):", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("The newest beat.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Older one.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Older two.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Earlier memories are not shown here.", prompt.Text, StringComparison.Ordinal);
    }

    private static RenderPromptRequest Request(
        ActorView view,
        ActorMemory memory,
        SectionBudgets? budgets = null)
        => new(
            view,
            Contract(view.AgentId),
            Engine(budgets ?? BigBudgets()),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            "warm, guarded, dry",
            false,
            DramaFixtures.Timeframe(),
            300,
            memory,
            DimensionBands: DramaFixtures.DimensionBands());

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

    private static BeatContract Contract(string agentId)
        => new(
            agentId,
            [],
            [],
            "stop",
            "tempo.steady",
            3,
            new WordRange(200, 400),
            [],
            [],
            [],
            PrivateWordTarget: DramaFixtures.PrivateTargetPolicy().WordRange(),
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

    private static ActorView View(
        int stepIndex = 8,
        IReadOnlyList<ViewSegment>? history = null,
        IReadOnlyList<BeliefView>? beliefs = null,
        IReadOnlyDictionary<string, string>? hints = null)
    {
        var frame = new ActorFrame(
            "becky",
            DramaRoles.Wife,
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
            history ?? [],
            beliefs ?? [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            hints ?? new SortedDictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.Setup(),
            stepIndex,
            []);
    }

    private static Fact Fact(string factId, string factTypeId, string channel, int clockMinute, int stepIndex)
        => new(
            factId,
            factTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "dean",
            },
            "Engine",
            channel,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
}
