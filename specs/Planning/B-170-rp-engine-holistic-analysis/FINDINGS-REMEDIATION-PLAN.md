# B-170 - Findings Remediation Plan (round 4, 2026-11-03)

| Field | Value |
|---|---|
| Source | `REVIEW-architecture-2026-11-03-r4.md` (34 findings, all ACCEPTED 2026-11-03) + X1 raised by the operator in round 4b |
| Architecture | `ARCHITECTURE-V2.md` (decisions A-01..A-47, invariants I-01..I-19); content scope `CONTENT-MIGRATION-PLAN.md`; implementation plans `DATA-MODEL.md`, `SLICE-S0/S1/S2.md`, `TASKS-S0/S1/S2.md` (2026-11-03) |
| Sequencing | `EXECUTION-PLAN.md` (slices S0..S9b, binary gates G0..G3) |
| Round 4b | 2026-11-03: operator decisions O-1..O-9 recorded (ARCHITECTURE-V2 section 2.3) - no finding is waiting on a decision; X1 added |
| Round 4c | 2026-11-03: X2 added (the story layer re-created the phase script under new names); A-38..A-44, I-18 |
| Round 4d | 2026-11-03: X3 added (the character model and session genesis were diluted); A-45..A-47, I-19; B-193 created; its six questions were answered the same day (O-11..O-16) |
| Status values | `docs-done` (design/doc change applied), `planned` (implementation scheduled in a slice), `open-decision` (needs operator input - none remain), `done` (implemented and verified) |

Each finding lists: the accepted change, the remediation steps, the owner (workstream / backlog), the slice, how
completion is verified, and its dependencies. "Verified by" items become acceptance criteria in the slice specs.

---

## CRITICAL

### X1 - Content and UI completeness gap (raised by the operator, round 4b)
- Finding: the round-4 plan treated content as late, hand-authored work with operator review (a hand-authored S2
  skeleton catalog, an authoring pipeline in S8), read D-03 / E15 as "no conversion tooling", had no first-run
  requirement, and specified one generic schema-driven editor. A finished engine could have shipped with empty catalogs
  and wireframe editors, leaving the operator to author everything before the first session.
- Accepted change: A-31..A-37, I-15..I-17, D-03 amended, D-22 (E15) superseded; `CONTENT-MIGRATION-PLAN.md` is binding.
- Steps:
  1. Legacy content inventory captured (round 4b; `DreamGenClone.DbQuery/queries/b170-*.sql`).
  2. Fate map, field sources, and the stat -> dimension map written (`CONTENT-MIGRATION-PLAN.md` sections 4-6).
  3. The planning session writes `CONTENT-S2.md` and `EDITORS-S2.md` (`IMPLEMENTATION-HANDOFF.md` P4, P5).
  4. W17 (B-192) builds the converters, conversion prompts, content pack, idempotent seeder, Model Manager seed rows,
     and the first-run test in S2, then extends the content every slice.
  5. W14 (B-182) builds the guided editors for each kind in the slice that introduces it (ARCHITECTURE-V2 section 18.1).
  6. S8 completeness audit; G3 requires first run for all three scenarios.
- Verified by: the first-run test per scenario (fresh database copy, zero manual entry, auto-play to `Completed`);
  content validator and coverage tests; the guided-editor checklist per kind; every seeded entry carries provenance and
  a plain-language description.
- Owner: W17 (B-192), W14 (B-182). Status: `docs-done`, `planned` (S2..S8).

### X2 - The story layer re-created the phase script under new names (raised by the operator, round 4c)
- Finding: the operator asked whether the Drama Engine is the old system renamed, with phases called something else.
  The run-time loop is genuinely different (engine-decided outcomes with real failure, per-agent knowledge, the world
  clock, the journal), but the story layer had re-created the four properties that make the legacy engine a script:
  1. **A position cursor decides the content**: progression stages; the content plan mapped BuildUp -> spark,
     Committed -> temptation, Approaching -> decision, Climax -> ladder, Reset -> aftermath and used "progression
     stage" as a storylet precondition; intensity read "progression state" (finding H2 again).
  2. **One track chosen up front that every character serves**: "a session selects tendency bundles in the way it
     selects themes today"; intentions existed only "per progression instance"; the S2 storylet list was a sequence.
  3. **Time as the cause**: pressure "grows per step without progress"; "resisted" opened after "a configured number of
     steps"; gate rules became preconditions; `MinTurnsBeforeAdvance` became a beat count.
  4. **One destination**: spark -> temptation -> crossing or resisted -> aftermath, with directive prose copied into
     contracts.
  DESIGN-QUESTIONS F.2 had warned ("if that were all it is, it should be rejected") and set five rules; later documents
  broke three of them, and F.2's own "authored milestone order" is a per-theme phase list. No gate check could tell a
  branching script from a story engine.
- Accepted change: A-38..A-44 and I-18 (amends A-04, A-08, A-11b, A-17, A-26; B-175 round-4c amendments; DQ G.14).
- Steps:
  1. ARCHITECTURE-V2 sections 4, 5, 9, 9.1, 10, 11, 16, 18, 19.3, 21, and 24 amended (round 4c).
  2. `CONTENT-MIGRATION-PLAN.md` section 4.1 (no-script conversion rules); fate-map rows 3, 5, 8, 12, 14, 15, 18 and
     section 5.1 corrected.
  3. `EXECUTION-PLAN.md` section 3.1: no-script checks NS-1..NS-8 added to G2 and G3.
  4. The planning session encodes initiators, intentions, arc recognizers, basins, the intensity envelope, and the
     "no cursor paths" registry rule in `DATA-MODEL.md`, and lists the S2 storylets by agenda in `CONTENT-S2.md`.
  5. S2 builds the headless simulator (B-177 headless mode, B-186) and runs NS-1..NS-8 in the test suite.
- Verified by: NS-1..NS-4 in the catalog validator; NS-5..NS-8 in the headless simulator for every scenario at G2 and
  G3.
- Owner: W2 (B-186), W3 (B-187), W14 (B-182 validator rules), W17 (B-192 conversion), W0 (B-177 headless mode).
  Status: `docs-done`, `planned` (S2..S8).

### X3 - The character model and session genesis were diluted (raised by the operator, round 4d)
- Finding: the operator asked whether the original design had been thrown away. It had not: every requirement is
  recorded (README Part 1b requirements 2, 4, 6, 9-13; DESIGN-QUESTIONS F.4, F.5, F.10-F.12) and mapped in
  ARCHITECTURE-V2 section 4. Four things were weakened after round 4:
  1. The dedicated design round the operator directed in F.11 ("the gaps get their own design discussion ... not
     squeezed into W3") never happened; round 4 folded W10 and W11 into one W3 table row.
  2. Session genesis - the source of per-session variety in F.11 - was cut to "v1", placed in S7, and called optional
     in round 4b, while backstory was baked into the content pack.
  3. The binding contracts lacked the F.10-F.12 character fields: no desires, fantasies, libido, or sexual history on
     agents; origin was a bare field; no compatibility rules; no other-man drive, strategy, or entanglement; the
     endings omitted the fling, catching feelings, and trying to take her away.
  4. The 46 profiles had been analyzed only by archetype name (F.10) and in 120-character excerpts (round 4b). The
     field-level analysis (B-193 section 3) shows each profile fuses personality, circumstance, arrangement, and story
     state - the theme-clone failure in another form.
- Accepted change: A-45..A-47 and I-19; backlog B-193.
- Steps:
  1. B-193 brief: the operator's requirements, a concept trace, the analysis of all 46 profiles, a draft layered
     model, and the questions for the operator (done, round 4d).
  2. The design discussion with the operator -> B-193 `DESIGN-SPEC.md` (written and accepted 2026-11-03, O-19).
  3. `DATA-MODEL.md` agent, dyad, preset, origin, compatibility, and genesis-seed entities follow it (G1).
  4. Genesis minimal in S2, full in S3 (B-189).
  5. `CONTENT-MIGRATION-PLAN.md` converts the profiles into layered presets and leaves open facts to genesis (R-8).
- Verified by: the B-193 spec is accepted before G1; G2 check (9) - every session starts from its own genesis seed, and
  two sessions of "The Party" start from different seeds.
- Owner: B-193, W11 (B-189), W3 (B-187), W17 (B-192). Status: `docs-done` (brief; operator decisions O-11..O-16
  recorded), `planned` (B-193 spec, then S2, S3).

### C1 - No agency locus (load-bearing outcomes improvised by the prose model)
- Accepted change: A-01, A-02 (engine decides; contract + verifier + repair; per-class deviation policy).
- Steps:
  1. V1 (B-178) measures whether production models honor engine-decided outcomes in contracts (S1).
  2. W2 (B-186): `CheckResolver`, outcome classes, storylet checks, `StepPlan` (S2 minimal, S4 full).
  3. W15 (B-183): contracts rendered into prompt sections; channelled output (S2).
  4. W5 (B-185): deterministic + LLM verifier, repair loop, configured per-class policy (S2).
  5. W12 (B-180): confirm planned outcomes; classify prose-originated load-bearing facts (S2).
- Verified by: the G1 V1 check and the G2 checks pass (`EXECUTION-PLAN.md` section 3); a replay test shows identical committed
  outcomes across prose re-renders; no load-bearing fact is committed without `Engine`, `Steer`, or `Operator`
  provenance or an explicit configured deviation policy.
- Depends on: B-177, B-178. Status: `docs-done`, `planned` (S1, S2, S4).

### C2 - No evaluation vehicle
- Accepted change: A-14, A-15 (harness + V1 before Phase C freezes; superiority gates, no shadow mode).
- Steps:
  1. W0 (B-177): live multi-turn session harness against a database copy; N-run distributions; LLM-judge rubric;
     call/latency/cost counters; contract-adherence and leak metrics; per-role model qualification (S1).
  2. Run the legacy engine through the harness to produce the baseline distributions (S1).
  3. V1 (B-178): Wizard-of-Oz experiment through the harness tooling (S1).
  4. Gate checks are binary and architect-defined (A-34; O-3 decided): `EXECUTION-PLAN.md` section 3.
- Verified by: the harness reproduces a legacy session end to end and emits the metric report; G1 decision recorded.
- Depends on: nothing open (O-3 and O-4 decided). Status: `docs-done`, `planned` (S1).

## HIGH

### H1 - Un-inventoried scripting surfaces
- Accepted change: diagnosis corrected; cutover inventory extended; the Drama Engine never ports them (I-10, A-28).
- Steps: README Part 4 corrected and THEME-DATA-INVENTORY section 7 added (round 4); B-191 inventory includes the
  Climax beat sheet, primer mandates, default opening, and steer-option binding; the architecture isolation test
  forbids the Drama Engine from referencing them.
- Verified by: isolation test green; cutover checklist ticks each surface. Status: `docs-done`, `planned` (S2 isolation
  test, S9a deprecation, S9b removal).

### H2 - Intensity is phase-driven
- Accepted change: docs corrected; new `IntensityExecutor` (state + storylet band + operator caps).
- Steps: README 2.6 and DQ D.1/D.2 corrected (round 4); W2 builds the executor and the `IntensityRung` catalog (S2
  minimal rung selection, S4 full ladder + caps).
- Verified by: table-driven executor tests; harness shows intensity variance across endings (metric defined in W0).
- Status: `docs-done`, `planned` (S2, S4).

### H3 - Knowledge-scoped rendering unbuildable on unstructured prose
- Accepted change: A-03 (views + channels; reader transcript omniscient, never fed to characters).
- Steps: V1 measures channel-format compliance and leak rates (S1); W15 implements `ViewBuilder`, `ChannelParser`,
  `DramaPromptBuilder`, reader transcript + close (S2); W3 implements perception -> belief updates (S2 minimal);
  W5 deterministic leak checks (S2).
- Verified by: snapshot tests prove an absent agent's prompt contains none of the private or unnoticed covert text;
  zero flagged leaks across the G2 runs. Status: `docs-done`, `planned` (S1, S2).

### H4 - Extraction is theme-scoped and asynchronous
- Accepted change: A-09 (global fact-type catalog; load-bearing extraction synchronous inside the step).
- Steps: W12 defines the `FactType` catalog kind and the sync extraction client (S2); texture extraction async (S3).
  Legacy semantic inference is untouched.
- Verified by: the step pipeline commits only after load-bearing extraction completes; no `Task.Delay` waits in Drama
  Engine code (isolation/lint test). Status: `docs-done`, `planned` (S2, S3).

### H5 - B-175 corroboration, latency, constants
- Accepted change: engine-planned outcomes need no corroboration; prose-originated facts need verifier + extraction
  agreement; provisional state; constants in config (B-175 amended).
- Steps: B-175 "Round-4 amendments" applied (round 4); W2 implements engine-originated milestone achievement on
  commit (S2); W14 adds `VerifierPolicy` / `DriftRule` (round 4c; was `PressurePolicy`) / evaluator settings as catalog kinds (S2/S4).
- Verified by: no numeric literal in evaluator/policy code (architecture test); tests cover the null-reason path.
- Status: `docs-done`, `planned` (S2, S4).

### H6 - State-model sprawl; multiple rule languages
- Accepted change: A-05, A-06 (one ontology; one CEL; guided editors).
- Steps: Phase C `DATA-MODEL.md` defines the ontology and the dimension registry (next session); W14 builds CEL +
  validator + import and the guided editors for each slice's kinds (S2+); W3 implements the model (S2 minimal, S3 full).
- Verified by: every catalog predicate/effect is CEL (validator rejects anything else); no 5-stat references in Drama
  Engine code (isolation test). Status: `docs-done`, `planned` (Phase C, S2, S3).

### H7 - Progression cannot repeat or run concurrently
- Accepted change: A-08 (instances per binding; re-entrant episodes; kinds as config; arbitration).
- Steps: B-175 amended (round 4); W2 `ArcRecognizer` (round 4c; was `ProgressionEngine`) minimal single instance (S2), full instances/episodes/
  branches/arbitration (S4).
- Verified by: tests for two concurrent other-man instances and a relapse episode; harness stance/arc diversity metric.
- Status: `docs-done`, `planned` (S2, S4).

### H8 - False beliefs unrepresentable
- Accepted change: A-07 (believed value independent of truth; lies write false beliefs; discovery = revision).
- Steps: Phase C models `Proposition` + `Belief`; W3 implements level 0..1 in S2 (incl. a lie storylet), level 2 +
  pretence in S3; W12 extracts told/lied facts with content.
- Verified by: a test where the husband believes a false alibi and later revises it on evidence. Status: `docs-done`,
  `planned` (S2, S3).

### H9 - Transcript edits do not roll back derived state
- Accepted change: A-10 (journal; truncate + recompute; forks).
- Steps: W13 implements journal + truncate for "retry step" / "retry prose" (S2) and older-step edit + fork + replay
  tooling (S6).
- Verified by: tests proving state after retry equals a fresh run to the same step; edits never leave orphaned facts.
- Status: `docs-done`, `planned` (S2, S6).

### H10 - Steer bypasses consequences
- Accepted change: A-12b (steer realized as `Steer` facts firing the same hooks; bounded rationalization).
- Steps: W2 steer intake + contract clause + rationalization (S2 basic, S4 full); W12 extracts steer realization.
- Verified by: a test where a steered crossing triggers the same consequence hooks as an engine crossing.
- Status: `docs-done`, `planned` (S2, S4).

### H11 - Unbounded pressure predetermines the crossing (amends round-3 A2)
- Accepted change: A-11b (bounded budget; computed "resisted" branch; crossing-propensity control; >=1 seeded reason).
- Steps: DQ F.3 amended (round 4); round 4c (A-40): pressure is bounded character state through `DriftRule` entries and
  "resisted" is the refuse outcome of a check (S2 minimal, S4 full); UI control for crossing propensity.
- Verified by: harness shows both crossing and resisted outcomes across N runs for the same setup, in proportions that
  move with the propensity control. Status: `docs-done`, `planned` (S4); O-8 decided (final).

### H12 - Deal-breakers downgraded to weights
- Accepted change: A-11 (hard boundaries are filters; character limits flagged hard/soft).
- Steps: W16 `BoundaryRule` kind + selection filter + steer intake (S2), verifier and extraction checks (S2/S4);
  migrate HardDealBreaker tiers and the global same-sex rule into boundary data (`CONTENT-MIGRATION-PLAN.md`: S2 for
  "The Party", S4 for all tendencies).
- Verified by: tests where a steer and a storylet that violate a boundary are rejected; harness boundary-violation rate
  is zero. Status: `docs-done`, `planned` (S2, S4).

### H13 - No-fallback is not the baseline
- Accepted change: A-16 (full audit + architecture guard test).
- Steps (S0, B-176): enumerate every fallback in RP paths (seed list in the review section 0); add an architecture
  test that fails on literal defaults in Drama Engine paths and on any new legacy violation; record the legacy debt list
  (O-2); B-171 fixes the two encounter thresholds.
- Verified by: guard test in the suite; debt list non-growing. Status: `planned` (S0); debt list accepted (O-2).

### H14 - Determinism defined wrongly
- Accepted change: A-10 + deterministic director (A-04) + named RNG streams.
- Steps: B-173 amended (round 4); W13 `RandomStreams` + journal replay + state hashes (S2).
- Verified by: replay test reproduces every committed state hash of a recorded session. Status: `docs-done`, `planned` (S2).

## MEDIUM

### M1 - Prompt-budget premise wrong
- Accepted change: A-18 (explicit section budgets; fail fast; legacy untouched until cutover).
- Steps: README 2.4 corrected (round 4); W15 section budgets as config (S2). Verified by: overflow test names the
  section. Status: `docs-done`, `planned` (S2).

### M2 - Timeline machinery overstated; no session terminal state
- Accepted change: A-17. Steps: DQ B.1/B.4 corrected (round 4); W2 closing storylet + `Completed` status (S2 for
  "The Party"); W1 world-state rendering (S2) and extend (S5). Verified by: a session of "The Party" ends with a closing
  step and `Continue` returns a completion result. Status: `docs-done`, `planned` (S2, S5).

### M3 - Blast radius undercounted; churn
- Accepted change: A-13 (strangler) + O-6 freeze (decided). Steps: README Part 7 amended (round 4); freeze policy
  recorded (O-6); cutover inventory in B-191. Verified by: no Drama slice edits legacy RP files except routing and
  shared-component extraction. Status: `docs-done`, `planned` (S9a, S9b).

### M4 - Shadow mode contradicts purge-OK
- Accepted change: A-14. Steps: README Part 7 amended; binary gates G2/G3 (A-34). Status: `docs-done`.

### M5 - Global-default fallback chain
- Accepted change: A-20. Steps: W14 resolver logs value sources; editor shows inherited vs overridden (S2/S3).
  Verified by: `DramaConfigResolved` events name the source of every value. Status: `docs-done`, `planned` (S2, S3).

### M6 - Branch choice not a pure function
- Accepted change: A-23. Steps: W2 branch conditions in CEL + seeded draw (S4). Verified by: replay test across
  branches. Status: `docs-done`, `planned` (S4).

### M7 - Sticky reason commit
- Accepted change: A-24. Steps: B-175 amended; W3/W2 hysteresis + switch cost (S3/S4). Verified by: a test where a
  stronger reason overtakes after the configured margin. Status: `docs-done`, `planned` (S3, S4).

### M8 - Moment undefined
- Accepted change: A-25 (vocabulary in ARCHITECTURE-V2 section 5). Steps: B-173 and B-175 amended to use it.
  Status: `docs-done`.

### M9 - RAG greenfield likely unnecessary
- Accepted change: A-19. Steps: B-174 amended; W7 FTS5 retrieval (S7). Verified by: every interrogation recall probe in
  the S7 fixture set is answered from the journal (binary) before any embedding work is considered. Status: `docs-done`, `planned` (S7).

### M10 - Evidence objects need world objects
- Accepted change: world objects in W1 (S5). Steps: Phase C models `WorldObject`; W1 discoverability checks (S5).
  Status: `docs-done`, `planned` (S5).

### M11 - Call budget understated
- Accepted change: W0 re-baselines legacy call counts; Drama roles declared (ARCHITECTURE-V2 section 19).
  Status: `docs-done`, `planned` (S1).

### M12 - Genesis defaults are a fallback
- Accepted change: A-22, A-45. Steps: W11 proposals with provenance + acceptance + explicit auto-accept setting, run at
  every session start (round 4d: minimal in S2, full in S3). Status: `docs-done`, `planned` (S2, S3).

### M13 - Wife hardcoded as transgressor
- Accepted change: A-12. Steps: Phase C role bindings; W3/W2 implement role-agnostic storylet initiator roles and arc recognizers (S2
  skeleton binds the wife by data, not code). Verified by: a test scenario binding the husband as transgressor runs
  without code changes. Status: `docs-done`, `planned` (S2, S3); O-8 decided (final).

### M14 - Intimacy axes; curve clones
- Accepted change: A-26. Steps: Phase C intimacy axes; W2 derives progression shape from span + tempo (S4).
  Status: `docs-done`, `planned` (S3, S4).

### M15 - Model qualification per LLM role
- Accepted change: A-21 + A-33. Steps: every Drama role is seeded to DeepSeek flash (O-5); W0 confirmation runs per
  role (refusal/sanitisation rate, format compliance, adherence) using the model-evaluation tooling precedent (S1,
  repeated as roles arrive). Status: `planned` (S1+).

## LOW

### L1 - Obsolete seed type
- Steps: W17 seeds agent priors from `CharacterProfiles` and character templates (S2 for the cast of "The Party", S3
  for all); THEME-DATA-INVENTORY note added (round 4). Status: `docs-done`, `planned` (S2, S3).

### L2 - Dropped extraction misclassified as denial
- Steps: B-174 amended (round 4); W12 reconciliation flags missing confirmations (S2). Status: `docs-done`, `planned` (S2).

### L3 - Database growth
- Steps: W13 snapshot interval + compaction + retention config (S2 snapshot interval, S6 compaction).
  Status: `docs-done`, `planned` (S2, S6).

---

## Documentation corrections applied in round 4 (all `docs-done`)

| Document | Change |
|---|---|
| `README.md` | Round-4 status banner; verdict amendment; Part 2.4 budget correction; Part 2.6 intensity correction; Part 2.9 drift additions; Part 4 diagnosis additions (item 10 + H1 surfaces + pacing conflict); Part 6 superseded banner; Part 7 round-4 delta; Part 8b workstream catalog; Part 9b round-4 entries; Appendix A updates |
| `DESIGN-QUESTIONS-2026-11-02.md` | Section G (round-4 amendments) + amendment markers in B.1, B.4, C.6, D.1, D.2, E5, E7, E13, E16, F.2, F.3, F.7, F.8, F.9, F.10, F.11, F.12 |
| `EXECUTION-PLAN.md` | Rewritten around slices S0..S9 and gates G0..G3 |
| `THEME-DATA-INVENTORY-2026-11-02.md` | Section 7 (non-theme scripting surfaces) + obsolete-type note |
| B-173 / B-174 / B-175 `DESIGN-SPEC.md` | "Round-4 amendments" sections (binding where they conflict with the body) |
| `specs/Planning/backlog.md` | B-170 note; new rows B-176..B-192 |
| `.github/instructions/` | New `drama-engine.instructions.md`; no-fallback contracts extended to `DreamGenClone.Domain/RolePlay/**` and `DreamGenClone.Application/RolePlay/**` |
| `.github/copilot-instructions.md` | New "RP Engine Re-architecture - Drama Engine" pointer section |

## Documentation corrections applied in round 4b (all `docs-done`)

| Document | Change |
|---|---|
| `CONTENT-MIGRATION-PLAN.md` | NEW (binding): gap account, requirements, legacy inventory, fate map, field sources, stat -> dimension map, genuinely new content, migration pipeline, coverage per slice, binary acceptance |
| `ARCHITECTURE-V2.md` | D-03 amended; D-22 (E15 superseded); A-31..A-37; section 2.3 operator decisions recorded; I-15..I-17; W14 / W17 re-scoped; section 18.1 guided editor standard; section 22.3 deprecate-first cutover |
| `EXECUTION-PLAN.md` | Binary gates; content migration in every slice; S8 completeness; S9a / S9b; branch strategy |
| `IMPLEMENTATION-HANDOFF.md` | S2 on "The Party" with migrated content; P4 content manifest, P5 editor specs; DeepSeek flash; no open inputs |
| `REVIEW-architecture-2026-11-03-r4.md` | Round-4b addendum |
| `README.md`, `DESIGN-QUESTIONS-2026-11-02.md`, `THEME-DATA-INVENTORY-2026-11-02.md` | Round-4b notes; DQ G.13 (content migration amends E15) |
| `specs/Planning/backlog.md` | B-170, B-172, B-176, B-177, B-178, B-182, B-191, B-192 updated |
| `.github/instructions/drama-engine.instructions.md`, `.github/copilot-instructions.md` | Content, seeding, and guided-editor rules; legacy freeze recorded as decided |

## Documentation corrections applied in round 4c (all `docs-done`)

| Document | Change |
|---|---|
| `ARCHITECTURE-V2.md` | A-38..A-44 and I-18; A-04, A-08, A-11b, A-12b, A-26, D-11 annotated; sections 4, 5, 6, 7, 8, 9, 9.1, 10, 11, 16, 18, 19.3, 21, 24, 25 amended |
| `CONTENT-MIGRATION-PLAN.md` | R-7; section 4.1 no-script conversion rules; fate-map rows 3, 5, 8, 12, 14, 15, 18; section 5.1; sections 7, 9, 10, 11 |
| `EXECUTION-PLAN.md` | Section 3.1 no-script checks NS-1..NS-8 in G2 and G3; S2 and S4 rows |
| `IMPLEMENTATION-HANDOFF.md` | S2 scope by agendas and arc recognizers; headless simulator and no-script tests; P4 manifest; the script-trap pitfall |
| B-173 and B-175 `DESIGN-SPEC.md` | "Round-4c amendments" sections (no curve cursor; clock time is a world fact; milestones are records) |
| `DESIGN-QUESTIONS-2026-11-02.md` | G.14 (amends F.2, F.3, G.2, G.4) |
| `README.md`, `REVIEW-architecture-2026-11-03-r4.md`, `THEME-DATA-INVENTORY-2026-11-02.md` | Round-4c notes |
| `specs/Planning/backlog.md` | B-170, B-175, B-177, B-179, B-186, B-187, B-192 updated |
| `.github/instructions/drama-engine.instructions.md` | Rule 19 (no script) |

## Documentation corrections applied in round 4d (all `docs-done`)

| Document | Change |
|---|---|
| `specs/Planning/B-193-character-relationship-genesis-model/README.md` | NEW: the operator's requirements, concept trace, analysis of all 46 profiles, draft layered model, questions |
| `ARCHITECTURE-V2.md` | A-45..A-47 and I-19; A-22 and A-42 annotated; sections 1, 4, 8.1, 9 (provisional agent and dyad fields), 10, 18, 19.1, 23 |
| `CONTENT-MIGRATION-PLAN.md` | R-8; fate-map rows 16, 20, 21; section 5.3 layered presets; sections 7, 8, 9, 10 |
| `EXECUTION-PLAN.md` | Genesis in S2 / S3 (S7 keeps interrogation); G1 requires the accepted B-193 spec; G2 check (9) |
| `IMPLEMENTATION-HANDOFF.md` | B-193 in the reading order and P1; Genesis row in the S2 scope; operator inputs (answered the same day, O-10..O-18) |
| `DESIGN-QUESTIONS-2026-11-02.md`, `README.md`, `REVIEW-architecture-2026-11-03-r4.md` | G.15 and round-4d notes |
| `specs/Planning/backlog.md` | B-193 added; B-170, B-187, B-189, B-192 updated |
