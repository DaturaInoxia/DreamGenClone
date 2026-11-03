# B-170 - Execution Plan (round 4, 2026-11-03)

| Field | Value |
|---|---|
| Parent | B-170 epic (`README.md`) |
| Purpose | Turn the epic into a gated, reviewable path from analysis to implementation |
| Rule | Every phase ends with an artifact; nothing proceeds past a phase without its artifact + operator sign-off where the gate requires it |
| Binding architecture | `ARCHITECTURE-V2.md` (Drama Engine); content scope `CONTENT-MIGRATION-PLAN.md`; findings plan `FINDINGS-REMEDIATION-PLAN.md`; next-session brief `IMPLEMENTATION-HANDOFF.md` |
| Status | Rewritten 2026-11-03 after the round-4 review (all findings accepted). Round 4b (same day): operator decisions recorded, content migration made continuous, gates made binary, cutover split from purge. Round 4c (same day): no-script checks NS-1..NS-8 added to G2 and G3 (section 3.1). Round 4d (same day): session genesis moved to S2 / S3; the B-193 character-model spec gates the G1 data-model freeze. The pre-round-4 plan (W-spec queue + Stage 2 ordering decision) is superseded. |

## 0. Where we are

- DONE: as-built analysis (README), research trio B-173/B-174/B-175 (2026-11-03), round-4 architecture review
  (accepted), `ARCHITECTURE-V2.md`, `CONTENT-MIGRATION-PLAN.md`, `FINDINGS-REMEDIATION-PLAN.md`,
  `IMPLEMENTATION-HANDOFF.md`, backlog B-176..B-193, operator decisions O-1..O-18 (all recorded).
- DONE 2026-11-03 (planning session): `DATA-MODEL.md` (draft), `SLICE-S0/S1/S2.md`, `TASKS-S0/S1/S2.md`,
  `CONTENT-S2.md`, `EDITORS-S2.md`, the B-193 `DESIGN-SPEC.md`, backlog rows moved to `planned`. The operator accepted
  the B-193 spec and approved the plans the same day (O-19).
- NEXT: S0 executes on the new branch (G0); then S1 (G1: harness legacy run, V1 verdict, data-model freeze); S2 tasks
  are released after G1.

## 1. Phases

| Phase | Content | Status |
|---|---|---|
| A - Stabilize | Slice S0: B-171, B-172, B-176 (fallback audit + architecture guard test), legacy freeze policy (O-6) | Planned (`SLICE-S0.md`, `TASKS-S0.md`) |
| B - Research trio | B-173, B-174, B-175 design specs | DONE 2026-11-03 (amended in round 4) |
| B2 - Evidence | Slice S1: W0 session harness (B-177) + V1 Wizard-of-Oz experiment (B-178) | Planned (`SLICE-S1.md`, `TASKS-S1.md`) |
| C - Consolidated data model | `DATA-MODEL.md`: full ontology at entity level + the S2 subset at column/JSON level; S2 subset frozen at G1; later slices extend it additively | Drafted 2026-11-03; freezes at G1 |
| D - Content migration | W17 (B-192), continuous from S2: each slice migrates the content its mechanisms need (`CONTENT-MIGRATION-PLAN.md` section 9); completeness audit in S8 | Planned (S2 manifest: `CONTENT-S2.md`) |
| E - Slice specs | `SLICE-S0.md`, `SLICE-S1.md`, `SLICE-S2.md` + task lists now; S3..S9 after G2 | Written 2026-11-03 (+ `EDITORS-S2.md`) |
| F - Ordering decision | Superseded by slices and gates | Closed |
| G - Implementation | Slices S2..S9, each through the RP-engine change gate | Planned |

## 2. Slices

| Slice | Goal | Backlog | Entry | Exit |
|---|---|---|---|---|
| S0 | Stabilize | B-171, B-172, B-176 | Decisions recorded 2026-11-03 (O-1, O-2, O-6) | G0 |
| S1 | Evidence: harness with legacy baseline + model qualification; V1 experiment | B-177, B-178 | V1 scripts may start immediately (no engine code, parallel to S0); harness code needs G0 | G1 |
| S2 | Drama Engine walking skeleton on the existing scenario "The Party", end to end, with migrated content, guided editors for the S2 kinds, the headless simulator, and minimal session genesis at every session start | B-179 + minimal subsets of B-180..B-189 + B-192 (The Party content) | G1; `DATA-MODEL.md` S2 subset frozen | G2 |
| S3 | Social depth: the B-193 character model in full, full session genesis (interview, compatibility preview, sexual self), texture extraction, all presets / reasons / origin types migrated or generated | B-187, B-189, B-182, B-180, B-192 | G2 | Slice review |
| S4 | Director depth: arc recognizers and basins for every tendency, consequence dynamics, intensity ladder, steer, boundaries, verifier depth, story-state inspector; all tendencies migrated | B-186, B-184, B-185, B-183, B-192 | S3 | Slice review |
| S5 | World depth: multi-day clock, schedules, world objects, off-screen storylets, montage steps, extend; Campground and Forbidden Renovation complete | B-188, B-192 | S4 | Slice review |
| S6 | Edits, forks, replay tooling, compaction, editor completion | B-181, B-182 | S5 | Slice review |
| S7 | Interrogation v1 (genesis moved to S2 / S3 in round 4d) | B-190 | S6 | Slice review |
| S8 | Completeness: content coverage audit, guided-editor audit, first-run test for all scenarios, image coupling verification | B-192, B-182 | S7 | G3 |
| S9a | Cutover + deprecation: Drama becomes the default engine for new sessions; legacy marked obsolete/deprecated; epic branch merged | B-191 | G3 | Cutover done |
| S9b | Purge (eventual, operator's timing): legacy code, tables, tests removed; debt list zero; snapshot DB refreshed | B-191 | Operator says when | Legacy removed |

Every slice also delivers its share of the content migration and the guided editors for the catalog kinds it
introduces (I-15, I-16). S3..S8 may be re-ordered after G2 based on evidence; S9a and S9b are always last.

## 3. Gates (binary - A-34; "it works or it doesn't")

The numbers below are the architect's definition of "works"; the operator's sign-off is a hands-on play test.

| Gate | Passes when ALL of these are true | Sign-off |
|---|---|---|
| G0 | (1) `dotnet test` is green with the 28 excused tests skipped with the O-1 reason and no other failure; (2) B-171 thresholds read from configuration with fail-fast; (3) the architecture guard test passes: zero literal defaults in Drama Engine paths, legacy violations exactly match the recorded debt list | Architect |
| G1 | (1) The harness runs one legacy session of "The Party" end to end on a database copy and writes its report; (2) V1 on DeepSeek flash, 6 decided-outcome cases x 10 samples: every case honors its decided outcome in at least 9 of 10 samples after at most one repair, channel output parses in at least 9 of 10 samples, and the deterministic leak check finds zero leaks (otherwise: architecture change request per `IMPLEMENTATION-HANDOFF.md` section 4.2); (3) the B-193 design spec (character, relationship, sexual-self, and genesis model) is accepted by the operator; (4) `DATA-MODEL.md` S2 subset frozen | Architect + operator (B-193) |
| G2 | (1) A Drama session of "The Party" is created from the existing scenario with zero manual data entry; (2) 10 auto-play runs reach `Completed`; (3) at least one run ends in a crossing and at least one in "resisted"; (4) zero hard-boundary violations, zero flagged leaks, every contract deviation journaled; (5) replay reproduces every step's state hash in all 10 runs; (6) the scene-image pipeline renders from a Drama session; (7) every S2 catalog kind passes the guided-editor checklist; (8) the no-script checks NS-1..NS-8 (section 3.1) pass for "The Party"; (9) every session starts with genesis (auto-accept in the auto-play runs), and two sessions of "The Party" with different seeds start from different session seeds (origins, backstory, sex life, click); (10) the operator plays a session and it works | Operator play test |
| G3 | (1) The first-run test passes for all three scenarios; (2) the catalog validator reports zero errors and every coverage rule holds; (3) every catalog kind passes the guided-editor checklist; (4) the no-script checks NS-1..NS-8 pass for all three scenarios; (5) all tests green; (6) the operator plays sessions and they work | Operator play test |

### 3.1 No-script checks (I-18, A-44)

These fail a renamed phase system: a stage list fails NS-1, a theme-driven director fails NS-3 and NS-6, and a fixed
milestone order with one ending fails NS-5.

| Check | Kind | Passes when |
|---|---|---|
| NS-1 | Static (validator) | No storylet CEL reads an `arc(...)` path or a step or turn count (the registry has none); `recent.*` paths appear only in `Interest` |
| NS-2 | Static | Every storylet has an initiator; every non-`World` storylet has an intention |
| NS-3 | Static | In each scenario, every principal agent initiates storylets under at least two agendas, and at least one of them is not tagged with any transgression tendency |
| NS-4 | Static | Every arc recognizer declares at least two basins; no contract matches the arc-direction lexicon |
| NS-5 | Headless, 200 fixed seeds | The most common order of the scenario's recognized milestones occurs in at most half of the runs, and at least three basins are reached across the runs |
| NS-6 | Headless, every tendency off | Every run reaches `Completed`, and at least a quarter of the runs record a milestone - the characters' own state produces story without a theme |
| NS-7 | Headless, one tendency on vs off | The tendency's basins are reached in more runs with it on than off, and not in every run with it on - it biases and does not script |
| NS-8 | Headless | No run aborts with "no eligible storylet"; never-reached storylets are listed in the report |

### 3.2 Gate evidence (dated lines, added as checks pass)

- G1 (3): the B-193 design spec was accepted by the operator on 2026-11-03 without amendments (O-19).

## 4. Review strategy (round 4)

- Epic-level holistic reviews: STOP. Four rounds have converged.
- One targeted consistency review of `DATA-MODEL.md` + `SLICE-S2.md` against `ARCHITECTURE-V2.md` invariants before G1.
- Stronger-model code reviews at slice boundaries on high-risk diffs only: step orchestrator, atomic commit, journal,
  prompt builder, shared-component extraction from `RolePlayWorkspace.razor`, any legacy touch point, cutover removals.

## 5. Code-analysis strategy (round 4)

Targeted inventories, each an input to the named spec (the broad architecture analysis is complete):

1. Fallback inventory in RP paths -> `SLICE-S0.md` (B-176).
2. Reusable helper inventory (scenario/character/location services, B-168/B-169 resolvers, completion client + model
   resolution, debug sink, job queue, persistence conventions, fork service) -> `SLICE-S2.md`.
3. Persistence conventions, schema creation pattern, snapshot tooling -> `DATA-MODEL.md`.
4. Transcript-rendering extraction surface in `RolePlayWorkspace.razor` -> `SLICE-S2.md`.
5. Image pipeline inputs read from interactions and turns (the compatibility projection contract) -> `SLICE-S2.md`.
6. Cutover blast radius (`NarrativePhase` and the ARCHITECTURE-V2 section 22.3 list) -> the S9a/S9b specs.
7. Legacy content inventory (the `DreamGenClone.DbQuery/queries/b170-*.sql` queries, re-run on the operator's working
   database) -> `DATA-MODEL.md` and the S2 content pack.

The pre-round-4 inventories "prompt-slot change surface" and "director insertion call sites" are obsolete under the
strangler approach.

## 6. Exit criteria for the whole epic (binary)

- G3 passed and S9a done: the Drama Engine is the default for new sessions; legacy is marked deprecated. Purge (S9b)
  is a separate, later step.
- First run: every existing scenario creates a Drama session and auto-plays to completion with zero manual data entry.
- Every catalog kind is migrated, described, and editable through guided editors.
- Interrogation, session genesis at every session start, a one-night scenario, and a multi-day scenario work end to end.
- All tests green; zero fallbacks in Drama Engine paths.

## 7. Branch and environments (A-37, O-17, O-18)

The epic is built on the branch `b170-drama-engine`, created from `development` when S0 starts, and merged at S9a.
Legacy RP files stay bug-fix-only on the main line (O-6) so the merge stays clean. Worst case, the branch is orphaned.

Live AI runs - the V1 experiment, harness live runs, content conversion, and the live first-run and G2 auto-play runs -
execute only on the operator's main machine, which has the dev database and the provider keys (O-17). Other machines do
code and offline tests: domain tests, journal replay over recorded runs, the headless simulator, and the catalog
validator. Live runs record their journals as fixtures for the offline tests; keys and dev databases are never
committed.

## 8. History

The pre-round-4 plan ran Phase A (Stage 0) -> Phase B (research trio) -> Phase C (data model) -> Phase D (seed data)
-> Phase E (W-spec queue W1 -> W8 -> W2 -> W3 -> W9/W10 -> W4/W5 -> W6 -> W7 -> W11) -> Phase F (Stage 2 ordering
decision) -> Phase G (gated stages with shadow mode and CorpusRunner parity). Round 4 replaced the W-spec queue,
the ordering decision, shadow mode, and CorpusRunner parity (CorpusRunner cannot run RP sessions).

2026-11-03 (planning session): P1-P6 written. Baseline measured on a machine with `core.autocrlf=true`: 4,938 tests,
30 failed (the 28 excused by O-1 plus two line-ending hash failures that S0 task T-S0-02 fixes), about 6 minutes.
