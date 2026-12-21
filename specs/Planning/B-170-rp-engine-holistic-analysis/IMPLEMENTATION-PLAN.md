# IMPLEMENTATION PLAN — consequence, pressure and state rendering

**Status:** ready to implement, in the order below. Built from four investigations (arousal, pressure→escalation, consequence audit, dimension bands) run 2026-11-08 against session `0e20bdc6`.
**Companions:** `PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md` (analysis), `DIMENSION-BANDS.md` (band content), `ARCHITECTURE-V2.md` §11.

## 0. Corrections to earlier claims (read first)

| claim I made | measured reality |
|---|---|
| "Banding dimensions saves 250–450 chars" | **False.** `key: phrase` at full coverage is **+32% worse**. The saving requires dropping the key (`disposition.boundaryFirmness=` alone is 29 chars) and omitting dimensions sitting in their baseline band. With both: 846 → **152 chars (−82%)**. |
| "The pressure→escalation coupling is broken" | **False.** Salience is exactly `need.intimacy × 8`; coupling is linear and exact. The ladder loses because it holds **3.4% of the mass** against 41–45 near-equal peers. |
| "The recency penalty and interest 8 are minor tuning" | They cost **21%** of the rung's rate combined, are **not in the spec**, and the penalty imposes a hard 2-step dead zone. Both should go. |
| "960 min ÷ 16 = ~60 beats is a budget" | Not a design law — beat count is `span ÷ tempo duration`. A slot may hold any number of beats. |
| "The ladder is diluted by foreign content" | No: 84–90% of the pool is `need.attention`-pegged and grows at **+2/hr** vs the ladder's **+1/hr**, so the ladder's share *falls* as pressure rises (`corr = −0.42`). |

## 1. Root causes (five, not fifteen)

1. **Escalation moves no state** — all 32 ladder rungs are fact-only; `intimacy-step` has `effects: []`.
2. **Failure is silent** — 73 `falls-flat` branches write zero facts; 9 of 30 steps committed nothing.
3. **Drift is one-way** — `applies: "true"` everywhere, no relief path; arousal drains to the clamp, `need.intimacy` rose *through* both intimacy beats, and all 7 agents track identical curves.
4. **Content never answered "who reads this?"** — 72/144 storylets dead-ended; 17 orphan fact types; `om.brag` writes `desire-spoken{other,wife}` while readers want `{wife,other}`; `husband` family 0/8 consequential.
5. **Private facts never reach beliefs** — 145/149 write-sites Private, perception skipped → **0 beliefs in 31 steps**.

## 2. Work items, in order

### W1 — revert the two non-spec changes, install chain momentum
- Ladder rung interest **8 → 10** (restores ~19% of the rung's share).
- Remove the `recencyPenalty` (0.6 × 2-step window, shared-tag keyed) — invented, not in spec, and its dead zone caps escalation at 1 rung per 3 steps.
- Add **`ChainMomentum`** salience term: keyed on the *exact chain* (previous beat's committed fact, matched on `(factTypeId, all args except code)` with a different `code`), window **W = 3 steps**, `f(d) = 1 + 3·(W+1−d)/W` → 4.0× / 3.0× / 2.0× / 1.0×. Supersedes the penalty when active (same signal, opposite sign). Journaled, deterministic, replay-safe; new `EligibilityCandidate.ChainMomentum` beside the other terms.
- **Acceptance:** ladder mean share 3.4% → **≥8%**; expected rungs per 25 beats **0.83 → ≥2.0**; no family exceeds 2 consecutive beats; five seeds produce ≥2 distinct sequences.

### W2 — escalation must move state
- Give `intimacy-step` (or each rung, scaled) an effect that raises `affect.arousal` and lowers `need.intimacy`.
- Add an `applies` predicate to `drift.affect.arousal` / `drift.need.*` so "fades when nothing sustains it" is true, instead of an unconditional clock.
- Audit the 8 check-bearing rungs whose top-level effects are empty; the `falls-flat` branch already writes `intimacy-attempt`, so chains continue.
- **Acceptance:** over a 30-beat session with ≥2 intimacy steps, arousal is **≥ its seed minus drift** and non-monotonic downward; `need.intimacy` **falls** on a landed rung; per-step effect ≠ 0 on every rung.

### W3 — failures must record something
- Every `falls-flat` branch writes ≥1 fact (e.g. `<agenda>-fell-flat` / `attempted`), so a rebuff, a failed flirt, a failed escalation leaves a trace.
- **Acceptance:** zero `falls-flat` outcomes producing `facts: []`; steps committing no fact drop from 9/30 to **≤3/30**.

### W4 — fact wiring: argument order and consumers
- Normalise writer/reader argument order (`desire-spoken`, `hides-knows`, `noticed`, `told`, `asked`).
- Give the agenda facts consumers (ladder/theme/arc reads), or retire the beats that only write orphans.
- **Acceptance:** consequential storylets **72/144 → ≥130/144**; orphan fact types **17 → ≤5**; `husband` family **0/8 → ≥6/8**.

### W5 — private facts reach beliefs
- Perceive `Private` facts for their own holder (`StateCommitter` currently returns no perceivers), so `influence` fires and characters form beliefs from what they did and were told.
- **Acceptance:** beliefs **0 → non-zero** within 10 beats; `told`/`hides-knows` produce belief changes for the named holder.

### W6 — state rendering: bands where they help, a baseline sentence where they don't
- Author bands (**already drafted** in `DIMENSION-BANDS.md` for four dims) for the **movers only** — measured: **9 of 32 dims change in a session**; the other 23 are identical to the cent.
- Render **phrase-only, key dropped, baseline-band dims omitted** (846 → 152 chars, −82%) — *not* `key: phrase`, which is +32% worse.
- Add an authored **per-character baseline sentence** (one line per character) so the writer still learns who she *is* when 23 dims are omitted. This resolves the open question in `DIMENSION-BANDS.md` §9.1 (a 152-char state may starve the writer).
- `PositionPrompt` gains a `StateTrace` sidecar (path, value, baseline, band, phrase, emitted) — numbers leave the prompt and stay in the inspector; "prompt contains no state numbers" becomes a regex assertion.
- **Acceptance:** SELF state ≤ 250 chars; no `path=number` in any prompt; every omitted dim is either at baseline or in the authored baseline sentence; inspector shows value + band + baseline.

### W7 — pool shaping (decision required)
- 84–90% of the pool is attention-pegged and grows twice as fast as the ladder. Options: per-need drift rates that reflect the scenario's focus; theme-spark eligibility windows (the pool is 45-wide); or a super-linear rung weight. **Not started without an operator decision** — W1's momentum reaches ~1 rung per 12 beats, not 3–5.

## 3. Sequencing and risk

W1 → W2 → W3 → W4 → W5 → W6, with W7 as a decision gate. W1 and W5 are small and self-contained; W4 is the largest (content audit across ~144 storylets) and should not start while W2/W3 are changing the same effects.

**Risks:** W3 adds facts, which W4 then wires — doing them in the other order means re-auditing. W6 changes prompts, which changes what the writer produces, which changes extraction — run it *after* the state mechanics are settling, or every earlier measurement moves under you.

## 4. What not to do

- No progress counter (§11.6 forbids it).
- No further tuning of the recency penalty or ladder interest to force pacing.
- No scoping themes per scenario — global state-gated theme situations are the redesign's whole point.
- Do not derive a beat budget from the timeframe.
- Do not assert "prompts got smaller" from banding alone; the win requires key-dropping and baseline omission.
