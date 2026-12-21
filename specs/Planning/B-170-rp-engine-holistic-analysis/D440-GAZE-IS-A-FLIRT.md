# D-440 — act.gaze is a flirt, not a ladder/encounter act

**Status:** OPEN — operator correction; classification decision needed; no implementation.
**Date:** 2026-12-18.

## Finding

`content/drama/Storylet/act.gaze.md` describes a look held too long with **nothing touched**, but its payload still carries the `ladder` tag and writes `intimacy-step {code: 1a}`. [code]

The five reviewed sessions show the consequence: step 5 is `act.gaze`, `sceneOpens: true` — the encounter opens on that beat. [journal] `StartRungMode` then boosts it as the state-frontier ladder act.

This is not what the operator's mapping says. The earlier D-403 record already captured the intended mapping:

- **gaze = flirt**
- **hand-brush = innocent touch**
- **grind = physical crossing**

But D-403 explicitly says the storylets' "semantics were not rewritten"; `act.gaze` stayed a ladder act with `intimacy-step 1a`. [code; DECISIONS D-403]

So the current state is:

- `act.gaze` is **not** an innocent look in the engine's classification;
- it records an intimacy step and opens the encounter;
- the first "encounter act" is therefore a flirt.

The operator's correction: **"act.gaze SHOULD NOT be sex encounter ladder Act. It is a flirt. A woman's flirt."**

## Why this is a design decision, not a one-line tag edit

Removing `ladder` and the `intimacy-step` effect from `act.gaze` is easy in the payload; deciding what replaces it is not.

`ActRungs.Order` starts at `1a`, and `PackValidityTests` requires every ladder code unless declared in `NoActCodes`. `act.gaze` currently supplies `1a`; the next act (`act.hand-brush`) is `1b`. If `act.gaze` is removed from the ladder, either:

1. `1a` is **retired** (add to `NoActCodes`, allow the ladder to start at `1b`); or
2. the first remaining physical act is **re-coded** to `1a`; or
3. another act is authored into `1a`.

Those options change `LadderPolicy`, the start-rung baseline, finish promotion/first-act expectations and several tests. They must be decided, not guessed.

## What the correction should do

- `act.gaze` (+ hesitant/hungry/performative variants) becomes a **pre-encounter flirt/approach**:
  - no `ladder` tag;
  - no `intimacy-step` effect;
  - does not open the encounter;
  - a woman's flirt, with the wife as initiator, not an encounter act.
- The **encounter ladder** begins at the first act the operator defines as actual encounter/sex.

The unresolved boundary:

- Is `act.hand-brush` (innocent touch), `act.touch.clothed`, `act.kiss`, and `act.neck` also pre-encounter flirting, or are they ladder acts?
- The earlier mapping suggests **grind** is the physical crossing; if "sex encounter" means the crossing, the ladder may need to start at `act.grind.through-cloth`, not at `act.hand-brush`.

## Questions for the operator

1. Confirm the target classification:
   - **A:** only `act.gaze` is removed; ladder begins at `act.hand-brush` (1b).
   - **B:** all non-touch/simple-touch acts (gaze/hand-brush/touch/kiss/neck) are pre-encounter; the ladder begins at `grind` (1g).
   - **C:** some other boundary.
2. If the first ladder act moves, should `1a` be retired, or should the first physical act take code `1a`?
3. Should `act.gaze` remain a `content:om` flirt/approach with the wife initiating, or be replaced by an existing approach storylet?

## Not done

No content, pack or code change in this pass. The current sessions still open on `act.gaze`; the failed classification is the cause of step 5 being the first "act".

---

## 2026-12-18 — operator extension: hand-brush 1b is not an act either

The operator added: **"hand-brush 1b is NOT AN ACT EITHER."** The same defect is therefore not limited to gaze. The full 1-band is currently classified as ladder acts:

| Code | Act | Content |
|---|---|---|
| 1a | `act.gaze` | a look held too long; no touch |
| 1b | `act.hand-brush` | fingertips on forearm / palm on shoulder |
| 1c | `act.kiss` | her mouth on his |
| 1d | `act.neck` | his mouth on her throat |
| 1e | `act.hold` | hand on waist/hip; bodies pressed |
| 1f | `act.touch.clothed` | hands through clothing (breast/arse/shape) |
| 1g | `act.grind.through-cloth` | hips grinding, cock hard against her |

The operator's existing mapping was **gaze = flirt; hand-brush = innocent touch; grind = physical crossing**. The content still labels all seven as ladder acts, writes `intimacy-step`, and can open the encounter on any of them.

**The boundary now needs one ruling, not a series of one-act patches.** Recommended framing: treat the non-crossing 1-band as pre-encounter flirt/touch, and the crossing act (at least `1g` grind) as the first possible encounter act. But the operator must confirm whether kiss/neck/hold/clothed touch are also pre-encounter, and whether the first encounter act is grind, bare-skin, or something else.
**2026-12-18 — superseded as a patch by D-442.** The operator directed a whole pre-encounter/encounter refactor with gaze as a display-like layer. D-440's classification is retained as a requirement but must be implemented through D-442; no one-act patch is planned. See D442-PRE-ENCOUNTER-REFACTOR.md.
---

**2026-12-18 — slice 1 partial implementation [code/test].** Gaze (1a) and hand-brush (1b) no longer open the encounter: `ActRungs.OpensEncounter` is read by `SceneBoundary` (pair + group) and `DramaStepOrchestrator.OpensEncounter`; 1c is the first opening rung. They still play and still write `intimacy-step`; they remain ladder acts for now. The display/flirt reclassification is the next slice. Tests: SceneBoundaryTests 22/22; full acceptance new session owed.