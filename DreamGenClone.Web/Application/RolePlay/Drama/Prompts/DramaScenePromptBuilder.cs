using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// One scene render's inputs. The director's contract, the place, the people in it, how to write — and, after the first
/// rendered step, the most recent committed prose (<see cref="SceneMemory"/>), so the scene writer continues the story
/// instead of opening it cold. The scene is still not any one character's perception, so it carries no <see cref="ActorView"/>.
/// </summary>
public sealed record ScenePromptRequest(
    BeatContract Contract,
    ScenarioSetup Setup,
    string LocationId,
    IReadOnlyList<PresentAgent> Present,
    IReadOnlyDictionary<string, string> Voices,
    EngineSettings Settings,
    WritingStyle Style,
    IntensityRung Rung,
    Prologue? Prologue,
    TimeframeProfile Timeframe,
    int ClockMinute,
    SceneMemory? Memory = null,
    bool IsClosing = false,
    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN E.5): the scene brief. The SCENE FRAME section is rendered from it between ANCHOR and
    /// PRESENT. Null for a caller that builds a scene prompt without a frame (tests, the pre-frame path); the section is
    /// then absent rather than invented.
    /// </summary>
    SceneBrief? Brief = null,
    /// <summary>
    /// B-193 section 8.2: agent id to its selected-preset lines, from the accepted genesis seed and the pinned
    /// <c>CharacterPreset</c> entries. The prologue's "who they are" block renders the selected preset and its
    /// description instead of the catalogue menu of candidates; a caller with no genesis seed (tests) leaves it null and
    /// the block keeps the candidate menu. F-003 point 1 (operator ruling, §25): a non-prologue scene names each present
    /// agent's PERSONALITY after the cast list, in the same authored voice ("Ken: Curious observer: …") — the one writer
    /// of Public must know who was cast, and only as prose, never the preset id or a number.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>>? PresetNotes = null,
    /// <summary>
    /// D-064 part 5 (2026-11-26): agent id to that agent's state in WORDS, already NAMED and voiced by AffectMood (D-137).
    /// The prompt carried no affect at all before this, so the prose could not reflect a state that parts 1-4 made move; a
    /// number would not have helped either, because a novelist cannot write from "arousal 63". Appended LAST so every
    /// positional caller keeps its meaning. Null or empty renders no section rather than an invented one.
    /// </summary>
    IReadOnlyDictionary<string, string>? MoodNotes = null,
    /// <summary>
    /// D-124 / D-090 (C3, 2026-12-01): the husband's current stance, one named line composed by
    /// <c>HusbandStance.Note</c> ("Ken's stance right now: unaware."), rendered in the PRESENT block so the writer knows
    /// what the man knows before it writes what he does. Null when he is not in the scene, or for a caller with no state.
    /// </summary>
    string? StanceNote = null);

/// <summary>
/// The most recent committed prose, for continuity. <see cref="Scene"/> is what the previous scene established and
/// <see cref="Close"/> is its closing paragraph when it had one. Either may be empty; when both are, there is no memory
/// block at all (a previous step whose scene render failed must not emit an empty heading).
/// </summary>
public sealed record SceneMemory(string Scene, string? Close);

/// <summary>
/// ARCHITECTURE-V2 12.1a: the ONE writer of the public channel. Until this existed every rendering position wrote its
/// own public account of the same beat, so a step produced N contradictory scenes — in session 48ec6fe8 Becky's render
/// has Ken opening the guest-room window and Ken's render of the same beat has the window still stuck.
/// <para>
/// The scene render's authority is the director's <see cref="BeatContract"/>: what must happen, what may not, where, and
/// who is there. It writes <c>&lt;public&gt;</c> only. The per-position renders that follow write only covert and
/// private, and take this scene's text as the thing they are reacting to.
/// </para>
/// </summary>
public static class DramaScenePromptBuilder
{
    /// <summary>The scene render's role: one shared moment, prose only, no interiority of any single character.</summary>
    public const string SceneTemplate =
        "You write one moment of a live drama as a single scene that everyone present experiences together.\n"
        + "You are not writing any one character's interior. You write what happens: who moves, who speaks, what is said, "
        + "what the room does. Interior thoughts belong to the character renders and must not appear here.\n\n"
        + "Rules:\n"
        + "- Only the people in the PRESENT section are in this scene. Anyone else is elsewhere; do not name them, do not "
        + "have them act, and do not mention them even in dialogue.\n"
        + "- Deliver every must-include clause as an event on the page. If a clause names words a character must say, that "
        + "character says them, in this scene, before it ends. Hinting is not delivering.\n"
        + "- Obey every must-not clause and every boundary without exception.\n"
        + "- Meet the word target. Its minimum is a floor: a scene under it is rejected, however good the prose.\n"
        + "- Write plain prose. No markdown, no emphasis, no headings.\n"
        + "- Write the people in the room INTERACTING: who speaks and what is said back, what one does and how the other "
        + "answers, hands and looks and the room changing between them. This is an exchange, not a narrated tableau.\n"
        + "- Open the scene by establishing, in one clause, who is present and where they are. One clause, not a "
        + "paragraph of setting: the reader must know the room and the people in it before anything happens in it.\n"
        + "- Every line of dialogue names its speaker in the sentence itself - \"Ken said\", \"Becky said\" - never a bare "
        + "quoted line and never an outside tag or label. A reader must never have to infer who spoke, or to whom.\n"
        + "- Continue the moment from the current situation. Do not open as though nothing has happened yet, and do not "
        + "re-describe a room or a person the scene before it already established.\n"
        + "- Return only the channel segment the OUTPUT FORMAT section defines.";

    /// <summary>
    /// The continuity heading the previous scene (and its close) sit under. It says plainly that the prose continues,
    /// because the live repetition came from every scene being written cold.
    /// </summary>
    public const string SceneMemoryHeading =
        "WHAT HAS ALREADY HAPPENED (continue from this — do not re-describe what it already establishes; do not open in "
        + "the same way):";

    /// <summary>
    /// The marker a bounded memory body starts with when it had to keep only the tail of the previous scene. The end is
    /// what continuation needs; the beginning is the part that is dropped.
    /// </summary>
    public const string SceneMemoryTruncatedMarker = "[earlier prose truncated]";

    /// <summary>
    /// The closing beat's landing instruction: the story ends here, so the prose must settle the night instead of
    /// transitioning into another room. Used only for a Closing step, never for a Moment that happens to play a resolved
    /// arc's closing storylet.
    /// </summary>
    public const string ClosingLandingDirection =
        "This is the story's closing beat: LAND THE NIGHT. Put the relationships where they actually end up and close on "
        + "a final image. Do not end on a transition, and do not end on anything that reads as \"and then they went on "
        + "to the next thing\": the night is over, not changing rooms.";

    /// <summary>Builds the scene prompt. Pure and deterministic.</summary>
    public static ScenePrompt Build(ScenePromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Contract);
        ArgumentNullException.ThrowIfNull(request.Setup);
        ArgumentNullException.ThrowIfNull(request.Present);
        ArgumentNullException.ThrowIfNull(request.Voices);
        ArgumentNullException.ThrowIfNull(request.Timeframe);

        var sections = new List<PromptSection>(7);

        var system = new StringBuilder(SceneTemplate);
        var premise = request.Setup.Premise;
        if (premise is not null)
        {
            system.AppendLine().AppendLine();
            system.Append("Where this is: ").Append(premise.Plot).AppendLine();
            system.Append("The place: ").Append(premise.World).AppendLine();
            system.Append("The span: ").Append(premise.TimeFrame);

            // The scenario's authored goals and conflicts are ORIENTATION: what the story is reaching for and what
            // pressure it is under. They are phrased as disposition, never as an outcome to deliver, and never enter the
            // CONTRACT (a verifier would treat them as commitments).
            ScenarioOrientation.Append(system, premise);
        }

        // The prologue is the one scene that opens the story. The scene is the shared prose now, so the establishing
        // direction belongs here, not only on the character renders; it also overrides the "continue the moment" rule,
        // because there is no moment yet to continue.
        if (request.Prologue is not null)
        {
            system.AppendLine().AppendLine();
            system.Append(
                "This step IS the prologue: the first prose of the story. Introduce these people and this place: who "
                + "they are, how they fit into the world they are in, and the situation they are in now. Ground the scene "
                + "in the setting and in the state their relationships are actually in, and let anything that might "
                + "happen later sit quietly in the background. Establish, do not advance: nothing new happens in this "
                + "beat. Do not begin as though a scene is already underway; the rule about continuing a moment does not "
                + "apply here. The prologue is an EXCHANGE between the people present, not two people thinking alongside "
                + "each other: they speak to each other and answer, or one does something and the other responds, on the "
                + "page.");

            // The scenario's authored direction for the opening period. It is direction, not a must-include event: it
            // shapes how the established situation is written (the state of the marriage, routines, what to foreshadow)
            // and the beat must not contradict it.
            if (!string.IsNullOrWhiteSpace(request.Setup.OpeningGuidanceText))
            {
                system.AppendLine().AppendLine();
                system.Append("The scenario's direction for this opening (follow it; do not contradict it): ")
                    .Append(request.Setup.OpeningGuidanceText.Trim());
            }
        }

        // The most recent committed prose. A scene written cold re-opens the same room the same way every step; this
        // block is the scene writer's memory. It gets its OWN section and its own History budget: appending it to SYSTEM
        // made a long previous scene overflow the SYSTEM budget and stop the session (DRAMA-BUD-001). The body is bounded
        // to the History budget by keeping the tail of the scene plus the close.
        var memoryBody = request.Memory is { } memory
            ? BuildSceneMemoryBody(memory, request.Settings.SectionBudgets.History)
            : null;

        if (request.IsClosing)
        {
            system.AppendLine().AppendLine();
            system.Append(ClosingLandingDirection);
        }

        if (system.Length > request.Settings.SectionBudgets.System)
        {
            throw new DramaConfigurationException(
                "DRAMA-BUD-001",
                $"prompt section 'system' is {system.Length} characters, over its budget of "
                + $"{request.Settings.SectionBudgets.System} characters (EngineSettings.sectionBudgets.system); shorten "
                + "the content or raise the configured budget.");
        }

        sections.Add(new PromptSection(DramaPromptSection.System, "SCENE", system.ToString(), request.Settings.SectionBudgets.System));

        // A5-01/A5-02: the standing setting and the current story time. The scene is the one writer of the public
        // moment, so it is the render that must not end the party at 19:33 or wake the house at dawn at 21:20. The
        // section is checked against its OWN budget: the scene builder used to add Location/PRESENT/CONTRACT/STYLE/
        // FORMAT without checking them, and an unbudgeted block is how a prompt grows silently.
        var anchor = SettingAndTime.Body(request.Setup, request.Timeframe, request.ClockMinute);
        if (anchor.Length > request.Settings.SectionBudgets.Anchor)
        {
            throw new DramaConfigurationException(
                "DRAMA-BUD-001",
                $"prompt section 'anchor' is {anchor.Length} characters, over its budget of "
                + $"{request.Settings.SectionBudgets.Anchor} characters (EngineSettings.sectionBudgets.anchor); shorten "
                + "the setting anchor or raise the configured budget.");
        }

        sections.Add(new PromptSection(
            DramaPromptSection.Anchor,
            SettingAndTime.Heading,
            anchor,
            request.Settings.SectionBudgets.Anchor));

        // S2 (SCENE-FRAMING DESIGN E.5): the SCENE FRAME. It is the brief in the writer's language: how long the scene
        // has (in BEATS), how much a beat may cover, what is allowed and what is not, the urgency, and the belief header.
        // Its budget is its own (`sectionBudgets.frame`) and it is bounded by construction: eight fields and one header,
        // never model prose. It is rendered here, before PRESENT, so the writer reads the window and the rules first.
        if (request.Brief is { } brief)
        {
            var frame = brief.Render();
            if (frame.Length > request.Settings.SectionBudgets.Frame)
            {
                throw new DramaConfigurationException(
                    "DRAMA-BUD-001",
                    $"prompt section 'frame' is {frame.Length} characters, over its budget of "
                    + $"{request.Settings.SectionBudgets.Frame} characters (EngineSettings.sectionBudgets.frame); shorten "
                    + "the frame rendering or raise the configured budget.");
            }

            sections.Add(new PromptSection(
                DramaPromptSection.Frame,
                "SCENE FRAME",
                frame,
                request.Settings.SectionBudgets.Frame));
        }

        if (memoryBody is { Length: > 0 } boundedMemory)
        {
            if (boundedMemory.Length > request.Settings.SectionBudgets.History)
            {
                // The body is bounded below, so this is a fail-fast invariant rather than a normal path.
                throw new DramaConfigurationException(
                    "DRAMA-BUD-001",
                    $"prompt section 'history' is {boundedMemory.Length} characters, over its budget of "
                    + $"{request.Settings.SectionBudgets.History} characters (EngineSettings.sectionBudgets.history).");
            }

            sections.Add(new PromptSection(
                DramaPromptSection.History,
                SceneMemoryHeading,
                boundedMemory,
                request.Settings.SectionBudgets.History));
        }

        var place = new StringBuilder();
        place.Append("Location: ").Append(request.LocationId).AppendLine();
        var here = request.Setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, request.LocationId, StringComparison.Ordinal));
        if (here is not null && here.Description.Length > 0)
        {
            place.Append(here.Description).AppendLine();
        }

        sections.Add(new PromptSection(DramaPromptSection.Location, "PLACE", place.ToString().TrimEnd(), request.Settings.SectionBudgets.Location));

        var cast = new StringBuilder();
        foreach (var person in request.Present)
        {
            cast.Append("- ").Append(person.DisplayName).Append(" (").Append(person.Role).Append(')');

            // The prologue carries who these people are, not just their names, so its people's voice and authored
            // material are rendered below instead of on this line.
            if (request.Prologue is null
                && request.Voices.TryGetValue(person.AgentId, out var voice)
                && voice.Length > 0)
            {
                cast.Append(": ").Append(voice);
            }

            cast.AppendLine();
        }

        // F-003 POINT 1 (operator ruling 2026-11-29, ARCHITECTURE-V2 §25): the scene render - the ONE writer of Public -
        // may know the genesis selection as AUTHORED VOICE, not numbers and not a mutable label: who this person was cast
        // as. Per present agent, silent for an agent with no genesis selection, and omitted for the prologue, whose own
        // block already states the full selection (one truth, no duplicate).
        if (request.Prologue is null && request.PresetNotes is { Count: > 0 })
        {
            foreach (var person in request.Present)
            {
                if (!request.PresetNotes.TryGetValue(person.AgentId, out var notes)
                    || notes.Count == 0
                    || GenesisPresetNotes.DescriptionOf(notes[0]) is not { } personality
                    || personality.Length == 0)
                {
                    continue;
                }

                cast.Append(person.DisplayName).Append(": ").AppendLine(personality);
            }
        }

        if (request.Prologue is not null)
        {
            AppendPrologue(cast, request.Prologue, request.PresetNotes);
        }

        // D-124 / D-090 (C3): the husband's stance is a STATE, and the writer must know it before it stages what he does
        // ("the page follows the man, not the acts"). The line is already named by its composer (HusbandStance.Note).
        if (request.StanceNote is { Length: > 0 } stanceNote)
        {
            cast.AppendLine(stanceNote);
        }

        sections.Add(new PromptSection(DramaPromptSection.Self, "PRESENT", cast.ToString().TrimEnd(), request.Settings.SectionBudgets.Self));

        // D-064 part 5: the bound principals' state, in words. Only present when the caller supplies it, so a fixture or a
        // preview renders exactly what it did before. D-137 (2026-12-01): every line is already NAMED and written in that
        // agent's own voice (AffectMood.Line), so the heading is neutral: it used to say "HER STATE RIGHT NOW" above lines
        // about the husband and the other man, in the wife's voice.
        if (request.MoodNotes is { Count: > 0 })
        {
            var mood = new System.Text.StringBuilder();
            foreach (var pair in request.MoodNotes)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }

                mood.AppendLine(pair.Value.Trim());
            }

            if (mood.Length > 0)
            {
                sections.Add(new PromptSection(
                    DramaPromptSection.Self,
                    "STATE RIGHT NOW",
                    mood.ToString().TrimEnd(),
                    request.Settings.SectionBudgets.Self));
            }
        }

        // The contract's format lines: the must-include clauses say what happens, these two say how the reader must be
        // able to follow it. They are scene-only (the character renders write no dialogue and establish no place).
        // D-068 (2026-11-26, session a0be8977): TWO WORD TARGETS IN ONE PROMPT. This line rendered the contract, whose
        // WordTarget is the PER-POSITION target (the prologue's 750-1250), while the style section below printed the band the
        // verifier actually enforces (1050-3354). The writer aimed at 750-1250, wrote 759-802 on seven attempts, and every one
        // was rejected for missing a number it had never been given. The scene's length is stated ONCE, in the style section,
        // from the band the verifier reads - so the contract is rendered here without its word line.
        var contractText = ContractBuilder.Render(request.Contract, includeWordTarget: false).TrimEnd()
            + Environment.NewLine
            + "Format: every line of dialogue names its speaker in the sentence itself (\"Ken said\"); the scene opens by "
            + "establishing, in one clause, who is present and where they are.";

        sections.Add(new PromptSection(
            DramaPromptSection.Contract,
            "CONTRACT",
            contractText,
            request.Settings.SectionBudgets.Contract));

        sections.Add(new PromptSection(
            DramaPromptSection.Style,
            "STYLE",
            FormatStyle(request.Style, request.Rung, request.Contract.WordTarget),
            request.Settings.SectionBudgets.Style));

        sections.Add(new PromptSection(
            DramaPromptSection.Format,
            "OUTPUT FORMAT",
            "Return exactly one segment and nothing else:\n<public>...</public>\nThis is the scene as everyone present "
            + "experiences it. Do not emit covert or private segments; those belong to the character renders.",
            request.Settings.SectionBudgets.Format));

        return new ScenePrompt(sections, string.Join("\n\n", sections.Select(section =>
            "## " + section.Heading + "\n" + section.Body)));
    }

    /// <summary>
    /// The bounded memory body: the previous scene (or its TAIL when it does not fit) plus the close, never longer than
    /// the History budget. When the scene is cut, the body starts with <see cref="SceneMemoryTruncatedMarker"/>; the tail
    /// is kept because that is where the continuation begins. Nothing is returned when there is nothing to remember.
    /// </summary>
    private static string? BuildSceneMemoryBody(SceneMemory memory, int budget)
    {
        var sceneText = memory.Scene;
        var scene = string.Empty;
        if (!string.IsNullOrWhiteSpace(sceneText))
        {
            scene = sceneText.Trim();
        }

        var close = memory.Close?.Trim();
        var closeBlock = string.IsNullOrWhiteSpace(close) ? string.Empty : "Then it closed: " + close;
        if (scene.Length == 0 && closeBlock.Length == 0)
        {
            return null;
        }

        var separator = scene.Length > 0 && closeBlock.Length > 0 ? "\n\n" : string.Empty;
        var full = scene + separator + closeBlock;
        if (full.Length <= budget)
        {
            return full;
        }

        var markerLine = SceneMemoryTruncatedMarker + "\n";
        if (markerLine.Length >= budget)
        {
            return markerLine[..budget];
        }

        // Keep the close whole where possible; if it alone cannot fit, keep its tail. The scene then gets the remaining
        // room, again as a tail.
        var closeToKeep = closeBlock;
        if (markerLine.Length + closeToKeep.Length > budget)
        {
            closeToKeep = Tail(closeBlock, budget - markerLine.Length);
        }

        var body = new StringBuilder(markerLine);
        var separatorLength = 0;
        if (scene.Length > 0 && closeToKeep.Length > 0)
        {
            separatorLength = 2;
        }

        var roomForScene = budget - body.Length - closeToKeep.Length - separatorLength;
        if (scene.Length > 0 && roomForScene > 0)
        {
            body.Append(Tail(scene, roomForScene));
            if (closeToKeep.Length > 0)
            {
                body.Append("\n\n");
            }
        }

        body.Append(closeToKeep);
        return body.ToString();
    }

    private static string Tail(string text, int maxLength)
    {
        if (maxLength <= 0)
        {
            return string.Empty;
        }

        return text.Length <= maxLength ? text : text[^maxLength..];
    }

    /// <summary>
    /// The prologue's people and their relationship: each principal's authored material (voice, preset options with
    /// their weights, stated facts, hard limits) and the couple's preset options and stated state. This is what makes the
    /// prologue carry who these people are; a bare list of names renders a generic room with strangers in it.
    /// <para>
    /// When <paramref name="presetNotes"/> carries the agent, the genesis-selected preset and its description replace the
    /// candidate menu: the prologue must establish the people the session actually runs on, not the choices the operator
    /// could have made (B-193 section 8.2). The menu remains for a caller with no genesis seed (unit tests).
    /// </para>
    /// </summary>
    private static void AppendPrologue(
        StringBuilder text,
        Prologue prologue,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? presetNotes)
    {
        text.AppendLine();
        text.AppendLine("Who they are:");
        foreach (var character in prologue.Cast)
        {
            text.Append("  ").Append(character.DisplayName).Append(" (").Append(character.Role).Append(')').AppendLine();
            text.Append("    Voice: ").Append(character.Voice).AppendLine();
            if (!string.IsNullOrWhiteSpace(character.Description))
            {
                text.Append("    Description: ").AppendLine(character.Description);
            }

            var physical = PhysicalAttributesText(character.PhysicalAttributes);
            if (physical.Length > 0)
            {
                text.Append("    Physical: ").AppendLine(physical);
            }

            var stats = BaseStatsText(character.BaseStats);
            if (stats.Length > 0)
            {
                text.Append("    Base stats: ").AppendLine(stats);
            }

            if (presetNotes is not null && presetNotes.TryGetValue(character.AgentId, out var selected))
            {
                foreach (var line in selected)
                {
                    text.Append("    ").AppendLine(line);
                }
            }
            else
            {
                foreach (var preset in character.Presets)
                {
                    text.Append("    ").Append(PresetLabel(preset.Layer)).Append(": ")
                        .Append(string.Join(", ", preset.Options.Select(option =>
                            option.PresetId + " (" + option.Weight.ToString(CultureInfo.InvariantCulture) + ")")))
                        .AppendLine();
                }
            }

            text.Append("    Stated facts: ").AppendLine(character.StatedFacts.Count == 0
                ? "none"
                : string.Join("; ", character.StatedFacts.Select(fact =>
                    fact.FactTypeId + " (" + Args(fact.Args) + ")")));
            text.Append("    Hard limits: ").AppendLine(character.HardLimits.Count == 0
                ? "none"
                : string.Join(", ", character.HardLimits));
        }

        if (prologue.Couples.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine("Their relationship:");
        foreach (var couple in prologue.Couples)
        {
            text.Append("  ").Append(NameOf(prologue, couple.A)).Append(" and ").Append(NameOf(prologue, couple.B)).AppendLine();
            text.Append("    Marriage: ")
                .Append(string.Join(", ", couple.Presets.Select(option =>
                    option.PresetId + " (" + option.Weight.ToString(CultureInfo.InvariantCulture) + ")")))
                .AppendLine();
            if (couple.Stated is { } stated)
            {
                var state = stated.Type is { } type
                    ? "stated as " + type
                    : "stated, with no type authored";
                if (stated.Frequency is { } frequency)
                {
                    state += ", frequency " + frequency.ToString(CultureInfo.InvariantCulture);
                }

                text.Append("    Stated: ").AppendLine(state);
            }
            else
            {
                text.Append("    Stated: ").AppendLine("none authored");
            }
        }
    }

    /// <summary>
    /// The character's physical description as labelled clauses. Only authored values are rendered: a null/blank field
    /// is "not decided" and is omitted, never replaced by a default. The four legacy measurement aliases are mirrors of
    /// the canonical fields and are not rendered twice.
    /// </summary>
    private static string PhysicalAttributesText(CharacterPhysicalAttributes? attributes)
    {
        if (attributes is null)
        {
            return string.Empty;
        }

        var parts = new List<string>(48);
        void Add(string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add(label + " " + value);
            }
        }

        Add("age", attributes.Age);
        Add("height", attributes.Height);
        Add("ethnicity", attributes.Ethnicity);
        Add("hair colour", attributes.HairColour);
        Add("hair style", attributes.HairStyle);
        Add("eye colour", attributes.EyeColour);
        Add("skin tone", attributes.SkinTone);
        Add("skin texture", attributes.SkinTexture);
        Add("face shape", attributes.FaceShape);
        Add("eye shape", attributes.EyeShape);
        Add("eyebrows", attributes.Eyebrows);
        Add("nose", attributes.NoseShape);
        Add("lips", attributes.LipsShape);
        Add("jawline", attributes.Jawline);
        Add("facial hair", attributes.FacialHair);
        Add("face piercings", attributes.FacePiercings);
        Add("build", attributes.BodyBuild);
        Add("silhouette", attributes.Silhouette);
        Add("adiposity", attributes.Adiposity);
        Add("fat distribution", attributes.FatDistribution);
        Add("muscle mass", attributes.MuscleMass);
        Add("muscle definition", attributes.MuscleDefinition);
        Add("body hair", attributes.BodyHair);
        Add("bust", attributes.BustSize);
        Add("waist", attributes.WaistSize);
        Add("hips", attributes.HipSize);
        Add("rear", attributes.ButtSize);
        Add("clothing", attributes.ClothingStyle);
        Add("default clothing", attributes.DefaultClothing);
        Add("distinguishing marks", attributes.DistinguishingMarks);
        Add("piercings", attributes.Piercings);
        Add("tattoos", attributes.Tattoos);
        Add("pubic hair", attributes.PubicHair);
        if (attributes.AttractivenessRating is { } rating)
        {
            parts.Add("attractiveness " + rating.ToString(CultureInfo.InvariantCulture));
        }

        Add("scent", attributes.Scent);
        Add("sexual skill", attributes.SexualSkill);
        Add("sexual drive", attributes.SexualDrive);
        Add("sexual confidence", attributes.SexualConfidence);
        Add("oral skill", attributes.OralSkill);
        Add("endowment length", attributes.EndowmentLength);
        Add("endowment girth", attributes.EndowmentGirth);
        Add("stamina", attributes.Stamina);
        Add("recovery", attributes.Recovery);
        Add("ejaculation intensity", attributes.EjaculationIntensity);
        Add("vaginal tightness", attributes.VaginalTightness);
        Add("sensitivity", attributes.Sensitivity);
        Add("lubrication", attributes.Lubrication);
        Add("orgasmic capacity", attributes.OrgasmicCapacity);

        return string.Join("; ", parts);
    }

    /// <summary>The five base stats as labelled clauses; an absent stat is omitted, not zero-filled.</summary>
    private static string BaseStatsText(CharacterBaseStats? stats)
    {
        if (stats is null)
        {
            return string.Empty;
        }

        var parts = new List<string>(5);
        void Add(string label, int? value)
        {
            if (value is { } number)
            {
                parts.Add(label + " " + number.ToString(CultureInfo.InvariantCulture));
            }
        }

        Add("Desire", stats.Desire);
        Add("Restraint", stats.Restraint);
        Add("Dominance", stats.Dominance);
        Add("Loyalty", stats.Loyalty);
        Add("Self-respect", stats.SelfRespect);

        return string.Join(", ", parts);
    }

    private static string PresetLabel(string layer)
        => layer switch
        {
            "personality" => "Personality",
            "sexualSelf" => "Sexual self",
            "circumstance" => "Circumstance",
            _ => layer,
        };

    private static string Args(IReadOnlyDictionary<string, object> args)
        => args.Count == 0
            ? "no arguments"
            : string.Join(", ", args.Select(pair => pair.Key + "=" + pair.Value));

    private static string NameOf(Prologue prologue, string agentId)
    {
        foreach (var character in prologue.Cast)
        {
            if (string.Equals(character.AgentId, agentId, StringComparison.Ordinal))
            {
                return character.DisplayName;
            }
        }

        return agentId;
    }

    private static string FormatStyle(WritingStyle style, IntensityRung rung, WordRange wordTarget)
    {
        var body = new StringBuilder();

        // THE BAND THE VERIFIER WILL JUDGE (D-017, 2026-11-28). The scene prompt used to say "meet the word target" and never
        // print it, so the writer aimed at an invisible number and the verified band was computed somewhere it could not
        // see. The deterministic verifier reads exactly this band (ContractBuilder.SceneWordBand + the policy tolerance),
        // and a caller with no band to give passes the contract's own target, so the two can never disagree.
        // D-059 (2026-11-26): ONE printed target, and no threat. The band is still enforced as a deviation (never a re-render),
        // but the prompt says what to aim for and what happens when it comes up short, which is a note rather than a rejection.
        body.Append("Length: aim for about ")
            .Append(((wordTarget.Min + wordTarget.Max) / 2).ToString(CultureInfo.InvariantCulture))
            .Append(" words (the scene stays acceptable from ").Append(wordTarget.Min.ToString(CultureInfo.InvariantCulture))
            .Append(" to ").Append(wordTarget.Max.ToString(CultureInfo.InvariantCulture))
            .AppendLine("). A scene that comes up short because the beat is complete is fine; padding it is not.");

        // The operator's two readability requirements, restated where the style directives live so the scene writer sees
        // them beside the voice and heat rules, not only in the system block.
        body.Append("Attribution: every line of dialogue names its speaker in the sentence itself - \"Ken said\", "
            + "\"Becky said\" - never a bare quoted line and never an outside tag. Open the scene by establishing, in one "
            + "clause, who is present and where they are (one clause, not a paragraph of setting).").AppendLine();
        body.Append("Perspective: ").Append(style.Perspective)
            .Append(" | Tense: ").Append(style.Tense).AppendLine();
        body.Append("Rung ").Append(rung.Rung.ToString(CultureInfo.InvariantCulture))
            .Append(" (").Append(rung.Label).Append("): scene=").Append(rung.Directives.Scene)
            .Append("; heat=").Append(rung.Directives.Heat).AppendLine();
        foreach (var directive in style.DirectivesFor(rung.Rung))
        {
            body.Append("- ").Append(directive).AppendLine();
        }

        return body.ToString().TrimEnd();
    }
}

/// <summary>The composed scene prompt: its sections and the ordered text sent to the model.</summary>
public sealed record ScenePrompt(IReadOnlyList<PromptSection> Sections, string Text);
