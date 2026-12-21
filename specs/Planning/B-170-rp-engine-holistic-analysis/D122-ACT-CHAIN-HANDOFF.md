# D-122 / D-074 / D-121 / D-083 / D-130 / D-131 — ACT-CHAIN HANDOFF

**One wave. One edit surface. One night.** The build already has D-123 A/B (mechanics clause + `BODIES IN THIS SCENE`);
this handoff fixes what makes the acts fail and repeat *despite* it.

---

## The evidence (session `65f7ef4d`, latest build, 36 beats)

**Beat 13 — `act.bare-skin`, rung 2a. Its prompt printed:**

```
Heat ceiling: rung 3 (Sensual)          ← the plan's rung, above the act
Rung 3 (Sensual): … progression …        ← the rung-3 style text
Advance the scene forward … escalate     ← the directive
The act: … Stop at: before he takes anything off.   ← the new D-123 clause
```

The writer obeys the style, not the clause, and lands 3a/4a/5a on a 2a act.

**The rung oscillates — it never climbs (the journal's `intimacy-step` codes):**

```
4 bare-skin 2a · 5 grind.clothed 1g · 10 grind.naked 2e · 12 first-time 2b · 13 bare-skin 2a
14 manual.mutual 3c · 15 finish.manual.her 6a · 17 touch.clothed 1f · 18 manual.him 3a
19 grind.naked 2e · 28 first-time 2b · 29 undress 2b · 30 bare-skin 2a · 31 breast 2d
```

**And four more failures in the same night:**

- beats 29/30: `mustIncludeMissing: "Becky leaves … goes to The Den"` — while both beats are **in the den**;
- beats 19/31: `mustIncludeMissing: "Someone else is in the room, close enough to turn and see"` — no witness bound;
- beats 12 and 28: `fling.first-time` twice, the second **after the finish at 15**;
- beats 17/18/19: acts after the finish at 15.

---

## The changes

### 1. `ContractBuilder` — the ceiling and the clauses

1. **Heat ceiling from the act, not the plan**: emit `Heat ceiling: rung {act.rung}` (or `intensityBand.max`). A 2a act must never carry a rung-3 "penetration, climax" instruction. The plan's rung may still *select* the act.
2. **No relocation clause when the beat's location is already the destination** — beats 29/30 prove it fires in the den. Emit the walk only when the pair are not already there and the relocation policy applies.
3. **No clause that names an unbound role.** The witness clause (*"Someone else is in the room…"*) is emitted only when the act's precondition binds that role; otherwise it is dropped (D-130).
4. **The stop line comes from the plan's `stopPoint`**, not from a constant.

### 2. `DramaPromptBuilder` — the style block for act beats

For `act.*` / `finish.*` beats:
- **remove** `Advance the scene forward. Move between locations, escalate the dynamic…`;
- **do not print the plan rung's style text** — print the act's own register;
- **print** `Deliver this act, at this rung, and stop on it. Do not start the next act.`

### 3. `DeterministicVerifier` — measure "landed", not "mentioned"

- `ladderRungOutrun` fires only when the **next rung lands** (that act's own completion), not when the prose gestures at it in the last paragraph.
- `stopOverrun` fires only when the prose **lands the next act** or cuts away.
- Both stay suppressed for `finish-in-act` when the plan asked for it and the prose ends in the orgasm (narrow, D-123 A3).

### 4. Rung recording — a failed beat writes no rung

- The `intimacy-step` code written is the **act's own code**, and it is written **only when the beat passes** (or when the beat is `finish-in-act` and the finish lands).
- A failed beat must not advance or anchor the ladder — today it writes the low code, which is why the chain repeats.

### 5. Selector — monotonic within a scene (D-083)

- **Next act = exactly one rung above the highest `intimacy-step` recorded in this scene.** No repeat, no skip, no backwards step (`1g` after `2a`, `1f` after a finish, `2b` after `2e` are all illegal).
- **A finish closes the ladder (D-121):** no `act.*`/`finish.*` in the scene after a `finish` fact until a new `scene-open`.
- If no act at `highest + 1` is eligible, the scene does not fall back to a lower rung — it plays a non-act beat (conversation, interruption, aftermath) or ends.

### 6. Content — two small guards

- **`fling.first-time`** gains `not exists(fact('finish', {a: other}))` (D-131). Nothing else changes (D-120 stays withdrawn).
- **The witness acts** (`act.*` with *"someone else is in the room"*) gain the corresponding presence precondition, or lose the clause when the role is not bound (D-130).

---

## Tests

1. **Prompt** — an `act.hold` beat at rung 1e prints `Heat ceiling: rung 1e`, no "advance/escalate", no rung-3 text; a beat already in the den prints no relocation clause.
2. **Verifier** — a beat that stages the act and ends one sentence into the next moment **passes**; a beat that lands the next act fails `ladderRungOutrun`.
3. **Rung recording** — a failed beat writes no `intimacy-step`; a passed beat writes its own code.
4. **Monotonic selection** — a scripted scene at 2e cannot select `1f`/`2a`/`2b`; it selects `2f` or a non-act beat.
5. **Finish** — after a `finish`, no `act.*` is eligible in the scene; `aftermath` is.
6. **Regression nightly set** (the four cases above): `65f7ef4d` beat 13 (2a), beats 29/30 (relocation), 19/31 (witness), 12/28 (first-time twice).
7. **One real night**: an act beat passes on attempt 1; the rung sequence is strictly increasing within each scene; no act after a finish; one `fling.first-time`.

---

## Acceptance

- Every act beat passes on attempt 1 when the prose stages the act and stops.
- Within a scene the recorded rung never goes backwards and never repeats.
- No `act.*` after a `finish` in the same scene; `fling.first-time` once per night.
- No clause names a role the plan did not bind, and no walk is demanded into the room the beat is already in.

## Do not

- Do not touch the mechanics/bodies work (D-123 A/B) — it is correct.
- Do not re-word `fling.first-time`; only add the `finish` guard (D-120 stays withdrawn).
- Do not change rung codes or the ladder's numbering.
- Do not relax `ladderRungOutrun` to "any mention" — the rule is *landed*.

---

## Addendum (2026-11-28, after night `e3dd3480`)

### The clamp is right; the register split is per **code family**, not per band

The night confirmed the ceiling works (plan rung == the code's number for hand-brush 1b→1, grind.naked 2e→2,
manual.her 3b→3) and confirmed the caveat: a 2e act clamped to rung 2 was written as *walk + undress*, no grinding,
and still recorded the rung.

Do **not** take the register from the act's band (`[2,4]` would print Erotic text and re-open the overrun). Take it
from the code's **family**, one small table:

| code family | style register text |
|---|---|
| `1x` | nearness, warmth, breath, the body not yet touched — no explicit act |
| `2x` | explicit touching: the body seen and taken through cloth and skin, no penetration |
| `3x` | hand and mouth, explicit, the act named |
| `4x` | the act named, the rhythm and the noise of it |
| `5x–8x` | penetration, explicit |

**Ceiling = the code number** (done). **Register = the family row** (this table). One input each, and neither can push
the other.

### Change 4 — the authoritative pass/fail signal

The rung is an **effect** (`fact('intimacy-step', …)` in the storylet's effects), written by the generic effect
executor; the committer never mentions it. The commit at `DramaStepOrchestrator L1584` passes the unmodified storylet.

**Do not infer the verdict.** Thread it:

1. The repair loop returns the final verification (the last attempt's `pass`). Thread that value into the commit call
   as an explicit field on `CommitInput` — `Verified: bool` (name it for what it is, not for the beat).
2. In the effect executor, when applying a storylet's effects: **if the effect is `fact('intimacy-step', …)` and
   `!Verified`, skip that effect.** All other effects still apply — the page happened, only the rung is not earned.
3. Test: a scripted failed beat writes **no** `intimacy-step`; a passing beat writes its own code; a `finish-in-act`
   beat still writes both (the finish is the earned event).

**Consequence to accept:** while A4 is open (failed beats publish), a failed act leaves no rung — the chain does not
advance on it. That is the safe side of the error: no false anchor, no false advance. When A4 lands, no failed beat
commits at all and this guard becomes a no-op.

**Why not "write the landed rung":** the landed rung exists only in the verifier's evidence string; parsing it into
state would make the journal depend on prose analysis. If D-081/D-083 later need it, the extractor can write it as its
own fact — not the effect executor.
## Addendum (D-418, 2026-12-17) - the prompt's intensity contract is now a required floor

The act-ceiling/plan clamp is unchanged: `ActRungs.CeilingOf` and the plan still clamp a ladder act to its own code. `DramaPromptBuilder.ContractBody` now prints `Required intensity: rung N ... is the floor, not a ceiling` (was `Heat ceiling ... stay at or below it`), and the scene and position system prompts carry the resolved-intensity contract. This changes the prompt wording and makes the selected rung a minimum for the writer; it does not change the act's ceiling or the rung selection. A fresh session on the republished build is the acceptance.
**D-418 prompt correction (session be784b31, 2026-12-17).** The watcher prompt now carries the tested candidate's sightline-anatomy paragraph in addition to the generic resolved-intensity block, and the body-word requirement is binding at rungs 4/5 rather than conditional. The candidate's negative euphemism blacklist remains out per the operator's no-negative-instruction rule; the positive rule is `WatcherIntensityAnatomyRule`. The generic scene prompt also now requires the body's own words at rungs 4/5. Source + prompt tests only; no publish.