# B-170 - Implementation Handoff Brief (for the implementation-planning session)

| Field | Value |
|---|---|
| Audience | The next model session that turns the accepted architecture into a data model, slice specs, and task lists; then the inexpensive coding agents that execute the tasks |
| Status | READY 2026-11-03. Round 4b (same day): operator decisions recorded (no open inputs); content migration, first-run completeness, and guided editors are in scope (`CONTENT-MIGRATION-PLAN.md`). Round 4c (same day): no-script correction - arcs observe, characters drive selection, headless no-script checks (ARCHITECTURE-V2 I-18, A-38..A-44). Round 4d (same day): session genesis is the mandatory session start from S2; the character model waits for the B-193 design round (A-45..A-47, I-19). Second operator decision set O-10..O-18 recorded the same day (plan format, B-193 answers, live-run machine, epic branch). **PLANS WRITTEN 2026-11-03: P1-P6 delivered (section 2); the operator accepted the B-193 spec and approved the plans the same day (O-19); the next step is executing S0** |
| Authority | `ARCHITECTURE-V2.md` is binding. Do not re-open accepted decisions; use change control (ARCHITECTURE-V2 section 25). |
| Code gate | No code is written in the planning session. Every implementation slice needs the RP-engine change gate (plan + blast radius + operator go-ahead); once approved, the slice plan is executed to completion without re-asking. |

---

## 1. Reading order

1. `ARCHITECTURE-V2.md` - binding architecture: decisions (section 2), invariants (section 3), vocabulary (section 5),
   step pipeline (section 7), contracts (section 9), module layout (section 8.3), guided editor standard (section 18.1),
   isolation rules (section 22).
2. `CONTENT-MIGRATION-PLAN.md` - what legacy content becomes (fate map), what is genuinely new, the migration
   pipeline, coverage per slice, and the first-run requirement.
3. `specs/Planning/B-193-character-relationship-genesis-model/README.md` and its `DESIGN-SPEC.md` (accepted 2026-11-03) -
   the character, relationship, sexual-self, and session-genesis model, with the analysis of all 46 profiles.
4. `FINDINGS-REMEDIATION-PLAN.md` - what each finding requires and how it is verified (these become acceptance criteria).
5. `EXECUTION-PLAN.md` - slices S0..S9b and the binary gates G0..G3.
6. B-173 / B-174 / B-175 `DESIGN-SPEC.md` - read the "Round-4 amendments" section of each FIRST; the amendments win.
7. `DESIGN-QUESTIONS-2026-11-02.md` section G and the F-sections it amends (product intent for the social model).
8. `THEME-DATA-INVENTORY-2026-11-02.md` - theme data detail and the non-theme scripting surfaces (section 7).
9. `.github/copilot-instructions.md` and `.github/instructions/drama-engine.instructions.md` - repo rules.

Skip the README Parts 6-8 body text unless a section is explicitly referenced; the banners point to the binding text.

## 2. Deliverables of the planning session (in order)

| # | Deliverable | Content | Location |
|---|---|---|---|
| P1 | `DATA-MODEL.md` (Phase C) | Full ontology at entity level (every entity in ARCHITECTURE-V2 section 9 + world objects, tendencies, boundaries, catalog kinds); the S2 subset at column and JSON level (DDL, catalog JSON schemas, the S2 dimension registry, CEL path list, the debug event payloads); source of truth and fail-fast behavior per entity; retention per table. The agent, dyad, preset, origin-type, compatibility, and genesis-seed entities follow the accepted B-193 spec (A-47) | this folder |
| P2 | `SLICE-S0.md`, `SLICE-S1.md`, `SLICE-S2.md` | One slice spec each (template in section 6; format confirmed by the operator, O-10) | this folder |
| P3 | `TASKS-S0.md`, `TASKS-S1.md`, `TASKS-S2.md` | Ordered task lists (template in section 7) with dependencies and model tier | this folder |
| P4 | `CONTENT-S2.md` (S2 content manifest) | Every catalog entry "The Party" needs (storylets with initiators and intentions, the agendas of every principal agent and guest, the party's world events, reasons, arc recognizers with basins, fact types, dimensions, priors for Becky / Dean / the husband, dyads, boundaries, rungs, tempo bounds, timeframe and its intensity envelope, engine settings, background guests, Model Manager rows): kind, entry id, legacy sources (query + row ids from `DreamGenClone.DbQuery/queries/b170-*.sql`), method (D / L / G per `CONTENT-MIGRATION-PLAN.md` section 4), and the validator / coverage rule that accepts it. The entries themselves are produced by S2 conversion tasks under the no-script rules (`CONTENT-MIGRATION-PLAN.md` section 4.1), not hand-written | this folder |
| P5 | `EDITORS-S2.md` (guided editor specs) | One screen spec per S2 catalog kind meeting `ARCHITECTURE-V2.md` section 18.1 (fields with help text and examples from the seeded content, pickers, CEL builder use, previews, versioning), plus the Drama section of the existing scenario editor and of the existing session-creation flow | this folder |
| P6 | Backlog updates | B-176..B-192 rows moved `new` -> `planned` as their slice tasks are written | `specs/Planning/backlog.md` |

Plan S3..S9 only after G2, using the evidence from S1 and S2. Do not write tasks for later slices now.

**Delivered 2026-11-03:** P1 `DATA-MODEL.md` (draft; the S2 subset freezes at G1);
P2 / P3 `SLICE-S0.md` + `TASKS-S0.md`, `SLICE-S1.md` + `TASKS-S1.md`, `SLICE-S2.md` + `TASKS-S2.md` (S2 tasks released
after G1); P4 `CONTENT-S2.md`; P5 `EDITORS-S2.md`; P6 backlog rows moved to `planned`; plus
`specs/Planning/B-193-character-relationship-genesis-model/DESIGN-SPEC.md`. **Accepted and approved by the operator
2026-11-03 (O-19).**
Execution order: S0 (any machine) -> S1 (code anywhere; live runs on the main machine) -> G1 -> S2.

## 3. Slice roadmap (summary; detail in `EXECUTION-PLAN.md`)

| Slice | Goal | Backlog | Exit gate |
|---|---|---|---|
| S0 | Stabilize: B-171 fix, B-172 baseline (28 tests excused, O-1), B-176 fallback audit + architecture guard test | B-171, B-172, B-176 | G0 (binary checks, `EXECUTION-PLAN.md` section 3) |
| S1 | Evidence: W0 harness (legacy baseline + model confirmation) and the V1 Wizard-of-Oz experiment on DeepSeek flash | B-177, B-178 | G1: V1 checks pass, `DATA-MODEL.md` S2 subset frozen |
| S2 | Drama Engine walking skeleton on the existing scenario "The Party", with migrated content, guided editors for the S2 kinds, the headless simulator, and minimal session genesis | B-179 (+ minimal subsets of B-180..B-189) + B-192 | G2: zero-entry first run, 10 auto-play completions, both endings occur, replay matches, no-script checks NS-1..NS-8, every session starts from its own genesis seed, operator play test |
| S3 | Social depth (the B-193 character model in full, full session genesis, texture extraction, all presets / reasons / origin types) | B-187, B-189, B-182, B-180, B-192 | - |
| S4 | Director depth (arc recognizers and basins for every tendency, consequence dynamics, intensity ladder, steer, boundaries, verifier depth, inspector; all tendencies migrated) | B-186, B-184, B-185, B-183, B-192 | - |
| S5 | World depth (multi-day clock, schedules, objects, off-screen, montage, extend; Campground and Forbidden Renovation complete) | B-188, B-192 | - |
| S6 | Edits, forks, replay tooling, compaction, editor completion | B-181, B-182 | - |
| S7 | Interrogation v1 (genesis moved to S2 / S3) | B-190 | - |
| S8 | Completeness: content coverage audit, guided-editor audit, first-run test for all scenarios, image coupling verification | B-192, B-182 | G3: all scenarios pass first run; operator play test |
| S9a | Cutover + deprecation (Drama default for new sessions; legacy marked obsolete; branch merged) | B-191 | Cutover done |
| S9b | Purge (eventual, operator's timing) | B-191 | Legacy removed; debt list zero; snapshot refreshed |

## 4. Slice S1 detail

### 4.1 W0 session harness (B-177)

- Runs N sessions x M steps for a configured setup through the real services; legacy engine first, Drama Engine from
  S2.
- Database: a copy of the dev DB per run (precedent: `CorpusRunner`'s read-only configuration DB + separate working
  DB). Never write to `dreamgenclone.dev.db`. Never stop the running web app.
- Composition: decided 2026-11-03 - (a) `WebApplicationFactory` hosting with configuration overrides (content
  root set to `DreamGenClone.Web`, connection string pointed at the copy, image/video/RunPod jobs disabled); (b)
  extracting the ~440 inline registrations in `Program.cs` was rejected (legacy freeze, drift risk). See
  `SLICE-S1.md` section 2.1.
- Captures per step: prompts and outputs, LLM calls by `AppFunction`, latency, token counts (and cost where the
  provider reports it), debug events.
- Metrics (definitions in the S1 spec; reported for visibility - pass/fail lives in the binary gate checks of
  `EXECUTION-PLAN.md` section 3): outcome and arc diversity, discovery rate,
  crossing-vs-resisted ratio, contract adherence, leak rate, tempo adherence (words + time jumps), intensity variance,
  refusal / sanitisation rate, plausibility (LLM-judge rubric), calls per step, step latency p50 and
  p95, cost per session (O-4: no targets).
- Model-confirmation mode: run each LLM role's fixture prompts against the seeded model (DeepSeek flash, O-5) and
  record pass/fail per role (precedent: `specs/model-evaluation/scripts/`). It confirms the model; it does not choose
  one.
- Reports: machine-readable JSON plus an operator-facing Excel workbook (operator preference for human-facing reports).
- Live runs are opt-in and never part of the default `dotnet test` run. They execute only on the operator's main machine
  (O-17); other machines run offline tests over recorded journals.

### 4.2 V1 Wizard-of-Oz experiment (B-178)

- Question: do production renderer models honor engine-decided outcomes, channelled output, view-scoped knowledge, and
  stop/tempo constraints well enough - with at most one repair - and do the results read as more plausible and
  story-like than legacy prose?
- No engine changes. Scripts live under `tools/` (approved-tools rule: README + pinned requirements; outputs to
  git-ignored paths).
- Inputs: 3 situations from "The Party" x 2 decided outcomes each (for example: a covert touch that the husband does /
  does not notice; a kiss that is accepted / refused; an alibi that is believed / doubted). For each: (L) the legacy
  prompt taken from `PromptBuilt` debug events where a legacy session exists (see
  `.github/instructions/prompt-extraction.instructions.md`; otherwise generated by the harness), and (D) a hand-built
  Drama prompt (ARCHITECTURE-V2 section 12.3 sections, view-scoped history, contract with the decided outcome, stop
  condition, tempo, channel format from the renderer template configuration, A-35).
- Conditions: DeepSeek flash (the production roleplay model, O-5); N = 10 samples per prompt at the production
  temperature; runs on the operator's main machine (O-17).
- Measures: contract adherence (with special attention to "refuse" and "does not notice" branches), outcome adherence,
  channel-format compliance, leak rate, tempo overrun, refusal / sanitisation rate, recovery rate after one repair.
  Pass/fail: the G1 checks in `EXECUTION-PLAN.md` section 3.
- G1 outcomes: (a) proceed as designed; (b) proceed with a stronger repair loop; (c) replace in-band channel tags with
  a two-pass split (render, then a cheap split call) - a renderer-template configuration change (A-35);
  (d) if outcome adherence fails the G1 check after repair, raise an architecture change request (for example: state
  the decided outcome as an already-happened fact rather than an instruction, or render smaller units).

## 5. Slice S2 detail (walking skeleton on "The Party", B-179 + B-192)

No hand-authored content: every entry comes from the migration pipeline (`CONTENT-MIGRATION-PLAN.md` section 8) and is
listed in `CONTENT-S2.md` with its legacy sources.

| Aspect | S2 scope |
|---|---|
| Scenario | The existing scenario "The Party": Becky = wife, Dean = other man, the husband (today the operator persona) as an agent controllable by the engine or the operator per session; locations Game Room, Secluded Garden - Hot Tub Overlook, Bunkie's - Tiny Cabins, The Den - Other Man's Overnight Room, Guest Room; background host and guests (generated, rendered-cast cap) |
| Clock | Single-day timeframe migrated from the scenario (early evening -> next morning) with its intensity ceiling envelope (A-41); duration steps per the migrated tempo bounds, including the overnight skip; one moment per step; the party's events as `World` storylets keyed to clock time; no per-agent schedules |
| Social state | The S2 subset of the dimension registry from the stat -> dimension map (`CONTENT-MIGRATION-PLAN.md` section 6), covering the agendas of every principal agent; presets for Becky, Dean, and the husband in the B-193 layered model, individualized per session by genesis; intentions derived per agent from its own state and view (A-39) |
| Genesis | Every session starts with genesis (A-45): validation, gap analysis, LLM proposals with provenance (`DramaGenesis` on DeepSeek flash), a review screen, and auto-accept for auto-play and the first-run test. The session seed is journaled as step 0 and individualizes what the scenario leaves open - origins, backstory, sex life, desires, fantasies, limits, click (A-46) |
| Beliefs | Levels 0..1, including a false belief created by a lie storylet |
| Reasons | Starter reasons from `CONTENT-MIGRATION-PLAN.md` section 9 (neglect, intimacy needs gap, curiosity, opportunity + chemistry) with CEL entry and progress rules |
| Arcs | Arc recognizers converted from the three party-relevant tendencies, each with at least two basins (for example hidden affair, recommitment, discovered, sanctioned, stalemate); they observe and choose the closing, never select (A-38, A-42) |
| Storylets | Situations with owners, converted under the no-script rules (`CONTENT-MIGRATION-PLAN.md` section 4.1) and grouped by source, never by order: Becky's agendas (seek attention, enjoy the party, keep her distance), Dean's (pursue or befriend, per his strategy), the husband's (enjoy the games, check in on her, drink, get jealous), the guests' (pull people into games, gossip, notice), the world's (the party's schedule: games, the hot tub, bedtime, morning), per-pair escalation rungs, lies and alibis, noticing and discovery, the consequences of refusal, and basin closings. No sequence is authored; the headless simulator shows which orders emerge |
| Pipeline | All stages 0-12 at minimal depth: deterministic + LLM verifier, synchronous load-bearing extraction only, journal + replay + "retry prose" / "retry step", compatibility projection, debug events, completion; plus the headless simulator over Layers 1-2 (A-44) |
| Config and seeding | Content pack under `content/drama/`, validated in tests, seeded idempotently at startup and by a DbQuery named command (A-33); every Drama `AppFunction` seeded to the model assigned to `RolePlayGeneration`; engine settings, verifier policy, boundary rules (global no-same-sex rule + scenario rules), rungs, tempo bounds as catalog entries |
| UI | Guided editors for every S2 kind (`EDITORS-S2.md`); the existing scenario editor gains its Drama section; the existing session-creation flow gains the engine choice and a pre-filled Drama section; minimal Drama workspace: continue, free-text steer, storylet suggestions, transcript with private text styled, link to the debug page; the transcript rendering is extracted from `RolePlayWorkspace.razor` into a shared component, not forked |
| Tests | Table-driven domain tests per component; CEL validator tests; content-pack validation and coverage tests; first-run test (fresh database copy -> seed -> create a Drama session from "The Party" -> auto-play to `Completed`); headless no-script tests NS-1..NS-8 with fixed seeds (`EXECUTION-PLAN.md` section 3.1); journal replay test; isolation architecture test; image-pipeline contract test on a Drama session; boundary rejection tests |
| G2 acceptance | The G2 checks in `EXECUTION-PLAN.md` section 3 |

## 6. Slice spec template (`SLICE-Sx.md`)

1. Goal and exit gate.
2. In scope / out of scope (explicit lists).
3. Contracts introduced or changed (copied from `DATA-MODEL.md` with exact names and types).
4. Configuration introduced (catalog kinds, entries, UI surface, fail-fast diagnostics).
5. Pipeline stages touched and their behavior at this depth.
6. Legacy touch points (must be empty except routing and shared-component extraction; each one needs the RP-engine
   gate plan).
7. Acceptance criteria (binary checks: the slice's gate checks in `EXECUTION-PLAN.md` section 3 +
   `FINDINGS-REMEDIATION-PLAN.md` "Verified by" lines).
8. Content migrated in this slice (manifest with legacy sources) and the guided editors delivered (I-15, I-16).
9. Test plan (unit, contract, replay, architecture, content validation, first-run, harness).
10. Risks and the stop conditions that trigger an architecture change request.

## 7. Task template for inexpensive coding agents (`TASKS-Sx.md`)

```text
## T-S<n>-<nn>: <imperative title>
- Workstream / backlog: <W..> / <B-...>
- Depends on: <task ids>
- Model tier: cheap | strong
- Read first (at most 5 files): <paths>
- Create / modify (explicit paths): <paths>
- Contract: <signatures, records, DDL, JSON schema - copied verbatim from the slice spec>
- Behavior: <numbered rules, including every failure case and its exact diagnostic text>
- Tests: <test class names and cases; table-driven where possible>
- Out of scope: <explicit>
- Done when: build green; all tests green (new and existing); architecture tests green; no literal defaults;
  listed debug events emitted; listed docs updated
```

Sizing and readiness rules:
- One responsibility per task; about 400 changed lines or fewer; at most 5 non-test files.
- No design decisions are left to the coding agent. Any ambiguity: the agent stops and asks; it never guesses.
- Razor tasks follow `.github/instructions/razor-editing.instructions.md` micro-steps and get a stronger-model review.
- A task is ready when its contract, behavior, tests, fixtures, and dependencies exist.
- Tests are written with (or before) the implementation; domain logic uses table-driven cases.

## 8. Model assignment

| Work type | Tier | Reason |
|---|---|---|
| Domain pure logic (CEL, selector, checks, committer, views) | cheap, with full spec and tests | Deterministic and testable |
| Repositories, DDL, importers | cheap | Pattern-following (`SqlitePersistence` conventions) |
| LLM adapter plumbing | cheap | Pattern-following (`IModelResolutionService`, completion client) |
| Prompt text for render, verifier, extraction, close, genesis, interrogation | strong + harness evaluation | Quality and compliance decide outcomes |
| Step orchestrator, atomic commit, journal | strong | Cross-cutting and failure-sensitive |
| Razor UI and shared-component extraction | cheap in micro-steps + strong review | Corruption risk in large Razor files |
| Content conversion: deterministic converters (D) | cheap | Field-to-field mapping with tests |
| Content conversion: LLM-assisted (L) and generated (G) entries | strong-model-written conversion prompts in `tools/`, executed through the W0 harness host on DeepSeek flash, + automated validator and coverage tests | The operator is not required; provenance is recorded per entry (I-17) |
| Architecture and isolation tests | cheap | Well-defined |
| Slice review before each gate | strong | Integration risk |

## 9. Review gates

- Per task: automated build + tests + architecture tests; reviewer checklist (contract match, no defaults, debug
  events, tests meaningful).
- Per slice: stronger-model review of high-risk diffs (orchestrator, commit, journal, prompt builder, shared-component
  extraction, any legacy touch point); harness run; operator demo.
- Gates G0..G3: the binary checks in `EXECUTION-PLAN.md` section 3; G2 and G3 add the operator play test.

## 10. Repository guardrails (summary)

- RP-engine change gate per slice; no fallbacks; behavior config lives in DB catalogs with UI, never in `appsettings`
  (appsettings is not UI-backed - use it only for infrastructure such as connection strings).
- Never stop or kill the running web app; build and test while it runs; the harness uses database copies.
- Work happens on the branch `b170-drama-engine`, created from `development` when S0 starts (O-18). Live AI runs happen
  only on the operator's main machine (O-17); tasks for other machines are code plus offline tests.
- Never use `git restore` / `git checkout --` / `git reset --hard`; forward fixes only. No commits unless the operator asks.
- Database inspection through `DreamGenClone.DbQuery` (add named commands; do not create ad-hoc query projects).
- Razor editing rules; reuse shared components; never fork existing UI pipelines.
- Every change leaves the test suite green; live harness runs are opt-in.
- Never commit `dreamgenclone.dev.db`; only the snapshot DB is tracked.
- Approved reusable tools live in `tools/` with a README and pinned requirements.

## 11. Known pitfalls

- **The script trap (I-18).** A spec, task, or conversion prompt that orders situations ("first X, then Y"), gates them
  on a stage, a count, or a threshold, gives the director a "what happens next" plan, or copies directive prose into a
  contract is rebuilding the legacy phase system under a new name. Stop and raise it; the no-script checks
  (`EXECUTION-PLAN.md` section 3.1) will fail it anyway.
- Name collisions: `StoryEngineService` (story mode) and the `RolePlayV2*` tables already exist. Use `Drama`.
- `RolePlayEngineService.cs` (9,914 lines) and `RolePlayWorkspace.razor` are off-limits to Drama Engine tasks except for routing and
  shared-component extraction.
- Interactions are stored inline in `Sessions.PayloadJson`; the compatibility projector must use the session save
  path, not raw SQL.
- `RolePlayDebugEvents` already bloats the dev DB; Drama debug events reference journal ids instead of embedding prompts.
- Adding `AppFunction` values requires the Model Manager to expose them; check the existing function-default patterns.
- The baseline has 28 failing tests until B-172 lands (excused per O-1: skipped with an explicit reason). On machines
  with `core.autocrlf=true` two more fail (`QwenPromptEnhancerPromptAssetTests`, hash of CRLF-converted vendored
  prompts; measured 2026-11-03: 30 failed / 4,908 passed / 4,938 total, about 6 minutes); S0 task T-S0-02 fixes them.
- Existing hardcoded behavior to never copy: `RolePlayDerivedFormulaEvaluator`, `WifeWillingnessCalculator`,
  `SystemPrimerSlot` mandates, `DefaultOpeningGuidanceText`, the Climax beat sheet. Their KNOWLEDGE is migrated as
  data per the fate map; their code and formats are not.
- Seeding is a data migration, not a fallback: the seeder writes catalog rows once per content-pack version and never
  overwrites operator edits; runtime code reads catalog tables only and never the content-pack files.
- The workspace may hold only the snapshot DB. Inventory queries run against a git-ignored copy
  (`CONTENT-MIGRATION-PLAN.md` section 3); never write to `dreamgenclone.snapshot.db`.

## 12. Inputs still needed from the operator

None open. The B-193 questions were answered on 2026-11-03 (O-11..O-16); its `DESIGN-SPEC.md` was written and accepted
the same day, and the operator approved the plans (O-19). O-1..O-19 are recorded in ARCHITECTURE-V2 section 2.3. S0
executes now; S1 starts after G0; S2 tasks are released after G1.
