using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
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
    string? StanceNote = null,
    /// <summary>
    /// D-135 section 3.5: agent id to the articles that agent is wearing, folded from the session's garment facts. The
    /// WHAT EVERYONE IS WEARING block renders one line per present character so the scene writer keeps the clothing
    /// continuous. Null/empty renders no block (a documented absence: no garment state is recorded), never an invented
    /// outfit; it is appended LAST so every positional caller keeps its meaning.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<WornGarment>>? Wardrobe = null,
    /// <summary>
    /// D-135 section 3.6: the one-line acknowledgment of an engine-declared re-dress (the night skip or a place whose
    /// garment hints the worn set did not match). Printed so the reader gets an explanation for the new clothing instead
    /// of a silent swap. Null on an ordinary beat.
    /// </summary>
    string? WardrobeAcknowledgement = null,
    /// <summary>
    /// D-169 (2026-12-04): agent id to that agent's state in the writer's words, composed by <see cref="DimensionBandLexicon"/>
    /// from the ten prose-driving dimensions ("Ken: need.climax=about to break; ..."). The state keeps its numbers and the
    /// policy keeps reading them, but a number tells a novelist nothing. Null or empty renders no block, never an invented
    /// one.
    /// </summary>
    IReadOnlyDictionary<string, string>? DimensionBandNotes = null,
    /// <summary>
    /// D-171 (2026-12-04, operator: "we also need the character description"): agent id to that character's appearance
    /// and observable body (the CharacterDefinition's physical attributes + the authored description). Rendered in the
    /// CHARACTERS block after PRESENT. Null/empty renders no block; the private sensation stats stay in the position
    /// prompts' BODIES.
    /// </summary>
    IReadOnlyDictionary<string, string>? CharacterDescriptions = null,
    /// <summary>
    /// D-174 (2026-12-04, operator: "ok how many should we include 5?"): the last 5 committed beats' prose before the
    /// previous scene, oldest first. The previous scene itself is the PREVIOUS PAGE context; this carries the escalation that led to
    /// it (approach, flirt, touch, undress, act) so the finish/act is not written from one scene. Null renders no
    /// section; over the history budget the oldest beats are truncated with a marker.
    /// </summary>
    string? InteractionHistory = null,
    /// <summary>
    /// D-231 (2026-12-08, operator): THE ENCOUNTER ACT'S opening rule. True only for the ladder acts, the finish and the
    /// finish resolve - the sex acts inside an encounter - so the encounter continues from the previous page's last
    /// sentence and flows; every other beat keeps the establishing opening (a cold open is the right shape for a new
    /// moment).
    /// </summary>
    bool ContinueFromPreviousPage = false,
    /// <summary>
    /// D-437 (§0 rulings 5-7): the beat's speech bands per bound actor, computed ONCE by the caller from the journaled
    /// <c>speech-mode</c> baselines and committed state — the SAME bands the watcher's hearing clause reads. Null when
    /// the beat has no bands: no open encounter, an act whose sound forbids speech, or a caller without state. The
    /// section is then absent rather than invented, and a beat whose stop clause forbids speech gets no section either
    /// (the silent rules own that beat). Appended LAST so every positional caller keeps its meaning.
    /// </summary>
    IReadOnlyDictionary<string, SpeechBeat>? SpeechBands = null,
    /// <summary>
    /// D-494 (operator, 2026-12-19): the shared scene writer's view of what the wife knows of the two men's bodies -
    /// the other man's line full only after the crossing, the husband's full always. Unlike the CHARACTERS block this is
    /// her knowledge (for her spoken lines), not the narrator's reference. Null/empty renders no block.
    /// </summary>
    string? WifeCharacterKnowledge = null,
    SceneNarrationContext? Narration = null,
    /// <summary>
    /// D-618 Phase 3a: agent id to that agent's active motives in words (ReasonMood.Notes: the authored reason description
    /// plus its strength phrase, each line named). Private state — the writer may colour the page with it; it is never a
    /// fact or a line to say. Null/empty renders no section.
    /// </summary>
    IReadOnlyDictionary<string, string>? MotiveNotes = null,
    /// <summary>
    /// D-619: the present cast's seeded relationship origins, in public writer-facing words (<see cref="RelationshipContext"/>).
    /// Rendered as the RELATIONSHIPS section after CHARACTERS and before the wife-knowledge block. Null/empty renders no
    /// section, never an invented relationship.
    /// </summary>
    string? RelationshipContext = null);

/// <summary>
/// The most recent committed prose, for continuity. <see cref="Scene"/> is what the previous scene established and
/// <see cref="Summary"/> is its closing summary. Either may be empty; when both are, there is no memory block at all
/// (a previous step whose scene render failed must not emit an empty heading). <see cref="WatcherAgentIds"/> lists the
/// concealed watcher position(s) the previous step carried, from its plan: the scene handoff uses that to tell a pair
/// scene that the previous page ended on an absent observer, so the pair's shared scene does not open on his view.
/// </summary>
public sealed record SceneMemory(
    string Scene,
    string? Summary,
    IReadOnlyList<string>? WatcherAgentIds = null);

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
    /// <summary>The scene render's role: one shared moment, prose only, with the selected narration authority.</summary>
    public const string SceneTemplate =
        // 2026-12-04 (operator: "the first thing ... is the System prompt and section that describes what the sections
        // are for at the top"): the legacy preamble — identity, the no-same-sex HARD CONSTRAINT, the build/release
        // guidance, and the section-priority legend that tells the writer what each labeled section is for.
        "You are an expert creative writer specializing in immersive erotic fiction.\n\n"
        + "Write the scene in the third person, as the room experiences it. Never break the scene, never write any one "
        + "character's future, and stay in the moment. {{NARRATION_RULE}}\n\n"
        + "HARD CONSTRAINT — No same-sex content. All sexual and romantic content is strictly heterosexual. Male characters "
        + "never engage in sexual, romantic, or homoerotic contact with each other. Physical contact between male characters "
        + "is limited to non-sexual, platonic gestures only.\n\n"
        + "This prompt contains labeled sections. Use them with this priority:\n"
        + "- HARD CONSTRAINT blocks — non-negotiable rules. They override everything else in this prompt.\n"
        + "- Scene Context (SETTING AND TIME, PLACE, PRESENT, CHARACTERS, RELATIONSHIPS, SCENE FRAME, STATE RIGHT NOW, WHAT EVERYONE IS WEARING) — where "
        + "you are and what is true. Build on it, do not re-describe it.\n"
        + "- PREVIOUS PAGE — what already happened in prior beats; use it as established fact, never repeat or contradict it.\n"
        + "- CONTINUE FROM HERE — when present, the previous page's ending; follow the continuation rule and handoff block.\n"
        + "- The CONTRACT — the beat's direction: its must-include is what must happen this beat, its must-not is absolute.\n"
        + "- STYLE — prose quality, voice, heat and the word target. Match it.\n"
        + "- OUTPUT FORMAT — the return.\n\n"
        + "You write one moment of a live drama as a single scene that everyone present experiences together.\n"
        + "You write what happens: who moves, who speaks, what is said, what the room does. The narration rule determines "
        + "whether a participant's own interiority and residue may be narrated in this shared scene; character private "
        + "channels remain separate.\n\n"
        + "Rules:\n"
        + "- Only the people in the PRESENT section are in this scene. Anyone else is elsewhere; do not name them, do not "
        + "have them act, and do not mention them even in dialogue.\n"
        + "- Deliver every must-include clause as an event on the page. If a clause names words a character must say, that "
        + "character says them, in this scene, before it ends. Hinting is not delivering.\n"
        + "- Obey every must-not clause and every boundary without exception.\n"
        + "- Aim for the word target; length is advisory, never a rejection cause. End when the beat is complete; do not pad.\n"
        + "- Write plain prose. No markdown, no emphasis, no headings.\n"
        + "- {{INTERACTION_RULE}}\n"
        + "- {{OPENING_RULE}}\n"
        + "- {{ATTRIBUTION_RULE}}\n"
        + "- Continue the moment from the current situation. Do not open as though nothing has happened yet, and do not "
        + "re-describe a room or a person the scene before it already established. A change of position or of clothes is "
        + "an EVENT on the page (the move, the hand, the garment coming off), never an opening re-description.\n"
        + "- WHAT EVERYONE IS WEARING is the session's recorded wardrobe: keep it. Never add an article, remove one, or "
        + "swap garments the prose does not show happening. A garment recorded as [taken off] is not on the body. If a "
        + "character has no recorded clothing at all, dress them in ONE plainly stated garment in this scene and name it, "
        + "so the state can record it; never leave them dressed by implication.\n"
        + "- Return only the channel segment the OUTPUT FORMAT section defines.";

    public const string ExternalNarrationRule =
        "Narrate observable events only, never any character's interior. Interior thoughts belong to character renders.";

    public const string ParticipantNarrationRule =
        "The NARRATION AUTHORITY lists the active participants whose supplied state and feelings may be narrated in "
        + "this scene. The scene is third-person omniscient over them: name what a listed participant carries and "
        + "feels - the residue, the decision, the craving - outright, in coherent sentences, not clipped into hints, "
        + "fragments or pure implication. Use only the supplied state and what the previous page already established. "
        + "Narrator access is not character knowledge: the room does not learn this material, and no other character "
        + "speaks it, discovers it or is given it merely because the narration states it. Do not invent consent, a new "
        + "decision, a discovery, a disclosure, an off-screen action or a completed act that the supplied state and "
        + "the previous page do not carry, and never transfer another person's private knowledge to a character. Only "
        + "the listed present participants are inside this narration; outsiders' hidden thoughts, interiority and "
        + "knowledge stay outside it.";

    /// <summary>The ordinary scene rule: people interact, while a beat's stop clause remains the boundary.</summary>
    public const string InteractiveSceneRule =
        "Write the people in the room INTERACTING: who speaks and what is said back, what one does and how the other "
        + "answers, hands and looks and the room changing between them. This is an exchange, not a narrated tableau.";

    /// <summary>
    /// D-371 (2026-12-14, session a83efe65 step 8): a stop clause that prohibits speech supersedes the generic
    /// interaction instruction. `act.gaze` says "Stop at: before either of them speaks", but the old scene template
    /// always demanded dialogue, so the writer could not satisfy both. This rule keeps the beat silent while still
    /// requiring a reaction rather than an empty tableau.
    /// </summary>
    public const string SilentSceneRule =
        "The contract's stop clause ends this beat BEFORE anyone speaks: no dialogue, no quoted words, and no "
        + "character breaking the silence. Write the held moment through movement, breath and the room answering it. "
        + "Do not have anyone speak.";

    /// <summary>The ordinary scene attribution rule.</summary>
    public const string DialogueAttributionRule =
        "Every line of dialogue names its speaker in the sentence itself - \"Ken said\", \"Becky said\" - never a bare "
        + "quoted line and never an outside tag or label. A reader must never have to infer who spoke, or to whom.";

    /// <summary>The matching rule when the stop clause forbids speech; it must not recreate a dialogue instruction.</summary>
    public const string SilentAttributionRule =
        "No line of dialogue is required: do not write spoken words or quoted lines in this beat. Keep the prose plain "
        + "and let the held silence be the beat.";

    /// <summary>
    /// THE DEFAULT OPENING (every beat that is not an encounter act): establish the room and the people in one clause.
    /// </summary>
    public const string SceneEstablishingRule =
        "Open the scene by establishing, in one clause, who is present and where they are. One clause, not a paragraph of "
        + "setting: the reader must know the room and the people in it before anything happens in it.";

    /// <summary>
    /// THE ENCOUNTER ACT'S OPENING (D-231, operator 2026-12-08: the change is for the SEX ACTS in an encounter, so the
    /// encounter flows): the scene opens mid-moment, after the previous page's ending; it does not
    /// re-establish the room/position/clothes. Applied only to the ladder acts, the finish and the finish resolve - not to
    /// every beat, where a cold open is the right shape.
    /// </summary>
    public const string SceneContinuationRule =
        "CONTINUE AFTER THE LAST MOMENT. The previous page's ending has already happened. Begin with this beat's "
        + "next action, including its required staging transition - never a repeat, quote or paraphrase of the previous page's "
        + "closing sentence or paragraph. Do not re-establish the room, the people, the position or the clothes; do not "
        + "open with \"In the <room>...\"; the previous page ends where this one begins.";

    /// <summary>
    /// D-419: the D-415 continuation rule, but for the pair scene whose previous page ended with a concealed watcher's
    /// closing paragraph. The final paragraph is the time context; the pair's last shared action is appended as the
    /// start anchor. The normal D-415 literal last-sentence handoff stays in force for every other scene.
    /// </summary>
    public const string ScenePairContinuationRule =
        "CONTINUE FROM THE PREVIOUS PAGE'S FINAL MOMENT. This page is the present cast's scene at that same moment; the "
        + "previous page's closing observation is the time, not a character to bring into this page. Continue their action "
        + "with the next action after it, never a repeat, quote or paraphrase of the previous page's closing, and do not "
        + "restart the moment. Do not re-establish the room, the people, the position or the clothes; do not open with "
        + "\"In the <room>...\"; the previous page ends where this one begins.";

    /// <summary>
    /// D-416 (operator 2026-12-17): a 2-budget encounter act is a short, urgent encounter, written as prose qualities. The
    /// prompt carries the qualities (urgent, rushed, frantic, animalistic, passionate, raw) and the pressure of time; it
    /// does not use the operator's shorthand for them and does not state the register as a prohibition.
    /// </summary>
    public const string QuickUrgencyStyle =
        "Urgency: this moment is urgent, rushed, frantic, animalistic, passionate, raw. They are driven to have each other "
        + "here and now, with the pressure of time behind every touch: the friction, the half-undone clothes, the short "
        + "breath, the clock at the back of it.";

    /// <summary>
    /// The previous page's heading. It is CONTEXT, not the handoff: the initial replay bug was a heading that told the
    /// writer to "continue from this" while the whole previous page (opening included) sat under it. The handoff is the
    /// final paragraph, restated under <see cref="SceneHandoffHeading"/> immediately before the contract.
    /// </summary>
    public const string SceneMemoryHeading =
        "PREVIOUS PAGE — WHAT THE LAST PAGE ESTABLISHED:";

    /// <summary>
    /// The final handoff: the previous page's final moment (and, when the previous step carried a watcher who is not in
    /// this scene, the pair's last shared action at that moment), placed after the older interaction history and
    /// immediately before the contract. The final paragraph is the time context; the scene is the present cast's.
    /// </summary>
    public const string SceneHandoffHeading =
        "CONTINUE FROM HERE — the previous page's final moment:";

    /// <summary>The positive instruction at the top of the handoff block; the paragraph follows it.</summary>
    public const string SceneHandoffLead =
        "This is where the previous page ended. Do not repeat, quote or paraphrase it - open this page on the next action "
        + "or sentence after it:";

    /// <summary>
    /// D-419: the handoff lead for the pair scene whose previous page ended with a concealed watcher's observation.
    /// The final paragraph is the time context; the pair's own last shared action is appended last.
    /// </summary>
    public const string SceneWatcherHandoffLead =
        "The previous page ends at this moment. This scene opens in that same moment for the people present; continue "
        + "their action with the next action after it, never a repeat, quote or paraphrase of the previous page's "
        + "closing:";

    /// <summary>
    /// D-419: the pair's own last shared action at that same moment, used when the previous page carried a concealed
    /// watcher who is not in the present scene. It is the last block before the contract, so the pair's scene starts
    /// from the pair's action rather than from the watcher's closing observation.
    /// </summary>
    public const string ScenePairHandoffLead =
        "The pair's last shared action, at that same moment:";

    /// <summary>
    /// D-169 (2026-12-04): the heading and lead line of the writer-facing band lexicon block. It sits beside STATE RIGHT NOW
    /// because it says the same thing in the words a novelist writes from; the numbers it derives from never appear here.
    /// </summary>
    public const string StateInWordsHeading = "STATE IN WORDS";

    /// <summary>
    /// D-496 (operator, 2026-12-19): the lead line now states how to use the state in the prose. The old lead ("The
    /// register each character is in right now. Write to it; never turn a state into an action or a beat.") told the
    /// writer what the block was but not how it changes the prose; the operator called the raw key list "a bunch of
    /// words without explanation or context". Each line now carries a human label, the band word and its use guide, and
    /// this lead tells the writer to use the state as a lens and not as a new action.
    /// </summary>
    public const string DimensionBandPurpose =
        "Each line is the trait in human words, the strength it is at right now, and how it should affect the prose you "
        + "are about to write. Use the state as a lens for this beat, not a checklist: let it shape what each character "
        + "notices, wants, allows themselves and how they say it. Show it in behavior and voice; never print the trait "
        + "label, the band word or a number in the prose. A state can change how the beat's action feels; it cannot add a "
        + "new action or beat of its own.";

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

    /// <summary>D-437: the scene's SPEECH section heading.</summary>
    public const string SpeechHeading = "SPEECH";

    /// <summary>
    /// D-437 (§0 ruling 10): THE LINE-ONCE RULE — the shared instruction above the per-speaker bands. They speak TO each
    /// other, and a line said once in this encounter is finished: no character repeats a line they have said before, and
    /// no line returns verbatim from a previous page.
    /// </summary>
    public const string LineOnceRule =
        "They speak TO each other: what one says, the other answers on the page - never two private monologues. "
        + "LINE-ONCE: a line already said in this encounter is finished - no character repeats it, and no line "
        + "returns verbatim from a previous page.";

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
        var silent = StopClauseForbidsSpeech(request.Contract);

        // D-419: compute the pair handoff before the system rule, because only the watcher-only-final handoff changes
        // the continuation rule. A normal scene keeps D-415's literal last-sentence handoff.
        string? pairHandoff = null;
        if (request.ContinueFromPreviousPage
            && request.Memory is { WatcherAgentIds: { Count: > 0 } previousWatcherIds } pairMemory)
        {
            var presentIds = request.Present
                .Select(agent => agent.AgentId)
                .ToHashSet(StringComparer.Ordinal);
            if (previousWatcherIds.Any(agentId => !presentIds.Contains(agentId)))
            {
                var candidateHandoff = PairLastParagraph(
                    pairMemory.Scene,
                    request.Present,
                    request.Setup,
                    previousWatcherIds);
                if (candidateHandoff is not null
                    && !string.Equals(candidateHandoff, LastParagraph(pairMemory.Scene), StringComparison.Ordinal))
                {
                    pairHandoff = candidateHandoff;
                }
            }
        }

        var pairHandoffApplies = pairHandoff is not null;

        var system = new StringBuilder(SceneTemplate
            .Replace(
                "{{NARRATION_RULE}}",
                request.Narration is null ? ExternalNarrationRule : ParticipantNarrationRule,
                StringComparison.Ordinal)
            .Replace(
                "{{INTERACTION_RULE}}",
                silent ? SilentSceneRule : InteractiveSceneRule,
                StringComparison.Ordinal)
            .Replace(
                "{{OPENING_RULE}}",
                request.ContinueFromPreviousPage
                    ? (pairHandoffApplies ? ScenePairContinuationRule : SceneContinuationRule)
                    : SceneEstablishingRule,
                StringComparison.Ordinal)
            .Replace(
                "{{ATTRIBUTION_RULE}}",
                silent ? SilentAttributionRule : DialogueAttributionRule,
                StringComparison.Ordinal));
        var premise = request.Setup.Premise;
        if (premise is not null)
        {
            system.AppendLine().AppendLine();
            system.Append("Where this is: ").Append(premise.Plot).AppendLine();
            system.Append("The place: ").Append(premise.World).AppendLine();
            system.Append("The span: ").Append(premise.TimeFrame);

            // D-499: the premise's authored Goals/Conflicts are scenario-designer notes and never reach the writer; the
            // moment's direction is the CONTRACT, the scene frame and the state.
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

        // The previous page's last paragraph is the time handoff; for a pair scene after an absent watcher it is
        // paired with the pair's last shared action. It is emitted LAST among the history (after INTERACTION HISTORY
        // and the state blocks, immediately before the contract) so the opening of the previous page cannot be the
        // most recent continuation target.
        var handoffBody = request.ContinueFromPreviousPage && request.Memory is { } handoffMemory
            ? BuildSceneHandoffBody(
                handoffMemory,
                pairHandoff,
                request.Settings.SectionBudgets.History)
            : null;

        if (request.IsClosing)
        {
            system.AppendLine().AppendLine();
            system.Append(ClosingLandingDirection);
        }

        system.AppendLine().AppendLine();
        system.Append(DramaPromptBuilder.ResolvedIntensityContract(request.Rung));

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

        if (request.InteractionHistory is { Length: > 0 } interactionHistory)
        {
            var budget = request.Settings.SectionBudgets.History;
            var body = interactionHistory.Length > budget
                ? "[earlier beats truncated] " + interactionHistory[^(budget - 26)..]
                : interactionHistory;
            sections.Add(new PromptSection(
                DramaPromptSection.History,
                "INTERACTION HISTORY",
                body,
                budget));
        }

        var place = new StringBuilder();
        place.Append("Location: ").Append(request.LocationId).AppendLine();
        var here = request.Setup.Locations.FirstOrDefault(location =>
            string.Equals(location.Id, request.LocationId, StringComparison.Ordinal));
        if (here is not null && here.Description.Length > 0)
        {
            place.Append(here.Description).AppendLine();
        }

        // D-239 (2026-12-08): the room's authored geometry — what the furniture hides, who sees from where, and which
        // lines are blocked. It is the writer's basis for staging a plausible facade (or an honest open act); it is
        // descriptive and never orders a beat. A place that authors no room graph prints nothing extra.
        if (here is not null)
        {
            var room = RoomGraph.Describe(here);
            if (room.Length > 0)
            {
                place.AppendLine();
                place.AppendLine("THE ROOM FROM HERE");
                place.AppendLine(room);
            }
        }

        sections.Add(new PromptSection(DramaPromptSection.Location, "PLACE", place.ToString().TrimEnd(), request.Settings.SectionBudgets.Location));

        var cast = new StringBuilder();
        if (request.Prologue is null)
        {
            cast.AppendLine("The people in this scene. Use their voice and casting to write the person; do not repeat these lines in the prose.");
            cast.AppendLine();
        }

        foreach (var person in request.Present)
        {
            cast.Append("- ").Append(person.DisplayName).Append(" (").Append(person.Role).Append(')');

            // The prologue carries who these people are, not just their names, so its people's voice and authored
            // material are rendered below instead of on this line.
            if (request.Prologue is null
                && request.Voices.TryGetValue(person.AgentId, out var voice)
                && voice.Length > 0)
            {
                cast.Append(" - Voice: ").Append(voice.Trim());
            }

            // F-003 POINT 1 (operator ruling 2026-11-29, ARCHITECTURE-V2 §25): the scene render - the ONE writer of
            // Public - may know the genesis selection as AUTHORED VOICE, not numbers and not a mutable label: who this
            // person was cast as. D-496: every selected layer is printed under its structural label (Personality,
            // Sexual self, Circumstance), because the old code printed only notes[0] and silently dropped the sexual
            // self / circumstance. The preset id is still never printed; the prologue keeps its own full block.
            if (request.Prologue is null
                && request.PresetNotes is { Count: > 0 }
                && request.PresetNotes.TryGetValue(person.AgentId, out var notes)
                && notes.Count > 0)
            {
                var layers = new List<string>(notes.Count);
                foreach (var note in notes)
                {
                    if (GenesisPresetNotes.DescriptionOf(note) is not { Length: > 0 } description)
                    {
                        continue;
                    }

                    var layer = GenesisPresetNotes.LabelOf(note);
                    layers.Add((layer is null ? string.Empty : layer + ": ") + description);
                }

                if (layers.Count > 0)
                {
                    cast.Append(" - Casting: ").Append(string.Join(" ", layers));
                }
            }

            cast.AppendLine();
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

        // D-171 (2026-12-04, operator: "we also need the character description"): the present characters' APPEARANCE and
        // observable body, so the scene prose can say what Dean looks like and what Becky's body is. The private
        // sensation stats stay in the position prompts' BODIES; this block is what a room can see.
        if (request.CharacterDescriptions is { Count: > 0 })
        {
            var characters = new StringBuilder();
            foreach (var line in request.CharacterDescriptions.Values)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    characters.Append(line.Trim()).AppendLine().AppendLine();
                }
            }

            if (characters.Length > 0)
            {
                sections.Add(new PromptSection(
                    DramaPromptSection.Self,
                    "CHARACTERS",
                    characters.ToString().TrimEnd(),
                    request.Settings.SectionBudgets.Self));
            }
        }

        // D-619: the present cast's seeded relationship origins, in public writer-facing words. It sits after CHARACTERS
        // and before the wife-knowledge block, so the writer knows who already knows whom before writing an introduction
        // that never happened.
        if (!string.IsNullOrWhiteSpace(request.RelationshipContext))
        {
            sections.Add(new PromptSection(
                DramaPromptSection.Self,
                "RELATIONSHIPS",
                request.RelationshipContext.Trim(),
                request.Settings.SectionBudgets.Self));
        }

        // D-494 (operator, 2026-12-19): what the wife knows of the two men's bodies, for her spoken lines. The shared
        // scene's CHARACTERS block is the narrator's reference (it can describe Dean before the crossing); this block is
        // HER knowledge. The husband is known always; the other man is full only after the pair has crossed, appearance
        // only before it. It sits beside CHARACTERS so the writer has it when composing her dialogue.
        if (!string.IsNullOrWhiteSpace(request.WifeCharacterKnowledge))
        {
            var wifeName = request.Setup.Cast
                .FirstOrDefault(member => string.Equals(member.Role, DramaRoles.Wife, StringComparison.Ordinal))
                ?.DisplayName;
            var heading = string.IsNullOrWhiteSpace(wifeName)
                ? "WHAT SHE KNOWS OF THE TWO MEN"
                : $"WHAT {wifeName.ToUpperInvariant()} KNOWS OF THE TWO MEN";
            sections.Add(new PromptSection(
                DramaPromptSection.Self,
                heading,
                request.WifeCharacterKnowledge.Trim(),
                request.Settings.SectionBudgets.Self));
        }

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

        // D-618 Phase 3a: the bound agents' active motives in words, one named line per reason (ReasonMood.Notes). Private
        // state, never a fact; null/empty renders no section.
        if (request.MotiveNotes is { Count: > 0 })
        {
            var motives = new System.Text.StringBuilder();
            foreach (var pair in request.MotiveNotes)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }

                motives.AppendLine(pair.Value.Trim());
            }

            if (motives.Length > 0)
            {
                sections.Add(new PromptSection(
                    DramaPromptSection.Self,
                    "MOTIVES (private reasons — they colour what the character thinks and does; never a line to say)",
                    motives.ToString().TrimEnd(),
                    request.Settings.SectionBudgets.Self));
            }
        }

        // D-169 (2026-12-04): the dimensions that drive prose, in the WORDS of the register rather than the numbers. The
        // state keeps its 0-100 values and the policy keeps reading them; this block is the writer's half, one line per
        // rendering position's agent, and only the dimensions that agent actually carries (a missing one is skipped).
        if (request.DimensionBandNotes is { Count: > 0 })
        {
            var bandLines = request.DimensionBandNotes.Values
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.Trim())
                .ToList();
            if (bandLines.Count > 0)
            {
                var banded = new System.Text.StringBuilder(DimensionBandPurpose);
                foreach (var line in bandLines)
                {
                    banded.AppendLine().Append(line);
                }

                sections.Add(new PromptSection(
                    DramaPromptSection.Self,
                    StateInWordsHeading,
                    banded.ToString(),
                    request.Settings.SectionBudgets.Self));
            }
        }

        // D-135 section 3.5: what everyone present is actually wearing, folded from the session's garment state. Printed
        // so the scene writer cannot reinvent clothing between beats; a removed article is named as taken off so it
        // cannot reappear. No recorded garment → no block (the writer still gets the "dress whoever has nothing
        // recorded" rule from the system prompt).
        if (request.Wardrobe is { Count: > 0 })
        {
            var wardrobe = new System.Text.StringBuilder();
            foreach (var person in request.Present)
            {
                if (!request.Wardrobe.TryGetValue(person.AgentId, out var articles) || articles.Count == 0)
                {
                    continue;
                }

                wardrobe.Append(person.DisplayName).Append(':');
                foreach (var article in articles)
                {
                    wardrobe.Append(' ').Append(article.Article).Append(" — ").Append(article.Garment);

                    // D-348 (2026-12-13, session ce96016a step 1: "The evening dress was a deep green" against a wardrobe of
                    // "a semi-formal black dress"): the POSITION prompt prints the authored description and the SCENE prompt
                    // did not, so the scene writer never saw the colour and invented one - and the wardrobe check then failed
                    // it for a colour the prompt had withheld. The description is the state the check enforces.
                    if (!string.IsNullOrWhiteSpace(article.Description))
                    {
                        wardrobe.Append(" — ").Append(article.Description.Trim());
                    }
                    // A REMOVED ARTICLE PRINTS NO FIT DETAIL (2026-12-08, session ad34b608 step 13): the detail is the
                    // last ON-body state ("shoved up around her waist"), and printing it beside "[taken off]" made the
                    // writer re-use it as current clothing. The removal is the state; the detail belongs to it only
                    // while the garment is on.
                    if (article.State != GarmentWearState.Removed && !string.IsNullOrWhiteSpace(article.Detail))
                    {
                        wardrobe.Append(" (").Append(article.Detail.Trim()).Append(')');
                    }

                    if (article.State == GarmentWearState.Removed)
                    {
                        wardrobe.Append(" [taken off]");
                    }

                    wardrobe.Append(';');
                }

                // Drop the trailing separator for a clean line.
                wardrobe.Length -= 1;
                wardrobe.AppendLine();
            }

            if (wardrobe.Length > 0)
            {
                if (!string.IsNullOrWhiteSpace(request.WardrobeAcknowledgement))
                {
                    wardrobe.AppendLine(request.WardrobeAcknowledgement.Trim());
                }

                sections.Add(new PromptSection(
                    DramaPromptSection.Self,
                    "WHAT EVERYONE IS WEARING",
                    wardrobe.ToString().TrimEnd(),
                    request.Settings.SectionBudgets.Self));
            }
        }

        // The handoff is the final history block and the last narrative text before the contract. It repeats only the
        // previous page's final paragraph; the full previous page above is context, so a writer cannot start at its
        // opening just because that opening is the first thing in the memory.
        // D-437: the SPEECH section sits between the wardrobe and the handoff — the last direction before the contract.
        // A silent beat (the stop clause forbids speech) gets none: the silent rules own that beat, and the bands must
        // not contradict them the way D-371's prompt once did.
        if (!silent && request.SpeechBands is { Count: > 0 } speechBands)
        {
            var speech = new StringBuilder();
            // D-568 Step 8: the facade and the ordinary speakers are tracked separately, from the SAME speakers actually
            // rendered in this section — a group with no line here never contributes a max or a rule.
            var anyFacadeVoice = false;
            var anyOrdinaryVoice = false;
            var anyOrdinaryContentAxis = false;
            var facadeConversation = false;
            var facadeMaxVocal = 0;
            var facadeMaxNonSpokenIntensity = 0;
            var ordinaryMaxVocal = 0;
            var setupCast = request.Setup.Cast;
            var wife = setupCast.FirstOrDefault(member =>
                string.Equals(member.Role, DramaRoles.Wife, StringComparison.Ordinal));
            var husband = setupCast.FirstOrDefault(member =>
                string.Equals(member.Role, DramaRoles.Husband, StringComparison.Ordinal));
            var other = setupCast.FirstOrDefault(member => DramaRoles.IsOtherMan(member.Role));
            foreach (var person in request.Present)
            {
                if (!speechBands.TryGetValue(person.AgentId, out var beat))
                {
                    continue;
                }

                if (beat.FacadeVoice)
                {
                    anyFacadeVoice = true;
                    facadeMaxVocal = Math.Max(facadeMaxVocal, beat.Vocal);
                    facadeMaxNonSpokenIntensity = Math.Max(facadeMaxNonSpokenIntensity, beat.NonSpokenIntensity);
                    // V0 facade speakers stay wordless: they contribute no conversation to the audibility claim.
                    facadeConversation |= beat.Vocal > 0;
                }
                else
                {
                    anyOrdinaryVoice = true;
                    ordinaryMaxVocal = Math.Max(ordinaryMaxVocal, beat.Vocal);
                    // The composition rule explains the independent V/X, adoration and husband-reference axes. When
                    // every ordinary speaker is V0/X0 with no content allowance (a wordless husband in a mixed
                    // facade beat), those axes are already inactive and the 1000-character rule is dead weight that
                    // pushed a 3-speaker mixed speech section over sectionBudgets.speech (DRAMA-BUD-001,
                    // session e686b98e step 6). Print it only when an ordinary speaker carries a content axis.
                    anyOrdinaryContentAxis |= beat.AdorationAllowance != SpeechAdoration.None
                        || beat.HusbandReferenceAllowance != SpeechHusbandReference.None;
                }

                // D-494: name the speakers and the husband/other man in the instructions so the writer never has to
                // guess whose husband "the husband" is. Null names fall back inside SpeechBands to role descriptions.
                var partnerName = string.Equals(person.Role, DramaRoles.Wife, StringComparison.Ordinal)
                    ? other?.DisplayName
                    : wife?.DisplayName;
                var otherName = DramaRoles.IsOtherMan(person.Role)
                    ? person.DisplayName
                    : other?.DisplayName;
                var speaker = new SpeechBands.SpeechSpeaker(
                    person.DisplayName,
                    person.Role,
                    husband?.DisplayName,
                    partnerName,
                    otherName);
                speech.AppendLine(SpeechBands.Line(speaker, beat));
                speech.AppendLine();
            }

            if (speech.Length > 0)
            {
                // D-494: the three axes are independent; the composition rule is printed once above the shared
                // answer/LINE-ONCE rules and the audibility line.
                // D-568: each rule is printed once and scoped to its own covered speakers, so a mixed
                // facade+ordinary section never gives the writer two conflicting rule sets.
                if (anyOrdinaryContentAxis)
                {
                    speech.AppendLine(SpeechBands.CompositionRule);
                    speech.AppendLine();
                }

                if (anyFacadeVoice)
                {
                    speech.AppendLine(SpeechBands.FacadeRules(facadeMaxNonSpokenIntensity));
                    speech.AppendLine();
                }

                speech.AppendLine(LineOnceRule);
                speech.AppendLine();

                if (anyFacadeVoice)
                {
                    speech.Append("Facade speakers — room audibility: ")
                        .Append(SpeechBands.AudibilityLine(facadeMaxVocal, facadeConversation));
                    if (anyOrdinaryVoice)
                    {
                        speech.AppendLine()
                            .Append("Ordinary speakers — room audibility: ")
                            .Append(SpeechBands.AudibilityLine(ordinaryMaxVocal));
                    }
                }
                else
                {
                    // Ordinary-only section: the existing one-argument call, byte-identical to the pre-D-568 output.
                    speech.Append(SpeechBands.AudibilityLine(ordinaryMaxVocal));
                }

                var speechBody = speech.ToString();
                if (speechBody.Length > request.Settings.SectionBudgets.Speech)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-BUD-001",
                        $"prompt section 'speech' is {speechBody.Length} characters, over its budget of "
                        + $"{request.Settings.SectionBudgets.Speech} characters (EngineSettings.sectionBudgets.speech); "
                        + "shorten the speech block or raise the configured budget.");
                }

                sections.Add(new PromptSection(
                    DramaPromptSection.Speech,
                    SpeechHeading,
                    speechBody,
                    request.Settings.SectionBudgets.Speech));
            }
        }

        if (handoffBody is { Length: > 0 })
        {
            sections.Add(new PromptSection(
                DramaPromptSection.History,
                SceneHandoffHeading,
                handoffBody,
                request.Settings.SectionBudgets.History));
        }

        // The contract's format lines: the must-include clauses say what happens, these two say how the reader must be
        // able to follow it. They are scene-only (the character renders write no dialogue and establish no place).
        // D-068 (2026-11-26, session a0be8977): TWO WORD TARGETS IN ONE PROMPT. This line rendered the contract, whose
        // WordTarget is the PER-POSITION target (the prologue's 750-1250), while the style section below printed the band the
        // verifier actually enforces (1050-3354). The writer aimed at 750-1250, wrote 759-802 on seven attempts, and every one
        // was rejected for missing a number it had never been given. The scene's length is stated ONCE, in the style section,
        // from the band the verifier reads - so the contract is rendered here without its word line.
        if (request.Narration is not null)
        {
            sections.Add(new PromptSection(
                DramaPromptSection.Contract,
                "NARRATION AUTHORITY",
                System.Text.Json.JsonSerializer.Serialize(request.Narration, DramaJson.Options),
                request.Settings.SectionBudgets.Contract));
        }

        var contractText = ContractBuilder.Render(request.Contract, includeWordTarget: false).TrimEnd()
            + Environment.NewLine
            + (silent
                ? "Format: the stop clause forbids speech - do not write any dialogue or quoted words; "
                : "Format: every line of dialogue names its speaker in the sentence itself (\"Ken said\"); ")
            + (request.ContinueFromPreviousPage
                ? pairHandoffApplies
                    ? "the scene opens at the same moment the previous page ended with the next action after it, never a "
                      + "repeat or paraphrase of the closing paragraph - it does not re-establish the room, the "
                      + "position or the clothes."
                    : "the previous page's ending has already happened; the scene opens with this beat's next action, "
                      + "never a repeat or paraphrase of the closing paragraph - it does not re-establish the room, "
                      + "the position or the clothes."
                : "the scene opens by establishing, in one clause, who is present and where they are.");

        sections.Add(new PromptSection(
            DramaPromptSection.Contract,
            "CONTRACT",
            contractText,
            request.Settings.SectionBudgets.Contract));

        var styleText = FormatStyle(
            request.Style,
            request.Rung,
            request.Contract.WordTarget,
            request.ContinueFromPreviousPage,
            pairHandoffApplies,
            silent,
            IsFinishBeat(request.Contract));
        // D-231 (2026-12-08, session ad34b608 steps 11-12): a 2-budget ENCOUNTER ACT is a quickie. The window says "now",
        // but the writer still wrote it slow ("he went in slow, deep"). The register is part of the contract's budget,
        // not a mood the SCENE FRAME line alone carries.
        // D-416 (operator 2026-12-17): the operator's shorthand is not prompt language. The register is written as the
        // prose qualities themselves, and the instruction is positive: this is the moment's urgency, not a list of
        // things the writer is told not to do. The 2-budget encounter act gets this register.
        if (request.ContinueFromPreviousPage && request.Brief is { ActBudget: 2 })
        {
            styleText += Environment.NewLine + QuickUrgencyStyle;
        }

        sections.Add(new PromptSection(
            DramaPromptSection.Style,
            "STYLE",
            styleText,
            request.Settings.SectionBudgets.Style));

        sections.Add(new PromptSection(
            DramaPromptSection.Format,
            "OUTPUT FORMAT",
            "Return exactly one segment and nothing else:\n<public>...</public>\nThis is the scene as everyone present "
            + "experiences it. Do not emit covert or private segments; those belong to the character renders.",
            request.Settings.SectionBudgets.Format));

        // D-506 (2026-12-19, session cfaf5d9f step 9:2): the SCENE system section is the system message, not a user
        // section. Repeating it here sent the full scene template twice (system + user "## SCENE"). Keep one
        // authoritative copy in SystemText; the user message carries only the labeled context/contract sections.
        var userSections = sections.Where(section => section.Section != DramaPromptSection.System);
        return new ScenePrompt(sections, string.Join("\n\n", userSections.Select(section =>
            "## " + section.Heading + "\n" + section.Body)), request.Narration);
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

        // D-506 (2026-12-19): when the previous scene text is present, the recap summary duplicates its events and adds
        // no instruction; keep it only when it is the only previous-page material (a scene-less step).
        var summary = scene.Length == 0 ? memory.Summary?.Trim() : null;
        var summaryBlock = string.IsNullOrWhiteSpace(summary) ? string.Empty : "In summary: " + summary;
        if (scene.Length == 0 && summaryBlock.Length == 0)
        {
            return null;
        }

        var separator = scene.Length > 0 && summaryBlock.Length > 0 ? "\n\n" : string.Empty;
        var full = scene + separator + summaryBlock;
        if (full.Length <= budget)
        {
            return full;
        }

        var markerLine = SceneMemoryTruncatedMarker + "\n";
        if (markerLine.Length >= budget)
        {
            return markerLine[..budget];
        }

        // Keep the summary whole where possible; if it alone cannot fit, keep its tail. The scene then gets the remaining
        // room, again as a tail.
        var summaryToKeep = summaryBlock;
        if (markerLine.Length + summaryToKeep.Length > budget)
        {
            summaryToKeep = Tail(summaryBlock, budget - markerLine.Length);
        }

        var body = new StringBuilder(markerLine);
        var separatorLength = 0;
        if (scene.Length > 0 && summaryToKeep.Length > 0)
        {
            separatorLength = 2;
        }

        var roomForScene = budget - body.Length - summaryToKeep.Length - separatorLength;
        if (scene.Length > 0 && roomForScene > 0)
        {
            body.Append(Tail(scene, roomForScene));
            if (summaryToKeep.Length > 0)
            {
                body.Append("\n\n");
            }
        }

        body.Append(summaryToKeep);
        return body.ToString();
    }

    /// <summary>
    /// D-415 / D-419: the handoff body for a scene that continues the previous page. The previous page's final paragraph
    /// is the time context. When the previous step carried a concealed watcher who is not in this scene, the pair's last
    /// shared action at that same moment is appended last, so the pair's scene starts from the pair, not from the
    /// watcher's observation. Null when the previous page has no prose to hand off. The body is bounded to the History
    /// budget.
    /// </summary>
    private static string? BuildSceneHandoffBody(
        SceneMemory memory,
        string? pair,
        int budget)
    {
        var final = LastParagraph(memory.Scene);
        if (final is null)
        {
            return null;
        }

        if (pair is null)
        {
            return FitHandoff(SceneHandoffLead + "\n", final, budget);
        }

        var lead = SceneWatcherHandoffLead + "\n";
        var pairBlock = ScenePairHandoffLead + "\n" + pair;
        if (lead.Length + final.Length + 2 + pairBlock.Length <= budget)
        {
            return lead + final + "\n\n" + pairBlock;
        }

        // The pair action is the anchor nearest the contract; bound the time paragraph and keep the pair action whole
        // whenever it fits.
        var availableForFinal = budget - lead.Length - 2 - pairBlock.Length;
        if (availableForFinal <= 0)
        {
            return Tail(lead + pairBlock, budget);
        }

        return lead + Tail(final, availableForFinal) + "\n\n" + pairBlock;
    }

    private static string? FitHandoff(string lead, string paragraph, int budget)
    {
        if (lead.Length + paragraph.Length <= budget)
        {
            return lead + paragraph;
        }

        if (budget <= lead.Length)
        {
            return Tail(paragraph, budget);
        }

        return lead + Tail(paragraph, budget - lead.Length);
    }

    /// <summary>
    /// D-419/D-435: the last paragraph of the previous scene that belongs to the present cast — it names a present
    /// character and names no absent WATCHER. Only the concealed watcher's closing paragraph is the case this replaces;
    /// a pair paragraph that also names a background guest is still the pair's own final moment (D-435, session
    /// dc4505d7 step 12). Null when no paragraph qualifies; the caller then falls back to the final paragraph.
    /// </summary>
    private static string? PairLastParagraph(
        string? scene,
        IReadOnlyList<PresentAgent> present,
        ScenarioSetup setup,
        IReadOnlyList<string> watcherIds)
    {
        var presentIds = present.Select(agent => agent.AgentId).ToHashSet(StringComparer.Ordinal);
        var presentNames = present
            .Select(agent => agent.DisplayName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (presentNames.Count == 0)
        {
            return null;
        }

        var absentWatcherIds = watcherIds
            .Where(agentId => !presentIds.Contains(agentId))
            .ToHashSet(StringComparer.Ordinal);
        var absentNames = setup.Cast
            .Where(member => absentWatcherIds.Contains(member.AgentId))
            .Select(member => member.DisplayName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var paragraphs = Paragraphs(scene);
        for (var i = paragraphs.Length - 1; i >= 0; i--)
        {
            var paragraph = paragraphs[i];
            if (!presentNames.Any(name => ContainsName(paragraph, name)))
            {
                continue;
            }

            if (absentNames.Any(name => ContainsName(paragraph, name)))
            {
                continue;
            }

            return paragraph;
        }

        return null;
    }

    private static bool ContainsName(string text, string name)
        => Regex.IsMatch(
            text,
            $@"\b{Regex.Escape(name)}\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string[] Paragraphs(string? scene)
    {
        if (string.IsNullOrWhiteSpace(scene))
        {
            return [];
        }

        var normalized = scene.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        return normalized.Split(
            new[] { "\n\n" },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// D-415: the final paragraph of the previous scene, with CRLF normalized and blank lines marking paragraphs. The
    /// previous scene's separate close summary is context, not the handoff.
    /// </summary>
    private static string? LastParagraph(string? scene)
    {
        var paragraphs = Paragraphs(scene);
        return paragraphs.Length > 0 ? paragraphs[^1] : null;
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

    /// <summary>
    /// D-415 (operator 2026-12-17): the shared <see cref="WritingStyle"/> directive list is also printed by the character
    /// renders, where "Stay inside this character's perceptions" is correct and "Move between locations" serves the
    /// story. The shared SCENE writer is third-person with explicit narration authority and is bound to the plan's single place, so
    /// those two directives contradict the scene prompt's own rules. The character prompts keep the unfiltered list.
    /// </summary>
    private static IEnumerable<string> SceneStyleDirectives(WritingStyle style, int rung, bool continues)
        => style.DirectivesFor(rung).Where(directive =>
            !directive.Contains("Stay inside this character's perceptions", StringComparison.Ordinal)
            && !directive.Contains("Move between locations", StringComparison.Ordinal)
            && !(continues && directive.Contains("before anything explicit happens", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// D-607 (session 9aed5daa step 30): a finish beat is rendered at the finish storylet's own band (rung 5, Hardcore),
    /// whose general act list names penetration, oral sex and orgasms. On a finish of a manual act that list contradicts
    /// the finish contract's "no new act / no penetration the open act did not stage" must-not, and the writer followed
    /// the style. The finish is staged on the open act; the rung describes intensity, not a licence for a new act.
    /// </summary>
    public const string FinishPrecedence =
        "Finish precedence: this beat stages only the open act's release and the chosen landing. The rung's general "
        + "act list (penetration, oral sex, orgasms) describes intensity, not a new act; do not add a penetration, "
        + "oral sex or another act the open act did not stage.";

    private static bool IsFinishBeat(BeatContract contract)
        => contract.StopCondition.EndsWith("finish is on the page and finished", StringComparison.OrdinalIgnoreCase);

    private static string FormatStyle(
        WritingStyle style,
        IntensityRung rung,
        WordRange wordTarget,
        bool continueFromPreviousPage,
        bool pairHandoffApplies,
        bool silent,
        bool finishBeat)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(rung);
        ArgumentNullException.ThrowIfNull(wordTarget);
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
        // them beside the voice and heat rules, not only in the system block. A silent stop overrides attribution, or the
        // generic instruction would undo the stop clause in the STYLE section itself.
        body.Append(silent
                ? "Attribution: no dialogue is required or wanted - do not write spoken or quoted words. "
                : "Attribution: every line of dialogue names its speaker in the sentence itself - \"Ken said\", "
                  + "\"Becky said\" - never a bare quoted line and never an outside tag. ")
            .Append(continueFromPreviousPage
                ? pairHandoffApplies
                    ? "Continue at the same moment the previous page ended: open with the next action, never repeat or "
                      + "paraphrase the previous page's closing; no establishing clause, no re-description of the room, "
                      + "the position or the clothes."
                    : "The previous page's ending has already happened: open with this beat's next action, never repeat or "
                      + "paraphrase the previous page's closing; no establishing clause, no re-description of the room, "
                      + "the position or the clothes."
                : "Open the scene by establishing, in one clause, who is present and where they are (one clause, not a "
                  + "paragraph of setting).")
            .AppendLine();
        body.Append("Perspective: ").Append(style.Perspective)
            .Append(" | Tense: ").Append(style.Tense).AppendLine();
        // 2026-12-04 (operator: "this is the legacy hardcore style ... matched exactly"): the scene prompt prints the
        // legacy Style Guide's five fields for the beat's intensity rung, not a compressed scene/heat pair. The rung
        // entries carry the legacy's exact text (Prose Style / Voice / Tone / Focus / Heat Level).
        body.Append("Rung ").Append(rung.Rung.ToString(CultureInfo.InvariantCulture))
            .Append(" (").Append(rung.Label).Append(")").AppendLine();
        body.Append("Prose Style: ").Append(rung.Directives.Prose).AppendLine();
        body.Append("Voice: ").Append(rung.Directives.Voice).AppendLine();
        body.Append("Tone: ").Append(rung.Directives.Tone).AppendLine();
        body.Append("Focus: ").Append(rung.Directives.Focus).AppendLine();
        body.Append("Heat Level: ").Append(rung.Directives.Heat).AppendLine();
        body.Append("Scene guidance: ").Append(rung.Directives.Scene).AppendLine();
        // D-506: rung-3's authored "avoid graphic anatomical descriptions" does not override the explicit act contract's
        // required contact words. The precedence line is code-level; the authored rung text is left for a content pass.
        if (rung.Rung == 3)
        {
            body.AppendLine(DramaPromptBuilder.ActTermsStylePrecedence);
        }

        if (finishBeat)
        {
            body.AppendLine(FinishPrecedence);
        }
        // D-418: the scene writer gets the same rung rules the position prompts already get. At rung 5 that is the
        // "do not slow for atmosphere" rule; without it the scene had the heat descriptors but not the pacing half.
        if (rung.RulesOfThumb.Count > 0)
        {
            body.Append("Rules of thumb: ").Append(string.Join(" | ", rung.RulesOfThumb)).AppendLine();
        }

        if (rung.Avoid.Count > 0)
        {
            body.Append("Heat avoid: ").Append(string.Join(" | ", rung.Avoid)).AppendLine();
        }

        foreach (var directive in SceneStyleDirectives(style, rung.Rung, continueFromPreviousPage))
        {
            body.Append("- ").Append(directive).AppendLine();
        }

        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// D-371: whether the composed contract's stop line forbids speech. It reads the same `Stop at:` text the writer
    /// receives, so the scene template does not advise dialogue in the same prompt where the act orders silence.
    /// </summary>
    public static bool StopClauseForbidsSpeech(BeatContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        if (IsSpeechFree(contract.StopCondition))
        {
            return true;
        }

        foreach (var clause in contract.MustInclude)
        {
            var index = clause.IndexOf("Stop at:", StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && IsSpeechFree(clause[(index + "Stop at:".Length)..]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSpeechFree(string stopLine)
    {
        if (string.IsNullOrWhiteSpace(stopLine))
        {
            return false;
        }

        var words = new[]
        {
            "before either of them speaks",
            "before anyone speaks",
            "before a word",
            "before they speak",
            "no one speaks",
            "nobody speaks",
            "without speaking",
            "no dialogue",
            "in silence",
            "in complete silence",
        };

        foreach (var token in words)
        {
            if (stopLine.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>The composed scene prompt: its sections and the ordered text sent to the model.</summary>
public sealed record ScenePrompt(
    IReadOnlyList<PromptSection> Sections,
    string Text,
    SceneNarrationContext? Narration = null)
{
    /// <summary>
    /// D-506: the one authoritative scene system message (the SCENE section's body). The user <see cref="Text"/> no
    /// longer repeats it.
    /// </summary>
    public string SystemText => Sections.Single(section => section.Section == DramaPromptSection.System).Body;
}
