# THE SITUATION MODEL — what the Drama engine is actually modelling

**Status: operator-ruled 2026-12-09 (session of `04cd8e4c`). This is the design the engine is measured against; where the
pack or the code disagrees, this page wins until the operator changes it.**

## The thing being modelled

A married woman's **sexual relationship with someone other than her husband**, and what it does to the three people
involved over time. The engine's product is the **sex scene**; everything below decides which scene can happen, how long
it is, who is in it, and what it is worth.

The labels are human names for useful combinations — they are not the model. The model is the layers below.

## The layers

| layer | what it is | members | holds a slot? |
|---|---|---|---|
| **Theme — shape** | the **shape of the encounter** (tier) | **quick** (public-facade) · **brief** (brief-disappearance) · **long** (fling) · **extended** (affair) | **yes** — one live at a time, and it is **replaceable mid-encounter** when the facts change |
| **Modifier — her desire** | lets her invite / changes her | **exhibitionism** (the display set) | no — a live flag |
| **Modifier — consent** | the husband's frame | **stag-vixen** (compersion) · **threesome-exclusion / cuckold** (humiliation, two branches) | no — a live flag |
| **Mode — end game** | a world-state switch, per session | **wife-reawakening** — the NSFW dial to 11 | no |
| **Cast** | who is in the room | one other man · two other men · the husband present or not | — |
| **Arc** | the relationship over time | `arc.affair` (all the above) · `arc.sanctioned` (stag / cuckold) | — |
| **Rung** | what they actually do | the intimacy ladder, gated by her state | — |

## 1. The four shapes (themes)

The shape is the **duration tier**, and exposure is derived from it: the quicker it is, the more it can be seen; the longer
it lasts, the more it must be hidden.

| tier | time | exposure | the scene |
|---|---|---|---|
| **quick** — public-facade | seconds | seen / deniable | the touch, the flash, the grope under his nose — “could have been an accident” |
| **brief** — brief-disappearance | minutes | hidden | the quickie: slip aside, one act, back before anyone notices |
| **long** — fling | hours | hidden | the night: many acts, changes, more than one time |
| **extended** — affair | days | hidden, with ordinary life between | the weekend: dinner, TV, sleep, then him again |

Each shape sets the **scene budget, pace, act set, interruption risk, finish likelihood, entry and exit**.

**The shape is state, not a night-long owner.** It can be replaced mid-encounter (a touch becomes a slip becomes a night)
when the facts change. A shape never blocks another shape for the whole night.

**The fling's "first time" is not the tier.** "First time with this man" is a **history condition** (`no lovers-before`),
not a duration; it can be true at any tier. The fling's acts stay as the first-time beats, gated on the history.

## 2. Modifiers

A modifier is a **live flag plus the set of beats it lets play**. It never takes a slot and it is **never forced** — its
beats are enabled and weighted, then drawn.

- **exhibitionism** → the `display.*` set (the invitation). Aimed at the other man, hidden from the husband; **never
  public sex**.
- **stag-vixen** → the husband **knows and enjoys** (compersion): the permission set — give the room, look away, arrange
  to watch, offer her, join, wait.
- **cuckold** → the husband **knows and is humiliated**. Two branches:
  1. **consensual** (his humiliation is the kink): *his* acts — `humiliate.*`; he watches, waits, thanks, admits.
  2. **non-consenting** (he does not want it — **playable**, operator ruling): *her* acts — she excludes him, does it in
     front of him, tells him; his beats are the **reaction** (break, confront, endure), not the kink.

## 3. The contested boundary (the nuance)

The husband's objection is **not a veto**. It is a claim that can fail:

```
he tries (an objection / boundary-asserted beat)
  → her check: does she care?  (her dominance, coldness, thrill, conscience; the marriage's power)
     → boundary-held: she stops
     → boundary-overridden: she does not care; the scene goes on
```

The **hard no** remains what *he himself* will do sexually (a genuine limit). **Her affair is not his to veto** — he can
object, and she may not care. Both outcomes are playable.

## 4. The mode: wife-reawakening

Not a modifier and not a beat set. A **per-session world switch**: it turns on when its conditions are met (her sexual
history/arousal, a skilled lover, repeated crossings, her standards/guilt drifted), and once on it stays on for the
session. When it is on, the ceilings rise, the thresholds drop, she initiates, and the register/intensity goes up — the
NSFW dial to 11. Every later selection reads it.

## 5. Cast and the threesome

**A threesome = three bodies in the scene with the husband among them.** Variants: he joins (stag), watches and enjoys
(stag), or is excluded/humiliated (cuckold). Two other men **without** the husband is **not** a threesome — it is a
two-man fling (cast multiplicity).

**Selection** — no new ignition/spark. The existing pieces do it:

1. **The offer is the candidate.** Any of the three can offer (`stag.husband-offers` / `stag.wife-offers`, and the other
   man's offer). Its **interest is the stat-built probability** (her receptivity/thrill, his compersion/humiliation, the
   men's rivalry). It is drawn like any beat — state-picked, never forced.
2. **The answer is the check.** `offer-answered` (accepted / declined); for the husband-present variants **the wife and
   the husband must both accept**.
3. **The acts gate on the answer.** `group.*` (takes-two, husband-joins, husband-waits) are eligible only after
   acceptance; the variant comes from his disposition + who is in the room.

## 6. Cast multiplicity

`competition` and `collection` are **not themes or modifiers** — they are the cast: two men in the world, two dyads live.
Their beats (`compete.*`, `rival.*`, `collect.*`) gate on the cast/relationship state, not on a theme spark.

## 7. Arcs

- **`arc.affair`** — the relationship over time: first crossing → secrecy → risk → discovery (an event, not an arc) →
  resolution. Every theme and modifier above rides it.
- **`arc.sanctioned`** — the consented frame (stag / cuckold-humiliation): the husband knows and is part of it.
- **No `arc.discovery`**: discovery is a thing that happens (the beats and the facts they leave), not a planned arc.

## 8. Rung

The intimacy ladder (`1a` gaze … `8g`) is the sex itself, gated by her state. The shape decides the scene; the rung
decides what happens in it. A nympho wife can start at a high rung in a long shape; a loyal wife's night can be a long
low-rung seduction.

## What exists / what is missing

**Exists:** the four shapes and their acts; the display set; the stag permission set; the `humiliate.*` set; the offer
acts and `offer-answered`; the group acts; the ladder; the arcs (affair, sanctioned).

**Missing:** the wife's cuckold acts (the non-consenting branch); the husband's non-kink reaction beats; the contested
boundary beats (`boundary-held` / `boundary-overridden`); the modes/flags as first-class state (modifier-live, the
reawakening switch); the shape-as-state (replaceable mid-encounter); the fling's first-time as a history flag rather than
a tier.

## One-line check for any change

> Does this change make the **wanted scene** play — the right shape, the right rung, the right cast, the right frame — or
> does it add another way for the engine to silently refuse it?
