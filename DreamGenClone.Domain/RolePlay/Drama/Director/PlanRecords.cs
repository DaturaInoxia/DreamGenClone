using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B-170 DATA-MODEL 5.2/5.5: the propensity of one resolved check, split so the <c>DramaCheckResolved</c> event can
/// report the terms (DATA-MODEL 13): the CEL value before any session scaling, the crossing scale that was applied
/// (<c>1</c> for non-crossing checks), and the effective propensity the draw compared against.
/// </summary>
public sealed record PropensityTerms(decimal Raw, decimal Scale, decimal Effective);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>ResolvedCheck</c>: one load-bearing check resolved from CEL state and a <c>checks</c>
/// draw. The chosen <see cref="OutcomeId"/> names a branch of the storylet's catalog check.
/// </summary>
public sealed record ResolvedCheck(
    string CheckId,
    OutcomeClass Class,
    string SubjectAgentId,
    PropensityTerms Propensity,
    decimal Draw,
    string OutcomeId);

/// <summary>
/// One noticing check (ARCHITECTURE-V2 section 11 item 4): whether <see cref="ObserverAgentId"/> noticed the covert
/// action. Draws come from the <c>noticing</c> stream.
/// </summary>
public sealed record ResolvedNoticing(
    string ActionId,
    string ObserverAgentId,
    decimal Propensity,
    decimal Draw,
    bool Noticed);

/// <summary>
/// ARCHITECTURE-V2 section 11.4/12.3: one check the plan resolved for the position whose contract this is. The branch the
/// check took is the decision the writer must express; <see cref="Lands"/> is true when the taken branch is the storylet's
/// first (the attempt succeeds) and false when it is the alternative (the attempt does not land). The render prompt states
/// this outcome explicitly and the contract's must-include clauses are the taken branch's clauses COMPOSED with the
/// beat's own action: the action is never dropped, and for a non-landing attempt it is issued in its qualified form
/// ("tries ... and is refused") rather than asserted as the success template said. <see cref="Clauses"/> is everything
/// the writer is told to render for this branch (the branch's own clauses plus the class-specific playable clause), so
/// the extraction request can describe what "realized" looks like without the extractor having to infer it from an
/// outcome id. <see cref="PlayableClauses"/> is only the class-specific clause: it is rendered as the resolved branch's
/// instruction and is deliberately not part of <see cref="BeatContract.MustInclude"/>, whose lexical term check would
/// otherwise reject a scene that depicts the act without repeating the clause's abstract vocabulary. A Perception
/// playable clause is composed (the actor's behaviour plus the non-noticing) so neither half can be dropped.
/// </summary>
public sealed record ContractOutcome(
    string CheckId,
    OutcomeClass Class,
    string OutcomeId,
    string? AlternativeOutcomeId,
    bool Lands,
    IReadOnlyList<string>? Clauses = null,
    IReadOnlyList<string>? PlayableClauses = null);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>BeatContract</c>: the one-render beat contract for one position — what the render must
/// include, must not include, where it stops, the tempo word band, the intensity ceiling, the covert actions the
/// position authors, the covert actions it noticed, the hard boundary ids its text must respect, and the resolved check
/// outcomes the position's render must express.
/// </summary>
public sealed record BeatContract(
    string AgentId,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    string StopCondition,
    string TempoId,
    int IntensityCeiling,
    WordRange WordTarget,
    IReadOnlyList<string> CovertActionIds,
    IReadOnlyList<string> NoticedActionIds,
    IReadOnlyList<string> BoundaryRuleIds,
    IReadOnlyList<ContractOutcome>? ResolvedOutcomes = null,
    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the must-not clauses a hard boundary states in CONCRETE WORDS, composed from the
    /// applicable rules' <c>clause</c> payloads ("any contact or kiss between two men; a man's mouth on another man's
    /// mouth or body"). They are a separate list from <see cref="MustNot"/>, not extra entries in it: the must-not lexical
    /// check treats a clause as present when EVERY content word appears, and a long boundary clause would then become a
    /// coincidental word-mirror. The boundary's enforceable check is its lexicon (the verifier's <c>boundaryHit</c>), so
    /// the clause is the writer's instruction and the lexicon is the verifier's test. Deduplicated in rule order.
    /// </summary>
    IReadOnlyList<string>? BoundaryClauses = null,
    /// <summary>
    /// GROUP SCENES (2026-11-23): the agent ids of the beat's participants IN THE ROOM, in the order the group clause
    /// names them (the wife first). Journaled with the contract, so "who was present in this beat" is plan data the
    /// director panel, the tests and the commit stage's <c>group-scene</c> fact all read from one answer. Null on every
    /// beat that is not a group beat, which keeps every pre-existing contract's shape.
    /// </summary>
    IReadOnlyList<string>? Participants = null,
    /// <summary>
    /// GROUP SCENES: one clause per participant PAIR the beat stages, derived from the act's own per-pair
    /// <c>intimacy-step</c> effects (<see cref="Catalog.Payloads.GroupSceneRules.Pairs"/>). Each states that the pair's
    /// act and position belong to the two of them, so a touch or a position staged for one pair is never transferred to
    /// the third participant. Null on a non-group beat.
    /// </summary>
    IReadOnlyList<string>? PairClauses = null,
    /// <summary>
    /// GROUP SCENES: one clause per participant naming the hard boundaries that bind THAT person (projected from the
    /// rules in force by the participant's sex — a same-sex rule binds the men as to each other and not the wife; a
    /// pair-agnostic rule binds everyone). A participant with no projected rule gets an explicit "no separate limit"
    /// line rather than silence, so "every participant's boundaries" is never an absent list. Kept apart from
    /// <see cref="BoundaryClauses"/> because the attribution is the point: the verifier's lexicon stays the single
    /// source of what is forbidden, and these lines say whose conduct each rule constrains.
    /// </summary>
    IReadOnlyList<string>? ParticipantBoundaries = null,
    /// <summary>
    /// D-316: this position's private-channel word target, when it differs from
    /// <see cref="Director.ContractBuilder.PrivateWordTarget"/> (the cast's 20-80). The appended watcher POV sets
    /// 40-160: his private is the reaction the whole feature exists for, so two sentences cannot hold it. Null means the
    /// global target, which keeps every other contract's shape.
    /// </summary>
    WordRange? PrivateWordTarget = null,
    /// <summary>
    /// D-319 (2026-12-13, operator: "the watcher prose needs to be longer, more explicit, have much more details on what
    /// he is seeing and hearing"): the covert-channel word target, when the position's covert is the reader's material
    /// rather than a hidden beat. The appended watcher POV sets 180-340: his <c>&lt;covert id="watch"&gt;</c> is his view
    /// of the act and it was coming back at 20-90 words. Null keeps the old shape — a cast position's covert is a hidden
    /// action, not a passage.
    /// </summary>
    WordRange? CovertWordTarget = null,
    /// <summary>
    /// D-378 (2026-12-14, session a0ea005b step 16): instructions that belong to THIS actor's private channel even when
    /// the shared scene's MustInclude directives are intentionally withheld by D-179. The returning husband's knowledge,
    /// watched-act memory and performed ignorance live here: they are his interior, not scene direction, and the writer
    /// must receive them or the private reads as if he never watched.
    /// </summary>
    IReadOnlyList<string>? PrivateDirectives = null,
    /// <summary>
    /// D-378: the sentence range for the private channel when the ordinary "at most two sentences" wording is wrong.
    /// Null keeps the cast default of 1-2. The return private uses 3-6 so the actor has room for memory and pretence
    /// without allowing a full scene in the private channel.
    /// </summary>
    WordRange? PrivateSentenceTarget = null);

/// <summary>
/// D-316: what a rendering position IS. <see cref="Scene"/> is every position the beat's own roles produce — the pair of
/// an act, the display's cast, the husband's own watcher beats. <see cref="WatcherPov"/> is the position the engine
/// appends for a concealed observer of someone else's act: it writes only a covert and a private segment, and — because
/// the operator's ruling is that the act is watcher-independent — it must never be counted as part of the scene's cast,
/// its word band or its dimension notes.
/// </summary>
/// <summary>
/// D-378 / D-527: the journal's terminal finish(es) in a form the return contracts can state without inventing detail.
/// <c>Place</c> is the finish-locations value (e.g. Creampie) and <c>Act</c> is the act family (e.g. penetrative).
/// <c>ResolvedHow</c> comes from the matching finish-resolved fact; null before resolve. <c>FinisherName</c> names the
/// man who finished, and <c>AdditionalFinishes</c> carries the remaining finishers of a shared multi-man encounter;
/// both trailing properties omit when null so existing serialized plans remain byte-compatible.
/// </summary>
public sealed record FinishMemory(
    string Place,
    string Act,
    int ClockMinute,
    string? ResolvedHow = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? FinisherName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<FinishMemory>? AdditionalFinishes = null);

/// <summary>
/// D-378: the fact a rendered watcher-return beat writes. Its presence is the marker that lets the wife's
/// finish-return reservation run. The release/move happens on this fact, never on the resolve alone.
/// </summary>
public static class WatcherReturnFacts
{
    public const string ReturnedFactType = "watcher-returned";
    public const string WatcherReturnTag = "content:watcher-return";
}

public enum PositionKind
{
    /// <summary>A position the beat's roles produce: it is part of the scene the reader sees.</summary>
    Scene,

    /// <summary>
    /// The open watcher the <c>watch</c> frame appends: he is visible in the room, so he counts as scene cast and in the
    /// scene's band exactly as before — but his own contract carries the "write it from his side" clauses, which a
    /// position prompt normally does not render.
    /// </summary>
    Watcher,

    /// <summary>The appended watcher POV: his covert view of the scene, and his private reaction. Not part of the scene.</summary>
    WatcherPov,
}

/// <summary>ARCHITECTURE-V2 section 9 <c>PositionPlan</c>: one rendering position (an engine agent or the operator).</summary>
/// <param name="Kind">
/// D-316: <see cref="PositionKind.Scene"/> unless this is the appended watcher POV. Journaled with the plan, so a replay,
/// the scene-side derivations and the transcript read one answer. A plan written before the field existed reads as
/// <see cref="PositionKind.Scene"/>, which is what every such plan is.
/// </param>
public sealed record PositionPlan(
    string AgentId,
    AgentControl Control,
    BeatContract Contract,
    PositionKind Kind = PositionKind.Scene);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>StepPlan</c>: everything stage 4 decides for one step. It is pure data; the
/// orchestrator assembles it from the world advance, the selection, the checks, the contracts, and the intensity rung.
/// <para>
/// <see cref="SceneLocationId"/> is the amended 2026-11-10 field (ARCHITECTURE-V2 section 16.1 rule 1): the place the beat
/// happens in, resolved once by selection (the storylet's declared <c>location</c>, else the initiator's place) and then
/// used by the scene prompt, the position prompts, the verifier, the close and the journal. It is deliberately part of
/// the plan and not re-derived at render time: the render-time derivation is how session <c>2922374f</c> described a
/// different room from the one the beat committed in.
/// </para>
/// <para>
/// <see cref="ArrivedAgentIds"/> is the other half of section 16.1 rule 3: the bound agents the beat's own declared
/// <c>move</c>/<c>move_to</c> effects bring into that place. The scene's cast includes them, and the movements commit with
/// the beat, so a gather beat is legal without teleporting anyone silently.
/// </para>
/// </summary>
public sealed record StepPlan(
    string StepId,
    int StepIndex,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    int StoryletVersion,
    string SceneLocationId,
    IReadOnlyList<string> ArrivedAgentIds,
    SortedDictionary<string, string> RoleBindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<PositionPlan> Positions,
    int Rung,
    string TempoId,
    IReadOnlyList<RngDraw> Draws,
    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN A.5): the scene brief the beat was written under. It is PLAN DATA — computed once, before
    /// the contract, and journaled with the plan — so a replay compares the brief instead of re-deriving a different one
    /// from a state that has moved. Null only for a plan built by a caller that predates the frame (tests, replay of an
    /// older journal), which is exactly what a serialized optional field can say.
    /// </summary>
    SceneBrief? Brief = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the beat's ignition journal — every eligible spark tested, its probability, roll,
    /// caught/not and the term that dominated, plus the theme that took a slot, the live themes' next stages and the
    /// expiries. Plan data: serialized with the step, so the director panel and the acceptance measurements read the same
    /// record the engine acted on.
    /// </summary>
    ThemeIgnitionReport? Ignition = null,
    /// <summary>
    /// FINISH-VARIATION (2026-11-21 night): the landing place the storylet's planned <c>finish</c> effect will record under
    /// this beat's state and bindings. The generated effect rotates the place across a scene's finishes, so the plan
    /// records the value it evaluated once, and the prose/fact note compares against the same value.
    /// </summary>
    string? FinishPlace = null,
    /// <summary>
    /// COHESION STAGE 1 (2026-11-22): true when an operator/harness PIN chose this beat rather than the weighted draw. The
    /// pin is an explicit override: it is never thread-excluded, and it does not become the scene's thread (its
    /// <c>thread-start</c>/<c>thread-continue</c> facts are not written). Plan data, so a prose retry re-commits the same
    /// decision; a plan journaled before this field existed reads as <c>false</c>, which is the drawn-beat default.
    /// </summary>
    bool Picked = false,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): every activity arena LIVE at the clock this beat was planned at, each
    /// with its expected roles and who is actually there (<see cref="ArenaReading"/>). It is the journal's per-beat answer
    /// to "what was available when", and it is what a report reads instead of recomputing the clock. Null for a plan
    /// written before the schedule existed (or a caller that assembles no arenas), which is the no-arena default.
    /// </summary>
    IReadOnlyList<ArenaReading>? Arenas = null,
    /// <summary>
    /// THE CHOOSER (STEP 11, TIME-AND-OCCASIONS §3.4-3.6): the verdict this beat's activity received and the four terms
    /// it was scored on (<see cref="World.ArenaCard"/>). It is PLAN DATA — the one record the transcript, <c>run.json</c>,
    /// the analyser and a replay read — so the score is never re-derived from a state that has moved. Null for a plan
    /// written before the chooser existed, and for a scenario that declares no schedule (the campground, a fixture):
    /// exactly the pre-chooser behaviour.
    /// </summary>
    ArenaChoice? ArenaChoice = null,
    /// <summary>
    /// THE CHOOSER'S EXPLICIT NO-DECISION RECORD (2026-11-24): why this beat carries no verdict. Every ordinary beat now
    /// has either <see cref="ArenaChoice"/> or this — no schedule, no arena open, or every live activity already skipped
    /// — so "arenaChoice is null" always has a named cause on the plan instead of being silent. Null on a beat the chooser
    /// was never asked about (the prologue, a closing, a plan written before this field).
    /// </summary>
    ArenaGap? ArenaGap = null,
    /// <summary>
    /// TIME-SYSTEM-DESIGN (D-006, Phase A): how long this beat took and WHY — the elapsed minutes, the band they were chosen
    /// inside, the source (<c>draw</c> today; <c>prose</c>/<c>midpoint</c>/<c>clamped</c> once the close's cue is read), any
    /// cue phrase, and a declared skip. Plan data, so the night board and a replay read the same record the engine acted on
    /// instead of re-deriving a duration from a storylet that may have changed version. Null only for a plan written before
    /// the record existed (and for the genesis row), which is exactly the no-record default.
    /// </summary>
    BeatTime? Time = null,
    /// <summary>
    /// D-123 (2026-11-28): THE RESOLVED STOP POINT of this beat (<c>stop-at-act</c> | <c>finish-in-act</c>), copied from the
    /// storylet when the plan is built. Plan data, so the verifier and the rung check honour the beat that was planned rather than
    /// inferring it from the prose. A plan written before the field existed (and the genesis row) reads as <c>stop-at-act</c>.
    /// </summary>
    string StopPoint = StoryletStopPoints.StopAtAct,
    /// <summary>
    /// D-142 (spec v2 §4/§5/§10.10): what the scene kind's ACT BUDGET did on this beat — the kind, the budget, the acts
    /// already landed, whether the budget was spent, whether an eligible finish was promoted and whether it was exempted
    /// from the escalation reservation. Plan data, so a replay and the analyser read the same decision the draw used.
    /// Null for a beat with no open scene or no budget (the prologue, a pinned beat, a pre-D-142 journal).
    /// </summary>
    BudgetPromotion? Budget = null,
    /// <summary>
    /// D-168 (2026-12-04, operator: "the proposals are not journaled - that needs to change"): the AGENT DIRECTOR's
    /// decision for this beat — every agent's proposal with its utility and urgency, the scheduler's pick, and the
    /// manager's verdict. Null on a beat the director did not decide (the market path, the prologue, a pre-D-168
    /// journal). Plan data, like the ignition and the brief, so the transcript and the panel read the decision the
    /// engine actually made instead of inferring it from the drawn storylet.
    /// </summary>
    AgentTurnJournal? AgentDirection = null,
    /// <summary>
    /// D-444 (2026-12-18): the thread classifier's decision for the pre-manager pool. The final pinned eligibility report
    /// skips the coherence passes, so it cannot show a candidate the thread excluded before the manager saw it. This is
    /// plan data, so the inspect page shows the kind and exclusion the manager actually received.
    /// </summary>
    ThreadSelectionReport? Thread = null,
    /// <summary>
    /// D-223 (2026-12-07): THE encounter identity this beat was selected in (<see cref="EncounterIdentity"/>): the pair's
    /// scene number, its open state, and the night's encounter epoch. Plan data, so the one-reaction round reads the
    /// encounter the beat belongs to instead of the BOUND pair's <c>brief.sceneNumber</c> (which is the husband-wife
    /// pair's number on a husband beat and the wife-other pair's on an act beat). Null only for a plan written before
    /// the identity existed (a replay of an old journal, a hand-built fixture, the headless path); the round treats such
    /// a beat as belonging to no round rather than guessing one.
    /// </summary>
    EncounterIdentity? Encounter = null,
    /// <summary>
    /// D-379/D-379B: the encounter frame this beat resolved for the encounter it may OPEN (the brief's
    /// <c>SceneOpens</c> beat). The per-kind packet's selected cell — one budget, one finish behavior — frozen here as
    /// plan data; the commit's boundary writes it as the sibling <c>encounter-frame</c> fact when it actually opens the
    /// scene, stamped with the scene number the boundary itself records. Null on a beat that cannot open an encounter
    /// (world beats never resolve a budget) and on plans written before D-379; a later route (S2) is a NEW frame fact,
    /// not a mutation of this one.
    /// </summary>
    EncounterFrame? EncounterFrame = null,
    /// <summary>
    /// D-379 S2: the private relocation policy this beat declares and whether the beat's own placement recorded it as
    /// applied. These two values are the committed route's plan record: the commit's boundary writes the successor
    /// <c>encounter-frame</c> from them (a committed route moves the pair and completes the frame's route once), and a
    /// replay reads the same decision the engine acted on. A suppressed or refused relocation carries false and writes
    /// nothing; a beat that declares no private policy carries null.
    /// </summary>
    string? RouteRelocation = null,
    bool RouteApplied = false,
    /// <summary>
    /// DISPLAY EXPOSURE Slice 1: the display's optional openly-nearby husband, resolved once at plan time. Null for a
    /// non-display beat and for a display where the husband is absent or hidden. Plan data: a retry renders and commits
    /// the same witness decision, and the panel can show it without re-deriving a state that has moved.
    /// </summary>
    DisplayWitnessDecision? DisplayWitness = null,
    /// <summary>
    /// D-621 Slice 1: the plan-time public-surface husband witness on ordinary wife–other beats (courtship, banter,
    /// approach, cover-take, departure). Null on display rows (owned by <see cref="DisplayWitness"/>), covered acts,
    /// husband-initiated beats, and where the husband is absent or concealed. Plan data: retry and replay reuse it.
    /// </summary>
    HusbandWitnessDecision? HusbandWitness = null,
    /// <summary>
    /// D-413 (session beb2e274 steps 10-11): the staging position this beat chose when it is a physical act. The plan is
    /// the committed act's position record, so a following finish can continue the open act's staging instead of the
    /// writer resetting the pair to another position. Null for a non-act or a plan written before the field existed.
    /// </summary>
    string? StagingPosition = null,
    /// <summary>
    /// D-437 (§0 ruling 5): the per-actor speech modes this beat drew for the encounter it may OPEN — the seeded
    /// baselines, journaled by the commit's boundary beside the <c>scene-open</c> as <c>speech-mode</c> facts. Plan data
    /// like the frame, so a retry renders the opening beat with the same modes it will commit. Null on a beat that
    /// opens no encounter and on plans written before D-437.
    /// </summary>
    IReadOnlyList<SpeechMode>? SpeechModes = null,
    /// <summary>
    /// D-446 (operator ruling, 2026-12-18): the engine-side target response to an advance beat (initiator, target,
    /// kind, verdict, willingness, clauses/effects). Plan data, so a retry re-commits the same answer and the inspect
    /// panel shows the advance path instead of inferring it from prose. Null on every non-advance beat.
    /// </summary>
    AdvanceResponseDecision? AdvanceResponse = null,
    /// <summary>
    /// D-527 Phase 2: the durable v2 encounter key this beat commits against. A newly opening beat carries the key it
    /// will open; an in-encounter beat carries the key read from the committed open fact. Null only for a v1 replay or
    /// legacy hand-built plan; scene-number readers are compatibility-only for those records.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    EncounterId? EncounterId = null,
    /// <summary>
    /// Scenario-authored maximum other-man capacity used by commit-time encounter validation. Null only on v1 replay
    /// plans that predate durable encounter validation; a v2 plan must carry the configured value.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MaxOtherMen = null,
    /// <summary>
    /// Policy-resolved successor frames, in membership-fact order, keyed by durable encounter id. The boundary stamps
    /// one revision per committed membership change; these are plan data so retries cannot re-resolve policy.
    /// </summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, IReadOnlyList<EncounterFrame>>? MaterialChangeFrames = null,
    /// <summary>D-527: the authored advance-response deferral interval carried with the plan that may commit it.</summary>
    int? AdvanceDeferralMinutes = null,
    /// <summary>D-592: plan-time observation grounding for <c>discovery.someone-notices*</c>.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    DiscoveryGround? DiscoveryGround = null);

/// <summary>D-168: one agent's proposal as the journal records it.</summary>
public sealed record AgentProposalRecord(
    string AgentId,
    string Goal,
    string StoryletId,
    decimal Utility,
    decimal Urgency);

/// <summary>
/// D-178 (2026-12-04, operator: "record blocked candidates"): one candidate the manager removed BEFORE the proposal,
/// with the hard condition it failed. Recording it is what tells "no eligible candidate" apart from "the manager
/// blocked every one".
/// </summary>
public sealed record AgentBlockedRecord(string AgentId, string StoryletId, string Condition);

/// <summary>D-168: the director's whole decision for one beat.</summary>
public sealed record AgentTurnJournal(
    IReadOnlyList<AgentProposalRecord> Proposals,
    string? ChosenAgentId,
    string? ChosenStoryletId,
    bool? ManagerAllowed,
    string? ManagerFailedCondition,
    string? Note = null,
    IReadOnlyList<AgentBlockedRecord>? Blocked = null,
    EncounterIntent? Intent = null,
    IReadOnlyList<string>? Unmet = null,
    bool? IntentMatch = null,
    /// <summary>
    /// D-223 (2026-12-07): the agents who had ALREADY acted in the current round when the scheduler chose this beat (the
    /// set it excluded). Journaled so the inspector can answer "why did the same agent play again?" from the record.
    /// </summary>
    IReadOnlyList<string>? RoundActed = null,
    /// <summary>
    /// D-508: the selected pair's display-answer state at this beat. Persisted so an inspector can read why contact was
    /// withheld without re-running selection against the current pack/state.
    /// </summary>
    DisplayResponseSnapshot? DisplayResponse = null,
    DisplayResponseMap? DisplayResponses = null);

/// <summary>
/// B-170 DATA-MODEL section 8 <c>EligibilityReport.candidates</c>: one gathered candidate with every salience term and
/// the names of the predicates it failed (empty when eligible). <see cref="Salience"/> is exactly the product of
/// ARCHITECTURE-V2 section 11.2's live terms — intention strength x interest x envelope fit x tendency bias (the optional
/// outline bias is absent, section 11.13) — with no sixth term.
/// </summary>
public sealed record EligibilityCandidate(
    string StoryletId,
    IReadOnlyDictionary<string, string> Bindings,
    bool Eligible,
    IReadOnlyList<string> Failed,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience,
    /// <summary>
    /// WHY (2026-11-29, operator: "I still do not know which of the four failed"): the FALSE top-level conjuncts of the
    /// storylet's precondition, in authored order, when <see cref="Failed"/> carries <c>preconditions</c>. Empty for every
    /// other candidate. This is what makes "the finish was refused" say WHICH gate refused — the readiness arithmetic, the
    /// unobservable place, the missing act code — instead of the bare predicate name.
    /// </summary>
    IReadOnlyList<string> FailedClauses)
{
    public bool ServesRouteForBlockedAct { get; init; }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the multiplier a live activity arena added to this candidate's
    /// interest (<see cref="World.ArenaSchedule.BiasAt"/>): <c>1</c> when the candidate's place is not a live arena with
    /// its expected roles in it, in which case <see cref="Interest"/> is the authored value unchanged. It is journaled
    /// separately so a sweep can tell "the pool was flat" from "the schedule promoted this place".
    /// </summary>
    public decimal ArenaBias { get; init; } = 1m;

    /// <summary>
    /// D-555 (2026-12-25): the crossing utility multiplier <see cref="CrossingUtility.MultiplierFor"/> applied to this
    /// candidate's interest for a crossed pair (1 for everything not in the named sets and for an uncrossed pair). It is
    /// journaled separately, like <see cref="ArenaBias"/>, so a sweep can tell the flat pool from the crossing shift.
    /// <see cref="StoryletSelector"/> scales the interest/salience with it; the live agent utility
    /// (<see cref="AgentPolicy.Propose"/>) multiplies the same value onto the candidate so the D-283 shift reaches the
    /// agent pick (D-555). Acts stay in no set, so the multiplier is 1 for them.
    /// </summary>
    public decimal CrossingBias { get; init; } = 1m;
}

/// <summary>
/// B-170 DATA-MODEL section 8 <c>EligibilityReport</c>: every candidate that was gathered, whether it was eligible, and
/// the storylet that was drawn (<c>null</c> when none was). It is journaled as <c>DramaSteps.EligibilityJson</c>.
/// </summary>
public sealed record EligibilityReport(IReadOnlyList<EligibilityCandidate> Candidates, string? Drawn);

/// <summary>
/// The cooldown keys the engine writes and reads (DATA-MODEL 3.2 <c>Storylet.cooldown.scope</c>). Effects may write
/// their own keys with the <c>cooldown()</c> effect; the keys below are the ones a storylet's declared cooldown uses,
/// so the commit that plays a storylet and the selection that filters on it always agree.
/// </summary>
public static class CooldownKeys
{
    public static string Storylet(string storyletId) => $"storylet:{storyletId}";

    public static string Binding(string storyletId, string agentId) => $"binding:{storyletId}:{agentId}";

    public static string Tag(string tag) => $"tag:{tag}";

    /// <summary>The keys one storylet's declared cooldown covers, in deterministic order.</summary>
    public static IReadOnlyList<string> For(StoryletCooldown cooldown, string storyletId, string? initiatorAgentId)
    {
        ArgumentNullException.ThrowIfNull(cooldown);

        switch (cooldown.Scope)
        {
            case StoryletScope:
                return [Storylet(storyletId)];

            case BindingScope:
                if (initiatorAgentId is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='Storylet', EntryId='{storyletId}' field 'cooldown.scope': a Binding-scoped cooldown needs a character initiator, not World.");
                }

                return [Binding(storyletId, initiatorAgentId)];

            case TagScope tag:
                return [Tag(tag.Tag)];

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='Storylet', EntryId='{storyletId}' field 'cooldown.scope': unknown scope '{cooldown.Scope.GetType().Name}'.");
        }
    }
}
