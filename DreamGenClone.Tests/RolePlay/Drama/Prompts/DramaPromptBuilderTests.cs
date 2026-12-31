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
    [Fact]
    public void ThePrivateWordTarget_IsAdvisoryRatherThanARejectionThreat()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));
        Assert.Contains("a length miss never rejects the beat", prompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("over 80 words is rejected", prompt.SystemText, StringComparison.Ordinal);
    }

    [Fact]
    public void MotiveNote_RendersTheMotiveBlockInSelf_AndIsAbsentWithoutIt()
    {
        var withNote = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")) with
        {
            MotiveNote = "She feels permitted: he cleared the room and wants this without saying it. (a quiet pull)",
        });

        Assert.Contains("MOTIVES", withNote.Text, StringComparison.Ordinal);
        Assert.Contains("She feels permitted", withNote.Text, StringComparison.Ordinal);

        var without = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));
        Assert.DoesNotContain("MOTIVES", without.Text, StringComparison.Ordinal);
    }
    /// <summary>
    /// The headings the USER message carries. SYSTEM is deliberately absent: the system block is the system message, and
    /// repeating it in the user message sent the model its own instructions twice (fixed 2026-11-06).
    /// </summary>
    private static readonly string[] Headings =
    [
        // D-173 (2026-12-04): the engine's decision comes first in the user message, right after the system preamble.
        "CONTRACT",
        "SETTING AND TIME",
        "SELF",
        "LOCATION AND PRESENT AGENTS",
        "MEMORY",
        "BELIEFS",
        "STYLE",
        "OUTPUT FORMAT",
    ];

    /// <summary>
    /// A location slug is a category, not a place. The scenario setup authors a description per location and this is the
    /// first thing that reads it: without it every room renders as a generic space and there is nothing to move to.
    /// </summary>
    /// <summary>
    /// The premise from the scenario's own words: who these people are and what they are doing here. Without it the model
    /// knows the room but not the story, which is why every session used to read as a generic bedroom.
    /// </summary>
    /// <summary>
    /// The opening period: the first beats introduce the people and the house rather than continuing a moment nobody has
    /// been told about. After the opening window the instruction is gone, so the story runs instead of restarting.
    /// </summary>
    /// <summary>
    /// Movement needs somewhere to go and permission to go there. The locations are listed and the prompt says going to
    /// one of them is something the character can do; without both, nobody ever leaves the room they started in.
    /// </summary>
    /// <summary>
    /// D-500 (2026-12-19): a long or busy session's PERCEIVED HISTORY is a verifier-only reference now; the writer's
    /// MEMORY is prose, so 400 perceived facts no longer flood the position prompt with extraction hints and step markers.
    /// The prompt still builds within budget and keeps the standing setting and clock.
    /// </summary>
    /// <summary>
    /// D-172 (2026-12-04): the character knows their own body, so the own appearance renders in SELF ("You look like:"),
    /// before the wardrobe. The others' bodies are the perception's business (BODIES + the seen gating).
    /// </summary>
    [Fact]
    public void TheSelfBlock_CarriesTheCharactersOwnAppearance()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")) with
        {
            SelfDescription = "50, 5'8\", brown hair, blue eyes; an extremely tight cunt.",
        });

        Assert.Contains("You look like: 50, 5'8", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("an extremely tight cunt", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OverlongRawHistory_NoLongerLeaksIntoTheWriterPrompt_AndStillBuilds()
    {
        var prompt = DramaPromptBuilder.Build(Request(
            View("becky", historyFacts: 400),
            Contract("becky"),
            memory: new ActorMemory(
                "becky",
                [new MemoryEntry(1, 240, "She remembers the party across the table.", null, [], "I am still here.", [])])));

        Assert.Contains("## MEMORY", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("## PERCEIVED HISTORY", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("earlier entries are not shown", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("greeting", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("(step ", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("She remembers the party across the table.", prompt.Text, StringComparison.Ordinal);

        // The long-prompt fixture still carries the bounded SETTING AND TIME section: the writer memory must not cost
        // the standing setting or the clock, and the step must not fail with DRAMA-BUD-001 (A5-01/A5-02/A-18).
        Assert.Contains("## " + SettingAndTime.Heading, prompt.Text, StringComparison.Ordinal);
        Assert.Contains("A small party of friends and co-workers; the evening is just beginning.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(SettingAndTime.TimeLine(DramaFixtures.Timeframe(), 300), prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_MemoryRejectsNegativeExcerptOlderBeats()
    {
        var promptRequest = Request(
            View("becky"),
            Contract("becky"),
            memory: MemoryWithRecentAndOlderBeats(),
            timeframe: TimeframeWithMemoryWindow(new MemoryWindow(1, -1, 2, 400)));

        var exception = Assert.Throws<DramaConfigurationException>(() => DramaPromptBuilder.Build(promptRequest));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("excerptOlderBeats must be non-negative", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_MemoryAllowsZeroExcerptOlderBeats()
    {
        var prompt = DramaPromptBuilder.Build(Request(
            View("becky"),
            Contract("becky"),
            memory: MemoryWithRecentAndOlderBeats(),
            timeframe: TimeframeWithMemoryWindow(new MemoryWindow(1, 0, 2, 400))));

        Assert.Contains("The most recent beat.", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("An older beat.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Earlier memories are not shown here.", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_MemoryRendersConfiguredNonzeroExcerptOlderBeats()
    {
        var prompt = DramaPromptBuilder.Build(Request(
            View("becky"),
            Contract("becky"),
            memory: MemoryWithRecentAndOlderBeats(),
            timeframe: TimeframeWithMemoryWindow(new MemoryWindow(1, 1, 2, 400))));

        Assert.Contains("The most recent beat.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Earlier memory (condensed): An older beat.", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OffersTheOtherPlacesAndSaysTheyAreReachable()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Contains("You could go to: ", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Going somewhere else is something you can do in this moment.", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OpeningPeriod_OnlyTheFirstStepsCarryTheIntroduction()
    {
        // The direction is the step KIND now, not a step counter: the prologue position carries it, every later step
        // does not (and no setup field can disagree with the kind).
        var opening = DramaPromptBuilder.Build(Request(View("becky", stepIndex: 1), Contract("becky"), isPrologue: true));
        var running = DramaPromptBuilder.Build(Request(View("becky", stepIndex: 8), Contract("becky")));

        Assert.Contains("This is the prologue.", opening.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("This is the prologue.", running.SystemText, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_CarriesTheScenarioPremiseNotJustTheRoom()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Contains("Where you are in the story:", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("A small party of friends and co-workers", prompt.SystemText, StringComparison.Ordinal);
    }

    /// <summary>
    /// B-193 section 8.2: the SELF section states the genesis selection the session runs on, with the pinned preset's own
    /// description. The preset id alone is opaque to the writer, and the sampled numbers are not a character.
    /// </summary>
    [Fact]
    public void Build_SelfSection_DoesNotCarryTheSelectorsStoryletIntentionsTable()
    {
        var view = View(
            "becky",
            intentions:
            [
                new AgentIntention("becky", "act.gaze", "agenda:pursue", 24.67m),
                new AgentIntention("becky", "discovery.evidence-appears.certain", "agenda:watchful", 90.62m),
            ]);

        // D-387: the snapshot remains on the view for the selector and the journal; the writer does not receive the
        // storylet-id/agenda/strength table in SELF.
        Assert.Equal(2, view.Self.Intentions.Count);
        var prompt = DramaPromptBuilder.Build(Request(view, Contract("becky")));
        var self = prompt.Sections.Single(section => section.Section == DramaPromptSection.Self).Body;
        Assert.DoesNotContain("Intentions:", self, StringComparison.Ordinal);
        Assert.DoesNotContain("act.gaze", self, StringComparison.Ordinal);
        Assert.DoesNotContain("agenda:pursue", self, StringComparison.Ordinal);
        Assert.DoesNotContain("strength 24.67", self, StringComparison.Ordinal);
        Assert.Contains("Desires", self, StringComparison.Ordinal);
        Assert.Contains("State in words:", self, StringComparison.Ordinal);
        Assert.DoesNotContain("affect.arousal=", self, StringComparison.Ordinal);
        Assert.DoesNotContain("need.attention=", self, StringComparison.Ordinal);
    }

    [Fact]
    public void Rung3PositionStyle_StatesTheActTermsPrecedence()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));
        var style = prompt.Sections.Single(section => section.Section == DramaPromptSection.Style).Body;

        Assert.Contains(DramaPromptBuilder.ActTermsStylePrecedence, style, StringComparison.Ordinal);
        Assert.Contains("no gratuitous graphic anatomy beyond the contract's explicit act terms", style, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_SelfSection_StatesTheGenesisSelectionAndItsDescription()
    {
        var prompt = DramaPromptBuilder.Build(Request(
            View(
                "becky",
                preset:
                [
                    "Personality (wife.devoted): Devoted; betrayal distresses her.",
                    "Sexual self (sexself.balanced): Steady libido.",
                ]),
            Contract("becky")));

        var self = prompt.Sections.Single(section => section.Section == DramaPromptSection.Self).Body;
        Assert.Contains(
            "Who this character is (the genesis selection this session runs on):",
            self,
            StringComparison.Ordinal);
        Assert.Contains("Personality (wife.devoted): Devoted; betrayal distresses her.", self, StringComparison.Ordinal);
        Assert.Contains("Sexual self (sexself.balanced): Steady libido.", self, StringComparison.Ordinal);
    }

    private static readonly string[] Goals =
    [
        "Make something of a night that will not come again in the same shape.",
        "Let the evening be more than a schedule.",
        "Say yes once more than usual.",
    ];

    /// <summary>
    /// D-499 (operator): the scenario's authored goals and conflicts are designer notes, not writer instruction. The
    /// position prompt carries the standing situation (Where you are in the story / The place / The span) and never the
    /// orientation blocks — not the system direction, not the CONTRACT, not the user message.
    /// </summary>
    [Fact]
    public void Build_DoesNotCarryTheScenariosGoalsOrConflicts_AsOrientationOrContract()
    {
        const string conflict = "The evening is already slipping away from them.";
        var prompt = DramaPromptBuilder.Build(Request(View("becky", setup: SetupWith(Goals, [conflict])), Contract("becky")));

        Assert.Contains("Where you are in the story: ", prompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("What this evening is reaching for", prompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("Pressures in the situation", prompt.SystemText, StringComparison.Ordinal);
        foreach (var goal in Goals)
        {
            Assert.DoesNotContain(goal, prompt.SystemText, StringComparison.Ordinal);
            Assert.DoesNotContain(goal, prompt.Text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain(conflict, prompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain(conflict, prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>The shared fixture with the authored plot orientation the scenario row carries.</summary>
    private static ScenarioSetup SetupWith(IReadOnlyList<string> goals, IReadOnlyList<string> conflicts)
    {
        var setup = DramaFixtures.Setup();
        return setup with
        {
            Premise = setup.Premise! with { Goals = goals, Conflicts = conflicts },
        };
    }

    [Fact]
    public void Build_CarriesTheRoomsOwnDescriptionAndTheOtherPlaces()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Contains("A long low room with the good sofa at one end.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Location: living-room", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Place: Living room", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_EmitsEverySectionInTheArchitectureOrder()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Equal(
            new[]
            {
                DramaPromptSection.System,
                // D-173 (2026-12-04): the character prompt is a response to a decided beat, so the engine's decision
                // comes first, right after the system preamble; the perception follows as the material it uses.
                DramaPromptSection.Contract,
                // A5-01/A5-02: the standing setting and the current story time, its own bounded section between the
                // role/voice rules and the character's own frame.
                DramaPromptSection.Anchor,
                DramaPromptSection.Self,
                DramaPromptSection.Location,
                // D-123 (2026-11-28): the bodies block, between the place and the contract.
                DramaPromptSection.Bodies,
                DramaPromptSection.History,
                DramaPromptSection.Beliefs,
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

        Assert.Equal(BigBudgets().Anchor, prompt.Sections[1].Budget);
        Assert.Equal(BigBudgets().Self, prompt.Sections[2].Budget);
    }

    [Fact]
    public void Build_ThrowsDramaBud001NamingTheSectionWhenASectionExceedsItsBudget()
    {
        var budgets = new SectionBudgets(8000, 5, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 4000);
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
        Assert.Contains(DramaPromptBuilder.RendererTemplate.Split('\n')[0].Trim(), prompt.SystemText);
    }

    [Fact]
    public void Build_EmitsTheDeterministicContractText()
    {
        var contract = Contract("becky", ["knee"]);
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), contract));

        // The position prompt carries the contract WITHOUT the tempo word band (the scene's measure) and WITHOUT the
        // must-include (D-179: the scene's direction and its private why belong to the scene prompt; the position gets
        // the guardrails and the resolved outcomes).
        var expected = ContractBuilder.Render(contract, includeWordTarget: false, includeMustInclude: false).TrimEnd();
        Assert.Contains(expected, prompt.Text);
        Assert.DoesNotContain("Must include: her hand settles on his", prompt.Text);
        Assert.Contains("Required intensity: rung ", prompt.Text);
        Assert.Contains("Must not: explicit anatomy", prompt.Text);
        Assert.Contains("Private words: 20-80", prompt.Text);
        Assert.DoesNotContain("Words: 200-400", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-418: the selected rung is a required style contract, not only a ceiling. This is the legacy resolved-intensity
    /// contract; at the explicit rungs it names the body's own words. The rung remains content-driven: the block repeats
    /// the selected rung's own description, not a hardcoded rung-5 description.
    /// </summary>
    [Fact]
    public void Build_CarriesTheRequiredResolvedIntensityContract_WithTheSelectedRung()
    {
        var rung = new IntensityRung(
            5,
            "Hardcore",
            new IntensityDirectives(
                "Pure explicit hardcore erotica.",
                "Unflinching, explicit prose.",
                "Prioritize physical description and sensation.",
                "Raw, intense, explicitly explicit.",
                "Maximum physical detail.",
                "Hardcore."),
            ["The atmosphere IS the encounter now."],
            [],
            "Climax");

        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky"), rung: rung));

        Assert.Contains("RESOLVED INTENSITY — REQUIRED FOR THIS TURN", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Resolved intensity: Rung 5 (Hardcore).", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Pure explicit hardcore erotica.", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("is the floor, not a ceiling", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("his cock, her pussy/cunt, his cum and where it lands", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Required intensity: rung 5 (Hardcore); rung 5 is the floor, not a ceiling.", prompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// PART 2 acceptance: the interiority is capped hard and small. The private segment is at most two sentences about
    /// what the character wants, fears or decides right now; atmosphere, backstory and scene description belong to the
    /// public scene. The position's word budget for private text is the 20-80 private target, not the 200-400 tempo band
    /// the scene is measured against.
    /// </summary>
    [Fact]
    public void Build_PrivateInstruction_CapsInteriorityAtTwoSentencesOfWantFearDecisionOnly()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.Contains("at most two sentences", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains(
            "only about what this character wants, fears or decides right now",
            prompt.SystemText,
            StringComparison.Ordinal);
        Assert.Contains(
            "Atmosphere, backstory recap and scene description belong in the public scene, not in interiority",
            prompt.SystemText,
            StringComparison.Ordinal);
        Assert.Contains("20-80 words", prompt.SystemText, StringComparison.Ordinal);

        var contract = prompt.Sections.Single(section => section.Section == DramaPromptSection.Contract).Body;
        Assert.Contains("Private words: 20-80", contract, StringComparison.Ordinal);
        Assert.Contains("at most two sentences", contract, StringComparison.Ordinal);
        Assert.Contains(
            "only what this character wants, fears or decides right now",
            contract,
            StringComparison.Ordinal);

        // The output format says it too, where the private channel itself is defined.
        var format = prompt.Sections.Single(section => section.Section == DramaPromptSection.Format).Body;
        Assert.Contains("at most two sentences", format, StringComparison.Ordinal);
        Assert.Contains(
            "only about what they want, fear or decide right now",
            format,
            StringComparison.Ordinal);
        Assert.Contains("No atmosphere, backstory recap or scene description", format, StringComparison.Ordinal);

        // Old vs new: the per-position tempo target the prompt used to demand (200-400) versus the private target.
        Assert.Equal(new WordRange(200, 400), Contract("becky").WordTarget);
        Assert.Equal(new WordRange(20, 80), ContractBuilder.PrivateWordTarget);
        Assert.Equal(80, ContractBuilder.PrivateWordTarget.Max);
    }

    [Fact]
    public void Build_PositionPrompt_RendersPrivateDirectives_WithoutTheSharedSceneMustInclude()
    {
        // D-378 (session a0ea005b step 16): D-179 correctly removes shared scene action from the actor's prompt, but
        // the husband's own private knowledge must survive. The old code dropped it and the writer returned him to an
        // accidental-discovery private instead of deliberate pretence.
        var contract = Contract("ken") with
        {
            PrivateDirectives = ["He knows; he is pretending not to know."],
            PrivateWordTarget = new WordRange(80, 180),
            PrivateSentenceTarget = new WordRange(3, 6),
        };
        var prompt = DramaPromptBuilder.Build(Request(View("ken"), contract));
        var contractSection = prompt.Sections.Single(section => section.Section == DramaPromptSection.Contract).Body;

        Assert.Contains("Private must include:", contractSection, StringComparison.Ordinal);
        Assert.Contains("He knows; he is pretending not to know.", contractSection, StringComparison.Ordinal);
        Assert.DoesNotContain("Must include: her hand settles on his", contractSection, StringComparison.Ordinal);
        Assert.Contains("Private words: 80-180; sentences: 3-6", contractSection, StringComparison.Ordinal);
        Assert.Contains(
            "PRIVATE LENGTH OVERRIDE: 80-180 words across 3-6 sentences",
            prompt.Sections.Single(section => section.Section == DramaPromptSection.System).Body,
            StringComparison.Ordinal);

        var format = prompt.Sections.Single(section => section.Section == DramaPromptSection.Format).Body;
        Assert.Contains("3-6 sentences", format, StringComparison.Ordinal);
        Assert.DoesNotContain("at most two sentences", format, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_PositionPrompt_SaysThePublicSegmentIsIgnored_AndPrivateIsWhereTheWritingCounts()
    {
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        // The scene render is the only public writer; the position's public is discarded by RepairLoop, so the model must
        // be told not to put the character's work there (live session c3fbb651: every position's private came back empty).
        Assert.Contains("THIS SEGMENT IS IGNORED", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("THIS IS WHERE THIS CHARACTER'S WRITING COUNTS", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Interiority only", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("shared scene is where the interaction happens", prompt.Text, StringComparison.Ordinal);
        // D-414 (session beb2e274 step 10): the private is the character's own voice; "their own voice" let the writer
        // return a third-person paragraph. The first-person requirement is in both the system rule and the output shape.
        Assert.Contains("first-person voice: I/me/my", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Write it in the first person (I/me/my), present tense", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("the character's own first-person voice (I/me/my)", prompt.Text, StringComparison.Ordinal);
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
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal), [], DramaFixtures.Setup())).Single(candidate => candidate.AgentId == "becky");
        Assert.Equal("becky", view.AgentId);
        Assert.DoesNotContain(view.PerceivedHistory, segment => segment is ViewFactSegment fact && fact.Fact.FactId == "f-dean-private");
        Assert.DoesNotContain(view.PerceivedHistory, segment => segment is ViewFactSegment fact && fact.Fact.FactId == "f-dean-covert");

        var prompt = DramaPromptBuilder.Build(Request(
            view,
            Contract("becky"),
            memory: new ActorMemory(
                "becky",
                [new MemoryEntry(2, 280, "needle", null, [], null, [])])));

        Assert.Contains("needle", prompt.Text);
        Assert.DoesNotContain("SECRET-DEAN", prompt.Text);
        Assert.DoesNotContain("SECRET-COVERT", prompt.Text);
        Assert.DoesNotContain("f-dean-private", prompt.Text);
        Assert.DoesNotContain("f-dean-covert", prompt.Text);
    }

    /// <summary>
    /// LIVE DEFECT 2026-11-19 (session <c>0ebe1b6b</c>, step 3): Dean's prompt presented the guest-room as his PRESENT
    /// ("Location: guest-room / Present: no one else") while the beat committed him beside Becky in the living-room. The
    /// prompt is built from the view, and the view must be built for the scene the beat commits in, after the declared
    /// arrival. A private fact from the room he left is memory, and reads only under MEMORY (D-500: prose memory from the committed StepProse, never the raw fact table).
    /// </summary>
    [Fact]
    public void Build_AnArrivingCharacterSeesTheDestination_AndTheOriginIsOnlyMemory()
    {
        var originThought = FactAt(
            "f-dean-kitchen",
            "thought",
            "Private",
            20,
            1,
            ("owner", "dean"),
            ("thought", "I came up here for a minute of quiet"));
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("host", "background", location: DramaFixtures.LivingRoom),
            ],
            facts: [originThought],
            stepIndex: 2,
            clockMinute: 29);

        var view = ViewBuilder.Build(new ViewRequest(
            state,
            [Position("becky"), Position("dean")],
            [],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            DramaFixtures.Intentions(),
            DramaFixtures.LivingRoom,
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup(),
            ["dean"])).Single(candidate => candidate.AgentId == "dean");

        var prompt = DramaPromptBuilder.Build(Request(
            view,
            Contract("dean"),
            memory: new ActorMemory(
                "dean",
                [new MemoryEntry(1, 20, null, null, [], "I came up here for a minute of quiet", [])])));

        // The PRESENT section is the destination and the people there, never the room he left.
        Assert.Contains("Location: living-room", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Location: kitchen", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Present: becky", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("host", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Present: no one else", prompt.Text, StringComparison.Ordinal);

        // The old thought is still memory: it appears after the MEMORY heading, never as location context. D-500: the
        // writer memory is prose from the committed StepProse, not the raw fact table (the raw fact stays verifier-only).
        var memory = prompt.Text.IndexOf("## MEMORY", StringComparison.Ordinal);
        var origin = prompt.Text.IndexOf("I came up here for a minute of quiet", StringComparison.Ordinal);
        Assert.True(memory >= 0, "the prompt must carry a MEMORY section");
        Assert.True(origin > memory, "an origin-room memory must read under MEMORY, not as the present location");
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

    [Fact]
    public void BuildClose_CarriesTheScenesRoomAndThePresentCast()
    {
        var prompt = DramaPromptBuilder.BuildClose(new DramaPromptBuilder.ClosePromptRequest(
            2,
            "tempo.steady",
            "stop at the touch",
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            [new RenderRecord("becky", "The scene as written.", [], "Her private thought.", ["call-1"])],
            "The scene as written.",
            "guest-room",
            "A small guest room with two bags open on the luggage rack.",
            [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("ken", "Ken", "husband")],
            "Guest room"));

        Assert.Contains("## SCENE", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("The scene as written.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("## PLACE", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Location: guest-room", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Place: Guest room", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("A small guest room with two bags open on the luggage rack.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("- Becky (wife)", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("- Ken (husband)", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildClose_CarriesTheResolvedFailureSoItCannotCloseAsASuccess()
    {
        var prompt = DramaPromptBuilder.BuildClose(new DramaPromptBuilder.ClosePromptRequest(
            2,
            "tempo.steady",
            "stop at the touch",
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            [new RenderRecord("becky", "She reaches for him and he turns away.", [], "Her private thought.", ["call-1"])],
            "She reaches for him and he turns away.",
            "guest-room",
            "A small guest room.",
            [new PresentAgent("becky", "Becky", "wife")],
            "Guest room",
            [new ContractOutcome("beat", OutcomeClass.Disclosure, "falls-flat", "lands", false)]));

        Assert.Contains("## RESOLVED OUTCOME", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("falls-flat", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("This branch does NOT land", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("This branch lands", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void CloseTemplate_WritesARecapAndDoesNotContinueTheScene()
    {
        Assert.Contains("omniscient SUMMARY", DramaPromptBuilder.CloseTemplate, StringComparison.Ordinal);
        Assert.Contains("This is a RECAP, not prose", DramaPromptBuilder.CloseTemplate, StringComparison.Ordinal);
        Assert.Contains("do not continue the scene", DramaPromptBuilder.CloseTemplate, StringComparison.Ordinal);
        Assert.Contains("Use only the cast present and the place given", DramaPromptBuilder.CloseTemplate, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage()
    {
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember(
                    "becky",
                    "Becky",
                    "char.becky",
                    "wife",
                    CastControl.Engine,
                    Principal: true,
                    StatedFacts: [],
                    Voyeur: true),
            ],
            Locations =
            [
                new LocationDefinition(
                    "living-room",
                    "Living room",
                    null,
                    40m,
                    [],
                    "A long low room with the good sofa at one end.",
                    "From the closet, the louvered door leaves a line of sight to the sofa."),
            ],
        };
        var view = View("becky", setup: setup);

        var prompt = DramaPromptBuilder.Build(Request(view, Contract("becky")));

        Assert.Contains("Hidden vantage OF THIS ROOM", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("From the closet", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("part of this beat", prompt.Text, StringComparison.Ordinal);
        // D-500: the verifier's structured view reference keeps the hidden-vantage material, so RepairLoop's
        // HasHiddenVantage check over RenderRequest.ViewSummary still detects it after the writer/verifier split.
        Assert.Contains("Hidden vantage OF THIS ROOM", prompt.ViewReference, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_NonVoyeurProfileFlag_DoesNotGetTheHiddenVantage()
    {
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember(
                    "becky",
                    "Becky",
                    "char.becky",
                    "wife",
                    CastControl.Engine,
                    Principal: true,
                    StatedFacts: [],
                    Voyeur: false),
            ],
            Locations =
            [
                new LocationDefinition(
                    "living-room",
                    "Living room",
                    null,
                    40m,
                    [],
                    "A long low room with the good sofa at one end.",
                    "From the closet, the louvered door leaves a line of sight to the sofa."),
            ],
        };
        var view = View("becky", setup: setup);

        var prompt = DramaPromptBuilder.Build(Request(view, Contract("becky")));

        Assert.DoesNotContain("Hidden vantage OF THIS ROOM", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSceneOnThePageSection_StatesThePageAndForbidsRestatingIt()
    {
        // D-326 (2026-12-13, operator "DO A"): a repaired position is given the page it must answer, so its staging
        // cannot be rebuilt from the contract (session 064fd41b step 9: the watcher's repaired cover had Dean standing
        // while the scene had him seated).
        var section = DramaPromptBuilder.SceneOnThePageSection("Dean sits in the desk chair with her in his lap.");

        Assert.Contains("## " + DramaPromptBuilder.SceneOnThePageHeading, section, StringComparison.Ordinal);
        Assert.Contains("Dean sits in the desk chair with her in his lap.", section, StringComparison.Ordinal);
        Assert.Contains("Do not restate it or copy its sentences", section, StringComparison.Ordinal);
        Assert.Contains("never contradict it", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence()
    {
        // D-375 (session 930219cc step 7): the shared scene supplies the event, but the floor-level hidden vantage alone
        // supplies what the watcher sees and hears. The initial prompt appends this block just as the repair prompt does.
        var section = DramaPromptBuilder.SceneSoFarSection(
            "Dean tugged the loose end of Becky's sleeve.",
            perceiveThroughHiddenVantage: true);

        Assert.Contains("EVENT CONTINUITY ONLY", section, StringComparison.Ordinal);
        Assert.Contains("His hidden vantage is the only source of his sensory detail", section, StringComparison.Ordinal);
        Assert.Contains("do not import its close-up actions", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSceneSoFarSection_ForAnOrdinaryPosition_ContinuesTheSameScene()
    {
        var section = DramaPromptBuilder.SceneSoFarSection(
            "Dean sat on the sofa.",
            perceiveThroughHiddenVantage: false);

        Assert.Contains("Continue this exact scene", section, StringComparison.Ordinal);
        Assert.DoesNotContain("EVENT CONTINUITY ONLY", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline()
    {
        // D-375 (session 930219cc step 7): the floor-level watcher described Dean's sleeve tug and Becky's loosened arms
        // from the shared scene, and the verifier correctly called that knowledgeOutsideView against the hidden
        // vantage. The page block must tell the watcher writer that the scene is event continuity only.
        const string scene = "Dean tugged the loose end of Becky's sleeve, and her arms dropped to her sides.";
        var section = DramaPromptBuilder.SceneOnThePageSection(scene, perceiveThroughHiddenVantage: true);

        Assert.Contains("EVENT CONTINUITY ONLY", section, StringComparison.Ordinal);
        Assert.Contains("Never import its close-up actions", section, StringComparison.Ordinal);
        Assert.Contains(scene, section, StringComparison.Ordinal);
        Assert.Contains("only the part his vantage exposes", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSceneOnThePageSection_ForAnOrdinaryPosition_KeepsTheOrdinaryContinuityRule()
    {
        var section = DramaPromptBuilder.SceneOnThePageSection(
            "Dean sits in the desk chair with her in his lap.",
            perceiveThroughHiddenVantage: false);

        Assert.Contains("Your character's part must agree with it", section, StringComparison.Ordinal);
        Assert.DoesNotContain("EVENT CONTINUITY ONLY", section, StringComparison.Ordinal);
        Assert.Contains("Do not restate it or copy its sentences", section, StringComparison.Ordinal);
    }

    [Fact]
    public void AWatcherPosition_IsGivenItsPovClauses_AndItsOwnPrivateTarget()
    {
        // D-316: a position prompt never carries the must-include (D-179) because it is the scene's direction. A watcher
        // position is the exception: its must-include IS its instruction (what he sees, how it reaches him, that the
        // private carries how it lands). It also carries its own private and covert targets (D-319: the cover is the
        // reader's material, 180-340 words, not a hidden action's one sentence).
        var watcher = new BeatContract(
            "ken",
            [ContractBuilder.WatcherPovSightClause],
            [ContractBuilder.WatcherPovUnseenClause],
            "His part ends when the beat ends.",
            "tempo.steady",
            3,
            ContractBuilder.WatcherWordTarget,
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            PrivateWordTarget: ContractBuilder.WatcherPrivateWordTarget,
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

        var prompt = DramaPromptBuilder.Build(Request(View("ken"), watcher) with { IncludeMustInclude = true });

        Assert.Contains(ContractBuilder.WatcherPovSightClause, prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Private words: 40-160", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Covert words: 180-340", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(ContractBuilder.WatcherPovCovertId, prompt.Text, StringComparison.Ordinal);
        // D-417: a watcher cover overrides the generic "not a retelling of the scene" rule for its first-person covert.
        Assert.Contains(DramaPromptBuilder.WatcherCoverRule, prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("first-person voice (I/me/my)", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("the hidden cover is his own part", prompt.SystemText, StringComparison.Ordinal);
        // D-418: the watcher style matches the channel rule, and the story-level move directive is not in a fixed-vantage
        // cover prompt. The contract itself is now a required intensity, not only a ceiling.
        Assert.Contains("Perspective: first | Tense: present", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Move between locations", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Required intensity: rung 3 (heated); rung 3 is the floor, not a ceiling.", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("RESOLVED INTENSITY — REQUIRED FOR THIS TURN", prompt.SystemText, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-418 correction (session be784b31 step 9, 2026-12-17): the tested watcher prompt added a sightline-anatomy
    /// paragraph to the generic resolved-intensity block. The implementation had only the generic block, so the watcher
    /// cover was softer than the tested candidate. The watcher gets the sightline/anatomy requirement at the explicit
    /// rungs; the scene does not get the watcher-specific paragraph.
    /// </summary>
    [Fact]
    public void TheWatcherIntensityContract_AddsTheSightlineAnatomy_AtTheExplicitRungs()
    {
        var rung = new IntensityRung(
            5,
            "Hardcore",
            new IntensityDirectives(
                "Pure explicit hardcore erotica.",
                "Unflinching, explicit prose.",
                "Prioritize physical description and sensation.",
                "Raw, intense, explicitly explicit.",
                "Maximum physical detail.",
                "Hardcore."),
            ["The atmosphere IS the encounter now."],
            [],
            "Climax");
        var watcher = new BeatContract(
            "ken",
            [ContractBuilder.WatcherPovSightClause],
            [ContractBuilder.WatcherPovUnseenClause],
            "His part ends when the beat ends.",
            "tempo.steady",
            3,
            ContractBuilder.WatcherWordTarget,
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            PrivateWordTarget: ContractBuilder.WatcherPrivateWordTarget,
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

        var watcherPrompt = DramaPromptBuilder.Build(Request(View("ken"), watcher, rung: rung));
        var scenePrompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky"), rung: rung));

        Assert.Contains(DramaPromptBuilder.WatcherIntensityAnatomyRule, watcherPrompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("The body's own words are required", watcherPrompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaPromptBuilder.WatcherIntensityAnatomyRule, scenePrompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("The body's own words are required", scenePrompt.SystemText, StringComparison.Ordinal);
    }

    [Fact]
    public void AWatcherPosition_GetsAHandoffFromItsPreviousCover()
    {
        // D-431 (session 8adaf99c steps 11-12): the watcher position had no handoff for its own covert, so the next beat
        // re-established "Through the gap" after the finish. The last paragraph of the previous watch cover anchors the
        // continuation without re-opening the room.
        var watcher = new BeatContract(
            "ken",
            [ContractBuilder.WatcherPovSightClause],
            [ContractBuilder.WatcherPovUnseenClause],
            "His part ends when the beat ends.",
            "tempo.steady",
            3,
            ContractBuilder.WatcherWordTarget,
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            PrivateWordTarget: ContractBuilder.WatcherPrivateWordTarget,
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

        var prompt = DramaPromptBuilder.Build(Request(View("ken"), watcher) with
        {
            PreviousWatcherCover = "Earlier cover paragraph.\n\nAt the gap I watched her take him.",
        });

        var section = prompt.Sections.Single(section =>
            string.Equals(section.Heading, DramaPromptBuilder.PreviousWatcherCoverHeading, StringComparison.Ordinal));
        Assert.Contains(DramaPromptBuilder.PreviousWatcherCoverLead, section.Body, StringComparison.Ordinal);
        Assert.Contains("At the gap I watched her take him.", section.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("Earlier cover paragraph.", section.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void AConcealWatcherScenePosition_GetsTheWatcherCoverRule()
    {
        // D-350 addendum's family stays PositionKind.Scene but still writes the watcher's covert; D-417's first-person
        // watcher-cover rule must reach it as well as the appended WatcherPov position.
        var concealScene = new BeatContract(
            "ken",
            ["He follows them and settles into the dark."],
            [],
            "His part ends when the beat ends.",
            "tempo.steady",
            2,
            ContractBuilder.WatcherWordTarget,
            [ContractBuilder.WatcherPovCovertId],
            [],
            [],
            PrivateWordTarget: DramaFixtures.PrivateTargetPolicy().WordRange(),
            CovertWordTarget: ContractBuilder.WatcherCovertWordTarget,
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

        var prompt = DramaPromptBuilder.Build(Request(View("ken"), concealScene));

        Assert.Contains(DramaPromptBuilder.WatcherCoverRule, prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("first-person voice (I/me/my)", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Perspective: first | Tense: present", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Move between locations", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ACastPosition_StillGetsNoMustInclude()
    {
        // D-179 is unchanged for every cast position: the scene's direction and its private "why" must not leak into a
        // character's prompt.
        var prompt = DramaPromptBuilder.Build(Request(View("becky"), Contract("becky")));

        Assert.DoesNotContain("her hand settles on his", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Private words: 20-80", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaPromptBuilder.WatcherCoverRule, prompt.SystemText, StringComparison.Ordinal);
    }

    private static RenderPromptRequest Request(
        ActorView view,
        BeatContract contract,
        SectionBudgets? budgets = null,
        ChannelFormat? format = null,
        IntensityRung? rung = null,
        bool isPrologue = false,
        ActorMemory? memory = null,
        TimeframeProfile? timeframe = null)
        => new(
            view,
            contract,
            Engine(budgets ?? BigBudgets(), format ?? new ChannelFormat("public", "covert", "private")),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            rung ?? Rung(),
            "warm, guarded, dry",
            isPrologue,
            timeframe ?? DramaFixtures.Timeframe(),
            300,
            memory ?? ActorMemory.Empty(view.AgentId),
            DimensionBands: DramaFixtures.DimensionBands());

    private static ActorMemory MemoryWithRecentAndOlderBeats()
        => new(
            "becky",
            [
                new MemoryEntry(2, 280, "The most recent beat.", null, [], null, []),
                new MemoryEntry(1, 250, "An older beat.", null, [], null, []),
            ]);

    private static TimeframeProfile TimeframeWithMemoryWindow(MemoryWindow memory)
        => DramaFixtures.Timeframe() with
        {
            HistoryWindow = new HistoryWindow(12, 6, memory),
        };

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
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
            Commitments: CommitmentFixtures.Settings,
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
            Finish: DramaFixtures.FinishPolicy(),
            Encounter: DramaFixtures.EncounterConfiguration(),
            Director: DramaFixtures.DirectorPolicy(),
            ClaimModes: DramaFixtures.ClaimModePolicy(),
            DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
            Placement: DramaFixtures.PlacementPolicy(),
            PostEncounter: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy());

    private static SectionBudgets BigBudgets() => new(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 2000);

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

    private static ActorView View(
        string agentId,
        int stepIndex = 8,
        int historyFacts = 0,
        ScenarioSetup? setup = null,
        IReadOnlyList<string>? preset = null,
        IReadOnlyList<AgentIntention>? intentions = null)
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
            intentions ?? [],
            preset ?? []);

        var history = new List<ViewSegment>
        {
            new ViewClockMarker(240, 1),
            new ViewFactSegment(FactAt("f1", "greeting", "Public", 240, 1, ("a", "becky"))),
        };

        for (var i = 0; i < historyFacts; i++)
        {
            history.Add(new ViewFactSegment(FactAt("hf" + i, "greeting", "Public", 241 + i, 1, ("a", "becky"))));
        }

        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky",
            ["dean"] = "Dean",
            ["ken"] = "Ken",
        };
        var hints = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["greeting"] = "Someone greets someone." };

        return new ActorView(
            agentId,
            AgentControl.Engine,
            frame,
            DramaFixtures.LivingRoom,
            [new PresentAgent("ken", "Ken", "husband")],
            history,
            [new BeliefView("told(a=dean,b=becky)", true, 0.6m, 2, "dean", string.Empty, "f0")],
            names,
            hints,
            setup ?? DramaFixtures.Setup(),
            stepIndex,
            [new BelievedPresence("ken", "Ken", DramaFixtures.LivingRoom, 100m, PresenceSources.Sight, null, null)]);
    }

    [Fact]
    public void Build_MissingPrivateWordTarget_FailsCfg003()
    {
        var contract = Contract("becky") with { PrivateWordTarget = null };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaPromptBuilder.Build(Request(View("becky"), contract)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("PrivateWordTarget", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_MissingPrivateSentenceTarget_FailsCfg003()
    {
        var contract = Contract("becky") with { PrivateSentenceTarget = null };

        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaPromptBuilder.Build(Request(View("becky"), contract)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("PrivateSentenceTarget", error.Message, StringComparison.Ordinal);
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
            ["boundary.no-same-sex"],
            PrivateWordTarget: DramaFixtures.PrivateTargetPolicy().WordRange(),
            PrivateSentenceTarget: DramaFixtures.PrivateTargetPolicy().SentenceRange());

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
    /// <summary>
    /// D-123 (2026-11-28): THE BODIES IN THIS SCENE block. It sits between LOCATION AND PRESENT AGENTS and CONTRACT, prints one
    /// line per present character from the body snapshotted at session creation, prints NOTHING for a character with no body
    /// words, and never prints a raw number.
    /// </summary>
    [Fact]
    public void BodiesInScene_PrintsPresentBodiesAndNothingForACharacterWithoutData()
    {
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, [], Body: "endowment length Long, girth Thick"),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, [], Body: null),
            ],
        };

        var prompt = DramaPromptBuilder.Build(Request(View("becky", setup: setup), Contract("becky")));
        var text = string.Join("\n", prompt.Sections.Select(section => section.Heading + "\n" + section.Body));

        Assert.Contains("BODIES IN THIS SCENE", text, StringComparison.Ordinal);
        // The self line reads "You (role):", the same convention the present list uses.
        Assert.Contains("You (wife): endowment length Long", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Ken (husband):", text, StringComparison.Ordinal);

        var bodies = text.IndexOf("BODIES IN THIS SCENE", StringComparison.Ordinal);
        Assert.True(text.IndexOf("LOCATION AND PRESENT AGENTS", StringComparison.Ordinal) < bodies);
        Assert.True(text.IndexOf("\nCONTRACT", StringComparison.Ordinal) > bodies);
    }

    [Fact]
    public void KnownCharacters_IsRenderedForTheWifesPrompt_AfterSelfBeforeLocation()
    {
        // D-494: the wife's position prompt carries both men's known bodies (full after the crossing; the orchestrator
        // builds the block). D-500 moves it directly after SELF, before LOCATION/BODIES/MEMORY/BELIEFS; it is her
        // knowledge, so the verifier's view-reference includes it.
        var prompt = DramaPromptBuilder.Build(Request(View("becky", setup: DramaFixtures.Setup()), Contract("becky")) with
        {
            KnownCharacters = "Dean (other): a long, thick cock\nKen (husband): endowment length Below average length",
        });
        var text = string.Join("\n", prompt.Sections.Select(section => section.Heading + "\n" + section.Body));

        Assert.Contains("WHAT YOU KNOW OF THE TWO MEN", text, StringComparison.Ordinal);
        Assert.Contains("Dean (other): a long, thick cock", text, StringComparison.Ordinal);
        Assert.Contains("Ken (husband): endowment length Below average length", text, StringComparison.Ordinal);
        // Use the section list (the System body also names these headings in its priority legend).
        var selfIndex = prompt.Sections.ToList().FindIndex(section => section.Heading == "SELF");
        var knownIndex = prompt.Sections.ToList().FindIndex(section => section.Heading == "WHAT YOU KNOW OF THE TWO MEN");
        var locationIndex = prompt.Sections.ToList().FindIndex(section => section.Heading == "LOCATION AND PRESENT AGENTS");
        Assert.True(selfIndex >= 0);
        Assert.True(knownIndex > selfIndex);
        Assert.True(locationIndex > knownIndex);
        Assert.Contains("Dean (other): a long, thick cock", prompt.ViewReference, StringComparison.Ordinal);
    }
}
