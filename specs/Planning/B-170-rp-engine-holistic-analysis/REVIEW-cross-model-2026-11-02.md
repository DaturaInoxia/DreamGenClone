# B-170 - Cross-Model Review Record (2026-11-02)

| Field | Value |
|---|---|
| Reviewer | Independent coding model (second opinion on `README.md`) |
| Verifier | Primary agent (this repo) - re-checked every factual claim against the tree |
| Outcome | Critique accepted as sound; factual base confirmed; corrections folded; staging options pending operator decision |

## 0. Verification performed by the verifier

All of the reviewer's spot-checks were independently confirmed:

- Active-scenario lock: `RolePlayEngineService.cs` ~4357 (the comment "must not be replaced by a
  different scenario from a later evaluation cycle") - CONFIRMED.
- Manual override lock: `IsManualThemeOverrideLockActive` at `RolePlayEngineService.cs:5397` - CONFIRMED.
- Hardcoded threshold fallbacks: `RolePlayEngineService.cs:5579` (EncounterStart) and `:5786`
  (EncounterEnd), both `_memoryOptions?.Value.Encounter*ConfidenceThreshold ?? 0.70m` - CONFIRMED
  as a violation of the repo's no-fallback contract (RP behavior value with a code-level default).
- `minIxns = 4` multi-encounter guard in `TryDetectEncounterBoundaryAsync` - CONFIRMED.
- 22 slot files in `Prompts/Slots/` - CONFIRMED (matches the slot table).
- `DreamGenClone.CorpusRunner` exists with `CorpusBenchmarkRunner`, `CorpusExpectationEvaluator`,
  `BenchmarkReportBuilder` - CONFIRMED (the parity/eval vehicle the reviewer suggested).

## 1. Corrections accepted and already applied to README.md

1. Recency claim (Part 4.3a + slot table): FinalInstruction (17) is the last NARRATIVE
   instruction; WritingStyle (18) and ContinuationOverride (19) follow it. Wording fixed in both
   places.
2. The 0.70 hardcoded fallback is now flagged in Part 4.3b as a standalone no-fallback contract
   violation and a fix candidate independent of the epic.

## 2. New content added to README.md

- Part 4.0: the operator's nine dislikes, verbatim (the review noted they were missing and that
  the doc's purpose requires them).
- Part 9b: the full list of open design questions raised by the review, each now a required
  consideration for child-item design specs.
- Part 8 header note: W-item ordering is pending the operator's staging decision.
- This review file.

## 3. The review's findings, condensed (all valid)

### A. Factual / internal-consistency

- A1: Recency wording - FIXED (see above).
- A2: No-fallback violation at 0.70 thresholds - FLAGGED (see above).

### B. Analysis gaps (target architecture depends on these)

- B1: No LLM-call budget analysis (current ~7 auxiliary calls per turn; shadow mode doubles it).
- B2: No prompt-budget contention analysis (what leaves Zone B when director state grows).
- B3: No rationale for why the active-scenario lock exists; removal needs anti-thrashing design
  (the lock + hysteresis stop theme oscillation).
- B4: Semantic-event taxonomy may be too thin to feed the relationship model (W3 scope risk).
- B5: Run-completion semantics undefined once themes become tendencies (what ends auto-play?).
- B6: Steering UX through a director is unspecified (/steer, UserDirectionSlot, /nextphase).
- B7: Image-toolchain coupling asserted, not verified (beat analysis feeds scene images).

### C. Migration / pragmatics gaps

- C1: "Shadow-mode parity" has no definition; CorpusRunner is the obvious eval vehicle.
- C2: Baseline is 28 failing tests; greening/excusing it must be Stage 0.
- C3: Config-surface explosion (schedules, weights, seeds, relationship dims, director config)
  vs. the DB-persisted + UI-backed rule; this may be more UI than any recent item - size it.
- C4: No theme data-migration plan (existing guidance prose is script content, not tendency data).
- C5: Determinism/replay requirement for Layer 1 unstated (rp-session-debug depends on
  reproducible sessions).
- C6: W-items are dependency-ordered, not value-ordered (W1+W4 alone attack dislikes 6/8/9 at low
  blast radius).
- C7: No measurable acceptance criteria for the epic itself.

### D. The unexamined alternative

- D1: No costing of a targeted-fix path (encounter-threshold config, position-2+ pacing coverage,
  stochastic world-event injector, soft-lock relaxation). The epic should justify the director
  path against these cheap fixes.

## 4. Staging options presented by the reviewer

- **Option 1 - Adopt epic as written + amendments.** Fold all findings, keep the current
  keep/replace/build + migration structure, split W1-W6 as proposed.
- **Option 2 - Value-ordered incremental (reviewer's recommended default).** Stage 0 = fallback
  fix + green baseline. Stage 1 = W1 + W4 without touching locks/phases/director (attacks
  dislikes 6/8/9 at low blast radius). Stage 2 = targeted fixes for dislike 3 and residual pacing
  gaps. Measure with corpus/eval harness, THEN decide whether W2 (director) is justified.
- **Option 3 - Director-first.** W2 -> W3 with W1 minimized; higher risk, higher narrative
  payoff; forces steering-UX and completion-semantics answers immediately. Best if "an actual
  story is told" (dislikes 4/5) is the top priority.
- **Option 4 - Hybrid answer to open question Q2.** Reactive director with optional cached
  per-arc LLM outlines refreshed every K turns or on major events (cheap surprise + story shape,
  bounded LLM cost).

## 5. Verifier's position

The critique is high quality and its evidence discipline matches the epic's own standard. The
unconditional corrections are applied. The verifier's recommended combination was Option 2 with
Option 4 folded in (Stage 0 first; W1+W4 as the first measurable value; director decision made on
evidence), while keeping the full target architecture (Part 6) as the north-star design.

**OPERATOR DECISION 2026-11-02 (freeform): "Scope needs to fully be defined before deciding
order is my opinion."** Consequence: README Part 7 is now decision-gated (Stage 0 unconditional,
Stage 1 scoping, Stage 2 ordering decision); the four candidate orderings below remain the menu
for the Stage 2 decision; Q2 is answered by Option 4 (hybrid, adopted). Stage 0 fixes were
recorded as their own backlog items: B-171 (0.70 no-fallback violation) and B-172 (baseline
green-up).
