using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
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
    public void NarrationAuthority_ChangesOnlyParticipantNarrationAndKeepsLengthAdvisory()
    {
        var request = Request(DramaFixtures.Setup());
        var strict = DramaScenePromptBuilder.Build(request);
        Assert.Contains(DramaScenePromptBuilder.ExternalNarrationRule, strict.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("under it is rejected", strict.SystemText, StringComparison.Ordinal);

        var authority = new SceneNarrationContext(new SortedDictionary<string, string>
        {
            ["becky"] = "Need for novelty - restless",
        });
        var prose = DramaScenePromptBuilder.Build(request with { Narration = authority });
        Assert.Same(authority, prose.Narration);
        Assert.Contains(DramaScenePromptBuilder.ParticipantNarrationRule, prose.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ExternalNarrationRule, prose.SystemText, StringComparison.Ordinal);
        Assert.Contains("Need for novelty - restless", Section(prose, "NARRATION AUTHORITY"), StringComparison.Ordinal);
        Assert.DoesNotContain("{{NARRATION_RULE}}", prose.SystemText, StringComparison.Ordinal);
    }

    [Fact]
    public void MotiveNotes_RenderTheMotiveSection_AndAreAbsentWithoutThem()
    {
        var notes = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["becky"] = "Becky: She feels permitted: he cleared the room and wants this without saying it. (a quiet pull)",
        };
        var withNotes = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with { MotiveNotes = notes });

        Assert.Contains(withNotes.Sections, section => section.Heading.StartsWith("MOTIVES", StringComparison.Ordinal));
        Assert.Contains("She feels permitted", withNotes.Text, StringComparison.Ordinal);

        var plain = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));
        Assert.DoesNotContain(plain.Sections, section => section.Heading.StartsWith("MOTIVES", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-603 (2026-12-29, session 9aed5daa step 14): the narration rule invited only emotional color and pushed the
    /// writer into clipped implication. The prose-first scene now names a listed participant's own residue, decision
    /// and craving outright in coherent sentences, while narrator access never becomes character knowledge and
    /// outsiders stay outside. Strict keeps the external-only rule.
    /// </summary>
    [Fact]
    public void ParticipantNarrationRule_InvitesStatedInteriorityAndResidue_AndKeepsTheGuards()
    {
        var rule = DramaScenePromptBuilder.ParticipantNarrationRule;
        Assert.Contains("third-person omniscient", rule, StringComparison.Ordinal);
        Assert.Contains("residue", rule, StringComparison.Ordinal);
        Assert.Contains("decision", rule, StringComparison.Ordinal);
        Assert.Contains("craving", rule, StringComparison.Ordinal);
        Assert.Contains("outright", rule, StringComparison.Ordinal);
        Assert.Contains("Narrator access is not character knowledge", rule, StringComparison.Ordinal);
        Assert.Contains("outsiders", rule, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("observable events only", DramaScenePromptBuilder.ExternalNarrationRule, StringComparison.Ordinal);
    }
    /// <summary>
    /// THE PHYSICAL ORDER IS PART OF THE PROMPT (2026-12-04, operator: "the order in the prompt is important ... where the
    /// sections are physically located"). The documented layout pins this sequence; a refactor cannot silently reshuffle it.
    /// </summary>
    /// <summary>
    /// D-171 (2026-12-04): the present characters' appearance/observable body renders in its own CHARACTERS block, between
    /// PRESENT and STATE RIGHT NOW, so the scene prose can say what Dean looks like and what Becky's body is.
    /// </summary>
    /// <summary>
    /// D-174 (2026-12-04, operator: "how many should we include 5?"): the last 5 beats before the previous scene render in
    /// an INTERACTION HISTORY section after SCENE MEMORY and before the place/cast, so the finish/act has the escalation.
    /// </summary>
    [Fact]
    public void TheInteractionHistory_RendersAfterTheSceneMemory()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory("The previous scene's prose.", null),
            InteractionHistory = "[beat 1] He leaned in.\n\n[beat 2] She did not pull away.",
        });

        var headings = prompt.Sections.Select(section => section.Heading).ToList();
        Assert.True(headings.IndexOf("INTERACTION HISTORY") > headings.IndexOf(DramaScenePromptBuilder.SceneMemoryHeading));
        Assert.True(headings.IndexOf("INTERACTION HISTORY") < headings.IndexOf("PLACE"));
        Assert.Contains("[beat 1] He leaned in.", Section(prompt, "INTERACTION HISTORY"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheCharacterDescriptions_RenderInACharactersBlock_BetweenPresentAndState()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            CharacterDescriptions = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["dean"] = "Dean (other): " + DeanDescription(),
            },
        });

        var headings = prompt.Sections.Select(section => section.Heading).ToList();
        var index = headings.IndexOf("CHARACTERS");
        Assert.True(index > headings.IndexOf("PRESENT"));
        var state = headings.IndexOf("STATE RIGHT NOW");
        if (state >= 0)
        {
            Assert.True(index < state);
        }

        var characters = Section(prompt, "CHARACTERS");
        Assert.Contains("6'1", characters, StringComparison.Ordinal);
        Assert.Contains("brown", characters, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("green", characters, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("a long, thick cock", characters, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-619: the relationship origins render as their own RELATIONSHIPS section after CHARACTERS and before the wife's
    /// knowledge block, and the scene-template legend names the section. A fixture without the context renders no
    /// section and invents no relationship text.
    /// </summary>
    [Fact]
    public void TheRelationshipContext_RendersAfterCharactersAndBeforeWifeKnowledge_AndIsAbsentWhenNotSupplied()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            CharacterDescriptions = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["dean"] = "Dean (other): tall and easy.",
            },
            RelationshipContext = "- Becky and Dean \u2014 The wife's friend: They have known each other for years.",
            WifeCharacterKnowledge = "Dean (other): tall and easy.",
        });

        var headings = prompt.Sections.Select(section => section.Heading).ToList();
        var relationships = headings.IndexOf("RELATIONSHIPS");
        Assert.True(relationships > headings.IndexOf("CHARACTERS"));
        var wifeKnowledge = headings.FindIndex(
            heading => heading.Contains("KNOWS OF THE TWO MEN", StringComparison.Ordinal));
        Assert.True(wifeKnowledge > relationships, "RELATIONSHIPS must sit before the wife-knowledge block.");
        Assert.Equal(
            "- Becky and Dean \u2014 The wife's friend: They have known each other for years.",
            Section(prompt, "RELATIONSHIPS"));
        Assert.Contains("RELATIONSHIPS", DramaScenePromptBuilder.SceneTemplate, StringComparison.Ordinal);

        var plain = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));
        Assert.DoesNotContain(plain.Sections, section => section.Heading == "RELATIONSHIPS");
    }

    /// <summary>Dean's pinned definition, composed by the same helper the orchestrator uses.</summary>
    private static string DeanDescription()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", "char.campground-dean.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var definition = Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return CharacterDescriptionBuilder.Text(definition);
    }

    /// <summary>
    /// D-496 (operator, 2026-12-19): PRESENT used to print only <c>notes[0]</c> (the personality) and silently dropped
    /// the sexual self (the app prompt showed "Becky: Acts on desire; low restraint." and no "Nymphomaniac" layer). It
    /// now prints every selected layer under its structural label, with the voice, and still never prints the preset id.
    /// </summary>
    [Fact]
    public void Present_PrintsEveryGenesisLayer_NotOnlyThePersonality()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            PresetNotes = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["becky"] = new[]
                {
                    "Personality (wife.uninhibited): Acts on desire; low restraint.",
                    "Sexual self (sexself.high-libido): Nymphomaniac: desire is always close to the surface.",
                },
            },
        });

        var section = Section(prompt, "PRESENT");
        Assert.Contains("Voice: warm, guarded, dry", section, StringComparison.Ordinal);
        Assert.Contains("Personality: Acts on desire; low restraint.", section, StringComparison.Ordinal);
        Assert.Contains("Sexual self: Nymphomaniac: desire is always close to the surface.", section, StringComparison.Ordinal);
        Assert.DoesNotContain("wife.uninhibited", section, StringComparison.Ordinal);
        Assert.DoesNotContain("sexself.high-libido", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheScenePromptSections_AreInTheDocumentedOrder()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        // The documented order; a fixture omits the conditional sections (the frame, the mood/band/wardrobe
        // blocks), so assert the RELATIVE order of whatever is present rather than an exact list.
        var documented = new[]
        {
            "SCENE",
            "SETTING AND TIME",
            "SCENE FRAME",
            DramaScenePromptBuilder.SceneMemoryHeading,
            "INTERACTION HISTORY",
            "PLACE",
            "PRESENT",
            "CHARACTERS",
            "STATE RIGHT NOW",
            "STATE IN WORDS",
            "WHAT EVERYONE IS WEARING",
            DramaScenePromptBuilder.SceneHandoffHeading,
            "CONTRACT",
            "STYLE",
            "OUTPUT FORMAT",
        };
        var present = prompt.Sections.Select(section => section.Heading).ToList();
        Assert.Equal(
            present.OrderBy(heading => Array.IndexOf(documented, heading)).ToList(),
            present);
    }

    [Fact]
    public void SceneSystemInstructions_AreSentOnlyAsTheSystemMessage_NotRepeatedInTheUserText()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        Assert.Contains("HARD CONSTRAINT — No same-sex content", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains(prompt.Sections, section => section.Section == DramaPromptSection.System && section.Heading == "SCENE");
        Assert.DoesNotContain("## SCENE", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("HARD CONSTRAINT — No same-sex content", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("This is an exchange, not a narrated tableau", prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Rung3Style_StatesTheActTermsPrecedence_WithoutHidingTheAuthoredRule()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Rung = SeededRung("rung.3"),
        });
        var style = Section(prompt, "STYLE");

        Assert.Contains(DramaPromptBuilder.ActTermsStylePrecedence, style, StringComparison.Ordinal);
        Assert.Contains("no gratuitous graphic anatomy beyond the contract's explicit act terms", style, StringComparison.Ordinal);
        Assert.Contains("avoid graphic anatomical", style, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-607 (session 9aed5daa step 30): the finish beat's rung-5 style names penetration/oral sex/orgasms, which
    /// contradicts the finish contract's no-new-act must-not when the open act is manual. The finish precedence line is
    /// printed for a finish beat and not for an ordinary act beat at the same rung.
    /// </summary>
    [Fact]
    public void FinishBeat_StatesTheFinishPrecedence_AndAnActBeatDoesNot()
    {
        var finish = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Rung = SeededRung("rung.5"),
            Contract = Contract("becky") with { StopCondition = "the finish is on the page and finished" },
        });
        var finishStyle = Section(finish, "STYLE");
        Assert.Contains(DramaScenePromptBuilder.FinishPrecedence, finishStyle, StringComparison.Ordinal);
        Assert.Contains("penetration, oral sex, orgasms", finishStyle, StringComparison.Ordinal);
        Assert.Contains("do not add a penetration", finishStyle, StringComparison.Ordinal);

        var act = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with { Rung = SeededRung("rung.5") });
        Assert.DoesNotContain(DramaScenePromptBuilder.FinishPrecedence, Section(act, "STYLE"), StringComparison.Ordinal);
    }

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
    /// F-003 point 1 (operator ruling 2026-11-29, ARCHITECTURE-V2 Â§25) and D-496 (2026-12-19): the scene render â€” the
    /// ONE writer of Public â€” may know the genesis selection, but only as AUTHORED VOICE and never the preset id. D-496
    /// extends the scene PRESENT from the old notes[0] personality only to every selected layer, under its structural
    /// label, because the old block silently dropped the sexual self.
    /// </summary>
    [Fact]
    public void Build_NamesEachPresentAgentsGenesisLayers_AsAuthoredVoice()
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
        Assert.Contains("Personality: Curious wife: wants to know what the evening could be.", present, StringComparison.Ordinal);
        Assert.Contains("Sexual self: Balanced.", present, StringComparison.Ordinal);
        Assert.DoesNotContain("wife.curious", present, StringComparison.Ordinal);
        Assert.DoesNotContain("sexself.balanced", present, StringComparison.Ordinal);
    }

    /// <summary>An agent with no genesis selection gets no line â€” the block is silent, never invented.</summary>
    [Fact]
    public void Build_WithNoPresetNotes_AddsNoGenesisLine()
    {
        var present = Section(DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup())), "PRESENT");

        Assert.DoesNotContain("Personality (", present, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-124 / D-090 (C3, 2026-12-01): the scene prompt states the husband's current stance, named, in the PRESENT block â€”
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

        Assert.Contains("This is an exchange, not a narrated tableau", prompt.SystemText, StringComparison.Ordinal);
    }

    /// <summary>
    /// PART 2 acceptance (operator measurements on session a227cf3b): a reader could not tell who was in the scene or who
    /// was speaking. The SCENE rules must require an opening clause that establishes who is present and where, and every
    /// line of dialogue must name its speaker in the sentence itself.
    /// </summary>
    [Fact]
    public void Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules()
    {
        var contract = Contract("becky") with
        {
            MustInclude = ["The act: looking too long. Stop at: before either of them speaks."],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with { Contract = contract });

        var scene = Section(prompt, "SCENE");
        Assert.Contains("BEFORE anyone speaks", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("who speaks and what is said back", scene, StringComparison.Ordinal);
        Assert.Contains("no dialogue, no quoted words", scene, StringComparison.Ordinal);
        Assert.Contains("no dialogue is required or wanted", Section(prompt, "STYLE"), StringComparison.Ordinal);
        Assert.Contains("do not write any dialogue or quoted words", Section(prompt, "CONTRACT"), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_RequiresSpeakerAttributionAndAContinuationOpeningClause()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup(), continueFromPreviousPage: true));
        var scene = Section(prompt, "SCENE");

        Assert.Contains(
            "Every line of dialogue names its speaker in the sentence itself",
            scene,
            StringComparison.Ordinal);
        Assert.Contains("never a bare quoted line", scene, StringComparison.Ordinal);
        Assert.Contains("A reader must never have to infer who spoke", scene, StringComparison.Ordinal);
        // D-231 (2026-12-08, session ad34b608): the opening CONTINUES the previous page; it does not re-establish the
        // room/position/clothes. The old "open by establishing" rule was the hard-cut the operator rejected.
        Assert.Contains("CONTINUE AFTER THE LAST MOMENT", scene, StringComparison.Ordinal);
        Assert.Contains("Do not re-establish the room, the people, the position or the clothes", scene, StringComparison.Ordinal);

        // The requirement is restated in the STYLE lines where the voice and heat rules live, so the model does not have
        // to remember the system block.
        var style = Section(prompt, "STYLE");
        Assert.Contains(
            "every line of dialogue names its speaker in the sentence itself",
            style,
            StringComparison.Ordinal);
        Assert.Contains(
            "The previous page's ending has already happened",
            style,
            StringComparison.Ordinal);

        // And in the contract's format lines, beside what the beat must contain.
        var contract = Section(prompt, "CONTRACT");
        Assert.Contains(
            "Format: every line of dialogue names its speaker in the sentence itself",
            contract,
            StringComparison.Ordinal);
        Assert.Contains(
            "the previous page's ending has already happened",
            contract,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// D-231 (2026-12-08, operator): the continuation opening is ONLY for the encounter's sex acts. Every other beat - the
    /// world, the social, the display, the flirt - keeps the establishing opening, where a cold open is the right shape.
    /// </summary>
    [Fact]
    public void Build_ABeatThatIsNotAnEncounterAct_OpensByEstablishing()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        var scene = Section(prompt, "SCENE");
        Assert.Contains(
            "Open the scene by establishing, in one clause, who is present and where they are",
            scene,
            StringComparison.Ordinal);
        Assert.DoesNotContain("CONTINUE FROM THE LAST SENTENCE", scene, StringComparison.Ordinal);

        var style = Section(prompt, "STYLE");
        Assert.Contains("Open the scene by establishing", style, StringComparison.Ordinal);

        var contract = Section(prompt, "CONTRACT");
        Assert.Contains("the scene opens by establishing", contract, StringComparison.Ordinal);
    }

    private static readonly string[] Goals =
    [
        "Make something of a night that will not come again in the same shape.",
        "Let the evening be more than a schedule.",
        "Say yes once more than usual.",
    ];

    /// <summary>
    /// D-499 (operator): the scenario's authored goals and conflicts are designer notes, not writer instruction. The
    /// scene prompt carries the standing situation (Where this is / The place / The span) and never the orientation
    /// blocks, in any section â€” not the system, not the CONTRACT the verifier grades.
    /// </summary>
    [Fact]
    public void Build_DoesNotCarryTheScenariosGoalsOrConflicts_AsOrientationOrContract()
    {
        const string conflict = "The evening is already slipping away from them.";

        var prompt = DramaScenePromptBuilder.Build(Request(Setup(Goals, [conflict])));

        Assert.Contains("Where this is: ", prompt.SystemText, StringComparison.Ordinal);
        Assert.DoesNotContain("What this evening is reaching for", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Pressures in the situation", prompt.Text, StringComparison.Ordinal);
        foreach (var goal in Goals)
        {
            Assert.DoesNotContain(goal, prompt.Text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain(conflict, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithSceneMemory_CarriesThePreviousScene_AndDoesNotRepeatTheRecapSummary()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory("The door clicked shut and the party dropped to a hum.", "She stayed by the window."),
        });

        var memory = MemorySection(prompt);
        Assert.Contains("The door clicked shut and the party dropped to a hum.", memory.Body, StringComparison.Ordinal);
        // D-506: the full previous scene is already the PREVIOUS PAGE context; the recap summary ("In summary: ...")
        // added no new instruction and only repeated the page's events, so it is omitted when the scene is present.
        Assert.DoesNotContain("In summary: She stayed by the window.", memory.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneMemoryHeading, Section(prompt, "SCENE"), StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneHandoffHeading, prompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_SummaryOnlySceneMemory_IsKeptWhenThereIsNoSceneText()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Memory = new SceneMemory(string.Empty, "She stayed by the window."),
        });

        var memory = MemorySection(prompt);
        Assert.Contains("In summary: She stayed by the window.", memory.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-415 (session 266e83dd step 10, operator 2026-12-17): the previous page began "The kiss broke..." and ended in
    /// mutual oral. The writer replayed the opening. The whole previous page is context; only its final paragraph is the
    /// handoff, and that handoff is the last narrative block before the contract, after the older interaction history.
    /// </summary>
    [Fact]
    public void TheContinuationHandoff_IsOnlyTheFinalParagraph_AndIsTheLastBlockBeforeTheContract()
    {
        const string opening = "The kiss broke with a wet sound.";
        const string middle = "The middle of the page.";
        const string ending = "They stayed bent over each other, mouths busy at once, and neither of them slowed.";
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup(), continueFromPreviousPage: true) with
        {
            Memory = new SceneMemory(opening + "\n\n" + middle + "\n\n" + ending, null),
            InteractionHistory = "[beat 8] The kiss held until it broke.",
        });

        var handoff = Section(prompt, DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.Contains(DramaScenePromptBuilder.SceneHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains("Do not repeat, quote or paraphrase it", handoff, StringComparison.Ordinal);
        Assert.Contains("open this page on the next action or sentence after it", handoff, StringComparison.Ordinal);
        Assert.DoesNotContain("Begin this page on the last sentence", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(ending, handoff, StringComparison.Ordinal);
        Assert.DoesNotContain(opening, handoff, StringComparison.Ordinal);
        Assert.DoesNotContain(middle, handoff, StringComparison.Ordinal);
        Assert.Contains(
            "never a repeat, quote or paraphrase of the previous page's closing sentence or paragraph",
            Section(prompt, "SCENE"),
            StringComparison.Ordinal);

        var headings = prompt.Sections.Select(section => section.Heading).ToList();
        var handoffIndex = headings.IndexOf(DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.True(handoffIndex > headings.IndexOf("INTERACTION HISTORY"));
        Assert.Equal(headings.IndexOf("CONTRACT") - 1, handoffIndex);
        Assert.True(handoffIndex < headings.IndexOf("STYLE"));
        Assert.DoesNotContain("continue from this", prompt.Text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// D-419: the previous page's final paragraph can be the concealed watcher's observation (the 3ee657a6 chain: step 9
    /// ends "Ken stood in the gap and watched"). The pair scene's handoff keeps the final moment as time context and puts
    /// the pair's last shared action last, immediately before the contract; the watcher is never made present.
    /// </summary>
    [Fact]
    public void ThePairHandoff_AfterAnAbsentWatcher_AddsThePairActionLast()
    {
        const string pairAction = "Becky rode him close and quick, her hands in his jacket.";
        const string watcherClosing =
            "At the gap in the bamboo Ken stood in the gap and watched, and neither of them looked up.";
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup, continueFromPreviousPage: true) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            Memory = new SceneMemory(pairAction + "\n\n" + watcherClosing, null, ["ken"]),
        });

        var handoff = Section(prompt, DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.Contains(DramaScenePromptBuilder.SceneWatcherHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(pairAction, handoff, StringComparison.Ordinal);
        Assert.Contains(watcherClosing, handoff, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.ScenePairHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.ScenePairContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
        Assert.True(
            handoff.IndexOf(pairAction, StringComparison.Ordinal)
            > handoff.IndexOf(watcherClosing, StringComparison.Ordinal));
    }

    /// <summary>
    /// D-419 harness correction (f57a007b step 10): the previous step carried a watcher, but its final paragraph was the
    /// pair's own action, so there is no watcher-only closing to replace. The normal D-415 literal-last-sentence handoff
    /// stays in force; changing every continuation to "same moment" let the pair scene restart an earlier hand-to-waist.
    /// </summary>
    [Fact]
    public void ThePairHandoff_UsesTheNormalLastSentenceLead_WhenTheFinalParagraphIsThePairsOwn()
    {
        const string pairFinal = "Dean's mouth curved, and he set his glass down while he watched her go.";
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup, continueFromPreviousPage: true) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            Memory = new SceneMemory(pairFinal, null, ["ken"]),
        });

        var handoff = Section(prompt, DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.Contains(DramaScenePromptBuilder.SceneHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(pairFinal, handoff, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ScenePairHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.SceneContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ScenePairContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
    }

    /// <summary>
    /// D-435 (session dc4505d7 step 12): the final paragraph was the pair's own towel action but also named a background
    /// guest; the D-419 absent-cast filter treated that as a watcher closing and appended the earlier towel action as the
    /// anchor, so the next scene restarted the towel. Only an absent WATCHER's paragraph should trigger the pair anchor.
    /// </summary>
    [Fact]
    public void ThePairHandoff_UsesTheNormalLead_WhenThePairFinalAlsoNamesABackgroundGuest()
    {
        const string pairFinal =
            "Dean wiped her face with the towel, and beyond the bamboo Dana laughed and the party went on.";
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
                new CastMember("dana", "Dana", "character.dana", "background", CastControl.Engine, false, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup, continueFromPreviousPage: true) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            Memory = new SceneMemory(pairFinal, null, ["ken"]),
        });

        var handoff = Section(prompt, DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.Contains(DramaScenePromptBuilder.SceneHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(pairFinal, handoff, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ScenePairHandoffLead, handoff, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.SceneContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ScenePairContinuationRule, Section(prompt, "SCENE"), StringComparison.Ordinal);
    }

    /// <summary>
    /// D-419: when the watcher is in the current scene, there is no absent-watcher handoff to special-case; the final
    /// paragraph remains the handoff and no pair-only action block is appended.
    /// </summary>
    [Fact]
    public void ThePairHandoff_IsNotAdded_WhenTheWatcherIsPresent()
    {
        const string watcherClosing = "Ken watched Becky and Dean from the gap in the bamboo.";
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup, continueFromPreviousPage: true) with
        {
            Present =
            [
                new PresentAgent("becky", "Becky", "wife"),
                new PresentAgent("dean", "Dean", "other"),
                new PresentAgent("ken", "Ken", "husband"),
            ],
            Memory = new SceneMemory(watcherClosing, null, ["ken"]),
        });

        var handoff = Section(prompt, DramaScenePromptBuilder.SceneHandoffHeading);
        Assert.Contains(watcherClosing, handoff, StringComparison.Ordinal);
        Assert.Contains(DramaScenePromptBuilder.SceneHandoffLead, handoff, StringComparison.Ordinal);
        Assert.DoesNotContain(DramaScenePromptBuilder.ScenePairHandoffLead, handoff, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-415 (operator 2026-12-17): the shared style directive list also contains character-render language. The shared
    /// SCENE is third-person, writes no interiority, and is bound to the plan's place, so the two conflicting directives
    /// are dropped from its STYLE block. The other style directives and the character prompts' list are untouched.
    /// </summary>
    [Fact]
    public void TheSceneStyle_DropsThePositionOnlyDirectives_FromTheSharedStyle()
    {
        var style = new WritingStyle(
            [
                "Favor atmosphere, tension, and sensory detail over speed.",
                "Stay inside this character's perceptions, thoughts, feelings, and physical sensations. Show, don't tell.",
                "Advance the scene forward. Move between locations, escalate the dynamic â€” drive the story toward its next beat.",
                "Do not defer the act: deliver it plainly.",
            ],
            "third",
            "past",
            []);

        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with { Style = style });
        var body = Section(prompt, "STYLE");

        Assert.Contains("Favor atmosphere, tension, and sensory detail over speed.", body, StringComparison.Ordinal);
        Assert.Contains("Do not defer the act: deliver it plainly.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Stay inside this character's perceptions", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Move between locations", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-416 (operator 2026-12-17): the operator's shorthand for a 2-budget encounter is not prompt language. The STYLE
    /// block renders the qualities as prose (urgent, rushed, frantic, animalistic, passionate, raw) and carries no
    /// negative instruction. The old "Do not write it slow or leisurely" told the model what not to do and was inverted.
    /// </summary>
    [Fact]
    public void TheTwoBudgetEncounterStyle_IsUrgentProse_WithoutTheOperatorsShorthand()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup(), continueFromPreviousPage: true) with
        {
            Brief = EncounterBrief(actBudget: 2),
        });
        var style = Section(prompt, "STYLE");

        Assert.Contains(DramaScenePromptBuilder.QuickUrgencyStyle, style, StringComparison.Ordinal);
        Assert.Contains("urgent, rushed, frantic, animalistic, passionate, raw", style, StringComparison.Ordinal);
        Assert.Contains("with the pressure of time behind every touch", style, StringComparison.Ordinal);
        Assert.DoesNotContain("quickie", prompt.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Do not write it slow", prompt.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("They want each other off", prompt.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("not", DramaScenePromptBuilder.QuickUrgencyStyle, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("never", DramaScenePromptBuilder.QuickUrgencyStyle, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("without", DramaScenePromptBuilder.QuickUrgencyStyle, StringComparison.OrdinalIgnoreCase);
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
        Assert.DoesNotContain("In summary: She stayed by the window.", memory.Body, StringComparison.Ordinal);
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
        Assert.DoesNotContain(DramaScenePromptBuilder.SceneHandoffHeading, prompt.Text, StringComparison.Ordinal);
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

    /// <summary>
    /// D-169 (2026-12-04) / D-496 (2026-12-19): the writer prompt carries the band lexicon for each rendering position's
    /// agent, under its own heading and beside STATE RIGHT NOW. The lines are now the human label, the current band word
    /// and the authored use guide, not the raw state key; the builder prints the composer's lines verbatim, so this pins
    /// the shape without re-parsing the pack.
    /// </summary>
    [Fact]
    public void Build_RendersTheStateInWordsBlock_ForThePositionsAgent()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            DimensionBandNotes = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky:" + Environment.NewLine
                    + "- Need to come - about to break: the pressure for her own release; let it pull her attention, "
                    + "shorten her patience and make her ask for or chase it in what the beat is already doing; show it in "
                    + "her breath, hands and voice, not as a new event.",
            },
        });

        var section = Section(prompt, DramaScenePromptBuilder.StateInWordsHeading);
        Assert.Contains(DramaScenePromptBuilder.DimensionBandPurpose, section, StringComparison.Ordinal);
        Assert.Contains("Becky:", section, StringComparison.Ordinal);
        Assert.Contains("Need to come - about to break", section, StringComparison.Ordinal);
        Assert.Contains("the pressure for her own release", section, StringComparison.Ordinal);
        Assert.DoesNotContain("need.climax", section, StringComparison.Ordinal);
        Assert.DoesNotContain("need.sexual", section, StringComparison.Ordinal);
        Assert.DoesNotContain(section, character => char.IsDigit(character));
    }

    /// <summary>
    /// A caller with no lexicon (a fixture pack, a preview) gets no block: the section is absent, never invented and never
    /// an empty heading. This is what keeps the block's absence honest rather than a fallback.
    /// </summary>
    [Fact]
    public void Build_WithNoDimensionBandNotes_AddsNoStateInWordsBlock()
    {
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));

        Assert.DoesNotContain(
            prompt.Sections,
            section => string.Equals(section.Heading, DramaScenePromptBuilder.StateInWordsHeading, StringComparison.Ordinal));
        Assert.DoesNotContain(DramaScenePromptBuilder.StateInWordsHeading, prompt.Text, StringComparison.Ordinal);
    }

    private static PromptSection MemorySection(ScenePrompt prompt)
        => prompt.Sections.Single(section => string.Equals(
            section.Heading,
            DramaScenePromptBuilder.SceneMemoryHeading,
            StringComparison.Ordinal));

    /// <summary>
    /// D-239 (2026-12-08): a place that authors a room graph prints it in the PLACE block, in the writer's language, so
    /// the prose can stage the plausible facade instead of inventing the furniture. A place with no graph prints nothing
    /// extra (the pre-existing scenes are unchanged).
    /// </summary>
    [Fact]
    public void ThePlaceBlockCarriesTheRoomGraph_WhenThePlaceAuthorsOne()
    {
        var setup = DramaFixtures.Setup();
        var living = setup.Locations.Single(location => location.Id == DramaFixtures.LivingRoom);
        var withGraph = setup with
        {
            Locations = setup.Locations
                .Select(location => location.Id == living.Id
                    ? living with
                    {
                        CoverZones =
                        [
                            new CoverZone(
                                "living-room.dining-table",
                                "the long dining table",
                                "table",
                                "waist",
                                "opaque",
                                "fixed",
                                ["lap", "lower-body"],
                                "along the front wall"),
                        ],
                        Vantages =
                        [
                            new Vantage(
                                "living-room.hearth-couch",
                                "the long couch at the hearth",
                                "seat",
                                "seated",
                                ["husband"],
                                "the fire and the open floor",
                                "the west side of the room"),
                        ],
                        Sightlines =
                        [
                            new Sightline(
                                "living-room.hearth-couch->dining-table",
                                "living-room.hearth-couch",
                                "living-room.dining-table",
                                ["living-room.dining-table"],
                                "partial",
                                "faces and hands above the table; the lap hidden",
                                "Seated eye about four feet."),
                        ],
                    }
                    : location)
                .ToList(),
        };

        var place = Section(DramaScenePromptBuilder.Build(Request(withGraph)), "PLACE");

        Assert.Contains("THE ROOM FROM HERE", place, StringComparison.Ordinal);
        Assert.Contains("Cover: the long dining table", place, StringComparison.Ordinal);
        Assert.Contains("the long couch at the hearth", place, StringComparison.Ordinal);
        Assert.Contains("faces and hands above the table", place, StringComparison.Ordinal);

        var invalidSetup = withGraph with
        {
            Locations = withGraph.Locations
                .Select(location => location.Id == living.Id
                    ? location with
                    {
                        Sightlines =
                        [
                            location.Sightlines![0] with { To = "living-room.missing-zone" },
                        ],
                    }
                    : location)
                .ToList(),
        };
        var error = Assert.Throws<DramaConfigurationException>(
            () => DramaScenePromptBuilder.Build(Request(invalidSetup)));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("Place='living-room'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Endpoint='to' ('living-room.missing-zone')", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_RendersTheBandsTheInstructionsAndTheAudibility()
    {
        // D-437: the beat's per-speaker concept bands, the shared answer-and-Line-Once instruction, and the
        // room-physics audibility line. The section never mentions the watcher: the shared scene stays watcher-blind.
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(1, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("Becky speaks now", section, StringComparison.Ordinal);
        Assert.Contains("sparse", section, StringComparison.Ordinal);
        Assert.Contains("LINE-ONCE", section, StringComparison.Ordinal);
        Assert.Contains("the other answers", section, StringComparison.Ordinal);
        Assert.Contains("Their voices stay between them", section, StringComparison.Ordinal);
        Assert.DoesNotContain("watcher", section, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheSpeechSection_ElaboratesTheAxesAndMakesClaimASpokenRequirement()
    {
        // D-494 / D-512: the operator's line was incoherent and the axis was the wrong one. The prompt now states each
        // axis as a behavior, names the people, and requires the Claim comparison aloud.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(5, 1, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("V5 - unrestrained", section, StringComparison.Ordinal);
        Assert.Contains("X1 - suggestive, indirect", section, StringComparison.Ordinal);
        Assert.Contains("Cock adoration (Claim, active)", section, StringComparison.Ordinal);
        Assert.Contains("verbally adores Dean's cock", section, StringComparison.Ordinal);
        Assert.Contains("uses it against Ken", section, StringComparison.Ordinal);
        Assert.Contains("aloud to Dean", section, StringComparison.Ordinal);
        Assert.Contains("not only in her private thoughts", section, StringComparison.Ordinal);
        Assert.Contains("The axes combine without overriding each other", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_GivesTheOtherManHisHusbandReferenceAxis_AndNotTheWife()
    {
        // D-525: the other man's husband-reference allowance is a fourth, independent bullet for him only; the wife's
        // husband reference stays her cock-adoration Claim instruction and she gets no separate husband-reference bullet.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(5, 1, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(4, 2, SpeechAdoration.Adore, true, SpeechHusbandReference.Claim, true),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("Husband reference (Claim, active)", section, StringComparison.Ordinal);
        Assert.Contains("ranks himself above Ken", section, StringComparison.Ordinal);
        Assert.Contains("claims she wants or chooses him over Ken", section, StringComparison.Ordinal);
        Assert.Contains("aloud to Becky", section, StringComparison.Ordinal);
        Assert.Equal(1, section.Split("Husband reference (", StringSplitOptions.None).Length - 1);
        Assert.Contains("Cock adoration (Claim, active)", section, StringComparison.Ordinal);
        Assert.Contains("Pussy adoration (Adore, active)", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_CarriesEveryIndividualSpeechSettingIntoThePrompt()
    {
        // D-525 validation: every V/X band, every adoration band the role may carry, and every other-man husband-reference
        // band must reach the actual scene SPEECH section with its own instruction (not only SpeechBands.Line).
        for (var band = 0; band <= 5; band++)
        {
            var section = SpeechSectionFor(
                "becky", "Becky", "wife",
                new SpeechBeat(band, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false));
            Assert.Contains($"V{band} - ", section, StringComparison.Ordinal);
            Assert.Contains(SpeechBands.VocalWord(band), section, StringComparison.Ordinal);
        }

        for (var band = 0; band <= 3; band++)
        {
            var section = SpeechSectionFor(
                "becky", "Becky", "wife",
                new SpeechBeat(0, band, SpeechAdoration.None, false, SpeechHusbandReference.None, false));
            Assert.Contains($"X{band} - ", section, StringComparison.Ordinal);
            Assert.Contains(SpeechBands.ExplicitWord(band), section, StringComparison.Ordinal);
        }

        (SpeechAdoration Band, string Phrase)[] wifeAdoration =
        [
            (SpeechAdoration.None, "no cock adoration this beat"),
            (SpeechAdoration.Praise, "brief, plain positive remark about Dean's cock"),
            (SpeechAdoration.Adore, "verbally adores Dean's cock"),
            (SpeechAdoration.Compare, "compares it to Ken's cock"),
            (SpeechAdoration.Claim, "uses it against Ken"),
        ];
        foreach (var (band, phrase) in wifeAdoration)
        {
            var permitted = band != SpeechAdoration.None;
            var section = SpeechSectionFor(
                "becky", "Becky", "wife",
                new SpeechBeat(3, 0, band, permitted, SpeechHusbandReference.None, false));
            Assert.Contains($"Cock adoration ({band}, {(permitted ? "active" : "inactive")})", section, StringComparison.Ordinal);
            Assert.Contains(phrase, section, StringComparison.Ordinal);
            Assert.DoesNotContain("Husband reference (", section, StringComparison.Ordinal);
        }

        (SpeechAdoration Band, string Phrase)[] maleAdoration =
        [
            (SpeechAdoration.None, "no pussy adoration this beat"),
            (SpeechAdoration.Praise, "brief, plain positive remark about Becky's pussy"),
            (SpeechAdoration.Adore, "verbally adores Becky's pussy"),
        ];
        foreach (var role in new[] { ("dean", "Dean", "other"), ("ken", "Ken", "husband") })
        {
            foreach (var (band, phrase) in maleAdoration)
            {
                var permitted = band != SpeechAdoration.None;
                var section = SpeechSectionFor(
                    role.Item1, role.Item2, role.Item3,
                    new SpeechBeat(3, 0, band, permitted, SpeechHusbandReference.None, false));
                Assert.Contains($"Pussy adoration ({band}, {(permitted ? "active" : "inactive")})", section, StringComparison.Ordinal);
                Assert.Contains(phrase, section, StringComparison.Ordinal);
                if (role.Item3 == "husband")
                {
                    Assert.DoesNotContain("Husband reference (", section, StringComparison.Ordinal);
                }
            }
        }

        (SpeechHusbandReference Band, string Phrase)[] husbandReference =
        [
            (SpeechHusbandReference.None, "no husband reference this beat"),
            (SpeechHusbandReference.Mention, "passing fact"),
            (SpeechHusbandReference.Compare, "explicitly compares himself to Ken"),
            (SpeechHusbandReference.Claim, "uses it against him"),
        ];
        foreach (var (band, phrase) in husbandReference)
        {
            var permitted = band != SpeechHusbandReference.None;
            var section = SpeechSectionFor(
                "dean", "Dean", "other",
                new SpeechBeat(3, 0, SpeechAdoration.None, false, band, permitted));
            Assert.Contains($"Husband reference ({band}, {(permitted ? "active" : "inactive")})", section, StringComparison.Ordinal);
            Assert.Contains(phrase, section, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheSpeechSection_FacadeRulesPrintOnce_AndTheCompositionRuleOnlyForOrdinarySpeakers()
    {
        // D-568 Step 8: a mixed facade+ordinary section prints the facade rules exactly once and the ordinary
        // composition rule only because an ordinary speaker is present; the facade speaker's own block carries
        // no adoration bullet that could contradict the facade rules.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(3, 1, SpeechAdoration.Compare, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["dean"] = new SpeechBeat(2, 2, SpeechAdoration.Adore, true, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Equal(1, section.Split("Facade voice rules for this beat", StringSplitOptions.None).Length - 1);
        Assert.Equal(1, section.Split("The axes combine without overriding each other", StringSplitOptions.None).Length - 1);
        Assert.Contains("Becky speaks now under the facade", section, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now:", section, StringComparison.Ordinal);
        // The facade speaker's copied-but-inactive adoration allowance never renders as a bullet.
        Assert.DoesNotContain("Cock adoration (Compare", section, StringComparison.Ordinal);
        // The ordinary speaker keeps his own adoration bullet.
        Assert.Contains("Pussy adoration (Adore, active)", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_AWordlessFacadeSpeaker_ContributesNoConversationToTheAudibility()
    {
        // A V0 facade speaker stays wordless: the facade audibility line is the quiet physics line with no
        // conversation claim appended.
        var section = SpeechSectionFor(
            "becky", "Becky", "wife",
            new SpeechBeat(0, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                FacadeVoice: true, Whisper: 0, WhisperExplicit: 0, NonSpokenIntensity: 2));

        Assert.Contains("Facade speakers — room audibility:", section, StringComparison.Ordinal);
        Assert.Contains("Their voices stay between them", section, StringComparison.Ordinal);
        Assert.DoesNotContain("The ordinary conversation carries", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_MixedFacadeAndOrdinarySpeakers_GetTheirOwnAudibilityLines()
    {
        // The facade group and the ordinary group each get their own room-audibility line; the facade line
        // carries the under-the-cover clause, the ordinary line does not.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(3, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["dean"] = new SpeechBeat(5, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("Facade speakers — room audibility:", section, StringComparison.Ordinal);
        Assert.Contains("Ordinary speakers — room audibility:", section, StringComparison.Ordinal);
        var facadeLine = section.Split("Facade speakers — room audibility: ")[1]
            .Split(Environment.NewLine)[0];
        Assert.Contains("The ordinary conversation carries at this room-physics level", facadeLine, StringComparison.Ordinal);
        var ordinaryLine = section.Split("Ordinary speakers — room audibility: ")[1]
            .Split(Environment.NewLine)[0];
        Assert.Contains("They are loud", ordinaryLine, StringComparison.Ordinal);
        Assert.DoesNotContain("do not carry", ordinaryLine, StringComparison.Ordinal);
    }

    private static string SpeechSectionFor(string agentId, string displayName, string role, SpeechBeat beat)
    {
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present = [new PresentAgent(agentId, displayName, role)],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal) { [agentId] = beat },
        });
        return Section(prompt, "SPEECH");
    }

    [Fact]
    public void TheWifeKnowledgeBlock_IsRenderedForTheSharedSceneWriter()
    {
        // D-494: the shared scene writer gets what Becky knows of both men, for her spoken comparison; it is distinct
        // from the narrator's CHARACTERS reference.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            WifeCharacterKnowledge = "Dean (other): a long, thick cock\nKen (husband): endowment length Below average length",
        });

        var section = Section(prompt, "WHAT BECKY KNOWS OF THE TWO MEN");
        Assert.Contains("Dean (other): a long, thick cock", section, StringComparison.Ordinal);
        Assert.Contains("Ken (husband): endowment length Below average length", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_FitsTheSpeechBudget_WithBothSpeakers()
    {
        // D-494: the real beat has the wife and the other man speaking. The rewritten instructions must fit
        // EngineSettings.sectionBudgets.speech (raised to 4000 in pack 1.9.167, still 4000 in 1.9.168) or the scene prompt fails DRAMA-BUD-001.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present = [new PresentAgent("becky", "Becky", "wife"), new PresentAgent("dean", "Dean", "other")],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(5, 1, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(3, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("verbally adores Dean's cock", section, StringComparison.Ordinal);
        Assert.Contains("no pussy adoration this beat", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_FitsTheSpeechBudget_WithTheOtherMansHusbandReferenceActive()
    {
        // D-525: the fourth bullet adds the largest text to the other man's line; the full wife + other man + husband
        // section must still fit EngineSettings.sectionBudgets.speech (4000), or the scene prompt fails DRAMA-BUD-001.
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present =
            [
                new PresentAgent("becky", "Becky", "wife"),
                new PresentAgent("dean", "Dean", "other"),
                new PresentAgent("ken", "Ken", "husband"),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(5, 1, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(5, 3, SpeechAdoration.Adore, true, SpeechHusbandReference.Claim, true),
                ["ken"] = new SpeechBeat(1, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("Husband reference (Claim, active)", section, StringComparison.Ordinal);
        Assert.True(section.Length <= 4000, $"speech section is {section.Length} characters, over the 4000 budget.");
    }

    [Fact]
    public void TheSpeechSection_FitsTheSpeechBudget_WithTheHusbandInTheRoom()
    {
        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "character.becky", "wife", CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "character.dean", "other", CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "character.ken", "husband", CastControl.Engine, true, []),
            ],
        };
        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Present =
            [
                new PresentAgent("becky", "Becky", "wife"),
                new PresentAgent("dean", "Dean", "other"),
                new PresentAgent("ken", "Ken", "husband"),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(5, 1, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(3, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
                ["ken"] = new SpeechBeat(1, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, "SPEECH");
        Assert.Contains("Pussy adoration (None, inactive)", section, StringComparison.Ordinal);
        Assert.Contains("no pussy adoration this beat", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpeechSection_ThreeAndFourSpeakers_FitInsideConfiguredSpeechBudget()
    {
        var engine = LoadShippedEngineSettings();
        Assert.Equal(4000, engine.SectionBudgets.Speech);

        var setupThree = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("sam", "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            ],
        };

        var threeSpeakerPrompt = DramaScenePromptBuilder.Build(Request(setupThree) with
        {
            Settings = engine,
            Present =
            [
                new PresentAgent("becky", "Becky", DramaRoles.Wife),
                new PresentAgent("dean", "Dean", DramaRoles.Other),
                new PresentAgent("sam", "Sam", DramaRoles.Other),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.Claim, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(4, 2, SpeechAdoration.Adore, true, SpeechHusbandReference.Compare, true),
                ["sam"] = new SpeechBeat(3, 1, SpeechAdoration.Praise, true, SpeechHusbandReference.Mention, true),
            },
        });
        var threeSection = Section(threeSpeakerPrompt, DramaScenePromptBuilder.SpeechHeading);
        Assert.Contains("Becky speaks now:", threeSection, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now:", threeSection, StringComparison.Ordinal);
        Assert.Contains("Sam speaks now:", threeSection, StringComparison.Ordinal);
        Assert.True(threeSection.Length <= engine.SectionBudgets.Speech,
            $"3-speaker speech section is {threeSection.Length} chars, over budget {engine.SectionBudgets.Speech}.");

        var fourSpeakerPrompt = DramaScenePromptBuilder.Build(Request(setupThree) with
        {
            Settings = engine,
            Present =
            [
                new PresentAgent("becky", "Becky", DramaRoles.Wife),
                new PresentAgent("dean", "Dean", DramaRoles.Other),
                new PresentAgent("sam", "Sam", DramaRoles.Other),
                new PresentAgent("ken", "Ken", DramaRoles.Husband),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.Compare, true, SpeechHusbandReference.None, false),
                ["dean"] = new SpeechBeat(3, 2, SpeechAdoration.Praise, true, SpeechHusbandReference.Mention, true),
                ["sam"] = new SpeechBeat(3, 1, SpeechAdoration.Praise, true, SpeechHusbandReference.None, false),
                ["ken"] = new SpeechBeat(2, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });
        var fourSection = Section(fourSpeakerPrompt, DramaScenePromptBuilder.SpeechHeading);
        Assert.Contains("Becky speaks now:", fourSection, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now:", fourSection, StringComparison.Ordinal);
        Assert.Contains("Sam speaks now:", fourSection, StringComparison.Ordinal);
        Assert.Contains("Ken speaks now:", fourSection, StringComparison.Ordinal);
        Assert.True(fourSection.Length <= engine.SectionBudgets.Speech,
            $"4-speaker speech section is {fourSection.Length} chars, over budget {engine.SectionBudgets.Speech}.");
    }

    [Fact]
    public void TheSpeechSection_FacadeSection_FitsInsideConfiguredSpeechBudget()
    {
        // D-568 Step 8: the facade common rules (FacadeRules) print once and the per-speaker FacadeLines replace the
        // ordinary bullets; the worst case is wife + two men + a participating husband ALL under the facade, and the
        // section must still fit EngineSettings.sectionBudgets.speech (4000), or the scene prompt fails DRAMA-BUD-001.
        var engine = LoadShippedEngineSettings();
        Assert.Equal(4000, engine.SectionBudgets.Speech);

        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("sam", "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Settings = engine,
            Present =
            [
                new PresentAgent("becky", "Becky", DramaRoles.Wife),
                new PresentAgent("dean", "Dean", DramaRoles.Other),
                new PresentAgent("sam", "Sam", DramaRoles.Other),
                new PresentAgent("ken", "Ken", DramaRoles.Husband),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 2, NonSpokenIntensity: 2),
                ["dean"] = new SpeechBeat(3, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["sam"] = new SpeechBeat(2, 1, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 1, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["ken"] = new SpeechBeat(1, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 1, WhisperExplicit: 0, NonSpokenIntensity: 2),
            },
        });

        var section = Section(prompt, DramaScenePromptBuilder.SpeechHeading);
        Assert.Contains("Becky speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains("Sam speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains("Ken speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.FacadeRules(2), section, StringComparison.Ordinal);
        Assert.True(section.Length <= engine.SectionBudgets.Speech,
            $"4-speaker facade speech section is {section.Length} chars, over budget {engine.SectionBudgets.Speech}.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void TheSpeechSection_MixedFacadeAndOrdinaryHusband_FitsInsideConfiguredSpeechBudget(int husbandVocal)
    {
        // Session e686b98e step 6 (DRAMA-BUD-001, 4101/4000): the wife and the other man speak under the facade while the
        // outsider husband is an ordinary V0/V1 speaker. The ordinary composition rule covers independent V/X,
        // adoration and husband-reference axes; with the husband carrying no content allowance it is dead weight, so a
        // mixed section must not print it and must fit sectionBudgets.speech.
        var engine = LoadShippedEngineSettings();
        Assert.Equal(4000, engine.SectionBudgets.Speech);

        var setup = DramaFixtures.Setup() with
        {
            Cast =
            [
                new CastMember("becky", "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
                new CastMember("dean", "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
                new CastMember("ken", "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            ],
        };

        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Settings = engine,
            Present =
            [
                new PresentAgent("becky", "Becky", DramaRoles.Wife),
                new PresentAgent("dean", "Dean", DramaRoles.Other),
                new PresentAgent("ken", "Ken", DramaRoles.Husband),
            ],
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(2, 0, SpeechAdoration.Compare, false, SpeechHusbandReference.None, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["dean"] = new SpeechBeat(1, 0, SpeechAdoration.Adore, false, SpeechHusbandReference.Compare, false,
                    FacadeVoice: true, Whisper: 2, WhisperExplicit: 1, NonSpokenIntensity: 2),
                ["ken"] = new SpeechBeat(husbandVocal, 0, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });

        var section = Section(prompt, DramaScenePromptBuilder.SpeechHeading);
        Assert.Contains("Becky speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now under the facade:", section, StringComparison.Ordinal);
        Assert.Contains("Ken speaks now:", section, StringComparison.Ordinal);
        Assert.Contains(SpeechBands.FacadeRules(2), section, StringComparison.Ordinal);
        Assert.DoesNotContain("The axes combine without overriding each other", section, StringComparison.Ordinal);
        Assert.True(section.Length <= engine.SectionBudgets.Speech,
            $"mixed 3-speaker speech section (husband V{husbandVocal}) is {section.Length} chars, over budget "
            + $"{engine.SectionBudgets.Speech}.");
    }

    [Fact]
    public void TheSpeechSection_JoinerGetsCommittedSpeechModeOnJoin_AndRendersOnNextBeat()
    {
        const string wife = "becky";
        const string dean = "dean";
        const string sam = "sam";
        const string husband = "ken";
        const string den = "guest-room";
        const string livingRoom = DramaFixtures.LivingRoom;

        var engine = LoadShippedEngineSettings();
        var baseSetup = DramaFixtures.Setup();
        var locations = baseSetup.Locations;
        var cast = new List<CastMember>
        {
            new(wife, "Becky", "char.becky", DramaRoles.Wife, CastControl.Engine, true, []),
            new(husband, "Ken", "char.party-husband", DramaRoles.Husband, CastControl.Engine, true, []),
            new(dean, "Dean", "char.dean", DramaRoles.Other, CastControl.Engine, true, []),
            new(sam, "Sam", "char.sam", DramaRoles.Other, CastControl.Engine, true, []),
        };
        var setup = baseSetup with { Cast = cast, MaxOtherMen = 3 };
        var prologue = DramaFixtures.MakeStorylet("prologue", roles: []);
        var catalog = new DramaStepCatalog(
            engine,
            setup,
            DramaFixtures.Timeframe(),
            new WritingStyle(["keep the prose tactile"], "third", "past", []),
            new VerifierPolicy(1, new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal),
                new DeterministicVerifierSettings(20, true, true)),
            [], [], [], [], [], [], [], [],
            new Dictionary<string, TempoBounds>(StringComparer.Ordinal),
            DramaFixtures.PacingBudgets().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal),
            ActSituationTable.From(DramaFixtures.ActSituations().ToDictionary(pair => pair.Id, pair => pair.Payload, StringComparer.Ordinal)),
            DramaFixtures.BudgetPolicyTable(),
            [],
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            DramaFixtures.DimensionBands(),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            locations.ToDictionary(loc => loc.Id, loc => loc.Privacy, StringComparer.Ordinal),
            new Prologue("prologue", prologue, livingRoom, [], [], new Dictionary<string, string>(StringComparer.Ordinal)),
            LocationMap.From(locations),
            CharacterDefinitions: new Dictionary<string, CharacterDefinition>(StringComparer.Ordinal)
            {
                ["char.becky"] = LoadCharacterDefinition("char.becky"),
                ["char.party-husband"] = LoadCharacterDefinition("char.party-husband"),
                ["char.dean"] = LoadCharacterDefinition("char.dean"),
                ["char.sam"] = LoadCharacterDefinition("char.sam"),
            });

        var encounterId = EncounterId.ForOpening(1, 1);
        var openFrame = EncounterFrameResolver.Resolve(
                catalog.ActBudgetPolicies,
                ActSituationKind.Private,
                encounterNumber: 1,
                sceneNumber: 1,
                openSceneLocationId: den,
                currentLocationId: den) with
        {
            EncounterId = encounterId,
            MaterialChangeSeq = 0,
            Axes = new EncounterAxes(
                EncounterSetting.Private,
                EncounterExposure.None,
                EncounterHusbandRole.Absent,
                EncounterTime.Some,
                EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext = $"{den}|{wife};{dean}",
            FinishPolicy = EncounterFinishPolicy.AllActiveMenMustFinish,
            AllowPartialDepartureContinuation = true,
            Disposition = EncounterDisposition.Active,
        };
        var openState = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(wife, DramaRoles.Wife, location: den, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent(dean, DramaRoles.Other, location: den, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
                DramaFixtures.Agent(sam, DramaRoles.Other, location: den, characterDefinitionId: "char.sam") with { DisplayName = "Sam" },
                DramaFixtures.Agent(husband, DramaRoles.Husband, location: livingRoom, characterDefinitionId: "char.party-husband") with { DisplayName = "Ken" },
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 100,
                    ("a", wife), ("b", dean), ("loc", den), ("scene", 1m), ("encounter", encounterId.Value),
                    ("participants", $"{wife};{dean}")) with { StepIndex = 1 },
                EncounterFrame.ToFact("frame-0", openFrame, 1m, StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact(
                    "speech-becky",
                    new SpeechMode(1, wife, 3, 1, SpeechAdoration.Praise, SpeechHusbandReference.None, 0.2m, 0.3m, encounterId),
                    StateCommitter.Provenance, 100, 1),
                SpeechMode.ToFact(
                    "speech-dean",
                    new SpeechMode(1, dean, 3, 2, SpeechAdoration.Adore, SpeechHusbandReference.Mention, 0.4m, 0.5m, encounterId),
                    StateCommitter.Provenance, 100, 1),
            ],
            stepIndex: 1);

        var joinDecision = new AdvanceResponseDecision(
            StoryletId: "join.sam",
            Kind: AdvanceResponse.Join,
            InitiatorAgentId: wife,
            InitiatorRole: DramaRoles.Wife,
            TargetAgentId: sam,
            TargetRole: DramaRoles.Other,
            Verdict: AdvanceResponse.Accept,
            Willingness: 0.9m,
            AppointmentMinute: null,
            MustInclude: [],
            MustNot: [],
            Effects: []);
        var speechPins = new Dictionary<string, DramaStepOrchestrator.SpeechSessionPin>(StringComparer.Ordinal)
        {
            [wife] = new(catalog.CharacterDefinitions!["char.becky"].SpeechProfile, null, null, null, null),
            [dean] = new(catalog.CharacterDefinitions["char.dean"].SpeechProfile, null, null, null, null),
            [sam] = new(catalog.CharacterDefinitions["char.sam"].SpeechProfile, null, null, null, null),
        };
        var pendingJoinModes = DramaStepOrchestrator.PendingJoinSpeechModes(
            catalog,
            openState,
            encounterId,
            sceneNumber: 1,
            joinDecision,
            seed: 42UL,
            speechPins);
        Assert.NotNull(pendingJoinModes);
        Assert.Equal(sam, Assert.Single(pendingJoinModes!).AgentId);

        var joinedFact = DramaFixtures.MakeFact(
            "joined-sam",
            ActiveEncounterRegistry.JoinedFactType,
            105,
            ("encounter", encounterId.Value),
            ("scene", 1m),
            ("agent", sam),
            ("by", wife),
            ("path", "wife-invites")) with { StepIndex = 2 };
        var nextFactId = 0;
        var boundary = SceneBoundary.Apply(new SceneBoundaryRequest(
            openState.Facts,
            [joinedFact],
            new Dictionary<string, string?>(StringComparer.Ordinal) { [wife] = den, [dean] = den, [sam] = den, [husband] = livingRoom },
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { [DramaRoles.Wife] = wife, [DramaRoles.Other] = sam },
            SatietyExpression: null,
            SatietyView: null,
            EndsEncounter: false,
            StepIndex: 2,
            ClockMinute: 105,
            NextFactId: () => $"join-b-{++nextFactId}",
            SceneLocationId: den,
            PendingSpeechModes: pendingJoinModes,
            MaterialChangeFrames: new Dictionary<string, IReadOnlyList<EncounterFrame>>(StringComparer.Ordinal)
            {
                [encounterId.Value] = [openFrame with { MaterialChangeSeq = 1, MaterialContext = $"{den}|{wife};{dean};{sam}" }],
            },
            EncounterId: encounterId,
            AgentRuntimes: openState.Agents,
            MaxOtherMen: 3));

        var postJoinState = openState with
        {
            StepIndex = 2,
            Facts = [.. openState.Facts, .. boundary.StepFacts, .. boundary.NewFacts],
        };
        Assert.NotNull(SpeechMode.LatestFor(postJoinState.Facts, encounterId, sam));

        var nextStorylet = DramaFixtures.MakeStorylet(
            "act.shared.next",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("other2", order: 2)]);
        var nextBands = DramaStepOrchestrator.SpeechBandsFor(
            catalog,
            postJoinState,
            nextStorylet.Payload,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [DramaRoles.Wife] = wife,
                [DramaRoles.Other] = dean,
                ["other2"] = sam,
            },
            new EncounterIdentity(1, true, 1),
            pendingModes: null,
            speechPins,
            SeededRung("rung.3"),
            isFinish: false,
            encounterId: encounterId,
            isOpening: false);
        Assert.NotNull(nextBands);
        Assert.True(nextBands!.ContainsKey(sam));

        var prompt = DramaScenePromptBuilder.Build(Request(setup) with
        {
            Settings = engine,
            LocationId = den,
            Present =
            [
                new PresentAgent(wife, "Becky", DramaRoles.Wife),
                new PresentAgent(dean, "Dean", DramaRoles.Other),
                new PresentAgent(sam, "Sam", DramaRoles.Other),
            ],
            Voices = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [wife] = "warm",
                [dean] = "confident",
                [sam] = "friendly",
            },
            SpeechBands = nextBands,
        });
        var section = Section(prompt, DramaScenePromptBuilder.SpeechHeading);
        Assert.Contains("Becky speaks now:", section, StringComparison.Ordinal);
        Assert.Contains("Dean speaks now:", section, StringComparison.Ordinal);
        Assert.Contains("Sam speaks now:", section, StringComparison.Ordinal);
        Assert.True(section.Length <= engine.SectionBudgets.Speech,
            $"Post-join 3-speaker speech section is {section.Length} chars, over budget {engine.SectionBudgets.Speech}.");
    }

    private static CharacterDefinition LoadCharacterDefinition(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterDefinition", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterDefinition>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static EngineSettings LoadShippedEngineSettings()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EngineSettings", "engine.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    [Fact]
    public void TheSpeechSection_IsAbsentWithoutBands_AndAbsentOnASilentBeat()
    {
        // Documented absence with no bands; and a beat whose stop clause forbids speech is owned by the silent rules ï¿½
        // the D-371 lesson: the prompt must never carry "speak" and "no dialogue" at once.
        var withoutBands = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()));
        Assert.DoesNotContain("## SPEECH", withoutBands.Text, StringComparison.Ordinal);

        var silent = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Contract = Contract("becky") with { StopCondition = "Stop at: before either of them speaks" },
            SpeechBands = new SortedDictionary<string, SpeechBeat>(StringComparer.Ordinal)
            {
                ["becky"] = new SpeechBeat(4, 2, SpeechAdoration.None, false, SpeechHusbandReference.None, false),
            },
        });
        Assert.DoesNotContain("## SPEECH", silent.Text, StringComparison.Ordinal);
    }

    private static string Section(ScenePrompt prompt, string heading)
        => prompt.Sections.Single(section => string.Equals(section.Heading, heading, StringComparison.Ordinal)).Body;

    private static ScenePromptRequest Request(ScenarioSetup setup, bool continueFromPreviousPage = false)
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
            300,
            ContinueFromPreviousPage: continueFromPreviousPage);

    /// <summary>A scene brief with a fixed encounter act budget, for the D-415 urgency style test.</summary>
    private static SceneBrief EncounterBrief(int actBudget)
    {
        var setup = DramaFixtures.Setup();
        var place = setup.Locations[0];
        var environment = setup.Environments![0];
        var pacing = DramaFixtures.PacingBudgets().First(budget => budget.Id == "pacing.normal").Payload;
        var situation = new ActSituation(ActSituationKind.Facade, actBudget, true, 0);
        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            pacing,
            [],
            ["becky", "dean"],
            [],
            HasOpenScene: true,
            SceneNumber: 1,
            BeatsCommittedInScene: 1,
            Rung: 3,
            CoverKind: null,
            PairConcealed: false,
            Situation: situation,
            FinishMoves:
            [
                new FinishMove("finish-locations", "On Thighs", ["manual", "grinding"], "nothing", 1, false, "him", null, null),
            ],
            EncounterActBudget: actBudget,
            EncounterSituation: situation));
    }

    [Fact]
    public void TheSceneWardrobe_PrintsTheGarmentsAuthoredDescription()
    {
        // D-348 (2026-12-13, session ce96016a step 1): the page said "the evening dress was a deep green" while the
        // wardrobe recorded a semi-formal BLACK dress - the position prompt printed the description and the scene prompt
        // withheld it, so the writer had no colour and invented one, and the check failed it for the invention.
        var prompt = DramaScenePromptBuilder.Build(Request(DramaFixtures.Setup()) with
        {
            Wardrobe = new SortedDictionary<string, IReadOnlyList<WornGarment>>(StringComparer.Ordinal)
            {
                ["becky"] =
                [
                    new WornGarment(
                        "becky",
                        "dress",
                        "Evening Dress",
                        null,
                        GarmentWearState.Worn,
                        null,
                        1,
                        null,
                        "a semi-formal black dress"),
                ],
            },
        });

        Assert.Contains("a semi-formal black dress", Section(prompt, "WHAT EVERYONE IS WEARING"), StringComparison.Ordinal);
    }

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
            new SectionBudgets(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 4000),
            new ChannelFormat("public", "covert", "private"),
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
        // D-418: the rung is a binding required style contract, and the scene STYLE now carries the rung's own rules
        // of thumb (the position prompts already did).
        Assert.Contains("RESOLVED INTENSITY — REQUIRED FOR THIS TURN", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("is the floor, not a ceiling", prompt.SystemText, StringComparison.Ordinal);
        Assert.Contains("Rules of thumb:", prompt.Text, StringComparison.Ordinal);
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
