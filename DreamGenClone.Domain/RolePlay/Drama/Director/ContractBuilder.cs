using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one contract build (stage 4, ARCHITECTURE-V2 section 11).</summary>
/// <param name="ArrivedAgentIds">
/// The bound agents the plan records as brought into the scene by the beat's own declared <c>move</c>/<c>move_to</c>
/// (<see cref="StepPlan.ArrivedAgentIds"/>). A position whose agent arrived gets the arrival as a must-include clause, so
/// "he comes to her" is an event of the beat rather than a silent teleport. Null/empty means the beat moved nobody.
/// </param>
/// <param name="SceneLocationLabel">
/// The authored label of the plan's recorded place, when the caller knows it. A storylet that declares a relocation
/// gets a must-include clause naming where the beat takes the pair ("she leads him out to the garden"), because a
/// relocation is a WALK the reader has to see, not a cut to a new room; without a label the clause falls back to the
/// place id.
/// </param>
/// <param name="RelocationApplied">
/// Whether the storylet's private-relocation policy actually moved the beat (S4b, 2026-11-20): an unconditional
/// <c>private</c> always does; a <c>private-if-needed</c> does only when the place it started in was not private enough.
/// A suppressed policy is a beat in the room the pair are already in, so an arrival there is the ordinary
/// "he comes to her" clause and NOT the relocation walk. Defaults to <c>true</c> so a caller that predates the
/// conditional policy keeps the unconditional reading of <see cref="Storylet.Relocation"/>.
/// </param>
public sealed record ContractRequest(
    StoryletEntry Storylet,
    IReadOnlyDictionary<string, string> Bindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<ResolvedNoticing> Noticing,
    TempoBounds Tempo,
    string TempoId,
    int Rung,
    IReadOnlyList<string> BoundaryRuleIds,
    IReadOnlyDictionary<string, AgentControl> AgentControl,
    IReadOnlyDictionary<string, string>? AgentDisplayNames = null,
    IReadOnlyDictionary<string, string>? Spouses = null,
    IReadOnlyList<string>? ArrivedAgentIds = null,
    string? SceneLocationLabel = null,
    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN A.6): the scene brief. Its <see cref="SceneBrief.MustNotClauses"/> are the frame's
    /// ENFORCEABLE half and are appended to every position's <c>mustNot</c>, because a place's limit that only the writer
    /// knows is a suggestion. The brief never adds a must-include and never changes the resolved branch.
    /// </summary>
    SceneBrief? Brief = null,
    bool RelocationApplied = true,
    /// <summary>
    /// 2026-11-21: the beat records the marriage bed as its place and her husband is one door away (the place ranking's
    /// <c>MaritalRisk</c>). Every position's contract then carries the door/risk clause, because the marital room is a
    /// deliberate choice with consequences, not a private room like any other.
    /// </summary>
    bool MaritalRoomRisk = false,
    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending the engine selected from the move catalog. When set, the scene
    /// section states where it lands and how she takes it â€” the beat itself carries no place, so without this the writer has
    /// to invent one, which is exactly the drift the per-act finish beats encoded.
    /// </summary>
    FinishChoice? Finish = null,

    /// <summary>
    /// 2026-11-21: the authored label of the place the most recent encounter happened in (the newest <c>scene-open</c>'s
    /// <c>loc</c>). A beat that carries her confession gets a grounding clause naming it, so a confession cannot invent
    /// "on this table" when the encounter was in the guest room.
    /// </summary>
    string? EncounterPlaceLabel = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the condition a mid-scene <c>scene-transforming</c> theme added to this scene ("someone
    /// is watching"). It joins every position's must-include; it never replaces the beat's own action or its resolved
    /// branch, which is what "add a condition to the scene rather than replace the scene's contract" means.
    /// </summary>
    string? SceneCondition = null,
    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the payloads of the hard boundary rules in force for this step, so each position's
    /// contract can carry the rule's CONCRETE must-not clause. <see cref="BoundaryRuleIds"/> is the applicable set (the
    /// caller applies <c>BoundaryRuleApplicability</c>); a rule whose payload is absent here simply contributes no clause,
    /// which keeps a caller that predates the payload (a fixture) compiling and behaving as before.
    /// </summary>
    IReadOnlyList<BoundaryRuleEntry>? BoundaryRules = null,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23, THEME-MODEL Â§4): the scenario's other men, in pool order (<c>other</c>, then
    /// <c>other2</c>, â€¦). When there are two or more, every position of a beat that binds a pool role carries a clause
    /// naming the bound suitor and a prohibition on handing his part to the other man. Null/one means the scenario has a
    /// single other man, so every caller that predates this field builds a byte-identical contract.
    /// </summary>
    IReadOnlyList<string>? OtherManNames = null,
    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): how much of a betrayal her night has reached, read from committed state by the
    /// caller (<see cref="BetrayalHistory.Of"/>). A confession beat and a discovery beat use it to name what actually
    /// happened â€” "a blowjob", not "cheating" â€” instead of writing the binary disclosure. Null means the caller does not
    /// run the scale (a fixture, a preview) and every contract is exactly as it was before this release.
    /// </summary>
    BetrayalRecord? Betrayal = null,
    /// <summary>
    /// B2 (2026-11-28, session 4b579265): the bound agents who ALREADY arrived at the house earlier in the night. A beat that
    /// brings one of them into a room must stage a move from elsewhere in the house, never a second party arrival - the audit
    /// night replayed the prologue's arrival at beat 6, bag in hand and front door not yet shut, an hour after it happened.
    /// Appended LAST so every positional caller keeps its meaning.
    /// </summary>
    IReadOnlyCollection<string>? AlreadyInTheHouseAgentIds = null,
    /// <summary>B5: the agents' live runtimes, so a spoken move carries the register its own state implies. Appended LAST.</summary>
    IReadOnlyDictionary<string, AgentRuntime>? Agents = null,
    /// <summary>D-063: the one-line disposition note for a claim beat, from ClaimModes. Null for every other beat.</summary>
    string? ClaimDisposition = null,
    /// <summary>D-063: the mode the plan intends her to reach, written into the clause so the page shows a choice.</summary>
    string? ClaimPlannedMode = null,
    /// <summary>
    /// D-142 spec v2 Â§3/Â§8: the act the scene has open, read from committed state by the caller
    /// (<see cref="ActContinuity.Open"/>). While it is set, an ACT beat's own "one act per beat" sentence and its "a new
    /// act starting" prohibition are the contradiction the spec resolves: they are suppressed and replaced by the
    /// continuity clause â€” named for the wife/other positions, soft (never naming the act) for the husband's. Null means no
    /// act is open, so every contract is exactly as it was before this input existed.
    /// </summary>
    OpenAct? ActInProgress = null,
    /// <summary>
    /// ARC SLICE 1 (ruling 1C, 2026-12-03): the pair's derived knowledge state. Null means the caller does not assemble
    /// a situation (a fixture, an editor preview), and no frame is composed â€” the contract stays byte-identical to the
    /// pre-situation one. A provided state is never defaulted: it is what <see cref="SituationKnowledge.Of"/> returned.
    /// Appended LAST so every positional caller keeps its meaning.
    /// </summary>
    KnowledgeState? Knowledge = null,
    /// <summary>
    /// D-325 (operator 2026-12-13: "he should have full memory of what he saw each act"): the acts the concealed watcher has
    /// already watched this encounter, in order, as the journal recorded them ("his mouth on her breast", "his hands on her
    /// bare skin"). The orchestrator derives them from the committed plans (every step that carried a <c>WatcherPov</c>
    /// position for him) and the step's own <c>act-in-progress</c> fact. Appended to the husband's position as what he is
    /// carrying into this moment, so his private, the return and the confrontation can name what he actually saw instead of
    /// a vague "he knows".
    /// </summary>
    IReadOnlyList<string>? WatchedActs = null,
    /// <summary>
    /// D-393: whether the husband actually watched this encounter/finish (a committed <c>WatcherPov</c> position for him).
    /// A secret knowledge state alone is not watch memory: the display witness writes <c>hides-knows</c> while the husband
    /// only saw the display, not the later finish. The D-322/D-325/D-378 return and finish-memory clauses require this
    /// flag; without it, a display-witness secret must not claim he saw the finish.
    /// </summary>
    bool WatchedEncounter = false,
    /// <summary>
    /// D-432 (operator, session 8adaf99c, 2026-12-17): true while this is the first encounter the husband has watched
    /// (no committed WatcherPov in an earlier encounter scene), false on every later watched encounter, null when the
    /// caller cannot know. It changes the watcher's private reaction, never his sight or the planning.
    /// </summary>
    bool? FirstWatchedEncounter = null,
    /// <summary>
    /// D-434 (operator, 2026-12-17): true while this is the first encounter with this other man (no lovers-before and
    /// no prior intimacy with him), false after. It reaches the wife's private as a novelty reaction, not the scene
    /// contract; the content's <c>fling.first-time</c> remains the first-time beat gate.
    /// </summary>
    bool? FirstTimeWithThisMan = null,
    /// <summary>
    /// D-434: true while this is the first other-man intimacy in the run, false after any earlier other-man encounter.
    /// Per encounter; prior-history lovers-before alone does not assert a prior affair.
    /// </summary>
    bool? FirstTimeCheating = null,
    /// <summary>
    /// ARC SLICE 1 (ruling 3C, 2026-12-03): the husband's scene stance (watches / excluded / serves / participates /
    /// told), or null when the caller has no situation. A frame composes only when both this and
    /// <see cref="Knowledge"/> are known. Appended LAST.
    /// </summary>
    SceneStance? Stance = null,
    /// <summary>
    /// Q5/A3 (2026-12-03, the wardrobe implementor's ruling): the folded garment state per agent
    /// (<see cref="WardrobeStateFold"/>). The act's code still wins on exposure; the wardrobe lets the staging declare
    /// the minimum garment transition that reaches it. Null means no garment state was folded (a fixture, a preview) and
    /// the staging asserts nothing. Appended LAST.
    /// </summary>
    IReadOnlyDictionary<string, CharacterWardrobe>? Wardrobes = null,
    /// <summary>
    /// ARC SLICE 1 (Decision 1A, 2026-12-03): the husband's agent id when the watch frame is active and he is
    /// co-located with the scene. The builder then appends a WATCHER POSITION â€” his own short contract (what he sees,
    /// no touch, no speech) â€” so the frame has a surface to render from. Null on every other beat.
    /// </summary>
    string? WatcherAgentId = null,
    /// <summary>Who controls the open watcher position, from the session's agent-control settings.</summary>
    AgentControl? WatcherControl = null,
    /// <summary>
    /// FINISH-FACIAL MODEL (2026-12-03): the chosen facial state's authored cues and sentence, resolved by the caller from
    /// the <c>finish-facial</c> vocabulary. Null for a non-facial finish; the finish clause then says only the place.
    /// </summary>
    string? FinishFacialDetail = null,
    /// <summary>
    /// D-220 (2026-12-07, operator: "the man can be dominant or not (get on your knees, open your mouth)"). The chosen
    /// control level's authored example and meaning, resolved by the caller from the <c>finish-control</c> vocabulary
    /// (<c>Asks</c>/<c>Leads</c>/<c>Commands</c>). Null on a non-finish beat.
    /// </summary>
    string? FinishControlDetail = null,
    /// <summary>
    /// D-220 (2026-12-07, operator: "different reactions from the wife role (reluctant, eager, begging for it)"). The
    /// chosen receptivity level's authored cues and narrative, resolved by the caller from the <c>finish-receptivity</c>
    /// vocabulary. Null on a non-finish beat.
    /// </summary>
    string? FinishReceptivityDetail = null,
    /// <summary>
    /// FINISH-RETURN RESERVATION (2026-12-03): the composed "what just happened" sentence for the return beat â€” the
    /// finish's place, how the residue was resolved, and how many minutes ago. The return's private thought names it
    /// against the ordinary surface ("here I am beside my husband talking about the weather").
    /// </summary>
    string? RecentFinishDetail = null,
    /// <summary>
    /// D-378 (session a0ea005b step 16): the authoritative terminal finish. The return director uses this to make both
    /// privates describe the same act, place, and resolve instead of relying on incomplete recent-finish shorthand.
    /// </summary>
    FinishMemory? FinishMemory = null,
    /// <summary>
    /// D-316 (operator 2026-12-11): the concealed husband who watches THIS beat â€” the value of
    /// <see cref="WatcherPov.AgentId"/>, computed once by the caller. The builder then appends a
    /// <see cref="PositionKind.WatcherPov"/> position after the pair's: his <c>&lt;covert id="watch"&gt;</c> view and his
    /// private reaction. Null on every beat nobody is watching. This value must never feed the pair's plan â€” no scene
    /// location, no frame choice beyond the concealment rule (W4b), no word band, no cast. Appended LAST.
    /// </summary>
    string? WatcherPovAgentId = null,
    /// <summary>
    /// D-339 (2026-12-13, session 0b4c33f8 beats 9-10): the sightline his hiding place gives him, from the `vantage` fact his
    /// hiding beat wrote. The POV contract prints it so the cover can only describe what the vantage allows and must say
    /// what it hides. Null (no vantage recorded) leaves the clause out - the old shape.
    /// </summary>
    string? WatcherVantage = null,
    /// <summary>
    /// D-377 T1 (2026-12-15): the scene location's authored voyeur text. The POV contract states THIS as the watcher's
    /// vantage in preference to the generic `vantage` fact (D-339), which described a floor strip and said "he cannot see
    /// the whole of them at once" in every place - the hot tub's covert text echoed it ("never both whole").
    /// </summary>
    string? SceneVoyeurDescription = null,
    /// <summary>
    /// DISPLAY EXPOSURE Slice 1: the display's optional openly-nearby husband and his resolved perception/knowledge/
    /// response. When the storylet does not bind him, the builder appends his scene position; when it does, the builder
    /// replaces the row's generic husband clauses with the witness outcome. Null on every non-display beat.
    /// </summary>
    DisplayWitnessDecision? DisplayWitness = null,
    /// <summary>
    /// D-413: the open act's staging position, for a finish renderer. Only an inside finish (the ones that remain in
    /// her) inherits it; the contract prints it as a concrete <c>Staged:</c> position and forbids a silent reset. Null
    /// on every non-finish beat and on a finish with no open act.
    /// </summary>
    string? OpenActStagingHint = null,
    /// <summary>
    /// D-437 (§0 rulings 5-6): the beat's speech bands per bound actor, computed once by the caller from the journaled
    /// <c>speech-mode</c> baselines and committed state. The watcher's hearing clause reads the PAIR's loudest vocal
    /// band; the scene's SPEECH section reads the same bands (one decision path, two consumers). Null when the beat has
    /// no speech modes (no open encounter, an act whose sound forbids speech, a pre-D-437 journal) — every clause keeps
    /// its pre-feature shape. Appended LAST.
    /// </summary>
    IReadOnlyDictionary<string, SpeechBeat>? SpeechBands = null,
    /// <summary>
    /// D-446: the engine-side response to an advance beat. Its clauses are added to the initiator's and target's
    /// positions so the writer renders the answer (accept/refuse/compromise/defer) on the page. Null everywhere else.
    /// </summary>
    AdvanceResponseDecision? AdvanceResponse = null,
    /// <summary>
    /// D-505 (session cfaf5d9f step 5): the previous committed page's staging position key. When an act is already open
    /// and that staging equals the staging this beat selects, the pair are already in it: the contract continues in the
    /// staging instead of asking for the move that reaches it (the move clause otherwise fights the Continue: clause
    /// and the writer replays the previous page).
    /// </summary>
    string? PreviousStagingPosition = null,
    /// <summary>Who controls the concealed watcher POV, from the session's agent-control settings.</summary>
    AgentControl? WatcherPovControl = null,
    /// <summary>
    /// D-527 Phase 5: persisted default private-channel word and sentence bounds from
    /// <see cref="EngineSettings.RequirePrivateTarget"/>. When supplied, every produced <see cref="BeatContract"/>
    /// carries explicit non-null <see cref="BeatContract.PrivateWordTarget"/> and
    /// <see cref="BeatContract.PrivateSentenceTarget"/> values (preserving return and watcher-POV overrides).
    /// </summary>
    PrivateTargetSettings? PrivateTarget = null,
    /// <summary>D-592: plan-time observation grounding for <c>discovery.someone-notices*</c>.</summary>
    DiscoveryGround? DiscoveryGround = null,
    /// <summary>D-601: the resolved <see cref="CoverZone"/> for this beat's facade sightline (if any).</summary>
    CoverZone? FacadeCoverZone = null,
    /// <summary>
    /// D-601: true when the pair are already positioned at the committed facade <see cref="CoverZone"/> from the
    /// prior beat in this encounter, so the act stays at that cover instead of commanding a second move.
    /// </summary>
    bool AlreadyAtFacadeCover = false,
    /// <summary>
    /// D-621 / F9: the plan-time public-surface witness. When the husband is in the scene room and the decided response
    /// is worth rendering (<see cref="HusbandWitness.RendersObserverPosition(HusbandWitnessDecision)"/>), the builder
    /// appends the husband as a scene position with its own private channel, mirroring <see cref="DisplayWitness"/>; a
    /// miss, does-not-care, adjacent or relocating witness leaves him out of the scene and only the shared observer
    /// clause carries him. Null on every beat the witness did not resolve.
    /// </summary>
    HusbandWitnessDecision? HusbandWitness = null,
    /// <summary>D-628: live admitted act families and finish permission for a private-room commitment, rendered only into the wife's private directives.</summary>
    IReadOnlyList<string>? PrivateRoomAdmittedFamilies = null,
    /// <summary>D-628: whether the wife's live private-room commitment currently admits a permitted finish.</summary>
    bool? PrivateRoomFinishPermitted = null);

/// <summary>The positions of one step, ordered by the storylet's role order.</summary>
public sealed record ContractSet(
    IReadOnlyList<PositionPlan> Positions,
    /// <summary>
    /// Q5/A3 (2026-12-03): the garment transitions the staging declared for this beat, to be committed with the step as
    /// engine facts. Empty when the wardrobe already provided the exposure or none is recorded.
    /// </summary>
    IReadOnlyList<GarmentAssertion>? Garments = null,
    /// <summary>
    /// ARC SLICE 1: the frame composed onto this beat, so the caller can commit its state (the watch frame writes
    /// <c>watched</c>). Null when no frame applied.
    /// </summary>
    ActFrame? Frame = null,
    /// <summary>
    /// D-413: the staging this beat selected, when it is a physical act with a position. The plan records its position
    /// so a following finish beat can carry the open act's staging instead of resetting the pose.
    /// </summary>
    StagingChoice? Staging = null);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 12.3: builds the one-render beat contract for every rendering position.
/// A position's contract composes the storylet's own action with the clauses of the outcome branch each check it
/// subjects actually took, the tempo word band, the resolved intensity ceiling, the covert actions it authors, the
/// covert actions it noticed, and the hard boundary rule ids the render must respect. Composing rather than replacing
/// is deliberate: the action is what the character DOES, the branch is what the dice decided about it, and a contract
/// with only one of them is either unwritable (a Perception failure with no behaviour: live <c>wife.keep-distance</c>)
/// or contradictory (a success action asserted beside a refusal: the A5-03 attempt case). Contracts describe only the
/// current moment (I-18): there is no stage, phase, or next beat in a contract. Pure and deterministic.
/// </summary>
public static class ContractBuilder
{
    public static ContractSet Build(ContractRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Bindings);
        ArgumentNullException.ThrowIfNull(request.Checks);
        ArgumentNullException.ThrowIfNull(request.Noticing);
        ArgumentNullException.ThrowIfNull(request.Tempo);
        ArgumentNullException.ThrowIfNull(request.BoundaryRuleIds);
        ArgumentNullException.ThrowIfNull(request.AgentControl);

        var (defaultPrivateWordTarget, defaultPrivateSentenceTarget) = ResolvePrivateTarget(request.PrivateTarget);

        var storylet = request.Storylet.Payload;
        var roles = new List<StoryletRole>(storylet.Roles);
        roles.Sort(CompareRoles);

        // D-506 (2026-12-19, session cfaf5d9f step 9:2): an OPEN ACT is one consistent stop instruction, not the
        // authored base stop ("the act is on the page and finished") beside a mechanics stopHint that says "not
        // finished" and a clause that says "still in progress". The selected act happens on the page, continues while
        // it is in progress, stops before his orgasm/finish, and never repeats or advances. Finish beats keep their own
        // stop semantics.
        var openActBeat = request.Finish is null && IsActBeat(request.Storylet);
        var stopCondition = openActBeat ? OpenActStopClause : storylet.Contract.StopCondition;

        // D-606 (session 9aed5daa step 27, operator: the correct storylet is act.manual.mutual): the same act continuing
        // on the next page must not be handed the mechanics the previous page already played. Re-requiring "her response:
        // she matches his pace and loses hers when he changes; pacing: matched at first, then racing each other" made the
        // writer replay the prior paragraph almost verbatim, and the verifier rejected it as a Continue: restart. The
        // continuation contract keeps the act's ongoing contact but asks for the next moment, not the same opening.
        var sameActContinuation = openActBeat
            && request.ActInProgress is { } continuingAct
            && string.Equals(ActRungs.CodeOf(storylet), continuingAct.Code, StringComparison.Ordinal);

        // GROUP SCENES (2026-11-23, THEME-MODEL Â§2 "Group is not a theme â€” it is a scene shape"). A three-principal beat
        // declares its participants (in the room, wife first). The three clause groups are computed ONCE per beat and
        // attached to every PARTICIPANT's contract:
        //   - the group clause names all of them and says none is a bystander (the positive, must-include half);
        //   - one pair clause per pair the beat's own intimacy-steps stage (the positions/acts belong to that pair);
        //   - one boundary line per participant, projected from the rules in force by that person's sex, so "each
        //     participant's boundaries" is stated for each of them rather than as one undifferentiated list.
        // A bound witness who is NOT in the room (the excluded husband in the hall) does not get these clauses: the
        // group clause is about the room he is outside of. The catalog guarantees the first rendering role is a
        // participant, so the scene render â€” which uses that role's contract â€” always carries them.
        var group = GroupClauses(request, storylet);

        var positions = new List<PositionPlan>();
        // Q5/A3 (2026-12-03): the garment transitions the staging declared for this beat. They commit with the step
        // (same commit as the prose) so the verifier judges against the post-transition wardrobe.
        var garmentAssertions = new List<GarmentAssertion>();
        // D-413: the staging this act beat chose, carried on the plan so a following finish beat can continue the
        // open act's position instead of letting its own writer reset to a fresh one (session beb2e274 beats 10-11).
        StagingChoice? beatStaging = null;

        // ARC SLICE 1: the frame is selected ONCE per beat (not per position) and composed onto every position that
        // renders the beat. It applies to every rung â€” a kiss and a blowjob answer the same visibility question.
        var frame = request.Knowledge is { } knowledge
            ? ActFrames.Select(knowledge, request.Stance, ActRungs.CodeOf(storylet), FramePhase.During)
            : null;

        // D-192 (2026-12-05): a cast clause (the husband outside) is only in the contract when the plan actually stages
        // him. The excluded frame names him in every position's must-include; if the beat declares no rendering husband,
        // the writer is told to stage a character the contract has no position for, and the clause can never be
        // satisfied. The watch frame is different: its watcher position is appended below, so it is staged.
        if (frame is { Id: "excluded" }
            && !roles.Any(role => role.Renders && string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal)))
        {
            frame = null;
        }

        // The watch frame names him too, and its watcher position is appended only when the caller supplies the id. A
        // watch clause with neither a husband role nor a watcher position is the same unsatisfiable cast clause.
        if (frame is { Id: "watch" }
            && string.IsNullOrWhiteSpace(request.WatcherAgentId)
            && !roles.Any(role => role.Renders && string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal)))
        {
            frame = null;
        }

        // D-316 W4b (operator 2026-12-11: "there should be no difference wheather there is a watcher or not â€¦ as far as
        // they know they are fully private"). When a concealed watcher is on the beat, the pair's scene is written from
        // THEIR side: the conceal frame, whatever his derived knowledge says. Without this, the moment he learns
        // something (Secret) the ordinary table would pick the "watch" frame â€” "he is in the room and excluded from it:
        // he watchesâ€¦" â€” and their scene would be told he is watching. His knowledge is his; their scene is their belief.
        if (!string.IsNullOrWhiteSpace(request.WatcherPovAgentId) && request.Knowledge is not null)
        {
            frame = ActFrames.ById("conceal")
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "Contract builder: required conceal act frame is missing.");
        }
        // D-396 (session f093d9bb step 11): a facade CONTACT act is in the shared room with her husband; the D-316
        // conceal frame's "he is somewhere else, with a wall or a door between them" is false there. The pair's belief is
        // that the room's cover hides them, not that he left. State the authored facade sightline (the cover and what he
        // would see if he turns) so the writer cannot leave seen/unseen ambiguous; keep the pair's POV and do not let
        // the conceal frame claim he is elsewhere. A facade with no cover is the verifier's D-239 failure, never a
        // silently invented cover.
        // D-404 (2026-12-16, harness ab2-01 step 6): the facade cover replacement was over-applied to the WATCH frame
        // too. The watch frame already says the husband is in the room; replacing it dropped the watcher position and
        // the "he is in the room" anchor, and the writer left the room. Only the CONCEAL frame (the D-316 "husband
        // somewhere else" falsehood) is replaced; the watch frame and its watcher position stay.
        // D-544: the opening facade contact has no committed cover fact yet; the authored sightline is the room cover
        // the act itself is legal through. Both the conceal-frame facade replacement (D-396) and a covered facade's
        // hidden frame (D-534) state that sightline, so the writer stages the act behind the cover and not in the open.
        var facadeCoverClause = frame is { Id: "conceal" or "hidden" }
            && request.Brief is { ActKind: "facade", ContactAct: true, FacadeSightline: { } facadeSightline }
            ? FacadeCoverClause(facadeSightline, request.AlreadyAtFacadeCover)
            : null;
        var facadeTakeCoverClause = FacadeCover.IsCoverTakeBeat(request.Storylet)
            && request.Brief is { FacadeSightline: { } takeCoverSightline }
            ? FacadeTakeCoverClause(takeCoverSightline, request.FacadeCoverZone?.Position, request.RelocationApplied)
            : null;
        if (frame is { Id: "conceal" } && facadeCoverClause is not null)
        {
            frame = new ActFrame(
                "facade",
                facadeCoverClause,
                "her",
                frame.Knowledge,
                frame.Stances,
                FramePhase.During,
                null);
        }
        // D-350 (2026-12-13, operator: "the follow steps should have had Ken Concealed Prose but did not"): the
        // conceal.watcher family (take / trail / follow) renders the WATCHER, and his prose is his covert - his own hidden
        // view. Its position was a Scene, so the page carried no covert segment at all. The family's husband position is the
        // WatcherPov kind with the covert target, exactly as his POV on the act beats.
        // D-424 (session d87df4c5 step 13): the RETURN of the watcher is not a watch-cover beat. The prefix test used to
        // include `conceal.watcher.return`, so the returning husband still received the 180-340-word watch cover and the
        // writer filled it with a recap from the gap while the scene showed him walking back into the party. The return's
        // recall belongs to his private (D-378); the public scene is his return.
        var concealWatcherBeat = request.Storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
            && !string.Equals(request.Storylet.Id, "conceal.watcher.return", StringComparison.Ordinal);
        // D-343: the scene render uses the FIRST rendering role's contract, so the place clause goes there.
        var sceneRoleName = roles.Where(role => role.Renders).Select(role => role.Name).FirstOrDefault();
        foreach (var role in roles)
        {
            if (!role.Renders)
            {
                continue;
            }

            if (!request.Bindings.TryGetValue(role.Name, out var agentId))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{request.Storylet.Id}': rendering role '{role.Name}' is not bound.");
            }

            if (!request.AgentControl.TryGetValue(agentId, out var control))
            {
                throw ConfigError($"session settings agentControl has no entry for agent '{agentId}'.");
            }

            var isDisplayWitnessPosition = request.DisplayWitness is { } boundDisplayWitness
                && string.Equals(boundDisplayWitness.HusbandAgentId, agentId, StringComparison.Ordinal);

            // B-170 / live DRAMA-VER-001 (wife.keep-distance): the resolved branch and the beat's own action are
            // COMPOSED, never one replacing the other. The earlier A5-03 fix stopped issuing the raw success clause for
            // a non-landing attempt, which was right for the attempt classes because their failure clause supplies an
            // alternative action ("tries to cross and is refused"). Applying "replace" to every class dropped the
            // action for Perception too, leaving the writer no behaviour to stage: the live scene staged a charged
            // moment instead. The rule is now:
            //   - the branch clause states the resolved outcome;
            //   - the beat's action is ALWAYS present, qualified by the branch for an attempt class, unchanged for a
            //     Perception or Presence branch;
            //   - the raw action is never asserted beside a failure (the attempt's qualified form is what is issued).
            var mustInclude = new List<string>();
            // A4.3 (2026-11-28): the hard-class marker belongs to the verifier, not to the writer - the clause reaches the page
            // without it and stays recognisable to the corroboration rule.
            var mustNot = new List<string>(
                storylet.Contract.MustNot.Select(StripHardClassMarker));
            if (concealWatcherBeat)
            {
                if (request.ActInProgress is null)
                {
                    AddDistinct(
                        mustNot,
                        "a kiss, undressing, or sexual contact that the previous page did not already establish");
                }
                else
                {
                    AddDistinct(
                        mustInclude,
                        $"He sees only what the open act ({request.ActInProgress.What}) and his angle actually give him; do not invent a new act or kiss beyond it.");
                }

                if (request.FacadeCoverZone is { } facadeZone
                    && request.Brief?.FacadeSightline is { } sightline)
                {
                    AddDistinct(
                        mustInclude,
                        $"The {facadeZone.Label} hides {string.Join(", ", facadeZone.Covers)} and exposes only {string.Join(", ", sightline.Reveals)}.");
                    AddDistinct(
                        mustNot,
                        $"seeing behind or below {facadeZone.Label}, or inventing contact hidden by {facadeZone.Label}");
                }
            }
            if (request.Brief is { ActKind: "facade", ContactAct: true }
                && request.FacadeCoverZone is { } facadeCoverZone
                && request.Storylet.Id.StartsWith("act.touch.clothed", StringComparison.Ordinal)
                && !facadeCoverZone.Covers.Any(part =>
                    string.Equals(part, "upper-body", StringComparison.Ordinal)
                    || string.Equals(part, "whole-body", StringComparison.Ordinal)))
            {
                AddDistinct(
                    mustNot,
                    $"The {facadeCoverZone.Label} hides only {string.Join(", ", facadeCoverZone.Covers)}: keep the cupped location to the covered lower body or arse and do not touch or cup the breast or expose an upper-body contact.");
            }

            // D-354: every scene states its continuity, fragment clause or not.
            if (string.Equals(role.Name, sceneRoleName, StringComparison.Ordinal))
            {
                AddDistinct(mustInclude, SceneContinuityClause);
            }

            // D-343: the scene's place, stated in the scene's own contract (the first rendering role).
            if (string.Equals(role.Name, sceneRoleName, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(request.SceneLocationLabel))
            {
                var withdrawers = DreamGenClone.Domain.RolePlay.Drama.Journal.PairPlacementIntegrity.WithdrawersOf(request.Storylet);
                if (withdrawers.Count > 0)
                {
                    // D-621 R3 (session 3018b7e7 step 15): a withdrawal beat moves the departing agent out of the staged
                    // place, so the generic stay-put clause ("do not move anyone out of it") contradicts the beat's own
                    // withdraw() and the DRAMA-CFG-006 guard rejects the pair. The withdrawal clause is the place anchor
                    // for these beats; it REPLACES the generic clause rather than being composed beside it.
                    var withdrawingRole = withdrawers
                        .Select(roleOrAgentId => request.Bindings.ContainsKey(roleOrAgentId)
                            ? roleOrAgentId
                            : request.Bindings.FirstOrDefault(pair =>
                                string.Equals(pair.Value, roleOrAgentId, StringComparison.Ordinal)).Key)
                        .FirstOrDefault(roleName => !string.IsNullOrWhiteSpace(roleName));
                    var departingName = withdrawingRole is null
                        ? "The husband"
                        : NameOf(request, withdrawingRole);
                    AddDistinct(
                        mustInclude,
                        SceneWithdrawalPlaceClause(request.SceneLocationLabel, departingName));
                }
                else
                {
                    AddDistinct(
                        mustInclude,
                        ScenePlaceClause(
                            request.SceneLocationLabel,
                            request.ArrivedAgentIds is { Count: > 0 } || DreamGenClone.Domain.RolePlay.Drama.Journal.PairPlacementIntegrity.MoversOf(request.Storylet).Count > 0 || DreamGenClone.Domain.RolePlay.Drama.Journal.PairPlacementIntegrity.IsWorldMovement(request.Storylet)));
                }
            }

            // D-341 (2026-12-13, session 064fd41b beat 9): where the beat's own clause names the body IN THE BODY'S OWN
            // WORDS, a euphemism is a miss the model verifier can see - the page wrote "the wet of her" against a clause
            // naming her pussy and her clit. The must-not says it, so the repair names it rather than leaving it in a
            // must-include the writer can soften.
            if (NamesTheBodyInItsOwnWords(storylet))
            {
                AddDistinct(mustNot, EuphemismProhibition);
            }

            // 2026-12-10 (session 6b17084d step 11): THE WATCHER IS THE HUSBAND. The concealment watcher's authored
            // contract says "He gets himself out of their sight..." and never names the bound husband, so with a
            // background guest present the writer gave the watch to Marcus and sent Ken to the hall. The husband's
            // position (the scene contract's first position) now names him before the generic sentence and forbids a
            // background guest from standing in. The wife/other positions do not get the clause: they do not know he
            // is watching, and a must-include on their private render would leak that.
            if (IsHusbandWatcher(request.Storylet) && IsHusbandPosition(request, agentId))
            {
                AddDistinct(mustInclude, HusbandWatcherClause(request));
                AddDistinct(mustNot, HusbandWatcherSubstitutionProhibition(request));
            }

            // D-589 (session ec027a37 step 5): the camera beats are the husband's action, not the other man's. The authored
            // contract says "He hides a phone..." and with the other man present the writer gave the camera to him (Dean
            // planted the phone in the step-5 page while the device was the husband's). Name the bound husband as the
            // camera's owner/actor and forbid the other man from taking his part, exactly as the watcher family does.
            if (IsHusbandCameraBeat(request.Storylet) && IsHusbandPosition(request, agentId))
            {
                AddDistinct(mustInclude, CameraSubjectClause(request));
                AddDistinct(mustNot, CameraImpersonationProhibition(request));
            }

            if (IsHusbandFacilitatorBeat(request.Storylet) && IsHusbandPosition(request, agentId))
            {
                AddDistinct(mustInclude, HusbandFacilitatorClause(request));
                AddDistinct(mustNot, HusbandFacilitatorSubstitutionProhibition(request));
            }

            if (facadeTakeCoverClause is not null)
            {
                AddDistinct(mustInclude, facadeTakeCoverClause);
            }

            // 2026-12-02 (the b27823f8 read): A MOVEMENT/FRAME BEAT IS NOT AN ACT. Beat 15 of that night was
            // `conceal.watcher.take` and the page performed a handjob inside it, writing no rung and no act: the beat's
            // own action was the hiding. The clause names the beat's kind, so an encounter cannot be staged in a beat
            // that only moves, covers or frames the pair.
            if (IsMovementOrFrameBeat(request.Storylet.Id))
            {
                AddDistinct(
                    mustNot,
                    "a sex act in this beat: it moves, hides or frames the pair, and its own action is the whole of it");
            }

            // D-393: the display witness writes `hides-knows` and makes the husband Secret, but that is knowledge of the
            // display, not watch memory of the encounter. The D-322/D-325 clauses describe what he watched, so they need
            // real watch evidence (a WatcherPov in the committed plans), not just a Secret knowledge state.
            var watchedEncounter = request.WatchedEncounter || request.WatchedActs is { Count: > 0 };

            // D-630: MustInclude also builds the shared scene, so what he privately knows is never put here (neither the
            // knowledge nor a "do not write it" line); it goes to his PrivateDirectives below. Only an Open knowledge is
            // shared.
            if (IsHusbandPosition(request, agentId) && request.WatcherPovAgentId != agentId
                && watchedEncounter
                && request.Knowledge == KnowledgeState.Open
                && !IsReturnBeat(request.Storylet))
            {
                AddDistinct(mustInclude, HusbandKnowledgeClause(KnowledgeState.Open));
            }
            if (IsMovementOrFrameBeat(request.Storylet.Id))
            {
                AddDistinct(
                    mustNot,
                    "a sex act in this beat: it moves, hides or frames the pair, and its own action is the whole of it");
            }

            // 2026-12-08 (operator): a scene-frame beat is world texture, not a teleport. Its own effects may move a
            // character; its prose may not (session deabdb94: the phone put the husband on the road, the last-guest frame
            // emptied a house the state still had him in, and the next beat contradicted both).
            if (storylet.Tags.Contains("content:frame", StringComparer.Ordinal)
                || storylet.Tags.Contains("agenda:frame", StringComparer.Ordinal))
            {
                AddDistinct(mustNot, FrameContinuityProhibition);
                AddDistinct(mustInclude, FrameContinuityClause);
            }

            // 2026-12-08 (operator): the facade is an encounter in the household's presence. A facade scene's beats may
            // not relocate the pair; the public-facade theme's own "never retreat to a private room" becomes the scene
            // rule, so the flirt cannot end the facade before its act plays.
            // 2026-12-26 (D-576): the one exception is the authored route/relocation beat (D-535/D-540; the pair slip
            // to the private place when the act needs it). The route carries its own "she leaves / he is there or
            // arrives" contract; the facade no-retreat clause must not be composed on top of it.
            if (request.Brief is { ActKind: "facade" } && !IsRelocationBeat(storylet))
            {
                AddDistinct(mustNot, FacadeSharedSpaceProhibition);
            }

            // B4 (2026-11-28, session 4b579265): A DISPLAY IS AN OFFER, AND THE PAGE MUST SAY WHETHER IT LANDED. Beat 5 staged
            // `display.flash.ass` aimed at Dean, the prose said Dean "did not look up", and the state recorded the display as
            // seen. Every display act now carries the sentence that makes the page answer the question, so the extraction can
            // report `missed` instead of a gaze nobody made. It is one clause for the whole family rather than twelve content
            // edits, because it is a property of what a display IS.
            // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the engine selected the move, so the page states it â€” where it
            // lands, how she takes it, whether she willed it or he took it. The beat has no place of its own by design.
            if (request.Finish is { } finish)
            {
                // 2026-12-04 (operator: "that is not a good prompt for a finish orgasm, it is rambling"): the direct
                // direction, not a quoted-register report. The storylet's own must-include carries the action, the build,
                // the landing's substance, her answer and the stop; this line states the register and the landing place.
                var where = finish.Move.Key;
                // D-312 (2026-12-10, session 10ce57e1 step 15): this clause was written for the MAN'S finish on every
                // finish. A her-finish move ("His Mouth") therefore demanded "he comes His Mouth" beside the beat's own
                // "she comes" and "one act per beat" - unsatisfiable - and the writer resolved it by resetting the scene
                // and replaying the previous page's lead-in. The clause now names the finisher the move belongs to, in the
                // move list's own words; `LandingPhrase` is the man's map and emitted the raw key for hers.
                if (IsHerFinish(finish))
                {
                    AddDistinct(mustInclude, $"The finish: she comes {HerLandingPhrase(where)}.");
                }
                else if (string.Equals(where, "On Hand", StringComparison.Ordinal))
                {
                    // D-504/D-510 (operator, session 72718500 step 11; session cfaf5d9f step 10): the hand finish is the
                    // handjob's release, not a landing spot and not a target. She keeps using her hand and he lets go in
                    // her grip; she may ask him to let go or talk dirty, but she never names her hand as where he should
                    // finish or asks where to put it. The cum in her hand is only the consequence.
                    var handFinish = HandFinishClauseLead
                        + " - the handjob is what finishes him; there is no landing to ask for: her hand is already on "
                        + "him, she keeps stroking, and he lets go in her grip. She may ask him to let go or not hold back, "
                        + "and she may talk dirty, but she never names her hand as where he should finish or asks where it "
                        + "goes; the cum ends up in her hand as a consequence of her strokes, not an aim.";
                    AddDistinct(
                        mustInclude,
                        finish.Overridden
                            ? handFinish + " He does not ask - he takes it, all of it, and she yields; the page does not "
                              + "pretend she wanted it."
                            : handFinish);
                    AddDistinct(mustNot, HandFinishTargetMustNot);
                }
                else
                {
                    AddDistinct(
                        mustInclude,
                        finish.Overridden
                            ? $"The finish: he comes {LandingPhrase(where)}. He does not ask â€” he takes it, all of it, and she yields; "
                              + "the page does not pretend she wanted it."
                            : $"The finish: he comes {LandingPhrase(where)}.");
                }
                // D-222 (operator, 2026-12-07: "the wife can ask for it"): her ask is its own instruction, so the page
                // cannot read the landing as something done to her when she is the one who wanted it and said so.
                if (string.Equals(finish.Willingness, "ask", StringComparison.Ordinal))
                {
                    AddDistinct(
                        mustInclude,
                        string.Equals(where, "On Hand", StringComparison.Ordinal)
                            ? "Who asks for it: SHE does. She wants this finish and says so - she asks him to let go or not hold back, and he gives it to her. She does not ask where he will finish or name her hand as a target; the page must not read as if he took it."
                            : "Who asks for it: SHE does. She is the one who wants this finish and she says so â€” she asks him for "
                              + "it, and he gives it to her. The page must not read as if he took it.");
                }

                // D-220 (2026-12-07): the man's control and her register are what distinguish one landing from another, not
                // the position. The finish records both (`control`, `receptivity`); the vocabulary's own words make the
                // page stage them â€” "on your knees, open your mouth" for a commanding man, her cues for the level she
                // took it at. Without this the page only knew willing-vs-overridden.
                if (request.FinishControlDetail is { Length: > 0 } controlDetail)
                {
                    AddDistinct(
                        mustInclude,
                        string.Equals(where, "On Hand", StringComparison.Ordinal)
                            ? HandFinishControlClause(finish.Control)
                            : $"His control at the finish ({finish.Control}): {controlDetail}");
                }

                if (request.FinishReceptivityDetail is { Length: > 0 } receptivityDetail)
                {
                    AddDistinct(mustInclude, $"How she takes it ({finish.Receptivity}): {receptivityDetail}");
                }
                // FINISH-FACIAL MODEL (2026-12-03): a facial finish carries the authored facial state, not just its
                // label. Session b820505c step 18: the contract said "Facial Eyes Closed" and the page said "it landed";
                // the model's cues ("Lids pressed shut, brows furrowed or relaxed / braced or resigned") are what the
                // page should render.
                if (request.FinishFacialDetail is { Length: > 0 } facialDetail)
                {
                    AddDistinct(mustInclude, "Her face as it lands: " + facialDetail);
                }

                // The page names the substance and its coverage: a facial finish written as "it" is the report the
                // operator rejected. Applies to every facial landing (On Face and its variants).
                if (finish.Facial is not null
                    || where.Contains("Facial", StringComparison.Ordinal)
                    || string.Equals(where, "On Face", StringComparison.Ordinal))
                {
                    AddDistinct(
                        mustInclude,
                        "Name what lands: the cum itself, where it goes â€” cheek, lips, under the eye, chin â€” and how she "
                        + "takes it. No 'it', no 'the wet', no euphemism, no cut away.");
                }

                AddDistinct(
                    mustNot,
                    "a different outcome than the one the ending names, or her reaction contradicting the register given");

                // D-413 (session beb2e274 step 11): an inside finish is still the open act. The writer had no position to
                // continue, so it silently reset from the legs-up act to the lap position the finish writer defaulted to.
                // Only the two landings that stay inside her inherit the open act's staging position; a landing that
                // moves off her body (face, mouth, body) may need a reposition, and the finish writer owns that move.
                if (request.OpenActStagingHint is { Length: > 0 } inheritedStaging
                    && FrameBands.InsideFinishLocations.Contains(finish.Move.Key, StringComparer.Ordinal))
                {
                    AddDistinct(mustInclude, "Staged: " + inheritedStaging + ".");
                    AddDistinct(
                        mustInclude,
                        "Stay in that staging through the finish: the page continues from the previous page's position "
                        + "and does not silently reset them to another one.");
                }
            }

            // FINISH-RETURN (2026-12-03): the return beat names what just happened, from the engine's own record.
            if (request.RecentFinishDetail is { Length: > 0 } recentFinish)
            {
                AddDistinct(mustInclude, recentFinish);
            }

            // NO UNDEMANDED ENDING (2026-11-30, session 5e926fee): the writer staged his orgasm on two ACT beats whose own
            // contracts asked for the act and nothing more â€” "the beat ends on this act" and a stop hint are notes the model
            // does not obey. On every beat that is NOT the ending renderer the prohibition is now explicit AND enforceable:
            // the blunt sentence is the instruction the writer reads, the short phrases are what the deterministic verifier
            // matches (S2-11: a rule sentence is dead weight, a forbidden phrase fires).
            // 2026-12-03 (D-168 probe, session fcd2496d): the prohibition belongs to the ACT beats. Applied to every
            // non-finish beat it reached the prologue, whose prose then tripped the phrase matcher ("the party comes").
            // A conversation cannot stage an orgasm, so a non-act beat gains nothing from the clause; movement and frame
            // beats already forbid a sex act above.
            if (request.Finish is null && IsActBeat(request.Storylet))
            {
                AddDistinct(
                    mustNot,
                    "Do NOT write his orgasm in this beat. He does not come, cum, ejaculate, finish or spill here: the beat "
                    + "stops with the act still in progress, and his ending is a separate beat with its own instruction.");

                foreach (var phrase in FinishingPhrases)
                {
                    AddDistinct(mustNot, phrase);
                }
            }

            if (request.Storylet.Id.StartsWith("display.", StringComparison.Ordinal))            {
                AddDistinct(
                    mustInclude,
                    "State whether it landed: if the person it is aimed at does not look, was turned away, or was not there to "
                    + "see it, the page says so plainly and does NOT say he saw it.");
            }
            // S2: the frame's enforceable half. A place's limit that only the writer knows is worthless (SCENE-FRAMING
            // A.6), so the brief's must-not clauses join the storylet's own before the contradiction guard runs. They are
            // never removed by that guard: it only removes a prohibition whose fact types the landed branch establishes,
            // and a frame clause names no fact type.
            if (request.Brief is { MustNotClauses.Count: > 0 } brief)
            {
                foreach (var clause in brief.MustNotClauses)
                {
                    var soundCuedWitness = request.Storylet.Id.Equals("husband.hears-something", StringComparison.Ordinal)
                        || request.HusbandWitness is { Perception: HusbandWitness.PerceptionHeard };
                    if (string.Equals(clause, SceneBriefBuilder.OverheardClause, StringComparison.Ordinal)
                        && (concealWatcherBeat || soundCuedWitness))
                    {
                        continue;
                    }

                    mustNot.Add(clause);
                }
            }
            var resolvedOutcomes = new List<ContractOutcome>();
            var branchFactTypes = new HashSet<string>(StringComparer.Ordinal);

            foreach (var check in request.Checks)
            {
                if (!string.Equals(check.SubjectAgentId, agentId, StringComparison.Ordinal))
                {
                    continue;
                }

                var declared = FindDeclaredCheck(request.Storylet, check);
                var branch = FindOutcome(request.Storylet, check);
                foreach (var clause in branch.Contract.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }

                foreach (var clause in branch.Contract.MustNot)
                {
                    mustNot.Add(clause);
                }

                // S2 resolves exactly two outcomes: the first is taken when the draw is below the propensity (the
                // attempt succeeds) and the second otherwise. The contract states which one happened; it never leaves
                // the writer to infer it from the presence of both clauses.
                var lands = string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal);
                string? alternative = null;
                foreach (var outcome in declared.Outcomes)
                {
                    if (!string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                    {
                        alternative = outcome.Id;
                        break;
                    }
                }

                // The decision alone ("this branch lands") is not a playable instruction: a Perception branch needs to
                // say who notices what, a Disclosure who tells whom, and so on. The class clause is additive; it never
                // replaces the resolved-outcome line the render already states. It travels on the ContractOutcome rather
                // than in MustInclude so the verifier's lexical term check does not reject a scene that depicts the act
                // without repeating the clause's abstract vocabulary. The SUCCESS branch is passed beside the taken one:
                // a non-landing branch's own clause states the failure, so the attempt it must show is read from the
                // branch the beat was trying to reach.
                var decision = DescribeBranch(request, check, declared, branch, declared.Outcomes[0], lands);

                // The action half the writer must stage, joined to the resolved outcome rather than lost with the
                // template's success clause. For an attempt that fell flat this is the qualified attempt; for a
                // Perception or Presence branch it is the beat's authored action verbatim.
                if (decision.ContractAction is { Length: > 0 } contractAction)
                {
                    AddDistinct(mustInclude, contractAction);
                }

                // EROTIC-ARC-PLAN Phase 1 (2026-12-02): AN ACCEPTANCE MUST HAVE A REASON, exactly as a refusal must.
                // `DesireAcceptance` has carried the two-sided propensity since D-079 and a refusal cause clause that
                // nothing ever consumed, so a night could escalate without the page saying why she let it happen. On a
                // beat whose propensity IS the acceptance formula, the branch the dice took names its cause: the desire
                // terms when she lands, the resistance terms when she refuses. The clause the writer is given is the
                // clause the formula actually evaluated.
                if (DesireAcceptance.IsAcceptanceFormula(declared.Propensity))
                {
                    AddDistinct(
                        mustInclude,
                        lands
                            ? DesireAcceptance.AcceptanceClause(DramaRoles.Wife, DramaRoles.Other, DramaRoles.Husband)
                            : DesireAcceptance.CauseClause(DramaRoles.Wife, DramaRoles.Other, DramaRoles.Husband));
                }

                foreach (var factType in decision.FactTypes)
                {
                    branchFactTypes.Add(factType);
                }

                resolvedOutcomes.Add(new ContractOutcome(
                    check.CheckId,
                    check.Class,
                    check.OutcomeId,
                    alternative,
                    lands,
                    decision.Clauses,
                    decision.PlayableClauses));
            }

            // Requirement: a must-not may scope a prohibition to what the beat did not establish, but it may not forbid
            // the very act the resolved branch requires. The content pack carries the scoped wording; this guard keeps
            // an older or third-party payload from building an unsatisfiable contract.
            RemoveContradictoryProhibitions(mustNot, branchFactTypes);

            // The instruction set is the one authored for the rung the beat actually renders at, and it is the LANDED
            // branch's content (iteration 7): a clause written for rung 2 ("barely touching lips") overrides a rung-4
            // directive in practice, which is how a rung-4 ladder beat was written at a tender register on seeds
            // 20261118 and 7. A REFUSED branch never receives the register set: it carries the refusal clause instead
            // (the storylet declares it there), or the same instructions would demand the act the refusal is about and
            // the step would die on the contradiction the way it did before this rule existed.
            var landedHere = resolvedOutcomes.Count == 0 || resolvedOutcomes.All(outcome => outcome.Lands);
            if (!isDisplayWitnessPosition
                && storylet.Contract.MustIncludeByRung is { Count: > 0 }
                && landedHere)
            {
                foreach (var clause in MustIncludeForRung(storylet.Contract, request.Rung))
                {
                    AddDistinct(mustInclude, clause);
                }
            }

            // A rendering position that is not the subject of a resolved check keeps the storylet's own contract: it is
            // the other character in the scene, not the actor whose attempt was decided. The display witness is the
            // exception: his position states only the display's perception/response, never the wife's side of it.
            else if (!isDisplayWitnessPosition && resolvedOutcomes.Count == 0)
            {
                foreach (var clause in storylet.Contract.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }
            }

            if (isDisplayWitnessPosition && request.DisplayWitness is { } witness)
            {
                foreach (var clause in witness.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }

                foreach (var clause in witness.MustNot)
                {
                    AddDistinct(mustNot, clause);
                }
            }

            if (request.DiscoveryGround is { } discoveryGround)
            {
                var wifeName = request.AgentDisplayNames is not null
                    && request.AgentDisplayNames.TryGetValue(discoveryGround.WifeAgentId, out var resolvedWife)
                    && !string.IsNullOrWhiteSpace(resolvedWife)
                    ? resolvedWife
                    : discoveryGround.WifeAgentId;
                var (groundInclude, groundMustNot) = DiscoveryGround.ContractClauses(discoveryGround, wifeName);
                AddDistinct(mustInclude, groundInclude);
                AddDistinct(mustNot, groundMustNot);
            }

            // D-446: the engine answered the advance from the target's state. The writer renders that answer (not the
            // old check template): accept, refuse, compromise or defer is stated on the page for both pair positions.
            if (!isDisplayWitnessPosition
                && request.AdvanceResponse is { } advanceResponse
                && (string.Equals(agentId, advanceResponse.InitiatorAgentId, StringComparison.Ordinal)
                    || string.Equals(agentId, advanceResponse.TargetAgentId, StringComparison.Ordinal)))
            {
                foreach (var clause in advanceResponse.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }

                foreach (var clause in advanceResponse.MustNot)
                {
                    AddDistinct(mustNot, clause);
                }
            }

            if (!isDisplayWitnessPosition
                && request.AdvanceResponse is { AdditionalTargets: { } responseTargets } advanceMatrix)
            {
                foreach (var target in responseTargets)
                {
                    if (!string.Equals(agentId, advanceMatrix.InitiatorAgentId, StringComparison.Ordinal)
                        && !string.Equals(agentId, target.TargetAgentId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (var clause in target.MustInclude)
                    {
                        AddDistinct(mustInclude, clause);
                    }

                    foreach (var clause in target.MustNot)
                    {
                        AddDistinct(mustNot, clause);
                    }
                }
            }

            // D-142 spec v2 Â§3: THE ONE-ACT CONTRADICTION, RESOLVED. While an act is open, an act beat would carry both the
            // act's own "one act per beat" sentence and the continuity instruction â€” two clauses that cannot both be
            // obeyed, which is exactly how "Dean touches her breasts while Becky is still giving him a handjob" reached the
            // page (session 7ad52cbb). The suppression is keyed on the OPEN ACT'S CODE, not on a free-text match: the beat
            // is an act beat when the storylet writes a ladder code, and an act is open when the state says so. The two
            // authored sentences are removed by their exact text (the pack's own words) and the continuity clause takes
            // their place, scoped per position: the wife and the other man read the act's name, the husband never does.
            if (request.ActInProgress is { } openAct && ActRungs.CodeOf(storylet) is not null)
            {
                var open = openAct;
                mustInclude.RemoveAll(clause => string.Equals(clause.Trim(), OneActClause, StringComparison.Ordinal));
                mustNot.RemoveAll(clause => string.Equals(clause.Trim(), NewActProhibition, StringComparison.Ordinal));
                if (IsHusbandPosition(request, agentId))
                {
                    AddDistinct(mustInclude, HusbandContinuityClause);
                }
                else
                {
                    var escalated = !string.Equals(ActRungs.CodeOf(storylet), open.Code, StringComparison.Ordinal);
                    AddDistinct(mustInclude, ContinuityClause(open, request, escalated));
                }
            }

            // D-357 (2026-12-13, session 16ca3505 step 11): the open act belongs to EVERY beat, not only act beats. A camera
            // frame fired mid-encounter (the 69, her orgasm just landed) and the page staged the pair quiet and talking - a
            // reset - because only act beats ever read the open act. The husband's position keeps its own knowledge
            // clauses (D-325); every other position is told the encounter is still going on.
            else if (request.ActInProgress is { } openAround)
            {
                if (!IsHusbandPosition(request, agentId))
                {
                    AddDistinct(
                        mustInclude,
                        request.Finish is not null
                            ? OpenActFinishClause(openAround)
                            : OpenActAroundClause(openAround));

                    // D-532 (session 9f3b8f38 step 17): a mouth landing from an open act that is not already her mouth
                    // on him is a cross-family landing. Without a transition the literal writer stages the open act and
                    // the landing as two simultaneous positions - the unstaged 69 ("his cock slid between her thighs
                    // into her mouth ... His mouth stayed on her clit"). The transition is the finish's staging.
                    if (request.Finish is { } mouthFinish
                        && IsMouthLanding(mouthFinish.Move.Key)
                        && !IsHerMouthOnHimAct(openAround.Code))
                    {
                        AddDistinct(mustInclude, MouthLandingTransitionClause);
                        AddDistinct(mustNot, MouthLandingSimultaneityProhibition);
                    }
                }
            }

            // 2026-11-21 (split 2026-11-21 night): the marital room with her husband one door away. The place ranking only
            // ever chooses it when the state makes it deliberate; the contract then says so, because "the room you share
            // with him, and he could come to it at any time" is the beat's risk, not a fact the writer can infer from the
            // room's name. The REQUIREMENT (the room is the marriage bed) is a short must-include event phrase; the
            // PROHIBITION (do not restage it as the other man's own room / an anonymous hotel) is a short distinctive
            // must-not phrase. The two are deliberately separate: one long explanatory sentence on either channel was
            // echoed by the writer and then failed the lexical mirror check for obeying it (seed 40, step 24).
            if (request.MaritalRoomRisk)
            {
                AddDistinct(mustInclude, MaritalRoomRequirement);
                AddDistinct(mustNot, MaritalRoomProhibition);
            }

            if (!string.IsNullOrWhiteSpace(request.SceneCondition))
            {
                // THEMES-IGNITE: additive, never a replacement. The condition is the scene's, so every rendering position
                // carries it beside its own action.
                AddDistinct(mustInclude, request.SceneCondition);
            }

            // D-123 (2026-11-28): THE ACT'S MECHANICS, COMPOSED. Identity line + mechanics + "use the bodies as described" + stop
            // line. The clause never names a body: the per-character bodies are the prompt's BODIES IN THIS SCENE block, so the
            // same act reads correctly for every cast, and the clause cannot tell the writer to do something the bodies make
            // impossible.
            // D-123 C (2026-11-28, operator ruling): the clause composes for EVERY physical beat - an act or a finish - not only
            // one that declares mechanics. A finish carries no mechanics and its clause must still exist, carry the bodies
            // sentence and end on its own "It ends ...". Mechanics are the optional half, not the gate.
            if (request.Finish is null && (storylet.Mechanics is { } mechanics || IsPhysicalBeat(storylet)))
            {
                // D-359 (2026-12-13, session a87dc946 step 10): the page wrote INTERCOURSE on a mutual-oral beat and ignored the
                // act's identity, mechanics and staging alike - all four misses were the act. The act's own clause is the beat;
                // it goes FIRST in the must-include, before the continuity and the context, so it is the first thing the writer
                // reads and the first thing the repair checks.
                var physical = PhysicalClause(
                    storylet,
                    storylet.Mechanics,
                    WardrobeOf(request, DramaRoles.Wife),
                    WardrobeOf(request, DramaRoles.Other),
                    includeStopLine: !openActBeat,
                    continuation: sameActContinuation);
                if (!mustInclude.Contains(physical, StringComparer.Ordinal))
                {
                    mustInclude.Insert(0, physical);
                }

                if (sameActContinuation)
                {
                    AddDistinct(mustInclude, SameActContinuationClause);
                }

                // 2026-12-02 (THE STAGING IS DATA, operator ruling): an act is a KIND of act, not a picture. Where the
                // bodies are, who drives and what is between them at the contact are read from data â€” the frame's
                // position table filtered by this place's surfaces, and the act's code depth capped by the place's
                // undress limit â€” instead of being frozen into the act's own mechanics. A finish has its own move and a
                // warm-up rung belongs to no family, so both get no staging line; a caller with no brief gets none.
                if (request.Brief is { } sceneBrief
                    && ActStaging.Select(
                        storylet,
                        sceneBrief.PlaceSurfaces,
                        sceneBrief.UndressLimit,
                        RegisterKindOf(storylet),
                        WardrobeOf(request, DramaRoles.Other),
                        WardrobeOf(request, DramaRoles.Wife),
                        // D-192: the act's own entry id names the position (a lap act is a lap). Without this the
                        // staging falls back to the register/order and can contradict the act it is staging.
                        request.Storylet.Id,
                        facadeCoverZone: request.FacadeCoverZone) is { } staging)
                {
                    if (beatStaging is null)
                    {
                        beatStaging = staging;
                    }
                    // D-505 (session cfaf5d9f step 5): an open act already in this staging continues in it. The move
                    // clause would otherwise contradict the Continue: clause and make the writer replay the previous page.
                    // D-601 (session 227283c1): when already at the committed facade cover from the previous beat, the
                    // act begins directly at that cover without relocating.
                    var continuesInStaging = request.ActInProgress is not null
                        && request.PreviousStagingPosition is { Length: > 0 } previousStaging
                        && string.Equals(previousStaging, staging.Position, StringComparison.Ordinal);
                    foreach (var clause in ActStaging.Clauses(
                        staging,
                        continuesInStaging,
                        continuesAtFacadeCover: request.AlreadyAtFacadeCover))
                    {
                        AddDistinct(mustInclude, clause);
                    }

                    if (staging.Garments is { Count: > 0 } declared)
                    {
                        garmentAssertions.AddRange(declared);
                    }
                }

                // ARC SLICE 1 (ruling 2A, 2026-12-03): THE SITUATION FRAME, COMPOSED ONTO THE ACT. One row serves every
                // act in its families: the act supplies the contact, the frame supplies the meaning, the POV and the
                // state. A caller with no knowledge state (a fixture, a preview) gets no frame, so its contract is
                // unchanged; a provided state is the derived coupling and is never defaulted.
                if (frame is not null)
                {
                    AddDistinct(mustInclude, frame.Clause);
                    if (frame.Id == "hidden" && facadeCoverClause is not null)
                    {
                        // D-544: the hidden frame says the cover hides them and he does not watch; the authored
                        // sightline names the room cover that does the hiding (the opening beat has no cover fact yet).
                        AddDistinct(mustInclude, facadeCoverClause);
                    }
                }
            }

            // 2026-11-21, defect 3(b): a beat that plans her confession tells the writer to ground it in the recorded
            // encounter - the place and the act that actually happened - so the page cannot move it to another room.
            if (PlansConfession(storylet))
            {
                AddDistinct(mustInclude, ConfessionGrounding.ContractClause(request.EncounterPlaceLabel));
            }

            // THE CHEATING GRADIENT (2026-11-23): the confession and the discovery name the ACT, not the binary. The
            // caller supplies her night's highest betrayal weight; a blowjob is a mouth-band act and intercourse is the sex
            // band, and the clause below the threshold says so explicitly, so the page cannot upgrade a handjob to "we had
            // sex" (or soften intercourse to hands). Null keeps every fixture and preview contract byte-identical.
            if (request.Betrayal is { Gravity: > 0 } betrayal)
            {
                if (PlansConfession(storylet))
                {
                    AddDistinct(mustInclude, BetrayalConfessionClause(betrayal));
                }
                else if (PlansDisclosure(storylet))
                {
                    AddDistinct(mustInclude, BetrayalDiscoveryClause(betrayal));
                }
            }

            // The pair the beat stages (iteration 7; channel split 2026-11-19). A must-include is verified as an EVENT
            // the prose must contain, so it can carry only the POSITIVE half of the declaration: the intimacy belongs
            // to the pair. The other half - nobody else touches either of them or takes a part - is an ABSENCE and can
            // never be an event; it travels on the forbidden channel, which is exactly where "must not happen" lives.
            // Measured defect: a public-room ladder.1a failed all three attempts because the must-include demanded "no
            // other character present takes either part" and every real party has bystanders.
            if (storylet.ExclusivePair is true)
            {
                if (request.Stance == SceneStance.Hidden)
                {
                    // D-534: a covered pair's witness is in the room but the cover hides the act from them; the generic
                    // "a witness may be present and may watch" would contradict the hidden frame.
                    AddDistinct(mustInclude, HiddenExclusivePairClause(request, role, roles));
                    AddDistinct(mustNot, HiddenExclusivePairProhibition);
                }
                else
                {
                    AddDistinct(mustInclude, ExclusivePairClause(request, role, roles));
                    AddDistinct(mustNot, ExclusivePairProhibition);
                }
            }

            // B13 ROOT CAUSE (2026-11-26, session f04216cc): THE OTHER MAN WAS ONLY NAMED WHEN THERE WERE TWO SUITORS. In a
            // one-other session `fling.approach` asked for "a man she has never had and makes the first move" with no name in
            // it, and the writer sent her to a background guest (Dana) instead of the bound man - then kept the facts pointing
            // at Dean, so the page and the state disagreed and a same-sex boundary was crossed on the way.
            // The pairing clause below is not a fix for that beat: it is the contract telling every beat of this kind WHO the
            // other man is, that he is the one she wants, and that anyone else in the room is not a party to it. That is the
            // level the defect lives at, and it is why no repair instruction is needed to prevent it.
            if (storylet.ExclusivePair is not true
                && DramaRoles.OtherBindings(request.Bindings).Count > 0
                && !storylet.Tags.Contains(HumiliationTag, StringComparer.Ordinal)
                && BeatIsAboutTheOtherMan(request.Storylet))
            {
                AddDistinct(mustInclude, TheOtherManIsTheTargetClause(request));
                AddDistinct(mustNot, OtherManImpersonationProhibition);
            }

            // GROUP SCENES: the participant's own clauses. `group` is null for every ordinary beat, so no existing
            // contract changes.
            if (group is { } scene && scene.ParticipantAgentIds.Contains(agentId, StringComparer.Ordinal))
            {
                AddDistinct(mustInclude, scene.GroupClause);
                foreach (var pairClause in scene.PairClauses)
                {
                    AddDistinct(mustInclude, pairClause);
                }
            }

            // COHESION STAGE 1, defect 2 (2026-11-22): the humiliation family's receiver must be bound in WORDS, not only
            // in the fact. The measured beat recorded humiliation(a=Becky, b=Ken) while the prose staged Becky in bed
            // with Ken and made DEAN wait outside â€” the humiliation landed on the other man because the contract never
            // said which of the two men it belongs to. Every content:humiliate beat therefore carries the speaker, the
            // receiver and the other man's non-acting presence, plus the prohibition that names the swap. It is keyed by
            // TAG, so a future humiliate.* storylet cannot ship without it.
            if (storylet.Tags.Contains(HumiliationTag, StringComparer.Ordinal))
            {
                AddDistinct(mustInclude, HumiliationBindingClause(request));
                AddDistinct(mustNot, HumiliationBindingProhibition(request));
            }

            // MULTIPLE OTHER MEN (2026-11-23): with two or more other men in the cast, "the other man" is ambiguous on the
            // page. Every position of a beat that binds a pool role states WHICH suitor the beat is about, and carries the
            // prohibition that keeps one man's part from being handed to the other. Single-other scenarios are untouched
            // (OtherManNames is null or one there), so no existing contract changes.
            if (request.OtherManNames is { Count: >= 2 }
                && DramaRoles.OtherBindings(request.Bindings).Count > 0)
            {
                AddDistinct(mustInclude, OtherManBindingClause(request));
                AddDistinct(mustNot, OtherManBindingProhibition);
            }

            // The scene loop (2026-11-20): an escalation beat inside an OPEN scene is told, in the contract the writer
            // must satisfy, that this beat is more of the encounter. Without it the measured default night cut back to
            // the party after every landed rung: the brief was advisory and the storylet's own contract named only the
            // single act, so the writer had no instruction that the act was already underway. The clause travels on
            // must-include only for the LANDED branch (a refused crossing must not be told to continue the act it
            // refused) and only for the ladder/finish families, where "the encounter" is unambiguous.
            if (landedHere
                && !AnyCheckRefused(request)
                && request.Brief is { SceneOpen: true }
                && (storylet.Tags.Contains("ladder", StringComparer.Ordinal)
                    || storylet.Tags.Contains("finish", StringComparer.Ordinal)))
            {
                AddDistinct(mustInclude, ContinueEncounterClause);
            }

            // ARCHITECTURE-V2 section 16.1 rule 3: the beat's declared movement is an EVENT OF THE BEAT. A position the
            // plan brings into the scene says so in its contract, so the writer stages the walk-in instead of cutting to
            // the character already in the room (the live 3d22aa48 shape: the husband stayed in the hallway for eleven
            // beats because no beat could stage him arriving).
            //
            // A beat that RELOCATES the pair (a declared 'relocation', added 2026-11-19) gets the stronger clause: the
            // place is named and the leaving is part of the beat. That is the difference between "he comes to her" in a
            // room they were both already in and "she takes his hand and leads him out": the second is a walk the reader
            // must see, and the measured nymphomaniac night stayed in the living room for 18 of 25 beats because no
            // clause ever asked them to go anywhere.
            var arrived = request.ArrivedAgentIds is not null
                && request.ArrivedAgentIds.Contains(agentId, StringComparer.Ordinal);
            // B2 (2026-11-28): an act whose own must-include says the character STAYS cannot also be told to stage their
            // arrival - the two clauses contradicted each other in one contract ("show him not moving while the room moves
            // around him" beside "Ken arrives in this scene during the beat"), and the writer obeyed the arrival.
            var staysPut = SaysStaysPut(storylet.Contract);
            if (arrived && !staysPut && storylet.Relocation is not null && request.RelocationApplied)
            {
                AddDistinct(mustInclude, RelocationClause(NameOf(request, role.Name), request.SceneLocationLabel));
            }
            else if (arrived && !staysPut)
            {
                AddDistinct(
                    mustInclude,
                    ArrivalClause(
                        NameOf(request, role.Name),
                        request.AlreadyInTheHouseAgentIds is not null
                        && request.AlreadyInTheHouseAgentIds.Contains(agentId, StringComparer.Ordinal)));
            }

            var covertActions = new List<string>();
            foreach (var action in storylet.Contract.CovertActions)
            {
                if (request.Bindings.TryGetValue(action.ActorRole, out var actor)
                    && string.Equals(actor, agentId, StringComparison.Ordinal))
                {
                    covertActions.Add(action.Id);
                }
            }

            var noticed = new List<string>();
            foreach (var resolution in request.Noticing)
            {
                if (resolution.Noticed
                    && string.Equals(resolution.ObserverAgentId, agentId, StringComparison.Ordinal)
                    && !noticed.Contains(resolution.ActionId, StringComparer.Ordinal))
                {
                    noticed.Add(resolution.ActionId);
                }
            }

            // BOUNDARY-PROSE (2026-11-22): a hard boundary rule's PROSE half. The rule set is the plan's applicable set,
            // and the concrete clause lives in the payload, so every rendering position is told the prohibition in the
            // same words the verifier's lexicon enforces. The clauses are their own list (not MustNot entries): the
            // must-not lexical check treats a clause as present only when EVERY content word appears, and a long boundary
            // sentence would become a coincidental word-mirror. Deduplicated in rule-id order, so the shipped no-same-sex
            // rule and the gay deal-breaker (same prohibition) state it once.
            var boundaryClauses = new List<string>();
            if (request.BoundaryRules is { Count: > 0 } boundaryPayloads)
            {
                foreach (var boundaryId in request.BoundaryRuleIds)
                {
                    foreach (var boundary in boundaryPayloads)
                    {
                        if (!string.Equals(boundary.Id, boundaryId, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var boundaryClause = boundary.Payload.Clause;
                        if (!string.IsNullOrWhiteSpace(boundaryClause))
                        {
                            AddDistinct(boundaryClauses, boundaryClause);
                        }

                        break;
                    }
                }
            }

            // GROUP SCENES: the journaled participant list and the per-participant boundary lines belong to the
            // participants' contracts. A non-participant witness gets null on all three, which is the truth about his
            // beat: he is not in the room and the group's limits are not his to satisfy.
            var inGroup = group is { } g && g.ParticipantAgentIds.Contains(agentId, StringComparer.Ordinal);

            // D-063 (2026-11-26): THE MODE AND THE DISPOSITION. A claim beat is where she decides what to do about her husband,
            // and the measured night recorded only `decided{answer: agreed}` - the choice itself was never a value, so the prose
            // could not be held to one. The plan now states the mode she should reach and the one line her own numbers imply,
            // so the writer stops making an appetite wife hesitate for permission and stops giving a loyal wife a decision she
            // has not made.
            if (string.Equals(request.Storylet.Id, "om.claim", StringComparison.Ordinal)
                || string.Equals(request.Storylet.Id, "wife.test-him", StringComparison.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(request.ClaimDisposition))
                {
                    AddDistinct(mustInclude, request.ClaimDisposition);
                }

                if (!string.IsNullOrWhiteSpace(request.ClaimPlannedMode))
                {
                    AddDistinct(mustInclude, ClaimModeClause(request.ClaimPlannedMode));
                }
            }

            // B5 REGISTER (2026-11-28, session 4b579265): the om family's moves are spoken, and HOW he speaks them is a state
            // reading, not a writer choice. The clause lands on the position of the man doing the asking, resolved from his own
            // assertiveness and self-regard.
            if (RegisterClause.Applies(request.Storylet.Id)
                && request.Bindings.TryGetValue(DramaRoles.Other, out var speakerId)
                && string.Equals(speakerId, agentId, StringComparison.Ordinal))
            {
                var register = RegisterClause.Of(
                    request.Agents is not null && request.Agents.TryGetValue(agentId, out var speaker) ? speaker : null);
                if (register is not null)
                {
                    AddDistinct(mustInclude, register);

                    // D-070 (2026-11-26): the register and the act's own clause disagreed in so many words - the act said "He asks
                    // ONE question... names no act" and the register said "no question mark where a statement belongs", so the
                    // writer obeyed the register and produced a statement naming the act (Pass 4, beat 4). The precedence is
                    // stated in the same block, once, so a writer reading the two clauses in sequence is told which one governs.
                    AddDistinct(
                        mustInclude,
                        "Where this beat's own clause says what he must say or do - ask one question, name no act, say it plainly - "
                        + "THAT clause wins. The register above describes the tone of it, never whether it happens.");
                }
            }

            // D-344 (2026-12-13, operator: "WHY WOULD there be a slip away and NOT NAME where it goes - it makes no sense"):
            // content names WHERE the beat goes with the {place} placeholder, and the engine fills the resolved label. A
            // clause that asks for the place on a beat with no label is a configuration error, never a silent omission.
            if (openActBeat)
            {
                // D-506: the authored one-act sentence is a second stop instruction ("stop at its completion"). The
                // unified open-act stop clause is now the one stop instruction; the content is left untouched (the
                // converter/content source is outside D-506's approved scope). Remove it BEFORE ResolvePlace, which
                // returns a new list when a {place} placeholder is present.
                mustInclude.RemoveAll(IsLegacyActStopClause);
            }

            var resolvedMustInclude = ResolvePlace(mustInclude, request);
            var resolvedMustNot = ResolvePlace(mustNot, request);

            var watcherPosition = concealWatcherBeat
                && string.Equals(role.Name, DramaRoles.Husband, StringComparison.Ordinal);
            if (watcherPosition && !covertActions.Contains(WatcherPovCovertId))
            {
                covertActions.Add(WatcherPovCovertId);
            }

            // D-378 (session a0ea005b step 16): the husband's return knowledge must reach his own actor prompt even
            // though D-179 withholds the shared scene's must-includes from a Scene position. These are actor-private
            // directives, never a licence to write the shared public scene.
            var privateDirectives = new List<string>();
            if (IsHusbandPosition(request, agentId) && request.WatcherPovAgentId != agentId
                && (request.WatchedEncounter || request.WatchedActs is { Count: > 0 }))
            {
                if (IsReturnBeat(request.Storylet) && request.Knowledge is { } returnPrivateKnowledge
                    && returnPrivateKnowledge != KnowledgeState.Unaware)
                {
                    AddDistinct(privateDirectives, HusbandKnowsReturnClause);
                    AddDistinct(privateDirectives, HusbandReturnRecallClause);
                    AddDistinct(privateDirectives, HusbandReturnPretenceClause);
                    if (request.FinishMemory is { } watchedFinish)
                    {
                        AddDistinct(privateDirectives, HusbandFinishMemoryClause(watchedFinish));
                    }
                }

                if (request.Knowledge is { } knownPrivateState && knownPrivateState != KnowledgeState.Unaware)
                {
                    // D-325: a husband who knows carries the knowledge and the acts he watched on every beat of his.
                    if (!IsReturnBeat(request.Storylet) && knownPrivateState != KnowledgeState.Open)
                    {
                        AddDistinct(privateDirectives, HusbandKnowledgeClause(knownPrivateState));
                    }

                    if (request.WatchedActs is { Count: > 0 } watchedActs)
                    {
                        AddDistinct(privateDirectives, HusbandWatchedActsClause(watchedActs));
                    }
                }
            }

            if (string.Equals(request.Storylet.Id, "wife.composes", StringComparison.Ordinal)
                && string.Equals(role.Name, DramaRoles.Wife, StringComparison.Ordinal)
                && resolvedOutcomes.Any(outcome => outcome.Lands))
            {
                AddDistinct(privateDirectives, WifeComposesPrivateClause);
            }

            if (IsReturnBeat(request.Storylet)
                && request.Bindings.TryGetValue(DramaRoles.Wife, out var wifeId)
                && string.Equals(agentId, wifeId, StringComparison.Ordinal)
                && request.FinishMemory is { } wifeFinish)
            {
                AddDistinct(privateDirectives, WifeReturnResidueClause(wifeFinish));
            }

            if (watcherPosition && request.FirstWatchedEncounter is { } firstWatch)
            {
                AddDistinct(
                    privateDirectives,
                    firstWatch ? FirstWatcherReactionClause : RepeatWatcherReactionClause);
            }

            if (string.Equals(role.Name, DramaRoles.Wife, StringComparison.Ordinal))
            {
                if (string.Equals(request.Storylet.Id, "world.commit.a-private-room", StringComparison.Ordinal)
                    && request.PrivateRoomAdmittedFamilies is { Count: > 0 } admittedFamilies)
                {
                    var familyText = string.Join(", ", admittedFamilies);
                    var finishText = request.PrivateRoomFinishPermitted == true
                        ? "A permitted finishing move is currently on her table."
                        : "Finishing him is not currently on her admitted table.";
                    AddDistinct(
                        privateDirectives,
                        $"Her private-room willingness admits only these live act families: {familyText}. {finishText}");
                }

                if (request.FirstTimeWithThisMan is { } firstWith)
                {
                    AddDistinct(
                        privateDirectives,
                        firstWith ? WifeFirstTimeWithThisManClause : WifeRepeatWithThisManClause);
                }

                if (request.FirstTimeCheating is { } firstCheating)
                {
                    AddDistinct(
                        privateDirectives,
                        firstCheating ? WifeFirstCheatingClause : WifeRepeatCheatingClause);
                }

                if (IsClothedTouchOfHim(request.Storylet)
                    && request.Bindings.TryGetValue(DramaRoles.Other, out var otherId)
                    && WifeClothedTouchEndowmentClause(request, otherId) is { } endowmentClause)
                {
                    AddDistinct(privateDirectives, endowmentClause);
                }
            }

            // D-576/577/578 (2026-12-26): the composer is the last place a contradictory instruction set can be
            // caught. Fail before the writer sees it; the guard is the regression net for future clause additions.
            ContractContradictionGuard.Validate(
                request.Storylet,
                resolvedMustInclude,
                resolvedMustNot,
                privateDirectives);

            var isReturnPrivate = privateDirectives.Count > 0 && IsReturnBeat(request.Storylet);
            var isReturnHusband = isReturnPrivate && IsHusbandPosition(request, agentId);

            var contract = new BeatContract(
                agentId,
                resolvedMustInclude,
                resolvedMustNot,
                stopCondition,
                request.TempoId,
                request.Rung,
                request.Tempo.WordTarget,
                covertActions,
                noticed,
                request.BoundaryRuleIds,
                resolvedOutcomes,
                boundaryClauses,
                inGroup ? group!.ParticipantAgentIds : null,
                inGroup ? group!.PairClauses : null,
                inGroup ? group!.ParticipantBoundaries : null,
                CovertWordTarget: watcherPosition ? WatcherCovertWordTarget : null,
                PrivateDirectives: privateDirectives.Count > 0 ? privateDirectives : null,
                PrivateWordTarget: isReturnPrivate ? ReturnPrivateWordTarget : defaultPrivateWordTarget,
                PrivateSentenceTarget: isReturnPrivate ? ReturnPrivateSentenceTarget : defaultPrivateSentenceTarget);

            // D-350 addendum (2026-12-13, the DRAMA-CFG-002 crash): the kind stays SCENE. SceneWordTarget counts only
            // Scene positions (D-316), so making the family's only position a WatcherPov left the scene with none and the
            // builder refused the beat. The concealed prose is the scene contract's COVERT SEGMENT (the covert action +
            // target below), not a separate position.
            positions.Add(new PositionPlan(agentId, control, contract, PositionKind.Scene));
        }

        // DISPLAY EXPOSURE Slice 1: the optional openly-nearby husband. The sixteen display rows no longer bind him as a
        // storylet role, so his scene position is appended here from the resolved witness decision. The three knowledge
        // rows already bind him and take the witness clauses in the role loop above; this append never duplicates him.
        if (request.DisplayWitness is { } displayWitness
            && !positions.Any(position => string.Equals(position.AgentId, displayWitness.HusbandAgentId, StringComparison.Ordinal)))
        {
            var witnessMustInclude = new List<string>();
            foreach (var clause in displayWitness.MustInclude)
            {
                AddDistinct(witnessMustInclude, clause);
            }

            var witnessMustNot = new List<string>();
            foreach (var clause in storylet.Contract.MustNot)
            {
                AddDistinct(witnessMustNot, StripHardClassMarker(clause));
            }

            foreach (var clause in displayWitness.MustNot)
            {
                AddDistinct(witnessMustNot, clause);
            }

            var witnessContract = new BeatContract(
                displayWitness.HusbandAgentId,
                witnessMustInclude,
                witnessMustNot,
                stopCondition,
                request.TempoId,
                request.Rung,
                request.Tempo.WordTarget,
                [],
                [],
                request.BoundaryRuleIds,
                PrivateWordTarget: defaultPrivateWordTarget,
                PrivateSentenceTarget: defaultPrivateSentenceTarget);

            positions.Add(new PositionPlan(
                displayWitness.HusbandAgentId,
                displayWitness.Control,
                witnessContract,
                PositionKind.Scene));
        }

        // D-621 / F9: the general public-surface witness. Like the display witness above, a decided inward reaction
        // earns the husband his own scene position, and with it the private channel his response needs; a miss or
        // does-not-care keeps only the shared observer clause and the witness record. A beat that already binds him as a
        // storylet role keeps that role's own position and contract (the beat is his).
        if (request.HusbandWitness is { } husbandWitness
            && HusbandWitness.RendersObserverPosition(husbandWitness)
            && !positions.Any(position => string.Equals(position.AgentId, husbandWitness.HusbandAgentId, StringComparison.Ordinal)))
        {
            if (!request.AgentControl.TryGetValue(husbandWitness.HusbandAgentId, out var husbandControl))
            {
                throw ConfigError(
                    $"Kind='Storylet', EntryId='{request.Storylet.Id}': husband witness position "
                    + $"'{husbandWitness.HusbandAgentId}' has no session agentControl entry.");
            }

            var observerMustInclude = new List<string>();
            foreach (var clause in husbandWitness.MustInclude)
            {
                AddDistinct(observerMustInclude, clause);
            }

            var observerMustNot = new List<string>();
            foreach (var clause in storylet.Contract.MustNot)
            {
                AddDistinct(observerMustNot, StripHardClassMarker(clause));
            }

            foreach (var clause in husbandWitness.MustNot)
            {
                AddDistinct(observerMustNot, clause);
            }

            var observerContract = new BeatContract(
                husbandWitness.HusbandAgentId,
                observerMustInclude,
                observerMustNot,
                stopCondition,
                request.TempoId,
                request.Rung,
                request.Tempo.WordTarget,
                [],
                [],
                request.BoundaryRuleIds,
                PrivateWordTarget: defaultPrivateWordTarget,
                PrivateSentenceTarget: defaultPrivateSentenceTarget);

            positions.Add(new PositionPlan(
                husbandWitness.HusbandAgentId,
                husbandControl,
                observerContract,
                PositionKind.Scene));
        }

        if (request.HusbandWitness is { InScene: true } boundWitness)
        {
            for (var index = 0; index < positions.Count; index++)
            {
                if (positions[index].AgentId != boundWitness.HusbandAgentId)
                {
                    continue;
                }
                var position = positions[index];
                positions[index] = position with
                {
                    Contract = position.Contract with
                    {
                        MustInclude = position.Contract.MustInclude.Concat(boundWitness.MustInclude)
                            .Distinct(StringComparer.Ordinal).ToList(),
                        MustNot = position.Contract.MustNot.Concat(boundWitness.MustNot)
                            .Distinct(StringComparer.Ordinal).ToList(),
                    },
                };
            }
        }

        // D-316 (2026-12-11): the concealed watcher's POV position â€” appended LAST, after the pair's, so the scene
        // contract (Plans[0]) stays theirs and the scene band, the cast and the transcript order are unchanged. It takes
        // precedence over the open-watcher append: after W12 writes `hides-knows`, the ordinary table can select the
        // "watch" frame for a concealed agent, and that path's contract has no covert at all â€” the POV must win.
        if (request.WatcherPovAgentId is { Length: > 0 } watcherPovId
            && !positions.Any(position => string.Equals(position.AgentId, watcherPovId, StringComparison.Ordinal)))
        {
            positions.Add(WatcherPovPosition(request, watcherPovId));
        }
        // DECISION 1A (2026-12-03): the watch frame renders from HIS position â€” a short contract of his own, appended
        // when he is co-located with the scene and the beat does not already bind him.
        // D-532 (session 9f3b8f38 steps 17-18): a finish/resolve beat has no rung code, so ActFrames.Select returns null
        // and the watch frame never composes - yet the husband is still in the room and still watching. Without his
        // position the writer loses the "not spoken to" constraint and gives him dialogue. The same watcher position is
        // appended on a finish/resolve beat whenever the caller supplied a watching husband who is not bound.
        else if (request.WatcherAgentId is { Length: > 0 } watcherId
            && !positions.Any(position => string.Equals(position.AgentId, watcherId, StringComparison.Ordinal))
            && (frame is { Id: "watch" } || IsFinishOrResolveBeat(request.Storylet)))
        {
            positions.Add(WatcherPosition(request, watcherId, frame ?? ActFrames.ById("watch")!));
        }

        return new ContractSet(positions, garmentAssertions, frame, beatStaging);
    }

    /// <summary>
    /// The private-interiority word budget for one rendering position. A position render writes only its covert actions
    /// and its own interiority; the public moment belongs to the shared scene. The tempo <see cref="BeatContract.WordTarget"/>
    /// (200-400 words for <c>tempo.steady</c>) is the SCENE's band, and telling the position to reach it with private text
    /// is what produced long, word-filling interiority. At most two sentences of want, fear or decision is the target;
    /// this is its enforceable, approximate word form. The maximum is checked by the deterministic verifier and the
    /// minimum is advisory only (a character with nothing to say is never failed for writing less).
    /// </summary>
    public static readonly WordRange PrivateWordTarget = new(20, 80);

    /// <summary>
    /// D-378 (session a0ea005b step 16): the returning husband's private must hold the whole watched encounter, the
    /// finish and its resolve, and the ordinary face he deliberately performs. The cast's 20-80 two-sentence cap made
    /// this read as accidental discovery. 80-180 words across 3-6 sentences is enough interiority while keeping the
    /// public scene as the only visible prose.
    /// </summary>
    public static readonly WordRange ReturnPrivateWordTarget = new(80, 180);

    /// <summary>D-378: the sentence range paired with <see cref="ReturnPrivateWordTarget"/>.</summary>
    public static readonly WordRange ReturnPrivateSentenceTarget = new(3, 6);

    /// <summary>D-378: the default private sentence range when no position override exists.</summary>
    public static readonly WordRange DefaultPrivateSentenceTarget = new(1, 2);

    /// <summary>
    /// The deterministic contract text a render prompt carries and the <c>DramaContractIssued</c> event records. One
    /// line per clause group, in a fixed order, so two runs of the same plan produce identical text.
    /// <paramref name="includeWordTarget"/> is false for a position prompt: the position writes private interiority, not
    /// the beat's public prose, so the tempo word band would demand exactly the padding the private target forbids.
    /// </summary>
    /// <summary>
    /// D-179 (2026-12-04, operator: "the husband's prompt is told the wife is drawn to Dean"): the SCENE prompt renders the
    /// must-include; a POSITION prompt does not. The scene writer needs the beat's direction; a character renderer gets
    /// the shared scene plus their own contract (the must-not, the boundaries, the stop, the cover/noticed, the resolved
    /// outcomes), and the must-include's private "why" ("she is drawn to HIM") is the scene's knowledge, not theirs. The
    /// must-include is what leaked the wife's desire into the oblivious husband's prompt.
    /// </summary>
    public static string Render(BeatContract contract, bool includeWordTarget = true, bool includeMustInclude = true)
    {
        ArgumentNullException.ThrowIfNull(contract);

        // Written in words the model can act on. This used to open with a raw agent GUID and render the tempo, the heat
        // ceiling and the boundary rules as internal identifiers ("position 4a3eâ€¦ | tempo tempo.steady | intensity
        // ceiling 3 | boundaries boundary.no-same-sex"), which carry no instruction. A section of opaque tokens teaches
        // a model to skim the very constraints it is supposed to obey.
        var text = new StringBuilder();
        if (includeWordTarget)
        {
            text.Append("Words: ").Append(contract.WordTarget.Min).Append('-').Append(contract.WordTarget.Max)
                .Append("; ").Append(contract.WordTarget.Min).Append(" is a floor, not a preference.")
                .AppendLine();
        }

        text.Append("Pace: ").Append(Readable(contract.TempoId, "tempo."))
            .Append("; do not jump forward in time inside this moment.")
            .AppendLine();

        // The resolved decision, before the clauses that express it. Without this line the only trace of a failure was
        // the vague branch phrase ("the attempt lands on nobody") sitting beside the template's success action (A5-03).
        AppendResolvedOutcomes(text, contract.ResolvedOutcomes);
        if (includeMustInclude)
        {
            AppendClauses(text, "Must include", contract.MustInclude);
        }

        AppendClauses(text, "Must not", contract.MustNot);

        // GROUP SCENES: whose limit each rule is. The lines are prohibitions attributed by person; the verifier's
        // lexicon (the "Boundaries" block below) is still the enforcement, so this block can never widen what is allowed.
        if (contract.ParticipantBoundaries is { Count: > 0 } participantBoundaries)
        {
            AppendClauses(text, "Each person's limits", participantBoundaries);
        }

        text.Append("Stop when: ").Append(contract.StopCondition).AppendLine();
        // D-319: a position whose covert is the reader's material (the watcher POV) gets a real length, stated as a
        // floor â€” the night's 20-90 word covers were the writer treating "a hidden action" as one sentence.
        if (contract.CovertWordTarget is { } covertTarget)
        {
            text.Append("Covert words: ").Append(covertTarget.Min).Append('-').Append(covertTarget.Max)
                .Append("; ").Append(covertTarget.Min)
                .Append(" is a floor, not a preference â€” the covert is this character's view of the act and the reader's ")
                .Append("material for this beat, so give it the room the private does not have.")
                .AppendLine();
        }

        AppendClauses(text, "Cover or imply", [.. contract.CovertActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "You noticed", [.. contract.NoticedActionIds.Select(id => Readable(id, "action."))]);

        // BOUNDARY-PROSE (2026-11-22): state the prohibition in concrete words. The readable rule ids ("no same-sex")
        // name a category, not an act, and a writer cannot act on a category. The payload's clause is the one source of
        // truth; the readable ids remain the fallback for a rule that has no clause yet.
        if (contract.BoundaryClauses is { Count: > 0 } boundaryClauses)
        {
            AppendClauses(text, "Boundaries you may not cross", boundaryClauses);
        }
        else
        {
            AppendClauses(text, "Boundaries you may not cross", [.. contract.BoundaryRuleIds.Select(id => Readable(id, "boundary."))]);
        }

        return text.ToString();
    }

    /// <summary>
    /// The word allowance the shared scene's maximum carries for the reader close, which is rendered after the scene and
    /// to which the tempo band does not otherwise apply.
    /// <para>
    /// DESIGN GAP: ARCHITECTURE-V2 section 13 names a deterministic word band but states no formula for the scene, and
    /// DATA-MODEL defines no close word target at all. The formula implemented here is a proposal:
    /// <c>min = sum of the rendering positions' wordTarget.min</c>,
    /// <c>max = sum of the rendering positions' wordTarget.max + this allowance</c>.
    /// The scene is the beat's one public prose and carries every rendering position's part of the beat plus the close,
    /// so a single position's band cannot describe it. The 80-word allowance stands in for the undefined close target
    /// (one generous reader paragraph) and is deliberately small enough that a single-position 600-word scene is still
    /// over the band at a 20% tolerance. If the design later declares a close target, this constant should be replaced by
    /// it rather than tuned here.
    /// </para>
    /// </summary>
    public const int SceneCloseAllowanceWords = 80;

    /// <summary>
    /// The shared scene's word target: the sum of the positions the scene renders, plus
    /// <see cref="SceneCloseAllowanceWords"/>. See the design-gap note on that constant.
    /// <para>
    /// D-316: only <see cref="PositionKind.Scene"/> positions count. The appended watcher POV writes a covert and a
    /// private segment, never the scene, so counting him would grow the pair's word band by his 80-150 â€” a
    /// watcher-conditional difference in the pair's prompt, which the operator's ruling forbids.
    /// </para>
    /// </summary>
    public static WordRange SceneWordTarget(IReadOnlyList<PositionPlan> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        var scenePositions = ScenePositionsOf(positions);
        if (scenePositions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A scene word target needs at least one rendering position; the scene renders the beat's positions.");
        }

        long min = 0;
        long max = SceneCloseAllowanceWords;
        foreach (var position in scenePositions)
        {
            if (position.Contract.WordTarget.Min < 0 || position.Contract.WordTarget.Max < position.Contract.WordTarget.Min)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Position '{position.AgentId}' has an invalid word target "
                    + $"{position.Contract.WordTarget.Min}-{position.Contract.WordTarget.Max}; a scene word target cannot "
                    + "be derived from it.");
            }

            min += position.Contract.WordTarget.Min;
            max += position.Contract.WordTarget.Max;
        }

        return new WordRange(CheckedWords(min, "minimum"), CheckedWords(max, "maximum"));
    }

    /// <summary>
    /// D-316: the positions that make up the shared scene â€” every rendering position except the appended watcher POV.
    /// The scene prompt, the scene word band and the scene's dimension notes all read this one list, so the watcher can
    /// never change what the pair's writer is told.
    /// </summary>
    public static IReadOnlyList<PositionPlan> ScenePositionsOf(IReadOnlyList<PositionPlan> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);

        var scene = new List<PositionPlan>(positions.Count);
        foreach (var position in positions)
        {
            if (position.Kind != PositionKind.WatcherPov)
            {
                scene.Add(position);
            }
        }

        return scene;
    }

    /// <summary>
    /// The word band the deterministic verifier enforces for the shared scene, and the band the scene prompt states.
    /// The tolerance is the verifier policy's <c>WordBandTolerancePercent</c>; applying it here is what makes the
    /// prompt's "Words: a-b" line and the verifier's rejected band the SAME band (the live failure stated 200-400 in
    /// the prompt while the verifier rejected 662 against 170-460).
    /// </summary>
    public static WordRange SceneWordBand(IReadOnlyList<PositionPlan> positions, int tolerancePercent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tolerancePercent);
        var target = SceneWordTarget(positions);
        var min = (int)(target.Min * (100m - tolerancePercent) / 100m);
        var max = (int)(target.Max * (100m + tolerancePercent) / 100m);
        return new WordRange(min, max);
    }

    private static int CheckedWords(long value, string end)
    {
        if (value > int.MaxValue)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scene word target's {end} overflows an int ({value}); the positions' word targets are implausible.");
        }

        return (int)value;
    }

    /// <summary>
    /// The resolved-outcome lines alone: the scene and the reader close both carry the plan's decision. A close written
    /// without it reinforces whichever branch the prose happened to show, which is how a falls-flat step's closing
    /// paragraph used to read as a success (A5-03).
    /// </summary>
    public static string RenderOutcomes(IReadOnlyList<ContractOutcome>? outcomes)
    {
        var text = new StringBuilder();
        AppendResolvedOutcomes(text, outcomes);
        return text.ToString().TrimEnd();
    }

    private static void AppendResolvedOutcomes(StringBuilder text, IReadOnlyList<ContractOutcome>? outcomes)
    {
        if (outcomes is null || outcomes.Count == 0)
        {
            return;
        }

        foreach (var outcome in outcomes)
        {
            text.Append("Resolved outcome: check '").Append(outcome.CheckId).Append("' took branch '")
                .Append(outcome.OutcomeId).Append('\'');
            if (outcome.AlternativeOutcomeId is { } alternative)
            {
                text.Append(" (not '").Append(alternative).Append("')");
            }

            text.AppendLine(".");
            text.Append(DecisionLine(outcome));
            text.AppendLine();

            // The class-specific instruction that makes the decision playable: who notices what, who tells whom, where
            // the line is crossed or refused. It is additive to the two lines above (A5-03 keeps the decision stated);
            // it is not part of MustInclude because its terms describe the act rather than quote the scene.
            if (outcome.PlayableClauses is not null)
            {
                AppendClauses(text, "Resolved branch must show", outcome.PlayableClauses);
            }
        }
    }

    /// <summary>
    /// The decision line the scene, the close and the verifier's contract share. Only an ATTEMPT class (Crossing,
    /// Disclosure, Commitment) renders as an attempt: its landing branch is the attempt succeeding and its non-landing
    /// branch the attempt failing. A Perception branch renders the perceiver's noticing (or its absence, which is the
    /// concealment holding), and a Presence branch renders the character's presence - neither is an attempt, and telling
    /// the writer to render "the attempt failing" for them is what rejected the correct live concealment scene.
    /// </summary>
    private static string DecisionLine(ContractOutcome outcome)
        => outcome.Class switch
        {
            OutcomeClass.Perception => outcome.Lands
                ? "This branch lands: the perceiver notices what the branch fact names, and the scene shows the noticing."
                : "This branch does NOT land: the perceiver does not notice and the moment passes unremarked; never "
                  + "render the perceiver noticing it.",
            OutcomeClass.Presence => outcome.Lands
                ? "This branch lands: the character is present in the moment the branch establishes."
                : "This branch does NOT land: the character is not present, the move does not happen, and the scene "
                  + "shows who is absent.",
            _ => outcome.Lands
                ? "This branch lands: render the attempt succeeding."
                : "This branch does NOT land: render the attempt failing and show what the moment becomes instead, "
                  + "never the attempt succeeding.",
        };

    /// <summary>
    /// The playable clause(s) for the resolved branch of one check, and the branch fact types they were derived from.
    /// The actor/perceiver is named from the branch's own facts first, then the actor's spouse (the marriage is the
    /// relation a withdrawal is hidden from), then the storylet's other principal (the counterpart). Nothing is
    /// invented: the check's subject is named as the perceiver only when the beat's action is itself a perception or
    /// when the branch landed and the fact names her.
    /// <para>
    /// The class clause is COMPOSED with the beat's authored action, never issued in place of it (live
    /// <c>wife.keep-distance</c>: the contract carried only "the noticing does not happen" and the writer staged a
    /// charged moment because there was no behaviour to play). An ATTEMPT class's non-landing branch qualifies the
    /// action ("tries ... and is refused") instead of asserting it, which is what keeps the A5-03 fix intact.
    /// </para>
    /// <para>
    /// Only an ATTEMPT class (Crossing, Disclosure, Commitment) is an attempt, and only its non-landing branch opens
    /// with the explicit "the attempt IS made and it does not land" instruction: the branch's own clause ("the attempt
    /// lands on nobody") reads as absence, and the writer satisfied it by writing no attempt at all - the live
    /// DRAMA-VER-001 step had the character draw a breath to speak and then simply leave. Perception and Presence are
    /// decided states, not attempts (see <see cref="BranchWording"/>): a Perception branch says who notices, or that
    /// nobody does and the concealment holds (live DRAMA-VER-001 step
    /// <c>12b950c7-71e9-4ccd-ae77-dc666afee88d:step:2:1</c>), and a Presence branch says whether the character is
    /// present. "Attempt" wording therefore never appears in either class's clause. The success clause is embedded in
    /// the attempt instruction only when it is an action phrase (<see cref="IsActionPhrase"/>); a state or noun phrase
    /// uses the generic form, so the attempt clause is always grammatical.
    /// </para>
    /// </summary>
    private static BranchDecision DescribeBranch(
        ContractRequest request,
        ResolvedCheck check,
        StoryletCheck declared,
        StoryletOutcome branch,
        StoryletOutcome successBranch,
        bool lands)
    {
        var subjectRole = declared.SubjectRole;
        var subject = NameOf(request, subjectRole);
        // The role whose action the beat stages. For the generated agenda shape it is the check subject; an authored
        // OBSERVER beat names a different role as the subject (the person who might notice), while the initiator still
        // performs the action. See ActorRole.
        var actorRole = ActorRole(request.Storylet.Payload, subjectRole);
        var actor = NameOf(request, actorRole);
        var facts = ReadBranchFacts(branch);
        var successFacts = ReadBranchFacts(successBranch);
        var factTypes = new HashSet<string>(facts.Select(fact => fact.FactType), StringComparer.Ordinal);
        var otherRole = PartnerRole(request.Storylet.Payload, subjectRole, facts);
        var other = otherRole is null ? null : NameOf(request, otherRole);
        // The action the beat authors: the storylet's own first clause, else the success branch's. It is separate from
        // the attempt wording because a non-landing attempt may name a state rather than an action.
        var action = BeatAction(request.Storylet.Payload, successBranch);
        var attemptAction = ActionClause(successBranch, request.Storylet.Payload);
        var clauses = new List<string>(2);

        if (!lands && BranchWording.IsAttemptClass(check.Class))
        {
            // The headline every non-landing ATTEMPT branch carries: it names who attempts and what the attempt is, so
            // "the attempt lands on nobody" can no longer be satisfied by omitting the attempt.
            clauses.Add($"The attempt IS made and it does not land: {AttemptInstruction(subject, attemptAction)}");
        }

        switch (check.Class)
        {
            case OutcomeClass.Perception:
            {
                // A Perception branch decides the perceiver's noticing, not an attempt. The perceiver comes from the
                // branch facts (`noticed{a, b}`: a perceives; `hides-knows{a, b}`: a hides and b is kept unaware), else
                // from the observed actor, else from the actor's spouse or the counterpart. The authored observer shape
                // makes the check subject the perceiver outright (the subject is NOT the actor); the generated agenda
                // shape names the actor as the subject and leaves the noticing to someone else.
                var perceiverRole = PerceiverRole(request, subjectRole, actorRole, facts, successFacts, lands, action);
                var perceiver = perceiverRole is null ? subject : NameOf(request, perceiverRole);
                var subjectIsPerceiver = perceiverRole is null
                    || string.Equals(perceiverRole, subjectRole, StringComparison.Ordinal);
                // When the subject is the perceiver and the actor is someone else, the thing observed is the actor; a
                // watching beat observes its counterpart, and a concealment observes the subject.
                var observed = subjectIsPerceiver
                    ? (Same(subjectRole, actorRole) ? other : actor)
                    : subject;
                var concealment = HasFact(facts, "hides-knows") || HasFact(successFacts, "hides-knows");

                if (!lands)
                {
                    // Non-landing Perception: the perceiver does NOT notice. When the subject is the one being observed
                    // (a concealment) the concealment holds; when the subject IS the perceiver (a watchful beat) the
                    // moment simply goes unremarked. Never "the attempt goes nowhere": that told the writer the
                    // opposite of what the dice decided, and the verifier then rejected the correct scene. The
                    // clause COMPOSES the actor's behaviour with the non-event, so neither half can be dropped.
                    string nonNoticing;
                    if (subjectIsPerceiver)
                    {
                        nonNoticing = observed is null
                            ? $"{subject} does not notice; the moment passes unremarked and nothing about it registers."
                            : $"{subject} does not notice anything about {observed}; the moment passes unremarked.";
                    }
                    else if (concealment)
                    {
                        nonNoticing =
                            $"{perceiver} does not notice what {subject} is hiding; the concealment holds and the moment "
                            + "passes unremarked.";
                    }
                    else
                    {
                        nonNoticing =
                            $"{perceiver} does not notice; the moment passes unremarked and nothing about {subject} "
                            + "registers.";
                    }

                    clauses.Add(ComposeAction(actor, action, nonNoticing));
                    break;
                }

                var knowledge = KnowledgeClause(facts, perceiver, observed);
                if (knowledge is not null)
                {
                    clauses.Add(ComposeAction(actor, action, knowledge));
                }
                else
                {
                    // No knowledge fact the beat supports: the perceiver is named from the branch and the clause states
                    // what the storylet's action implies. It never invents a second character the beat does not name.
                    clauses.Add($"{perceiver} notices what the beat establishes: {ActionOrBeatAction(action)}.");
                }

                break;
            }

            case OutcomeClass.Disclosure:
                if (lands)
                {
                    var verb = DisclosureVerb(facts, subjectRole);
                    if (verb is not null && other is not null)
                    {
                        clauses.Add($"{subject} {verb} {other}; the disclosure is actually made to {other} and heard.");
                    }
                    else if (other is not null)
                    {
                        clauses.Add(
                            $"{subject} makes the disclosure to {other}; the words are actually spoken and {other} hears them.");
                    }
                    else
                    {
                        clauses.Add($"{subject} makes the disclosure the beat's action implies: {ActionOrBeatAction(action)}.");
                    }
                }
                else if (other is not null)
                {
                    clauses.Add(
                        $"{subject} tries to tell {other} and is refused: the words do not come, or {other} turns them "
                        + "aside. The moment ends with the attempt made and nothing said.");
                }
                else
                {
                    clauses.Add(
                        $"{subject} tries to make the disclosure the beat's action implies and is refused: the words do "
                        + "not come. The moment ends with the attempt made and nothing said.");
                }

                break;

            case OutcomeClass.Crossing:
                if (lands)
                {
                    clauses.Add(other is not null
                        ? $"{subject} crosses the line with {other}: the physical step the branch names is shown on the "
                          + "page, and the beat's boundary rules still hold."
                        : $"{subject} crosses the line the beat names; the crossing is shown on the page, and the beat's "
                          + "boundary rules still hold.");
                }
                else
                {
                    // A crossing that did not land is a line that was not crossed, and the branch's own authored
                    // must-include names WHY: the other party refused the advance, or the actor's own resolve held
                    // (the temptation shape, wife.keep-distance: she chooses to keep her distance). The generic clause
                    // therefore states only the outcome and never asserts a refusal the beat did not author.
                    clauses.Add(other is not null
                        ? $"{subject} does not cross the line with {other}: the step is not taken, and the line holds."
                        : $"{subject} does not cross the line the beat names: the step is not taken, and the line holds.");
                }

                break;

            case OutcomeClass.Commitment:
                if (lands)
                {
                    clauses.Add(other is not null
                        ? $"{subject} commits to {other}: the agreement is actually made and the scene shows {subject} "
                          + "choosing it."
                        : $"{subject} commits: the agreement is actually made and the scene shows the choice.");
                }
                else
                {
                    clauses.Add(other is not null
                        ? $"{subject} tries to commit to {other} and is refused: the agreement is withheld, and the "
                          + "scene shows the attempt made."
                        : $"{subject} tries to commit and is refused: the agreement is withheld, and the scene shows the "
                          + "attempt made.");
                }

                break;

            case OutcomeClass.Presence:
                // A Presence branch decides whether the character is present or moved; it is not an attempt, so a
                // non-landing branch says the character is absent and the move does not happen. "Tries to make the move
                // and does not: the step is attempted and it fails" falsely implied the character acted and failed,
                // when the engine simply decided they are not in this moment.
                clauses.Add(lands
                    ? $"{subject} is present in the moment the beat establishes: the arrival, departure or move happens "
                      + "on the page."
                    : $"{subject} is not present in the moment the beat establishes: the move does not happen and the scene "
                      + "shows who is absent.");
                break;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"check '{check.CheckId}' has unknown outcome class '{check.Class}'.");
        }

        var all = new List<string>(branch.Contract.MustInclude.Count + clauses.Count);
        all.AddRange(branch.Contract.MustInclude);
        all.AddRange(clauses);

        // The action half of the composed contract. An attempt that fell flat issues its QUALIFIED form (the headline
        // "tries ... and is refused"), never the raw success action, which is the contradiction A5-03 removed. A branch
        // that did not land and whose decided outcome NEGATES the action - a Presence branch (the character is absent,
        // the move does not happen) or a Perception branch (the perceiver does NOT notice) - must not carry the raw
        // action at all: "The husband notices something that does not fit and begins to watch" beside "the noticing does
        // not happen" is a contract NO prose can satisfy, and it killed the 2026-11-19 session at step 7 with two
        // mutually exclusive must-include misses on the same branch. The decision and the actor's behaviour travel as
        // resolved-outcome clauses instead (they are render instructions, not verifier-checked requirements); every
        // branch that does not negate its action carries the authored action unchanged.
        string? contractAction;
        if (!lands && BranchWording.IsAttemptClass(check.Class))
        {
            contractAction = clauses[0];
        }
        else if (!lands && check.Class is OutcomeClass.Presence or OutcomeClass.Perception)
        {
            contractAction = null;
        }
        else
        {
            contractAction = action;
        }

        return new BranchDecision(all, clauses, factTypes, contractAction);
    }

    /// <summary>
    /// The Perception perceiver's role: who the noticing (or its absence) belongs to.
    /// <para>
    /// The perception facts are actor-first (<c>noticed{a, b}</c>: a perceives b; likewise <c>discovered</c>,
    /// <c>suspected</c>, <c>evidence-found</c>, <c>near-discovery</c>). <c>hides-knows{a, b}</c> is the mirror: a knows
    /// and hides it, b is kept unaware, so b is who might notice. The taken branch is read first, then the branch the
    /// beat was trying to reach, because a non-landing branch often records only the refusal (advance-refused) while
    /// the success branch names the perception.
    /// </para>
    /// <para>
    /// The check subject is NOT automatically the perceiver. Two generated shapes exist:
    /// <list type="bullet">
    /// <item>The ordinary agenda shape names the initiator as the subject and as the first argument of the success
    /// branch's <c>noticed</c> fact. For a beat whose action is a BEHAVIOUR (a withdrawal, a social move) the subject is
    /// the ACTOR and the person who might notice is someone else: the actor's spouse when the session records one (the
    /// person the withdrawal is hidden from), else the storylet's other principal (the counterpart).</item>
    /// <item>The authored OBSERVER shape names a different role as the subject: the subject IS the perceiver and the
    /// initiator performs the action. That role is the answer on BOTH branches, so the two outcomes cannot name
    /// different perceivers.</item>
    /// </list>
    /// A beat whose action is itself a perception ("Watch the room...", "Keep half an eye on her...") keeps the
    /// subject: there the subject genuinely is the perceiver, and a non-landing branch means she saw nothing.
    /// </para>
    /// </summary>
    private static string? PerceiverRole(
        ContractRequest request,
        string subjectRole,
        string actorRole,
        IReadOnlyList<BranchFact> takenFacts,
        IReadOnlyList<BranchFact> successFacts,
        bool lands,
        string? action)
    {
        var takenPerceiver = FactPerceiver(takenFacts);
        var successPerceiver = FactPerceiver(successFacts);
        var storylet = request.Storylet.Payload;
        var counterpart = PartnerRole(storylet, subjectRole, takenFacts);
        if (counterpart is null)
        {
            counterpart = PartnerRole(storylet, subjectRole, successFacts);
        }

        if (lands)
        {
            // The check landed: the fact names who actually noticed, and that may legitimately be the subject.
            if (successPerceiver is not null)
            {
                return successPerceiver;
            }

            if (takenPerceiver is not null)
            {
                return takenPerceiver;
            }

            if (counterpart is not null)
            {
                return counterpart;
            }

            return subjectRole;
        }

        if (takenPerceiver is not null && !Same(takenPerceiver, subjectRole))
        {
            return takenPerceiver;
        }

        if (successPerceiver is not null && !Same(successPerceiver, subjectRole))
        {
            return successPerceiver;
        }

        // The authored observer shape: the subject is a role distinct from the actor, so the subject is the declared
        // perceiver and the non-noticing belongs to the subject on this branch too. This is checked before the
        // behaviour/spouse fallback, which only answers when the subject IS the actor being observed.
        if (!Same(subjectRole, actorRole))
        {
            return subjectRole;
        }

        // The only named perceiver is the check subject. For a watching beat that is the answer; for a behavioural
        // beat it is the actor, and the non-noticing belongs to someone else.
        if (IsPerceptionAction(action))
        {
            return subjectRole;
        }

        var spouse = SpouseRole(request, subjectRole);
        if (spouse is not null && !Same(spouse, subjectRole))
        {
            return spouse;
        }

        if (counterpart is not null)
        {
            return counterpart;
        }

        return subjectRole;
    }

    /// <summary>The first perceiver the branch's facts name, or null. Mirrors <see cref="PerceiverFactTypes"/>.</summary>
    private static string? FactPerceiver(IReadOnlyList<BranchFact> facts)
    {
        foreach (var fact in facts)
        {
            if (PerceiverFactTypes.Contains(fact.FactType) && fact.Subject is not null)
            {
                return fact.Subject;
            }

            if (string.Equals(fact.FactType, "hides-knows", StringComparison.Ordinal) && fact.Other is not null)
            {
                return fact.Other;
            }
        }

        return null;
    }

    /// <summary>
    /// The role whose action the beat stages: the storylet's initiator when it names one of the storylet's roles, else
    /// the check subject. Usually they are the same and nothing changes. The authored observer shape makes them differ:
    /// the initiator performs the action and the check subject is the observer who might notice it. Reading the action's
    /// owner from the initiator is what keeps the composed clause from attributing the actor's behaviour to the observer.
    /// </summary>
    private static string ActorRole(Storylet storylet, string subjectRole)
    {
        var initiator = storylet.Initiator?.Role;
        if (string.IsNullOrWhiteSpace(initiator))
        {
            return subjectRole;
        }

        foreach (var role in storylet.Roles)
        {
            if (string.Equals(role.Name, initiator, StringComparison.Ordinal))
            {
                return initiator;
            }
        }

        return subjectRole;
    }

    /// <summary>
    /// The role of <paramref name="role"/>'s spouse, from the session's couples. Returns the spouse's agent id when that
    /// agent has no role in this storylet (a behavioural perception beat whose subject is the actor: the husband is a
    /// cast member of the marriage but not a rendering role of the beat), but only when the caller supplied a display
    /// name for him; with no name the caller falls back to the counterpart rather than putting a GUID in the prose. Null
    /// when the session records no spouse for the actor.
    /// </summary>
    private static string? SpouseRole(ContractRequest request, string role)
    {
        if (request.Spouses is null || request.Spouses.Count == 0)
        {
            return null;
        }

        if (!request.Bindings.TryGetValue(role, out var agentId)
            || !request.Spouses.TryGetValue(agentId, out var spouseAgentId)
            || string.IsNullOrWhiteSpace(spouseAgentId))
        {
            return null;
        }

        foreach (var binding in request.Bindings)
        {
            if (string.Equals(binding.Value, spouseAgentId, StringComparison.Ordinal))
            {
                return binding.Key;
            }
        }

        // The spouse is a cast member but not a role of this storylet (the live wife.keep-distance: the husband is not
        // one of the beat's rendering roles). Name the agent id only when the caller supplied its display name; an id
        // in the prose would be worse than falling back to the counterpart.
        if (request.AgentDisplayNames is not null
            && request.AgentDisplayNames.TryGetValue(spouseAgentId, out var displayName)
            && !string.IsNullOrWhiteSpace(displayName))
        {
            return spouseAgentId;
        }

        return null;
    }

    private static bool Same(string left, string right)
        => string.Equals(left, right, StringComparison.Ordinal);

    /// <summary>
    /// Whether the authored action is itself an act of perceiving (watching, noticing, looking). That is the line
    /// between a Perception check whose subject really is the perceiver and one whose subject is the actor being
    /// observed. Deliberately a small, deterministic verb list: the alternative is a parser, and guessing wrong in the
    /// other direction (treating a watcher as an actor) would name a character the beat never puts in the scene.
    /// </summary>
    private static bool IsPerceptionAction(string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return false;
        }

        var words = action.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0 && PerceptionActionVerbs.Contains(WordOf(words[0])))
        {
            return true;
        }

        // "Keep half an eye on her..." / "keep an eye on him" is a looking action whose first word is not a perception
        // verb, while "keep her distance" / "keep the conversation easy" is not.
        return action.Contains("eye on", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The beat's authored action: the storylet's own first must-include clause, else the success branch's. The
    /// storylet's clause is preferred because it is the beat, while a branch's clause may name the outcome of the
    /// checked act ("The fantasy is raised") rather than the act itself.
    /// </summary>
    private static string? BeatAction(Storylet storylet, StoryletOutcome successBranch)
    {
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                // Keep the authored clause verbatim (its full stop is part of the sentence the pack authors).
                return clause;
            }
        }

        foreach (var clause in successBranch.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause;
            }
        }

        return null;
    }

    /// <summary>
    /// The actor's behaviour composed with the class clause. The action is quoted in the imperative the pack authors
    /// ("Stay on the far side of the room...") after "What {subject} does:" rather than conjugated, so no grammar
    /// heuristic can garble a clause whose later verbs or objects it does not know. The composed clause is the
    /// Perception branch's BOTH HALVES: what the actor does and whose noticing did not happen.
    /// </summary>
    private static string ComposeAction(string subject, string? action, string outcome)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return outcome;
        }

        var text = action.Trim();
        if (text.EndsWith('.'))
        {
            text = text[..^1];
        }

        return $"What {subject} does: {text}. {outcome}";
    }

    /// <summary>A4.3: removes the leading hard-class marker from a clause before it is rendered to the writer.</summary>
    /// <summary>True for a ladder act (the only beat whose prose can stage an orgasm).</summary>
    private static bool IsActBeat(StoryletEntry entry)
        => entry.Payload.Tags.Contains("ladder", StringComparer.Ordinal);

    /// <summary>
    /// D-506: the authored one-act sentences that carried their own stop wording. The live pack's clause starts
    /// "This beat covers this act only:"; the migration converter's older base says "The beat ends on this act...". Both
    /// are removed from an open-act beat's built contract and replaced by <see cref="OpenActStopClause"/>; the content
    /// itself is not edited here (the converter/content is outside D-506's approved scope).
    /// </summary>
    private static bool IsLegacyActStopClause(string clause)
    {
        var trimmed = clause.Trim();
        return trimmed.StartsWith("This beat covers this act only:", StringComparison.Ordinal)
            || string.Equals(
                trimmed,
                "The beat ends on this act, not on the next one: one act per beat.",
                StringComparison.Ordinal);
    }

    /// <summary>
    /// D-510 (operator, 2026-12-20, session cfaf5d9f step 10): the hand finish is the handjob's release, not a landing or
    /// a target to ask for. The finish clause leads with this phrase so the verifier can recognise the hand finish from
    /// the contract (the plan records no finish-choice key).
    /// </summary>
    public const string HandFinishClauseLead = "The finish: she keeps using her hand and brings him off";

    /// <summary>The must-not that keeps her hand out of the landing menu; a consequence on her hand is allowed.</summary>
    public const string HandFinishTargetMustNot =
        "her hand treated as a target or a landing, or a line asking him to finish on or in her hand - the handjob is "
        + "what brings him off, and the cum ending up in her hand is only the consequence.";

    /// <summary>
    /// D-510: the generic finish-control examples are written for a landing ("Tell me where you want it"). A hand finish
    /// has no landing to name; the control level still shapes how he speaks, but never asks where.
    /// </summary>
    private static string HandFinishControlClause(string control) => control switch
    {
        "Asks" => "His control at the finish (Asks): he checks with her before he lets go - whether she wants it, not "
            + "where it goes; her hand is already on him and the handjob brings him off in her grip.",
        "Leads" => "His control at the finish (Leads): he sets the pace with her - faster, slower, not stopping - and "
            + "she keeps her hand on him; the handjob brings him off, with no position or target to name.",
        "Commands" => "His control at the finish (Commands): he tells her not to stop and how to stroke him, and she "
            + "obeys; her hand is already on him and the handjob brings him off, with no position or target to name.",
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The finish-control value '{control}' has no authored hand-finish clause (expected Asks, Leads or Commands)."),
    };

    /// <summary>The natural-language landing for a finish place key (the move catalog's own keys).</summary>
    private static string LandingPhrase(string where) => where switch
    {
        "On Ass" => "across her arse",
        "On Tits" => "over her tits",
        "On Stomach" => "across her stomach",
        "On Back" => "across her back",
        "On Thighs" => "across her thighs",
        "On Feet" => "over her feet",
        "On Pussy" => "on her pussy",
        "Pull-out" => "as he pulls out, across her belly",
        "Creampie" => "deep inside her",
        "In Ass" => "deep inside her arse",
        "On Face" => "across her face",
        // D-465: the manual hand/ground landings.
        // D-504: On Hand is the handjob's release, not a landing; the hand-finish clause is added before this map is
        // reached, and the fallback avoids the old landing phrasing if a future caller reads it.
        "On Hand" => "in her hand",
        "On Ground" => "on the ground",
        _ => where,
    };

    /// <summary>
    /// D-312: true when the chosen move belongs to the HER-finish list. The list is the engine's own ownership marker
    /// (<see cref="FinishVocabulary.HerListId"/>; the finish fact's <c>a</c> and the renderer family follow it), so the
    /// clause names her as the finisher and never says "he comes" on a beat whose stop is her finish.
    /// </summary>
    private static bool IsHerFinish(FinishChoice finish)
        => string.Equals(finish.Move.ListId, FinishVocabulary.HerListId, StringComparison.Ordinal);

    /// <summary>
    /// D-312: the authored landing words for a her-finish place key - the <c>finish-her-locations</c> descriptions, the
    /// same way <see cref="LandingPhrase"/> carries the man's. Without it the raw key reached the page ("he comes His
    /// Mouth"). The default keeps an unknown key verbatim rather than inventing a phrase.
    /// </summary>
    private static string HerLandingPhrase(string where) => where switch
    {
        "His Fingers" => "on his fingers",
        "Her Own Hand" => "on her own hand",
        "His Thigh" => "on his thigh",
        "His Mouth" => "against his mouth",
        "On His Face" => "on his face",
        "Inside Her" => "around him, inside her",
        _ => where,
    };

    private static string StripHardClassMarker(string clause)
    {
        var trimmed = clause.TrimStart();
        if (!trimmed.StartsWith(MustNotDeviations.HardClassMarker, StringComparison.OrdinalIgnoreCase))
        {
            return clause;
        }

        return trimmed[MustNotDeviations.HardClassMarker.Length..].TrimStart();
    }

    /// <summary>
    /// D-123 (2026-11-28): the act's mechanics, composed as ONE clause so the writer reads it as a single instruction. The
    /// identity line names the act (its authored <c>betrayalWhat</c> when it has one, else its title), the mechanics say what
    /// hands/body/sound/response/pacing are, the bodies sentence points at the prompt's per-character block, and the stop line
    /// ends it. No body is ever named here - that is the block's job, per character.
    /// </summary>
    /// <summary>
    /// D-123 A1 (2026-11-28): the act''s identity, never empty. `betrayalWhat` is the authored one-word act when the storylet
    /// declares it; the acts do NOT (that was the empty "The act is ." the handoff caught), so the identity falls back to the
    /// act''s own first must-include - the sentence that describes the beat - and only then to its id. Tests that assert the
    /// clause contains its six mechanics cannot see an empty first sentence, which is why this is a chain with a guaranteed
    /// non-empty tail rather than a single lookup.
    /// </summary>
    private static string IdentityOf(Storylet storylet)
    {
        if (!string.IsNullOrWhiteSpace(storylet.BetrayalWhat))
        {
            return storylet.BetrayalWhat.Trim();
        }

        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.Trim().TrimEnd('.').Trim();
            }
        }

        return "the act";
    }
    /// <summary>
    /// D-123 A1/C (2026-11-28): the composed physical clause for an act OR a finish. Identity line, the mechanics when the beat
    /// declares any, the bodies sentence ALWAYS, and a stop line - the mechanics' stopHint, else the beat's own "It ends ..."
    /// (a finish's ending), else its stopCondition. Mechanics are the optional half, never the gate.
    /// </summary>
    /// <summary>
    /// D-379 S4 (2026-12-15): the prefix of the composed physical/act clause ("The act: identity. Its mechanics: ...").
    /// It is the marker <see cref="ActDefiningClauses"/> uses to find the act-defining clause in a built beat contract.
    /// </summary>
    public const string ActClausePrefix = "The act: ";

    /// <summary>
    /// D-606 (session 9aed5daa step 27): a beat that continues the SAME act from the previous page is told to advance
    /// the moment, not to replay the already-played opening response and pacing.
    /// </summary>
    public const string SameActContinuationClause =
        "This act is already in progress from the previous page: do not replay the previous page's sentences, its "
        + "opening response or its pacing; continue the same contact from the last moment and show what happens next.";

    public static string PhysicalClause(
        Storylet storylet,
        StoryletMechanics? mechanics,
        CharacterWardrobe? her = null,
        CharacterWardrobe? him = null,
        bool includeStopLine = true,
        bool continuation = false)
    {
        var parts = new List<string>();
        // D-179/D-379 S3: every authored mechanics field may name a garment ("her skirt up", "her top pushed up", "his
        // shirt open", "the clothes coming away", "let him undress her"); the committed wardrobe state decides whether
        // that instruction is still true. A fragment naming a garment the character is not wearing — or a clothing step
        // that is already done — is dropped, never rewritten.
        foreach (var (label, value) in new[]
                 {
                     ("hands", GarmentClauses.Neutralise(mechanics?.Hands, her, him)),
                     ("bodies", GarmentClauses.Neutralise(mechanics?.Body, her, him)),
                     ("sound", GarmentClauses.Neutralise(mechanics?.Sound, her, him)),
                     ("her response", GarmentClauses.Neutralise(mechanics?.Response, her, him)),
                     ("pacing", GarmentClauses.Neutralise(mechanics?.Pacing, her, him)),
                 })
        {
            // D-606: the opening response and pacing are what the previous page has already shown on a same-act
            // continuation; re-requiring them made the writer replay that page. The ongoing contact stays required.
            if (continuation && !string.Equals(label, "hands", StringComparison.Ordinal)
                && !string.Equals(label, "bodies", StringComparison.Ordinal)
                && !string.Equals(label, "sound", StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add(label + ": " + value!.Trim());
            }
        }

        var clause = new StringBuilder();
        // A label, not a sentence: the acts' identity is their own description sentence, which often ends in a phrase like
        // "in plain words", so "The act is ... in plain words." read as broken English when printed end to end (D-123 A1).
        clause.Append(ActClausePrefix).Append(IdentityOf(storylet)).Append('.');
        if (parts.Count > 0)
        {
            clause.Append(" Its mechanics: ").Append(string.Join("; ", parts)).Append('.');
        }



        // D-123 C: the bodies sentence is ALWAYS present on a physical clause, mechanics or not.
        clause.Append(" Use the bodies as described in BODIES IN THIS SCENE - for each character present, as that block states "
            + "them - and do not invent a body that is not described there.");

        // D-122 operator refinement (2026-11-28): THE REGISTER COMES FROM THE CODE'S FAMILY, NOT THE CLAMPED RUNG. A 2e act clamped
        // to rung 2 still has to be written as explicit touching - rung 2's own text is what made night e3dd3480's clamped act read
        // tame. The ceiling is the code's number; the register is the family row; one input each.
        if (ActRegisters.RegisterOf(ActRungs.CodeOf(storylet)) is { } register)
        {
            clause.Append(" Write it at this register: ").Append(register).Append('.');
        }
        var stopLine = !string.IsNullOrWhiteSpace(mechanics?.StopHint)
            ? GarmentClauses.Neutralise(mechanics!.StopHint, her, him)
            : FinishStopLine(storylet) ?? storylet.Contract.StopCondition;
        // D-506: an open-act beat's ONE stop instruction is the contract's unified StopCondition; the authored
        // mechanics StopHint (which can say "not finished") is not printed as a second, competing Stop at line.
        if (includeStopLine && !string.IsNullOrWhiteSpace(stopLine))
        {
            clause.Append(" Stop at: ").Append(stopLine.Trim().TrimEnd('.').Trim()).Append('.');
        }

        return clause.ToString();
    }

    /// <summary>The older name, kept for callers that have the mechanics in hand.</summary>
    public static string MechanicsClause(Storylet storylet, StoryletMechanics mechanics)
        => PhysicalClause(storylet, mechanics);

    /// <summary>
    /// A finish's own stop line: the clause that says where it ends ("It ends inside her ...", "It ends, and where ..."). It is the
    /// finish's authored ending, so it is read rather than replaced by a mechanics stopHint - which a finish does not have.
    /// </summary>
    private static string? FinishStopLine(Storylet storylet)
    {
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (clause.TrimStart().StartsWith("It ends", StringComparison.OrdinalIgnoreCase))
            {
                return clause.Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// D-123 C: a PHYSICAL beat - one that stages bodies doing something. The escalation acts and the finish family are the two
    /// families that do; agenda, world and theme framing beats do not and get no physical clause.
    /// </summary>
    public static bool IsPhysicalBeat(Storylet storylet)
        => storylet.Tags.Contains("ladder", StringComparer.Ordinal)
        || storylet.Tags.Contains("finish", StringComparer.Ordinal);

    /// <summary>
    /// 2026-12-02 (the b27823f8 read): the families whose beat is a move, a concealment or a frame rather than an act.
    /// They carry the "no sex act in this beat" must-not, because a night's writer staged a handjob inside
    /// <c>conceal.watcher.take</c> and the journal recorded nothing.
    /// </summary>
    /// <summary>D-576 (2026-12-26): the authored route/relocation beat is the one exception to the facade shared-space
    /// prohibition. `brief.slip-away*` carries `content:route` / `content:relocation`; the route's own contract says she
    /// leaves and he is there or arrives. The facade no-retreat clause must not be composed on top of it.</summary>
    private static bool IsRelocationBeat(Storylet storylet)
        => storylet.Tags.Contains("content:route", StringComparer.Ordinal)
            || storylet.Tags.Contains("content:relocation", StringComparer.Ordinal);

    private static bool IsMovementOrFrameBeat(string entryId)
    {
        foreach (var prefix in (string[])["conceal.", "cover.", "brief.", "world."])
        {
            if (entryId.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 2026-12-02: the register variant an act row is (<c>act.kiss.hungry</c> â†’ <c>hungry</c>), read from the row's own
    /// <c>act-register</c> effect rather than from its id â€” the fact is what a night reads, so the staging prefers the
    /// same source. Null for a base row and for every row that carries no register, which is every other family.
    /// </summary>
    /// <summary>
    /// Q5/A3 (2026-12-03): the folded wardrobe for a bound role, or null when no garment state was supplied or the role
    /// is not bound. Null asserts nothing (D-135 rule 7: the state never invents clothing).
    /// </summary>
    private static CharacterWardrobe? WardrobeOf(ContractRequest request, string role)
    {
        return request.Wardrobes is { } wardrobes
            && request.Bindings.TryGetValue(role, out var agentId)
            && wardrobes.TryGetValue(agentId, out var wardrobe)
            ? wardrobe
            : null;
    }

    /// <summary>The watcher's word band: a POV beat, not the scene's 200-400 (Decision 1A, operator: 80-150).</summary>
    public static readonly WordRange WatcherWordTarget = new(80, 150);

    public const string WatcherPovClause =
        "Write it from his side: what he sees, not what she feels.";

    public const string WatcherNoPartClause =
        "He does not touch her, is not spoken to, and takes no part in it.";

    public const string WatcherNoJoinClause =
        "He does not join it or touch either of them.";

    /// <summary>
    /// Decision 1A: the husband's own rendering position while he watches. It is a POV beat, not a participant: the act
    /// is not his, so he carries none of its mechanics â€” only the watching, the no-touch, and his own reaction.
    /// </summary>
    private static PositionPlan WatcherPosition(ContractRequest request, string watcherId, ActFrame frame)
    {
        var (privateWordTarget, privateSentenceTarget) = ResolvePrivateTarget(request.PrivateTarget);
        var contract = new BeatContract(
            watcherId,
            [frame.Clause, WatcherPovClause, WatcherNoPartClause],
            [WatcherNoJoinClause],
            "His part ends when the beat ends.",
            request.TempoId,
            request.Rung,
            WatcherWordTarget,
            [],
            [],
            request.BoundaryRuleIds,
            PrivateWordTarget: privateWordTarget,
            PrivateSentenceTarget: privateSentenceTarget);

        return new PositionPlan(watcherId, request.WatcherControl
            ?? throw new DramaConfigurationException("DRAMA-CFG-002", $"Open watcher '{watcherId}' requires session control."),
            contract, PositionKind.Watcher);
    }

    // â”€â”€ D-316: the concealed watcher's POV (the Covert channel) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    // Operator 2026-12-11: "i do want the same scene from his POV, i mean his view of her with the explicit acts what she
    // is saying and how it lands with him" and "this covert channel was the intended spot for the watcher". The act's
    // public scene stays the pair's; this position writes only his <covert id="watch"> (his view) and his <private>
    // (how it lands). Nothing here may reach the pair: the position is appended AFTER theirs, it is not in the scene's
    // cast, its word band is excluded from the scene's, and its presence never changes their frame (W4b).

    /// <summary>The covert action id the POV position writes: the <c>display.*</c> family's own id for the same act.</summary>
    public const string WatcherPovCovertId = "watch";

    /// <summary>
    /// D-339 (2026-12-13): his hiding place's sightline, in the hiding beat's own words. Without it the writer rebuilt the
    /// vantage every beat (session 0b4c33f8 beats 9-10: a quarter-inch floor gap became a full view of the act by 10).
    /// D-375 (2026-12-14, session 930219cc step 7): the repair path also supplies the shared scene. The scene is event
    /// continuity only; it never widens the sightline. A close-up hand, sleeve, face or expression on the shared page
    /// is still outside a floor-level vantage unless the vantage itself supplies it.
    /// D-417 (2026-12-17, session 83105d9b steps 7-10): the clause is the LIMIT, not the subject: the sight clause comes
    /// first in the must-include order, and the hiding place only bounds what the watcher's first-person cover may see.
    /// </summary>
    public static string WatcherVantageClause(string vantage)
        => "The limit on his sight is his hiding place: " + vantage
            + " He is OUTSIDE the room, at that hiding place, looking in through it; he is not inside the room. "
            + "He sees only what that allows and hears what carries; name the act within that limit and say plainly what "
            + "it hides. The shared scene is event continuity only, never proof of what he can see or hear; use its "
            + "current staging to know where each body is now, but do not import its close-up actions, gestures, clothing, "
            + "body detail, faces, expressions, mouths or words into his cover unless this vantage itself supplies them.";

    /// <summary>
    /// D-341 (2026-12-13): the prohibition that pairs with a clause naming the body in its own words.
    /// </summary>
    public const string EuphemismProhibition =
        "a euphemism where the clause above names the body in the body's own words: write the word the clause names "
        + "(pussy, clit, cock), not 'her sex', 'her core', 'the wet of her', or 'between her legs'";

    /// <summary>
    /// D-343 (2026-12-13, session fd688454 step 6): the scene's own PLACE, stated in its contract. The writer opened a
    /// slip-away beat in the game room while the plan's place was the den; the place anchor lived only in the setting
    /// section and the destination was never stated. The scene contract now names the place and, for a movement beat, the
    /// fact that the move ends there.
    /// </summary>
    /// <summary>
    /// D-354 (2026-12-13, operator: "THIS IS totally DISCONNECTED FROM ANYTHING"): the scene's contract carries the
    /// CONTINUITY of the beat. A storylet clause can be a fragment ("Stop pretending and ask."), and without this the writer
    /// had nothing that tied the beat to the scene in motion - the page was free to stand beside it. Stated once, for every
    /// scene, so no family needs to remember it.
    /// </summary>
    public const string SceneContinuityClause =
        "The page starts from the moment the last one ended: no one else arrives, nothing resets, and this beat's own " +
        "action happens inside the situation already in motion - the room it is in, the people already in it, and what " +
        "they are already doing - never beside it.";
    public static string ScenePlaceClause(string label, bool movement)
        => movement
            ? "This beat's moment is in " + label + ": they may be shown leaving where they were, but the move ends there. "
                + "The scene is in " + label + ", not in another place."
            : "This beat happens in " + label + ": the page opens there and stays there. Do not open in another place and "
                + "do not move anyone out of it.";
    /// <summary>D-344: the placeholder content uses to name the beat's place; the builder fills the resolved label.</summary>
    public const string PlacePlaceholder = "{place}";

    /// <summary>
    /// D-344 (2026-12-13): resolve <see cref="PlacePlaceholder"/> in the beat's clauses. A clause that asks for the place on
    /// a beat with no label is a configuration error (a slip-away that cannot say where it goes is the defect this closes).
    /// </summary>
    private static List<string> ResolvePlace(List<string> clauses, ContractRequest request)
    {
        var wantsPlace = false;
        foreach (var clause in clauses)
        {
            if (clause.Contains(PlacePlaceholder, StringComparison.Ordinal))
            {
                wantsPlace = true;
                break;
            }
        }

        if (!wantsPlace)
        {
            return clauses;
        }

        if (string.IsNullOrWhiteSpace(request.SceneLocationLabel))
        {
            throw ConfigError(
                $"Storylet '{request.Storylet.Id}' names {PlacePlaceholder} but the beat has no scene place label; the "
                + "destination is the plan's and a clause cannot name it without one.");
        }

        var resolved = new List<string>(clauses.Count);
        foreach (var clause in clauses)
        {
            resolved.Add(clause.Replace(PlacePlaceholder, request.SceneLocationLabel, StringComparison.Ordinal));
        }

        return resolved;
    }
    /// <summary>D-341: true when one of the storylet's own must-include clauses asks for the body's own words.</summary>
    public static bool NamesTheBodyInItsOwnWords(Storylet storylet)
    {
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (clause.Contains("body's own words", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("pussy", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("clit", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
    /// <summary>
    /// D-425 (session d87df4c5 steps 9-11, 2026-12-17): the shared scene is event continuity; when the pair change
    /// position between beats (lap to legs-up, water to bench/deck), the watcher needs the current staging to know what
    /// he is looking at. This clause grants the current body positions as event context, never wide enough to override
    /// the hiding place: the cover still writes only the part that vantage exposes and says what it hides.
    /// </summary>
    public const string WatcherCurrentStagingClause =
        "The current staging is part of the event: use the shared scene to know where each body is now and how the pose "
        + "changed since the previous page, then write only the part his hiding place exposes and name what it hides.";

    /// <summary>What he sees and hears: the act first, in his first-person voice, bounded by his hiding place.</summary>
    public const string WatcherPovSightClause =
        "This is what he sees and hears, and it is the material the reader gets from him. Start with what he sees of "
        + "them: the act as it happens in his sightline - the bodies, the hands and the mouths, the act named plainly at "
        + "this beat's register, and on a finish beat the finish itself as his sightline and hearing give it. The hiding "
        + "place is the lens and the limit: name what it reveals and what it hides, and what reaches him as sound and "
        + "what the room noise swallows. Be explicit and detailed - that is the point of his view. Write the covert in "
        + "his first-person voice (I/me/my), present tense. Do not copy the shared scene's sentences; write the same act "
        + "in his own words, from where he stands.";

    /// <summary>
    /// D-429 (session 8adaf99c step 11, 2026-12-17): a finish beat's watcher cover began at the emission and omitted
    /// the orgasm and the request that led to it. The finish beat's whole arc is the sight; name it from its opening.
    /// </summary>
    public const string WatcherFinishCoverClause =
        "This is a finish beat: cover the whole beat from its opening, not only the final emission. His sight and hearing "
        + "get the orgasm and the words that ask for the finish before the finish itself, then the finish; begin the "
        + "cover there.";

    /// <summary>
    /// D-436 (session dc4505d7 step 12, 2026-12-17): a finish-resolve beat has its own residue action (the facial feed,
    /// the clean-up), not only the finish behind it. The watcher covers that action, not just the afterglow.
    /// </summary>
    public const string WatcherResidueCoverClause =
        WatcherResiduePrefix + ": the beat's own action is the residue, not only the waiting or the afterglow. "
        + "Cover that residue action as it happens in his sightline and hearing. Where the residue is the facial feed, "
        + "name his cum-wet cock at her mouth, her mouth closing on it, her tongue cleaning the rest of his cum off "
        + "him, and her swallowing. Name the cum, where it was, and how she takes it, in his sightline's terms; write "
        + "the cum explicitly - never 'it', 'the wet' or 'the mess'. Start the cover there.";

    /// <summary>D-464: the shared marker for a finish-residue watcher clause; the verifier checks the watcher's cum naming.</summary>
    public const string WatcherResiduePrefix = "This is a finish-residue beat";

    /// <summary>
    /// D-464 (2026-12-18, session 707bef99 step 11, operator: "Kens concealed needs to say what he is seeing not talk all
    /// around it, she is wiping cum of her face and putting in her mouth"): the watcher's finish-residue clause follows the
    /// selected residue action. The facial feed keeps its own clause; every other residue beat names its actual action
    /// (the facial eat: cheek, lip, under-eye, chin, fingers, taste, swallow) and the cum explicitly. The hard-coded
    /// facial-feed wording is never used for another residue.
    /// </summary>
    public static string WatcherResidueCoverClauseFor(StoryletEntry storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (string.Equals(storylet.Id, "finishresolve.facial.feed", StringComparison.Ordinal))
        {
            return WatcherResidueCoverClause;
        }

        var residue = storylet.Payload.Contract.MustInclude.FirstOrDefault(clause => !string.IsNullOrWhiteSpace(clause))
            ?? throw ConfigError(
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'contract.mustInclude': a finish-resolve watcher requires a nonblank authored action.");
        return WatcherResiduePrefix + ": the beat's own action is the residue, not only the waiting or the afterglow. "
            + $"Cover that residue action as it happens in his sightline and hearing. The residue action is: {residue} "
            + "Name the cum, where it was, and how she takes it, in his sightline's terms; write the cum explicitly - "
            + "never 'it', 'the wet' or 'the mess'. Start the cover there.";
    }

    /// <summary>
    /// D-406 (2026-12-16, operator session bb709d9d step 9): the watcher's cover is his view of THIS act. When the act's
    /// authored sound says neither of them says anything, the watcher's contract must not list mouths or words: the
    /// speech clause made the writer invent a speech exchange the scene explicitly disclaims, and the Perception
    /// verifier correctly rejected it as knowledgeOutsideView.
    /// </summary>
    public const string WatcherPovSightClauseNoSpeech =
        "This is what he sees and hears, and it is the material the reader gets from him. Start with what he sees of "
        + "them: the act as it happens in his sightline - the bodies and the hands, the act named plainly at this beat's "
        + "register, and on a finish beat the finish itself as his sightline and hearing give it. The hiding place is "
        + "the lens and the limit: name what it reveals and what it hides, and what reaches him as sound and what the "
        + "room noise swallows. Be explicit and detailed - that is the point of his view. Write the covert in his "
        + "first-person voice (I/me/my), present tense. Do not copy the shared scene's sentences; write the same act in "
        + "his own words, from where he stands.";

    /// <summary>What she says, as it reaches him across the room.</summary>
    public const string WatcherPovSpeechClause =
        "What she says reaches him as sound across the room, not as a line spoken to him: the words as he hears them, and "
        + "what he can and cannot make out.";

    /// <summary>
    /// D-437 (§0 ruling 6): the quiet counterpart. When the pair's loudest voice is V0-V1 the words do not carry: he
    /// gets breath, pitch and the shape of a voice, never the words themselves. Chosen by the same band the scene's
    /// audibility line is composed from, so the cover and the scene cannot disagree.
    /// </summary>
    public const string WatcherPovMuffledSpeechClause =
        "What she says reaches him as breath and sound more than words: the shape of a voice, the pitch of a moan, a word "
        + "or two at most - the words themselves do not carry to him.";

    /// <summary>
    /// D-568 (Step 6): the facade-voice beat. The pair carries on ordinary conversation; the watcher hears it as
    /// conversation at the room-physics level - distance and hiding place, not intelligibility of every word - and the
    /// act stays masked behind that cover. Whispered fragments and non-spoken sound never arrive as intelligible words.
    /// </summary>
    public const string WatcherPovFacadeSpeechClause =
        "They are talking - ordinary conversation, and it reaches him at the room-physics level: the carry of a voice "
        + "across the room, what the distance and his hiding place let through of it. The act itself remains masked by "
        + "that cover: his hearing gives him the conversation, never the act behind it. Whispered fragments - breath, "
        + "half-words, murmured asides - and every non-spoken sound do not reach him as intelligible words.";

    /// <summary>
    /// D-406: the no-speech counterpart to <see cref="WatcherPovSpeechClause"/>. The beat's own sound is
    /// "neither of them says anything"; the watcher cannot hear what was never said.
    /// </summary>
    public const string WatcherPovNoSpeechClause =
        "Neither of them says anything in this beat: no line, no answer, no mouth moving in speech. What reaches him is "
        + "the room noise only; do not invent an exchange or a spoken word that the scene does not supply.";

    /// <summary>
    /// D-417 (2026-12-17): how it lands — the private channel's whole job for this position, including the effort of
    /// staying hidden (the angle, the dark, the stillness) as his body and mind, not the room's.
    /// </summary>
    public const string WatcherPovLandingClause =
        "The private is how it lands with him, in his first-person voice (I/me/my) - his reaction to what he just watched, "
        + "coming from his own character and composition rather than a report of the acts: arousal, jealousy, shame, "
        + "disbelief, pride, compersion ('good for her'), anger, whatever this man actually makes of it, and the thought "
        + "he cannot put down. It keeps the cost of staying hidden - the angle, the dark, the stillness, the breath he "
        + "does not take. It is his body and his mind, not the room's.";

    /// <summary>
    /// D-432 (operator, session 8adaf99c, 2026-12-17): the first time he has watched his wife with another man is a
    /// different experience from a later watch. The reaction is still private; this marks novelty, not a prescribed
    /// emotion.
    /// </summary>
    public const string FirstWatcherReactionClause =
        "This is the first time he has watched his wife with another man. His private is not a report and not the "
        + "practiced reaction of a man who has seen it before: it carries the first-time shock - disbelief, the attempt "
        + "to fit what he is seeing against the woman he knows, first jealousy, anger, grief, arousal or compersion as "
        + "this character actually feels them. He has no rehearsed response yet; let it come from his character and "
        + "composition.";

    /// <summary>D-432: a later watched encounter is recognition and familiarity, not first-time shock.</summary>
    public const string RepeatWatcherReactionClause =
        "He has watched his wife with another man before. This is not a first discovery, and his private should not "
        + "repeat first-time shock: it carries recognition, familiarity and whatever stance or appetite he has built - "
        + "jealousy, compersion, shame, arousal, anticipation, whatever this man makes of it.";

    /// <summary>The pair never perceive him in this beat.</summary>
    public const string WatcherPovUnseenClause =
        "the pair seeing or hearing him in this beat: he is hidden, and nothing in the room gives him away";

    /// <summary>
    /// D-434 (operator, 2026-12-17): her private must know whether this is her first time with this man. Same
    /// first/repeat structure as D-432, from her character rather than a prescribed emotion.
    /// </summary>
    public const string WifeFirstTimeWithThisManClause =
        "This is the first time with this man. Her private carries the newness of him - what she does not yet know about "
        + "his body, what she is learning about her own response to him, the unfamiliarity in her hands and her breath. "
        + "Let it come from her character and composition; she is discovering him.";

    /// <summary>D-434: a later encounter with the same man carries recognition, not first-time discovery.</summary>
    public const string WifeRepeatWithThisManClause =
        "She has been with this man before. Her private carries recognition and ease - the body she knows, the rhythm "
        + "she remembers, whatever she has learned he likes, and what he has become to her.";

    /// <summary>D-434: the first time she crosses the line with any other man is its own first-time reaction.</summary>
    public const string WifeFirstCheatingClause =
        "This is the first time she has cheated on her husband with another man. Her private carries the first-time "
        + "weight of it: disbelief, guilt, thrill, fear, whichever of these she actually feels, and the thought she "
        + "cannot put down. Let it come from her character and composition; she is finding her way through it as she goes.";

    /// <summary>D-434: she has cheated before; this is not her first crossing.</summary>
    public const string WifeRepeatCheatingClause =
        "She has cheated before. Her private carries recognition and experience - she knows what she is doing and what "
        + "it costs, and she has whatever stance or appetite she has built around it.";

    /// <summary>
    /// D-475 (operator, session c3bc9d81 step 4, 2026-12-19): when her palm is on the front of his trousers, the wife can
    /// feel the shape and size of him through the cloth. This private directive carries the target actor's OWN endowment
    /// levels (the same authored bands BODIES uses), not a generic guess, and turns her thought to seeing it and touching
    /// it out of the cloth. It is the tactile exception to D-172's body gate: only his endowment is given here; the rest
    /// of his body remains gated by sight. The act content carries the same reaction as a scene must-include.
    /// </summary>
    private static string? WifeClothedTouchEndowmentClause(ContractRequest request, string otherId)
    {
        if (request.Agents is null || !request.Agents.TryGetValue(otherId, out var other))
        {
            return null;
        }

        var length = EndowmentWord(other, "sex.endowmentLength");
        var girth = EndowmentWord(other, "sex.endowmentGirth");
        var felt = (length, girth) switch
        {
            ({ } l, { } g) => $" - {l.ToLowerInvariant()} length, {g.ToLowerInvariant()} girth",
            ({ } l, null) => $" - {l.ToLowerInvariant()} length",
            (null, { } g) => $" - {g.ToLowerInvariant()} girth",
            _ => string.Empty,
        };

        return "Her palm is on the front of his trousers in this beat: she can feel the shape of him through the cloth"
            + felt
            + ". Her private thinks about what she has found there - the size and weight of him - and wants to see it "
            + "bare and touch it out of the cloth; it does not say she has not learned his shape, because she has felt "
            + "it. Whatever is still new about him is in the rest of him.";
    }

    private static string? EndowmentWord(AgentRuntime other, string dimension)
        => other.Dims.TryGetValue(dimension, out var value)
            ? CharacterBodyProjection.BandWord(dimension, value)
            : null;

    private static bool IsClothedTouchOfHim(StoryletEntry storylet)
        => string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Wife, StringComparison.Ordinal)
            && (string.Equals(storylet.Id, "act.touch.clothed", StringComparison.Ordinal)
                || storylet.Id.StartsWith("act.touch.clothed.", StringComparison.Ordinal));

    /// <summary>He is a watcher, not a participant: no touch, no speech, no part in the act.</summary>
    public const string WatcherPovNoPartInItClause =
        "him touching either of them, speaking to them, or taking any part in the act";

    /// <summary>She never learns he is watching: the ignorance is the beat.</summary>
    public const string WatcherPovNoKnowledgeClause =
        "any line in which she or the other man knows he is watching";

    /// <summary>
    /// D-316 (P4, operator 2026-12-11: "how it lands with him"): the watcher's private is his reaction, so it is given
    /// more room than a cast position's two sentences (20-80) â€” 40-160 words. The cast keeps the global target.
    /// </summary>
    public static readonly WordRange WatcherPrivateWordTarget = new(40, 160);

    /// <summary>
    /// D-319 (2026-12-13, operator: "the watcher prose needs to be longer, more explicit, have much more details on what
    /// he is seeing and hearing, in addition to what it is already doing"): the watcher's covert is the reader's view of
    /// the act, so it gets a real passage, not a hidden action's one or two sentences. 180-340 words, with the floor
    /// stated as a floor. The private stays 40-160 for the reaction.
    /// D-375: the floor never permits filling the passage with detail outside his vantage; he can lengthen only with
    /// what the vantage actually gives him and with his own effort to stay hidden.
    /// </summary>
    public static readonly WordRange WatcherCovertWordTarget = new(180, 340);

    /// <summary>
    /// D-316: the appended watcher POV position â€” his covert view of the pair's act and his private reaction. It is
    /// deliberately NOT the open watcher's contract: no frame clause (their frame is theirs), no touch and no speech, and
    /// the covert action is the engine's (the act rows cannot declare one for him).
    /// </summary>
    public static PositionPlan WatcherPovPosition(ContractRequest request, string watcherId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(watcherId);

        // D-417 (2026-12-17, session 83105d9b steps 8-10): the sight is the subject, so it comes first. D-339's vantage
        // follows as the limit on that sight, not as the lead instruction; the old separate hidden-cost clause moved
        // into the private landing clause so the covert is not filled with the hiding place.
        var mustInclude = new List<string>(5);
        var vantage = !string.IsNullOrWhiteSpace(request.SceneVoyeurDescription)
            ? request.SceneVoyeurDescription!.Trim()
            : request.WatcherVantage;
        var silent = ActForbidsSpeech(request.Storylet.Payload);
        var prelude = !WatcherPov.IsEncounterBeat(request.Storylet.Payload)
            && WatcherPov.IsPreludeBeat(request.Storylet);
        mustInclude.Add(prelude
            ? "His covert view and private reaction belong to this public exchange only, from his committed position. "
                + "Write in his own voice what his sightline actually gives him. Do not invent contact, a sexual act, "
                + "or knowledge of the pair's private intent; their quiet words do not become audible merely because he watches."
            : silent ? WatcherPovSightClauseNoSpeech : WatcherPovSightClause);
        if (vantage is { Length: > 0 })
        {
            mustInclude.Add(WatcherVantageClause(vantage));
        }

        if (!prelude)
        {
            mustInclude.Add(WatcherCurrentStagingClause);
        }
        if (request.Finish is not null)
        {
            mustInclude.Add(WatcherFinishCoverClause);
        }
        else if (request.Storylet.Payload.Tags.Contains(StoryletSelector.FinishResolveTag, StringComparer.Ordinal))
        {
            mustInclude.Add(WatcherResidueCoverClauseFor(request.Storylet));
        }

        // D-568 (Step 6): the pair's loudest facade-flagged carrying voice (V>0) gets the facade clause; a flagged
        // all-V0 beat falls through to the muffled clause unless the act is silent - never a conversation of its own.
        var facadeBeat = request.SpeechBands?.Values
            .Where(beat => beat.FacadeVoice && beat.Vocal > 0)
            .OrderByDescending(beat => beat.Vocal)
            .FirstOrDefault();
        if (!prelude)
        {
            mustInclude.Add(silent
            ? WatcherPovNoSpeechClause
            : facadeBeat is not null
                ? WatcherPovFacadeSpeechClause
                : PairVocalBand(request) is { } pairBand && pairBand <= 1
                    ? WatcherPovMuffledSpeechClause
                    : WatcherPovSpeechClause);
        }
        mustInclude.Add(WatcherPovLandingClause);
        if (!prelude && request.FirstWatchedEncounter is true)
        {
            mustInclude.Add(FirstWatcherReactionClause);
        }
        else if (!prelude && request.FirstWatchedEncounter is false)
        {
            mustInclude.Add(RepeatWatcherReactionClause);
        }

        var (_, privateSentenceTarget) = ResolvePrivateTarget(request.PrivateTarget);
        var contract = new BeatContract(
            watcherId,
            mustInclude,
            [WatcherPovUnseenClause, WatcherPovNoPartInItClause, WatcherPovNoKnowledgeClause],
            "His part ends when the beat ends.",
            request.TempoId,
            request.Rung,
            WatcherWordTarget,
            [WatcherPovCovertId],
            [],
            request.BoundaryRuleIds,
            PrivateWordTarget: WatcherPrivateWordTarget,
            CovertWordTarget: WatcherCovertWordTarget,
            PrivateSentenceTarget: privateSentenceTarget);

        return new PositionPlan(watcherId, request.WatcherPovControl
            ?? throw new DramaConfigurationException("DRAMA-CFG-002", $"Concealed watcher '{watcherId}' requires session control."),
            contract, PositionKind.WatcherPov);
    }

    private static (WordRange? Words, WordRange? Sentences) ResolvePrivateTarget(PrivateTargetSettings? settings)
    {
        if (settings is null)
        {
            return (null, null);
        }

        if (settings.MinWords < 1)
        {
            throw ConfigError($"EngineSettings.privateTarget.minWords must be at least 1 (got {settings.MinWords}).");
        }

        if (settings.MaxWords < settings.MinWords)
        {
            throw ConfigError(
                $"EngineSettings.privateTarget.maxWords ({settings.MaxWords}) must be at least minWords ({settings.MinWords}).");
        }

        if (settings.MaxSentences < 1)
        {
            throw ConfigError(
                $"EngineSettings.privateTarget.maxSentences must be at least 1 (got {settings.MaxSentences}).");
        }

        return (settings.WordRange(), settings.SentenceRange());
    }

    /// <summary>
    /// D-437 (§0 ruling 6): the pair's loudest vocal band this beat, from the caller's speech bands. Null when the beat
    /// carries no bands (no open encounter, an act whose sound forbids speech, a pre-D-437 journal) — the watcher's
    /// hearing clause then keeps its pre-feature shape.
    /// </summary>
    private static int? PairVocalBand(ContractRequest request)
    {
        if (request.SpeechBands is not { Count: > 0 } bands)
        {
            return null;
        }

        return bands.Values.Max(beat => beat.Vocal);
    }

    /// <summary>
    /// D-406 (2026-12-16, session bb709d9d step 9): an act whose authored sound explicitly says neither of them says
    /// anything supplies no speech for the watcher to hear. The "what she says" clause must not be appended to his
    /// contract: it contradicts the scene and invites the knowledgeOutsideView repair loop.
    /// </summary>
    public static bool ActForbidsSpeech(Storylet storylet)
    {
        var sound = storylet.Mechanics?.Sound;
        if (string.IsNullOrWhiteSpace(sound))
        {
            return false;
        }

        return sound.Contains("neither of them says anything", StringComparison.OrdinalIgnoreCase)
            || sound.Contains("neither says anything", StringComparison.OrdinalIgnoreCase)
            || sound.Contains("neither of them speaks", StringComparison.OrdinalIgnoreCase)
            || sound.Contains("no one speaks", StringComparison.OrdinalIgnoreCase)
            || sound.Contains("says nothing", StringComparison.OrdinalIgnoreCase);
    }

    public static string? RegisterKindOf(Storylet storylet)
    {        foreach (var effect in storylet.Effects)
        {
            var match = Regex.Match(effect, "fact\\('act-register'[^)]*kind:\\s*'([a-z]+)'", RegexOptions.CultureInvariant);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }
    private static void AddDistinct(List<string> target, string clause)
    {
        if (string.IsNullOrWhiteSpace(clause))
        {
            return;
        }

        if (!target.Contains(clause, StringComparer.Ordinal))
        {
            target.Add(clause);
        }
    }

    /// <summary>
    /// The knowledge fact a Perception LANDING branch commits: the perceiver notices, or registers a concealment. The
    /// perceiver and the observed party are passed in (both were read from the branch facts, never assumed to be the
    /// check's subject), so the sentence never makes the hider the one who notices, and never pairs a character with
    /// themselves. Null when the beat has no observed party or the branch carries no knowledge fact.
    /// </summary>
    private static string? KnowledgeClause(IReadOnlyList<BranchFact> facts, string perceiver, string? observed)
    {
        if (observed is null)
        {
            return null;
        }

        foreach (var fact in facts)
        {
            if (Array.IndexOf(KnowledgeFactTypes, fact.FactType) < 0)
            {
                continue;
            }

            if (string.Equals(fact.FactType, "hides-knows", StringComparison.Ordinal))
            {
                // Landing = the perceiver registers the concealment: the branch fact names that the observed party knows
                // something and is hiding it.
                return $"{perceiver} notices that {observed} knows something and is hiding it; the concealment does not "
                    + $"hold and the scene shows {perceiver} registering it.";
            }

            return fact.FactType switch
            {
                "noticed" => $"{perceiver} notices something about {observed} â€” a sign that something is wrong or hidden "
                    + $"â€” and the scene shows {perceiver} registering it.",
                "suspected" => $"{perceiver} begins to suspect {observed}; the scene shows the suspicion forming, not merely "
                    + "being reported.",
                "discovered" => $"{perceiver} discovers what {observed} did; the scene shows the moment of discovery "
                    + "itself.",
                "evidence-found" => $"{perceiver} finds the evidence involving {observed}; the scene shows the find "
                    + "itself.",
                "near-discovery" => $"{perceiver} nearly discovers what {observed} is hiding; the scene shows the near "
                    + "miss.",
                _ => null,
            };
        }

        return null;
    }

    private static bool HasFact(IReadOnlyList<BranchFact> facts, string factType)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactType, factType, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? DisclosureVerb(IReadOnlyList<BranchFact> facts, string subjectRole)
    {
        foreach (var factType in DisclosureFactTypes)
        {
            // desire-spoken is keyed by the dyad (wife, other) whichever of the two spoke it, so its first argument is
            // not necessarily the check's subject. Every other disclosure fact is actor-first.
            var namesTheSubject = string.Equals(factType, "desire-spoken", StringComparison.Ordinal)
                || facts.Any(fact => fact.FactType == factType && fact.Subject == subjectRole);
            if (!namesTheSubject || !facts.Any(fact => fact.FactType == factType))
            {
                continue;
            }

            return factType switch
            {
                "told" => "tells",
                "asked" => "asks",
                "confessed" => "confesses to",
                "desire-spoken" => "says the desire out loud to",
                "loyalty-reaffirmed" => "reaffirms to",
                _ => null,
            };
        }

        return null;
    }

    private static IReadOnlyList<BranchFact> ReadBranchFacts(StoryletOutcome branch)
    {
        var facts = new List<BranchFact>(branch.Effects.Count);
        foreach (var effect in branch.Effects)
        {
            var match = FactEffect.Match(effect);
            if (!match.Success)
            {
                continue;
            }

            string? subject = null;
            string? other = null;
            foreach (Match argument in FactArgument.Matches(match.Groups["args"].Value))
            {
                var name = argument.Groups["name"].Value;
                var role = argument.Groups["role"].Value;
                if (string.Equals(name, "a", StringComparison.Ordinal))
                {
                    subject = role;
                }
                else if (string.Equals(name, "b", StringComparison.Ordinal))
                {
                    other = role;
                }
            }

            facts.Add(new BranchFact(match.Groups["fact"].Value, subject, other));
        }

        return facts;
    }

    private static string? PartnerRole(Storylet storylet, string subjectRole, IReadOnlyList<BranchFact> facts)
    {
        // An actor-first fact (the subject is its first argument) names the counterpart directly. This covers noticed,
        // told, asked, intimacy-step and the other pair facts whose actor is the check's subject.
        foreach (var fact in facts)
        {
            if (fact.Other is not null && fact.Subject == subjectRole)
            {
                return fact.Other;
            }
        }

        // A dyad fact may be keyed in a fixed order rather than actor-first (desire-spoken is always {a: wife,
        // b: other}). Only a storylet with exactly one other principal supports naming that person; a three-hander does
        // not, and naming one of its roles would invent a relationship the beat did not establish.
        StoryletRole? partner = null;
        foreach (var role in storylet.Roles)
        {
            if (string.Equals(role.Name, subjectRole, StringComparison.Ordinal))
            {
                continue;
            }

            if (partner is not null)
            {
                return null;
            }

            partner = role;
        }

        return partner?.Name;
    }

    /// <summary>
    /// The action the beat is attempting: the branch's own clause when it states an action, otherwise the storylet's.
    /// A non-landing branch's clause states the failure ("the attempt is made and it goes nowhere"), which is not an
    /// action, so its caller passes the SUCCESS branch here.
    /// </summary>
    private static string? ActionClause(StoryletOutcome branch, Storylet storylet)
    {
        foreach (var clause in branch.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.TrimEnd('.');
            }
        }

        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.TrimEnd('.');
            }
        }

        return null;
    }

    /// <summary>
    /// The attempt instruction a non-landing ATTEMPT branch opens with: who tries, what they try, and that it goes
    /// nowhere. Only Crossing, Disclosure and Commitment use it (<see cref="BranchWording.IsAttemptClass"/>); Perception
    /// and Presence are decided states and never carry it.
    /// The success branch's clause is embedded after "tries to" ONLY when it reads as an action phrase
    /// (<see cref="IsActionPhrase"/>); otherwise a grammatical generic form names the beat's action without splicing a
    /// noun phrase into a verb slot. The live DRAMA-EXT-001 contract read
    /// <c>"Ken tries to the fantasy is raised and it goes nowhere."</c> because the success branch's must-include
    /// ("The fantasy is raised") is a state, not an action (session 456bbd83 step 5).
    /// </summary>
    private static string AttemptInstruction(string subject, string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return $"{subject} tries and it goes nowhere.";
        }

        return IsActionPhrase(action!)
            ? $"{subject} tries to {LowerFirst(action!)} and it goes nowhere."
            : $"{subject} tries to make the move the beat names and it goes nowhere.";
    }

    /// <summary>
    /// Whether a success-branch clause reads as an ACTION phrase â€” whether it can follow "tries to" without producing a
    /// garbled sentence. There is no parser here, so the test is the conservative syntactic shape of an English
    /// imperative: a clause that opens with a base-form verb.
    /// <list type="number">
    /// <item>The first word must not be a word that can only start a noun phrase or a declarative clause: articles and
    /// determiners ("the", "a", "this", â€¦), possessives ("his", "her", â€¦), pronouns ("he", "she", â€¦), quantifiers, and
    /// prepositions or conjunctions ("with", "and", â€¦). "The fantasy is raised" fails here.</item>
    /// <item>The first word must not be an auxiliary or copula ("is", "was", "has", "will", "don't", â€¦): those open a
    /// state or a negated clause, not an action ("is raised" is a passive state).</item>
    /// <item>The second word must not be a finite verb â€” a copula/auxiliary or a third-person singular form ("tries",
    /// "crosses", "goes", "lands", "ends"): that is what separates an imperative ("Say the thing â€¦") from a
    /// subject-first clause naming a character ("Ken tries to â€¦"), which the embedding would turn into "tries to ken
    /// tries to â€¦".</item>
    /// </list>
    /// The test errs towards NOT embedding: a false negative costs specificity and falls back to the generic form,
    /// which is grammatical for any beat, while a false positive produces the garbled sentence this exists to prevent.
    /// A one-word clause ("Kiss", "Apologise") passes when that word is not a function word or an auxiliary.
    /// </summary>
    private static bool IsActionPhrase(string clause)
    {
        var words = clause.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return false;
        }

        var first = WordOf(words[0]);
        if (first.Length == 0 || NonActionStarters.Contains(first) || FiniteVerbs.Contains(first))
        {
            return false;
        }

        if (words.Length < 2)
        {
            return true;
        }

        var second = WordOf(words[1]);
        if (second.Length == 0)
        {
            return true;
        }

        if (FiniteVerbs.Contains(second))
        {
            return false;
        }

        // A third-person-singular verb form ("tries", "crosses") after the first word makes the clause subject-first.
        // The test never lowercases away the "-ss" endings ("kiss", "press"), which are not third-person forms.
        return !(second.Length > 2
            && second.EndsWith('s')
            && !second.EndsWith("ss", StringComparison.Ordinal));
    }

    /// <summary>The letters (and apostrophes) of one token, lower-cased: "The" â†’ "the", "Don't" â†’ "don't".</summary>
    private static string WordOf(string token)
    {
        var word = new StringBuilder(token.Length);
        foreach (var character in token)
        {
            if (char.IsLetter(character) || character == '\'')
            {
                word.Append(char.ToLowerInvariant(character));
            }
        }

        return word.ToString();
    }

    /// <summary>
    /// The words that cannot begin an English verb phrase in this content: articles/determiners, possessives, pronouns,
    /// quantifiers, prepositions, conjunctions, and "there"/"here". Kept as a closed list because the test must be
    /// deterministic and locale-free; a clause that starts with a word outside it is treated as an action phrase.
    /// </summary>
    private static readonly HashSet<string> NonActionStarters = new(StringComparer.Ordinal)
    {
        "the", "a", "an", "this", "that", "these", "those",
        "his", "her", "their", "its", "my", "your", "our",
        "he", "she", "it", "they", "we", "you", "i",
        "someone", "something", "somebody", "everyone", "everybody", "nobody", "nothing",
        "there", "here", "with", "without", "at", "in", "on", "of", "to", "for", "from", "by", "as",
        "and", "but", "or", "if", "when", "while", "after", "before", "because", "who", "which", "whose",
        "some", "any", "all", "both", "each", "every", "no", "not", "never",
    };

    /// <summary>
    /// The finite verb forms that make a clause declarative rather than imperative: copulas, auxiliaries (including
    /// their contractions), and the "-s" third-person forms the test recognises as finite by their ending
    /// (<see cref="IsActionPhrase"/>).
    /// </summary>
    private static readonly HashSet<string> FiniteVerbs = new(StringComparer.Ordinal)
    {
        "is", "are", "was", "were", "am", "be", "been", "being",
        "has", "have", "had", "do", "does", "did",
        "will", "would", "shall", "should", "can", "could", "may", "might", "must", "cannot",
        "don't", "doesn't", "didn't", "won't", "wouldn't", "can't", "couldn't",
        "isn't", "aren't", "wasn't", "weren't", "hasn't", "haven't", "hadn't", "shouldn't",
    };

    /// <summary>The action a clause embeds, or the plain words for "no authored action" (a configuration error).</summary>
    private static string ActionOrBeatAction(string? action)
        => string.IsNullOrWhiteSpace(action) ? "the beat's action" : action;

    /// <summary>
    /// A clause embedded mid-sentence after "tries to": its first letter is lowered unless the whole first word is an
    /// initialism. "Say the thing..." reads "tries to say the thing..." in the attempt instruction.
    /// </summary>
    private static string LowerFirst(string text)
    {
        if (text.Length == 0 || char.IsLower(text[0]) || !char.IsLetter(text[0]))
        {
            return text;
        }

        var firstWord = text.Split(' ', 2)[0];
        if (firstWord.Length > 1 && firstWord.All(character => !char.IsLetter(character) || char.IsUpper(character)))
        {
            return text;
        }

        return char.ToLowerInvariant(text[0]) + text[1..];
    }

    private static void RemoveContradictoryProhibitions(List<string> mustNot, IReadOnlySet<string> branchFactTypes)
    {
        if (branchFactTypes.Count == 0 || mustNot.Count == 0)
        {
            return;
        }

        mustNot.RemoveAll(clause => Contradicts(clause, branchFactTypes));
    }

    /// <summary>
    /// The narrow set of contradictions between a generic prohibition and the branch the engine already decided. A
    /// scoped prohibition ("did not establish", "unfounded", "resolved ... exempt") is never a contradiction: it is the
    /// pack's own wording for forbidding only the unfounded version of the event.
    /// </summary>
    private static bool Contradicts(string clause, IReadOnlySet<string> branchFactTypes)
    {
        if (clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
            || clause.Contains("unfounded", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (clause.Contains("noticing", StringComparison.OrdinalIgnoreCase)
            && KnowledgeFactTypes.Any(branchFactTypes.Contains))
        {
            return true;
        }

        return (branchFactTypes.Contains("hides-knows")
                && clause.Contains("hiding what they know", StringComparison.OrdinalIgnoreCase))
            || (branchFactTypes.Contains("discovered")
                && clause.Contains("discovery of the affair", StringComparison.OrdinalIgnoreCase))
            || (branchFactTypes.Contains("confessed")
                && clause.Contains("confession of the affair", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The must-include instructions for the rung the beat renders at: the storylet's per-rung set when it declares one
    /// for this rung, else the storylet's single set (iteration 7).
    /// </summary>
    private static IReadOnlyList<string> MustIncludeForRung(StoryletContract contract, int rung)
    {
        if (contract.MustIncludeByRung is { Count: > 0 } byRung
            && byRung.TryGetValue(rung, out var clues)
            && clues.Count > 0)
        {
            return clues;
        }

        return contract.MustInclude;
    }

    /// <summary>
    /// The forbidden-content half of an <c>exclusivePair</c> beat: nobody else touches either of them or takes either
    /// part. It lives on <see cref="BeatContract.MustNot"/> because it describes something that must NOT happen - the
    /// writer's prose cannot "contain" an absence, which is why must-include could never verify it. The same clause
    /// states, in the same breath, that bystanders are allowed: a low rung may happen in a public room, and a watching
    /// husband is a witness, not a participant. The ladder converter authors this same string into each ladder
    /// storylet's contract; <see cref="BeatContract"/> construction de-duplicates it when both carry it.
    /// </summary>
    public const string ExclusivePairProhibition =
        "No other character touches either of them, joins in, or takes either part; others may be present and may watch "
        + "or look away.";

    /// <summary>
    /// D-534 (operator, session 9f3b8f38): the hidden-frame half of an exclusivePair beat. The others present are in
    /// the room, but the pair's cover hides the act from them; the generic "may watch or look away" clause would
    /// contradict the hidden frame's "he is in the room, not watching".
    /// </summary>
    public const string HiddenExclusivePairProhibition =
        "No other character touches either of them, joins in, or takes either part; the other people present are in the "
        + "room but do not see the act.";

    /// <summary>
    /// 2026-12-08 (operator): a SCENE-FRAME beat (a phone, the noise, the last guest) is WORLD TEXTURE â€” it changes the
    /// scene's pressure, noise or visibility, never where the cast is. The measured night teleported the husband onto the
    /// road and emptied the house in the frame's prose while the state kept him in it, and the next beat contradicted
    /// both. The frame's own effects may move someone; its prose may not. This is the enforceable half.
    /// </summary>
    public const string FrameContinuityProhibition =
        "a character moved, left or was placed somewhere else, or the household emptied, unless this beat's own effects "
        + "stage that move";

    public const string FrameContinuityClause =
        "This is a frame beat: change the scene's pressure, noise or visibility, not where anyone is. The people the plan "
        + "places stay where they are; if the scene needs someone gone, the move belongs to the beat's own effects.";

    /// <summary>
    /// 2026-12-08 (operator): the facade is a full encounter in the household's presence, not a corridor to the private
    /// room. The scene's beats may not walk the pair out of the shared space: the facade's flow is the table/the cover/
    /// the social surface, and a beat that relocates them ends the facade before its act can play (session deabdb94
    /// step 4's flirt walked the pair to the garden and the next plan was already private).
    /// </summary>
    public const string FacadeSharedSpaceProhibition =
        "the pair leaving the shared space or retreating to a private room: this is a facade beat, and the act stays "
        + "where the household is";

    /// <summary>
    /// D-396: the pair's facade clause. The husband is in the same shared room; the authored facade sightline names the
    /// cover and what he would see if he turned. It replaces the D-316 conceal frame's "husband elsewhere" claim, which
    /// is false in a facade, while still writing from the pair's side.
    /// D-545 (session 1be74b5d step 22): the cover is the act's location, not just a label. The room graph can name a
    /// cover across the room from the page's staging (the bar while the pair sit at the card table), which made the
    /// hidden frame false. The beat therefore places the pair at the authored cover: if the last page left them
    /// elsewhere in the room, this beat shows them getting behind it before the contact. The hidden frame then rests on
    /// a covered position, not on the room-level cover alone.
    /// </summary>
    private static string FacadeCoverClause(RoomSightline sightline, bool alreadyAtCover = false)
        => alreadyAtCover
            ? $"They are in the same shared space as the other people and her husband: {sightline.ZoneLabel} is the cover "
              + $"between them and him \u2014 {sightline.Reveals}. They are already at {sightline.ZoneLabel} from the "
              + "previous beat: keep them there for the act and do not move them to another spot or replay getting there. "
              + "Write that cover and the risk that he turns; do not move them to a private room and do not write that he "
              + "is somewhere else."
            : $"They are in the same shared space as the other people and her husband: {sightline.ZoneLabel} is the cover "
              + $"between them and him \u2014 {sightline.Reveals}. The pair are at the cover: {sightline.ZoneLabel} is "
              + "where the act happens; if the last page left them elsewhere in the room, this beat puts them behind it "
              + "before the contact. Write that cover and the risk that he turns; do not move them to a private room and "
              + "do not write that he is somewhere else.";

    /// <summary>
    /// D-601: the concrete cover-zone placement clause for <c>cover.pair.take</c> and <c>frame.cover.take</c>, so the
    /// cover beat owns the single move to the engine-resolved <see cref="CoverZone"/> instead of asking the LLM to
    /// invent a hiding spot from a brainstorm menu.
    /// </summary>
    private static string FacadeTakeCoverClause(RoomSightline sightline, string? zonePosition, bool relocated)
    {
        var where = string.IsNullOrWhiteSpace(zonePosition)
            ? sightline.ZoneLabel
            : $"{sightline.ZoneLabel} ({zonePosition})";
        return relocated
            ? $"Bring them to {where} in this room \u2014 {sightline.Reveals}. Once they arrive, settle them at "
              + $"{sightline.ZoneLabel}; do not invent a different hiding spot."
            : $"Move them to {where} in this room \u2014 {sightline.Reveals}. This beat is the move to cover: get them "
              + $"into position at {sightline.ZoneLabel} without leaving the room or inventing a different hiding spot.";
    }

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the forbidden half of the other-man binding. Two suitors in one night are two
    /// men, not one role: a line or action staged for the bound suitor may not be given to the other, and the beat may not
    /// merge them into a single lover. It is a prohibition (what must NOT happen) and never a no-second-suitor rule.
    /// </summary>
    public const string OtherManBindingProhibition =
        "one other man taking the other's part (an act, line or gesture staged for one suitor given to the other, or the two "
        + "other men treated as one man)";

    /// <summary>
    /// MULTIPLE OTHER MEN: the positive half of the other-man binding for a two-suitor scenario. It names the suitor(s)
    /// the beat bound by display name and states which of them acts, so the writer cannot silently substitute the other
    /// man. It is keyed by the bound roles, not by a second cast table.
    /// </summary>
    private static string OtherManBindingClause(ContractRequest request)
    {
        var bound = DramaRoles.OtherBindings(request.Bindings);
        if (bound.Count == 1)
        {
            return $"In this beat the other man is {NameOf(request, bound[0].Key)}: the beat is his, and no second "
                + "suitor acts in it or takes his part.";
        }

        var names = string.Join(
            " and ",
            bound.Select(pair => $"{NameOf(request, pair.Key)} ({pair.Key})"));
        var initiator = request.Storylet.Payload.Initiator?.Role;
        if (initiator is not null && DramaRoles.IsOtherMan(initiator) && request.Bindings.ContainsKey(initiator))
        {
            return $"In this beat there are two other men, {names}, and the one it belongs to is "
                + $"{NameOf(request, initiator)}: the other suitor is present as himself and does not take "
                + $"{NameOf(request, initiator)}'s part.";
        }

        return $"In this beat there are two other men, {names}: both are present, each is himself, and neither man's "
            + "words, touches or acts may be given to the other.";
    }


    /// <summary>
    /// The escalation contract's continuation clause inside an open scene (2026-11-20). It is a must-include on a
    /// landed ladder/finish beat so the writer is told the encounter is already underway; the scene brief carries the
    /// same instruction in the prompt, and this is the enforceable half. It deliberately does not name the act (the
    /// storylet's own must-include does) and does not apply to a refused branch.
    /// </summary>
    /// <summary>
    /// D-307 (2026-12-11): the marker the verifier parser promotes from a Commitment to <c>Continuity</c> (the
    /// <c>Staged:</c> precedent), so a missed continuation is repairable without the model quoting the whole sentence.
    /// </summary>
    public const string ContinueClausePrefix = "Continue:";

    public const string ContinueEncounterClause =
        ContinueClausePrefix + " the encounter already open is this beat's scene - continue from the previous page, not a cut back to "
        + "the party and not a restart of the moment.";

    /// <summary>
    /// D-142 spec v2 Â§3: the sentence every ladder act authors as its must-include, and the prohibition it authors
    /// beside it. They are the "one act per beat" rule and they are what makes an act read as independent. While an act is
    /// OPEN they are suppressed (removed by these exact texts) and <see cref="ContinuityClauseBody"/> takes their place.
    /// The constants live here so the builder and the tests cannot drift from the pack's own wording.
    /// </summary>
    /// <summary>
    /// THE ONE-ACT CLAUSE, UNAMBIGUOUS (2026-12-01, operator: *"could be interpreted as the sex scene ends in this beat so
    /// add orgasms"*). The old wording â€” "the beat ends on this act, not on the next one" â€” reads like a scene ending, and the
    /// writer resolved it by giving the beat an orgasm (measured in session 5e926fee, twice). It now says what it means: one
    /// act per beat, the beat does NOT end the encounter, and his finish belongs to a different beat.
    /// </summary>
    public const string OneActClause =
        "This beat stages this act and no other: do not start a second act in it. The encounter is NOT over â€” this beat does "
        + "not end it, and it does not include his orgasm. The act continues past this beat; his finish is a separate beat.";

    /// <summary>
    /// D-506 (2026-12-19, session cfaf5d9f step 9:2): THE one open-act stop instruction used by the scene and every
    /// position. It replaces the authored base stop ("the act is on the page and finished") and the mechanics StopHint as
    /// a single clause: the act happens on the page, continues while in progress, stops before his orgasm/finish, and
    /// never repeats the act or advances to another one. It deliberately does not say "finished", which read as the act
    /// or the encounter being resolved while the same contract said "still in progress". Finish beats never receive it.
    /// </summary>
    public const string OpenActStopClause =
        "the act is on the page and continues while it is in progress; stop the beat before his orgasm or finish, and "
        + "do not repeat the act or advance to another act";

    /// <summary>The phrases the deterministic verifier matches when a non-ending beat stages his orgasm (2026-11-30).</summary>
    public static readonly IReadOnlyList<string> FinishingPhrases =
    [
        "he comes", "he cums", "he ejaculates", "his orgasm", "he finishes inside", "he finishes on", "he spills",
    ];

    /// <summary>D-142: the "a new act starting" prohibition an act authors, suppressed while an act is open.</summary>
    public const string NewActProhibition = "a new act starting in this beat";

    /// <summary>
    /// D-357: the prefix of the open-act continuity clause a non-act beat receives while the pair's act is open. The
    /// clause names the act and says the beat happens around it; D-379 S4 classifies its omission on a ladder/finish beat
    /// as act-defining (session 1e56d413 step 7 kept past a missed "The encounter is still open").
    /// </summary>
    public const string OpenActAroundPrefix = "The encounter is still open: ";

    /// <summary>
    /// D-142 spec v2 Â§3: what replaces the one-act rule while an act is open. Additive in the sense that it forbids a
    /// different act and a stop; it never demands a new act, so it is a promotion/continuation rule, not a script (I-18).
    /// </summary>
    public const string ContinuityClauseBody =
        "This beat continues the act in progress, or escalates it. It does not start a different act and it does not stop "
        + "the open one. It also does not include his orgasm: the encounter is not over, and his finish is a separate beat.";

    /// <summary>
    /// A BEAT THAT MOVES TO A DIFFERENT ACT (2026-12-03, acceptance night 7ca0db16): the continuity clause used to name the
    /// OPEN act ("The act is his hands on her through her clothes") even when the beat staged a different act
    /// ("his fingers inside her") â€” the contract contradicted itself and the verifier failed a correct page. When the
    /// rung changes, the clause must not name the old act: the new act's own mechanics clause names it.
    /// </summary>
    public const string EscalatedContinuityClauseBody =
        "This beat moves the encounter to the new act it stages. It does not return to the earlier act, start an "
        + "unrelated one, or stop the encounter. It also does not include his orgasm: the encounter is not over, and his "
        + "finish is a separate beat.";

    /// <summary>
    /// D-142 spec v2 Â§8: the husband's position never receives the act's name â€” he is not a party to it and the beat is a
    /// display to him, so his clause is the soft one. Tested by `HusbandPosition_NeverReceivesTheNamedAct`.
    /// </summary>
    public const string HusbandContinuityClause =
        "Something is being kept from you; do not name it.";

    /// <summary>
    /// D-142 spec v2 Â§8: the named continuity clause for the wife and the other man â€” the open act's own words, then the
    /// dressing derived from the PLACE (its label and the audibility the brief read), never a fixed "the party audible"
    /// phrase. A garden or a corridor therefore reads its own way.
    /// </summary>
    /// <summary>
    /// D-357 (2026-12-13): what a NON-act beat reads while the pair's act is open. The act's continuity clause is written for
    /// an act beat (it escalates); this one says only that the encounter is still in progress, so a frame, a display or a
    /// world beat cannot reset the pair to before or after it.
    /// </summary>
    public static string OpenActAroundClause(OpenAct open)
        => OpenActAroundPrefix + open.What + ". This beat happens around it - the pair are still in that, the "
            + "moment has not moved on, and the page does not reset them to before or after it.";

    /// <summary>
    /// D-453 (2026-12-18, session 123e86c7 step 12): the finish's own open-act clause. A finish whose landing is not
    /// inside (a Facial) must withdraw to it - the hand the finish mechanics already name - while the open act remains
    /// the act the finish belongs to. The withdrawal is the finish's staging, not a new act and not a reset: the finish
    /// still ends the encounter.
    /// </summary>
    public const string FinishWithdrawalClause =
        "This is the encounter's finish: the open act above is the act the finish belongs to. Where the ending's landing "
        + "is not inside (a Facial), he withdraws to it by the same hand the mechanics name - that withdrawal is the "
        + "finish's staging, not a new act, and it does not reset the encounter to before or after the open act. A finish "
        + "in her hand is not a withdrawal: her hand is already on him and the handjob is what brings him off.";

    public static string OpenActFinishClause(OpenAct open)
        => OpenActAroundClause(open) + " " + FinishWithdrawalClause;

    /// <summary>
    /// D-532 (session 9f3b8f38 step 17): the cross-family mouth-landing transition. A finish whose landing is her mouth
    /// on him, drawn from an open act that is not already her mouth on him, must show the change in one motion; without
    /// it the literal writer holds the open act and the landing as two simultaneous positions (the unstaged 69).
    /// </summary>
    public const string MouthLandingTransitionClause =
        "The open act above is not her mouth on him and this finish lands in her mouth: the page shows the transition in "
        + "one motion - her mouth leaves the open act and takes him, or arrives at him - and the open act's last beat gives "
        + "way to the landing. The page does not hold the open act and the landing as two separate positions at once.";

    /// <summary>D-532: the prohibition that pairs with the mouth-landing transition.</summary>
    public const string MouthLandingSimultaneityProhibition =
        "the open act and the mouth landing staged as two simultaneous positions";
    public static string ContinuityClause(OpenAct open, ContractRequest request, bool escalated = false)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(request);

        var place = string.IsNullOrWhiteSpace(request.SceneLocationLabel) ? "this place" : request.SceneLocationLabel!;
        var audibility = request.Brief?.Audibility;
        var dressing = audibility switch
        {
            "carries" => "The party is audible from " + place + ", so keep the sound of it in the prose.",
            "muffled" => "The party is a muffled noise out past " + place + ".",
            "quiet" => "Nothing of the party reaches " + place + "; the room is quiet.",
            _ => "The party is somewhere behind " + place + "; keep the room and the party both in the prose.",
        };

        // An escalating beat must NOT name the open act: the act's own clause names the new one, and naming the old one
        // printed two contradictory identities in a single contract (acceptance night 7ca0db16, step 13).
        return escalated
            ? EscalatedContinuityClauseBody + " " + dressing
            : ContinuityClauseBody + " The act is " + open.What + ". " + dressing;
    }

    /// <summary>
    /// True when this rendering position is her husband's. The role binding is the truth (a facade beat binds the husband
    /// role); it is not a name match and it is not the spouse map, which pairs him with her rather than marking the beat.
    /// </summary>
    private static bool IsHusbandPosition(ContractRequest request, string agentId)
        => request.Bindings.TryGetValue(DramaRoles.Husband, out var husband)
            && string.Equals(husband, agentId, StringComparison.Ordinal);

    /// <summary>
    /// The marital room's door/risk REQUIREMENT (split 2026-11-21 night). The place ranking chooses the marriage bed only
    /// when the state makes it deliberate (her husband is an invited participant, he is away, the house is genuinely
    /// quiet, or she is reckless); the contract then establishes WHAT the room is, as a short event phrase a scene can
    /// satisfy. It is the positive half only; the "do not restage it" half is <see cref="MaritalRoomProhibition"/>.
    /// </summary>
    public const string MaritalRoomRequirement =
        "The room is established as the one she shares with her husband.";

    /// <summary>
    /// The marital room's PROHIBITION (split 2026-11-21 night): a short, distinctive forbidden phrase, not a description.
    /// The reported defect (seed 40, step 24) was an explanatory must-include/must-not sentence the writer echoed and the
    /// lexical all-words mirror then failed: "This is the room she shares with her husband: his things are hereâ€¦". The
    /// prohibition now names the one mis-staging it forbids â€” the other man's own room (or an anonymous hotel) â€” so the
    /// prose that really does that is caught, and prose that obeys the requirement is not.
    /// </summary>
    public const string MaritalRoomProhibition =
        "the other man's own room";

    /// <summary>
    /// Whether the storylet's own effects write a <c>confessed</c> fact (any outcome branch). It is a content read, like
    /// <see cref="FinishAliasFolder.PlansFinish"/>: the confession grounding clause belongs to the beats that carry the
    /// confession, not to every beat that happens to mention one.
    /// </summary>
    private static bool PlansConfession(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (IsConfessionFact(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (IsConfessionFact(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsConfessionFact(string effect)
        => string.Equals(PlannedFactType(effect), "confessed", StringComparison.Ordinal);

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): whether the beat plans a DISCOVERY's knowledge fact (<c>discovered</c> or
    /// <c>evidence-found</c>). The gravity clause belongs to the beats that actually carry what he learned, exactly as the
    /// confession grounding belongs to the beats that carry her confession.
    /// </summary>
    private static bool PlansDisclosure(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (IsDiscoveryFact(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (IsDiscoveryFact(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsDiscoveryFact(string effect)
    {
        var factType = PlannedFactType(effect);
        return string.Equals(factType, "discovered", StringComparison.Ordinal)
            || string.Equals(factType, "evidence-found", StringComparison.Ordinal);
    }

    /// <summary>The fact type a <c>fact('x', {...})</c> effect writes, or null for anything else.</summary>
    private static string? PlannedFactType(string effect)
    {
        if (string.IsNullOrWhiteSpace(effect)
            || CelParser.Parse(effect) is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
            || call.Arguments.Count < 1
            || call.Arguments[0].Value is not CelString factType)
        {
            return null;
        }

        return factType.Value;
    }

    /// <summary>
    /// THE CHEATING GRADIENT: what her confession must name. Below the sex threshold she confesses the act she actually
    /// did ("a blowjob", "a handjob") and must not upgrade it to intercourse; at or above it the confession names sex
    /// plainly. The act words come from the journaled <c>betrayal-act</c> record, so the page and the journal agree.
    /// </summary>
    public static string BetrayalConfessionClause(BetrayalRecord betrayal)
    {
        ArgumentNullException.ThrowIfNull(betrayal);
        var what = BetrayalWords(betrayal);
        if (betrayal.BelowSexThreshold)
        {
            return $"Her confession names what she actually did: {what}. It was not intercourse, and she must not claim "
                + "it was; what she tells him is the hands and the mouth, in her own words.";
        }

        return $"Her confession names it plainly: {what}. They had sex, and the page must not soften it to hands or a mouth.";
    }

    /// <summary>
    /// THE CHEATING GRADIENT: what he has discovered. A discovery about a hand/mouth act is a lesser betrayal and the page
    /// must say so; a discovery of intercourse is the sex band. It is the discovery-side twin of
    /// <see cref="BetrayalConfessionClause"/>, so the two halves of the same night cannot describe it differently.
    /// </summary>
    public static string BetrayalDiscoveryClause(BetrayalRecord betrayal)
    {
        ArgumentNullException.ThrowIfNull(betrayal);
        var what = BetrayalWords(betrayal);
        if (betrayal.BelowSexThreshold)
        {
            return $"What he has found is {what}, not intercourse: the evidence proves the hands and the mouth, and the "
                + "page must not upgrade it to sex.";
        }

        return $"What he has found is {what}: the evidence is sex, and the page must not soften it to hands or a mouth.";
    }

    /// <summary>The act in words from the record, or a band phrase when a legacy record carries none.</summary>
    private static string BetrayalWords(BetrayalRecord betrayal)
    {
        if (!string.IsNullOrWhiteSpace(betrayal.What))
        {
            return betrayal.What;
        }

        return "a " + betrayal.Band + " act";
    }

    /// <summary>
    /// The positive half of an <c>exclusivePair</c> beat, for the must-include channel: who the pair are, named in the
    /// display names the writer will use, so the intimacy cannot be handed to another character. It is a statement the
    /// prose can satisfy WITH bystanders in the room ("the charged moment belongs to the two of them"), unlike the old
    /// "no other character present takes either part", which required an absence.
    /// </summary>
    private static string ExclusivePairClause(
        ContractRequest request,
        StoryletRole role,
        IReadOnlyList<StoryletRole> roles)
    {
        var partner = roles.FirstOrDefault(other => !string.Equals(other.Name, role.Name, StringComparison.Ordinal));
        if (partner is null)
        {
            return "In this beat the intimacy belongs to the two characters it stages: the charged moment happens "
                + "between them, and a witness may be present and may watch.";
        }

        return $"In this beat the intimacy is between {NameOf(request, role.Name)} and {NameOf(request, partner.Name)}: "
            + "they are the pair the charged moment happens between, and a witness may be present and may watch.";
    }

    /// <summary>D-534: the hidden-frame positive half of an exclusivePair beat; the others present do not see the act.</summary>
    private static string HiddenExclusivePairClause(
        ContractRequest request,
        StoryletRole role,
        IReadOnlyList<StoryletRole> roles)
    {
        var partner = roles.FirstOrDefault(other => !string.Equals(other.Name, role.Name, StringComparison.Ordinal));
        if (partner is null)
        {
            return "In this beat the intimacy belongs to the two characters it stages: the charged moment happens "
                + "between them, and the others present do not see it.";
        }

        return $"In this beat the intimacy is between {NameOf(request, role.Name)} and {NameOf(request, partner.Name)}: "
            + "they are the pair the charged moment happens between, and the others present do not see it.";
    }

    /// <summary>The tag that marks the humiliation family (one place, read by the selector and the contract builder).</summary>
    public const string HumiliationTag = "content:humiliate";

    /// <summary>
    /// D-063: the one line that makes the mode visible on the page. It names the choice in the vocabulary the <c>decided</c>
    /// fact uses, so the extraction has something concrete to record and the reader can see what she decided.
    /// </summary>
    private static string ClaimModeClause(string plannedMode) => plannedMode switch
    {
        "secret" => "The choice she makes is SECRET: she arranges to be alone with him behind her husband's back, and the page "
            + "shows her making that arrangement - where and for how long - not merely wanting it.",
        "facade" => "The choice she makes is a FACADE: she tells her husband something true that hides the intent, and the page "
            + "shows the true thing she says and what it conceals.",
        "permitted" => "The choice she makes is PERMITTED: she acts on an arrangement her husband has actually given, and the page "
            + "shows her relying on it rather than asking again.",
        "include" => "The choice she makes is to INCLUDE him: she brings her husband in, and the page shows her doing it.",
        "test-him" => "The choice she makes is to TEST HIM: she puts the advance to her husband to see what he does with it, and "
            + "the page shows his one concrete response.",
        _ => "The choice she makes is to REFUSE, and the page shows her doing it and what it costs her.",
    };

    /// <summary>
    /// B13 (2026-11-26, session f04216cc): whether this beat is ABOUT the other man - the families where he is the object of
    /// the beat rather than a bystander. A beat that merely has him present (a confrontation, a husband beat) keeps its own
    /// subject and must not be told he is the man she wants.
    /// </summary>
    private static bool BeatIsAboutTheOtherMan(StoryletEntry storylet)
    {
        if (string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var family in OtherManBeatPrefixes)
        {
            if (storylet.Id.StartsWith(family, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var tag in storylet.Payload.Tags)
        {
            if (string.Equals(tag, "agenda:pursue", StringComparison.Ordinal)
                || string.Equals(tag, "content:om", StringComparison.Ordinal)
                || tag.StartsWith("theme:", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether this is a husband's concealed-watcher beat (the <c>conceal.watcher.*</c> family, initiated by the husband).
    /// The watcher's authored contract uses "he" without naming him; the bound husband is the watcher.
    /// </summary>
    private static bool IsHusbandWatcher(StoryletEntry storylet)
        => storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
            && string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal);

    private static bool IsHusbandFacilitatorBeat(StoryletEntry storylet)
        => storylet.Payload.Tags.Contains("content:facilitate", StringComparer.Ordinal)
            && string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal);

    /// <summary>
    /// D-589: the camera family (the <c>content:camera</c> lane, initiated by the husband) names the bound husband as the
    /// camera's owner and actor. The authored plant contract uses "he"; with the other man present the writer gave the
    /// camera to the other man. The view beat is the same rule for the footage.
    /// </summary>
    private static bool IsHusbandCameraBeat(StoryletEntry storylet)
        => SceneThread.IsCameraBeat(storylet)
            && string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal);

    private static string CameraSubjectClause(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return request.Storylet.Id.StartsWith("frame.camera.found", StringComparison.Ordinal)
            ? $"{husband} is the one who watches the footage back: he is the husband, the camera is his, and he is the one "
                + "who goes back to it and sees what it caught. The other man present stays himself and does not watch it back."
            : $"{husband} is the one who plants the camera: he is the husband, the camera is his, and he is the one who hides "
                + "it and leaves it running. The other man present stays himself and does not plant, place or set up any camera.";
    }

    private static string CameraImpersonationProhibition(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return request.Storylet.Id.StartsWith("frame.camera.found", StringComparison.Ordinal)
            ? $"anyone other than {husband} watching or taking the recording (the other man taking {husband}'s part)"
            : $"anyone other than {husband} planting, placing, setting up or handling a camera or phone in this beat "
                + $"(the other man taking {husband}'s part)";
    }

    /// <summary>
    /// D-322 (2026-12-13): the beats that put the wife back beside her husband. On a night he watched, this is where his
    /// knowledge must show â€” and nowhere else in the pair's scene. Session `0b4c33f8` step 22 used
    /// `brief.return-composed` (she comes back composed) rather than `finishresolve.return`, so both families count, as
    /// does the public facade's composed return.
    /// </summary>
    private static bool IsReturnBeat(StoryletEntry storylet)
        => storylet.Id.StartsWith("finishresolve.return", StringComparison.Ordinal)
            || storylet.Id.StartsWith("brief.return-composed", StringComparison.Ordinal)
            || storylet.Id.StartsWith("publicfacade.composed-return", StringComparison.Ordinal)
            // D-424 (session d87df4c5 step 13): the watcher's own rendered return is also a return beat. Without this
            // the returning husband missed the D-378 80-180-word recall private and the finish/residue memory directives;
            // the cover (since removed) had been carrying a thin recap instead.
            || storylet.Id.StartsWith("conceal.watcher.return", StringComparison.Ordinal);

    /// <summary>D-532: a finish move whose landing is her mouth on him.</summary>
    private static bool IsMouthLanding(string moveKey)
        => string.Equals(moveKey, "In Mouth Swallow", StringComparison.Ordinal)
            || string.Equals(moveKey, "In Mouth No Swallow", StringComparison.Ordinal);

    /// <summary>
    /// D-532: the open act is already her mouth on him (5b) or both mouths are busy (6a), so a mouth landing needs no
    /// cross-family transition - the landing is the same mouth, or already staged.
    /// </summary>
    private static bool IsHerMouthOnHimAct(string? openActCode)
        => string.Equals(openActCode, "5b", StringComparison.Ordinal)
            || string.Equals(openActCode, "6a", StringComparison.Ordinal);

    /// <summary>
    /// D-532: a finish or resolve beat (the finish family's tags). These carry no rung code, so ActFrames.Select returns
    /// null and the watch frame never composes; the watcher position is appended on them by id instead.
    /// </summary>
    private static bool IsFinishOrResolveBeat(StoryletEntry storylet)
    {
        foreach (var tag in storylet.Payload.Tags)
        {
            if (tag.StartsWith("finish", StringComparison.Ordinal)
                || tag.StartsWith("content:finish", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// D-322 (operator: "the return is now different, the husband knows what she was doing he saw it"). The husband's
    /// clause on the return: the ordinary surface, performed, with what he saw held behind his teeth.
    /// </summary>
    public const string HusbandKnowsReturnClause =
        "He knows what she was doing â€” he saw her do it â€” and he gives her the ordinary surface: the weather, the drive, "
        + "the drinks, the game. She does not know he knows, so every ordinary line is a performance, and his private "
        + "names what he saw and what he is not saying.";

    /// <summary>D-630: her own prompt's half of a composure check that landed.</summary>
    public const string WifeComposesPrivateClause =
        "The private thought may name what she is covering; the surface does not.";

    /// <summary>
    /// D-325 (2026-12-13): what a husband who knows is carrying into any beat of his. The state decides the words; the
    /// scene carries this clause only when the knowledge is Open (D-630).
    /// </summary>
    public static string HusbandKnowledgeClause(KnowledgeState knowledge)
        => knowledge switch
        {
            KnowledgeState.Secret =>
                "He knows what she has been doing: he watched it tonight, and she does not know he knows. He shows her "
                + "the ordinary surface, and what he saw lives in his private â€” never in the room's words.",
            KnowledgeState.Mutual =>
                "Both of them know and both are pretending: neither says it, and the ordinary surface between them is a "
                + "joint performance he can see her keeping up.",
            KnowledgeState.Open =>
                "It is acknowledged between them: the pretending is over, and he may name what she did â€” the beat's own "
                + "contract says how far that goes.",
            _ => string.Empty,
        };

    /// <summary>
    /// D-325 (operator: "he should have full memory of what he saw each act"): the act-by-act list the journal recorded while
    /// he watched. It is what makes his private, his return and his confrontation specific instead of a vague "he knows".
    /// </summary>
    public static string HusbandWatchedActsClause(IReadOnlyList<string> watchedActs)
        => "What he has already watched tonight, act by act, and remembers: "
            + string.Join("; ", watchedActs)
            + ". His private may name them. The room does not.";

    /// <summary>
    /// D-378 (session a0ea005b step 16): the return private must not compress the night into "something happened". The
    /// husband recalls the whole watched encounter, with the finish and its resolve in front: the finish, the place,
    /// what she did with the residue and the last moments before she came back.
    /// </summary>
    public const string HusbandReturnRecallClause =
        "Recall the whole of what he watched tonight and put the finish and its resolve in front: the acts, the finish, "
        + "where it landed, what she did with it, and the last thing he saw before he left the dark. Do not leave the "
        + "finish and the residue as a vague gap. His private may name exactly what he saw; the room may not.";

    /// <summary>
    /// D-378: the perform-the-surface half. The husband MUST know and MUST pretend. Any accidental-discovery wording
    /// ("walked in on something he was not meant to see") is treated as the same defect as never having watched.
    /// </summary>
    public const string HusbandReturnPretenceClause =
        "He knows; he is pretending not to know. Every ordinary line is a deliberate performance of the man who has "
        + "been here all along. His private must show him choosing that lie, holding down what he saw and keeping it "
        + "off his face and out of his voice. Do not write him as surprised, suspicious, or accidentally discovering "
        + "something; he already knows, and he is hiding it.";

    /// <summary>
    /// D-378 / D-527: role-specific, factual finish/resolve detail. One journal supplies both privates, so they cannot
    /// disagree on where each man finished and what she did with it. In a shared encounter with multiple finishers,
    /// every man's finish is named distinctly so the writer never merges two men into one body.
    /// </summary>
    public static string HusbandFinishMemoryClause(FinishMemory finish)
    {
        ArgumentNullException.ThrowIfNull(finish);
        if (finish.AdditionalFinishes is { Count: > 0 } additional)
        {
            var all = CollectAllFinishes(finish, additional);
            var descriptions = all.Select(entry =>
                $"{RequireFinisherName(entry)} finished {entry.Place}, during {entry.Act}, and then {ResolvedDetail(entry.ResolvedHow)}");
            return $"The finishes he watched (distinct men — keep each man's finish separate and never merge them into one body): "
                + $"{string.Join("; ", descriptions)}. "
                + "Recall every man's exact landing and what followed before he left the dark; do not merge the men into one "
                + "body or replace those landings with a vague memory of sex.";
        }

        var subject = "he";
        if (!string.IsNullOrWhiteSpace(finish.FinisherName))
        {
            subject = finish.FinisherName;
        }

        return $"The finish he watched: {subject} finished {finish.Place}, during {finish.Act}, and then {ResolvedDetail(finish.ResolvedHow)}. "
            + "Recall that exact landing and what followed before he left the dark; do not replace it with a vague memory "
            + "of sex or with a different finish.";
    }

    /// <summary>
    /// D-378 / D-527: the wife's private carries the body consequence she brings back, not just "a ghost". In a shared
    /// encounter with multiple finishers, every man's landing and residue is named distinctly.
    /// </summary>
    public static string WifeReturnResidueClause(FinishMemory finish)
    {
        ArgumentNullException.ThrowIfNull(finish);
        if (finish.AdditionalFinishes is { Count: > 0 } additional)
        {
            var all = CollectAllFinishes(finish, additional);
            var descriptions = all.Select(entry =>
                $"{RequireFinisherName(entry)} finished {entry.Place}, and {ResolvedDetail(entry.ResolvedHow)}");
            return $"Carry the physical finishes back into the ordinary room (distinct men — keep each man's residue separate and never merge them into one body): "
                + $"{string.Join("; ", descriptions)}. "
                + "Her private names each man's residue in the correct place on/in her body, what she did to keep or deal with "
                + "each one, and how she hides those physical facts while she talks and smiles. Do not merge the men into one "
                + "body or write any finish as gone, absent, or only an emotion.";
        }

        var subject = "he";
        if (!string.IsNullOrWhiteSpace(finish.FinisherName))
        {
            subject = finish.FinisherName;
        }

        return $"Carry the physical finish back into the ordinary room: {subject} finished {finish.Place}, and {ResolvedDetail(finish.ResolvedHow)}. "
            + "Her private names that residue in the correct place on/in her body, what she did to keep it or deal with it, "
            + "and how she hides the physical fact while she talks and smiles. Do not write the finish as gone, absent, or "
            + "only an emotion.";
    }

    private static IReadOnlyList<FinishMemory> CollectAllFinishes(
        FinishMemory first,
        IReadOnlyList<FinishMemory> additional)
    {
        var all = new List<FinishMemory>(additional.Count + 1) { first };
        foreach (var entry in additional)
        {
            if (entry is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    "FinishMemory.AdditionalFinishes cannot contain a null entry.");
            }

            all.Add(entry);
        }

        return all;
    }

    private static string RequireFinisherName(FinishMemory entry)
    {
        if (string.IsNullOrWhiteSpace(entry.FinisherName))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Multi-finish FinishMemory for '{entry.Place}' ({entry.Act}) requires FinisherName so each man's "
                + "finish is named distinctly without merging men.");
        }

        return entry.FinisherName;
    }

    public static string ResolvedDetail(string? how)
        => how switch
        {
            "hold" => "she held it in, keeping the cum inside her",
            "leak" => "she let it run, so the cum leaked out of her",
            "clean" => "she cleaned the cum away",
            "leave" => "she left the cum where it landed",
            "wipe" => "she wiped the cum away",
            "swallow" => "she swallowed the cum",
            "eat" => "she cleaned the cum up with her mouth and fingers",
            "feed" => "she sucked the remaining cum from him",
            "show" => "she held the cum and showed it",
            null => "the residue is unresolved",
            _ => $"she dealt with it ({how})",
        };

    /// <summary>
    /// 2026-12-10 (session 6b17084d step 11): names the bound husband as the watcher before the contract's generic "he",
    /// so a present background guest cannot take the watch (the writer gave it to Marcus and sent Ken to the hall).
    /// </summary>
    private static string HusbandWatcherClause(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return $"{husband} is the watcher: he is the husband and he is the one who gets himself out of their sight and "
            + $"watches them. A background guest already in the room stays where he is and does not take {husband}'s watch.";
    }

    /// <summary>The absence half of <see cref="HusbandWatcherClause"/>: no background guest stands in as the watcher.</summary>
    private static string HusbandWatcherSubstitutionProhibition(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return $"a background guest taking {husband}'s watch, standing in as the watcher, or being the one who hides "
            + "and watches";
    }

    /// <summary>
    /// D-621 R3 (2026-12-31/2027-01-01, sessions `5ab5552d`/`3018b7e7`): the place anchor for a beat whose own
    /// <c>withdraw()</c> moves an agent out. It replaces the generic <see cref="ScenePlaceClause"/> stay-put form, which
    /// would tell the writer not to move anyone out of the very place the beat withdraws someone from.
    /// </summary>
    public static string SceneWithdrawalPlaceClause(string label, string departingName)
        => $"This beat opens in {label}: {departingName} leaves {label} during the beat so the others are left there without him; "
            + "nobody else relocates out of it.";

    private static string HusbandFacilitatorClause(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return $"{husband} is the husband who makes the facilitating move and leaves: he excuses himself and withdraws "
            + "so the wife and the other man are left together without him.";
    }

    private static string HusbandFacilitatorSubstitutionProhibition(ContractRequest request)
    {
        var husband = NameOf(request, DramaRoles.Husband);
        return $"the other man or any background guest making or withdrawing in place of {husband}";
    }

    /// <summary>The storylet-id families whose subject is the other man.</summary>
    private static readonly string[] OtherManBeatPrefixes = ["ladder.", "fling.", "om.", "display.", "theme."];

    /// <summary>
    /// B13: the positive half of the single-other-man binding. It names him, says he is the one she is drawn to, and says
    /// everyone else in the room is background. Without this the writer is free to aim the beat at any present character, which
    /// is how a background guest came to receive a beat that was written for the bound man.
    /// </summary>
    private static string TheOtherManIsTheTargetClause(ContractRequest request)
    {
        var bound = DramaRoles.OtherBindings(request.Bindings);
        var names = string.Join(
            " and ",
            bound.Select(pair => NameOf(request, pair.Key)));
        // D (2026-12-10): a display whose husband side is DECIDED cannot call him "background - takes no part in it": on
        // the landed branch he sees the display, and the beat's own resolved outcome says so. The clause then defers the
        // husband's part to that outcome instead of forbidding it, and every other beat keeps the original sentence.
        var husbandPart = DeclaresHusbandPerception(request.Storylet)
            ? "except her husband, whose part in it is whatever this beat's own resolved outcome says: the beat's "
                + "Perception branch states what he registers of it, never the author's assumption."
            : "and takes no part in it.";
        return $"In this beat the other man is {names}, and he is who this beat is about: she is drawn to HIM, so her "
            + $"attention, her words and everything the beat stages are aimed at {names} and at nobody else. Anyone else in "
            + $"the room is background - present, not a party - {husbandPart}";
    }

    /// <summary>
    /// Whether the storylet DECIDES the husband's perception (a <c>Perception</c> check whose subject is the husband) â€”
    /// the D display rows. Read from the payload, never from an id, so any authored beat that decides a perception gets
    /// the same treatment.
    /// </summary>
    private static bool DeclaresHusbandPerception(StoryletEntry storylet)
        => storylet.Payload.Checks.Any(check =>
            check.Class == OutcomeClass.Perception
            && string.Equals(check.SubjectRole, DramaRoles.Husband, StringComparison.Ordinal));

    /// <summary>
    /// B13: the forbidden half. A background guest receiving her attention, or another man taking the bound man's part, is the
    /// defect this addresses - it is an ABSENCE, so it belongs on the must-not channel.
    /// </summary>
    public const string OtherManImpersonationProhibition =
        "her attention or the beat's move given to someone other than the other man (a background guest, a bystander, or "
        + "another man taking his part)";

    /// <summary>
    /// COHESION STAGE 1, defect 2: the positive half of the humiliation binding. It names all three by display name and
    /// states which man the humiliation belongs to, so the writer cannot hand the humiliation to the other man while the
    /// husband takes the lover's part. The clause is a scene event ("the three are in the room together when this
    /// begins") because selection now requires all three co-present, and the beat may still send the husband out as its
    /// own action.
    /// <para>
    /// CUCKOLD COMPLETE (2026-11-23): theme 7 has two shapes the room-of-three sentence would falsify, and the clause now
    /// follows the act's own declared state instead of overriding it:
    /// <list type="bullet">
    /// <item><b>the structural exclusion</b> (<c>humiliate.wait-in-the-hall</c>, <c>humiliate.listen-at-the-door</c>): the
    /// act writes <c>excluded{how: 'hall'|'door'}</c> and its gate requires the husband present and NOT in the couple's
    /// room, so the clause must keep him outside;</item>
    /// <item><b>the told-after forms</b> (<c>humiliate.tell-him</c>, <c>humiliate.told-blind</c>): the act binds only the
    /// couple, so naming a third person would invent a witness the beat does not have.</item>
    /// </list>
    /// The two shapes are read off the act's own payload â€” the bound roles and the declared exclusion â€” not from a
    /// second tag table, so a future act of either shape cannot ship with the wrong clause.
    /// </para>
    /// </summary>
    private static string HumiliationBindingClause(ContractRequest request)
    {
        var wife = NameOf(request, "wife");
        var husband = NameOf(request, "husband");
        var other = NameOf(request, "other");
        var payload = request.Storylet.Payload;

        if (!payload.Roles.Any(role => string.Equals(role.Name, "other", StringComparison.Ordinal)))
        {
            return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
                + $"and acts, and {husband} is the one it is done to. The beat is the two of them â€” only {wife} and "
                + $"{husband} have positions in it â€” so the telling is between the two of them and the room is theirs.";
        }

        if (ExclusionPlace(payload) is { } place)
        {
            return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
                + $"and acts, {husband} is the one it is done to, and {other} is in the room with {wife}. {husband} is "
                + $"NOT in the room: he is {place} â€” present and kept out of it â€” and the beat must not put him inside "
                + "the room or give him a view of it.";
        }

        return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
            + $"and acts, {husband} is the one it is done to, and {other} is in the room and does not act. The three of "
            + "them are together in this room when the beat begins.";
    }

    /// <summary>
    /// The place the act keeps the husband in, read from the act's own <c>excluded</c> declaration: <c>hall</c> and
    /// <c>door</c> are the two where the room-of-three sentence would be false. <c>no-touch</c> and <c>dismissed</c> are
    /// exclusions INSIDE the room (his hands, then his presence), so those keep the room-of-three clause.
    /// </summary>
    private static string? ExclusionPlace(Storylet payload)
    {
        foreach (var effect in payload.Effects)
        {
            if (!effect.Contains("fact('excluded'", StringComparison.Ordinal))
            {
                continue;
            }

            if (effect.Contains("how: 'hall'", StringComparison.Ordinal))
            {
                return "waiting in the hall, on the other side of the door";
            }

            if (effect.Contains("how: 'door'", StringComparison.Ordinal))
            {
                return "on the far side of the door, listening";
            }
        }

        return null;
    }

    /// <summary>
    /// COHESION STAGE 1, defect 2: the forbidden half. It names the exact mis-staging the measured beat produced â€” the
    /// other man taking the humiliation (waiting outside, being sent out, being made to thank her) while the husband is
    /// the one in the room with her. It is a must-not because it describes an absence; the deterministic reconciler's
    /// planned-pair rule is the second, fact-side catch (an extracted humiliation on the wrong pair contradicts the plan).
    /// <para>
    /// CUCKOLD COMPLETE (2026-11-23): the told-after forms bind no other man, so their prohibition names no one who is not
    /// in the beat; the clause instead says whose the humiliation is and that nobody else is present to take it.
    /// </para>
    /// </summary>
    private static string HumiliationBindingProhibition(ContractRequest request)
    {
        var husband = NameOf(request, "husband");
        var payload = request.Storylet.Payload;
        if (!payload.Roles.Any(role => string.Equals(role.Name, "other", StringComparison.Ordinal)))
        {
            return $"the humiliation belongs to {husband} alone: nobody else in this beat is degraded, and no third "
                + "person is present to be made to wait, sent out or made to thank her.";
        }

        var other = NameOf(request, "other");
        return $"{other} is never the one humiliated, made to wait outside, sent out of the room, or made to thank her; "
            + $"the humiliation belongs to {husband} alone.";
    }

    /// <summary>
    /// The must-include clause for a character the beat's declared movement brings into the scene. It names the arrival
    /// as staged action ("comes to her", "walks in") rather than a state ("is in the room"), because the movement is
    /// committed with the beat and the reader must see it happen rather than infer a teleport.
    /// </summary>
    /// <summary>
    /// B2 (2026-11-28): whether this act tells the reader the character does NOT move. A "stays" beat and an arrival clause
    /// inside one contract contradict each other, and the writer obeys the arrival - measured at beat 6 of the audit night,
    /// where a stay-in-the-conversation act carried both and the prose staged an arrival.
    /// </summary>
    private static bool SaysStaysPut(StoryletContract contract)
    {
        foreach (var clause in contract.MustInclude)
        {
            if (clause.Contains("stays", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("not moving", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("does not move", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("stays put", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string ArrivalClause(string name, bool alreadyInTheHouse)
        // B2 (2026-11-28, session 4b579265): the clause used to say the bare word "arrives", and the writer rendered it as a
        // PARTY arrival - "Ken stood at the mouth of the living room with his bag still in his hand, the front door not yet
        // shut behind him" - an hour after the prologue had already staged exactly that. It now says which kind of arrival it
        // is and never uses the word, which is what the writer read as "arriving at the party".
        => alreadyInTheHouse
            ? $"{name} comes to where the others are from elsewhere in the house during the beat: show the walk and the "
                + $"moment of arriving there, not {name} already in place, and not {name} coming to the house again - they "
                + "are already here. The arrival may be a doorway, a turn, or a step out into the garden; the beat's own "
                + "place is the destination, not necessarily a room."
            : $"{name} comes into this scene during the beat: show the approach and the moment of entering, not {name} "
                + "already in place.";

    /// <summary>
    /// The must-include clause for a character a RELOCATING beat takes somewhere else (a storylet that declares
    /// <c>relocation</c>, added 2026-11-19). It names the destination and asks for the leaving as well as the arrival,
    /// because the relocation is a decision and a walk: a scene that opens with the pair already alone in another room
    /// has skipped the only part of the beat that shows the escalation choosing privacy.
    /// <para>
    /// 2026-12-08 (session a68df937 step 16): the origin is named as "where the previous page left them", not "where this
    /// beat started". The beat's own place IS the destination (the brief prints it), so "where this beat started" read as
    /// the destination and the writer opened the page already there â€” no leaving, no walk, no arrival.
    /// </para>
    /// </summary>
    private static string RelocationClause(string name, string? place)
    {
        var where = string.IsNullOrWhiteSpace(place) ? "somewhere private" : place;
        return $"{name} leaves where the previous page left them and goes to {where} during it: show the leaving, the walk "
            + $"and the moment of arriving there, not a cut to a new place.";
    }

    /// <summary>
    /// GROUP SCENES (2026-11-23): everything the three-principal contract needs, computed once per beat.
    /// <see cref="ParticipantAgentIds"/> is the journaled "who was in the room", <see cref="GroupClause"/> names them,
    /// <see cref="PairClauses"/> names every pair the beat's own intimacy-steps stage, and
    /// <see cref="ParticipantBoundaries"/> states each participant's limits.
    /// </summary>
    private sealed record GroupContract(
        IReadOnlyList<string> ParticipantAgentIds,
        string GroupClause,
        IReadOnlyList<string> PairClauses,
        IReadOnlyList<string> ParticipantBoundaries);

    /// <summary>
    /// Builds the group contract for a <c>groupScene</c> beat, or null for an ordinary beat.
    /// <para>
    /// <b>Participants.</b> The declared roles, in declaration order, resolved through the plan's bindings. A declared
    /// participant role the plan did not bind is a configuration failure, never a silently missing person: a beat that
    /// says three people are in the room and binds two would render a scene the contract cannot describe.
    /// </para>
    /// <para>
    /// <b>Pairs.</b> One clause per participant pair the beat's own <c>intimacy-step</c> effects name (see
    /// <see cref="GroupSceneRules.Pairs"/>). A group beat that stages no pair contact (a beat about watching, a beat
    /// about deciding) gets no pair clauses â€” the absence is a declaration, not a gap.
    /// </para>
    /// <para>
    /// <b>Participant boundaries.</b> The step's applicable rules (<see cref="ContractRequest.BoundaryRuleIds"/>, whose
    /// payloads arrive in <see cref="ContractRequest.BoundaryRules"/>) are projected for each participant by sex: a rule
    /// with <c>sex: same</c> binds a male participant only when another male participant is in the room (it forbids what
    /// he may do with the other man) and never binds the wife; <c>sex: opposite</c> binds every participant when both
    /// sexes are present; a rule without a sex constraint binds everyone. A participant with no projected rule gets an
    /// explicit "no separate limit" line, because silence would read as "not checked".
    /// </para>
    /// </summary>
    private static GroupContract? GroupClauses(ContractRequest request, Storylet storylet)
    {
        if (!GroupSceneRules.IsDeclared(storylet))
        {
            return null;
        }

        var participantRoles = GroupSceneRules.Participants(storylet);
        var agentIds = new List<string>(participantRoles.Count);
        var names = new List<string>(participantRoles.Count);
        var sexes = new List<bool?>(participantRoles.Count);
        foreach (var participant in participantRoles)
        {
            if (!request.Bindings.TryGetValue(participant, out var agentId))
            {
                throw ConfigError(
                    $"Kind='Storylet', EntryId='{request.Storylet.Id}': group participant role '{participant}' is not "
                    + "bound; a group scene must bind every participant it names.");
            }

            agentIds.Add(agentId);
            names.Add(NameOf(request, participant));
            sexes.Add(BoundarySexes.OfRole(participant));
        }

        var joined = JoinNames(names);
        var groupClause =
            $"In this beat the room holds {joined} together: every one of them is present in it, each takes his or her own "
            + "part in what happens, and none of them is a bystander or an observer.";

        var pairClauses = new List<string>();
        foreach (var (first, second) in GroupSceneRules.Pairs(storylet))
        {
            pairClauses.Add(
                $"In this beat {NameOf(request, first)} and {NameOf(request, second)} are a pair: the position they take and "
                + "the act between them belong to the two of them, and what one of them does with the other is not done "
                + "with, or given to, the third person in the room.");
        }

        var boundaryLines = new List<string>(participantRoles.Count);
        for (var index = 0; index < participantRoles.Count; index++)
        {
            var clauses = new List<string>();
            foreach (var ruleId in request.BoundaryRuleIds)
            {
                if (FindBoundaryPayload(request, ruleId) is not { } rule)
                {
                    continue;
                }

                if (!BindsParticipant(rule.Payload, sexes[index], sexes))
                {
                    continue;
                }

                var clause = rule.Payload.Clause;
                AddDistinct(clauses, string.IsNullOrWhiteSpace(clause) ? ruleId : clause);
            }

            boundaryLines.Add(
                clauses.Count == 0
                    ? $"{names[index]}: no separate hard limit of their own beyond the ones stated above."
                    : $"{names[index]}: {string.Join("; ", clauses)}.");
        }

        return new GroupContract(agentIds, groupClause, pairClauses, boundaryLines);
    }

    /// <summary>The applicable rule's payload, when the caller supplied it (a fixture may not).</summary>
    private static BoundaryRuleEntry? FindBoundaryPayload(ContractRequest request, string ruleId)
    {
        if (request.BoundaryRules is not { Count: > 0 } rules)
        {
            return null;
        }

        foreach (var rule in rules)
        {
            if (string.Equals(rule.Id, ruleId, StringComparison.Ordinal))
            {
                return rule;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a rule constrains <paramref name="participant"/>'s own conduct in this room. A same-sex rule binds a man
    /// only when another man is in the room (there is nobody of his own sex for the wife to be constrained towards); a
    /// pair-agnostic rule binds everyone. `sex: opposite` binds every participant as soon as both sexes are present.
    /// </summary>
    private static bool BindsParticipant(BoundaryRule rule, bool? participantMale, IReadOnlyList<bool?> sexes)
    {
        var sameSex = string.Equals(rule.Sex, BoundaryRule.SameSex, StringComparison.OrdinalIgnoreCase);
        var oppositeSex = string.Equals(rule.Sex, BoundaryRule.OppositeSex, StringComparison.OrdinalIgnoreCase);
        if (!sameSex && !oppositeSex)
        {
            return true;
        }

        if (participantMale is not { } male)
        {
            // An unknown sex can be half of neither a same-sex nor an opposite-sex contact: the rule cannot bind a person
            // the session cannot place. The verifier's matcher takes the same position.
            return false;
        }

        var sameOthers = false;
        var oppositeOthers = false;
        foreach (var other in sexes)
        {
            if (other is not { } otherMale)
            {
                continue;
            }

            if (otherMale == male)
            {
                sameOthers = true;
            }
            else
            {
                oppositeOthers = true;
            }
        }

        return sameSex ? sameOthers : oppositeOthers;
    }

    /// <summary>"A", "A and B", "A, B and C" â€” one place, so the group clause and the tests read the same names.</summary>
    private static string JoinNames(IReadOnlyList<string> names)
    {
        if (names.Count == 1)
        {
            return names[0];
        }

        if (names.Count == 2)
        {
            return names[0] + " and " + names[1];
        }

        return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
    }

    private static string NameOf(ContractRequest request, string roleOrAgentId)
    {
        if (request.Bindings.TryGetValue(roleOrAgentId, out var agentId))
        {
            if (request.AgentDisplayNames is not null
                && request.AgentDisplayNames.TryGetValue(agentId, out var name)
                && !string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return agentId;
        }

        if (request.AgentDisplayNames is not null
            && request.AgentDisplayNames.TryGetValue(roleOrAgentId, out var direct)
            && !string.IsNullOrWhiteSpace(direct))
        {
            return direct;
        }

        return roleOrAgentId;
    }

    private sealed record BranchFact(string FactType, string? Subject, string? Other);

    private sealed record BranchDecision(
        IReadOnlyList<string> Clauses,
        IReadOnlyList<string> PlayableClauses,
        IReadOnlySet<string> FactTypes,
        string? ContractAction);

    private static readonly Regex FactEffect = new(
        @"fact\(\s*'(?<fact>[^']+)'\s*,\s*\{(?<args>[^{}]*)\}",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex FactArgument = new(
        @"(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*:\s*(?<role>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>The Perception fact types a landing branch can commit, most specific first.</summary>
    private static readonly string[] KnowledgeFactTypes =
        ["hides-knows", "discovered", "suspected", "noticed", "evidence-found", "near-discovery"];

    /// <summary>
    /// The knowledge fact types that name the PERCEIVER as their first argument (<c>noticed{a, b}</c>: a perceives b).
    /// <c>hides-knows</c> is deliberately absent: its first argument is the one who knows and hides, and its second is
    /// who might notice.
    /// </summary>
    private static readonly HashSet<string> PerceiverFactTypes = new(StringComparer.Ordinal)
    {
        "noticed",
        "discovered",
        "suspected",
        "evidence-found",
        "near-discovery",
    };

    /// <summary>
    /// The verbs an authored action can open with when the action itself is perceiving. Used only to decide whether a
    /// Perception check's subject is the perceiver (a watching beat) or the actor whose behaviour might be noticed (the
    /// live <c>wife.keep-distance</c>). See <see cref="IsPerceptionAction"/>.
    /// </summary>
    private static readonly HashSet<string> PerceptionActionVerbs = new(StringComparer.Ordinal)
    {
        "watch", "notice", "observe", "see", "look", "listen", "hear",
        "spot", "study", "scan", "survey", "monitor", "spy", "peek", "glimpse", "eye", "check", "search",
    };

    private static readonly string[] DisclosureFactTypes =
        ["confessed", "told", "asked", "desire-spoken", "loyalty-reaffirmed"];

    /// <summary>
    /// An internal id as the words a reader would use: "tempo.steady" to "steady", "boundary.no-same-sex" to
    /// "no same sex". The model has no way to act on a dotted key; it can act on words.
    /// </summary>
    private static string Readable(string id, string prefix)
    {
        var tail = id.StartsWith(prefix, StringComparison.Ordinal) ? id[prefix.Length..] : id;
        return tail.Replace('-', ' ').Replace('_', ' ').Replace('.', ' ');
    }

    private static void AppendClauses(StringBuilder text, string label, IReadOnlyList<string> clauses)
    {
        if (clauses.Count == 0)
        {
            return;
        }

        text.Append(label).Append(": ").Append(string.Join(" | ", clauses)).AppendLine();
    }

    private static StoryletCheck FindDeclaredCheck(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                return declared;
            }
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    /// <summary>
    /// Whether any of the beat's decided checks took a non-landing branch. The continuation clause belongs to the beat's
    /// landed state; a refused crossing (including one decided for a position other than this one) must not be told to
    /// continue the act the plan refused. A beat with no checks (a finish, an always-landing rung) is never refused.
    /// </summary>
    private static bool AnyCheckRefused(ContractRequest request)
    {
        foreach (var check in request.Checks)
        {
            var declared = FindDeclaredCheck(request.Storylet, check);
            if (!string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static StoryletOutcome FindOutcome(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in declared.Outcomes)
            {
                if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            throw ConfigError(
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks.{check.CheckId}.outcomes': no branch '{check.OutcomeId}'.");
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    /// <summary>
    /// Shared scene-contract builder used by both the scene writer (<c>DramaStepOrchestrator.BuildScenePrompt</c>) and
    /// the verifier (<c>RepairLoop.BuildVerifierRequest</c>). Drops private-thought-only clauses and appends the
    /// resolved public <see cref="DisplayWitness"/> outcome clauses when a display witness is present.
    /// </summary>
    public static BeatContract SceneContractFor(StepPlan plan, WordRange sceneBand)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{plan.StepId}' has no position; the scene contract requires a planned position.");
        }

        return SceneContractFor(
            plan.Positions[0].Contract,
            sceneBand,
            plan.DisplayWitness,
            plan.HusbandWitness,
            plan.StoryletId);
    }

    public static BeatContract SceneContractFor(
        BeatContract positionContract,
        WordRange sceneBand,
        DisplayWitnessDecision? displayWitness = null,
        HusbandWitnessDecision? husbandWitness = null,
        string? storyletId = null)
    {
        ArgumentNullException.ThrowIfNull(positionContract);

        var mustInclude = positionContract.MustInclude
            .Where(clause => !IsPrivateThoughtClause(clause))
            .ToList();
        var mustNot = new List<string>(positionContract.MustNot);

        if (displayWitness is not null)
        {
            var (witnessInclude, witnessMustNot) = DisplayWitness.SceneClauses(displayWitness);
            foreach (var clause in witnessInclude)
            {
                AddDistinct(mustInclude, clause);
            }

            foreach (var clause in witnessMustNot)
            {
                AddDistinct(mustNot, clause);
            }
        }

        if (husbandWitness is not null)
        {
            var (witnessInclude, witnessMustNot) = HusbandWitness.SceneClauses(husbandWitness);
            foreach (var clause in witnessInclude)
            {
                AddDistinct(mustInclude, clause);
            }

            foreach (var clause in witnessMustNot)
            {
                AddDistinct(mustNot, clause);
            }
        }

        // D-621 Slice 2 (FollowGround): a watcher follow/trail never receives the destination as free knowledge.
        if (storyletId is not null
            && (storyletId.StartsWith("conceal.watcher.follow", StringComparison.Ordinal)
                || string.Equals(storyletId, StoryletSelector.WatcherTrailId, StringComparison.Ordinal)))
        {
            AddDistinct(
                mustInclude,
                "FollowGround: he knows where they went only from what he perceived (the observed departure cue, the "
                + "sound he followed, or the vantage he found); do not give him the destination by intuition.");
        }

        return positionContract with { MustInclude = mustInclude, MustNot = mustNot, WordTarget = sceneBand };
    }

    private static bool IsPrivateThoughtClause(string clause)
        => clause.StartsWith("Her private thought", StringComparison.OrdinalIgnoreCase)
            || clause.StartsWith("The duality is the beat", StringComparison.OrdinalIgnoreCase)
            // D-602 (session 9aed5daa step 14): the engine-injected finish-residue clause is the wife's private
            // naming ("The finish is recent and still on her ... her private thought names the act, the place, the
            // residue and the lie"). It must not reach the scene contract either, or the page writes the hidden
            // residue and her interiority into the shared prose and the verifier rejects it as privateInPublic.
            || clause.StartsWith("The finish is recent and still on her", StringComparison.OrdinalIgnoreCase)
            || clause.StartsWith("The finishes are recent and still on her", StringComparison.OrdinalIgnoreCase);

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
