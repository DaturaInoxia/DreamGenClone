# D-064 — AFFECT, EROSION AND THE GATE (implementation handoff, part 2)

**Picks up where you left off:** the gate edit is reverted; appetite is generated from the event's stat-mapping
rows by `AgendaPropensityDerivation`, so the change belongs there, not in the storylet text. You were about to add
`affect.arousal` to the keep-distance event mapping.

**Goal, in the operator's words:** *different characters should behave differently based on their stats.* The
gate is one behaviour — when she stops keeping her distance. What matters is the **ordering** between casts, not
three narrow windows.

---

## 0. Read this first — the drift is not reaching the state

The erosion you were about to build on already exists, and it is strong:

| rule | applies when | per hour |
|---|---|---|
| `drift.affect.arousal-proximity` | any `advance-refused`/`tension-spike`/`forbidden-touch`/`desire-spoken` in the last 240 min | **+75 arousal** |
| `drift.affect.tension-proximity` | same | **+75 tension** |
| `drift.disposition.boundaryFirmness` | same | −0.x |
| `drift.disposition.conscience` | same | −0.5 |

And the orchestrator does call the applier every beat:

```
DramaStepOrchestrator.cs:584-604   Stage 1: drift
  elapsedHours = (clockEnd - clockStart) / 60
  DriftApplier.Apply(elapsedHours, catalog.DriftRules, …)
```

**But in session `be1a52d0` her arousal never moved:** `25.00 → 24.43 → 23.90 → … → 24.75` across twelve beats,
while `forbidden-touch` and `desire-spoken` facts were present. A +75/hour rule with 6–17 minute beats should
produce **+7 to +21 arousal per beat**. It produced none.

**Task 0 (do this before anything else): find out why.** The likely candidates, in order:

1. **The `applies` predicate never matches.** It keys on `fact('advance-refused', {a: self, beat:
   'agenda:keep-distance'})`, `fact('tension-spike', {a: self})`, `fact('forbidden-touch', {a: self})`,
   `fact('desire-spoken', {a: self})`. Check the actual fact **args** in the journal against these — e.g.
   `forbidden-touch` may be written with `a` = the other man, or with no `beat` arg; `since()` with no matching
   fact returns `9999`, which fails `<= 240`.
2. **`BindingsFor` binds no agent for these rules** (owner `Agent`, `self`, but the rule may need a role or a
   dyad binding).
3. **`elapsedHours` is too small for the unit** (hours vs minutes).
4. **The drift delta is applied and then overwritten** by the commit/awakening pass.

Print, for one beat: the drift bindings, each rule's `applies` result, the computed `elapsedHours`, and the
resulting `DimensionUpdates`. Add a unit test that a `forbidden-touch` fact makes
`drift.affect.arousal-proximity` produce **> 0** on the next beat through the real orchestrator.

**Everything below is worth nothing until this is fixed** — the gate, the erosion and the windows all assume
drift works.

---

## 1. Appetite: add arousal at the mapping level

- **Where:** the keep-distance agenda event's stat-mapping rows (the source `AgendaPropensityDerivation`
  consumes), **not** the storylet's propensity string.
- **What:** add `affect.arousal`, sign **+1**, so the derived appetite includes it.
- **After:** run `AgendaPropensityDerivationTests` (16/16 must stay green), re-derive, re-seed, then measure.
- **Expected:** the **middle** cast rises into its window; the **nympho** may slow from 3 to 4–5 because a fourth
  term dilutes her impulse edge. If that happens, do **not** compensate by pinning her impulse higher — see §3.

---

## 2. Resistance must be reachable for a devoted cast

The gate is:

```
appetite   = mean(1−impulseControl, 1−selfRegard, tension/100)
resistance = 1 − (mean(boundary, conscience) − 0.55) / 0.35        ← exactly 0 above 0.90
             + min(refusalWear/100 · 0.5, 0.45) + min(attentionDeficit/100 · 0.2, 0.2)
propensity = appetite × clamp(resistance, 0, 0.95)
```

For the devoted cast (boundary 90, conscience 95) the resistance term is **0**, and the only lifters are capped
at 0.65 — with appetite ≈ 0.2 her ceiling is ≈ 0.13. **She can never cross, whatever the night does.** That is
the arithmetic the operator's "later, not never" requires you to change.

**Two acceptable implementations; pick one and record it:**

- **(a) Effective resistance** — the gate reads an *effective* boundary/conscience:
  `effective = raw − k₁·intoxication − k₂·arousal − k₃·wear`, so a devoted wife at 90/95 is at ~70/75 by late
  evening, resistance opens, and she crosses on her own terms. Transient: she starts the next night at 90/95.
- **(b) A resistance row in the mapping** — extend the derivation so the event mapping can carry dimensions that
  *reduce* resistance (same sign-corrected `q(d)` mechanism, opposite group), and re-derive the gate formula.

**(a) is smaller and keeps the authored formula.** Either way the change is in the derivation/converter, so the
storylet and the derivation test keep agreeing.

**Do not** make the erosion permanent. A character must not lose 20 points of boundary in one evening and keep
them. Transient state (intoxication, arousal, wear) resets; the drift rules' per-night decay already exists.

---

## 3. The oracle: ordering, not windows

Replace the three exact windows (keep them printed as *intent*). Pin **six** casts across the range, and assert:

| assertion | value |
|---|---|
| high-appetite, low-boundary | crosses **≤ 4** |
| middle (libido 45, conscience 60, boundary 55) | crosses **5–10** |
| devoted (libido 12, conscience 95, boundary 90) | crosses **18–26**, and always before beat 30 |
| away control (no proximity) — all three | **never** crosses in 30 beats |
| monotonicity | crossover beat never increases as appetite rises |

**Pin values inside what genesis can draw.** `sexself.high-libido` has `sex.libido: min 70, max 90` — your
proposed **92 is unreachable**; pin 86 (the operator's actual draws were 81.0 and 86.1), impulse and self-regard
inside their own ranges, and record the choice in the test's comment.

Rewrite the stale premise while you are there: *"tension is the seed rule's fixed 25"* is no longer true.

---

## 4. Then, unchanged from the plan

1. **Part 3** — decay toward a stat-derived resting point, rate that cannot erase a beat's gain.
2. **Part 4** — selection reads the state (`wife.keep-distance` already does it for interest; extend to the
   wife/other families).
3. **Part 5** — words instead of numbers in the prompt: *"she is already wet and it is not hiding"* above 60,
   *"she is not aroused yet; the night has to work for it"* at 25.
4. **D-063** — `wife.test-him` + `concealed`, then the modes.
5. **One real night, two casts** (high-libido vs devoted), printed arousal/tension/boundary per beat and the
   prose read for whether they are different people.

---

## 5. Do not

- Do not hand-edit a storylet's propensity string; the derivation owns it.
- Do not chase the three windows with coefficients.
- Do not pin a cast outside its preset's range.
- Do not compensate a failing nympho by moving her pinned impulse/self-regard; that fits the oracle.
- Do not claim D-064 done from the suite alone. The acceptance is a night: arousal starts above 50 for this
  cast, rises through the display and the claim, reaches 75+ after the agreement, and the prose says so.

---

## 6. Acceptance summary

```
Task 0   a forbidden-touch fact produces >0 arousal drift on the next beat (orchestrator test)
Task 1   arousal in the appetite mapping; derivation 16/16; middle in 5–10
Task 2   devoted crosses 18–26; next night she starts at her seeded boundary again
Task 3   ordering + bounds pass with six pinned casts; away control never
Task 4   one real night, two casts, arousal trajectory + prose quoted
```
