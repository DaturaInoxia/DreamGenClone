using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;
using System.Text.Json;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// ARCHITECTURE-V2 section 12.3: the one render prompt section order. The enum order is the section order; the
/// builder emits exactly these sections, in this order, every time.
/// </summary>
public enum DramaPromptSection
{
    System,
    Anchor,

    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN E.5): the SCENE FRAME section — the brief, in the writer's language. It is emitted by the
    /// SCENE render only: the position renders already get the place, the setting and their own beliefs, and giving a
    /// character render the pair's frame would be the believed-vs-actual leak with extra steps. It sits between Anchor and
    /// Self so the writer reads the window and the rules before the cast.
    /// </summary>
    Frame,
    Self,
    Location,
    Bodies,
    History,
    Beliefs,
    Contract,
    /// <summary>
    /// D-437 (§0 rulings 5-7): the scene's SPEECH section — one concept-band line per bound speaker, the shared
    /// answer-and-Line-Once instructions, and the room-physics audibility line. Emitted by the scene render only, when
    /// the beat has speech bands and the beat is not silent; the position renders never carry it.
    /// </summary>
    Speech,
    Style,
    Format,
}

/// <summary>
/// One composed prompt section: its identity, its heading, its body, and the character budget it was checked against
/// (<c>EngineSettings.sectionBudgets</c>, DATA-MODEL 3.2). The budget counts the body characters; the fixed heading is
/// prompt scaffolding and is not part of the character budget.
/// </summary>
public sealed record PromptSection(DramaPromptSection Section, string Heading, string Body, int Budget);

/// <summary>
/// The prompt one render position receives. <see cref="Text"/> is the complete ordered prompt (headings plus bodies);
/// <see cref="SystemText"/> is the system section's body for callers that send it as a separate system message.
/// </summary>
public sealed record PositionPrompt(
    string AgentId,
    string SystemText,
    IReadOnlyList<PromptSection> Sections,
    string Text,
    /// <summary>
    /// D-500 (2026-12-19): the canonical verifier reference, built from the structured <see cref="ActorView"/> (and the
    /// permitted self/knowledge inputs), never scraped from the writer's MEMORY/BELIEFS sections. It carries the full raw
    /// perceived facts and raw beliefs for the verifier while the writer receives condensed prose.
    /// </summary>
    string ViewReference);

/// <summary>
/// The inputs of one render prompt build (ARCHITECTURE-V2 section 7 stage 5 / section 12.3). <see cref="Voice"/> is the
/// character's voice directive from its <c>CharacterDefinition</c> (DATA-MODEL 3.2); the view carries the state-derived
/// self frame, not the authored voice.
/// </summary>
public sealed record RenderPromptRequest(
    ActorView View,
    BeatContract Contract,
    EngineSettings Settings,
    WritingStyle Style,
    IntensityRung Rung,
    string Voice,
    bool IsPrologue,
    TimeframeProfile Timeframe,
    int ClockMinute,
    /// <summary>
    /// D-500 (2026-12-19): this character's own prose memory, built by <see cref="ActorMemoryBuilder"/> from the committed
    /// StepProse rows and plans. It is REQUIRED (a missing object is a diagnostic, not an empty section); an empty memory
    /// (<see cref="ActorMemory.Empty"/>) is valid for a first rendered beat.
    /// </summary>
    ActorMemory Memory,
    /// <summary>
    /// D-172 (2026-12-04, operator: "the own physical description"): the character's own appearance, which they know
    /// because it is their body. Rendered in SELF ("You look like: ..."); the others' bodies are gated by perception,
    /// and the private sensation stats stay in BODIES. Null renders no line.
    /// </summary>
    string? SelfDescription = null,
    /// <summary>
    /// D-316: render the contract's must-include clauses in THIS position's prompt. False for every cast position
    /// (D-179: the must-include is the scene's direction, and its private "why" is what leaked the wife's desire into the
    /// oblivious husband's prompt). True for a watcher position only: there the must-include IS his own instruction —
    /// what he sees, how it reaches him, and that the private carries how it lands. Without it the watcher position
    /// renders with no instruction at all, because a position prompt never renders must-include.
    /// </summary>
    bool IncludeMustInclude = false,
    /// <summary>
    /// D-431 (session 8adaf99c steps 11-12, 2026-12-17): the previous committed beat's watcher cover for this same
    /// watcher, when there is one. The watcher position is a continuous hidden POV; without its own prior cover it
    /// re-establishes "Through the gap" at every beat. The prompt uses its final paragraph as a continuation handoff.
    /// </summary>
    string? PreviousWatcherCover = null,
    /// <summary>
    /// D-494 (operator, 2026-12-19): what this position's holder knows of the two men's bodies - the other man's full
    /// description only after the crossing, the husband's full always. For the wife's position only; it is her knowledge
    /// (for the private and any comparison), not the narrator's reference. Null/empty renders no block.
    /// </summary>
    string? KnownCharacters = null,
    /// <summary>
    /// D-506 (2026-12-19, session cfaf5d9f step 9:2): the authored writer-facing band lexicon. The position's SELF section
    /// renders its state through <see cref="DimensionBandLexicon.Lines"/> instead of printing raw
    /// <c>affect.arousal=65.48</c> keys. Required whenever the agent carries state dimensions: a missing lexicon is a
    /// named <c>DRAMA-CFG-002</c>, never a raw-key fallback. A caller with no dimensions (a unit fixture) needs none.
    /// </summary>
    IReadOnlyList<DimensionBandWord>? DimensionBands = null,
    /// <summary>
    /// D-618 Phase 3a: this character's own active motives in words (<c>ReasonMood.Note</c>): the authored reason
    /// description plus its strength phrase. Rendered under a MOTIVES heading in SELF. Null renders no block.
    /// </summary>
    string? MotiveNote = null);

/// <summary>
/// B-170 T-S2-35 / ARCHITECTURE-V2 section 12.3: composes the render prompt for one position from its
/// <see cref="ActorView"/> and its <see cref="BeatContract"/> in the fixed D-500 section order — System, Contract,
/// Setting and time, Self, optional known characters, Location, Bodies, Memory, Beliefs, Style, Output format (the
/// contract-first order this builder emits). Every section is checked against
/// its <c>EngineSettings.sectionBudgets</c> character budget; a section over budget fails fast with <c>DRAMA-BUD-001</c>
/// naming the section (A-18). Nothing is ever truncated: a prompt is either within every budget or it is not built.
/// The setting-and-time section (A5-01/A5-02) carries the scenario's standing setting anchor and the current story time
/// derived from the state clock and the timeframe; it has its own <c>sectionBudgets.anchor</c> budget. The output-format
/// section carries the architect-owned renderer template and the A-35 channel-format instruction, both driven by
/// <c>EngineSettings.channelFormat</c>. The contract section is the deterministic text produced by
/// <see cref="ContractBuilder.Render"/>. Pure and deterministic.
/// </summary>
public static class DramaPromptBuilder
{
    /// <summary>
    /// D-326 (2026-12-13, operator "DO A"): the heading of the page block a position is given.
    /// </summary>
    public const string SceneOnThePageHeading = "THE SCENE ON THE PAGE";

    /// <summary>D-431: the previous watcher cover's final paragraph, carried into the next watcher position.</summary>
    public const string PreviousWatcherCoverHeading = "YOUR PREVIOUS HIDDEN COVER — CONTINUE FROM HERE:";

    /// <summary>D-431: the watcher must continue its own hidden POV, not re-establish the gap or the room.</summary>
    public const string PreviousWatcherCoverLead =
        "Continue your own hidden cover from the last sentence of this paragraph. Keep the same hiding place and angle; "
        + "do not re-establish the gap, the tub or the room; this is the next moment you watch:";

    /// <summary>
    /// D-326 (2026-12-13): the shared scene this beat has already written, given to a position that is being REPAIRED.
    /// <para>
    /// On a first pass the position already receives the page through <see cref="SceneSoFarSection"/> (the scene render
    /// runs first and seeds the context). The repair path did not: it re-rendered the failing position from its original
    /// prompt plus the violation text, so a repaired position rebuilt its staging from the contract and contradicted the
    /// page it was being repaired against. Session <c>064fd41b</c> step 9: the watcher's repaired cover had Dean *"stood
    /// with his back three-quarters turned"* while the scene had him seated in the desk chair with her in his lap; the
    /// model verifier caught it, the repair re-rendered just as blind, and the step died with DRAMA-VER-001 after three
    /// passes.
    /// </para>
    /// <para>
    /// This is CONTEXT, not a channel: the position's own public stays ignored (12.1a), and the clause forbids restating
    /// or copying the page.
    /// </para>
    /// </summary>
    public static string SceneOnThePageSection(string sceneText, bool perceiveThroughHiddenVantage = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneText);

        var instruction = perceiveThroughHiddenVantage
            ? "This is the shared scene the reader already has for this moment, written before you. It is EVENT "
                + "CONTINUITY ONLY: what happened, not what this character can see or hear. His hidden vantage is the only "
                + "source of his sensory detail. Never import its close-up actions, gestures, clothing, bodies, faces, "
                + "expressions, mouths or words into his cover unless the vantage itself supplies them. When the page "
                + "shows more than his hiding place gives him, keep the action continuous but write only the part his "
                + "vantage exposes and what it hides. Do not restate it or copy its sentences — answer it from his "
                + "hiding place, never contradict it, and do not claim he perceived something it does not give him."
            : "This is the shared scene the reader already has for this moment, written before you. Your character's part "
                + "must agree with it: the same bodies in the same positions, the same clothing and wardrobe state, the "
                + "same moment, the same words already spoken. Do not restate it or copy its sentences — answer it, from "
                + "where your character is, and never contradict it.";

        return "\n\n## " + SceneOnThePageHeading + "\n"
            + instruction + "\n\n"
            + sceneText.Trim();
    }

    /// <summary>
    /// ARCHITECTURE-V2 A-35: the architect-owned renderer template. The channel shape itself is configuration
    /// (<c>EngineSettings.channelFormat</c>) and is emitted by the output-format section; this template fixes the role,
    /// voice, and behavioural rules of the renderer.
    /// </summary>
    public const string RendererTemplate = """
        You are an expert creative writer specializing in immersive erotic fiction.
        Write in the assigned character's voice, perspective, and emotional state. Never break character. Never describe your own thoughts as narration — stay in the moment.

        HARD CONSTRAINT — No same-sex content. All sexual and romantic content is strictly heterosexual. Male characters never engage in sexual, romantic, or homoerotic contact with each other. Physical contact between male characters is limited to non-sexual, platonic gestures only.

        This prompt contains labeled sections. Use them with this priority:
        - HARD CONSTRAINT blocks — non-negotiable rules. They override everything else in this prompt.
        - The CONTRACT — the engine's decision for this beat: follow it exactly.
        - SELF, LOCATION AND PRESENT AGENTS, BODIES IN THIS SCENE, MEMORY, BELIEFS — what your character perceives and knows. Never use another agent's private material.
        - STYLE — prose voice and heat. Match it at this beat's required intensity.
        - OUTPUT FORMAT — the return.

        You render exactly one character's present moment in a live ensemble drama.
        You never narrate the future, never summarize the scene, and never decide a load-bearing outcome: the engine has already decided it, and the CONTRACT section states the decision this render expresses.

        Character: {0}
        Role: {1}
        Voice: {2}

        Rules:
        - Stay inside this character's perception and knowledge. Never use another agent's private or unnoticed covert material.
        - Name only the characters the LOCATION AND PRESENT AGENTS section lists as present. Anyone else is elsewhere: do not name them, do not have them act, and do not mention them even in dialogue. The engine treats a named absent character as a perception breach and rejects the render.
        - Obey the CONTRACT section exactly; it is the engine's decision, not a suggestion.
        - The shared scene has already been written and it is the ONLY writer of the <public> channel: your <public> segment is IGNORED by the reader. Keep it to a short structural line (or a repeat of the scene) so the format is valid, and never put this character's writing there.
        - THIS character's material belongs in <private> (what they think, feel, notice and want, in their own first-person voice: I/me/my) and <covert> (a hidden action they take). The scene's events are already on the page: show this character's part in them, not a retelling of the scene.
        - <private> is interiority only, at most two sentences, and only about what this character wants, fears or decides right now. Write it in the first person (I/me/my), present tense; never third-person narration. Never write the scene, another character's actions, or an exchange there: the interaction happens in the shared scene. Atmosphere, backstory recap and scene description belong in the public scene, not in interiority.
        - The private target is 20-80 words, advisory only: a length miss never rejects the beat. Do not pad to reach it; the scene carries the beat's prose and its length, not this character's interiority.
        - Respect every hard boundary it lists, without exception.
        - Follow the STYLE section for prose voice and heat.
        - Write plain prose. Never use markdown emphasis (asterisks, underscores) or any other markup; the renderer shows text literally.
        - Return only the channel segments the OUTPUT FORMAT section defines.
        """;

    /// <summary>
    /// D-417 (2026-12-17, session 83105d9b steps 7-10): a position whose contract carries the watcher cover target
    /// (CovertWordTarget) is the watcher's hidden cover. Its <c>&lt;covert id="watch"&gt;</c> is his own first-person
    /// passage, not a cast position's discarded public; this explicitly overrides the generic "the scene's events are
    /// already on the page, not a retelling" rule below for that position. The contract's watcher clauses still limit
    /// him to the hiding place's sightline, and the shared scene is never proof of what he can see or hear.
    /// </summary>
    public const string WatcherCoverRule =
        "WATCHER COVER - this position is the watcher's hidden cover. Write its <covert id=\"watch\"> in his first-person "
        + "voice (I/me/my), present tense, and its <private> in his first-person voice as well. The shared scene is event "
        + "continuity only, never proof of what he can see or hear; use its current staging to know where each body is "
        + "now, but keep the cover to what his hiding place gives him. The generic rule above - that the scene's events "
        + "are already on the page and a position must not retell the scene - is about the cast positions; for this "
        + "watcher the hidden cover is his own part. When the contract carries the sight clause, the cover opens with "
        + "what he sees of the act, in that first-person voice, and on a finish beat includes the finish itself as his "
        + "sight and hearing give it. Stay within the vantage the contract states; where it hides the act, write what he "
        + "sees and hears of it and what it hides.";

    /// <summary>
    /// The resolved rung as a binding style contract for this turn. The per-rung STYLE text is the rung's working
    /// description; this block is the legacy prompt's "Resolved Intensity / Intensity Writing Contract" and makes that
    /// description a required floor instead of a ceiling the model may undercut. It applies to the scene and every
    /// position. At the explicit rungs (4 and 5) the body's own words are required, and the watcher cover receives its
    /// own sightline-anatomy paragraph: the viewed body and what the act exposes at that hiding place.
    /// </summary>
    /// <summary>
    /// D-506 (2026-12-19, session cfaf5d9f step 9:2): the rung-3 style says "avoid graphic anatomical descriptions" while
    /// an explicit act contract requires the body's own contact words. This line (added to both the scene and position
    /// STYLE sections) states the precedence without rewriting the authored rung text: the contract's explicit act terms
    /// are required, and the rung's prohibition is about gratuitous anatomy beyond them. The authored content wording
    /// itself is left for a content-approved pass.
    /// </summary>
    public const string ActTermsStylePrecedence =
        "Where the CONTRACT names what is touching what in the body's own words, those contact words are required; no "
        + "gratuitous graphic anatomy beyond the contract's explicit act terms.";

    public static string ResolvedIntensityContract(IntensityRung rung, bool watcherCover = false)
    {
        ArgumentNullException.ThrowIfNull(rung);
        var body = new StringBuilder();
        body.Append("RESOLVED INTENSITY — REQUIRED FOR THIS TURN").AppendLine();
        body.Append("Resolved intensity: Rung ").Append(rung.Rung.ToString(CultureInfo.InvariantCulture))
            .Append(" (").Append(rung.Label).Append(").").AppendLine();
        body.Append(rung.Directives.Scene).AppendLine();
        body.AppendLine();
        body.Append("This is a required style contract for this turn. It governs HOW the beat is written. It does not command ")
            .Append("what happens in the beat — the CONTRACT does — and it never overrides a hard boundary. Rung ")
            .Append(rung.Rung.ToString(CultureInfo.InvariantCulture))
            .AppendLine(" is the floor, not a ceiling: do not de-escalate below it. The STYLE section's rung details and "
                + "rules of thumb are part of this contract.");
        if (rung.Rung >= 4)
        {
            body.AppendLine().AppendLine(
                "The body's own words are required: his cock, her pussy/cunt, his cum and where it lands.");
        }

        if (watcherCover && rung.Rung >= 4)
        {
            body.AppendLine().AppendLine(WatcherIntensityAnatomyRule);
        }

        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// D-418 correction (session be784b31, 2026-12-17): the tested watcher prompt carried a sightline-anatomy paragraph
    /// in addition to the generic resolved-intensity block. The implementation's generic block did not, so the watcher
    /// cover read softer than the tested candidate. This is the positive form of that paragraph; the tested candidate's
    /// euphemism blacklist was intentionally not reinstated because the operator had rejected negative instruction lists.
    /// </summary>
    public const string WatcherIntensityAnatomyRule =
        "The covert is the watcher's first-person view. Name what his sightline actually exposes in raw, explicit anatomy "
        + "— his cock, her pussy/cunt, his cum and where it lands. Say plainly what the hiding place reveals as well as "
        + "what it hides, and on a finish beat include the finish itself as he sees or hears it.";

    private const string SystemHeading = "SYSTEM";
    private const string SelfHeading = "SELF";
    private const string LocationHeading = "LOCATION AND PRESENT AGENTS";
    private const string BodiesHeading = "BODIES IN THIS SCENE";
    private const string MemoryHeading = "MEMORY";
    private const string BeliefsHeading = "BELIEFS";
    private const string KnownCharactersHeading = "WHAT YOU KNOW OF THE TWO MEN";
    private const string ContractHeading = "CONTRACT";
    private const string StyleHeading = "STYLE";
    private const string FormatHeading = "OUTPUT FORMAT";

    public static PositionPrompt Build(RenderPromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.View);
        ArgumentNullException.ThrowIfNull(request.View.Self);
        ArgumentNullException.ThrowIfNull(request.Contract);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.Settings.SectionBudgets);
        ArgumentNullException.ThrowIfNull(request.Settings.ChannelFormat);
        ArgumentNullException.ThrowIfNull(request.Style);
        ArgumentNullException.ThrowIfNull(request.Rung);
        ArgumentNullException.ThrowIfNull(request.Rung.Directives);
        ArgumentNullException.ThrowIfNull(request.Timeframe);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Voice);

        if (!string.Equals(request.View.AgentId, request.Contract.AgentId, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"the view is for agent '{request.View.AgentId}' but the contract is for agent '{request.Contract.AgentId}'.");
        }

        if (request.Memory is null)
        {
            throw ConfigError(
                $"the position prompt for agent '{request.View.AgentId}' has no ActorMemory; build it from the committed "
                + "StepProse rows and plans (an actually empty memory is valid, a missing object is not).");
        }

        if (!string.Equals(request.Memory.AgentId, request.View.AgentId, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"the memory is for agent '{request.Memory.AgentId}' but the view is for agent '{request.View.AgentId}'.");
        }

        var budgets = request.Settings.SectionBudgets;
        var sections = new List<PromptSection>(10);
        Add(sections, DramaPromptSection.System, SystemHeading, SystemBody(request), budgets);

        // D-173 (2026-12-04, operator: "or do you think this is better CONTRACT -> SELF / LOCATION ..."): the character
        // prompt is a response to a decided beat, so the engine's decision comes first, right after the system preamble;
        // the perception sections then supply the material it is expressed through. The scene prompt keeps the
        // context-before-direction order (it establishes the room first).
        Add(sections, DramaPromptSection.Contract, ContractHeading, ContractBody(request.Contract, request.Rung, request.IncludeMustInclude), budgets);

        // A5-01/A5-02: the standing setting and the current story time, in their own bounded section. Both renders (the
        // scene and every position) get this, so "the party is just beginning" and "it is 19:22" survive the prologue.
        Add(
            sections,
            DramaPromptSection.Anchor,
            SettingAndTime.Heading,
            SettingAndTime.Body(request.View.Setup, request.Timeframe, request.ClockMinute),
            budgets);

        Add(sections, DramaPromptSection.Self, SelfHeading, SelfBody(request.View.Self, request.SelfDescription, request.DimensionBands, motiveNote: request.MotiveNote), budgets);
        // D-494: the wife's knowledge of both men's bodies. D-500 moves it directly after SELF (before LOCATION), so her
        // own knowledge frame reads before the place; the verifier reference carries the same block.
        if (!string.IsNullOrWhiteSpace(request.KnownCharacters))
        {
            Add(
                sections,
                DramaPromptSection.Self,
                KnownCharactersHeading,
                request.KnownCharacters.Trim(),
                budgets);
        }

        Add(sections, DramaPromptSection.Location, LocationHeading, LocationBody(request.View), budgets);
        Add(sections, DramaPromptSection.Bodies, BodiesHeading, BodiesBody(request.View), budgets);
        // D-500: the writer's MEMORY is this character's own prose memory, never the state tables. The history enum
        // identity and the EngineSettings.sectionBudgets.history key remain for blast-radius reasons; the diagnostic
        // names the writer-facing section ('memory').
        Add(
            sections,
            DramaPromptSection.History,
            MemoryHeading,
            MemoryBody(request, budgets.History),
            budgets,
            diagnosticName: "memory");
        Add(sections, DramaPromptSection.Beliefs, BeliefsHeading, BeliefsBody(request.View), budgets);
        if (IsWatcherCover(request.Contract)
            && !string.IsNullOrWhiteSpace(request.PreviousWatcherCover))
        {
            Add(
                sections,
                DramaPromptSection.History,
                PreviousWatcherCoverHeading,
                PreviousWatcherCoverLead + "\n" + LastParagraph(request.PreviousWatcherCover!),
                budgets);
        }

        Add(sections, DramaPromptSection.Style, StyleHeading, StyleBody(request.Style, request.Rung, IsWatcherCover(request.Contract)), budgets);
        Add(sections, DramaPromptSection.Format, FormatHeading, FormatBody(request.Settings.ChannelFormat, request.Contract), budgets);

        var systemText = sections[0].Body;
        return new PositionPrompt(
            request.View.AgentId,
            systemText,
            sections,
            Join(sections),
            ViewSummary(request));
    }

    /// <summary>
    /// D-500 4.7 (2026-12-19): the verifier's canonical "no knowledge outside the view" reference, rendered from the
    /// structured <see cref="ActorView"/> and the permitted self/knowledge inputs. It is a SEPARATE projection from the
    /// writer's prose MEMORY/BELIEFS sections: it keeps the complete raw perceived fact segments (with their step and
    /// channel metadata) and the complete raw beliefs (proposition key, value, confidence, level, about, pretence, source)
    /// so the verifier can judge a render against everything the character legitimately knows. Never scrapes the writer
    /// sections, and never includes the contract, style, format or another position's material.
    /// </summary>
    public static string ViewSummary(RenderPromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.View);
        ArgumentNullException.ThrowIfNull(request.View.Self);
        ArgumentNullException.ThrowIfNull(request.Timeframe);

        var body = new StringBuilder();
        AppendReferenceSection(
            body,
            SettingAndTime.Heading,
            SettingAndTime.Body(request.View.Setup, request.Timeframe, request.ClockMinute));
        AppendReferenceSection(body, SelfHeading, SelfBody(request.View.Self, request.SelfDescription, dimensionBands: null, rawState: true));
        if (!string.IsNullOrWhiteSpace(request.KnownCharacters))
        {
            AppendReferenceSection(body, KnownCharactersHeading, request.KnownCharacters.Trim());
        }

        AppendReferenceSection(body, LocationHeading, LocationBody(request.View));
        AppendReferenceSection(body, "PERCEIVED HISTORY", ViewReferenceHistoryBody(request.View));
        AppendReferenceSection(body, "RELEVANT BELIEFS", RawBeliefsBody(request.View));
        return body.ToString();
    }

    private static void AppendReferenceSection(StringBuilder body, string heading, string text)
    {
        if (body.Length > 0)
        {
            body.Append("\n\n");
        }

        body.Append("## ").Append(heading);
        if (text.Length > 0)
        {
            body.Append('\n').Append(text);
        }
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 7 stage 8 / DATA-MODEL 9.2: the reader close's prompt. The close is one omniscient
    /// paragraph synthesized from every position's channels; it is never fed back to a character (I-05) and it never
    /// decides a load-bearing outcome (the plan already did).
    /// </summary>
    public sealed record ClosePromptRequest(
        int StepIndex,
        string TempoId,
        string StopCondition,
        WritingStyle Style,
        IntensityRung Rung,
        IReadOnlyList<RenderRecord> Renders,
        string SceneText,
        string SceneLocationId,
        string? SceneLocationDescription,
        IReadOnlyList<PresentAgent> Present,
        string? SceneLocationLabel = null,
        IReadOnlyList<ContractOutcome>? ResolvedOutcomes = null);

    /// <summary>The close prompt: a system message and the ordered user message (STYLE, INTENSITY, STOP, SCENE, PLACE, PRESENT, MOMENT).</summary>
    public sealed record ClosePrompt(string SystemText, string Text);

    /// <summary>The architect-owned close renderer template (one reader-facing paragraph per moment).</summary>
    public const string CloseTemplate = """
        You write the omniscient SUMMARY of one storylet beat of a live ensemble drama.
        You are omniscient: you know every position's public, covert, and private text.
        Return exactly one short paragraph that summarises the storylet that was just played: what happened, with whom, and where.
        This is a RECAP, not prose: do not continue the scene, do not advance the moment, do not write the next beat, and do not re-tell the scene line by line.
        Use only the cast present and the place given. Do not address the reader.
        """;

    public static ClosePrompt BuildClose(ClosePromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Style);
        ArgumentNullException.ThrowIfNull(request.Rung);
        ArgumentNullException.ThrowIfNull(request.Renders);
        ArgumentNullException.ThrowIfNull(request.Present);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SceneLocationId);

        var body = new StringBuilder();
        body.Append("## STYLE").Append('\n')
            .Append("Perspective: ").Append(request.Style.Perspective)
            .Append(" | Tense: ").Append(request.Style.Tense).AppendLine();
        AppendList(body, "Directives", request.Style.DirectivesFor(request.Rung.Rung));
        AppendList(body, "Avoid", request.Style.Avoid);

        body.Append("\n## INTENSITY").Append('\n')
            .Append("Rung ").Append(request.Rung.Rung).Append(" (").Append(request.Rung.Label).Append("): ")
            .Append("scene=").Append(request.Rung.Directives.Scene)
            .Append("; tone=").Append(request.Rung.Directives.Tone)
            .Append("; focus=").Append(request.Rung.Directives.Focus)
            .Append("; heat=").Append(request.Rung.Directives.Heat)
            .AppendLine();

        body.Append("\n## STOP").Append('\n')
            .Append("Step ").Append(request.StepIndex)
            .Append(" at tempo ").Append(request.TempoId).AppendLine();
        body.Append("Stop condition: ").Append(request.StopCondition).AppendLine();

        // A5-03: the close is omniscient, so without the decision it closes whatever the prose happened to show. A
        // falls-flat step's closing paragraph read as a success and reinforced the contradiction between the reader's
        // page and the committed state.
        var outcomes = ContractBuilder.RenderOutcomes(request.ResolvedOutcomes);
        if (outcomes.Length > 0)
        {
            body.Append("\n## RESOLVED OUTCOME").Append('\n').Append(outcomes).AppendLine();
        }

        body.Append("\n## SCENE").Append('\n')
            .Append(request.SceneText.Trim()).AppendLine();

        body.Append("\n## PLACE").Append('\n')
            .Append("Location: ").Append(request.SceneLocationId).AppendLine();
        if (!string.IsNullOrWhiteSpace(request.SceneLocationLabel)
            && !string.Equals(request.SceneLocationLabel, request.SceneLocationId, StringComparison.Ordinal))
        {
            body.Append("Place: ").Append(request.SceneLocationLabel).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(request.SceneLocationDescription))
        {
            body.Append(request.SceneLocationDescription.Trim()).AppendLine();
        }

        body.Append("\n## PRESENT").AppendLine();
        foreach (var person in request.Present)
        {
            body.Append("- ").Append(person.DisplayName).Append(" (").Append(person.Role).AppendLine(")");
        }

        body.Append("\n## MOMENT").AppendLine();
        foreach (var render in request.Renders)
        {
            body.Append("POSITION ").Append(render.AgentId).AppendLine();
            body.Append("PUBLIC: ").Append(render.Public).AppendLine();
            foreach (var segment in render.Covert)
            {
                body.Append("COVERT [").Append(segment.ActionId).Append("]: ").Append(segment.Text).AppendLine();
            }

            if (render.Private.Length > 0)
            {
                body.Append("PRIVATE: ").Append(render.Private).AppendLine();
            }
        }

        body.Append("\nWrite the summary of this storylet now.");
        return new ClosePrompt(CloseTemplate.TrimEnd(), body.ToString().TrimEnd());
    }

    /// <summary>The lower-case configuration key of a section (the <c>EngineSettings.sectionBudgets</c> member name).</summary>
    public static string Name(DramaPromptSection section)
    {
        return section switch
        {
            DramaPromptSection.System => "system",
            DramaPromptSection.Anchor => "anchor",
            DramaPromptSection.Frame => "frame",
            DramaPromptSection.Self => "self",
            DramaPromptSection.Location => "location",
            DramaPromptSection.Bodies => "bodies",
            DramaPromptSection.History => "history",
            DramaPromptSection.Beliefs => "beliefs",
            DramaPromptSection.Speech => "speech",
            DramaPromptSection.Contract => "contract",
            DramaPromptSection.Style => "style",
            DramaPromptSection.Format => "format",
            _ => throw ConfigError($"unknown prompt section '{section}'."),
        };
    }

    /// <summary>The configured character budget of a section.</summary>
    public static int Budget(DramaPromptSection section, SectionBudgets budgets)
    {
        ArgumentNullException.ThrowIfNull(budgets);

        return section switch
        {
            DramaPromptSection.System => budgets.System,
            DramaPromptSection.Anchor => budgets.Anchor,
            DramaPromptSection.Frame => budgets.Frame,
            DramaPromptSection.Self => budgets.Self,
            DramaPromptSection.Location => budgets.Location,
            // D-123: the bodies block is short, one line per present character, and rides the location budget.
            DramaPromptSection.Bodies => budgets.Location,
            DramaPromptSection.History => budgets.History,
            DramaPromptSection.Beliefs => budgets.Beliefs,
            DramaPromptSection.Speech => budgets.Speech,
            DramaPromptSection.Contract => budgets.Contract,
            DramaPromptSection.Style => budgets.Style,
            DramaPromptSection.Format => budgets.Format,
            _ => throw ConfigError($"unknown prompt section '{section}'."),
        };
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 12.3: checks one section body against its budget and appends it. Every section is
    /// mandatory and no section is truncated; the first section over budget aborts the build with <c>DRAMA-BUD-001</c>.
    /// </summary>
    private static void Add(
        List<PromptSection> sections,
        DramaPromptSection section,
        string heading,
        string body,
        SectionBudgets budgets,
        string? diagnosticName = null)
    {
        var configName = Name(section);
        var budget = Budget(section, budgets);
        if (body.Length > budget)
        {
            var name = diagnosticName ?? configName;
            throw new DramaConfigurationException(
                "DRAMA-BUD-001",
                $"prompt section '{name}' is {body.Length} characters, over its budget of {budget} characters"
                + $" (EngineSettings.sectionBudgets.{configName}); shorten the content or raise the configured budget.");
        }

        sections.Add(new PromptSection(section, heading, body, budget));
    }

    /// <summary>
    /// What each section is FOR, printed under its heading. A heading like "MEMORY" does not tell a model
    /// whether it is background colour or the thing it must continue from; without that, the section is data the model
    /// has no instruction to use, and it does what it did before: re-invents the scene from the character's numbers.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> SectionPurpose =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [SettingAndTime.Heading] = SettingAndTime.Purpose,
            [SelfHeading] = "You, right now: your state, what you want, what draws you. Write from inside this.",
            [LocationHeading] = "Where you are and who is in the scene with you. Only these people are here.",
            [MemoryHeading] =
                "Your memory: what you personally experienced, newest first. Use it for continuity and voice, not to "
                + "reprint it; it is the past, not this moment (the LOCATION section alone says where you are now). The "
                + "newest beat is in full and older beats are shorter memories.",
            [BeliefsHeading] =
                "What you currently believe. A belief can be wrong; you act on what you believe, not on what is true.",
            [ContractHeading] =
                "What the engine has already decided this moment contains. Deliver every must-include as something that "
                + "happens on the page; obey every must-not.",
            [StyleHeading] = "How to write it: voice, tense, and the intensity this beat requires.",
            [FormatHeading] = "The exact output shape. Return nothing outside it.",
        };

    private static string Join(IReadOnlyList<PromptSection> sections)
    {
        var text = new StringBuilder();
        var first = true;
        foreach (var section in sections)
        {
            // The system block is the system message; repeating it here sent the model its own instructions twice.
            if (string.Equals(section.Heading, SystemHeading, StringComparison.Ordinal))
            {
                continue;
            }

            if (!first)
            {
                text.Append("\n\n");
            }

            first = false;
            text.Append("## ").Append(section.Heading);
            if (SectionPurpose.TryGetValue(section.Heading, out var purpose))
            {
                text.Append('\n').Append(purpose);
            }

            if (section.Body.Length > 0)
            {
                text.Append('\n').Append(section.Body);
            }
        }

        return text.ToString();
    }

    private static string SystemBody(RenderPromptRequest request)
    {
        var body = new StringBuilder(string.Format(
            CultureInfo.InvariantCulture,
            RendererTemplate,
            request.View.Self.DisplayName,
            request.View.Self.Role,
            request.Voice).TrimEnd());

        // D-378 / D-527 Phase 5: every position contract carries explicit persisted private word and sentence targets.
        // The renderer template states the ordinary 20-80 / two-sentence cap; when a position's contract carries a
        // different target (such as a return, watcher POV, or tuned EngineSettings.privateTarget), state it once after
        // the template so this block is the single active sentence/word instruction.
        var target = RequirePrivateWordTarget(request.Contract);
        var sentences = RequirePrivateSentenceTarget(request.Contract);
        if (target != ContractBuilder.PrivateWordTarget
            || sentences != ContractBuilder.DefaultPrivateSentenceTarget)
        {
            body.AppendLine().AppendLine();
            body.Append("PRIVATE LENGTH OVERRIDE: ").Append(target.Min).Append('-').Append(target.Max)
                .Append(" words across ").Append(sentences.Min).Append('-').Append(sentences.Max)
                .Append(" sentences for this position. This replaces every earlier private-length sentence limit.")
                .AppendLine();
            body.Append("Keep the private in this character's own interior: no public scene rewrite, no other character's ")
                .Append("actions, no dialogue exchange. Stay within the configured word and sentence range.");
        }

        // D-417: the concealed watcher's covert is his own first-person sight; the generic cast rule that a position
        // must not retell the shared scene does not apply to this hidden cover. The clause limits still come from the
        // watcher's contract.
        if (IsWatcherCover(request.Contract))
        {
            body.AppendLine().AppendLine();
            body.Append(WatcherCoverRule);
        }

        // What story this is. The characters know they are at a party in a house they are staying in; without this they
        // know only the room they are standing in, which is why every scene used to render as a generic bedroom.
        var premise = request.View.Setup.Premise;
        if (premise is not null)
        {
            body.AppendLine().AppendLine();
            body.Append("Where you are in the story: ").Append(premise.Plot).AppendLine();
            body.Append("The place: ").Append(premise.World).AppendLine();
            body.Append("The span: ").Append(premise.TimeFrame);

            // D-499: the premise's authored Goals/Conflicts are scenario-designer notes and never reach the writer; the
            // moment's direction is the CONTRACT, the scene frame and the state.
        }

        // The prologue is the step that establishes the people and the place instead of continuing a moment nobody has
        // been told about. It is the step KIND that says so, never a counter: the two can no longer disagree.
        if (request.IsPrologue)
        {
            body.AppendLine().AppendLine();
            body.Append(
                "This is the prologue. Introduce these people and this place: who they are, how they fit into the world "
                + "they are in, and the situation they are in now. Ground the scene in the setting and in the state their "
                + "relationships are actually in, and let anything that might happen later sit quietly in the background. "
                + "Establish, do not advance. Do not begin as though a scene is already underway.");

            // The scenario's authored direction for the opening period: it says how the established situation is to be
            // written (the marriage as it is, routines, what to foreshadow). Direction to follow, not a must-include.
            if (!string.IsNullOrWhiteSpace(request.View.Setup.OpeningGuidanceText))
            {
                body.AppendLine().AppendLine();
                body.Append("The scenario's direction for this opening (follow it; do not contradict it): ")
                    .Append(request.View.Setup.OpeningGuidanceText.Trim());
            }
        }

        body.AppendLine().AppendLine();
        body.Append(ResolvedIntensityContract(request.Rung, IsWatcherCover(request.Contract)));

        return body.ToString();
    }

    /// <summary>
    /// D-135 section 3.5: what the character is wearing, from the folded garment state, with the authored wardrobe prose
    /// so the writer knows what each article IS. A removed article is printed as taken off, so the character never
    /// re-wears it by accident. No recorded garment renders no block at all — the prompt invents no clothing.
    /// </summary>
    private static void AppendWardrobe(StringBuilder body, IReadOnlyList<WornGarment>? wardrobe)
    {
        if (wardrobe is not { Count: > 0 })
        {
            // 2026-12-09 (writer night 6ecf26ac step 1): with NO recorded garment the writer invented "the evening dress
            // she'd put on for the night - the deep green one", and the verifier flagged the wardrobe regression against
            // the empty state. No block is not the same as no instruction: say the state carries no garment and forbid the
            // invention, so the prose cannot change clothes the state never recorded.
            body.AppendLine(
                "No garment change is recorded in this session: do not put on, change, or name a garment as if it were "
                + "recorded. Describe only what the scene itself already establishes.");
            return;
        }

        body.AppendLine("You are wearing (state of dress from the session's wardrobe state):");
        foreach (var article in wardrobe)
        {
            body.Append("- ").Append(article.Article).Append(": ").Append(article.Garment);
            if (!string.IsNullOrWhiteSpace(article.Description))
            {
                body.Append(" — ").Append(article.Description.Trim());
            }

            // A REMOVED ARTICLE PRINTS NO FIT DETAIL (2026-12-08, session ad34b608 step 13): the detail is the last
            // ON-body state, and printing it beside "[taken off]" made the writer re-use it as current clothing.
            if (article.State != GarmentWearState.Removed && !string.IsNullOrWhiteSpace(article.Detail))
            {
                body.Append(" (").Append(article.Detail.Trim()).Append(')');
            }

            if (article.State == GarmentWearState.Removed)
            {
                body.Append(" [taken off this scene]");
            }

            body.AppendLine();
        }

        body.AppendLine();
    }

    private static string SelfBody(
        ActorFrame frame,
        string? selfDescription = null,
        IReadOnlyList<DimensionBandWord>? dimensionBands = null,
        bool rawState = false,
        string? motiveNote = null)
    {
        var body = new StringBuilder();

        // D-172: the character knows their own body. The appearance is the character's own knowledge; it is not a
        // perception of another (those are gated), and it is not a sensation (that stays in BODIES).
        if (!string.IsNullOrWhiteSpace(selfDescription))
        {
            body.Append("You look like: ").Append(selfDescription.Trim()).AppendLine().AppendLine();
        }

        // B-193 section 8.2: the operator's genesis choice, not just the numbers it sampled. The preset name alone is an
        // id the model cannot read; the lines carry the pinned preset's own description ("Personality (wife.uninhibited):
        // Acts on desire; low restraint."), so the character is written as the person the review screen accepted.
        if (frame.Preset.Count > 0)
        {
            body.AppendLine("Who this character is (the genesis selection this session runs on):");
            foreach (var line in frame.Preset)
            {
                body.Append("- ").AppendLine(line);
            }

            body.AppendLine();
        }

        AppendWardrobe(body, frame.Wardrobe);

        if (frame.Dims.Count > 0)
        {
            if (rawState)
            {
                // The verifier's structured view reference keeps the self frame's complete numeric state (D-500 4.7);
                // this branch is never the writer prompt's SELF section.
                body.Append("State: ").AppendLine(JoinPairs(frame.Dims));
            }
            else
            {
                // D-506: the writer reads the state in words (the same DimensionBandLexicon/D-496 lines the scene's
                // STATE IN WORDS renders), never the raw affect.<key>= / need.<key>= table. A missing lexicon is a
                // configuration error, not a fallback to raw keys; the state the engine reads for its gates is kept.
                if (dimensionBands is null || dimensionBands.Count == 0)
                {
                    throw ConfigError(
                        $"agent '{frame.DisplayName}' ({frame.AgentId}) carries state dimensions but the position prompt "
                        + "has no dimension-bands lexicon (EngineSettings/dimension-bands); the writer SELF section will "
                        + "not render raw state keys or invent band words.");
                }

                var stateInWords = DimensionBandLexicon.Lines(frame.Dims, dimensionBands);
                if (!string.IsNullOrWhiteSpace(stateInWords))
                {
                    body.Append("State in words:").AppendLine().AppendLine(stateInWords);
                }
            }
        }

        // D-618 Phase 3a: her own primary motive in words — the authored reason description plus its strength phrase.
        // Private to her SELF (the verifier reference keeps raw state and never gets it); never a fact or a spoken line.
        if (!string.IsNullOrWhiteSpace(motiveNote))
        {
            body.AppendLine();
            body.AppendLine("MOTIVES (a private reason — it colours what this character thinks and does; never a line to say)");
            foreach (var line in motiveNote.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                body.Append("- ").AppendLine(line);
            }

            body.AppendLine();
        }

        if (frame.Enums.Count > 0)
        {
            body.Append("Enums: ").AppendLine(JoinPairs(frame.Enums));
        }

        AppendList(body, "Desires", frame.Desires);
        AppendList(body, "Fantasies", frame.Fantasies);
        AppendList(body, "Attractions", frame.Attractions);
        AppendList(body, "Trait tags", frame.TraitTags);

        var hard = new List<string>();
        var soft = new List<string>();
        foreach (var limit in frame.Limits)
        {
            if (limit.Hard)
            {
                hard.Add(limit.Tag);
            }
            else
            {
                soft.Add(limit.Tag);
            }
        }

        AppendList(body, "Hard limits", hard);
        AppendList(body, "Soft limits", soft);

        // D-387: the storylet-level Intentions list is the selector's internal scoring table (storylet id + agenda tag +
        // strength). The selector and the journal keep it; the writer's SELF is the character's writable wants — the
        // Desires/Fantasies/Attractions/state above — not the catalog that produced the draw.
        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// D-123 (2026-11-28): THE BODIES IN THIS SCENE block. One line per present character, in words, from the body the cast
    /// snapshot carries (projected at session creation from the profile's own strings). The self line falls back to the nearest
    /// authored level of the seeded band when the profile is empty; a character with neither gets NO line, because the block's
    /// job is to describe the bodies in the room, not to invent them. It never prints a number.
    /// </summary>
    private static string BodiesBody(ActorView view)
    {
        var body = new StringBuilder();

        foreach (var member in view.Setup.Cast)
        {
            var isSelf = string.Equals(member.AgentId, view.AgentId, StringComparison.Ordinal);
            var isPresent = isSelf
                || view.Present.Any(present => string.Equals(present.AgentId, member.AgentId, StringComparison.Ordinal));
            if (!isPresent)
            {
                continue;
            }

            if (!isSelf)
            {
                // D-172: another agent's body is in this prompt only when the character has seen it (the recorded
                // wardrobe exposes it). A clothed body is not a knowledge this character holds.
                var presentEntry = view.Present.FirstOrDefault(present =>
                    string.Equals(present.AgentId, member.AgentId, StringComparison.Ordinal));
                if (presentEntry is not null && !presentEntry.BodyExposed)
                {
                    continue;
                }
            }

            var line = member.Body;
            if (string.IsNullOrWhiteSpace(line) && isSelf)
            {
                line = SelfBandFallback(view);
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            body.Append(isSelf ? "You (" : member.DisplayName + " (")
                .Append(member.Role)
                .Append("): ")
                .AppendLine(line);
        }

        return body.ToString().TrimEnd();
    }

    private static string? SelfBandFallback(ActorView view)
    {
        var profileWords = new Dictionary<string, string?>(StringComparer.Ordinal);
        var bands = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (_, dimension) in CharacterBodyProjection.Lines)
        {
            if (view.Self.Dims.TryGetValue(dimension, out var value))
            {
                bands[dimension] = value;
            }
        }

        return CharacterBodyProjection.Line(profileWords, bands);
    }
    private static string LocationBody(ActorView view)
    {
        var body = new StringBuilder();
        if (view.LocationId is null)
        {
            body.Append("This character is not at a location.");
        }
        else
        {
            body.Append("Location: ").Append(view.LocationId).AppendLine();

            // The prose-first label, alongside the stable id. "trailer-home" is a key; "Husband and Wife Trailer" is
            // the place the model should be describing. Keep both: the id is what state and movement use.
            var here = view.Setup.Locations.FirstOrDefault(location =>
                string.Equals(location.Id, view.LocationId, StringComparison.Ordinal));
            if (here is not null
                && !string.IsNullOrWhiteSpace(here.Label)
                && !string.Equals(here.Label, view.LocationId, StringComparison.Ordinal))
            {
                body.Append("Place: ").Append(here.Label).AppendLine();
            }

            if (here is not null && here.Description.Length > 0)
            {
                body.Append(here.Description).AppendLine();
            }

            // The voyeur flag is resolved from this character's encounter profile at session creation (the same
            // Voyeurism > 45 rule the RP path uses). It is carried on the setup cast and snapshotted with the session.
            var voyeur = view.Setup.Cast
                .FirstOrDefault(member => string.Equals(member.AgentId, view.AgentId, StringComparison.Ordinal))
                ?.Voyeur == true;
            if (here?.VoyeurDescription is { Length: > 0 } hidden && voyeur)
            {
                body.AppendLine();
                // D-370 (2026-12-14, session 90ce0319 step 7): the authored `voyeurDescription` is the room's hidden
                // vantage, not a second location the character has already entered. The old bare label let the writer
                // begin inside the utility room while the verifier (correctly reading "Location: den") treated that
                // movement and its access panel as knowledge outside the view. State the spatial frame explicitly:
                // this is what the character can reach/see from this room, and reaching it is part of the beat.
                body.AppendLine("Hidden vantage OF THIS ROOM (what you can reach and see from here; entering it is part of this beat, not somewhere you already are):");
                body.AppendLine(hidden);
            }

            if (view.Present.Count == 0)
            {
                body.Append("Present: no one else.");
            }
            else
            {
                body.Append("Present: ");
                for (var i = 0; i < view.Present.Count; i++)
                {
                    if (i > 0)
                    {
                        body.Append(", ");
                    }

                    body.Append(view.Present[i].DisplayName)
                        .Append(" (")
                        .Append(view.Present[i].Role)
                        .Append(')');
                }
            }

            // What this character BELIEVES about everyone else. The truth is deliberately absent: a character who cannot
            // see someone reads their last sighting, decayed by beats ("you believe Ken is in the living room; you have
            // not seen him for four beats"), and a character who never saw them knows nothing. The old module leaked the
            // true location here at confidence 35; this line can only ever say what the view holds.
            AppendBelievedPresence(body, view);

            // Where else the house has, and that going there is a thing a character may do. Movement needs destinations the
            var elsewhere = view.Setup.Locations
                .Where(location => !string.Equals(location.Id, view.LocationId, StringComparison.Ordinal))
                .Select(location => location.Label)
                .ToList();
            if (elsewhere.Count > 0)
            {
                body.AppendLine();
                body.Append("You could go to: ").Append(string.Join(", ", elsewhere))
                    .Append(". Going somewhere else is something you can do in this moment.");
            }
        }

        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// The believed-presence lines of the LOCATION section: for every other character this one cannot see, where they
    /// think that person is and how stale the belief is. A sighted character is already in the Present list, so nothing
    /// is said twice; an unknown one is said plainly as unknown. The heading says it is a belief, never the truth.
    /// </summary>
    private static void AppendBelievedPresence(StringBuilder body, ActorView view)
    {
        if (view.BelievedPresence.Count == 0)
        {
            return;
        }

        var lines = new List<string>();
        foreach (var belief in view.BelievedPresence)
        {
            if (string.Equals(belief.Source, PresenceSources.Sight, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(belief.Source, PresenceSources.Unknown, StringComparison.Ordinal))
            {
                lines.Add($"- You do not know where {belief.DisplayName} is.");
                continue;
            }

            var place = PlaceLabel(view.Setup, belief.LocationId);
            if (belief.BeatsSinceSighting is not { } beats)
            {
                // A last-known entry always carries the beats since its sighting; a view that says otherwise is a bug,
                // not a value to default (there is no fallback in the believed-presence derivation).
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"believed presence for '{belief.TargetAgentId}' is source '{belief.Source}' with no beats since the "
                    + "sighting; a last-known belief must say how stale it is.");
            }

            var unit = beats == 1 ? "beat" : "beats";
            // D-500 (2026-12-19): the writer gets the natural belief, not the state-table confidence percentage. The raw
            // BelievedPresence record (with confidence) remains in the structured view for the verifier.
            lines.Add(
                $"- You believe {belief.DisplayName} is at {place}; you have not seen them for {beats} {unit}.");
        }

        if (lines.Count == 0)
        {
            return;
        }

        body.AppendLine().AppendLine("Where you believe everyone else is (your belief, not the truth):");
        foreach (var line in lines)
        {
            body.AppendLine(line);
        }
    }

    /// <summary>The prose label of a place, or its id when the setup authored none.</summary>
    private static string PlaceLabel(ScenarioSetup setup, string? locationId)
    {
        if (locationId is null)
        {
            return "an unknown place";
        }

        foreach (var location in setup.Locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(location.Label))
            {
                return location.Label;
            }
        }

        return locationId;
    }

    private const string ExcerptTruncationMarker = "\u2026";
    private const string OmittedMemoryMarker = "Earlier memories are not shown here.";

    /// <summary>
    /// D-500 / D-501 (2026-12-19): the writer's MEMORY body. It renders this character's own <see cref="ActorMemory"/>
    /// as prose, newest first: the configured number of recent experienced beats in full, then the configured number of
    /// older beats as deterministic sentence-boundary excerpts. The reader summary, raw facts, other actors' private/covert
    /// material and the verifier's raw view reference are never part of this body.
    /// <para>
    /// Full recent entries are never silently truncated: if they alone exceed the configured history budget, the section
    /// Add fails with DRAMA-BUD-001 naming the memory section. Older excerpts may be deterministically omitted with an
    /// honest marker when they do not fit; that is the same trimming rule the old fact history used.
    /// </para>
    /// </summary>
    private static string MemoryBody(RenderPromptRequest request, int budget)
    {
        var memory = request.Memory!;
        var renderable = memory.Entries.Where(HasRenderableText).ToList();
        if (renderable.Count == 0)
        {
            return string.Empty;
        }

        var tiers = request.Timeframe.HistoryWindow.Memory;
        if (tiers is null)
        {
            throw ConfigError("TimeframeProfile.historyWindow.memory is required for writer memory; there is no code default.");
        }

        if (tiers.FullRecentBeats < 1 || tiers.ExcerptOlderBeats < 0 || tiers.ExcerptSentences < 1 || tiers.ExcerptMaxChars < 1)
        {
            throw ConfigError(
                "TimeframeProfile.historyWindow.memory is invalid for writer memory: fullRecentBeats and excerptSentences "
                + "must be at least 1, excerptOlderBeats must be non-negative, and excerptMaxChars must be at least 1.");
        }

        var fullCount = Math.Min(tiers.FullRecentBeats, renderable.Count);
        var fullEntries = renderable.Take(fullCount).ToList();
        var olderCandidates = renderable
            .Skip(fullCount)
            .Take(tiers.ExcerptOlderBeats)
            .ToList();

        var body = new StringBuilder();
        for (var index = 0; index < fullEntries.Count; index++)
        {
            if (body.Length > 0)
            {
                body.Append("\n\n");
            }

            body.Append(FormatFullMemory(fullEntries[index], index == 0));
        }

        var shownOlder = 0;
        for (var index = 0; index < olderCandidates.Count; index++)
        {
            var excerpt = ExcerptText(olderCandidates[index], tiers);
            var omittedWouldMarker = renderable.Count > fullCount + shownOlder + 1;
            var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + OmittedMemoryMarker.Length : 0);
            if (body.Length + needed > budget)
            {
                break;
            }

            body.Append("\n\n").Append(excerpt);
            shownOlder++;
        }

        if (renderable.Count > fullCount + shownOlder)
        {
            body.Append("\n\n").Append(OmittedMemoryMarker);
        }

        return body.ToString();
    }

    private static bool HasRenderableText(MemoryEntry entry)
        => !string.IsNullOrWhiteSpace(entry.SceneText)
            || !string.IsNullOrWhiteSpace(entry.OwnPublicText)
            || entry.CovertTexts.Any(text => !string.IsNullOrWhiteSpace(text))
            || !string.IsNullOrWhiteSpace(entry.PrivateText)
            || entry.PerceivedHighlights.Any(text => !string.IsNullOrWhiteSpace(text));

    private static string FormatFullMemory(MemoryEntry entry, bool mostRecent)
    {
        var body = new StringBuilder(mostRecent ? "Most recent beat (full):" : "Previous beat (full):");
        AppendMemorySegment(body, "What you saw:", entry.SceneText);
        AppendMemorySegment(body, "Your own part:", entry.OwnPublicText);
        AppendMemorySegment(body, "What you did unseen:", string.Join("\n\n", entry.CovertTexts.Where(text => !string.IsNullOrWhiteSpace(text))));
        AppendMemorySegment(body, "What you thought:", entry.PrivateText);
        AppendMemorySegment(body, "What stands out in your memory:", string.Join("\n", entry.PerceivedHighlights.Where(text => !string.IsNullOrWhiteSpace(text))));
        return body.ToString();
    }

    private static void AppendMemorySegment(StringBuilder body, string label, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        body.Append("\n\n").Append(label).Append('\n').Append(text.Trim());
    }

    private static string ExcerptText(MemoryEntry entry, MemoryWindow tiers)
    {
        var text = string.Join(" ", new[]
            {
                entry.SceneText,
                entry.OwnPublicText,
                string.Join(" ", entry.CovertTexts),
                entry.PrivateText,
                string.Join(" ", entry.PerceivedHighlights),
            }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return "Earlier memory (condensed): " + CondenseExcerpt(text, tiers.ExcerptSentences, tiers.ExcerptMaxChars);
    }

    private static string CondenseExcerpt(string text, int maxSentences, int maxChars)
    {
        var normalized = NormalizeWhitespace(text);
        if (normalized.Length == 0)
        {
            return string.Empty;
        }

        if (maxChars < ExcerptTruncationMarker.Length)
        {
            throw ConfigError("TimeframeProfile.historyWindow.memory.excerptMaxChars is too small to hold the deterministic truncation marker.");
        }

        var sentenceCut = SentenceCut(normalized, maxSentences);
        var truncated = sentenceCut >= 0;
        var excerpt = truncated ? normalized[..sentenceCut].TrimEnd() : normalized;

        if (maxChars - ExcerptTruncationMarker.Length < 1)
        {
            return ExcerptTruncationMarker[..maxChars];
        }

        if (excerpt.Length + ExcerptTruncationMarker.Length > maxChars)
        {
            var limit = maxChars - ExcerptTruncationMarker.Length;
            var cut = excerpt[..limit];
            var lastSpace = cut.LastIndexOf(' ');
            if (lastSpace > 0)
            {
                cut = cut[..lastSpace];
            }

            excerpt = cut.TrimEnd();
            truncated = true;
        }

        return truncated ? excerpt + ExcerptTruncationMarker : excerpt;
    }

    private static string NormalizeWhitespace(string text)
    {
        var body = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var character in text)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = body.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                body.Append(' ');
                pendingSpace = false;
            }

            body.Append(character);
        }

        return body.ToString().Trim();
    }

    /// <summary>The index where the first <paramref name="maxSentences"/> sentences end, or -1 when the whole text fits.</summary>
    private static int SentenceCut(string text, int maxSentences)
    {
        if (maxSentences <= 0)
        {
            return 0;
        }

        var sentences = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] is not ('.' or '!' or '?'))
            {
                continue;
            }

            var end = index;
            while (end + 1 < text.Length && text[end + 1] is '.' or '!' or '?')
            {
                end++;
            }

            // A sentence terminator followed by whitespace (or the end) closes a sentence. This is deterministic and is
            // only for condensing older memories; it never rewrites the full recent beat.
            if (end + 1 < text.Length && !char.IsWhiteSpace(text[end + 1]))
            {
                continue;
            }

            sentences++;
            if (sentences == maxSentences)
            {
                return end + 1 < text.Length ? end + 1 : -1;
            }

            index = end;
        }

        return -1;
    }

    /// <summary>
    /// D-500 4.7 (2026-12-19): the verifier's complete raw perceived history, rendered from the structured view. Unlike
    /// the writer's MEMORY, this keeps every perceived fact segment with its step/channel metadata and every clock marker;
    /// it is never budget-trimmed and never scraped from a writer section.
    /// </summary>
    private static string ViewReferenceHistoryBody(ActorView view)
    {
        if (view.PerceivedHistory.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<string>(view.PerceivedHistory.Count);
        foreach (var segment in view.PerceivedHistory)
        {
            switch (segment)
            {
                case ViewFactSegment fact:
                    lines.Add(FormatFact(fact.Fact, view.CastNames, view.FactHints));
                    break;

                case ViewClockMarker marker:
                    lines.Add($"-- clock {marker.ClockMinute} (step {marker.StepIndex}) --");
                    break;

                default:
                    throw ConfigError($"unknown view segment '{segment.GetType().Name}'.");
            }
        }

        return string.Join("\n", lines);
    }

    /// <summary>
    /// One history line. It carries no text the view does not hold: a fact is rendered as its id and its sorted args,
    /// with the channel named when it is not public. Decimal values use the invariant culture, so two runs are
    /// identical.
    /// </summary>
    public static string FormatFact(Fact fact, IReadOnlyDictionary<string, string> castNames, IReadOnlyDictionary<string, string> factHints)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ArgumentNullException.ThrowIfNull(castNames);
        ArgumentNullException.ThrowIfNull(factHints);

        // A history the model cannot read is not context. "[step 7 @ 154] forbidden-touch (a=e5043e83…, b=4a3e7417…)"
        // is a database row rendered as an equation. The line names the people in the cast's own names, states the fact
        // type's own sentence, quotes whatever the fact carries that is not a person (the secret that was told, the words
        // that were used), and puts the time last as a reference rather than leading with it.
        var named = new List<string>();
        var carried = new List<string>();
        foreach (var pair in fact.Args)
        {
            var value = FormatArg(pair.Value, fact.FactTypeId, pair.Key);
            if (castNames.TryGetValue(value, out var name))
            {
                if (!named.Contains(name))
                {
                    named.Add(name);
                }

                continue;
            }

            carried.Add(value);
        }

        var line = new StringBuilder();
        if (named.Count > 0)
        {
            line.Append(string.Join(" and ", named)).Append(": ");
        }

        line.Append(factHints.TryGetValue(fact.FactTypeId, out var hint) ? hint : fact.FactTypeId);

        if (carried.Count > 0)
        {
            line.Append(" \u2014 \"").Append(string.Join(" / ", carried)).Append('"');
        }

        line.Append(ChannelSuffix(fact.Channel));
        line.Append(" (step ").Append(fact.StepIndex).Append(" @ ").Append(fact.ClockMinute).Append(')');
        return line.ToString();
    }

    private static string ChannelSuffix(string channel)
    {
        return channel switch
        {
            FactChannels.Public => string.Empty,
            FactChannels.Covert => " [covert]",
            FactChannels.Private => " [private]",
            FactChannels.Backstory => " [backstory]",
            _ => throw ConfigError($"fact channel '{channel}' is not a renderable channel (ARCHITECTURE-V2 section 12.1)."),
        };
    }

    /// <summary>
    /// A fact argument as text. A fact read back through the journal has its args deserialised as <see cref="JsonElement"/>
    /// rather than as CLR strings and decimals, so accepting only <c>string</c> and <c>decimal</c> threw as soon as a
    /// replayed fact reached a prompt - "fact arg value 'Dean' must be a string or decimal" - even though the value was a
    /// string. All three shapes are the same two types.
    /// </summary>
    /// <summary>
    /// The scene as it stands this step, appended to a later rendering position's prompt so it continues the same moment
    /// instead of inventing a parallel one. The positions of one beat share a place and a time: the first renders the
    /// initiator's action, and everyone after it answers what was actually written.
    /// </summary>
    public static string SceneSoFarSection(string text, bool perceiveThroughHiddenVantage = false) =>
        "\n\nSCENE SO FAR (this same moment, already written by the characters who acted before you)\n" + text
        + (perceiveThroughHiddenVantage
            ? "\n\nThis page is EVENT CONTINUITY ONLY, not what the hidden watcher can see or hear. Use it for the "
                + "current staging - where each body is now and how the pose changed since the previous page - and keep "
                + "the cover to what his hidden vantage gives him. His hidden vantage is the only source of his sensory "
                + "detail: do not import its close-up actions, gestures, clothing, body detail, faces, expressions, mouths "
                + "or words into his cover unless his vantage supplies them. Keep the event continuous, but write only "
                + "the part his hiding place exposes and what it hides."
            : "\n\nContinue this exact scene: the same room, the same minute, the same conversation. Do not start a new scene, "
                + "do not move anyone, and do not repeat what has already happened.");

    private static string FormatArg(object value, string factTypeId, string argKey)
    {
        return value switch
        {
            string text => text,
            decimal number => Decimal(number),
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString()!,
            JsonElement element when element.ValueKind == JsonValueKind.Number => Decimal(element.GetDecimal()),
            _ => throw ConfigError(
                $"fact type '{factTypeId}' arg '{argKey}' is {FactArgs.Describe(value)}; DATA-MODEL 6.3 allows a string "
                + "or decimal fact argument only (source: prompt rendering)."),
        };
    }

    /// <summary>D-500: the writer's BELIEFS body is natural language, not the state table.</summary>
    private static string BeliefsBody(ActorView view)
        => BeliefWriter.Render(view);

    /// <summary>
    /// D-500 4.7: the verifier's complete raw beliefs (proposition key, value, confidence, level, about, pretence, source
    /// fact id). This formatter remains ONLY on the verifier view-reference path; the writer receives
    /// <see cref="BeliefWriter.Render"/> instead.
    /// </summary>
    private static string RawBeliefsBody(ActorView view)
    {
        if (view.Beliefs.Count == 0)
        {
            return string.Empty;
        }

        var body = new StringBuilder();
        foreach (var belief in view.Beliefs.OrderBy(candidate => candidate.PropositionKey, StringComparer.Ordinal))
        {
            body.Append(belief.PropositionKey)
                .Append(" = ").Append(belief.BelievedValue ? "true" : "false")
                .Append(" (confidence ").Append(Decimal(belief.Confidence))
                .Append(", level ").Append(belief.Level);

            if (belief.AboutAgentId is not null)
            {
                body.Append(", about ").Append(belief.AboutAgentId);
            }

            if (belief.Pretence.Length > 0)
            {
                body.Append(", pretence: ").Append(belief.Pretence);
            }

            if (belief.SourceFactId is not null)
            {
                body.Append(", source ").Append(belief.SourceFactId);
            }

            if (!string.IsNullOrWhiteSpace(belief.Evidence))
            {
                body.Append(", evidence: ").Append(belief.Evidence);
            }

            body.AppendLine(")");
        }

        return body.ToString().TrimEnd();
    }

    private static string ContractBody(BeatContract contract, IntensityRung rung, bool includeMustInclude)
    {
        // The rung is the beat's required intensity, not only a cap to stay under (D-418, the legacy resolved-intensity
        // contract). The STYLE section carries the rung's descriptions in full; this anchors the floor as a contract.
        var body = new StringBuilder();
        body.Append("Required intensity: rung ").Append(rung.Rung).Append(" (").Append(rung.Label)
            .Append("); rung ").Append(rung.Rung)
            .Append(" is the floor, not a ceiling. Write this beat at rung ").Append(rung.Rung)
            .Append(" — the STYLE section says what it permits.")
            .AppendLine();

        // The tempo word band is the SCENE's measure, not the position's: the position writes interiority only and the
        // shared scene is the public prose. Stating the contract's 200-400 here is what made a render fill its private
        // channel to the floor. The enforceable private target replaces it for this prompt.
        // D-316 / D-527 Phase 5: every position contract carries explicit persisted private word and sentence targets.
        var privateTarget = RequirePrivateWordTarget(contract);
        var sentenceTarget = RequirePrivateSentenceTarget(contract);
        body.Append("Private words: ").Append(privateTarget.Min).Append('-')
            .Append(privateTarget.Max);
        if (sentenceTarget.Min == 1 && sentenceTarget.Max == 2)
        {
            body.Append(" (at most two sentences; only what this character wants, fears or decides right now). The scene "
                + "carries the beat's length; do not pad the private segment.");
        }
        else
        {
            body.Append("; sentences: ").Append(sentenceTarget.Min).Append('-').Append(sentenceTarget.Max)
                .Append("; only what this character wants, fears or decides right now. The scene carries the beat's length; "
                    + "do not pad the private segment.");
        }
        body.AppendLine();
        // D-179: the position prompt does NOT carry the shared scene's must-include (the scene's direction and its
        // private why); it carries the guardrails and the resolved outcomes. The scene prompt keeps the must-include.
        // D-378: a position's PrivateDirectives are actor-owned, not shared scene direction. They are present only for
        // the character whose interior they describe, so the husband's witnessed knowledge and pretended ignorance
        // survive D-179 without leaking the wife's directives into his prompt.
        if (contract.PrivateDirectives is { Count: > 0 } privateDirectives)
        {
            body.AppendLine();
            body.AppendLine("Private must include:");
            foreach (var directive in privateDirectives)
            {
                body.Append("- ").AppendLine(directive);
            }
        }
        // D-316: a WATCHER position is the exception to D-179 — its must-include is its own instruction (what he sees,
        // how it reaches him, that the private carries how it lands), and it never carries another character's direction.
        body.Append(ContractBuilder.Render(contract, includeWordTarget: false, includeMustInclude: includeMustInclude).TrimEnd());
        return body.ToString().TrimEnd();
    }

    private static string StyleBody(WritingStyle style, IntensityRung rung, bool watcherCover)
    {
        var body = new StringBuilder();
        // D-417 / D-418: the watcher cover and private are first person and present tense (and the cover rule already
        // says so). The room's WritingStyle is third/past; restating it in a watcher prompt contradicts the contract.
        body.Append("Perspective: ").Append(watcherCover ? "first" : style.Perspective)
            .Append(" | Tense: ").Append(watcherCover ? "present" : style.Tense)
            .AppendLine();

        // The shared style's "Advance the scene forward. Move between locations" is a character/story instruction; a
        // watcher is fixed to one hiding place and one angle, so it would pull the cover toward a walk. "Stay inside
        // this character's perceptions" remains correct for him.
        var styleDirectives = watcherCover
            ? style.DirectivesFor(rung.Rung).Where(directive => !directive.Contains(
                "Move between locations",
                StringComparison.Ordinal))
            : style.DirectivesFor(rung.Rung);
        AppendList(body, "Directives", styleDirectives.ToList());
        AppendList(body, "Avoid", style.Avoid);

        var directives = rung.Directives;
        body.Append("Rung ").Append(rung.Rung).Append(" (").Append(rung.Label).Append("): ")
            .Append("scene=").Append(directives.Scene)
            .Append("; prose=").Append(directives.Prose)
            .Append("; voice=").Append(directives.Voice)
            .Append("; tone=").Append(directives.Tone)
            .Append("; focus=").Append(directives.Focus)
            .Append("; heat=").Append(directives.Heat)
            .AppendLine();

        // D-506: the rung-3 "avoid graphic anatomical descriptions" wording and an explicit act contract's required
        // body words must not contradict; state the precedence in the prompt, without editing the authored rung text.
        if (rung.Rung == 3)
        {
            body.AppendLine(ActTermsStylePrecedence);
        }

        AppendList(body, "Rules of thumb", rung.RulesOfThumb);
        AppendList(body, "Heat avoid", rung.Avoid);

        return body.ToString().TrimEnd();
    }

    private static string FormatBody(ChannelFormat format, BeatContract contract)
    {
        var body = new StringBuilder();
        body.AppendLine("Return exactly these channel segments, in this order, and nothing else:");

        // ARCHITECTURE-V2 12.1a makes the scene render the only writer of the public channel, but ChannelParser requires
        // exactly one <public> segment (CH-001), so a position prompt must still ask for one. RepairLoop discards the
        // position's public and stores the shared scene's public on its RenderRecord instead, so the prompt must say so:
        // otherwise the model does its real work in a segment the reader never sees (live session c3fbb651: every
        // position came back with an empty private channel and its material was thrown away).
        body.Append('<').Append(format.PublicTag).Append(">...</").Append(format.PublicTag)
            .AppendLine(">  - exactly one public segment, structurally required. THIS SEGMENT IS IGNORED: the shared scene "
                + "is the public channel and has already been written by another writer. Keep it to one short line (or a "
                + "repeat of the scene); never put this character's own writing here.");
        body.Append('<').Append(format.CovertTag).Append(" id=\"<action id>\">...</").Append(format.CovertTag)
            .AppendLine(">  - one segment per hidden action this character takes: something they do that others may not notice.");

        if (contract.CovertActionIds.Count == 0)
        {
            // An EMPTY list means "no hidden action this beat", and the instruction has to say so: the generic line
            // above asks for "one segment per hidden action", so a model can read "Allowed covert action ids: none" as
            // an id and emit <covert id="none">. Session abead760 step 21 (ladder.1c) failed verification three times
            // for exactly that: the writer labelled a covert segment "none", and the deterministic verifier correctly
            // refused it (unknownCovertAction) after the repair loop had spent its attempts. Telling the writer to emit
            // no covert segment is the fix; the verifier still refuses any id the contract does not plan.
            body.AppendLine("  This beat gives this character NO hidden action: emit NO covert segment at all. There is no "
                + "allowed covert id here, and a segment whose id is 'none' is not allowed.");
        }
        else
        {
            body.Append("  Allowed covert action ids: ")
                .Append(string.Join(", ", contract.CovertActionIds))
                .AppendLine(".");
        }

        var privateSentences = RequirePrivateSentenceTarget(contract);
        body.Append('<').Append(format.PrivateTag).Append(">...</").Append(format.PrivateTag)
            .AppendLine(">  - THIS IS WHERE THIS CHARACTER'S WRITING COUNTS: what they think, feel, notice and want, in "
                + "the character's own first-person voice (I/me/my). Interiority only, ")
            .Append(privateSentences.Min == 1 && privateSentences.Max == 2
                ? "at most two sentences"
                : privateSentences.Min.ToString(CultureInfo.InvariantCulture) + "-"
                    + privateSentences.Max.ToString(CultureInfo.InvariantCulture) + " sentences")
            .Append(", and only about what they want, fear or decide right now. No atmosphere, backstory recap or scene "
                + "description (those belong in the public scene); no scene narration, no other character's actions, "
                + "and no exchange (the shared scene is where the interaction happens).")
            .AppendLine();
        body.Append("Do not write text outside the tags, do not nest segments, and never repeat an id.");

        return body.ToString();
    }

    private static WordRange RequirePrivateWordTarget(BeatContract contract)
        => contract.PrivateWordTarget ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"BeatContract for agent '{contract.AgentId}' has no PrivateWordTarget; position prompts require explicit persisted private word targets (EngineSettings.privateTarget).");

    private static WordRange RequirePrivateSentenceTarget(BeatContract contract)
        => contract.PrivateSentenceTarget ?? throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"BeatContract for agent '{contract.AgentId}' has no PrivateSentenceTarget; position prompts require explicit persisted private sentence targets (EngineSettings.privateTarget).");

    private static bool IsWatcherCover(BeatContract contract)
        => contract.CovertWordTarget is not null
            && contract.CovertActionIds.Any(action => string.Equals(
                action,
                ContractBuilder.WatcherPovCovertId,
                StringComparison.Ordinal));

    /// <summary>D-431: the final paragraph of a previous watcher cover, used as the next cover's continuation handoff.</summary>
    private static string LastParagraph(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        var breakAt = normalized.LastIndexOf("\n\n", StringComparison.Ordinal);
        return breakAt >= 0 ? normalized[(breakAt + 2)..].Trim() : normalized;
    }

    private static void AppendList(StringBuilder body, string label, IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        body.Append(label).Append(": ").Append(string.Join(" | ", values)).AppendLine();
    }

    private static string JoinPairs(SortedDictionary<string, decimal> values)
    {
        var text = new StringBuilder();
        var first = true;
        foreach (var pair in values)
        {
            if (!first)
            {
                text.Append(", ");
            }

            text.Append(pair.Key).Append('=').Append(Decimal(pair.Value));
            first = false;
        }

        return text.ToString();
    }

    private static string JoinPairs(SortedDictionary<string, string> values)
    {
        var text = new StringBuilder();
        var first = true;
        foreach (var pair in values)
        {
            if (!first)
            {
                text.Append(", ");
            }

            text.Append(pair.Key).Append('=').Append(pair.Value);
            first = false;
        }

        return text.ToString();
    }

    private static string Decimal(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static DramaConfigurationException ConfigError(string message) => new("DRAMA-CFG-002", message);
}
