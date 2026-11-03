# B-170 - Cross-Model Review Record, Round 3 (2026-11-03)

| Field | Value |
|---|---|
| Reviewer | Independent coding model (third review of the epic) |
| Verifier | Primary agent (this repo) - re-verified every factual spot-check |
| Outcome | Accepted. A1-A9 folded into README Part 6/7/8 + design doc; B1-B7 folded into Part 7/8/9b + design doc; A2/A3/B6 are operator-preference questions (pending operator decision) |

## 0. Verification performed (all spot-checks pass)

- `?? 0.70m` fallbacks at `RolePlayEngineService.cs:5579` / `:5786` - CONFIRMED.
- Active-scenario lock ~4357, `IsManualThemeOverrideLockActive` 5397 - CONFIRMED.
- TimeShift defaults (Medium x4, None=Climax, Large=Reset) in `SceneDirectionResolver` - CONFIRMED.
- 22 slot files - CONFIRMED.
- B-171..B-175 in backlog; B-173/B-175 folders exist - CONFIRMED.
- Intensity transitions are phase-keyed (`RolePlayAdaptiveStateService.cs:1468`, `:1847`) - CONFIRMED.

## 1. Findings folded (where)

- A1 epistemic rendering breaks the "keep the builder" claim -> Layer 3 extended with
  KNOWLEDGE-SCOPED RENDERING (per-actor epistemic facts; common-knowledge-only close; affected
  slots 5/9/10 + close); W8 spec deliverable.
- A2 plausibility deadlock -> options recorded in design doc F.3 + Part 9b; operator decision
  pending.
- A3 steer-vs-director authority -> options recorded in design doc E11 + Part 9b; operator
  decision pending.
- A4 unlimited cast vs prompt budget -> rendered-cast cap + dossier compression tiers in W10
  scope + Part 9b.
- A5 stats vs relationship dims dedup -> authority rule added to Part 7 Replace/retire: stats
  become one-way inputs to relationship dims (merge is the alternative in W3's spec).
- A6 determinism vs LLM location detection -> Layer 1 notes post-generation extraction, never
  mid-loop.
- A7 unowned survivors -> Part 7 now re-homes: B-034 block (retire into W9), decision points
  (absorb into W2/W4), theme tiers + SessionThemeSelections (tendency priorities), /timeskip
  (clock operation under B-173).
- A8 intensity laddering ownerless -> W2 scope line now owns laddering; D.2 updated; W6/W2
  sequencing noted.
- A9 epistemic + compatibility data growth -> added to Part 9b (E14 sizing).
- B1 Stage 1 unbounded -> timebox values (research 2 sessions, W-specs 1), parallelism
  (B-173/174/175 parallel; W1 needs only B-173; W8 only B-174), Stage 2 decision after first
  5 specs.
- B2 queue-order inconsistency -> queue fixed: W3 before W9/W10.
- B3 B-175 moving target -> direction of influence stated (B-175 bounds W2/W9, not vice versa).
- B4 parity vs stochasticity -> E13 rewritten as STATISTICAL parity (N-run distributions).
- B5 no effort rollup / risk register -> risk register added to Part 7; specs must carry effort
  estimates rolled up before Stage 2.
- B6 interrogation canon semantics -> options recorded in design doc C.6 + Part 9b; operator
  decision pending.
- B7 9b-ownership unmapped -> Part 9b ownership map added under the Part 8 table.
- C1 backlog state -> B-170 bumped `new` -> `designed` (analysis complete, approach being
  agreed through review rounds).
- C2 cosmetic double space in the escalation-curve bullet - fixed.
- C4 `ScenarioSelectionService` scoring fate - one sentence in Part 7 Replace/retire.

## 2. Operator-preference questions - DECIDED 2026-11-03

1. A2 plausibility deadlock: seed + escalating pressure (every scenario ships >=1 seeded
   reason; pressure budget escalates on deadlock; explicit never-crosses ending only when
   authored).
2. A3 steer authority: steer always wins (director rationalizes a reason retroactively).
3. B6 interrogation canon: read-only answers + explicit "inject as steer" operator action.
