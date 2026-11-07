using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Prompts;

/// <summary>
/// T-S2-35: the render prompt builder. The tests pin the ARCHITECTURE-V2 section 12.3 order, the section budgets
/// (<c>DRAMA-BUD-001</c>), the A-35 channel-format instruction, the deterministic contract text, and the view-scoped
/// rule (no other agent's private or unnoticed covert material reaches a prompt).
/// </summary>
public sealed class DramaPromptBuilderTests
{
    private static readonly string[] Headings =
    [
        "SYSTEM",
        "SELF",
        "LOCATION AND PRESENT AGENTS",
        "PERCEIVED HISTORY",
        "RELEVANT BELIEFS",
        "CONTRACT",
        "STYLE",
        "OUTPUT FORMAT",
    ];

    [Fact]
    public void Build_EmitsEverySectionInTheArchitectureOrder()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Equal(
            new[]
            {
                DramaPromptSection.System,
                DramaPromptSection.Self,
                DramaPromptSection.Location,
                DramaPromptSection.History,
                DramaPromptSection.Beliefs,
                DramaPromptSection.Contract,
                DramaPromptSection.Style,
                DramaPromptSection.Format,
            },
            prompt.Sections.Select(section => section.Section));

        var position = 0;
        foreach (var heading in Headings)
        {
            var index = prompt.Text.IndexOf("## " + heading, StringComparison.Ordinal);
            Assert.True(index >= position, $"section '{heading}' is out of order or missing.");
            position = index;
        }

        Assert.Equal(BigBudgets().Self, prompt.Sections[1].Budget);
    }

    [Fact]
    public void Build_ThrowsDramaBud001NamingTheSectionWhenASectionExceedsItsBudget()
    {
        var budgets = new SectionBudgets(8000, 5, 8000, 8000, 8000, 8000, 8000, 8000);
        var request = Request(View("becky"), Contract("becky"), budgets: budgets);

        var exception = Assert.Throws<DramaConfigurationException>(() => DramaPromptBuilder.Build(request));

        Assert.Equal("DRAMA-BUD-001", exception.Code);
        Assert.Contains("'self'", exception.Message);
        Assert.Contains("EngineSettings.sectionBudgets.self", exception.Message);
    }

    [Fact]
    public void Build_EmitsTheConfiguredChannelFormatInstruction()
    {
        var format = new ChannelFormat("PUB", "COV", "PRIV");
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky", ["knee"]), format: format));

        Assert.Contains("<PUB>...</PUB>", prompt.Text);
        Assert.Contains("<COV id=\"<action id>\">...</COV>", prompt.Text);
        Assert.Contains("<PRIV>...</PRIV>", prompt.Text);
        Assert.Contains("Allowed covert action ids: knee.", prompt.Text);
        Assert.Contains(DramaPromptBuilder.RendererTemplate.Split('\n')[0].Trim(), prompt.Text);
    }

    [Fact]
    public void Build_EmitsTheDeterministicContractText()
    {
        var contract = Contract("becky", ["knee"]);
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), contract));

        var expected = ContractBuilder.Render(contract).TrimEnd();
        Assert.Contains(expected, prompt.Text);
        Assert.Contains("Must include: her hand settles on his", prompt.Text);
        Assert.Contains("Heat ceiling: rung ", prompt.Text);
        Assert.Contains("Must not: explicit anatomy", prompt.Text);
        Assert.Contains("Words: 200-400", prompt.Text);
    }

    [Fact]
    public void Build_IsDeterministicForTheSameInputs()
    {
        var first = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));
        var second = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Equal(first.Text, second.Text);
    }

    [Fact]
    public void Build_ContainsOnlyTheViewsOwnStateAndHistory()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other"),
            ],
            stepIndex: 2,
            clockMinute: 300);
        var publicFact = FactAt("f-public", "greeting", "Public", 280, 2, ("a", "becky"), ("spoken", "needle"));
        var deansPrivate = FactAt("f-dean-private", "thought", "Private", 280, 2, ("owner", "dean"), ("thought", "SECRET-DEAN"));
        var deansCovert = FactAt("f-dean-covert", "touch", "Covert", 280, 2, ("a", "becky"), ("b", "dean"), ("note", "SECRET-COVERT"));

        var view = ViewBuilder.Build(new ViewRequest(
            state,
            [Position("becky"), Position("dean")],
            [publicFact, deansPrivate, deansCovert],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [new CovertAction("knee", "other", "a hand on a knee", [])],
            DramaFixtures.Intentions(),
            DramaFixtures.LivingRoom,
            new HistoryWindow(12, 6), new SortedDictionary<string, string>(StringComparer.Ordinal))).Single(candidate => candidate.AgentId == "becky");
        Assert.Equal("becky", view.AgentId);
        Assert.DoesNotContain(view.PerceivedHistory, segment => segment is ViewFactSegment fact && fact.Fact.FactId == "f-dean-private");
        Assert.DoesNotContain(view.PerceivedHistory, segment => segment is ViewFactSegment fact && fact.Fact.FactId == "f-dean-covert");

        var prompt = DramaPromptBuilder.Build(Request(view, Contract("becky")));

        Assert.Contains("needle", prompt.Text);
        Assert.DoesNotContain("SECRET-DEAN", prompt.Text);
        Assert.DoesNotContain("SECRET-COVERT", prompt.Text);
        Assert.DoesNotContain("f-dean-private", prompt.Text);
        Assert.DoesNotContain("f-dean-covert", prompt.Text);
    }

    [Fact]
    public void Build_RejectsAViewWhoseAgentDoesNotMatchTheContract()
    {
        var request = Request(View("becky"), Contract("dean"));

        var exception = Assert.Throws<DramaConfigurationException>(() => DramaPromptBuilder.Build(request));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("becky", exception.Message);
        Assert.Contains("dean", exception.Message);
    }

    private static RenderPromptRequest Request(
        ActorView view,
        BeatContract contract,
        SectionBudgets? budgets = null,
        ChannelFormat? format = null,
        IntensityRung? rung = null)
        => new(
            view,
            contract,
            Engine(budgets ?? BigBudgets(), format ?? new ChannelFormat("public", "covert", "private")),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            rung ?? Rung(),
            "warm, guarded, dry");

    private static EngineSettings Engine(SectionBudgets budgets, ChannelFormat format)
        => new(
            1,
            10,
            3,
            0.5m,
            0.1m,
            2,
            budgets,
            format,
            [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
            new AutoPlay(10),
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review));

    private static SectionBudgets BigBudgets() => new(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000);

    private static IntensityRung Rung()
        => new(
            3,
            "heated",
            new IntensityDirectives(
                "the room narrows",
                "short sentences",
                "breathy",
                "urgent",
                "hands",
                "high"),
            ["stay in the moment"],
            ["melodrama"],
            "Climax");

    private static ActorView View(string agentId)
    {
        var frame = new ActorFrame(
            agentId,
            "wife",
            "Becky",
            "character.becky",
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["affect.arousal"] = 20m,
                ["need.attention"] = 50m,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["circumstance"] = "party",
            },
            ["company"],
            ["being wanted"],
            [new Limit("no violence", true)],
            ["kindness"],
            ["playful"],
            []);

        var history = new List<ViewSegment>
        {
            new ViewClockMarker(240, 1),
            new ViewFactSegment(FactAt("f1", "greeting", "Public", 240, 1, ("a", "becky"))),
        };

        return new ActorView(
            agentId,
            AgentControl.Engine,
            frame,
            DramaFixtures.LivingRoom,
            [new PresentAgent("ken", "Ken", "husband")],
            history,
            [new BeliefView("affair", true, 0.6m, 2, "dean", string.Empty, "f0")]);
    }

    private static BeatContract Contract(string agentId, IReadOnlyList<string>? covertActionIds = null)
        => new(
            agentId,
            ["her hand settles on his"],
            ["explicit anatomy"],
            "stop at the touch",
            "tempo.steady",
            3,
            new WordRange(200, 400),
            covertActionIds ?? [],
            [],
            ["boundary.no-same-sex"]);

    private static PositionPlan Position(string agentId)
        => new(
            agentId,
            AgentControl.Engine,
            Contract(agentId));

    private static Fact FactAt(
        string factId,
        string factTypeId,
        string channel,
        int clockMinute,
        int stepIndex,
        params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(factId, factTypeId, values, "Engine", channel, true, clockMinute, stepIndex, false, null, null);
    }
}
