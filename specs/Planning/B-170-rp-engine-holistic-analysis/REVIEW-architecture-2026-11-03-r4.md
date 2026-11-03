# B-170 - Architecture Review Record, Round 4 (2026-11-03)

| Field | Value |
|---|---|
| Reviewer | Independent full-architecture analysis (prompt: `REVIEW-PROMPT-ARCHITECTURE-2026-11-03.md`) |
| Verifier | Same session - every code claim re-checked against the live tree on 2026-11-03 |
| Verdict | **AMEND** (the 3-layer shape survives; the Layer 2 -> Layer 3 contract, Layer 2 mechanics, the state model, and the sequencing change) |
| Disposition | **ALL suggested changes ACCEPTED 2026-11-03.** The operator delegated design ownership to the architect ("You now own the design, apply the changes, document and persist all Suggested Changes as accepted"). |
| Folded into | `ARCHITECTURE-V2.md` (authoritative target), `FINDINGS-REMEDIATION-PLAN.md` (per-finding plan), `IMPLEMENTATION-HANDOFF.md` (next-session brief), `EXECUTION-PLAN.md` (phases/gates), README banners + corrections, DESIGN-QUESTIONS section G, B-173/B-174/B-175 "Round-4 amendments", THEME-DATA-INVENTORY section 7, backlog B-176..B-192 |
| Round 4b | 2026-11-03: operator decisions recorded; content and UI completeness gap (X1) accepted and closed in design - see section 6 and `CONTENT-MIGRATION-PLAN.md` |
| Round 4c | 2026-11-03: script re-entry under new names (X2) accepted and closed in design - see section 6.3 |
| Round 4d | 2026-11-03: character model and session genesis diluted (X3) - accepted; genesis restored and the B-193 design round opened - see section 6.4 |

## 0. Verification performed (code evidence, 2026-11-03)

| Claim | Evidence |
|---|---|
| Prompt-budget enforcement is a passthrough | `PromptBudgetEnforcer.cs:25-31` ("Budget enforcement disabled - full prompt always sent") |
| `MaxPromptChars` silently defaults to 35000 under a "fail-fast" comment; recommended value is 80000 | `RolePlayContinuationService.cs:671`; `RolePlayPromptOptions.cs:15` |
| World state slot is dormant in the live prompt | `RolePlayContinuationService.cs:796` (`WorldState = null`) |
| Every actor receives the full shared transcript (no presence/perception filter) | `RolePlayContinuationService.cs:825-828`; `InteractionHistorySlot.cs:95` |
| Persona perspective defaults to first-person internal monologue | `RolePlaySession.cs:24` |
| Intensity is phase-driven, not stat-driven; stat-average helper unused | `RolePlayAdaptiveStateService.cs:1462-1478`, `:1502-1509`, `:1551` |
| Global episodic Climax beat sheet (1a -> 8g) advanced by turn counters | `RolePlayEngineService.cs:5143`, `:5158-5197`; `ClimaxBeatEntry.cs` |
| Primer mandates (OtherMan must seduce every response; serve the theme's arc; fixed daily-life template; "beats to execute this turn") | `SystemPrimerSlot.cs:44-47`, `:76`, `:81`, `:87` |
| Default opening hardcodes "a settled, long-established couple" and is used when a scenario has none | `ScenarioGuidanceSlot.cs:24`, `:61-63` |
| Steer options must "clearly align with the active theme and this phase guidance"; options are operator menus | `SteerGenerationJobHandler.cs:200`; consumed by `RolePlayWorkspace.razor` |
| Semantic extraction vocabulary is limited to the session's selected themes' mappings | `SemanticInteractionAnalysisJobHandler.cs:144-155` |
| Semantic extraction runs as an async background job; auto-play sleeps 3 s hoping it finished | `SemanticInteractionAnalysisJobHandler.cs:275`; `RolePlayEngineService.cs:2086`; `RolePlayAutoCompleteService.cs:135` |
| Sync encounter start/boundary inference per interaction | `RolePlayEngineService.cs:3567`, `:3603` |
| Encounter-completed event definition hardcoded in code | `RolePlayEngineService.cs:5796` |
| Additional fallbacks beyond B-171 | `RolePlayContinuationService.cs:715-718` (`: 50.0`), `:827` (`: 12`); `RolePlayEngineService.cs:391` (`?? false`), `:3283-3306` (B-077 weights + `catch { /* Best-effort */ }`), `:5582`/`:5788` (`Math.Max(12, ...)`); `RolePlayDerivedFormulaEvaluator.cs` (13 hardcoded formulas, missing dims default to 50) |
| Decision points are created by the engine but only the operator resolves them; auto-play never does | `RolePlayEngineService.cs:4965`; `RolePlayAutoCompleteService.cs:113` |
| Transcript edits do not roll back derived state | `InteractionCommandService.cs:39`, `:143`; `InteractionRetryService.cs:42` |
| Hard deal-breakers are hard filters today | `RolePlayEngineService.cs:9018`; `PromptDealbreakerService.cs:33` |
| No session terminal state | `RolePlaySessionStatus.cs` (NotStarted, InProgress only) |
| CorpusRunner benchmarks the image scene-beat pipeline on frozen fixtures; it cannot run RP sessions | `CorpusBenchmarkRunner.cs:125-132`; `FrozenAdapters.cs` |
| `HusbandAwarenessProfile` is obsolete | `HusbandAwarenessProfile.cs:3` (`[Obsolete("Replaced by CharacterProfile - B-042")]`) |
| `NarrativePhase` blast radius | ~500 references in ~110 files, incl. ~85 in `RolePlayWorkspace.razor` and 30+ test files |
| Target files grew ~12% since the epic analysis | Continuation 1,901 -> 2,130; adaptive state 2,265 -> 2,550; RPThemeService 4,880 -> 5,452; engine 9,914 lines |
| Name collision to avoid | `StoryEngineService` already exists (story mode); "RolePlayV2*" already names the adaptive-state tables -> the new module is named **Drama Engine** |

## 1. Verdict

The three-layer shape (world -> director -> prose) is right, and "theme-scripted arc generator" is a fair label for the
current engine. The epic misplaced where narrative control is lost: load-bearing choices are improvised by the prose
model over an omniscient shared transcript, then inferred back by asynchronous, theme-scoped extraction. The prior
target kept that loop and only swapped the theme script for director prose. Round 4 replaces it with an
**engine-decides / prose-renders / verifier-checks / journal-commits** loop on **per-actor views**, a **storylet
director**, **one social-state model** with **one condition/effect language**, and an **evidence-first** sequence.

## 2. Findings and accepted changes

Owners use the round-4 workstream catalog (`ARCHITECTURE-V2.md` section 8 / README Part 8b). Every row is **ACCEPTED**.

| ID | Sev | Finding | Accepted change | Owner |
|---|---|---|---|---|
| C1 | CRITICAL | No agency locus: load-bearing outcomes are improvised by the prose LLM and only detected after the fact; gates are detectors, not controls; unattended runs make no engine-side choices | Engine decides load-bearing outcomes (seeded checks) before generation; prose renders under a beat contract; verifier checks; extraction reconciles; deviations are journaled under an explicit per-class policy | W2 B-186, W5 B-185, W15 B-183, W12 B-180; evidence V1 B-178 |
| C2 | CRITICAL | No evaluation vehicle (CorpusRunner is an image-pipeline benchmark); every acceptance metric and go/no-go is unmeasurable | W0 live multi-turn session harness with N-run distributions + LLM-judge rubric + adherence/leak metrics; V1 Wizard-of-Oz validation before Phase C freezes | W0 B-177, V1 B-178 |
| H1 | HIGH | Four un-inventoried scripting surfaces (Climax beat sheet, primer mandates, default opening, theme-bound steer options) | Added to the diagnosis and the cutover inventory; the Drama Engine never ports them | W6 B-191 |
| H2 | HIGH | Intensity is phase-driven; every Climax lands at the same heat; D.2's "executor" does not exist | Docs corrected; new intensity executor driven by director output + state + operator caps | W2 B-186 |
| H3 | HIGH | Knowledge-scoped rendering unbuildable on unstructured prose; common-knowledge-only close blinds the reader | Per-actor views + structured render channels (public / covert / private); reader transcript stays omniscient and is never fed raw to characters | W15 B-183, W3 B-187 |
| H4 | HIGH | Extraction is theme-scoped and asynchronous; next step reads stale state | Extraction v2: global catalog independent of themes; load-bearing categories synchronous inside the step | W12 B-180 |
| H5 | HIGH | B-175 corroboration independence illusory; retraction latency; hardcoded constants; null dereference | Engine-planned outcomes need no corroboration (plan is ground truth, verifier confirms render); prose-originated facts need verifier + extraction agreement; provisional state visible; all constants are config | W2 B-186, W14 B-182 |
| H6 | HIGH | State-model sprawl; non-orthogonal stance axes; four+ mini rule languages implied | One social-state ontology (5 stats retired in the Drama Engine); one Condition/Effect Language (CEL) + one generic catalog editor (round 4b: guided editors, A-32) | W3 B-187, W14 B-182 |
| H7 | HIGH | Progression cannot repeat or run concurrently; competing curves; Kind enum is a renamed phase enum | Progression instances per role binding, re-entrant episodes, kinds as config, one arbitration rule | W2 B-186 |
| H8 | HIGH | False beliefs (lies, alibis, cover stories) unrepresentable | Beliefs carry a believed value independent of world truth; lies write false beliefs; discovery = belief revision | W3 B-187 |
| H9 | HIGH | Transcript edits never roll back derived state | Step journal; any edit truncates to the step and recomputes deterministic layers | W13 B-181 |
| H10 | HIGH | Steer bypasses the evaluator so consequences never fire; retroactive rationalization unaccounted | Steer is realized as facts with `Steer` provenance that fire the same hooks; rationalization is a provenance-tagged bounded write | W2 B-186 |
| H11 | HIGH | Unbounded escalating pressure makes crossing predetermined (contradicts "whether") | Pressure budget is bounded; "resisted" is a computed branch when spent; crossing propensity is a session control; >=1 seeded reason per scenario still required. **Amends round-3 A2.** | W2 B-186 |
| H12 | HIGH | Deal-breakers downgraded to weights | Hard content boundaries stay hard filters (selection, steer validation, verifier, extraction); character limits classified hard/soft explicitly | W16 B-184 |
| H13 | HIGH | No-fallback is not the baseline; B-171 fixes 2 of many | Stage 0 = full audit + architecture guard test (zero tolerance in Drama Engine paths; legacy debt list visible and non-growing, pending operator approval) | S0 B-176 |
| H14 | HIGH | Determinism defined wrongly (LLM director feeds the sim) | Replay = journal replay: every LLM output journaled; deterministic layers re-run over the journal; director selection itself is deterministic (seeded) | W13 B-181 |
| M1 | MEDIUM | Prompt-budget premise wrong | Drama Engine prompt sections carry explicit budgets with fail-fast on overflow; no silent truncation; legacy budget left as-is until cutover | W15 B-183 |
| M2 | MEDIUM | Timeline machinery overstated; no session terminal state | Docs corrected; session completion is new work (Completed status, closing storylet, extend action) | W2 B-186, W1 B-188 |
| M3 | MEDIUM | Blast radius undercounted; churn on target files | Strangler module (no in-place refactor); legacy freeze policy (O-6, recommended bug fixes only); W6 is the cutover | W6 B-191 |
| M4 | MEDIUM | Shadow mode + parity contradicts purge-OK | No shadow mode; superiority gates on harness metrics | W0 B-177 |
| M5 | MEDIUM | "Global default + override" is a fallback chain | Explicit inheritance only: shown in UI, recorded in debug events, never substituted silently | W14 B-182 |
| M6 | MEDIUM | "Pure function" arcs vs LLM director choice | Branch selection is deterministic (CEL + seeded draw); LLM only renders | W2 B-186 |
| M7 | MEDIUM | Sticky reason commit = the old lock reborn | Hysteresis + switch cost, no lock | W2 B-186, W3 B-187 |
| M8 | MEDIUM | "Narrated moment" undefined vs positions/close | Vocabulary fixed in `ARCHITECTURE-V2.md` section 5 (step / position / moment / beat / close) | W13 B-181, W2 B-186 |
| M9 | MEDIUM | RAG greenfield likely unnecessary; E7/W7 ordering inverted | Interrogation retrieval is SQLite FTS5 first; embeddings only on a measured recall gap; in-session history uses actor views, not retrieval | W7 B-190 |
| M10 | MEDIUM | Evidence objects need world objects | World objects (location, visibility, discoverability checks) added to the world model | W1 B-188 |
| M11 | MEDIUM | LLM calls are per interaction, not ~7 per turn | Harness re-baselines legacy call counts; Drama Engine call budget declared per role | W0 B-177 |
| M12 | MEDIUM | Genesis "low-friction defaults" = fallback | LLM proposals persisted with provenance; explicit acceptance or an explicit auto-accept setting | W11 B-189 |
| M13 | MEDIUM | Wife hardcoded as the only transgressor | Role-agnostic agents; the scenario binds which transgressions are in play (wife default) | W3 B-187 |
| M14 | MEDIUM | Sex-life type mixes frequency and variety; curve clones | Separate intimacy axes; progression shapes derived from timeline span + tempo parameters | W3 B-187, W2 B-186 |
| M15 | MEDIUM | New LLM roles read explicit text; some models refuse | Per-role model qualification in the harness before a role ships | W0 B-177 |
| L1 | LOW | `HusbandAwarenessProfile` seed is obsolete | Seed dispositions from `CharacterProfiles` | W17 B-192 |
| L2 | LOW | B-174 classifies a dropped extraction as correct denial | Reclassified as a reconciliation failure the verifier flags | W12 B-180 |
| L3 | LOW | New journal/state tables in an already-ballooning DB | Retention/compaction policy per table | W13 B-181 |

## 3. Constraint violations found in the prior design (all resolved by the accepted changes)

- No-fallback: B-175 constants and per-kind floors (H5); E5 / B-173 "global default ... fallback" (M5); genesis defaults
  (M12); B-174 fixed "<= 500 output tokens"; B-173 unspecified RNG jitter magnitude; deal-breakers as weights (H12).
- Config-only / UI-backed: B-175 `Kind` enum with code-level per-kind rules (H7); wife-only axes in code (M13).
- Deterministic replay: LLM director owning durations/pressure (H14); LLM branch choice (M6).
- RP-engine change gate: not violated (all research specs are documents and defer code).

## 4. Implementation-approach decisions added in round 4 (architect, accepted)

- **Strangler module "Drama Engine"** built alongside the legacy RP pipeline (new folders, new tables, new page,
  session-level engine selection); the legacy pipeline is retired wholesale at cutover (purge
  approved by the round-2 decision). Avoids refactoring the 9,914-line engine and the ~500 `NarrativePhase`
  references in place.
- **The 22-slot legacy builder is not reused as-is** (it carries the H1 scripting surfaces); the Drama Engine has its
  own section builder modeled on the slot pattern and reuses formatting/resolution helpers.
- **Evidence-gated vertical slices** (S0..S9, gates G0..G3) replace the Stage 2 ordering decision.
- **Auto-applied agent instructions** for the new module (`.github/instructions/drama-engine.instructions.md`) so
  inexpensive coding agents inherit the invariants without per-task restatement.

## 5. Open operator decisions created or carried by this round

Listed in `ARCHITECTURE-V2.md` section 2.3 (O-1..O-9): B-172 fix vs exclusions; fallback legacy-debt list approval;
E17 thresholds; per-step cost/latency targets; model per LLM role; legacy freeze policy; cutover/purge timing; veto
window on architect decisions; structured-output format (decided by V1 evidence).

**Round 4b: all nine are decided** (section 6.1).

## 6. Round-4b addendum (2026-11-03)

### 6.1 Operator decisions

| ID | Decision | Recorded as |
|---|---|---|
| O-1 | Formally excuse the 28 failing tests; mark them to be purged | B-172 |
| O-2 | Accept the legacy fallback debt list | B-176 |
| O-3 | No thresholds: "it will work or it won't" | A-34 (binary gate checks + operator play test) |
| O-4 | Latency and cost accepted | No targets; reported for visibility |
| O-5 | Same models as today through Model Manager (DeepSeek flash) | A-33 |
| O-6 | Freeze legacy RP code to bug fixes | Recorded in `.github/copilot-instructions.md` |
| O-7 | Cut over when it makes sense; purge eventually; mark obsolete/deprecated first | A-36; S9a / S9b |
| O-8 | No going back; worst case the branch is orphaned | A-37 |
| O-9 | Output format is an implementation detail stored in the database | A-35 |

### 6.2 Finding X1 - content and UI completeness gap (CRITICAL, raised by the operator)

The operator asked whether the design left a large gap: content and the UI to modify it were not part of the epic,
and a new session could not run on first start. **Confirmed.** Three causes:

1. Content was framed as late, hand-authored work with operator review (S2 hand-authored skeleton; S8 authoring), and
   D-03 / E15 were read as "no conversion tooling" - so the existing scenarios, characters, themes, tone profiles,
   escalation ladder, position catalog, and theme notes had no path into the new engine.
2. No invariant required first-run completeness, so a slice could pass with empty catalogs.
3. One generic schema-driven editor was specified - a wireframe risk for an operator who must understand CEL, ids,
   and JSON to change anything.

The mechanisms were sound; the deliverable scope was not. Closed in design by `CONTENT-MIGRATION-PLAN.md` (binding),
A-31..A-37, I-15..I-17, ARCHITECTURE-V2 section 18.1 (guided editor standard), and the binary gates in
`EXECUTION-PLAN.md` section 3. The legacy inventory behind the fate map was captured from the snapshot database with
the `DreamGenClone.DbQuery/queries/b170-*.sql` queries.

### 6.3 Finding X2 - the phase script re-entered under new names (CRITICAL, raised by the operator, round 4c)

The operator asked whether the Drama Engine is the same system renamed, with the build-up phase called something
else. **Confirmed in part.** The run-time loop is genuinely new (engine-decided outcomes with real failure, per-agent
knowledge, the world clock, the journal), but the story layer re-created the four properties that make the legacy
engine a script: a position cursor deciding content (progression stages mapped 1:1 from the phases, with the stage as
a storylet precondition and an intensity input), one track chosen up front (tendencies selected "the way themes are
today"; intentions only "per progression instance"; a sequenced S2 storylet list), time as the cause (a pressure budget
growing per step; "resisted" opening after a number of steps; gate rules and `MinTurnsBeforeAdvance` migrated), and one
destination (spark -> temptation -> crossing or resisted -> aftermath, with directive prose copied into contracts).
No gate could have told a branching script from a story engine.

Closed in design by A-38..A-44 and I-18 (`ARCHITECTURE-V2.md`), the no-script conversion rules
(`CONTENT-MIGRATION-PLAN.md` section 4.1), and the no-script checks NS-1..NS-8 (`EXECUTION-PLAN.md` section 3.1).

### 6.4 Finding X3 - the character model and session genesis were diluted (raised by the operator, round 4d)

The operator asked whether the original design had been thrown away. **No, but it was weakened.** Every requirement is
recorded (README Part 1b requirements 2, 4, 6, 9-13; DESIGN-QUESTIONS F.4, F.5, F.10-F.12), and ARCHITECTURE-V2 maps
them. Round 4, however, folded the dedicated character design round the operator had directed (F.11) into one W3 row;
genesis was cut to a v1 in S7, then called optional in round 4b while backstory was baked into the content pack; the
contracts lost the F.10-F.12 character fields; and the 46 profiles had only been read by name and in short excerpts.
Restored by A-45..A-47 and I-19, and by the B-193 design round, whose brief holds the field-level analysis of all 46
profiles.
