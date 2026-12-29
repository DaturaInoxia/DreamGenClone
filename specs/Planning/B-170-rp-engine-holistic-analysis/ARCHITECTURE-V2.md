# B-170 - Drama Engine Architecture v2 (round 4)

| Field | Value |
|---|---|
| Epic | B-170 (RP engine holistic re-architecture) |
| Status | **ACCEPTED 2026-11-03** - architect-owned design (operator delegation 2026-11-03) |
| Supersedes | Epic `README.md` Part 6 (target architecture) and Part 8 (workstreams) wherever they conflict; amends `DESIGN-QUESTIONS-2026-11-02.md` (see its section G) and the B-173/B-174/B-175 design specs (see their "Round-4 amendments" sections) |
| Inputs | `REVIEW-architecture-2026-11-03-r4.md` (findings C1-L3, all accepted), README, DESIGN-QUESTIONS, THEME-DATA-INVENTORY, B-173/B-174/B-175 specs, live code verified 2026-11-03 |
| Companions | `CONTENT-MIGRATION-PLAN.md` (legacy content -> Drama catalogs; first-run completeness), `FINDINGS-REMEDIATION-PLAN.md` (per-finding plan), `IMPLEMENTATION-HANDOFF.md` (brief for the implementation-planning session), `EXECUTION-PLAN.md` (phases, slices, gates) |
| Round 4b | 2026-11-03: operator decisions O-1..O-9 recorded (section 2.3); content and UI completeness gap closed (A-31..A-37, I-15..I-17) |
| Round 4c | 2026-11-03: "no script" correction (finding X2): arcs observe and never steer; character intentions drive selection; counters and thresholds are never causes; escalation and intensity come from the situation; several endings; moment-only contracts; headless no-script proof (A-38..A-44, I-18) |
| Round 4d | 2026-11-03: character model and session genesis restored (finding X3): genesis is the mandatory session start and individualizes every session; the character, relationship, and sexual-self model gets its dedicated design round, B-193, before the data model freezes (A-45..A-47, I-19) |
| Round 4e | 2026-11-03: second operator decision set O-10..O-18 recorded (section 2.3): plan format, the six B-193 answers, live-run machine, epic branch |
| Plans | 2026-11-03: planning deliverables written - `DATA-MODEL.md` (P1, draft; S2 subset freezes at G1), `SLICE-S0/S1/S2.md` + `TASKS-S0/S1/S2.md` (P2, P3), `CONTENT-S2.md` (P4), `EDITORS-S2.md` (P5), and the B-193 `DESIGN-SPEC.md`. The operator accepted the B-193 spec and approved the plans the same day (O-19). Clarifications from planning are marked "(planning 2026-11-03)" below |
| Code gate | The RP-engine change gate applies to every implementation slice: root cause / plan + blast radius + explicit operator go-ahead before code. Drama Engine files are RP-engine files. |

---

## 0. How to use this document

- Authority order when documents disagree: **this document** > `CONTENT-MIGRATION-PLAN.md` > `FINDINGS-REMEDIATION-PLAN.md` > README Parts 6-8 >
  DESIGN-QUESTIONS > B-173/B-174/B-175 specs (as amended) > earlier review records.
- This document defines WHAT is built, the contracts between components, and the invariants. It does not define tasks
  (`SLICE-Sx.md` / `TASKS-Sx.md`) or column-level schema (`DATA-MODEL.md`, section 20).
- Names marked *(proposed)* are recommendations for the implementation-planning session; everything else is decided.

## 1. What changed in round 4 (summary)

The prior target kept the current loop - the prose model decides what happens over an omniscient shared transcript,
and asynchronous, theme-scoped extraction reads it back - and only replaced theme prose with director prose. Round 4
changes the loop itself:

1. **The engine decides load-bearing outcomes before generation** (seeded checks over computed propensities).
2. **The prose model renders under a per-position beat contract**, a **verifier** checks it, a bounded repair loop fixes
   it, and deviations follow an explicit per-class policy.
3. **Every character prompt is built from that character's view**; render output is split into public / covert /
   private channels; the reader transcript stays omniscient and is never fed raw to characters.
4. **Layer 2 is a deterministic storylet director** (authored situations with preconditions, roles, checks, effects).
5. **One social-state model** and **one Condition/Effect Language (CEL)**; the 5 legacy stats are not used.
6. **A step journal** is the source of truth for replay and transcript edits.
7. **The new engine is built as a separate module ("Drama Engine")** next to the legacy pipeline, and the legacy
   pipeline is retired wholesale at cutover.
8. **Evidence first**: a live session harness and a Wizard-of-Oz validation experiment run before the data model freezes.
9. **Content ships with the engine (round 4b)**: the legacy content is migrated into the Drama catalogs as part of the
   epic, every catalog kind has guided editors, and a new session runs on first start with no one entering data.
10. **No script (round 4c)**: the story is not a track. Character intentions and world events propose situations,
    seeded checks over state decide outcomes, and arcs are recognized from what happened - they never decide what
    happens next. A headless simulator proves it on every build (I-18, A-38..A-44).
11. **Characters are people, and every session builds its own world (round 4d)**: session genesis runs at every
    session start, finds the gaps, proposes or asks, and individualizes backstory, origins, sex life, desires,
    fantasies, limits, and click. The character, relationship, and sexual-self model is designed in its own round
    (B-193), as the operator directed in DESIGN-QUESTIONS F.11 (A-45..A-47, I-19).

## 2. Decision register

### 2.1 Carried decisions (rounds 1-3) and their status after round 4

| ID | Decision | Origin | Status after round 4 |
|---|---|---|---|
| D-01 | Scope before order | Operator 2026-11-02 | Superseded by A-15 (evidence-gated slices) |
| D-02 | Director = hybrid (reactive beats + cached LLM outline) | Operator 2026-11-02 (Q2) | Amended by A-04: deterministic storylet director; the optional LLM outline only biases salience |
| D-03 | Legacy is not a concern; RP content may be purged | Operator 2026-11-02 | **Amended (round 4b)**: legacy code, tables, and formats are retired (deprecated first, purged eventually); legacy CONTENT is migrated into the Drama catalogs (A-31) |
| D-04 | Continuous world clock; turn = duration step | Operator 2026-11-02; B-173 | Active; built incrementally (minimal clock in S2, schedules/objects in S5); replay per A-10 |
| D-05 | Emergent discovery; per-character dynamic reactions | Operator 2026-11-02 (Q3) | Active; mechanism = seeded noticing checks + belief revision (A-07) |
| D-06 | Retire the 6-phase scaffold, gates, theme machine, locks | Operator 2026-11-02 (Q4) | Active; extended to the four H1 surfaces; executed at cutover (W6) |
| D-07 | Actor model Option B (actor-as-data + memory + chat) | B-174 | Active, amended: actor views + render channels (A-03); FTS5-first retrieval (A-19) |
| D-08 | System-help assistant survives next to interrogation | Operator 2026-11-02 | Active |
| D-09 | Auto-steer merges into a director analysis call | Operator 2026-11-02 | Amended: steer suggestions = top eligible storylets (deterministic, no LLM call); free-text steer remains |
| D-10 | Interrogation reads the last completed step snapshot | Round 2 | Active |
| D-11 | Deadlock: >=1 seeded reason + escalating pressure; never-crosses only when authored | Operator 2026-11-03 (round-3 A2) | **Amended by A-11b and A-40**: pressure is bounded character state (no director budget or step counter); "resisted" is the refuse outcome of a check; crossing-propensity session control; >=1 seeded reason per scenario remains |
| D-12 | Steer always wins; retroactive rationalization | Operator 2026-11-03 (round-3 A3) | Active; mechanism amended by A-12b; hard content boundaries still win over steer (A-11) |
| D-13 | Interrogation read-only + explicit inject-as-steer | Operator 2026-11-03 (round-3 B6) | Active; injected facts enter the target character's beliefs only unless broadcast is chosen explicitly |
| D-14 | Event configurability: global + per-scenario | Recommendation (Appendix A, pending) | Resolved by A-20: catalog entries carry a scope; inheritance is explicit |
| D-15 | Timeline end: E4 hybrid (timeline end OR arc resolution; extend) | B-173 section 3.4 | Active |
| D-16 | Stage 2 ordering decision after scoping | Operator 2026-11-02 | Superseded by A-15 |
| D-17 | B-171 fix the 0.70 fallback; B-172 green the baseline | Operator 2026-11-02 | Active; both join slice S0 with B-176 |
| D-18 | Theme-profile tiers become tendency priorities (weights) | README Part 7 | Amended by A-11: HardDealBreaker stays a hard boundary; other tiers become tendency weights |
| D-19 | B-034 willingness block retires into the plausibility model | Round-3 A7 | Active; the Drama Engine never ports it |
| D-20 | Decision points absorbed by the director | README Part 7 | Active; outcome checks (A-01) replace decision points |
| D-21 | 5 stats are one-way inputs to relationship dimensions | Round-3 A5 | Superseded by A-05: the 5 stats are not part of the Drama Engine |
| D-22 | Theme data migration: new-format-only, no conversion tooling (E15) | Operator 2026-11-02 | **Superseded (round 4b)** by A-31: conversion tooling and the migrated content pack are epic deliverables |

### 2.2 Round-4 architect decisions (accepted 2026-11-03)

| ID | Decision | Resolves |
|---|---|---|
| A-01 | The engine decides load-bearing outcomes (section 5 outcome classes) with seeded checks before generation | C1 |
| A-02 | Per-position beat contract + verifier + bounded repair loop + per-class deviation policy; never silent acceptance | C1 |
| A-03 | Actor views + render channels (public / covert / private); reader transcript omniscient and never fed raw to a character | H3 |
| A-04 | Deterministic storylet director; absorbs the event generator (old W4), escalation curves (F.2), and engine-originated milestones (B-175). **Round 4c: curves are removed, not absorbed - the director arranges situations proposed by character intentions and the world (A-38, A-39)** | Q2, C1 |
| A-05 | One social-state ontology; the 5 legacy stats are not used by the Drama Engine | H6 |
| A-06 | One Condition/Effect Language (CEL) for every catalog predicate and effect; guided editors (A-32; round 4b replaced "one generic catalog editor"); markdown import | H6, E14 |
| A-07 | Beliefs carry a believed value (may be false), confidence, level 0..2, pretence; level 3 deferred | H8, F.7 |
| A-08 | Progression instances per role binding; re-entrant episodes; milestone kinds are config; one arbitration rule. **Round 4c (A-38): progressions become arc recognizers that observe facts; they never gate selection** | H7 |
| A-09 | Extraction v2: global fact-type catalog; load-bearing categories run synchronously inside the step | H4 |
| A-10 | The step journal is the replay source of truth; edits truncate and recompute; forks branch | H9, H14 |
| A-11 | Hard content boundaries are filters (selection, steer intake, verification, extraction), never weights; steer cannot override | H12 |
| A-11b | Pressure budget is bounded; a computed "resisted" branch opens when it is spent; crossing propensity is a session control. **Round 4c (A-40): the budget and its step counter are replaced by bounded character state; "resisted" is the refuse outcome of a check** | H11 |
| A-12 | Agents are role-agnostic; the scenario binds which transgression roles are in play (wife is the default binding) | M13 |
| A-12b | A steer is realized as facts with `Steer` provenance that have the same effects and consequences as engine facts; rationalization is a bounded, provenance-tagged write | H10 |
| A-13 | Strangler module "Drama Engine" next to the legacy pipeline; session-level engine kind; legacy deprecated at cutover and purged later (A-36); legacy freeze decided (O-6) | M3 |
| A-14 | No shadow mode; the gates are the binary checks of A-34, measured by the W0 harness | M4 |
| A-15 | Evidence-gated vertical slices S0..S9 with gates G0..G3; Phase C data model drafted now, S2 subset frozen at G1 | C2 |
| A-16 | Stage 0 = full fallback audit + architecture guard test | H13 |
| A-17 | Session completion is new Drama Engine work (Completed status, closing storylet, extend action) | M2 |
| A-18 | Drama Engine prompt sections carry explicit budgets; overflow fails fast; no silent truncation | M1 |
| A-19 | Interrogation retrieval uses SQLite FTS5 first; embeddings only after a measured recall gap | M9 |
| A-20 | Global vs scenario configuration uses explicit inheritance (shown in UI, recorded in debug events) | M5 |
| A-21 | Every LLM role is model-qualified in the harness before it ships (confirms the seeded model, A-33) | M15 |
| A-22 | Genesis v1 = validation + LLM proposals with provenance + explicit acceptance (or an explicit auto-accept setting). **Round 4d (A-45): genesis is the mandatory session-start step from S2, full F.11 flow in S3** | M12 |
| A-23 | Branch selection is deterministic (CEL + seeded draw); the LLM only renders | M6 |
| A-24 | No sticky reason lock; hysteresis + switch cost | M7 |
| A-25 | Vocabulary fixed in section 5 (step / moment / position / beat / close) | M8 |
| A-26 | Intimacy is a set of separate axes; progression shapes derive from timeline span + tempo parameters. **Round 4c (A-41): no progression shapes; the timeframe intensity ceiling envelope and per-pair causal prerequisites replace them** | M14 |
| A-27 | The Drama Engine writes the reader transcript into the existing `RolePlayInteraction` / `RolePlayTurn` persistence (compatibility projection) so UI, image pipeline, export, and debug tooling keep working | E12 |
| A-28 | The Drama Engine does not reuse the legacy 22-slot builder (it carries the H1 scripting surfaces); it has its own section builder that reuses formatting and resolution helpers | H1 |
| A-29 | An agent may be operator-controlled; the engine never decides its outcomes; operator input is realized through extraction with `Operator` provenance | product |
| A-30 | Auto-applied agent instructions cover the Drama Engine folders (`.github/instructions/drama-engine.instructions.md`) | handoff |
| A-31 | **Content migration is an epic deliverable.** Every catalog kind ships entries migrated or derived from the legacy data and corpus (`CONTENT-MIGRATION-PLAN.md`); the operator never authors content to make the engine run | round 4b |
| A-32 | **Guided editors, no wireframes** (section 18.1); each slice delivers the editors for the catalog kinds it introduces | round 4b |
| A-33 | **Seeding is a versioned, idempotent data migration** (startup seeder + DbQuery named command); it never overwrites operator edits; runtime reads only catalog tables. Every Drama `AppFunction` is seeded to the model currently assigned to `RolePlayGeneration` (DeepSeek flash) as explicit Model Manager rows | round 4b, O-5 |
| A-34 | **Acceptance is binary**: architect-defined pass/fail checks per gate (`EXECUTION-PLAN.md` section 3) plus an operator play test; no operator-set thresholds | O-3 |
| A-35 | **Render channel format is architect-owned configuration** stored with the renderer prompt template; the parser reads the same configuration; V1 confirms it on DeepSeek flash | O-9 |
| A-36 | **Cutover = Drama becomes the default engine for new sessions once G3 passes; legacy code, pages, and catalogs are marked obsolete/deprecated first; purge is a later, separate step** | O-7 |
| A-37 | **The epic is built on a dedicated branch** and merged at cutover; the legacy freeze on the main line keeps the merge clean; worst case the branch is orphaned. All decisions are final (no veto window) | O-8 |
| A-38 | **Arcs observe; they never steer.** No state records a session's position on an arc - no stage, phase, or cursor. Milestones are recorded facts with provenance. The former progression definitions become arc recognizers (milestone fact patterns per role binding + at least two terminal basins) used for the inspector, the story summary, and the closing; storylet preconditions, salience, checks, and intensity never read them | X2 |
| A-39 | **Characters drive selection.** Every storylet names an initiator role (or `World`) and is eligible only while the initiator's intention holds (CEL over the initiator's own state and view); intention strength is the main salience term. Every principal agent has agendas that are not about the transgression. Tendencies are operator-chosen session biases over storylet tags, capped by a session tendency-influence setting; they never make an ineligible storylet eligible and are never scored, selected, or locked at runtime | X2 |
| A-40 | **Counters and thresholds are never causes.** No step count, turn count, or threshold gate makes a storylet eligible or decides an outcome; counters may only suppress repetition (cooldowns), and clock time matters only as world facts (the party's schedule, night, morning). *(Planning 2026-11-03: CEL predicates over a character's own state - "her attention need is above 60" - are how intentions and preconditions work and are allowed; what is forbidden is a counter, a phase, an arc position, or a copied legacy gate rule as the cause.)* Pressure is bounded character state (unmet needs, attraction, and the opposing guilt, commitment, and fear of discovery) driven by drift rules. Legacy thresholds calibrate check propensities and never gate. "Resisted" is the refuse outcome of a check, and the story continues from its consequences | X2; amends A-11b |
| A-41 | **Escalation and intensity come from the situation.** Physical escalation is a per-pair causal partial order (the pair's prior intimacy facts), so an encounter can stop at any rung, the next one starts from the pair's history, and rungs can be skipped when state supports it. Rung = f(storylet band, privacy, arousal, the pair's intimacy history, affect), clamped by the timeframe's intensity ceiling envelope and operator caps; the envelope permits, it never commands | X2, H2; amends A-26 |
| A-42 | **Several endings.** Every arc recognizer declares at least two terminal basins (CEL state predicates) drawn from the operator's repertoire (O-15): a fling that ends, he catches feelings, he tries to take her away, she leaves her husband for him, hidden ongoing affair, she recommits, discovered and confronted, the husband discovers and pretends not to know, open arrangement / hotwife, the husband joins in, the husband's revenge affair, the marriage ends. A story that ends in no named basin is recorded and summarized from its facts as an unnamed ending (an explicit catalog entry with its own closing, never a silent default). Completion = timeline end, or every active arc instance resting in a basin; the basins pick the closing storylet | X2, O-15; amends A-17 |
| A-43 | **Contracts describe only the moment**: what happens now and where to stop. Arc-direction language ("build toward", "escalate to", "by the end of the night") is rejected by the catalog validator against a configured lexicon; legacy guidance prose is mined for situations and never copied as direction | X2 |
| A-44 | **Prove it headless.** Layers 1-2 are pure and outcomes are engine-decided, so a headless simulator runs whole sessions without the LLM (each plan treated as rendered, its planned facts committed). It runs in the test suite with fixed seeds and decides the no-script gate checks (`EXECUTION-PLAN.md` section 3) | X2 |
| A-45 | **Session genesis is the mandatory session-start step** (restores F.11; reverses round 4's S7 placement and round 4b's "optional" wording): validate (a scenario without its starting cast fails; genesis never invents the cast, O-14) -> find gaps (origins, backstory, sex life, desires, fantasies, limits, reasons, contradictions, impossible paths) -> LLM proposals with provenance (`DramaGenesis`) -> a review screen by default, interview on request (O-12) -> explicit acceptance or the explicit auto-accept setting -> the session seed, journaled as step 0. Start is blocked with named diagnostics while required data is missing. Minimal in S2, full in S3 | X3, M12 |
| A-46 | **Every session is individualized.** The content pack holds scenario facts, cast templates, presets with ranges, and catalogs; whatever a scenario leaves open is filled per session by genesis and is never fixed in the pack. Desires and fantasies vary per session within each character's ranges; hard limits never vary (O-16). The same scenario starts from a different world each session unless the operator pins a seed | X3 |
| A-47 | **The character, relationship, and sexual-self model gets its dedicated design round (B-193)** - the operator's F.11 directive, which round 4 had folded into W3. Profiles are redesigned as layered presets, not fitted as they are. `AgentState` and `DyadState` (section 9) are provisional until the B-193 spec is accepted, which gates the S2 data-model freeze (G1). *(Accepted 2026-11-03, O-19: the contracts are `DATA-MODEL.md` sections 4 and 6.)* | X3 |

### 2.3 Operator decisions (recorded 2026-11-03)

| ID | Question | Operator decision | Consequence |
|---|---|---|---|
| O-1 | Fix or excuse the 28 failing tests | Formally excuse; mark to be purged | B-172: each test skipped with an explicit reason citing O-1, listed in B-172, deleted later with the image/LoRA test cleanup |
| O-2 | Legacy fallback debt list vs fix-all | Accept the debt list | B-176: Drama Engine zero tolerance; legacy violations listed and non-growing |
| O-3 | Acceptance thresholds | "It will work or it won't" | A-34: architect-defined binary checks per gate + operator play test |
| O-4 | Latency and cost per step | Accepted | No targets; the harness reports latency and cost for visibility only |
| O-5 | Model per new LLM role | Model Manager; same models as today (DeepSeek flash) | A-33: every Drama role seeded to the current RP model; W0 qualification confirms, it does not choose |
| O-6 | Freeze legacy code to bug fixes | Agree | Legacy RP files: bug fixes only on the main line during the build |
| O-7 | Cutover and purge timing | Cut over when it makes sense; purge eventually; mark obsolete/deprecated first | A-36 |
| O-8 | Veto window | No going back; worst case the branch is orphaned | A-37; all A-decisions final |
| O-9 | Render output format | An implementation detail; formats live in the database like everything else | A-35: architect-owned configuration |
| O-10 | Implementation plan format | Per slice in this folder: `SLICE-Sx.md` + `TASKS-Sx.md` | `IMPLEMENTATION-HANDOFF.md` P2 / P3 |
| O-11 | Character presets to start with | 6-8 per role, built from the existing 46 | B-193 |
| O-12 | Session-start default | A review screen of genesis proposals; interview only on request; auto-accept for auto-play and the first run | A-45 |
| O-13 | Origin types | The husband's best friend, acquaintance, or new friend; the wife's friend, acquaintance, or coworker; her friend's husband; a random man in the right place at the right time; a neighbor; her ex-boyfriend; her boss; the husband's boss or coworker; a gym, class, or club acquaintance; a service worker (contractor, trainer, massage therapist); a family friend or a relative's friend | B-193 origin-type catalog |
| O-14 | May genesis invent a cast? | No - every scenario carries a starting cast; genesis only fills details | A-45; Forbidden Renovation gets a starting cast in the content pack |
| O-15 | Endings | A fling that ends; he catches feelings; he tries to take her away; she leaves her husband for him; hidden ongoing affair; she recommits; discovered and confronted; the husband discovers and pretends not to know; open arrangement / hotwife; the husband joins in; the husband's revenge affair; the marriage ends - plus "surprise me": endings outside the list are allowed | A-42 |
| O-16 | Source of desires, fantasies, and limits | Set per character; desires and fantasies vary per session within ranges; hard limits never vary | A-46 |
| O-17 | Where live AI runs execute | The operator's main machine only (it has the dev database and the provider keys); other machines do code and offline tests | `EXECUTION-PLAN.md` section 7 |
| O-18 | Epic branch | `b170-drama-engine`, created from `development` when S0 starts | A-37 |
| O-19 | The B-193 design spec and the implementation plans (2026-11-03) | Accepted and approved without amendments | G1 check 3 met; `DATA-MODEL.md` sections 4-7 follow B-193; S0 executes as approved (the approved plan is the approval unit); S1 starts after G0; S2 tasks are released after G1's remaining checks (harness legacy run, V1 verdict, data-model freeze) |

No operator decisions remain open.

## 3. Invariants (every spec, task, and review must preserve these)

| ID | Invariant |
|---|---|
| I-01 | **No fallback.** Missing or invalid configuration fails fast with a named diagnostic. No literal defaults, `??` substitutions, ternary defaults, or `catch { }` recovery in Drama Engine paths. An architecture guard test enforces it (B-176). |
| I-02 | **Config is data.** Every behavior control is DB-persisted, editable in a guided editor (section 18.1), and importable from markdown. Global-vs-scenario inheritance is explicit. |
| I-03 | **The engine decides load-bearing outcomes.** The prose model never decides a load-bearing outcome. Prose that contradicts its contract is repaired or handled by an explicit, configured per-class policy, and the deviation is journaled. |
| I-04 | **Determinism.** Domain code is pure: no I/O, no wall clock, no ambient randomness. Randomness comes only from named seeded streams. Every LLM output is journaled. Replay = deterministic layers re-run over the journal. |
| I-05 | **Knowledge.** A character prompt is built only from that character's view. The reader transcript and the narrative close are never fed raw into a character prompt. |
| I-06 | **Hard content boundaries are filters**, applied at selection, steer intake, verification, and extraction. Never weights. Steer cannot override them. |
| I-07 | **One CEL.** Every catalog predicate and effect is CEL. Catalogs are validated at import and at session start; unknown paths and type mismatches fail. |
| I-08 | **Observability.** Every decision emits a debug event; every step has exactly one journal entry carrying all LLM I/O references and RNG draws. |
| I-09 | **Edits truncate.** Any transcript edit truncates the journal at the edited step and recomputes; branching uses a fork. |
| I-10 | **Legacy isolation.** Drama Engine code never references the legacy scripting types listed in section 22.2; legacy code never references the Drama Engine except for session routing. Enforced by an architecture test. |
| I-11 | **Compatibility projection.** The Drama Engine writes the reader transcript to `RolePlayInteraction` / `RolePlayTurn` (A-27). |
| I-12 | **Tests.** Every task leaves the suite green. Domain logic is covered by table-driven unit tests; LLM adapters by contract tests over recorded fixtures; determinism by journal-replay tests. |
| I-13 | **Safe operations.** Never kill the running web app. The harness and tests use copies of the database, never writes to `dreamgenclone.dev.db`. |
| I-14 | **Operator agency.** Operator-controlled agents are never decided by the engine. |
| I-15 | **First-run completeness.** A Drama session can be created from every existing scenario and auto-played to completion with zero manual data entry. A slice whose content is not migrated is not done. |
| I-16 | **Guided editors.** Every catalog kind is editable through editors meeting section 18.1; a kind without one is not done. |
| I-17 | **Content provenance.** Every seeded catalog entry records its legacy or corpus sources (or how it was generated) and a plain-language description of its runtime effect. |
| I-18 | **No script.** Nothing becomes eligible, decided, or more intense because of an arc position, a step or turn count, or a threshold gate. Arcs are recognized from facts and never read by selection, checks, or intensity. Enforced statically by the catalog validator and dynamically by the headless simulator (A-38..A-44). |
| I-19 | **Every session starts from its own genesis seed.** No session starts without a journaled genesis seed, and nothing a scenario leaves open is fixed in the content pack (A-45, A-46). |

## 4. Product goals and dislikes mapped to mechanisms

| Goal or dislike | Mechanism |
|---|---|
| Theme picked and stuck (1) | Themes become tendency bundles the operator chooses: capped biases over storylet tags; no runtime scoring, selection, or lock; characters' own intentions drive selection (A-39) |
| Gates and phases (2) | Retired with no successor: no arc position exists anywhere; arcs are recognized from facts and never gate content (A-38, I-18) |
| Similar endings (3) | Several basins per arc; endings emerge from state and seeded checks; intensity from the situation, not an arc stage; no beat sheet (A-41, A-42) |
| No story (4) | Character agendas + world events + consequences committed as facts; arcs recognized and closed by their basins |
| No emotional dynamics (5) | Unified social state: dyad vectors, needs, affect, beliefs, intentions, intimacy; consequence storylets |
| Must edit a theme to see something happen (6) | Storylets are small data entries; steer suggestions are eligible storylets; free-text steer |
| Pacing does not work (7) | One beat per moment, explicit stop condition, tempo bounds, verifier + repair; no per-turn multi-beat directives |
| Characters not living in the world (8) | World model (presence, schedules, objects, world-initiated and off-screen storylets); every principal agent has agendas of its own; per-actor views give characters private lives |
| No surprises (9) | Seeded selection among situations from independent sources (each agent's agendas, the world, the guests); seeded outcome and noticing checks; no fixed order - proven by the headless divergence checks (A-44) |
| Plausible transgression (req 5) | Reason tracks; crossing checks require an active reason; propensities from state (legacy thresholds calibrate, never gate); refusal has lasting consequences (A-40) |
| Unlimited cast + compatibility (req 6) | Role binding; one arc instance per binding; origin types and compatibility rules (B-193) set each pair's access, trust, stakes, attraction, and friction; rendered-cast cap |
| Gradual escalation (req 7) | Per-pair causal prerequisites, accumulating state, and the timeframe intensity ceiling envelope, which permits and never commands (A-41) |
| Epistemic depth and pretence (req 8) | Truth-valued beliefs (level 0..2) + pretence + covert channel + noticing checks |
| Husband and wife stances, co-evolution (req 9, 10) | Intentions derived by CEL from needs, dispositions, dyads, and beliefs; influence effects apply only to perceived facts |
| Anti-clone + genesis (req 11) | Outcomes from state + seeded checks; profiles become layered presets (B-193); genesis at every session start individualizes the world (A-45, A-46) |
| Marital intimacy (req 12) | The spouses' sex life as a drifting state with per-partner satisfaction + every character's sexual self (desires, fantasies, limits, libido, history) (B-193) |
| Scenario-relative mundane life (req 13) | Mundane storylets scoped by scenario setting and timeframe; no hardcoded daily routine |
| Timelines (req 1) | Clock + timeframe profile + timeline end / extend |
| Character interrogation (req 2) | FTS5 retrieval over actor views + summaries; omniscient / perception / facade modes |
| Intensity and tone laddering (req 3) | Intensity rungs + executor; stable per-character voice |
| Per-character dynamic reactions (req 4) | Reactions are checks and intentions computed per agent from its view and state |

## 5. Vocabulary (fixed; resolves M8)

| Term | Definition |
|---|---|
| Step | One Continue/Submit. Advances the clock once (B-173 "duration step"), produces 0 or 1 moment in S2-S4 (multi-moment montage steps arrive in S5), and writes exactly one journal entry. A 0-moment step is a pure time skip. |
| Moment | One narrated instant or interval of simulated time, rendered by one or more positions. |
| Position | One agent's rendered response inside a moment, in plan order. Operator-controlled agents supply their position as input. |
| Beat | One storylet instance realized in one moment. A moment hosts one primary beat (secondary ambient beats arrive in S5). |
| Close | One reader-facing omniscient synthesis per step that has a moment. Never a moment, never a beat, never part of any view. |
| Storylet | An authored situation template: initiator and intention, roles, preconditions, interest, outcome checks, effects, contract template, tags, cooldown, recorded milestones. |
| Intention | A CEL predicate and strength over one agent's own state and view that makes it want to start a kind of situation (seek attention, pursue, conceal, confront, enjoy the party). Intentions belong to agents, never to arcs. |
| Agenda | A family of situations an agent can initiate from its intentions, tagged on storylets (for example the husband's "enjoy the party" or "keep an eye on her"). |
| Arc recognizer | A named pattern of milestone facts per role binding with at least two terminal basins. It describes the story and chooses the closing; selection never reads it. |
| Basin | A terminal state of an arc, written as a CEL predicate (for example hidden affair, recommitment, discovered, sanctioned, separated). |
| Milestone | A recorded fact of arc significance (first kiss, crossing, discovery) with provenance. A record of what happened, never a position. |
| Check | A seeded draw that resolves one outcome with a CEL propensity. Noticing checks decide who perceives covert actions. |
| Outcome class | `Crossing` (physical or sexual boundary step), `Disclosure` (tell, ask, lie, confess), `Perception` (notice, miss, discover), `Commitment` (agree, refuse, arrange, promise), `Presence` (arrive, leave, move). These are the load-bearing classes. |
| Fact | A committed proposition about the world, with provenance `Engine`, `Prose`, `Steer`, `Operator`, `Genesis`, or `Rationalization`. |
| Belief | A holder's believed value for a proposition (may differ from world truth), with confidence, level 0..2, pretence stance, and source fact. |
| View | Everything a given agent may see when its prompt is built. |
| Contract | The per-position render obligations (must include, must not, stop condition, tempo, intensity ceiling, covert instructions, noticed facts). |
| Window units | "Within K beats" counts beats; Span budgets count moments; encounter minimums count positions plus clock duration. |

## 6. Architecture overview

```mermaid
flowchart LR
    subgraph L1[Layer 1 - State]
        W[World model: clock, places, presence, objects]
        S[Social model: agents, intentions, dyads, beliefs, reasons, recognized arcs]
    end
    subgraph L2[Layer 2 - Director]
        D[Storylet selection + seeded checks]
    end
    subgraph L3[Layer 3 - Rendering]
        V[Actor views + beat contracts]
        R[Renderer: channelled prose]
        Q{Verifier}
        C[Reader close]
    end
    X[Extraction v2]
    J[Journal commit + compatibility projection]
    L1 --> D --> V --> R --> Q
    Q -- repair --> R
    Q -- pass --> C --> X --> J --> L1
```

Layer 1 and Layer 2 are pure and deterministic. Layer 3, extraction, and the optional outline are the only LLM roles.
The journal is the only writer of state.

## 7. The step pipeline

| # | Stage | Owner | Determinism | Output | Failure behavior |
|---|---|---|---|---|---|
| 0 | Load and validate | W13, W14 | Pure + I/O | Head state, pinned catalog versions, resolved config | Missing or invalid config or catalog: abort with named diagnostics |
| 1 | Intake | W2, W16 | Pure | Classified input: `Continue`, `FreeTextSteer`, `PickedStorylet`, `OperatorAgentAction`, `Command` (`/timeskip`, extend) | Steer violating a hard boundary: reject with diagnostic |
| 2 | World advance | W1 | Pure (seeded) | Clock advanced (tempo bounds + seeded jitter within band, or operator duration), presence, fired world events | Unresolvable duration config: abort |
| 3 | Drift | W3 | Pure | Time-based CEL effects applied; derived intentions recomputed | CEL runtime error: abort with path diagnostic |
| 4 | Select | W2 | Pure (seeded) | `StepPlan`: storylet, role bindings, resolved checks (incl. noticing), positions + contracts, intensity rung, tempo | No eligible storylet: abort with the eligibility report (no fallback storylet) |
| 5 | Build views | W15 | Pure | One `ActorView` per position; omniscient close view | Section budget overflow: abort naming the section (A-18) |
| 6a | Scene render | W15 | LLM | One RenderOutput for the beat, Public only, from the BeatContract (12.1a) | Format violation: repair; then fail the step |
| 6b | Position renders | W15 | LLM | RenderOutput per position, Covert and Private only | Format violation: repair; then fail the step |
| 7 | Verify | W5 | Pure + LLM | `VerifierResult`; repairs up to K (config) per position | After K: apply the configured per-class policy (`RejectStep` or `AcceptWithDeviation`) |
| 8 | Close | W15 | LLM | Reader close | Boundary hit: repair; then fail the step |
| 9 | Extract (load-bearing) | W12 | LLM | `ExtractedFact` list with provenance; reconciliation against the plan | Extraction vs verifier contradiction: `RejectStep` |
| 10 | Commit | W13 | Pure + I/O (atomic) | Effects applied, beliefs updated from perception, milestone facts recorded and arcs re-recognized, cooldowns, journal entry, compatibility projection, debug events | Any error: nothing committed; failed attempt journaled for diagnosis |
| 11 | Post-commit async | W12, W7, existing image jobs | LLM / I/O | Texture facts (applied at the next commit, journaled), summaries, FTS index, image pipeline triggers | Job failure: debug event; never mutates committed state retroactively |
| 12 | Completion check | W2, W1 | Pure | Closing storylet scheduled when the timeline ends or every active arc instance rests in a basin; after the closing step the session is `Completed` | - |

A failed step leaves state unchanged. The operator sees the diagnostic and can retry.

## 8. Workstreams and components

### 8.1 Workstream catalog (round 4)

| WS | Backlog | Title | Absorbs | First slice | Full depth |
|---|---|---|---|---|---|
| S0 | B-171, B-172, B-176 | Stabilize: fallback fix, green baseline, fallback audit + architecture guard test | - | S0 | S0 |
| W0 | B-177 | Live multi-turn session harness + metrics + per-role model qualification | E13/E17, the CorpusRunner verification task, M11 | S1 | extended each slice |
| V1 | B-178 | Wizard-of-Oz validation experiment | - | S1 | S1 |
| - | B-179 | Drama Engine walking skeleton (integration slice) | Minimal subsets of W1, W2, W3, W5, W12-W16 | S2 | S2 |
| W1 | B-188 | World model (clock, presence, schedules, world objects, timeline) | B-173 implementation; old W1 | S2 (clock + presence) | S5 |
| W2 | B-186 | Storylet director (selection by character intentions, checks, contracts, arc recognition, intensity executor, steer, completion, optional outline) | Old W2, old W4, F.2 curves (removed in round 4c), B-175 engine-originated milestones, D.2 laddering | S2 | S4 |
| W3 | B-187 | Unified social-state model (agents, dyads, beliefs, reasons, intentions, intimacy, cast) | Old W3, W8, W9, W10; F.7-F.12 | S2 (minimal) | S3 |
| W5 | B-185 | Render contract + verifier + repair loop | Old W5 (pacing is one clause) | S2 | S4 |
| W6 | B-191 | Legacy cutover (deprecation) and eventual purge | Old W6 + H1 surfaces | S9a | S9b |
| W7 | B-190 | Interrogation v1 (FTS5) | Old W7 | S7 | S7 |
| W11 | B-189 | Session genesis: the mandatory session start (full F.11 flow) | Old W11 | S2 (minimal) | S3 |
| W12 | B-180 | Extraction v2 | Legacy semantic inference role (Drama Engine only) | S2 | S3 |
| W13 | B-181 | Step journal, replay, edits, forks, RNG streams, retention | E16 | S2 | S6 |
| W14 | B-182 | CEL + catalog storage + validators + guided editors (section 18.1) + markdown import | E14 config surfaces; derived formulas | S2 (CEL core + import + editors for S2 kinds) | S6 |
| W15 | B-183 | Actor views + channelled rendering + Drama prompt builder + Drama workspace UI | Layer 3; replaces round-3 A1 | S2 | S4 |
| W16 | B-184 | Hard content boundaries | Deal-breakers, character hard limits, global content rules | S2 (filters) | S4 |
| W17 | B-192 | Legacy content migration + seed content pack + first-run seeding (`CONTENT-MIGRATION-PLAN.md`) | Phase D; tendency, prior, storylet, and reason content from legacy data and corpus | S2 (everything The Party needs, migrated) | S8 |

Merged items: old W4 -> W2. Old W8 -> W3 (beliefs) + W15 (views). Old W9 -> W3 (reason tracks) + W2 (gating). Old W10
-> W3 (dyads, cast) + W2 (role binding) + W15 (rendered-cast cap).

### 8.2 Component catalog

| Component | Folder | Kind | Responsibility |
|---|---|---|---|
| `DramaStepOrchestrator` | Web/Application | Orchestrator | Runs stages 0-12 for one step; owns the atomic commit boundary |
| `CelCompiler` / `CelEvaluator` | Domain | Pure | Parse, type-check, and evaluate CEL against a state snapshot |
| `CatalogValidator` | Domain + Infrastructure | Pure + I/O | Schema + CEL validation per catalog kind; session-start validation |
| `WorldAdvancer` | Domain | Pure (seeded) | Clock advance, presence, schedules, world events |
| `SocialDrift` | Domain | Pure | Time-based effects, derived intentions |
| `StoryletSelector` | Domain | Pure (seeded) | Eligibility (incl. initiator intentions), salience, weighted draw, role binding |
| `CheckResolver` | Domain | Pure (seeded) | Outcome and noticing checks |
| `ContractBuilder` | Domain | Pure | Beat contracts from storylet + checks + tempo + rung |
| `IntensityExecutor` | Domain | Pure | Rung from storylet band, situation state, the timeframe ceiling envelope, and operator caps |
| `ArcRecognizer` | Domain | Pure | Recognize milestones, episodes, and basins from facts per role binding; never consulted by selection |
| `ViewBuilder` | Domain | Pure | Actor views from the journal projection + beliefs + presence |
| `DramaPromptBuilder` | Web/Application | Pure | Ordered prompt sections with explicit budgets |
| `ChannelParser` | Domain | Pure | Parse tagged render output into channels |
| `DeterministicVerifier` | Domain | Pure | Format, word band, absent names, covert leakage, boundary lexicon |
| `LlmVerifierClient` | Infrastructure | LLM | Contract adherence and leak judgment |
| `RenderClient`, `CloseClient`, `ExtractionClient`, `OutlineClient`, `GenesisClient`, `InterrogationClient` | Infrastructure | LLM | One per LLM role (section 19) |
| `FactReconciler` | Domain | Pure | Match extracted facts to the plan; classify prose-originated facts |
| `StateCommitter` | Domain | Pure | Apply effects, perception-to-belief updates, milestone facts -> new state + deltas |
| `DramaJournal` | Infrastructure | I/O | Append entries, snapshots, truncation, forks |
| `RandomStreams` | Domain | Pure | Named seeded streams; every draw recorded |
| `HeadlessSimulator` | Domain (planning 2026-11-03; used by tests, the harness, and the editors' what-if preview) | Pure (seeded) | Runs Layers 1-2 for many seeds without the LLM (plans treated as rendered); computes the no-script metrics (A-44) |
| `CompatibilityProjector` | Web/Application | I/O | Writes `RolePlayInteraction` / `RolePlayTurn` rows |
| `DramaDebugEvents` | Web/Application | I/O | Emits debug events via the existing `RolePlayDebugEventSink` |
| Guided catalog editors | Web/Components/Shared | UI | Section 18.1 standard: templates, field help, pickers, CEL builder, previews, versions |
| Drama workspace page | Web/Components/Pages | UI | Start, continue, steer, suggestions, transcript, inspector, debug links |

### 8.3 Module layout (strangler, A-13)

| Layer | Folder | Rules |
|---|---|---|
| Domain | `DreamGenClone.Domain/RolePlay/Drama/` | Pure types and logic only; no I/O, no wall clock, no LLM, no `Random` |
| Application | `DreamGenClone.Application/RolePlay/Drama/` | Ports (interfaces) and DTOs |
| Infrastructure | `DreamGenClone.Infrastructure/RolePlay/Drama/` | SQLite repositories, importers, LLM adapters |
| Web | `DreamGenClone.Web/Application/RolePlay/Drama/` | Orchestrator, prompt builder, projector, DI registration extension |
| UI | `DreamGenClone.Web/Components/Pages/Drama*.razor`, `DreamGenClone.Web/Components/Shared/` | Reuse shared components; extract shared transcript rendering from `RolePlayWorkspace.razor` instead of forking it |
| Tests | `DreamGenClone.Tests/RolePlay/Drama/` | Table-driven domain tests, contract tests, replay tests, architecture tests |
| Harness | new console project *(proposed: `DreamGenClone.SessionHarness`)* | Section 19.3 / W0 |

## 9. Core contracts

Pseudo-records define shape and semantics; `DATA-MODEL.md` fixes the column and JSON details.

```text
// ---- Catalog (authored, versioned, CEL-typed) ----
StoryletDefinition { Id, Version, Scope (Global | Scenario:id), Initiator (role name | World),
  Intention: {Predicate: CEL bool, Strength: CEL number>=0} (required unless Initiator = World), Roles: RoleSlot[],
  Preconditions: CEL bool, Interest: CEL number>=0, Tags: string[] (tendency, content, outcome-class, agenda),
  Checks: OutcomeCheckDefinition[], Effects: CEL effect[], Contract: ContractTemplate, TempoHint,
  IntensityBand {Min, Max}, Cooldown {Steps, Scope}, Milestones: {RecognizerId, MilestoneId, OnOutcome?}[],
  ClosesBasins: BasinId[] }
ArcRecognizer { Id, Version, Scope, Roles: RoleSlot[], Milestones: {Id, Kind, FactPattern: CEL bool}[],
  Basins: {Id, Predicate: CEL bool, ClosingTags: string[]}[] (at least 2) }
RoleSlot { Name, Eligibility: CEL bool, Renders: bool, Order }
OutcomeCheckDefinition { Id, Class (outcome class), SubjectRole, Propensity: CEL 0..1, Outcomes: OutcomeBranch[] }
OutcomeBranch { Id, Effects: CEL effect[], ContractClauses {MustInclude[], MustNot[]} }
ContractTemplate { MustInclude[], MustNot[], StopCondition, CovertActions: CovertActionSpec[] }
CovertActionSpec { Id, ActorRole, Description, Noticing: {ObserverRole, Propensity: CEL 0..1}[] }

// ---- Runtime (pure) ----
StepPlan { StepId, StepIndex, ClockStart, ClockEnd, Storylet {Id, Version}, RoleBindings {role -> agentId},
  Checks: ResolvedCheck[], Positions: PositionPlan[], Rung, Tempo, Draws: RngDraw[] }
ResolvedCheck { CheckId, SubjectAgentId, Propensity, Draw, OutcomeId }
RngDraw { Stream, Index, Value, Purpose }
PositionPlan { AgentId, Control (Engine | Operator), Contract: BeatContract }
BeatContract { AgentId, MustInclude[], MustNot[], StopCondition, Tempo, IntensityCeiling, WordTarget {Min, Max},
  CovertActionsToRender[], NoticedFacts[], BoundaryRuleIds[] }
ActorView { AgentId, Self: AgentFrame, PerceivedHistory: ViewSegment[], Beliefs: BeliefView[], Location, Present[] }
RenderOutput { AgentId, Public, Covert: {ActionId, Text}[], Private, Raw }
VerifierResult { StepId, Pass, Violations: {AgentId, Class, Evidence}[] }
  // Class: MustIncludeMissing | MustNotPresent | StopOverrun | TempoOverrun | Leak | ChannelMisplacement | BoundaryHit | Format
ExtractedFact { FactTypeId, Provenance, PlannedCheckId?, Args {name -> value}, Channel, Confidence, EvidenceSpan }
JournalEntry { StepId, StepIndex, ParentStepId, Status (Committed | Failed), Plan, Calls: LlmCallRecord[],
  Renders[], Verification, Facts[], Deltas[], StateHash, SnapshotRef? }

// ---- State (AgentState and DyadState were provisional until B-193 was accepted, A-47; superseded by DATA-MODEL sections 4 and 6, O-19) ----
AgentState { AgentId, Control, ProfileId, Needs {dim -> value}, Dispositions {dim -> value}, Affect {dim -> value},
  Limits: {Id, Hard: bool, Rule}[], SexualSelf {Libido, Desires[], Fantasies[], Attractions[], History}, Circumstances,
  RoleDrive?, LocationId }
DyadState { AgentA, AgentB, Vector {dim -> value}, OriginTypeId, History: PropositionId[], Intimacy? {Type, Frequency,
  Variety, InitiativeBalance, Satisfaction {agentId -> value}} }
Proposition { Id, FactTypeId, Args, TrueValue }
Belief { HolderId, PropositionId, BelievedValue, Confidence, Level (0..2), AboutAgentId?, Pretence, SourceFactId }
ReasonTrack { AgentId, ReasonId, Progress, Active }
ArcInstance { InstanceId, RecognizerId, Bindings {role -> agentId}, Episode, Milestones {id -> factId}, Basin? }
```

### 9.1 Condition/Effect Language (CEL) requirements

- Typed paths over state, for example `agent(wife).need.attention`, `dyad(wife, husband).trust`,
  `belief(husband, 'affair', {a: wife}).confidence`, `reason(wife, 'neglect').progress`,
  `arc(p).milestone('crossing').achieved` (recognizers and closings only), `world.clock.hour`,
  `session.propensity.crossing`.
- Every numeric path is declared in the dimension registry (catalog kind `DimensionDefinition`: owner type, range,
  clamp rule). Unknown paths and type mismatches fail at import and at session start.
- No cursor paths (I-18): the registry has no path for an arc position, a step count, or a turn count. `arc(...)`
  paths are readable only by arc recognizers and closings, `recent.*` rhythm paths only by a storylet's `Interest`,
  and story time is `world.clock.*`. The validator enforces all three.
- Operators: arithmetic, comparison, `and` / `or` / `not`, conditional; functions `min`, `max`, `clamp`, `abs`,
  `exists`, `count`, `sum`, `since` (clock minutes since the latest matching fact).
- Effects: `set`, `add` (clamped by the registry), `believe`, `fact`, `milestone`, `cooldown`.
- No wall clock, no randomness, no I/O inside CEL; randomness only through checks.
- The legacy hardcoded formulas (`RolePlayDerivedFormulaEvaluator`) are the anti-pattern this replaces.
- Implementation choice (hand-written parser vs a vetted library) is decided in the W14 spec against these criteria:
  determinism, no reflection over arbitrary types, precise error locations, and no runtime code generation.

## 10. Social-state model (W3)

All numeric dimensions come from the dimension registry (config). The S2 registry covers the agendas of every
principal agent and stays small (finalized in `DATA-MODEL.md`). Intentions are derived per agent at every step from
its own state and view (A-39).

| Old concept | New home |
|---|---|
| 5 stats (Desire, Restraint, Dominance, Loyalty, SelfRespect) | Not used. Meanings move to needs/affect, dispositions (impulse control, assertiveness, self-regard), limits, and dyad vectors (attraction, commitment, power) |
| Relationship dimensions (trust, guilt, distance, desire, resentment) | Dyad vector (trust, closeness, resentment, attraction) + agent affect (guilt) |
| F.8 awareness and certainty axes | Beliefs |
| F.8 caring axis | Dispositions + dyad vector, surfaced as a derived intention |
| F.8 behavioral stance axis | Derived intention per agent (CEL over the agent's own state and view, A-39); intent and effect are separate facts |
| F.8 communication axis, F.7 pretence | `Belief.Pretence` + covert channel + disclosure checks |
| F.9 pursuit, beneficiary, emotional response, affair control | Derived intentions, dispositions, affect with momentum effects; the recognized arc episode is descriptive only |
| W9 reasons | Reason tracks with CEL entry and progress rules |
| W10 compatibility | Compatibility rules (CEL, B-193) set each pair's attraction and friction at genesis, with seeded variance; then drifting |
| F.12 intimacy | Spouse dyad intimacy axes (frequency, variety, initiative balance, per-partner satisfaction) + agent desires, fantasies, limits |
| F.10 dispositions (attentiveness, obliviousness, jealousy, shame-proneness, cuckold tendency, altruism, strategy, conscience, entanglement capacity) | Agent dispositions in the registry |
| Relationship origin | `DyadState.OriginTypeId` -> origin-type catalog with effects on access, trust, stakes, discovery channels, and conscience (B-193); from the scenario or genesis |
| B-034 willingness | Retired; crossing-class check propensities (CEL) replace it |
| Transgressor = wife | Role binding in the scenario's storylet initiator roles and arc recognizers (A-12) |

Influence (co-evolution) is a set of CEL effects attached to fact types. They apply only to agents that perceive the
fact (belief update first, influence second). Stance oscillation is damped by hysteresis dimensions, not cooldown locks.

### 10.1 Attraction (amended 2026-11-18)

**Rationale (measured).** Genesis used to seed every directed dyad as
`attraction = clamp(0 + GenesisClickSpread × (2u − 1))`, i.e. `max(0, ~45 × (2u − 1))` for the shipped spread, with no
dependence on either character. Over 200 seeds of The Party: best checked-pair attraction max **44.62**, best
all-dyad max **48.54**, click bands Low **127** / Mid **73** / High **0**, and GEN-W02 fired on **127/200 = 63.5%** of
seeds. Half of all pairs were exactly 0 because negative values clamp, and the High band (>= 70) was unreachable
because the spread was ~45. A high-libido, uninhibited wife could not click with a handsome, skilled man: the roll
ignored both of them.

**Normative.**

(i) **`agent.appeal` is a scored agent dimension (0-100).** It is how attractive the character is to others -
appearance, presence, and sexual confidence - and it is seeded at genesis from the character's personality preset,
which authors an `appeal` range per preset (the same layer that already carries charm, dominance, awkwardness and
inexperience). It is **fixed for the session**: no S2 drift rule writes it. Justification: appeal is a standing
property of a person, not a per-beat mood; what changes is the *dyadic response* to it, which is what
`dyad.attraction` drifts. A future makeover-style storylet may write it through an `Effect`; genesis never re-rolls it.
It is readable from CEL as `agent(<id>).appeal` like any other registry dimension.

(ii) **Dyad attraction is directional and derived, never rolled independently.**
`attraction(a -> b) = f(a's appetite, b's appeal)`. Appetite is the source's sexual readiness:

    appetite(a)     = 0.45 × sex.libido + 0.35 × disposition.receptivity + 0.20 × uninhibited(a)
    uninhibited(a)  = mean(100 − impulseControl, 100 − guiltProneness, 100 − boundaryFirmness)

The base gates b's appeal through a's appetite, so low appetite cannot be carried by a pretty face and high appetite
can:

    base(a -> b)    = appeal(b) × (0.15 + 0.85 × appetite(a) / 100)

Compatibility rules (CEL, W10) add their attraction chemistry on top. For a spouse dyad the base is then scaled by
the marriage dyad's own values:

    m = clamp(0.60 + 0.20 × (closeness + trust) / 200 + 0.25 × commitment / 100 − 0.35 × resentment / 100, 0.35, 1.30)

and one seeded spread of `± GenesisClickSpread` is added last. The reverse direction is computed separately with the
two people swapped, so `attraction(a -> b)` and `attraction(b -> a)` are independent numbers derived from the two
profiles and the seed, not two halves of one roll.

(iii) **The seed must be able to be strong.** The intended shape is a broad mid range with a real high tail: the base
comes from b's appeal gated by a's appetite, the compatibility chemistry and the seeded spread move it around that
base, and a cast with at least one appetent source and one appealing target routinely holds Mid and High pairs. An
all-low cast is a **diagnosable failure, not a valid basin**: GEN-W02 means nobody present is attractive to anyone,
and it must be rare on a normal cast. The seed is deterministic from the draft seed and the two profiles - the same
seed with the same profiles reproduces the same attraction, and changing one character's preset changes every
direction that character participates in.

## 11. Director (W2)

The director arranges situations; it does not plot (I-18). Characters propose situations through their intentions,
the world enables or prevents them (presence, privacy, schedule, objects), seeded checks over state decide outcomes,
and committed facts change the state the next intentions read. Arcs are recognized afterwards; they never decide what
happens next.

1. **Eligibility**: preconditions (state and causal facts only) AND the initiator's intention holds (CEL over the
   initiator's own state and view; `World` storylets need world preconditions only) AND hard boundaries AND cooldowns
   AND a valid role binding. Nothing reads an arc, a step or turn count, or a threshold gate (A-38, A-40).
2. **Salience**: initiator intention strength x situation interest (storylet CEL; may read recent-beat rhythm such as
   the tension of the last few beats) x intensity-envelope fit x tendency bias (session tendency weights over storylet
   tags, capped by the session's tendency-influence setting) x optional outline bias (same cap).
3. **Selection**: weighted draw on stream `director.select`; role binding by CEL eligibility, ties broken on stream
   `director.tiebreak`.
4. **Checks**: each outcome check draws on stream `checks`; noticing checks on stream `noticing`. Propensities are CEL
   over state; legacy thresholds only calibrate them (A-40). The session crossing-propensity control scales
   crossing-class propensities. Results are committed in the plan before rendering.
5. **Tendencies (A-39)**: a theme becomes a tendency bundle: weights over storylet tags plus the arc recognizers it
   cares about. The operator chooses tendencies when creating the session (or through a session preset); there is no
   runtime theme scoring, selection, or lock. A tendency changes likelihoods within the cap; it never makes an
   ineligible storylet eligible.
6. **Pressure is character state (A-40)**: needs grow when unmet and fall when met, attraction and familiarity grow
   through contact, and opposing forces (guilt, commitment, fear of discovery, the spouse's attentiveness) push back -
   all drift rules and effects, clamped by the registry. There is no director budget and no "steps without progress"
   counter. "Resisted" is the refuse outcome of a check; its consequences (relief or regret, commitment, the other
   person's reaction) are committed and the story continues from them.
7. **Arcs observe (A-38)**: arc recognizers (the former progression definitions) match milestone fact patterns per role
   binding (for example one instance per other man), track re-entrant episodes, and report the basin an instance
   rests in. Selection, checks, and intensity never read them; they feed the inspector, the story summary, and the
   closing.
8. **Anti-thrash (A-24)**: per-storylet and per-tag cooldowns; hysteresis on intentions and reasons; no locks.
9. **Intensity (A-41)**: rung = f(storylet band, privacy, arousal, the pair's intimacy history, affect), clamped by
   the timeframe's intensity ceiling envelope and the operator's floor, ceiling, max rung, and pin. The envelope
   permits; it never commands. Physical escalation is a per-pair causal partial order: an encounter can stop at any
   rung, the next one starts from the pair's history, and rungs can be skipped when state supports it. Rung
   definitions carry heat directives; per-character voice is stable across rungs.
10. **Steer (A-12b)**: a free-text steer becomes a contract clause for the target position (or a forced storylet when
    the operator picks a suggestion). It is realized through extraction with `Steer` provenance and has the same
    effects. When it bypasses a reason requirement, the best-fitting reason (CEL fit) receives a bounded
    `Rationalization` write. Hard boundaries still win.
11. **Suggestions**: the top-k eligible storylets that were not drawn are offered as steer options (no LLM call).
12. **Completion (A-17, A-42)**: the timeline end, or every active arc instance resting in a basin, schedules a
    closing storylet chosen by the basins; after that step the session is `Completed`. Extend is an explicit operator
    action.
13. **Outline (optional, S4)**: an async LLM outline every K steps or on major facts produces salience biases only,
    within the tendency-influence cap. It is journaled, and replay uses the journaled outline.
14. **Milestones** are recorded facts. Engine-originated milestones are recorded on commit of a verified step;
    prose-originated milestone evidence follows the amended B-175 rules (verifier + extraction agreement; constants in
    config).
15. **World-initiated storylets** (initiator `World`): schedule events (the party's games, the hot tub, bedtime),
    arrivals and departures, interruptions, and opportunities. They are how things happen that no character planned.

## 12. Knowledge, views, and rendering (W15)

### 12.1 Channels and perception

| Channel | Who perceives it |
|---|---|
| Public | Agents present at the location, subject to line-of-sight (B-169 `SpatialViewResolver` when geometry is authored; co-location otherwise) |
| Covert | The covert action's participants + observers whose noticing check succeeded |
| Private | The author only |

**12.1a Who writes Public — amended 2026-11-07 (the scene render).**

Public has exactly **one writer per beat: the scene render.** Until this amendment the rule above said *what* public
is and never said *who produces it*, so every rendering position wrote its own account of the same moment and the
engine shipped N contradictory versions of one beat. Observed in session `48ec6fe8`: Becky's render has Ken opening
the guest-room window, Ken's render of the same beat has the window still stuck and Ken opening it for the first time.

- The scene render is produced from the `BeatContract` — the director's decision — with every bound and present
  character in one moment. It writes **Public only**.
- A rendering position writes **Covert and Private only**. It never writes Public, so it cannot contradict the scene.
  It is rendered *after* the scene, and the scene's public text is part of its view (it is what that character
  perceived).
- The reader transcript is the scene render plus every position's covert and private segments, in order.
- This narrows rather than widens hard rule 7: a character prompt still carries only that character's `ActorView`,
  which now includes the scene text it witnessed. The scene render is not a character prompt and is not bound by it.


### 12.2 Views and the reader transcript

- A view contains: the agent's own renders (all channels), others' perceived public segments, covert segments it
  participated in or noticed, facts it was told (as beliefs), its relevant beliefs, and its self frame (needs,
  intentions, limits, voice).
- The reader transcript contains every channel of every position plus the close; private text is styled distinctly.
- The history window inside views follows B-173: last N steps AND last M simulated hours, the smaller wins; gaps
  render as clock markers.
- **Two projections of one view (D-500, 2026-12-19).** The writer prompt receives a **writer projection**: per-character
  prose MEMORY (own public/private/covert plus the shared scene when the character had a non-watcher rendering position) and
  natural-language BELIEFS. The verifier receives a **verifier projection**: the complete structured view reference (setting/
  time, self frame, location/present/believed presence, every raw perceived fact segment with step/channel metadata, every
  raw belief with proposition key/value/confidence/level/about/pretence/source). Memory is a pure derived record from committed
  `StepProse`/plans — never a new journal table, never in `StateCommitter` or the state hash. The reader summary and other
  actors' private/unnoticed covert text never enter a character's memory. In the first slice a non-rendered actor gets no
  prior-scene entry (perception is not inferred from presence alone); natural beliefs and LOCATION carry those steps.

### 12.3 Prompt sections and output format

- Sections (D-500 order, 2026-12-19): System (role, voice, format rules) -> Contract -> Setting and time -> Self frame ->
  optional known characters (the wife's two-men knowledge) -> Location and present agents -> Bodies -> Memory -> Beliefs ->
  Style (voice + rung heat) -> Output format. Each section has a configured budget; overflow fails fast naming the section
  (A-18). MEMORY is writer-facing prose; BELIEFS is natural language. The verifier's view reference is a separate projection
  built from the structured `ActorView`, never scraped from the writer's sections.
- The scene render sees the BeatContract, the location, the named present cast, and the authored voice of each character it writes; it does not see any position's Private or Covert material. Its output is `<public>` only (12.1a).
- **Writer memory tiers (D-500/D-501).** `TimeframeProfile.historyWindow.memory` authors the required writer-memory tiers (`fullRecentBeats`, `excerptOlderBeats`, `excerptSentences`, `excerptMaxChars`); there is no code default. The writer's MEMORY renders the recent beats in full and older beats as deterministic excerpts; full recent memory over the history section budget fails `DRAMA-BUD-001`, while old excerpts may be omitted with an honest marker. Hard rule 7 is unchanged: the memory is the character's own view, and the verifier keeps the full structured view for its no-knowledge-outside-the-view check.
- **D-506 writer-prompt corrections (2026-12-20).** The writer projection's SELF state is the authored `DimensionBandLexicon` state in words, not the raw `affect.<key>=`/`need.<key>=` table; the verifier's `ViewSummary` keeps the raw self frame. A watcher's prior cover that exactly matches the `YOUR PREVIOUS HIDDEN COVER` handoff is removed from MEMORY. `BeliefWriter.SuppressedFactTypes` names the non-rendered belief types (`seen`/`present` are LOCATION's; `discovered` is suppressed because the belief carries no concrete `what`), while unknown types still fail `DRAMA-CFG-002`. The scene prompt sends the `SCENE` system section only as the system message (no user `## SCENE` duplicate), and `INTERACTION HISTORY` is strictly older committed beats than `PREVIOUS PAGE` (the previous page's recap summary is omitted when the scene is present). These are prompt-rendering corrections only; the ActorView, the verifier projection and the state hash are unchanged.
- **Open-act stop and wardrobe transition (D-506, 2026-12-20).** An open ladder act's `BeatContract.StopCondition` is `ContractBuilder.OpenActStopClause` - the act happens on the page, continues while in progress, stops before his orgasm/finish, and never repeats or advances; it is the scene's and every position's single stop instruction, and finish beats keep their own semantics. A wardrobe clause is a **transition** from the baseline the prompt already printed (`WHAT EVERYONE IS WEARING` / SELF): an adjusted assertion moves the article to the target state and is explicitly not removed, a removed assertion says it comes off and must be shown on the page. Assertion triggers, fact types and effect application are unchanged (D-192/D-135).
- Output format (A-35: architect-owned configuration stored with the renderer template; the initial shape below is
  confirmed by V1): `<public>...</public>`, `<covert id="...">...</covert>`,
  `<private>...</private>`. The parser is deterministic; a format violation triggers repair, then step failure.
- **Render-envelope guard (D-529, 2026-12-24).** Before the call, `DramaRenderClient` repeats the format rule as a final
  `FORMAT CHECK` after any `SCENE SO FAR` block, and sends the provider stop sequence for the output's closing tag
  (`</private>` for a position, `</public>` for the scene). OpenAI-compatible providers omit the matched stop string
  from the returned content, so the client restores that one closing tag before `ChannelParser`; a response that never
  opened the tag is still rejected by name. This closes the envelope after the last tag and leaves the content prompt,
  sampling and narrative reasoning unchanged.
- Operator-controlled agents supply their position as text (default public; the UI can mark private or covert).

## 13. Verification (W5)

- **Deterministic checks**: channel format, word band, absent-agent names in public text, covert-action leakage into
  public text, boundary lexicon.
- **LLM verifier** (batched per step): must-include satisfied, must-not absent, stop condition respected, tempo
  respected (no unplanned time jump), no knowledge outside the view.
- **Repair**: re-render the failing position with the violation feedback, up to K attempts (config). A word-band miss
  (`wordBandMissed`, or the deterministic band overrun) is never repaired and never spends a pass: it is a measured
  deviation (D-059/D-068, D-587). Its position candidates are excluded from the repair list.
- **Policy**: per violation class, configured as `RejectStep` or `AcceptWithDeviation`. There is no default policy;
  the seeded configuration recommends `RejectStep` for crossing, disclosure, and perception classes and
  `AcceptWithDeviation` for style and tempo. Length never blocks regardless of the configured Style/Tempo action
  (`RepairLoop.EffectiveAction`).
- **Rewind (D-415/D-450/D-503, narrowed by D-587)**: the model verifier reports a `Continue:` restart only for the
  previous moment played out again. A brief bridge that recalls the previous page's closing sentence or paragraph and
  then immediately continues with the next new action is a continuation, not a restart.
- **Prose-first replay (D-599/D-605)**: under an explicitly pinned `verifier.prose-first` profile, a scene replay or
  recap of the previous page is a journaled warning, not a repair or a failed step. The classifier accepts exact
  previous-page containment or a deterministic near-verbatim reuse (8+ word verbatim run, 75% of the quote's words from
  the previous page); place/frame drift, an absent/ambiguous current quote, a missing previous page and Strict stay
  blocking. The advisory passage is blanked from extraction evidence.
- **Same-act continuation (D-606)**: a beat continuing the same open act code does not re-require the already-played
  `her response`/`pacing` mechanics; the contract keeps the ongoing contact and asks for the next moment without
  replaying the previous page. D-605's same-family selection gate was withdrawn (operator: selection/beat must not
  change; the correct step-27 storylet is `act.manual.mutual`).
- **Finish style precedence (D-607)**: a finish beat's rung style (e.g. rung 5's penetration/oral/orgasm list) describes
  intensity, not a licence for a new act; the beat stages only the open act's release and the chosen landing.

## 14. Extraction v2 (W12)

- A global fact-type catalog (independent of themes): load-bearing types (outcome classes, told / lied / confessed with
  content, presence changes) and texture types (mood, minor actions, intimacy details). Each type declares an args
  schema and CEL effects.
- **Synchronous load-bearing extraction** runs once per step over all channels, with the `StepPlan` as context. It
  confirms planned outcomes and reports prose-originated load-bearing facts.
- **Check confirmation names its fact types (D-455, 2026-12-18).** The extraction request carries, per planned check, the
  fact types the resolved branch's effects write (`CheckOutcomeFacts.ForPlan`), and the prompt names them: a check is
  confirmed with a fact whose `factTypeId` is one of those types, never the check id (session `123e86c7` step 16 returned
  `composure`, so the `wife.composes` composure check was unconfirmed and its `alibi`/`returned-composed` effects were
  withheld). Where a branch writes no fact, the model uses a listed type whose extraction hint matches the resolved
  clauses.
- **Reconciliation**: a planned outcome that is not confirmed is a violation; a prose-originated load-bearing fact
  follows the deviation policy; a contradiction between extraction and the verifier rejects the step.
- **Observable and interpretive types (amended 2026-11-10)**: each fact type declares `observability` - `Observable`
  when it names an event prose can show (a touch, a telling, a confession, an arrival, a departure, a discovery),
  or `Interpretive` when it names a reading of a scene (attentiveness, exclusion felt, degradation, mutual
  engagement). Only an `Observable` type may reject a step as a prose-originated load-bearing fact. An
  `Interpretive` claim follows the deviation policy and, where the plan did not decide it, its effects are
  withheld: the prose stands and the state does not move. Rationale: the migrated catalogue carries legacy theme
  vocabulary that a keyword scorer once produced and that a model reading prose can only guess at, so a
  class-based `RejectStep` applied to it rejects a mood rather than a contradiction.
- **Contradiction vs addition (amended 2026-11-10)**: a prose-originated load-bearing fact rejects a step only
  when it CONTRADICTS the plan - it concerns a role the plan bound to a decided check and shows an outcome that
  branch refused; or it violates one of the beat's must-not clauses; or it shows an outcome for a subject whose
  planned check went unconfirmed. A fact that merely ADDS an event the plan did not mention (another character
  speaks, a question is asked, a departure is observed) is a deviation, not a contradiction: it is recorded, its
  effects apply because the prose showed it, and the step continues. Rationale: every scene contains speech, and a
  class-based `RejectStep` applied to additions turns ordinary dialogue into a step-ending contradiction.
- **Silence is not a contradiction (amended 2026-11-10)**: an outcome the extraction did not confirm is not, by
  itself, evidence that the prose failed. Rejection is reserved for a CONTRADICTION - the prose showing the opposite
  of what the plan decided. An unconfirmed `lands` outcome, and an extraction response that stays unreadable after
  its one repair, both follow the deviation path: the step commits, the branch's effects are WITHHELD, and the miss
  is journaled. Rationale: a reader can confirm presence, not absence, and the walkthrough of 322 beats showed that
  every remaining session death came from a single extraction miss rather than from anything the engine decided.
  Malformed JSON syntax is an unreadable model answer under this same one-repair contract; missing or invalid required
  request/configuration is not.
- **Injected commitments are not the beat's outcome (D-574, 2026-12-25)**: the D-161 open-commitment clauses the
  engine appends to a contract (the early reminder, the due-now clause, the lapsed clause) are reminders about a
  separate promise, never the planned check's outcome. A verifier `mustIncludeMissing` for one of those injected
  clauses does not contradict a confirmed planned outcome, so it does not throw `DRAMA-EXT-001`; the strict rule stays
  for authored storylet/contract clauses. This is the D-367 rule (an injected commitment clause cannot veto the act's
  rung) applied to the extraction/verification contradiction gate: the orchestrator passes the same injected-clause
  list it already uses for the rung gate into the reconciler. A prose retry recomputes that list from the replayed
  pre-step state with the same `OpenCommitmentClauses` builder, so the retry gate sees the same exemption.
- **Asynchronous texture extraction** runs after commit; its facts apply at the next commit and are journaled.
- Legacy semantic inference stays untouched for legacy sessions only.

## 15. Journal, replay, edits, randomness (W13)

- One journal entry per step (committed or failed attempt), state deltas, a state hash, and a full snapshot every K
  steps (config).
- Randomness: a session seed + named streams (`director.select`, `director.tiebreak`, `director.agent-tiebreak`,
  `checks`, `noticing`, `world.jitter`, `schedule`). Every draw is journaled with stream, index, value, and purpose.
- Replay: journaled LLM outputs + pinned catalog versions + seed -> recompute the deterministic layers -> compare state
  hashes; a mismatch is a bug.
- Edits: "retry prose" re-renders a step with the same plan; "retry step" truncates to the previous step and draws new
  values; editing or excluding an older step truncates everything after it after confirmation, or forks the session
  (reuse the `SessionCloneForkService` pattern).
- Catalog versions are pinned per session; re-pinning is an explicit operator action.
- Retention is configured per table; compaction keeps plans and outputs and drops full prompts beyond the last N steps
  (prompts are rebuildable from the journal + pinned catalogs).

## 16. World model (W1)

- `SimClock` and timeframe profile per B-173 (start instant, span, end behavior). Tempo maps to duration bounds (B-173
  section 3.2); jitter magnitude is config. The timeframe profile also carries the intensity ceiling envelope (A-41).
- Locations from the scenario (+ B-168/B-169 nodes and geometry when present); presence per agent.
- S2: single-day clock ("The Party": early evening to the next morning); storylets move agents through presence
  effects; `World` storylets keyed to clock time carry the party's events; no per-agent schedules.
- S5: scenario-relative schedules, world objects (location, holder, visibility, discoverability checks), off-screen
  storylets (effects with summary rendering), multi-moment montage steps, timeline end and extend.
- Views render time, "day N of M", and weather when configured.

### 16.1 The recorded beat location and presence (amended 2026-11-10)

**Rationale.** Session `2922374f` showed Becky, Ken and Dean at `guest-room` in the state at every snapshot from step 1
to step 12, while the prose danced (steps 1-4), swam (5-6), sat at the fire pit (7, 11, 12) and walked in the garden (9).
The party stopped existing as a place: the state's map and the reader's map diverged at step 2 and never rejoined, every
later prompt described the wrong room, and no record could answer "where did this beat happen?". The world model
therefore states five rules, and they are normative:

1. **Every beat records the location it happens in.** The place is part of the `StepPlan` (`SceneLocationId`), together
   with the bound agents the beat itself brings there (`ArrivedAgentIds`), resolved once for the step, journaled with the
   plan, and used by the scene prompt, the position prompts, the verifier, the close and the journal. It is never
   re-derived at render time from an agent's current location.
2. **A storylet may declare its location.** `Storylet.location` names one of the scenario's `locations`. Without a
   declaration the beat happens where the initiator is (for a `World` beat, where its first bound agent is); a beat whose
   own movements all gather to one bound role happens where THAT role is. A declared location the scenario does not
   define is a named configuration failure (`DRAMA-CFG-002` naming the storylet and the id), never a silent default and
   never a silent ignore. *(Added 2026-11-19.)* A storylet may instead declare a destination **policy**,
   `Storylet.relocation` — today only `"private"`, the scenario's most private declared place (highest authored
   `privacy`, a tie broken by the shortest declared walk from where the beat starts, then by ordinal id). It exists
   because `Global` content cannot name a place id: the escalation ladder is shared by every scenario, and naming
   `guest-room` there would be a `DRAMA-CFG-002` in a scenario that has no guest room. The two declarations are mutually
   exclusive, and a relocation is a MOVEMENT under rule 3, not a shortcut past it: the plan records the bound roles it
   takes there as arrived, the committer applies the move with the beat, and the contract stages the leaving and the
   walk by name.
3. **A beat's bound roles must be co-present at that location.** A role is co-present when it is already there, or when
   the beat ITSELF declares the movement that brings it there - a `move(role, location)` naming the recorded place, or a
   `move_to(role, target)` whose target is co-present - which the plan records and the committer applies with the beat
   (the party's `world.gather` and the closings gather this way). A role that would have to be moved without such a
   declaration makes the storylet ineligible (`failed: presence:<role>`): the engine does not teleport a character into a
   scene to make an authored situation fit, and every declared move is a visible event of the beat, not a silent catch-up.
4. **Prose-originated presence facts are authoritative.** `moved`, `arrived` and `left` declare a presence effect on the
   fact type (`presenceEffect: Move | Arrive | Depart`) and the committer applies it to agent locations on the same
   commit path as `MoveUpdate` effects, so it appears in the journaled `moves` delta and replay reproduces it.
   - `Move` names its destination in `loc`; `Arrive` names the place entered (`loc`, defaulting to the beat's recorded
     location); `Depart` names where the character went in `loc`. A `Depart` with **no** destination - or with one that
     does not resolve to a declared place - moves **nobody** and is journaled as a named rejection (`presenceRejected`
     with `DRAMA-PRES-006`, "departure names no destination"), leaving the character exactly where they are. A bare
     "she left the room" is a departure from the room, not from the story.
   - Going **off stage** requires an explicit signal: the reserved destination `off-stage` (`loc: "off-stage"`), which
     the location vocabulary defines as a presence signal rather than an address. This is the deliberate choice over a
     dedicated intent: the off-stage decision stays on the page in the same `loc` argument every presence fact already
     carries, it needs no new fact type or effect, and the journaled delta is unchanged (an explicit `MoveUpdate` with a
     `null` location). Inference is forbidden: a missing `loc` is ordinary staging ("they went up"), and reading it as
     "off stage" is exactly what removed the principals from session `3b52193b-96f6-4dd5-a29e-4a307195c101`.
   - The target must be a declared scenario location and, for `Move` and for a `Depart` with a destination, reachable
     from the character's current location through the declared `adjacent` graph. An unknown address, a missing
     destination, or an unreachable one discards THAT fact with a named reason (`presenceRejected` with a code) and
     moves nobody: it is a journaled deviation, never a silent ignore and never a step failure, because the prose
     stood and only the state's map refuses to guess.
   - **Why the amendment is normative (measured).** In session `3b52193b`, the prologue's prose describes the pair
     moving ("they left the room / went up"); extraction emitted `left` with no `loc`; the pre-amendment rule read that
     as off stage, so Becky and Ken were `LocationId` null from step 2 onward, 82 of about 116 candidates failed
     eligibility with `presence:scene`, and nine of twelve committed beats were `ambient.*`/`world.*` because nothing
     else could be cast. There was no error and no warning.
5. **The verifier rejects a scene that places a character somewhere other than the recorded location.** Presence is
   judged against the plan's recorded location, not a re-derived one: a character named in the scene's public prose must
   be present there (absent-name check), and every role the scene STAGES - the plan's rendering positions, including the
   ones a declared movement brings in - must be present there (`roleOffStage`). Relocation out of or into the recorded
   location happens only through a declared movement - a prose presence fact under (4), or a `move`/`move_to` effect -
   so a scene cannot silently be set somewhere else.
6. **A committed state never leaves the whole principal cast off stage silently (added 2026-11-10).** If a commit
   leaves every principal character of the scenario's setup (`ScenarioSetup.cast` with `principal: true`) with no
   location, the engine emits a warning debug event (`DramaCastOffStage`) naming the off-stage agents. When the pinned
   `VerifierPolicy.perClass` accepts the `Presence` class with a deviation, the same fact is journaled as a
   `castOffStage` deviation; otherwise it is only the warning. It NEVER fails the step: a story's very end may
   legitimately empty the stage. The rule exists because the session above emptied the stage and the engine kept
   committing beats with nobody to cast, silently; the guard makes that shape visible instead of assuming it cannot
   happen.

## 17. Content boundaries (W16)

- Catalog kind `BoundaryRule` { Id, Scope (global / scenario / agent), Kind (Tag / CEL predicate / Lexicon) }. Every
  rule is hard by definition.
- Sources: operator global boundaries (migrated from HardDealBreaker theme tiers), scenario rules, character limits
  flagged hard, and the existing global "no same-sex content" rule (as data, not primer text).
- Applied at selection, steer intake, verification (deterministic and LLM), and extraction (a prose-originated
  violation rejects the step).
- Soft character limits are dispositions that lower propensities; the hard/soft flag is explicit per limit.

## 18. Configuration, CEL, and authoring (W14, W17)

- Generic catalog storage *(proposed)*: `DramaCatalogEntries` (Kind, EntryId, Version, Scope, Status, PayloadJson,
  Source, timestamps) + one validator per kind (JSON schema + CEL type check).
- Catalog kinds: `Storylet`, `ReasonDefinition`, `ArcRecognizer` (round 4c; was `ProgressionDefinition`),
  `MilestoneKind`, `FactType`, `DimensionDefinition`, `AgentPrior` (round 4d: becomes `CharacterPreset`, B-193), `BoundaryRule`, `IntensityRung`, `TempoBounds`,
  `VerifierPolicy`, `DriftRule` (round 4c; was `PressurePolicy`), `TendencyBundle`, `TimeframeProfile`,
  `EngineSettings`, and for migrated content (round 4b,
  *proposed* names, final in `DATA-MODEL.md`) `WritingStyle`, `Vocabulary` (positions, finish and texture
  vocabularies), `RoleDefinition`, `SessionPreset`, and for characters (round 4d, final in B-193) `CharacterPreset`,
  `OriginType`, `CompatibilityRule`. Scenario setup, agents, dyads, and locations are scenario
  entities edited in the scenario editor's Drama section, not catalog kinds. *(Planning 2026-11-03, `DATA-MODEL.md`
  section 3.1: the scenario setup is stored as a scenario-scoped `ScenarioSetup` entry - so it gets versions,
  validation, and provenance - and is edited only in the scenario editor's Drama section; `CharacterDefinition` and
  `GenesisRule` are added; `MilestoneKind` is folded into `ArcRecognizer`.)*
- Guided editors for every kind (section 18.1). Markdown import goes through the same validator.
- Inheritance (A-20): global entries apply unless a scenario entry overrides them; the editor shows inherited vs
  overridden values, and the resolver logs the source of every resolved value. One resolution path.
- Entries are immutable per version; sessions pin versions.
- Seed content comes from the legacy migration and corpus derivations in `CONTENT-MIGRATION-PLAN.md` (A-31, A-33);
  every generated entry passes the same validator and coverage rules before it is committed to the content pack.

### 18.1 Guided editor standard (I-16; no wireframes)

Every catalog kind is edited through a guided editor that:

1. Lists entries with search and filters (tendency, scenario, tag, provenance) and shows each entry's plain-language
   description and provenance.
2. Creates new entries from a template or by duplicating an existing entry - never from a blank form.
3. Shows help on every field: what it does at runtime, the valid range, and an example taken from the seeded content.
4. Uses pickers for every reference (agents, roles, locations, dimensions, fact types, storylets, tendencies, rungs).
   No raw ids; no JSON required for normal editing (a read-only JSON view is allowed).
5. Edits CEL with a builder: autocomplete over registry paths, a plain-language rendering ("Wife's attention need is
   above 60"), and live validation with actionable messages.
6. Previews behavior: "eligible now?" against a chosen session snapshot, a selection simulator (draw N times, show the
   distribution) for storylets, a propensity preview for checks, and a headless what-if run of the scenario (A-44)
   showing which situations and endings a change makes likelier.
7. Validates before save; every save creates a version with history, diff, and revert.
8. Imports and exports markdown in the content-pack format.

Purpose-built screens extend existing shared pages instead of forking them: the existing scenario editor gains a Drama
section (timeframe, cast bindings to priors, dyads, origins, intimacy, seeded reasons, tendencies); the existing
session-creation flow gains the engine choice and a Drama section pre-filled from the scenario's Drama setup; the
story-state inspector arrives in S4. Each slice ships the guided editors for the kinds it introduces.

## 19. LLM roles and budget

### 19.1 Roles

| Role | AppFunction *(proposed)* | Sync | Calls per step | Slice |
|---|---|---|---|---|
| Position render | `DramaRender` | yes | positions (1-3) + repairs | S2 |
| Reader close | `DramaNarrativeClose` | yes | 1 | S2 |
| Verifier | `DramaVerifier` | yes | 1 batched + repairs | S2 |
| Load-bearing extraction | `DramaExtraction` | yes | 1 batched | S2 |
| Texture extraction | `DramaExtraction` (texture mode) | async | 1 | S3 |
| Outline (optional) | `DramaOutline` | async | 1 per K steps | S4 |
| Genesis | `DramaGenesis` | every session start (A-45) | per setup | S2 |
| Interrogation | `DramaInterrogation` | operator-triggered | 1 per message | S7 |

Stages 0-5 and 10 make no LLM calls. Every role is seeded to the model currently assigned to `RolePlayGeneration`
(DeepSeek flash, O-5) as explicit Model Manager rows (A-33). Each role resolves its model through `IModelResolutionService` with its own
`AppFunction` (Model Manager, UI-backed); missing configuration fails fast.

### 19.2 Budget comparison

The legacy step makes per-interaction calls (sync encounter detection + async semantic inference per interaction)
plus actor selection, ordering, location detection, steer generation, and decision points. The Drama Engine replaces
these with positions + close + one verifier + one extraction (+ repairs). W0 measures both (M11) and reports them for
visibility (O-4: no targets).

### 19.3 Harness (W0)

- A console harness *(proposed: `DreamGenClone.SessionHarness`)* that runs full multi-turn sessions through the real
  services against a copy of the database.
- Composition options for the W0 spec: (a) host the Web application's service container in-process
  (`WebApplicationFactory` with configuration overrides), or (b) extract the 443 inline registrations in `Program.cs`
  into a reusable registration method. Precedent for a separate working database: `CorpusRunner`'s
  `RunnerRepositoryConnections` (read-only configuration DB + separate working DB). *(Planning 2026-11-03: option (a)
  chosen - `SLICE-S1.md` section 2.1.)*
- Outputs: N-run distributions per metric, LLM-judge rubric scores, call counts, latency, cost, contract-adherence
  and leak rates, per-role model qualification reports.
- **Headless mode (A-44)**: runs the pure layers for many seeds with no LLM (each plan treated as rendered, its planned
  facts committed) and reports the no-script metrics: distinct milestone orders, basins reached, tendency-on versus
  tendency-off differences, stalls, and never-reached storylets. A fixed-seed subset runs in the default test suite.

## 20. Persistence and compatibility

- New tables *(proposed)*: `DramaSessions` (seed, pinned catalog versions, status, engine settings ref),
  `DramaSteps` (journal), `DramaLlmCalls`, `DramaStateSnapshots`, `DramaFacts` and `DramaBeliefs` (projections,
  rebuildable from the journal), `DramaCatalogEntries`, and the FTS5 index (S7). Follow the existing
  `CREATE TABLE IF NOT EXISTS` conventions in `SqlitePersistence`.
- `RolePlaySession` gains an engine kind (Legacy / Drama). `RolePlaySessionStatus` gains `Completed` (set only by the
  Drama Engine).
- Compatibility projection (A-27): positions -> `RolePlayInteraction` (engine agents as NPC or custom actors, the
  operator agent as user), close -> `System`; one `RolePlayTurn` per step. An S2 contract test runs the scene-image
  beat analysis on a Drama session to prove the image pipeline still works (E12).
- The snapshot DB refresh includes the Drama tables; API keys stay blanked.
- `DATA-MODEL.md` (Phase C) was written 2026-11-03: the full ontology at entity level, plus the S2 subset at
  column/JSON level, frozen at G1.

## 21. Observability and operator inspection

- Debug event kinds *(proposed)*: `DramaStepStarted`, `DramaWorldAdvanced`, `DramaStoryletSelected` (eligible set,
  scores, draw), `DramaCheckResolved`, `DramaContractIssued`, `DramaRenderCompleted`, `DramaVerifierResult`,
  `DramaRepairAttempt`, `DramaProseDeviation`, `DramaExtractionResult`, `DramaFactCommitted`, `DramaBeliefChanged`,
  `DramaIntentionsComputed`, `DramaMilestoneRecorded`, `DramaArcRecognized`, `DramaSteerApplied`, `DramaBoundaryBlocked`,
  `DramaConfigResolved`, `DramaStepCommitted`, `DramaStepFailed`. All are written through the existing
  `RolePlayDebugEventSink`.
- Story-state inspector (S4): agents and their current intentions, dyads, beliefs matrix, reasons, recognized arcs and
  basins, recent decisions with salience breakdowns ("why did this happen").
- DbQuery named commands *(proposed)*: `drama-steps <sessionId>`, `drama-state <sessionId> [step]`,
  `drama-replay <sessionId>`.

## 22. Legacy coexistence and cutover (W6)

### 22.1 Routing

A session is created with an engine kind. The sessions list routes Drama sessions to the Drama workspace page; legacy
pages and services are unchanged. The Drama Engine has its own auto-run loop.

### 22.2 Isolation (I-10)

Drama Engine code must not reference: `NarrativePhase`, `NarrativeGateProfile*`, `ScenarioLifecycleService`,
`ScenarioSelectionService`, `ThemeMachine*`, `ClimaxBeatEntry` / `IClimaxBeatRepository`, `DecisionPointService`,
`SteerGenerationJobHandler`, `RolePlayAdaptiveStateService`, `CharacterStatProfileV2`, the legacy prompt slots,
`WifeWillingnessCalculator`, `RolePlayDerivedFormulaEvaluator`.

Drama Engine code may reuse: scenario, character, and location domain and services; `CharacterProfiles` as prior
sources; `PhysicalAttributesFormatter`; `LocationNodeTextResolver`; `ActorViewTextResolver` / `SpatialViewResolver`;
the completion client and `IModelResolutionService`; `RolePlayDebugEventSink`; the background job queue;
`SqlitePersistence` conventions; the `SessionCloneForkService` pattern; Model Manager.

### 22.3 Cutover inventory (B-191)

Cutover (A-36) happens once G3 passes: the Drama Engine becomes the default engine for new sessions and every item
below is first marked obsolete/deprecated (code attributes, UI labels, catalog flags) while legacy sessions stay
viewable. Purging the items is a later, separate step.

`NarrativePhase` (+ UI badges and tests), gate profiles and rules, `ScenarioLifecycleService`,
`ScenarioSelectionService` + active-scenario and manual-override locks, theme machine, phase guidance storage, the
Climax beat sheet (`ClimaxBeatEntry`, `[BeatStyle:episodic]`), primer mandates (`SystemPrimerSlot`),
`DefaultOpeningGuidanceText`, the steer-generation job and its options UI, decision points, the B-034 willingness block
and calculator, derived formulas, legacy encounter detection and semantic inference jobs, adaptive intensity
transitions, legacy prompt slots, the legacy auto-complete loop, instruction docs that describe legacy behavior
(`pacing-directive-findings`, `rp-prompt-injection-reference`, `001-final-writing-instruction-debug`), legacy data
purge, snapshot DB refresh, removal of legacy tests (with operator approval per the test rules), and the fallback
debt list reaching zero.

## 23. Deferred and out of scope

Belief level 3; embedding-based retrieval; persistent LLM agents (B-174 Option A);
multi-moment montage steps before S5; the LLM outline before S4; video pipeline changes; any change to the existing
global content rules beyond moving them into data.

## 24. Risk register (round 4)

| Risk | Likelihood | Impact | Mitigation / trigger |
|---|---|---|---|
| Renderer ignores contracts | medium | high | V1 measures adherence first; repair loop; per-role model qualification |
| Channel format non-compliance | medium | high | V1 compliance check on DeepSeek flash; parser + repair; two-pass split as a renderer-template configuration change (A-35) |
| Storylet authoring burden | high | high | Content is migrated from legacy data (fate map in `CONTENT-MIGRATION-PLAN.md`), not authored from scratch; LLM-assisted conversion with validator and coverage rules; guided editors |
| Migrated content drifts from the legacy intent or is sanitised in conversion | medium | high | Conversion on DeepSeek flash (writes explicit prose); provenance on every entry; validator, coverage, and first-run tests; worked examples in `CONTENT-MIGRATION-PLAN.md` section 10 as conversion fixtures; guided editors to correct entries |
| Engine ships with empty catalogs or wireframe editors | low (after round 4b) | high | I-15..I-17; per-slice content and editor deliverables; G2 / G3 first-run and editor checks |
| A script re-enters under new names (stages, beat chains, timers, phase prose in contracts) | medium | high | I-18; static validator rules; headless divergence, tendency-off, and basin checks at every gate (A-44) |
| Emergent sessions feel aimless | medium | medium | Situation interest and the intensity envelope shape rhythm; tendencies bias within a cap; world-initiated opportunities; operator steer; the headless simulator reports stalls and flat runs |
| CEL becomes a programming language | medium | medium | Fixed function set; registry-typed paths; no loops or user functions |
| Step latency too high for auto-play | medium | medium | Batched verifier and extraction; latency reported by the harness (O-4: no targets); async texture |
| Database growth | medium | medium | Snapshots every K steps; compaction; retention config |
| Inexpensive agents corrupt large Razor files | high | medium | Extract shared components in small steps; razor-editing rules; stronger-model review on UI tasks |
| Scope creep (new "cores") | high | high | Change control (section 25) |
| Legacy churn during the build | medium | medium | Freeze policy (O-6); strangler isolation |

## 25. Change control

A new requirement must first be expressed with existing mechanisms: a registry dimension, a catalog entry (storylet,
fact type, reason, arc recognizer, boundary), or a CEL rule. If it cannot be, it needs an architecture change request
recorded in this folder with impact analysis (affected contracts, invariants, slices, data model) and operator
approval before any spec or task changes.
