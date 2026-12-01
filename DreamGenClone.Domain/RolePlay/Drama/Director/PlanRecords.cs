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
    IReadOnlyList<string>? ParticipantBoundaries = null);

/// <summary>ARCHITECTURE-V2 section 9 <c>PositionPlan</c>: one rendering position (an engine agent or the operator).</summary>
public sealed record PositionPlan(string AgentId, AgentControl Control, BeatContract Contract);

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
    BudgetPromotion? Budget = null);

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
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the multiplier a live activity arena added to this candidate's
    /// interest (<see cref="World.ArenaSchedule.BiasAt"/>): <c>1</c> when the candidate's place is not a live arena with
    /// its expected roles in it, in which case <see cref="Interest"/> is the authored value unchanged. It is journaled
    /// separately so a sweep can tell "the pool was flat" from "the schedule promoted this place".
    /// </summary>
    public decimal ArenaBias { get; init; } = 1m;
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
