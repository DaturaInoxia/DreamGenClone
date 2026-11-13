# B-170 - RP Engine Holistic Re-architecture (Analysis Epic)

| Field | Value |
|---|---|
| Backlog | B-170 |
| State | `designed` (round-4 architecture ACCEPTED 2026-11-03; round 4b: operator decisions recorded, content migration in scope; no code changed) |
| Priority | `high` |
| Scope | `large` (epic; cross-cutting narrative core) |
| Created | 2026-11-02 |
| Source | Full-engine read-only analysis by coding agent, 2026-11-02 |
| Gate | ALL follow-up code work on RP engine files requires a plan + operator confirmation (per project rules). This doc is the jump-start for those plans. |
| Operator decisions | 2026-11-02: scope-first ordering; Stage 0 = B-171/B-172; Q2 hybrid adopted. 2026-11-02 (round 2): legacy not a concern (existing RP content may be purged); Q1 = continuous world clock, turn redefinition as its own research item (B-173); Q3 = emergent discovery is core, reactions per-character and dynamic; Q4 = fully retire the 6-phase scaffold; Actor Model A-vs-B = own research item (B-174). 2026-11-03 (round 4): full architecture review ACCEPTED; design ownership delegated to the architect; binding target = `ARCHITECTURE-V2.md`. 2026-11-03 (round 4b): O-1..O-9 decided (ARCHITECTURE-V2 section 2.3: tests excused, debt list accepted, binary gates, no latency/cost targets, DeepSeek flash via Model Manager, legacy freeze, deprecate-then-purge, no going back, format is architect-owned config); content migration, first-run completeness, and guided editors are part of the epic (`CONTENT-MIGRATION-PLAN.md`). 2026-11-03 (second set): O-10..O-18 decided - plans per slice, 6-8 presets per role, genesis review screen by default, 15 origin types, every scenario carries a starting cast, 12 endings plus unnamed ones, hard limits fixed, live AI runs on the main machine only, branch `b170-drama-engine` from `development`. 2026-11-03 (O-19): the B-193 spec accepted and the implementation plans approved |

## Round-4 status (read this first)

As of 2026-11-03 the binding documents are, in authority order:

1. `ARCHITECTURE-V2.md` - the Drama Engine target architecture (decisions A-01..A-47, recorded operator decisions,
   invariants I-01..I-19, step pipeline, contracts, module layout, guided editor standard, cutover inventory). It
   supersedes Part 6 and Part 8 of this README where they conflict.
2. `CONTENT-MIGRATION-PLAN.md` - how the legacy content (scenarios, characters, themes, tone profiles, escalation
   vocabulary) becomes Drama catalog content, what is genuinely new, and the first-run requirement (round 4b).
3. `FINDINGS-REMEDIATION-PLAN.md` - the 34 round-4 findings (C1..L3) plus X1 (content and UI completeness), all
   ACCEPTED, each with steps, owner, slice, and verification.
4. `EXECUTION-PLAN.md` - evidence-gated slices S0..S9b and binary gates G0..G3 (supersedes the Stage 2 ordering decision).
5. `IMPLEMENTATION-HANDOFF.md` - the brief for the implementation-planning session and the coding agents.
6. `REVIEW-architecture-2026-11-03-r4.md` - the review record with code evidence and the round-4b addendum.
7. `specs/Planning/B-193-character-relationship-genesis-model/README.md` and its `DESIGN-SPEC.md` - the design round
   (round 4d) for characters, relationships, the sex life, and session genesis; the spec was accepted by the operator
   on 2026-11-03 (O-19).
8. The implementation plans (2026-11-03): `DATA-MODEL.md`, `SLICE-S0/S1/S2.md`, `TASKS-S0/S1/S2.md`, `CONTENT-S2.md`,
   `EDITORS-S2.md`.
9. `DRAMA-LOCATION-BRIDGE-PLAN.md` (implemented 2026-11-08/09): the current location projection and
   session-snapshot implementation, including the **profile-driven voyeur amendment**
   (`CastMember.Voyeur` from the scenario character's encounter profile; not the generated
   `disposition.voyeurism`). Read this alongside the B-168 location spec for the current behaviour.

The rest of this README remains the as-built analysis and the decision history. Sections changed by round 4 carry
a "ROUND-4" note.

## Purpose

This epic persists a complete analysis of the current RP (roleplay/story) engine so that other
models can review, critique, and drill into individual topics WITHOUT re-analyzing the codebase.
Every claim about the current architecture carries a file path and (where verified) a line number.

The operator's stated goal (paraphrased): an adult-themed story generator (NTR / cheating-wife /
voyeur / cuckold leanings) where a SCENARIO is a world, CHARACTERS are unique living beings with
daily lives and decisions, THEMES are tendencies that bend the story (not scripts), erotica is an
element of an always-present story with real emotional dynamics, runs are varied and surprising
even with identical inputs, and the operator can steer or sit back and let it run, and can control
pacing without breaking the story.

## Verdict (one paragraph)

The engine today is a **config-scripted erotic-arc generator with an adaptive selection layer**.
It is NOT a world simulation and NOT a story generator. The theme (plus its optional state machine)
is the script; stat-driven gates decide which script wins and when it advances; the LLM improvises
prose inside the script. Everything the operator dislikes traces to that one structural fact.
The fix is a re-architecture of the narrative core (add world simulation + story director +
relationship model), while KEEPING the config model (re-authored around tendencies; the 6-phase
scaffold, phase gates, and the theme machine are RETIRED per the round-2 decision), the 22-slot
prompt builder, persistence, semantic inference, decision points, and the entire image toolchain.
From-scratch is not required and would discard the strongest parts of the system.

**ROUND-4 amendment (2026-11-03, accepted).** The classification stands, but the root cause is deeper than the
theme: the engine makes no load-bearing decisions and has no knowledge model - every choice is improvised by the
prose model over an omniscient shared transcript and read back by asynchronous, theme-scoped extraction. Replacing
the theme with director prose would reproduce the dislikes. The binding target (`ARCHITECTURE-V2.md`) is a
**Drama Engine** built next to the legacy pipeline: the engine decides load-bearing outcomes with seeded checks,
the prose model renders per-actor views under beat contracts, a verifier checks, and a step journal commits;
Layer 2 is a deterministic storylet director over one social-state model and one condition/effect language. The
legacy 22-slot builder, decision points, and legacy semantic inference are NOT carried into the Drama Engine; they
retire at cutover with the rest of the legacy pipeline. The image toolchain is kept and fed through a compatibility
projection.

---

## Part 1 - Executive summary

Three real layers exist:

1. **Configuration model** (mature): themes, phase guidance, gates, stat profiles, intensity
   profiles, steering profiles, scenarios, theme machines.
2. **Prompt assembler** (mature): a 22-slot prompt builder that renders config into a
   priority-ordered prompt with a character budget.
3. **Adaptive state machine** (mature plumbing, questionable center of gravity): scores themes
   against runtime stats, commits one, advances a 6-phase arc through gates, injects theme
   guidance, and detects encounters.

Missing: everything between the LLM calls. No plot, no world simulation, no off-screen character
activity, no causal history, no relationship model. Each turn is
"pick actors -> render config as prompt -> LLM writes".

---

## Part 1b - Operator requirements added 2026-11-02

Recorded during follow-up design discussion; these extend the epic's requirements:

1. **Per-scenario timelines.** A scenario may span one day, a weekend, or a whole summer. The
   scenario (not the engine) declares its span, and the engine renders time accordingly. End
   behavior undecided; the operator's default position is "it can just end."
2. **Character Actor Model + interrogation surface.** Each character should be an Actor backed
   by LLM + RAG. The existing chat feature was built to answer questions about HOW TO USE the
   system; the plan must repurpose it into a character interrogation surface: the operator asks
   any character questions (in or after a session) and the character answers freely - an
   omniscient interrogation type (the interviewer knows the full session; answer scope is a
   config choice, omniscient by default).
3. **Intensity + writing-tone laddering.** Intensity profiles and tone must ladder (progress
   across intensity rungs) inside the new director architecture, not against the old phase
   scaffold.
4. **Per-character dynamic reactions.** How a character reacts to events must be computed from
   that character's perception, disposition, and stats - dynamic and individual, never scripted
   (decided 2026-11-02 as part of Q3).
5. **Plausible transgression (NEW CORE).** The woman's transgression must always be plausible:
   the engine maintains a story for WHY she crosses. It must always be trying to find a path to
   it - even in the perfect marriage - with different reasons (neglect vs suffocation vs
   reawakening) producing different paths. Design: motivation/reason model (design doc F.3,
   workstream W9).
6. **Unlimited cast + compatibility (NEW CORE).** Any number of other-man and supporting
   characters (friends, family). Some profile pairings clash (cheating unlikely); others click.
   Design: pairwise compatibility model (design doc F.4, workstream W10).
7. **Gradual escalation preserved.** Sessions must build toward climax gradually - no jumping
   to explicit scenes. Design: per-theme escalation curves replace the retired phase scaffold
   (design doc F.2).
8. **Epistemic depth and pretence (NEW CORE).** NTR drama is nested knowledge: husband
   discovers but pretends he does not; the wife may know he knows but pretends she does not;
   the husband may not know she knows; or he knows that she knows that he knows - each
   combination producing different outcomes. Discovery is a BRANCH POINT, not an end: in NTR it
   can be the beginning (complicity, stag/vixen, open cuckoldry). Design: the perception model
   becomes an epistemic + pretence model with knowledge levels, performative stances, and
   branch outcomes (design doc F.7).
9. **Partner stance dynamics (NEW CORE).** The husband is an agent with a STANCE, not a
   reactive observer: fully ignorant of her needs and actions (may or may not care), passively
   encouraging UNKNOWINGLY through his actions, passively encouraging KNOWINGLY without
   permission or words, encouraging openly, colluding with the other man behind her back, OK
   with it for her happiness (compersion), OK with it for perverse reasons, or regret/shame
   AFTER it becomes real - all dynamic, computed from scenario + husband profile/history + wife
   profile/history + all other characters. Design: five-axis stance model (awareness, caring,
   stance, communication, certainty) with milestone-triggered re-evaluation (design doc F.8,
   owned by W3).
10. **Wife stance + couple co-evolution (NEW CORE).** The wife is an agent too: secretly
   pursuing other men for the sex she wants and needs, passively or actively trying to get the
   husband to be OK with it, doing it for her husband or for her own needs, complacent or
   thrilled and addicted, and the affair can grow out of control - all computed from scenario +
   wife/husband profiles + other men, wrapped in the he-knows-she-knows layers. Design: wife
   stance axes (pursuit / beneficiary / emotional response / affair-control) + stance-influence
   mechanics (the couple co-evolves) + runaway/addiction dynamics (design doc F.9, owned by
   W3).
11. **Anti-clone principle + session genesis (NEW CORE).** Outcomes must come from computed
   combinations of dimensions, never from authored outcome-templates (the theme v1/v2/v3
   failure). Profiles are disposition PRIORS, not scripts. Session start becomes an LLM-driven
   GENESIS flow: analyze for gaps (origins, backstory, reasons, cast), ask the operator
   questions, fill in the world, validate, then run (design doc F.11, owned by W11).
12. **Marital intimacy subsystem (NEW CORE).** Characters are actual people: they have sexual
   desires, fantasies, and limits. The husband and wife have a SEX LIFE of some sort - vanilla
   and plain, routine, dead bedroom, or active and regular - and each partner is satisfied or
   not, independently. The sex life is part of regular married life and contributes to the
   cheating dynamics DIRECTLY or INDIRECTLY (dead bedroom -> neglect reason; routine but
   unsatisfying -> drifting; kink mismatch -> fantasy-seeking). Design: marital intimacy model
   + per-character desires/fantasies/limits (design doc F.12, owned by W3).
13. **Scenario-relative mundane life (NEW CORE).** Regular-life story content is
   SCENARIO-DEPENDENT: a dinner party spanning one night has no supper-time or bed-time
   routines - its ordinary life is the two married people interacting at the party. Mundane
   rhythms derive from the scenario's timeframe + setting, never from a fixed daily-life
   template (design doc F.12, owned by W1).

Full design analysis - options, pros/cons, expected results, and recommendations for these and
for every open question in Part 9 / Part 9b:
`DESIGN-QUESTIONS-2026-11-02.md`. Measured theme data: `THEME-DATA-INVENTORY-2026-11-02.md`.

---

## Part 2 - As-built architecture (verified)

### 2.1 Component map

| Area | Files | Role |
|---|---|---|
| Engine orchestration | `DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs` (~9,900 lines) | Sessions, turns, actor selection, adaptive pipeline, theme machine, gates, encounters, decisions, locations |
| Continuation / prompt build | `DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs` (1,901 lines) | Builds each actor's prompt via the builder; resolves theme/intensity/style/willingness data |
| Prompt slots | `DreamGenClone.Web/Application/RolePlay/Prompts/` (builder + 22 slots in `Slots/`) | Prompt text assembly (see 2.3) |
| Scene direction | `DreamGenClone.Web/Application/RolePlay/SceneDirectionResolver.cs`; domain enums in `DreamGenClone.Domain/RolePlay/SceneDirection.cs` | Resolves pacing/beat/time-shift/granularity/deepening from theme markers + phase defaults; derives Tempo/Span |
| Theme selection | `DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs` | Scores theme candidates (character alignment + narrative evidence + preference priority) |
| Theme CRUD | `DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs` (4,880 lines) | Theme persistence, markdown import, machine definitions, semantic mappings, catalogs |
| Theme machine | `DreamGenClone.Infrastructure/RolePlay/ThemeMachineEvaluator.cs`, `ThemeMachineResolutionService.cs`, `ThemeMachineAuthorizationService.cs` | Per-theme state machines; strict fail-fast resolution |
| Gates | `DreamGenClone.Infrastructure/RolePlay/NarrativeGateProfileService.cs`; `DreamGenClone.Domain/RolePlay/NarrativeGateProfile.cs` | Phase-transition rules on stat metrics |
| Stats / adaptive state | `DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs` (2,265 lines); `DreamGenClone.Domain/RolePlay/CharacterStatProfileV2.cs`, `AdaptiveStateV2Records.cs` | Stat updates from keywords + semantic evidence, drift, intensity transitions, theme-score recalculation |
| Semantic inference | `DreamGenClone.Web/Application/RolePlay/SemanticEventInferenceService.cs` | LLM extraction of canonical events from interaction text (feeds stats, themes, encounter detection) |
| Actor selection | `DreamGenClone.Web/Application/RolePlay/ActorSelectionService.cs` | LLM "narrative director" picks participants; scoring fallback |
| Story analysis surface | `DreamGenClone.Web/Application/StoryAnalysis/StoryAnalysisFacade.cs` | CRUD facade over all profile services |
| Auto-play | `DreamGenClone.Web/Application/RolePlay/RolePlayAutoCompleteService.cs` | Repeats ContinueAsAsync until themes complete or max turns |
| Session model | `DreamGenClone.Web/Domain/RolePlay/RolePlaySession.cs` | Session config (see 2.7) |

### 2.2 Per-turn flow (character variant)

1. **Entry**: `RolePlayEngineService.ContinueAsync` (line ~931), `SubmitPromptAsync` (~1041),
   `ContinueAsAsync` (~1419).
2. **Actor selection**: candidates scored by `ScoreActorForAutoSelection` (~2546, in-scene,
   affinity, time-of-day, recency). An LLM call (`AppFunction.RolePlayActorSelection`) selects WHO
   participates; scoring path is the fallback. `ResolveSceneContinueActorsAsync` (~2792) computes
   overflow/batch actors; ordering uses a cached LLM ordering + fingerprint with a
   `PreferredPositionOverrideChance` (0.15) randomness override.
3. **Batch generation**: each selected actor writes their own POV response (position 1..N), then a
   narrative close (omniscient synthesis). Every response gets its own prompt from
   `RolePlayPromptBuilder`.
4. **Post-interaction pipeline**: `UpdateStateAndDetectEncounterAsync` (~3542) ->
   `RunRolePlayV2PipelinesAsync` (~4059).
5. **Persistence**: interactions, V2 adaptive state, theme scores, debug events
   (`RolePlayDebugEventService`).

### 2.3 Adaptive pipeline (per turn) - `RunRolePlayV2PipelinesAsync` (~4059)

Order of operations (verified in code):

1. Hydrate `AdaptiveScenarioState` (phase, active theme id, turn counters, encounter counters,
   theme-machine snapshot, locations).
2. Opening-period transition after 3 observed turns (`TryTransitionOpeningToBuildUpAsync`, ~48).
3. Location-state maintenance; phase-override lock normalization.
4. `TurnCountInPhase` increment (exactly 1 per real turn; instructions are meta-actions).
5. Theme-machine resolution guard + evaluation (`EvaluateThemeMachineAsync`, ~9362).
6. Return-beat auto-detection (`TryApplyAutomaticReturnBeatCompletionAsync`, ~6108).
7. Theme candidates = ranked themes (`BuildScenarioCandidatesAsync`, ~8879); per-theme gate
   config resolved (`ResolveThemeNarrativeGateConfigAsync`, ~9133).
8. Candidate evaluation (`ScenarioSelectionService.EvaluateCandidatesAsync`) unless a manual
   override lock is active.
9. Commit (`TryCommitScenarioAsync`) with: observation window (`SelectionMinimumTurns`),
   hysteresis (`ConsecutiveLeadCount`), BuildUp commit-gate profile, and the **active-scenario
   lock** (a committed theme is never replaced; only the completion path clears it).
10. Phase lifecycle (`ScenarioLifecycleService.EvaluateTransitionAsync`) using the theme's
    `NarrativeGateRules`; `/nextphase` sets a phase-override floor.
11. Encounter bookkeeping (start index on Climax entry, summary templates on transitions).
12. `BuildGuidanceAsync` (concept injection), auto-steer job (`EnqueueSteerGenerationJob`, ~3199),
    LLM location-detection job (~3166), keyword time-of-day detection.
13. Decision points (LLM-generated character decisions with stat-delta options), gated by trigger
    eligibility, cooldowns, and pending-decision state.
14. Encounter detection happens per-interaction via `TryDetectEncounterBoundaryAsync` (~5757).

### 2.4 Prompt slot inventory (zone / order / purpose)

Verified against `RolePlayPromptBuilder.GetExpectedZone` / `GetExpectedOrder`:

| # | Slot | Zone | Purpose / key conditions |
|---|---|---|---|
| 0 | SystemPrimer | A | Role + section precedence + no-same-sex HC + "include mundane life" prose |
| 1 | SceneAnchor | A | Current scene grounding |
| 2 | ActorAssignment | A | Who is speaking / present |
| 3 | TurnContext | A | Turn number, position N of M, narrative-close vs character guidance; Deepening line for position 2+ |
| 4 | SceneLocationLock / WorldState | A | Location lock; Day N of M, day-of-week, time phase, weather, world rhythm, temporal pressure |
| 5 | CharacterData | B | POV self (persona or NPC) + full detail for present characters, comparison-only for non-present; role intents + OtherMan seduction archetypes |
| 6 | ScenarioContext | B | World, plot, goals, conflicts, rules (compression currently disabled) |
| 7 | CurrentLocation | B | Current location text |
| 8 | PinnedContext | B | Pinned interactions injected regardless of window |
| 9 | StagedDirections / InteractionHistory | B/C | One-shot staged batch directions (B-076/B-075); enriched turn-numbered history |
| 10 | SessionMemory | B | 3-tier encounter summaries (long/medium/short) |
| 11 | SceneContinuityAnchor | B | Continuity anchor |
| 12 | ThemeContract | C | Potential arcs (Opening only, suppressed during opening period), AI guidance notes, hard constraints |
| 13 | BehavioralFrames | C | Per-character behavioral frames + stat-state texts + B-034 "Wife Willingness to Cheat" verdict/ceiling HC block |
| 14 | ScenarioGuidance | C | Phase steering line + opening-period direction (first 3 turns) + narrative guidelines/goals |
| 15 | IntensityPacing | C | Intensity + scene-direction bridge |
| 16 | UserDirection | C | User's real direction only (generic "continue" suppressed) |
| 17 | FinalInstruction | C | **Theme Contract + Scene Guidance + Scene Direction + theme-machine guidance + Tempo/Span HARD CONSTRAINTS + narrative Action block** - the last NARRATIVE instruction (Style Guide 18 and ContinuationOverride 19 follow it) |
| 18 | WritingStyle | C | Prose/voice/tone/focus/heat/POV/word target |
| 19 | ContinuationOverride | C | Renders the sticky continuation-settings override |

Budget: `PromptBudgetEnforcer` trims Zone B first; Zone C slots are never trimmed; mandatory
overflow logs Critical. Missing `MaxPromptChars` is a fail-fast (seeded 35000).
**ROUND-4 correction (verified 2026-11-03):** the sentence above is wrong. `PromptBudgetEnforcer.Enforce` is a
passthrough ("Budget enforcement disabled - full prompt always sent", `PromptBudgetEnforcer.cs:25-31`); the code
silently substitutes `session.MaxPromptChars ?? 35000` under a "fail-fast" comment
(`RolePlayContinuationService.cs:671`); the recommended value is 80000 (`RolePlayPromptOptions.cs:15`, dev override
40000). The real risk is directive dilution in an unbounded prompt, not Zone-B eviction (finding M1).

### 2.5 Config model (what a theme actually is)

`RPTheme` (`DreamGenClone.Domain/RolePlay/RPThemeModels.cs`) contains:

- Keywords (grouped, used for stat/theme scoring)
- Stat affinities (theme pulls specific stats)
- Stat-decay overrides (per-stat Reset decay scale)
- Phase guidance per `NarrativePhase`: `GuidanceText` + `DirectiveText` (the script)
- Guidance points (emphasis/avoidance)
- AI generation notes (9 sections)
- Fit rules (per-role stat clauses) -> character-alignment scoring
- Semantic event/stat mappings (LLM-detected event -> theme score / stat deltas)
- Narrative gate rules (phase-transition thresholds)
- Successor theme links (causality boosts)
- Machine definitions (states + gated transitions + directives)

Theme selection context: `RPThemeProfile` tiers (MustHave .. HardDealBreaker), per-profile
assignments with weights, `SessionThemeSelections` override at session create.

The theme machine (`ThemeMachineEvaluator.EvaluateAsync`): per-theme state machine, transitions
ordered by priority, gated on inputs; on transition, emits a `ThemeMachineDirective`
(`RequiredNarrativeBeats`, `PromptHardConstraints`, `BlockDisappearanceCandidates`,
`ReasonCodes`); return-beat completion is auto-detected from narrative signals or forced by
command. Resolution is strict fail-fast (exactly one initial state, one active definition, pinned
version match).

Gates (`NarrativeGateProfile`): rules `FromPhase -> ToPhase` on metric keys
(`ActiveScenarioScore`, `AverageDesire`, `AverageRestraint`, `AverageTension`,
`AverageConnection`, `AverageDominance`, `AverageLoyalty`, `AverageSelfRespect`,
`TurnsSinceCommitment`) with comparators `>=, >, <=, <, ==`.

### 2.6 Stats and scoring

- Character stats (`CharacterStatProfileV2`): Desire, Restraint, Dominance, Loyalty, SelfRespect;
  baseline stats (Reset decay targets); runtime encounter stats; per-stat last deltas.
- Update sources: keyword scoring per interaction (`UpdateFromInteractionAsync`, ~193), LLM
  semantic evidence (`ApplyInferredSemanticEvidenceAsync`, ~662), capped drift
  (`ApplyCappedDimensionDrift`, ~1322), Reset-phase decay to baseline with per-theme decay scales.
- Theme scores (`ThemeScoreState`): ChoiceSignal + CharacterStateSignal +
  InteractionEvidenceSignal + ScenarioPhaseSignal breakdowns.
- Candidate fit (`ScenarioSelectionService`): weighted blend of character-alignment (fit rules vs
  stats), narrative-evidence, preference-priority; gate-fail penalty; successor causality boost;
  completion penalty.
- Intensity: `IntensityProfile` (prose/voice/tone/focus/heat directives), adaptive transitions
  from stat averages (`EvaluateAdaptiveIntensityTransitionAsync`, ~1400), session floor/ceiling
  overrides, manual pin.
  **ROUND-4 correction (verified 2026-11-03):** transitions are NOT driven by stat averages. The target rung is
  baseline + phase step (BuildUp +1, Committed +2, Approaching +3, Climax +4, Reset 0), Approaching is hard-capped
  below Hardcore, and the stat-average helper is never called (`RolePlayAdaptiveStateService.cs:1462-1478`,
  `:1502-1509`, `:1551`). Every run that reaches Climax lands at the same heat (finding H2).

### 2.7 Session-level configuration (what the operator can already set)

From `RolePlaySession`: persona + physical attributes, scenario id, theme profile or explicit
`SessionThemeSelections`, intensity profile + pin + floor/ceiling, steering profile, sticky
`ContinuationOverride` (Tempo/Span/word target, B-082), model + temperature (default 0.7) + topP
(0.9) + maxTokens (500), context window (12 turns), scene batch size (3), turn-taking threshold
(4), preferred-position override chance (0.15), prompt budget + memory thresholds.

### 2.8 Variation sources between two identical sessions (complete list)

1. LLM sampling (session temperature 0.7 default).
2. LLM actor-selection call (who participates).
3. Cached LLM ordering + 0.15 position-override coin flip.
4. LLM decision-point generation (character decisions + option rewrite).
5. LLM semantic event inference (stat/theme deltas).
6. LLM auto-steer generation (per-turn steer text).
7. LLM location detection (perceived location state).

There is NO stochastic event generation and no random world evolution. Everything non-LLM is
deterministic from config.

**ROUND-4 correction:** items 4 and 6 are operator menus. Decision points are created by the engine but only the
operator resolves them, and steer options are only applied when the operator picks one; auto-play resolves neither
(`RolePlayAutoCompleteService.cs:113`). Unattended runs therefore vary only through items 1, 2, 3, 5, and 7.

### 2.9 Known doc/code drift (important for reviewers)

- `.github/instructions/rp-prompt-injection-reference.instructions.md` describes the PRE-redesign
  injector architecture (13 injectors, `PromptInjectionContext`); it is historical.
- `.github/instructions/pacing-directive-findings.instructions.md` corrects the phase-default
  table but is itself now partially stale: `FinalInstructionSlot` now emits Tempo for ALL
  character positions (position 1 gets Tempo + Span; positions 2+ get a "subsequent actor" line)
  via `ContinuationMarkerCatalog`. The verified CURRENT `SceneDirectionResolver` defaults are:
  Pacing all-Medium; BeatScope all-Short; TimeShift Medium for Opening/BuildUp/Committed/
  Approaching, None for Climax, Large for Reset (B-089); Granularity all-Meso.
- Tempo/Span (`SceneDirection.cs`): Linger/Steady/Push/Leap bundles replace the raw
  Pacing+TimeShift+Granularity trio in prompt text (B-089); Span budgets Moment=1 / Scene=3 /
  ExtendedArc=5 turns with `TurnsInCurrentBeat` cursor tracking.
- **ROUND-4 additions (verified 2026-11-03):**
  - `WorldStateSlot` is dormant in the live prompt: the primary build sets `WorldState = null`
    (`RolePlayContinuationService.cs:796`). "Day N of M" is not rendered today.
  - Every actor's prompt receives the full shared transcript with no presence or perception filter
    (`RolePlayContinuationService.cs:825-828`, `InteractionHistorySlot.cs:95`); the persona perspective defaults to
    first-person internal monologue (`RolePlaySession.cs:24`).
  - Semantic extraction vocabulary is limited to the session's selected themes' mappings
    (`SemanticInteractionAnalysisJobHandler.cs:144-155`), and extraction runs as an asynchronous background job;
    auto-play waits a fixed 3 s hoping it finished (`RolePlayAutoCompleteService.cs:135`).
  - LLM calls are per interaction, not about 7 per turn: synchronous encounter start/boundary inference per
    interaction (`RolePlayEngineService.cs:3567`, `:3603`) plus asynchronous semantic inference per interaction.
  - `RolePlaySessionStatus` has only `NotStarted` and `InProgress`; there is no session terminal state.
  - `DreamGenClone.CorpusRunner` benchmarks the image scene-beat pipeline on frozen fixtures; it cannot run RP
    sessions (`CorpusBenchmarkRunner.cs:125-132`).
  - Retry, exclude, and delete never roll back derived state (`InteractionCommandService.cs:39`, `:143`;
    `InteractionRetryService.cs:42`).
  - File sizes have grown since this analysis: engine 9,914; continuation 2,130; adaptive state 2,550;
    RPThemeService 5,452 lines. `NarrativePhase` appears about 500 times in about 110 files (incl. about 85 in
    `RolePlayWorkspace.razor` and 30+ test files).

---

## Part 3 - What already works (operator's likes, mapped)

| Like | Where implemented | Assessment |
|---|---|---|
| Scenarios as the world | Scenario model (locations, characters, affinities, rules) -> ScenarioContext/Guidance/CurrentLocation slots; B-169 spatial view resolver adds geometry | Real, but static text + presence metadata; the world only exists when rendered into a prompt |
| Intensity progression | IntensityProfiles + adaptive transitions from stat averages + floor/ceiling | Solid |
| Profiles affecting content | Character detail + behavioral frames + stat-state texts + role intents + seduction archetypes; fit rules gate theme selection | Works, but as filters and hints, not behavior drivers |
| Stat <-> content loop | Keyword + semantic deltas on 5 stats; drift caps; Reset decay | Real feedback loop, but feeds theme scores/gates more than character behavior |

---

## Part 4 - Diagnosis: root causes of the nine dislikes (with evidence)

The operator's dislikes, verbatim from the source conversation:

- Theme being picked and stuck
- Theme gates and phases
- Some variation in content based on profiles, but in the end phase it is very similar
- No story being told
- No real emotional dynamics for husband and wife
- If I want to see something happen I have to make a new theme or update a theme phase guidance
- Pacing does not work at all
- Characters do not seem to be living in the world, they are doing what the theme tells them to do
- No real surprises happen, the theme essentially says what will happen and it does

---

1. **Theme picked and stuck.** By design. `RunRolePlayV2PipelinesAsync` (~4276-4500) contains the
   "active-scenario lock": once `ActiveScenarioId` is set it "must not be replaced by a different
   scenario from a later evaluation cycle"; a manual override lock (`IsManualThemeOverrideLockActive`,
   ~5397) also suppresses evaluation. Themes leave play only via the completion path into
   `ScenarioHistory`. Sticky by contract, not accident.

2. **Theme gates and phases.** The 6-phase arc (Opening/BuildUp/Committed/Approaching/Climax/
   Reset) is a global scaffold imposed on every theme; each theme must author guidance for it.
   Gates are stat thresholds (`NarrativeGateRules`) evaluated by `ScenarioLifecycleService`.
   Phase-default scene direction is all-Medium (`SceneDirectionResolver`), so phases contribute
   almost no intrinsic dramatic shape - only theme guidance prose does.

3. **Similar endings.** Stacked causes: (a) Climax-phase `GuidanceText`/`DirectiveText` sits in
   FinalInstructionSlot (order 17) - the last NARRATIVE instruction in the prompt (only Style
   Guide 18 and ContinuationOverride 19 follow it); (b) encounter-completion gate is permissive:
   LLM `encounter-completed` confidence >= 0.70 plus a broad keyword hard-gate, with a
   `minIxns=4` minimum length ONLY when the theme opts into `[ClimaxMode:multi-encounter]`
   (`TryDetectEncounterBoundaryAsync`, ~5757); (c) positions 2+ get only a "subsequent actor"
   pace line. Theme prose therefore commands completion, and every theme converges on the same
   cadence. REVIEW FINDING (2026-11-02): the 0.70 threshold itself is a hardcoded code-level
   fallback - `RolePlayEngineService.cs:5579` (EncounterStart) and `:5786` (EncounterEnd) use
   `_memoryOptions?.Value.Encounter*ConfidenceThreshold ?? 0.70m` - a violation of the repo's
   no-fallback contract and a standalone fix candidate independent of this epic (see Part 9b).

4. **No story being told.** There is no plot layer anywhere. The "story" is: opening guidance ->
   phase guidance -> climax completion -> reset -> next theme. Nothing plans WHY something
   happens or tracks consequences; session memory is only encounter summaries
   (`SessionMemorySlot` tiers).

5. **No emotional dynamics for husband/wife.** No relationship model exists. Emotion exists only
   as (a) stat values, (b) the B-034 "Wife Willingness to Cheat" verdict/ceiling block, (c) the
   aftermath "husband contrast" flag (`ResolveAftermathHusbandContrast`). The husband's inner life
   is whatever the LLM improvises under theme prose.

6. **"To see something happen I must edit a theme."** True by construction: theme phase
   guidance/directives + machine beats are the only narrative scripting surface. No event system,
   no goal system, no planner that generates happenings from character state.

7. **Pacing does not work.** Pacing is advisory prompt text only (Tempo/Span HARD CONSTRAINTS).
   It competes with guidance prose for recency/authority; it was position-scoped historically; and
   nothing enforces it after generation (no post-check, no sampling control). The
   `pacing-directive-findings` instruction doc documents the positional gap that was the primary
   cause of one-turn full scenes.

8. **Characters do not live in the world.** Presence = proximity/affinity metadata + LLM location
   detection. Grep of the RP path for schedule/routine/autonomy/agenda finds NO implemented
   off-screen activity. A character not selected this turn does not exist this turn.

9. **No surprises.** See 2.8: all variation is LLM sampling or LLM sub-decisions. There is no
   stochastic/causal event generation and no random world evolution.

10. **ROUND-4: the missing root cause (accepted 2026-11-03).** The engine makes no load-bearing decisions and has no
    knowledge model. Every actor's prompt contains the whole shared transcript, every choice is improvised by the
    prose model under "Your actions should serve this theme's arc" (`SystemPrimerSlot.cs:87`), and the only feedback
    path is asynchronous, theme-scoped extraction. A director that keeps issuing advisory prose to the same model
    over the same transcript would reproduce dislikes 3, 7, 8, and 9 (finding C1).

**ROUND-4 corrections to items 2, 3, 6, and 7:**

- Four more scripting surfaces exist besides theme guidance (finding H1): the global episodic Climax beat sheet
  (`ClimaxBeatEntry` 1a -> 8g, advanced by turn counters, `RolePlayEngineService.cs:5143`, `:5158-5197`); primer
  mandates ("execute the assigned seduction behaviors in this response", "serve this theme's arc", a fixed
  meals/chores/sleep routine, `SystemPrimerSlot.cs:44-47`, `:76`, `:87`); a default opening that hardcodes "a
  settled, long-established couple" (`ScenarioGuidanceSlot.cs:24`, `:61-63`); and steer options that "must clearly
  align with the active theme and this phase guidance" (`SteerGenerationJobHandler.cs:200`).
- Phases DO shape the story (item 2): they set the intensity rung (see 2.6 correction) and start the Climax beat
  sheet. Both drive similar endings (item 3, finding H2).
- Pacing (item 7) is also a content-versus-tempo conflict: the primer orders "short, explicit beats to execute this
  turn" (`SystemPrimerSlot.cs:81`) and the other man to act "in this response" (`:76`), so each of the N writers per
  turn is pushed to advance the story regardless of tempo.

**ROUND-4c summary (2026-11-03): what makes the legacy engine a script.** Four properties produce dislikes 1-4, 6, 8,
and 9: (1) a position cursor (phase, beat cursor) decides which content is eligible and what the prompt asks for;
(2) one track is chosen up front (theme picked and stuck) and every character serves it; (3) time is the cause
(turns in phase, minimum turns, gate thresholds); (4) every path converges on one destination (climax, then reset).
The Drama Engine must not re-create any of them under new names - invariant I-18, checked by NS-1..NS-8 (finding X2).

---

## Part 5 - Classification

- NOT a world simulation (world is static text + a few stateful knobs).
- NOT a story generator (no planning, no plot graph, no dramatic logic).
- IS a theme-scripted interactive erotica generator with an adaptive selection layer.

Consequence for design: the use case ("living world, decisions, surprise, consequence, always a
story") requires moving the center of gravity from THEME SCRIPT to SIMULATION + DIRECTOR + PROSE.

---

## Part 6 - Target architecture (recommendation)

> **ROUND-4: SUPERSEDED (2026-11-03).** The binding target architecture is `ARCHITECTURE-V2.md` (Drama Engine).
> This Part is kept as decision history. Where it conflicts with ARCHITECTURE-V2 - notably the LLM-planned director,
> the event generator as a separate component, the escalation curve as authored per theme, knowledge-scoped
> rendering via a common-knowledge-only close, the relationship model next to the 5 stats, the five-axis stance
> vectors, "keep the 22-slot builder", and pacing enforced only by post-checks - ARCHITECTURE-V2 wins.

### Layer 1 - World simulation (new)

A deterministic model advanced over each turn's simulated duration (continuous world clock - see B-173) BEFORE any LLM call (LLM location detection feeds the NEXT turn's sim via post-generation extraction, never mid-loop - round-3 A6):

- Per-character entity state: location, current activity (work, chores, downtime, sleep), schedule
  templates per scenario, relationship edges (spouse, friend, other man). Mundane life is
  SCENARIO-RELATIVE: a dinner-party scenario has no bed-time routines - its ordinary life is
  married interaction at the party; rhythms derive from the scenario's timeframe + setting.
- Off-screen evolution: every character's location/state advances every turn even when not
  speaking (this alone makes the world feel alive and gives the other man natural appearances).
- Event generator: happenings produced from character state + scenario + theme PRESSURES, partly
  stochastic (configurable weights/seeds), partly causal (consequence of prior events). This is
  the surprise source.
- Builds on existing infrastructure: `WorldStateSlot` (day/time/weather), time-of-day detection,
  LLM location detection, B-169 spatial geometry, `AdaptiveScenarioState` location rows.

### Layer 2 - Story director (new; replaces the rigid phase/gate axis)

Maintains story state as STRUCTURED DATA, not prompt text:

- Goals and dramatic beats generated from character dispositions + theme tendencies + world
  events (LLM-assisted per-arc planning, cached; not per-turn).
- The 6-phase scaffold is RETIRED (round-2 decision): the director owns progression outright and
  chooses what should happen next (tension moment, mundane interlude, escalation, consequence),
  emitting a short per-turn beat directive.
- Theme machine RETIRED with the scaffold. Theme = statistical affinities + tendencies + a
  library of pressure events that bend the story.
- **Scripted-vs-emergent boundary rule:** the director may schedule world events, pressures,
  and coincidences (and the arc outline may contain checkpoints). Discovery and per-character
  reactions must EMERGE from the perception model and are NEVER scripted.
- **Motivation/plausibility model (new core):** a config-backed REASON catalog (neglect,
  suffocation, reawakening, opportunity+chemistry, ...) with progress tracks and a plausibility
  gate - transgression milestones on the escalation curve require an active reason with
  sufficient progress. The engine always biases pressure toward the best-fitting reason.
- **Per-theme escalation curve (new core):** replaces the retired phase scaffold with a
  theme-authored milestone curve (spark, friction, crossing, discovery, aftermath) + tempo; the
  director cannot skip milestones. This preserves gradual build-to-climax (the property the
  operator liked about phases). Milestones are ACHIEVED by story events (plausibility gate,
  perception leaks), never by counters or gate thresholds; curves are optional, per-theme AND
  per-scenario-timeline data, and can branch - not a renamed phase enum (design doc F.2). Milestone achievement mechanics
  (how milestones are set and detected) are their own research item: B-175.
- **Pairwise compatibility model (new core):** computed click/clash dimensions between
  character profiles; modulates seduction-event probability, mutual-desire deltas, and
  trope selection; supports unlimited other-man/supporting characters.
- **Epistemic + pretence model (new core):** multi-level knowledge (X knows P / X knows that Y
  knows P / common knowledge), suspicion-vs-certainty, and performative stances (knows but
  pretends, probes, feigns innocence). Discovery is a branch point that OPENS arcs (pretence,
  complicity, stag/vixen, confrontation), never a terminal. Drives behavior frames and the
  director's branch choice.
- **Partner stance dynamics (new core):** every character holds a five-axis STANCE toward the
  affair and toward each other character - awareness (what he knows, including about her
  needs), caring (indifferent / compersion / perverse / conflicted), behavioral stance
  (opposing / facilitating unknowingly / facilitating knowingly / openly encouraging /
  covertly colluding with the other man), communication (silent / signaled / open / split), and
  certainty. Stances are computed from profiles + scenario + history, drive stance-flavored
  event generation and behavior frames, select the post-discovery arc, and are RE-EVALUATED at
  crossing/discovery/aftermath (post-reality regret and shame included).
- **Wife stance + couple co-evolution (new core):** the wife holds the same stance space plus
  wife-specific axes - pursuit mode (passive / covert pursuit / permission-seeking / open),
  beneficiary (for-herself / for-him / mixed), emotional response (complacent / thrilled and
  addictive / guilty), and affair-control (bounded / escalating / out-of-control). The couple
  is a co-evolving two-agent system: stance-influence mechanics let her actions mutate his
  stance and vice versa (she tests his tolerance, he signals approval, she negotiates, he
  colludes), and runaway/addiction dynamics model the affair growing out of control. Secrets
  may be held by ANY pair against the third (wife+other-man, husband+other-man,
  husband+wife).
- **Marital intimacy subsystem (new core):** the couple has a computed SEX LIFE - vanilla /
  routine / dead bedroom / active-and-regular - with independent per-partner satisfaction, and
  every character carries desires, fantasies, and limits. The intimacy state feeds the reason
  catalog DIRECTLY (dead bedroom -> neglect; unsatisfied -> drifting; kink mismatch ->
  fantasy-seeking) or indirectly (routine-but-flat -> boredom), and per-character
  fantasies/limits feed compatibility (W10), intensity ceilings (W2), and the willingness
  ceiling (W9).
- Relationship model (new): trust, guilt, distance, desire, resentment for the marriage and for
  other-man dynamics, updated from semantic events. This is the missing emotional layer; the 5
  game-like stats are not expressive enough on their own.
- Pacing becomes GENERATION CONTROL: Tempo/Span already map to word targets, time-shift
  allowances, and beat budgets; enforce via target length, director-forced time skips, and
  post-generation checks - not by hoping the model obeys one sentence.
- Encounter machinery (detection, summaries, time-skip injection) is kept but RE-KEYED: its
  phase/encounter bookkeeping currently hangs off `NarrativePhase` transitions and must be
  re-anchored to director arc/encounter events during the retirement (see Part 7 sequencing
  note).

### Layer 3 - Prose generation (keep, extend)

- Keep the 22-slot `RolePlayPromptBuilder` as the RENDERER of director state, extended with
  KNOWLEDGE-SCOPED RENDERING (round-3 A1): position prompts render facts per that actor's
  epistemic state (what THEY know and believe), and the narrative close renders only COMMON
  knowledge (what all participants know) so the close never leaks private knowledge into
  shared history. Affected surfaces: CharacterData (5), StagedDirections/history enrichment
  (9), SessionMemory (10), and the close itself. The scoping rules are a W8 spec deliverable.
- Change: director's per-turn beat + world state become richer, fresher inputs; global phase
  guidance becomes less dominant (or is replaced by per-beat direction).
- Keep: primer authority stack, budget enforcer, memory tiers, character data, behavioral frames,
  style guide, user direction, staged directions.

### Pain-to-fix mapping

| Pain | Fix |
|---|---|
| Theme stuck | Themes become tendencies; the director can shift/combine mid-arc based on events; remove the active-scenario lock |
| Gates/phases | The 6-phase scaffold, phase gates, and theme machine are RETIRED (round-2 decision); progression is director-owned, and pacing cues are beat-level |
| Similar endings | Director consequence/aftermath model + per-character dispositions produce endings from accumulated state, not Climax prose |
| No story | Layer 2 IS the story: planned beats, causal state, consequences tracked in session memory |
| No emotional dynamics | Relationship model + mundane-life scheduling give the marriage a real arc |
| Must edit a theme to see things | Event generator + director produce happenings from world state; themes add pressure, not scripts |
| Pacing broken | Pacing becomes generation control + director time-skip decisions; prompt text is reinforcement only |
| Characters not alive | Layer 1 simulation: schedules, off-screen activity, event generation |
| No surprises | Stochastic causal event generation (configurable), plus existing LLM decision points |

---

## Part 7 - Restructuring pragmatics

> **ROUND-4 delta (2026-11-03, accepted; binding detail in `ARCHITECTURE-V2.md` sections 8, 20, 22).**
> - **Strategy:** a strangler module ("Drama Engine") is built next to the legacy pipeline with its own folders,
>   tables, page, and auto-run loop; legacy RP files are deprecated at cutover and purged later (freeze policy during
>   the build: operator decision O-6, decided - bug fixes only). No
>   in-place refactor of `RolePlayEngineService.cs` and no shadow mode; the gates are binary checks run by the W0 harness.
> - **Keep (reused by the Drama Engine):** scenario/character/location model and services, `CharacterProfiles` as
>   priors, B-168/B-169 location and spatial resolvers, completion client + model resolution, debug event sink,
>   background job queue, persistence conventions, session fork pattern, Model Manager, image toolchain (fed by a
>   compatibility projection into `RolePlayInteraction` / `RolePlayTurn`).
> - **Not carried into the Drama Engine (retired at cutover):** the 22-slot builder (it carries the primer
>   mandates), the 5-stat adaptive machinery, legacy semantic inference and encounter detection, decision points,
>   auto-steer option generation, the Climax beat sheet, `DefaultOpeningGuidanceText`, gates, locks, theme machine,
>   `NarrativePhase`.
> - **Stage 0 is broader:** B-171 + B-172 + B-176 (full fallback audit + architecture guard test).
> - **Sequencing:** evidence-gated slices S0..S9 (`EXECUTION-PLAN.md`) replace Stage 1/Stage 2 below.

### Keep

Session/persona model; scenario model; RPTheme config surface (storage/UI survive; legacy theme
CONTENT may be purged - no migration required per operator decision); prompt builder + slots;
adaptive stat machinery (as a PERCEPTION layer);
semantic event inference; decision points; encounter detection + summaries; time-skip injection;
image toolchain; UI shell.

### Replace / retire

- `ScenarioLifecycleService` phase-gate lifecycle as the master controller.
- The active-scenario lock and the manual-override lock in `RunRolePlayV2PipelinesAsync`.
- Phase-default scaffolding in `SceneDirectionResolver` (becomes beat-level, director-owned).
- ThemeMachine (retired with the scaffold per round-2 decision, not re-scoped).
- Retirement blast radius is code + schema + tests, not just theme content: `NarrativePhase` is
  woven into `NarrativeGateProfile` rules, `ScenarioLifecycleService`, `SceneDirectionResolver`
  phase defaults, `RPThemePhaseGuidance` storage, encounter bookkeeping, intensity transitions,
  the image pipeline (`SceneImagePromptPreprocessorTests` passes `NarrativePhase.Climax`), and
  15+ test files. W6's design spec must produce this inventory in full before code.
- Sequencing hazard (round-2 review A4): the session-completion path (scenario completion ->
  ScenarioHistory) is the only exit from the active-scenario lock and is phase/encounter-based.
  The completion contract must be re-anchored to director arc resolution BEFORE the scaffold is
  removed, or runs cannot end cleanly mid-transition.
- B-034 "Wife Willingness to Cheat" verdict/ceiling block -> RETIRED INTO W9 (the plausibility
  model supersedes it; one authority for "will she and how far").
- Decision points -> absorbed by the director + event generator (W2/W4); the pending-decision
  UI may survive as an operator-choice surface.
- Theme-profile tiers (MustHave..HardDealBreaker) + SessionThemeSelections -> survive as
  tendency PRIORITIES (weights), not selection gates.
- `/timeskip` -> becomes a first-class clock operation under B-173.
- `ScenarioSelectionService` fit-rule scoring -> retired with fit rules; tendency fitting is
  recomputed by W9 reason-fit + W10 compatibility.
- Stat-vs-relationship authority (round-3 A5): the 5 stats become INPUTS to the relationship
  dimensions (one-way, stats -> dims); relationship dims gate behavior. Recommended; merging
  the two into one model is the alternative if W3's spec proves dedup cleaner.

### Build new

World-state simulation service; story director service (per-arc LLM planning + per-turn beat
resolution); relationship model + persistence; event generator with configurable weights; pacing
as generation control (word-target enforcement, post-generation checks); UI-backed config for all
of the above (required by the project's no-fallback / config-only rules).

### Migration strategy (decision-gated; operator decision 2026-11-02: scope before order)

The operator's directive: scope must be fully defined before deciding order. The plan is
therefore three gates, not five fixed stages.

**Stage 0 - Immediate and unconditional (decided 2026-11-02).** Does not depend on any ordering
choice:
1. Fix the no-fallback violation flagged in Part 4.3b (encounter-confidence thresholds at
   `RolePlayEngineService.cs:5579` / `:5786` currently default `?? 0.70m` in code). Backlog
   B-171.
2. Green or formally excuse the known 28-test baseline (see constraint checklist below).
   Backlog B-172. No epic work lands on a red baseline.

**Stage 1 - Scoping (the current focus).** Each candidate W-item (Part 8) gets a design spec
that answers the applicable Part 9b questions: LLM-call budget and ceilings, prompt-budget
eviction, anti-thrashing design (for lock removal), semantic-taxonomy sufficiency, run-completion
semantics, steering UX, image-toolchain coupling, parity metrics + CorpusRunner harness, config
surface inventory and UI sizing, theme data migration, replay/seed determinism, and measurable
acceptance criteria. Each spec must also include the cheap-path costing (Part 9b, last item):
what the proximate fix inside the current architecture would cost vs. the structural change.

Bounding rules for Stage 1 (round-2 review findings):
- Scoping queue order: **B-173 -> B-174 -> B-175 -> W1 -> W8 -> W2 -> W3 -> W9/W10 -> W4/W5 -> W6 -> W7 -> W11** (this is the
  dependency order, NOT an implementation commitment; the Stage 2 ordering decision still follows).
  B-173/B-174/B-175 run in PARALLEL; W1's spec needs only B-173 and W8's only B-174, so both
  can start as soon as their research lands without waiting for the others.
- B-175 direction of influence (round-3 B3): B-175 BOUNDS the design space and constrains
  W2/W9; its achievement-evaluation logic is target-independent and does not wait for the
  curve/director specs.
- A spec is "complete" when it answers its applicable Part 9b questions (ownership mapped in
  Part 8), includes cheap-path costing, an effort estimate (rolled up before Stage 2), and
  lists its acceptance criteria. No spec work outside the queue.
- Timebox values (sessions of focused agent work): B-173/B-174/B-175 = 2 each; W-specs = 1
  each. The Stage 2 ordering decision happens after the first 5 specs even if the rest are
  pending (round-3 B1).
- Stage 1 verification task: confirm `DreamGenClone.CorpusRunner` can drive full multi-turn
  sessions with live LLM calls for N-run diversity metrics; if it cannot, scope a run-replay
  harness (this makes the E13 parity gate real).

**Stage 2 - Ordering decision.** Once scoped effort and expected value are known, the operator
chooses among the candidate orderings recorded in `REVIEW-cross-model-2026-11-02.md` (value-ordered
incremental, epic-as-written, director-first, or custom). Only then do implementation stages begin.

Implementation stages (when reached) stay flag-gated and shadow-mode-friendly as originally
described: (1) world simulation + mundane life rendered through existing slots; (2) director beat
directives through existing slots with the old pipeline in shadow mode; (3) retire phase
lifecycle + machine + locks (round-2 decision); (4) relationship model + event generator +
pacing-as-generation-control; (5) remove the shadow path once parity is proven by the
CorpusRunner harness.

Each stage = its own backlog item with a design spec in `specs/Planning/` before code (per
project rules).

### Constraint checklist (applies to every stage)

- RP-engine change gate: root cause + proposed fix + blast radius + explicit operator "go ahead"
  before touching RP engine files.
- No-fallback contract: no hardcoded runtime defaults; missing config fails fast with diagnostics.
- One decision path per behavior; every new behavior control must be DB-persisted and UI-backed.
- Observability (round-2 review B6): every director, simulation, and perception decision emits a
  `RolePlayDebugEvent`-class record (outline versions, sim ledger steps, perception rows, RNG
  seeds consumed) - the existing debug workflow (`rp-session-debug`) must work on the new layers,
  or misbehavior becomes undebuggable.
- Milestone achievement evaluation (operator question 2026-11-02): how escalation-curve
  milestones are SET and DETECTED is its own research item B-175 (achievement-condition schema,
  evidence/retraction rules, reason-progress gating, director-vs-evaluator authority, replay).
  Brief: `specs/Planning/B-175-milestone-achievement-evaluation/README.md`.
- All tests green before completion (current known baseline, from B-169 note 2026-10-31: 4906
  passed / 28 failed = 27 documented `CharacterLoraCoverage*`/`CharacterLoraCellTemplateSeedTests`
  plus one pre-existing `SceneImageResolutionTests.ImageEditorResolver_QmaCameraOn21NativeGraph`).

### Risk register (round-3 B5)

| Risk | Likelihood | Impact | Mitigation / trigger |
|---|---|---|---|
| Stage 1 scoping stalls (analysis paralysis) | medium | high | Timeboxed specs (2/1 sessions); Stage 2 decision after 5 specs |
| Config-surface + UI explosion (E14) | high | high | Per-spec config inventory before code; reuse the shared-picker pattern |
| Parity never provable (LLM stochasticity) | medium | high | Statistical parity via N-run distributions (E13) |
| B-173 concludes clock infeasible | medium | high | Documented fallback (Option-C hybrid) in the B-173 brief |
| LLM cost/latency blowup (auxiliary calls) | medium | high | Per-turn call budget in W2 spec; auto-steer merged (decided) |
| Epistemic/pairwise data growth unbounded | medium | medium | Proposition caps, level-3 cap, N^2 sizing in W8/W10 specs |
| Plausibility deadlock (no reason fires) | medium | medium | Operator decision (Part 9b A2) + W9 deadlock handling |

---

## Part 8 - Candidate child backlog items (proposed; split after review)

> **ROUND-4: SUPERSEDED (2026-11-03).** The binding workstream catalog is Part 8b below (mirrors
> `ARCHITECTURE-V2.md` section 8.1). The table in this Part is kept as history.

Ordering of W-items is intentionally NOT fixed: per the operator's 2026-11-02 decision, scope is
defined first (each W-item gets a design spec answering its Part 9b questions), and the ordering
is chosen afterwards from the candidate orderings in `REVIEW-cross-model-2026-11-02.md`. Stage 0
fixes are already split into B-171 (no-fallback violation) and B-172 (baseline). Independent
research items split out 2026-11-02: B-173 (continuous world clock - redefine what a turn is)
and B-174 (Actor Model A-vs-B deep analysis). The Depends-on column below now lists B-173/B-174
explicitly (W1 gates on B-173; W2 and W9 gate on B-175; W7/W8 gate on B-174), matching the
scoping queue order in Part 7 Stage 1. Round-2 review record: `REVIEW-cross-model-2026-11-02-r2.md`.

| Candidate | Working title | Suggested scope | Depends on |
|---|---|---|---|
| W1 | World simulation layer: schedules, off-screen character state, mundane life (SCENARIO-RELATIVE rhythms - derived from timeframe + setting), per-scenario timeframe profiles + timeline cursor (Part 1b requirements 1 + 13) | large | B-173, B-169 (spatial), B-062 (weather) |
| W2 | Story director: per-arc planning + per-turn beat resolution + intensity laddering ownership (round-3 A8) | large | W1, W8, B-173, B-175 |
| W3 | Relationship + stance model: marriage dynamics + five-axis partner stances (F.8) + wife stance axes, stance-influence mechanics, runaway/addiction dynamics (F.9) + gap-analysis scope: other-man axes, supporting-cast stances + leak channels, attachment/power/history, guilt/relapse/reclaim loops, conflict rules (F.10) + marital intimacy subsystem (sex-life state, per-partner satisfaction, desires/fantasies/limits; F.12), needs-fulfillment computation, collusion propositions, post-reality re-evaluation (Part 1b requirements 9-10 + 12) | large | W2, W8 |
| W4 | Event generator: stochastic causal happenings | medium | W1 |
| W5 | Pacing as generation control (word target enforcement, post-generation checks) | medium | W2, B-173 |
| W6 | Themes as tendencies: FULLY RETIRE phase lifecycle, theme machine, and locks (retirement blast-radius inventory required - see Part 7) | large | W2-W4 |
| W7 | Character Actor Model + interrogation surface: per-actor memory + omniscient character interrogation (repurpose the existing system-help chat; Part 1b requirement 2; design in `DESIGN-QUESTIONS-2026-11-02.md` section C). NOTE: includes RAG infrastructure build-out - embedding provider selection (UI-backed), vector storage, indexing jobs, retrieval tuning - the repo has none today | large | W8, W3, B-174 |
| W8 | Perception + epistemic model: multi-level knowledge (who knows what, who knows who-knows, who pretends), pretence stances, discovery as a branch not an end (Q3 core + Part 1b requirement 8) | large | B-169 (spatial), B-174 |
| W9 | Motivation/plausibility model: reason catalog + progress tracks + plausibility gate (Part 1b requirement 5; design doc F.3). Deadlock handling: reason seeding + escalating pressure budget (decided 2026-11-03) | large | W8, W3, B-175 |
| W10 | Cast + pairwise compatibility model: unlimited other-man/supporting characters, click/clash dimensions (Part 1b requirement 6; design doc F.4). Includes per-turn rendered-cast cap + dossier compression tiers (round-3 A4) | large | W1, W8 |
| W11 | Session genesis: LLM-driven setup wizard - coherence gap analysis (origins, backstory, reasons, cast), operator Q&A with suggested answers, session-seed generation, fail-fast validation (Part 1b requirement 11; design doc F.11) | large | W1, W9, W10, B-174 |

Part 9b ownership map (round-3 B7): prompt-budget eviction -> W1/W2/W7 (every prompt-touching
spec); anti-thrashing -> W2; semantic-taxonomy sufficiency -> W9 (reason events) + W8 (facade
events); run-completion -> W2 (+ B-173 clock mechanics); steering UX -> W2; image-toolchain
coupling -> W2 + W6; parity metrics -> W2 + W5; config-surface sizing -> every spec; replay ->
B-173 + W1; observability -> W1/W2/W8 + B-175; acceptance criteria -> every spec; cheap-path
costing -> every spec.

## Part 8b - Workstream catalog (round 4, binding)

| WS | Backlog | Title | Absorbs | First slice | Full depth |
|---|---|---|---|---|---|
| S0 | B-171, B-172, B-176 | Stabilize: fallback fix, green baseline, fallback audit + architecture guard test | - | S0 | S0 |
| W0 | B-177 | Live multi-turn session harness + metrics + per-role model qualification | E13/E17, CorpusRunner verification task | S1 | every slice |
| V1 | B-178 | Wizard-of-Oz validation experiment | - | S1 | S1 |
| - | B-179 | Drama Engine walking skeleton (integration slice) | Minimal subsets of W1, W2, W3, W5, W12-W16 | S2 | S2 |
| W1 | B-188 | World model (clock, presence, schedules, world objects, timeline) | Old W1, B-173 implementation | S2 | S5 |
| W2 | B-186 | Storylet director (selection, checks, contracts, progression, pressure, intensity executor, steer, completion) | Old W2, W4, F.2 curves, B-175 engine-originated milestones | S2 | S4 |
| W3 | B-187 | Unified social-state model | Old W3, W8, W9, W10; F.7-F.12 | S2 | S3 |
| W5 | B-185 | Render contract + verifier + repair loop | Old W5 | S2 | S4 |
| W6 | B-191 | Legacy cutover (deprecation) and eventual purge | Old W6 + H1 surfaces | S9a | S9b |
| W7 | B-190 | Interrogation v1 (FTS5 first) | Old W7 | S7 | S7 |
| W11 | B-189 | Session genesis v1 | Old W11 (reduced) | S7 | S7 |
| W12 | B-180 | Extraction v2 | Legacy semantic inference role | S2 | S3 |
| W13 | B-181 | Step journal, replay, edits, forks, RNG streams, retention | E16 | S2 | S6 |
| W14 | B-182 | Condition/Effect Language + catalogs + validators + guided editors (ARCHITECTURE-V2 section 18.1) + import | E14 config surfaces | S2 | S6 |
| W15 | B-183 | Actor views + channelled rendering + Drama prompt builder + Drama workspace UI | Layer 3 | S2 | S4 |
| W16 | B-184 | Hard content boundaries | Deal-breakers, character hard limits | S2 | S4 |
| W17 | B-192 | Legacy content migration + seed content pack + first-run seeding (`CONTENT-MIGRATION-PLAN.md`, round 4b) | Phase D, E15 | S2 | S8 |

Merged: old W4 -> W2; old W8 -> W3 + W15; old W9 -> W3 + W2; old W10 -> W3 + W2 + W15.

---

## Part 9 - Open questions for the operator

Full options, pros/cons, expected results, and recommendations for every question below and for
the Part 9b design questions are in `DESIGN-QUESTIONS-2026-11-02.md`. Q2 is answered (hybrid,
adopted 2026-11-02). The new operator requirements (timelines, actor model, intensity
laddering) are analyzed in sections B/C/D of that doc.

1. Turn-based vs continuous world clock? (Turns make simulation easier; a clock changes how
   mundane life renders.)
   DECIDED 2026-11-02: continuous world clock (design doc E1, Option B). The definition of a
   turn will be redefined to fit the clock; split into its own research item B-173.
2. Should the director PLAN (LLM-generated arc outlines, cached) or stay REACTIVE (state ->
   next-beat choice)? Planning gives real story; reactive gives cheaper surprise.
   **Proposed answer (adopted by operator 2026-11-02, Option 4 of the review): hybrid** -
   reactive per-turn beat choice from structured state, with an optional LLM-generated arc
   outline cached and refreshed every K turns or on major events. Bounds added LLM cost while
   keeping story shape.
3. How much autonomy for the husband-as-character? His ignorance/discovery arc is usually the
   emotional engine of NTR/cuckold setups - should the director manage it explicitly?
   DECIDED 2026-11-02: emergent discovery (design doc E3, Option B) is a CORE requirement to be
   implemented properly. Character reactions must be per-character and dynamic (perception +
   disposition + stats driven), never scripted.
4. Keep the 6-phase scaffold as a theme-authored OPTION rather than the universal skeleton?
   DECIDED 2026-11-02: fully retire the scaffold (design doc E4, Option C). Legacy compatibility
   is not a concern; existing RP content may be purged (dev POC posture).
5. Event-generator configurability: global weights, per-scenario weights, or both?
   Recommended: both, with per-scenario overrides winning over global defaults (design doc E5).

---

## Part 9b - Cross-model review findings (folded 2026-11-02)

A second model independently reviewed this doc, spot-verified its factual base against the tree
(active-scenario lock, manual-override lock, 0.70 threshold, minIxns guard, 22 slot files), and
confirmed the base holds up. Full review record: `REVIEW-cross-model-2026-11-02.md` in this
folder. A second review round (same day) covered the round-2 operator decisions and the design
doc; record: `REVIEW-cross-model-2026-11-02-r2.md`. Its consistency and ownership findings are
folded into Parts 6/7/8; the open micro-decisions from that round are listed at the end of this
part. Corrections already applied in-place: the FinalInstruction recency wording (2.4 and
4.3a) and the no-fallback violation flag (4.3b).

Open design questions the review raised - every child item's design spec must now answer the
relevant ones:

- **LLM-call budget per turn.** The current turn fires up to ~7 auxiliary LLM calls (actor
  selection, ordering, semantic inference, auto-steer, location detection, decision points) plus
  N actor responses plus the narrative close. The director adds planning, beat resolution, and
  relationship updates. Each stage must state latency/cost ceilings; shadow mode explicitly
  doubles the per-turn pipeline.
- **Prompt-budget eviction.** MaxPromptChars is 35000 and Zone B (history, memory) trims first.
  Layer 1+2 state wants prompt real estate: define what gets evicted when director/world/
  relationship state grows, or "no story" is fixed at the cost of continuity.
- **Anti-thrashing design for lock removal.** The active-scenario lock + hysteresis
  (ConsecutiveLeadCount, SelectionMinimumTurns) exist to stop theme oscillation. The director
  replacement needs an explicit anti-thrashing design (commit windows, switch costs, cooldowns).
- **Semantic-event taxonomy sufficiency.** The relationship model (W3) needs trust/guilt/
  resentment/distance signals; the current event taxonomy is sized for 5 stats and theme scores.
  W3 may secretly require semantic-inference redesign - re-scope W3 accordingly.
- **Run-completion semantics.** Auto-play ends on "themes complete or max turns." Once themes
  are tendencies and the director owns progression, what ends a run must be redefined.
- **Steering UX through the director.** Today /steer and UserDirectionSlot talk directly to the
  prose layer. With a director in between, a steer must mutate the plan, be interpreted by the
  director, or bypass it. Same question for /nextphase now that phases are retired.
- **Image-toolchain coupling.** Scene images are generated from beat analysis
  (`SceneImageBeatAnalysisService`). Verify what the director's redefinition of "beat" does to
  the beat->image pipeline's input semantics before claiming the toolchain is untouched.
- **Parity definition for shadow-mode removal.** "Parity proven" needs metrics, an eval harness,
  and acceptance criteria; `DreamGenClone.CorpusRunner` (CorpusBenchmarkRunner /
  CorpusExpectationEvaluator) is the obvious vehicle.
- **Stage 0: green baseline + fallback fix.** The known baseline is 28 failing tests. Fixing the
  0.70 no-fallback violation and formally greening/excusing the baseline must happen before epic
  work lands, or "all tests green" is unenforceable.
- **Config-surface inventory and sizing.** Every new control (schedule templates, event weights,
  seeds, relationship dimensions, director tendencies, beat taxonomy, pacing enforcement
  thresholds) must be DB-persisted and UI-backed. This is plausibly more UI work than any recent
  backlog item; size it per stage.
- **Theme data-migration plan.** Existing phase-guidance prose is script content, not tendency
  data. DECIDED 2026-11-02: legacy is not a concern and existing RP content may be purged, so
  the plan is new-format-only going forward; no dual-format support or conversion tooling
  required.
- **Determinism/replay requirement for Layer 1.** Seeded RNG with seed persistence and
  replayability is required (the rp-session-debug workflow depends on reproducible sessions).
- **Measurable acceptance criteria for the epic.** Examples: ending diversity (N identical runs
  -> M distinct resolution categories), off-screen characters appearing in prose without being
  selected, word-target adherence within X%. Without these the verdict and Stage 5 parity are
  unfalsifiable.
- **Cheap-path costing.** Several dislikes have proximate fixes inside the current architecture
  (encounter-threshold config, position-2+ pacing coverage, a stochastic world-event injector
  into existing slots, a high-switch-cost soft lock). The epic must show why the director path is
  worth its cost relative to these; staging options are recorded in the review file pending the
  operator's decision.
- **Scripted-vs-emergent boundary (round-2 A2).** The director may schedule world events,
  pressures, and coincidences, and the arc outline may contain checkpoints; discovery and
  per-character reactions must emerge from the perception model and are never scripted. W2 and
  W6 specs must not re-litigate this.
- **Perception model ownership (round-2 B1).** The perception model is the load-bearing wall of
  the Q3 core decision; it now has its own workstream (W8) instead of hiding inside W7.
- **B-173 gate criteria + fallback (round-2 B4).** B-173 is the epic's single point of failure;
  its research brief (decision criteria, documented Option-C-hybrid fallback, and the full
  turn-denominated machinery inventory) is in
  `specs/Planning/B-173-continuous-world-clock-research/README.md`.
- **RAG infrastructure is greenfield (round-2 B2).** The repo has no embedding/vector/search
  infrastructure; W7's scope includes building it (provider selection, storage, indexing jobs,
  retrieval tuning), not just consuming it.
- **Scaffold-retirement blast radius (round-2 B3).** Retirement touches code + schema + tests,
  not just theme content; the inventory requirement is in Part 7's Replace/retire list and is a
  W6 spec deliverable.
- **Open micro-decisions (round-2 Option 5, DECIDED 2026-11-02):** (1) the system-help
  assistant SURVIVES alongside the character interrogation surface (the chat offers both modes;
  help content stays available); (2) auto-steer MERGES into the director's analysis call (one
  call produces beat choice + steer text; no separate per-turn steer LLM call). Live-session
  interrogation isolation is recorded as a rule: interrogation reads a consistent snapshot of the
  last completed turn, never mid-turn state.
- **Knowledge-scoped rendering (round-3 A1).** POV prompts render per-actor epistemic facts;
  the narrative close renders only common knowledge. Scoping rules are a W8 deliverable; the
  README's Layer 3 now carries the affected slot list.
- **Plausibility deadlock (round-3 A2, DECIDED 2026-11-03).** Every scenario ships at least
  one seeded reason, AND the pressure budget escalates the longer the deadlock lasts (stronger
  coincidences/opportunities). No silent "she never crosses" ending unless explicitly authored.
- **Steer-vs-director authority (round-3 A3, DECIDED 2026-11-03).** Steer ALWAYS wins: when
  an operator steer contradicts the plausibility gate, the director rationalizes a reason
  retroactively - the conflict becomes a feature that feeds the plausibility story.
- **Interrogation canon semantics (round-3 B6, DECIDED 2026-11-03).** Answers are READ-ONLY:
  they never mutate world/perception state on their own. The operator can deliberately inject
  an answer as steering via an explicit "inject as steer" action.
- **Unlimited cast vs prompt budget (round-3 A4).** Per-turn rendered-cast cap with relevance
  ranking + dossier compression tiers (present / involved / background / name-only).
- **Epistemic + compatibility data growth (round-3 A9).** Knowledge rows (facts x pairs x
  levels x stances) and N^2 compatibility rows must join the E14 config-surface and persistence
  sizing.
- **Statistical parity (round-3 B4).** With temperature 0.7, old-vs-new parity is measured as
  N-run distributions per metric (ending diversity, word-target adherence), not golden diffs;
  deterministic replay applies to sim/perception layers only.

### Round-4 entries (2026-11-03, all accepted; record: `REVIEW-architecture-2026-11-03-r4.md`)

- **Agency locus (C1).** The engine decides load-bearing outcomes with seeded checks before generation; the prose
  model renders under beat contracts; a verifier and repair loop enforce them (A-01, A-02).
- **Evaluation vehicle (C2).** CorpusRunner cannot run RP sessions; the W0 harness (B-177) and the V1 Wizard-of-Oz
  experiment (B-178) come first. "Statistical parity" is replaced by superiority gates; no shadow mode (A-14, A-15).
- **Knowledge (H3).** Per-actor views + public/covert/private render channels replace the common-knowledge-only
  close; the reader transcript stays omniscient and is never fed to characters (A-03).
- **Extraction (H4).** Global fact-type catalog; load-bearing extraction is synchronous inside the step (A-09).
- **State model (H6, H8).** One social-state ontology; the 5 stats are not used by the Drama Engine; beliefs are
  truth-valued (lies create false beliefs); one Condition/Effect Language (A-05, A-06, A-07).
- **Progression (H7).** Instances per role binding, re-entrant episodes, kinds as config, one arbitration rule (A-08).
- **Journal (H9, H14).** Replay = deterministic layers over the journaled LLM outputs; edits truncate; forks branch (A-10).
- **Steer (H10).** Steer is realized as `Steer`-provenance facts that fire the same hooks; rationalization is bounded
  and provenance-tagged (A-12b).
- **Deadlock (H11) - amends the round-3 A2 decision.** Pressure is bounded; a computed "resisted" branch opens when
  it is spent; crossing propensity is a session control; every scenario still ships at least one seeded reason (A-11b).
- **Content boundaries (H12).** Hard deal-breakers stay hard filters; never weights; steer cannot override (A-11).
- **No-fallback baseline (H13).** Stage 0 adds B-176: full audit + architecture guard test (A-16).
- **Implementation approach.** Strangler "Drama Engine" module (A-13); own section builder instead of the legacy
  22-slot builder (A-28); evidence-gated slices S0..S9 (A-15); auto-applied agent instructions for the module (A-30).

### Round-4b entries (2026-11-03, operator decisions + content gap)

- **Operator decisions O-1..O-9 recorded** (ARCHITECTURE-V2 section 2.3). Gates are binary checks plus an operator
  play test (A-34); every Drama role is seeded to DeepSeek flash through Model Manager (A-33); the render channel
  format is architect-owned configuration (A-35); cutover deprecates first and purges later (A-36); the epic is built
  on a dedicated branch (A-37).
- **Content and UI completeness gap (X1, raised by the operator).** Confirmed: the round-4 plan had no path for the
  existing content into the new engine, no first-run requirement, and a wireframe-risk generic editor. Closed in
  design: the legacy content is migrated per the fate map in `CONTENT-MIGRATION-PLAN.md` (A-31), every catalog kind
  gets a guided editor (A-32, section 18.1), seeding is an idempotent data migration (A-33), and a new session must
  run on first start for every existing scenario (I-15..I-17). D-03 is amended and E15 is superseded (D-22).

### Round-4c entry (2026-11-03, "is it the old system renamed?")

- **Script re-entry (X2, raised by the operator).** Confirmed in part: the run-time loop is new, but the story layer
  had re-created the phase script - progression stages mapped 1:1 from the legacy phases, storylets gated on the
  stage, a pressure timer, gate rules as preconditions, the beat sheet as a chain, and directive prose in contracts.
  Fixed: arcs observe and never steer (A-38); character intentions drive selection and tendencies are capped biases
  (A-39); counters and thresholds are never causes (A-40); escalation and intensity come from the situation, with the
  gradual build kept by causal prerequisites and the timeframe envelope (A-41); several endings per arc (A-42);
  moment-only contracts (A-43); and a headless simulator proves divergence on every build (A-44, NS-1..NS-8).

### Round-4d entry (2026-11-03, "did we throw away the original design?")

- **Character model and genesis diluted (X3, raised by the operator).** The original requirements all stand (Part 1b
  requirements 2, 4, 6, 9-13; DESIGN-QUESTIONS F.4, F.5, F.10-F.12). Lost after round 4: the dedicated design round
  the operator directed in F.11, genesis as the session start (cut to a late, optional v1), the character fields in
  the contracts, and a field-level look at the 46 profiles. Restored: genesis is the mandatory session start and
  individualizes every session (A-45, A-46, I-19); the character, relationship, and sexual-self model gets its own
  design round, B-193, with the analysis of all 46 profiles, before the data model freezes (A-47).

## Part 10 - How to review this epic (for other models)

- ROUND-4: critique `ARCHITECTURE-V2.md` (binding) rather than Part 6; the remaining bullets below apply to the
  as-built analysis in Part 2.
- Verify line numbers with the current tree (they may drift); every claim cites the method name,
  so grep by method name is reliable.
- Cross-check the slot table against `RolePlayPromptBuilder.GetExpectedZone/GetExpectedOrder`.
- Check the `pacing-directive-findings.instructions.md` and note the deltas listed in 2.9 before
  trusting historical docs.
- To inspect live prompt text, use the RP session debug tooling (`rp-session-debug` skill) and
  `RolePlayDebugEvents` (full prompt text stored per interaction).
- Critique the TARGET architecture (Part 6) rather than re-deriving the current state; Part 2
  exists to make that unnecessary.

---

## Appendix A - Remaining analysis queue (working punch-list)

Created 2026-11-03. This is the LIVE list of what still needs analysis or decision. Update it
in place as items complete: mark items DONE with a date, do not delete them. The phased path
from here to implementation (research trio -> data model -> seed/authoring plan -> W-specs ->
ordering decision -> gated implementation, plus the review and code-analysis strategy) is in
`EXECUTION-PLAN.md`.

### A. Research items - designed, not yet executed (the three gates; run in parallel)

- [x] B-173 continuous world clock / turn redefinition — DONE 2026-11-03: Option B adopted, turn = duration step; spec `specs/Planning/B-173-continuous-world-clock-research/DESIGN-SPEC.md`.
- [x] B-174 Actor Model A vs B — DONE 2026-11-03: Option B (hybrid actor-as-data + RAG + chat) adopted; spec `specs/Planning/B-174-character-actor-model-research/DESIGN-SPEC.md`.
- [x] B-175 milestone achievement evaluation — DONE 2026-11-03: evaluator schema + signal fusion + authority split; spec `specs/Planning/B-175-milestone-achievement-evaluation/DESIGN-SPEC.md`.

### B. Unresolved operator decisions

- [x] Q5: event-generator configurability - RESOLVED 2026-11-03 (round 4, A-20 / D-14): catalog entries carry a global or scenario scope; inheritance is explicit.
- [x] Timeline end behavior - RESOLVED: E4 hybrid adopted in B-173 section 3.4 (D-15).
- [x] Stage 2 ordering decision - SUPERSEDED 2026-11-03 by evidence-gated slices S0..S9 (A-15, `EXECUTION-PLAN.md`).
- [x] B-172 scope - DECIDED 2026-11-03 (O-1): the 28 tests are formally excused (skipped with a reason) and marked to be purged.
- [x] Round-4 open decisions O-2..O-9 - DECIDED 2026-11-03 (`ARCHITECTURE-V2.md` section 2.3).

### C. Workstreams without design specs (scoping queue: B-173 -> B-174 -> B-175 -> W1 -> W8 -> W2 -> W9/W10/W3/W4/W5 -> W6 -> W7)

> ROUND-4: this queue is SUPERSEDED by the workstream catalog (Part 8b) and the slices in `EXECUTION-PLAN.md`.
> W-specs are replaced by slice specs (`SLICE-Sx.md`) produced by the implementation-planning session. The items
> below remain a checklist of content the slice specs must cover.
> ROUND-4d: the W9, W10, and W11 items (reasons, compatibility and origins, session genesis) are the dedicated design
> round B-193 (`specs/Planning/B-193-character-relationship-genesis-model/README.md`).

- [ ] W1 world simulation: schedule schema, timeframe profiles, timeline cursor, off-screen computation rules; scenario-relative mundane rhythms (F.12).
- [ ] W8 epistemic + perception: proposition catalog, suspicion-update rules, pretence derivation, branch-outcome selection, perception scopes via B-169 line-of-sight.
- [ ] W2 director: outline schema + refresh policy, beat taxonomy, the three steering tiers.
- [ ] W9 motivation model: reason-catalog content (mine seduction.md + character-stat-presets.md), entry conditions, progress measurement, path-selection biasing.
- [ ] W10 compatibility: dimension definitions, click/clash thresholds, drift recomputation; relationship-origin axis as scenario character data (best friend / acquaintance / coworker / friend's husband / random); OtherMan strategy axis (pursuer vs opportunist).
- [ ] W11 session genesis: LLM-driven setup wizard - gap analysis (origins, backstory, reasons, cast), operator Q&A with suggestions, session-seed generation, fail-fast validation, low-friction defaults (design doc F.11).
- [ ] W3 relationship + stance model: dimensions + update rules from semantic events; husband five-axis stances (F.8); wife stance axes + stance-influence mechanics + runaway/addiction dynamics (F.9); gap-analysis scope (F.10): other-man axes + entanglement, supporting-cast stances + leak channels, attachment/power/backstory, guilt/relapse/reclaim loops, conflict rules, stance x intensity/image/actor-selection wiring; marital intimacy subsystem (sex-life state, per-partner satisfaction, desires/fantasies/limits; F.12); needs-fulfillment computation; post-reality re-evaluation.
- [ ] W4 event generator: event-template schema, weights + precedence, surprise budget.
- [ ] W5 pacing-as-generation-control: word-target enforcement, post-generation checks, Tempo -> clock mapping.
- [ ] W6 scaffold retirement: full blast-radius inventory (code + schema + 15+ test files), completion-path re-anchoring.
- [ ] W7 interrogation + actor memory: RAG stack selection (embeddings provider, vector store), the 3 answer modes (omniscient / perception / facade).

### D. Cross-cutting design questions not yet answered

> ROUND-4 resolutions (2026-11-03): taxonomy extensions -> global `FactType` catalog (A-09); session-memory
> re-keying -> journal + views + step/clock windows (A-10, ARCHITECTURE-V2 section 12.2); rung schema ->
> `IntensityRung` catalog kind; escalation-curve format -> replaced by `ProgressionDefinition` + storylets (A-04,
> A-08); tendency bundles -> `TendencyBundle` catalog kind; observability shapes -> ARCHITECTURE-V2 section 21;
> E17 thresholds -> replaced by binary gate checks (O-3 decided, A-34); CorpusRunner capability -> DONE, it cannot run RP sessions (W0 harness
> B-177 instead); interrogation snapshot -> last committed journal step; cheap-path kill criteria -> superseded
> (strangler + slices); "what counts as perceived" -> channels + presence/line-of-sight + told facts + noticing
> checks (ARCHITECTURE-V2 section 12.1).

- [ ] Semantic taxonomy extensions: reason events (neglect-felt, suffocation-felt, ...) and facade/pretence events (husband-pretends-ignorant, facade-holds/cracks, ...).
- [ ] Session-memory re-keying: encounter summaries and memory tiers from phases to arc/encounter events.
- [ ] Intensity ladder rung schema (D.2): entry/exit criteria, per-rung directives.
- [ ] Escalation-curve authoring format (markdown template analogous to theme-template.md).
- [ ] Tendency-bundle authoring + versioning format (replaces the v2/v3/v4 theme-clone loop).
- [ ] Observability record shapes for director/sim/perception/milestone decisions.
- [ ] E17 acceptance-metric thresholds (ending diversity, discovery rate, plausibility-gate pass rate, curve adherence).
- [ ] CorpusRunner capability verification: can it drive multi-turn live-LLM runs for N-run diversity? Else scope a replay harness.
- [ ] Interrogation snapshot mechanics under a continuous clock.
- [ ] Cheap-path candidates' kill criteria (position-2+ pacing, stochastic event injector, soft-lock relaxation).
- [ ] "What counts as perceived" input channels to the perception model (line-of-sight + events + told-information + evidence objects).

### E. Content work (after formats exist)

- [ ] Re-author the 13 enabled themes as tendency bundles + escalation curves (fresh authoring; purge is approved).
  ROUND-4: now W17 / B-192 - tendency bundles + storylets + progression definitions (curves are derived, A-26).
  ROUND-4b: not fresh authoring - the content is MIGRATED from the legacy data per the fate map in
  `CONTENT-MIGRATION-PLAN.md`, slice by slice, with guided editors (A-31, A-32, I-15).

### F. Round-4 items (2026-11-03)

- [x] Round-4 architecture review accepted - `REVIEW-architecture-2026-11-03-r4.md`.
- [x] `ARCHITECTURE-V2.md`, `FINDINGS-REMEDIATION-PLAN.md`, `IMPLEMENTATION-HANDOFF.md` written; `EXECUTION-PLAN.md` rewritten; DESIGN-QUESTIONS section G; B-173/B-174/B-175 amendments; backlog B-176..B-192.
- [x] Operator decisions O-1..O-9 - DECIDED 2026-11-03 (round 4b).
- [x] Content and UI completeness gap (X1) closed in design - `CONTENT-MIGRATION-PLAN.md` + A-31..A-37 + I-15..I-17 (round 4b).
- [x] Script re-entry under new names (X2) closed in design - A-38..A-44 + I-18 + no-script checks NS-1..NS-8 (round 4c).
- [x] Character model and genesis restored (X3) - A-45..A-47 + I-19; B-193 brief with the analysis of all 46 profiles (round 4d).
- [x] B-193 operator decisions recorded 2026-11-03 (O-11..O-16).
- [x] B-193 `DESIGN-SPEC.md` written 2026-11-03 - `specs/Planning/B-193-character-relationship-genesis-model/DESIGN-SPEC.md`.
- [x] B-193 spec accepted by the operator 2026-11-03 (O-19; G1 check 3).
- [x] Implementation plans approved by the operator 2026-11-03 (O-19).
- [x] P1 `DATA-MODEL.md` (draft 2026-11-03; the S2 subset freezes at G1).
- [x] P2/P3 slice specs and task lists for S0, S1, S2 (2026-11-03).
- [x] P4 `CONTENT-S2.md` and P5 `EDITORS-S2.md` (2026-11-03).
- [x] P6 backlog rows moved to `planned` (2026-11-03).
- [ ] Gates G0, G1, G2, G3.

### How to use this appendix

- Items complete when their deliverable exists and is linked here (research spec, design spec, or operator decision recorded with a date).
- Research items (A) produce design specs in their own `specs/Planning/B-XXX-*/` folders.
- W-specs (C) live in this epic folder (or their own folders once split into backlog items); each must answer its applicable Part 9b questions and D-items, include cheap-path costing, and list acceptance criteria.
- Nothing below the RP-engine change gate is touched until its item is DONE and the operator approves the plan.
