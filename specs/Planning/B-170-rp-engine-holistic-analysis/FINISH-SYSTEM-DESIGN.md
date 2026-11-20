# FINISH SYSTEM DESIGN — the finish event, the attributes behind it, and the vocabulary that names it

**Status:** design and plan only. No product code changed, no content edited, no pack regenerated.
**Date:** 2026-11-19
**Scope:** how the adopted legacy finish vocabulary (16 locations, 8 receptivity levels, 3 control levels, 7
transition actions, 6 facial states, the matrix rows) becomes a *Drama* sub-system: a finish **event** with
several occurrences per scene, the two-sided finish (his and hers), the physical attributes as numbers the engine
can read, and a four-stage adoption plan.
**Inputs read:** `FINISH-VOCABULARY-FIT.md` (the fit analysis, 1,212 lines — cited as *FIT* below),
`ARCHITECTURE-V2.md` §10/§11/§11.9/§13/§14/§16, the pack `content/drama` (432 entries, `drama-core@1.2.2`,
hash `6b3e0a70…`), and the code and payloads cited inline.

**What this document is not.** It is not the matrix migration (that is S3), not a consent exemption, and not an
implementation. It is the contract the four stages are written against.

---

## 0. The eleven settled decisions this design is built on

Settled 2026-11-19; restated here as constraints, not as questions. The previous draft listed eight; this is the
operator's settled set. Decisions 1-10 sharpen or add to those eight, and decision 11 is explicit that everything they
do not revise stands unchanged — a finish is an event and not a terminus, several may occur in one scene, hers is a
separate event from his, the six descriptive attributes become numbers the engine reads, oversensitivity is hers, there
is no rounds object, and her orgasm has both a quality and a degree.

| # | Decision | Where this document lands it |
|---|---|---|
| 1 | **Matrix scope — SETTLED.** The live three rows are adopted as three registers; **all 40 vocabulary rows verbatim**; the 54 + 27 archived rows are recorded as **evidence, not content**. | §C.1, §C.4, §G.3 |
| 2 | **Band partition — SETTLED.** `≤ 33 / 34–66 / ≥ 67`, one constant, generated into CEL; band identity by name/ordinal only; the generator refuses a fourth partition. | §B.6, §G.2 |
| 3 | **Attribution — SETTLED.** A pack version bump per stage (`1.3.0` S1, `1.3.1` S2, `1.4.0` S3, `1.5.0` S4) and the hash recorded in **every evidence line**; **NO commit**. This supersedes the "the tree must be committed" line in the §F preamble. | §F preamble, §G.9 |
| 4 | **Dyad fixes before S1 — SETTLED and DONE.** `dyad.familiarity` is written for every dyad; a symmetric dimension reads identically in both directions; a test pins the husband's novelty below 40 and a new man's above 60. | §H.8.1, §F (implementation order) |
| 5 | **Her climax register — SETTLED.** **Eight new authored her-side levels** (Surprised, Fighting, Yielding, Welcoming, Demanding, Blind, Undone, Unable to Come Down), the same shape as the legacy eight and clearly hers. | §C.5, §G.8.1 |
| 6 | **Group finishes — SETTLED.** Per-finisher `finish` facts **plus** one shared `climax-event` fact naming the participants, so arcs count the occasion **once**. | §B.2, §G.8.2 |
| 7 | **`In Ass` / `On Feet` — SETTLED.** Kept and marked `unreachable: needs-act`; the anal act family and a foot act are **authored** in S3. | §G.4, §C.6, §F S3 |
| 8 | **Duplicate legacy fact types — SETTLED.** The finish variants write **only** `finish`; `orgasm` / `cum-on-face` / `sexual-release` / `wife-orgasm` / `encounter-completed` remain in the pack as **aliases the extractor maps into the finish fact's args** (place/volume) instead of committing separately. | §G.4, §D.4, §F S1/S3 |
| 9 | **Per-scene counting — SETTLED.** Counts are **per scene, not per session**. This **reverses** the earlier §G.6 rule. | §G.6, §A.1, §B.1 |
| 10 | **Scene boundary — SETTLED (derived, non-temporal).** A scene **opens** on the first intimacy-step for a pair when no scene is open (idempotent: a retried step must not open a second one). It **closes** on any of: (a) the pair are no longer together, (b) **satiety** — a content-authored state predicate, (c) an **interruption** fact (discovery, someone entering, a refusal that ends it), or (d) a beat that explicitly declares it ends the encounter. The clock is **never** read to decide a boundary. Each scene gets an identity the content can read — `world.scene.number`, incremented on `scene-open` — and every `finish` fact carries it as `scene=<number>`, so per-scene counting is `count(fact('finish', {a: wife, scene: <n>}))`. This is a **new engine responsibility**: the design previously said there was no scene object, and this is the smallest object that makes counting correct. | §A.1, §B.1, §B.2, §G.6 |
| 11 | **Everything else stands — SETTLED.** Anything not named in decisions 1-10 is unchanged. | all other sections |

**Decision 4 is already implemented.** The two dyad defects in §H.8.1 are fixed in code before S1 and changed no
payload, so the pack remains `drama-core@1.2.2` and the stage versions in decision 3 are untouched (see §H.8.1).
Decisions 5-10 are design changes carried by the stages named in their rows; decision 3 is the attribution rule every
one of those stages reports against.


---

## A. Model

### A.1 The scene: a derived boundary, not a record

The engine still has **no `Scene`/`Encounter` record** and no phase machine: `FIT` §4.1 says a step is a beat, continuity
lives in facts and the clock, and the only terminus is the session's closing (`CompletionCheck.cs:37-48,99-140`). Adding
a scene record would be the phase machine ARCHITECTURE-V2 deleted (A-38 "no state records a session's position on an
arc"; A-40 "what is forbidden is a counter, a phase, an arc position"; §22's risk table). **Decision 10 adds the smallest
object that makes per-scene counting correct**: a derived open/close fact pair and one identity, written by the engine
from the beats it already sees. It records no arc position, prescribes no beat, and no content authors it.

**Definition.** A scene is the run of intimacy beats between two people, bounded by **what happens, not by how long it
takes**:

| Boundary | What opens / ends it | The state that says so | Written by |
|---|---|---|---|
| **Open** | the first intimacy-step for the pair when no scene is open; **idempotent**, so a retried step does not open a second | `intimacy-step` committed (`ladder.*` effects) | the **ENGINE**: `scene-open {a, b, scene}` at the commit stage |
| **End: separation** | the pair are no longer together | `not together(a, b)` — a state fact from the world model | the **ENGINE**: `scene-close {a, b, scene, reason: 'separation'}` |
| **End: satiety** | both below an authored arousal floor and/or her oversensitivity above an authored ceiling | the content-authored **satiety predicate** (state dimensions, never a timer) | the **ENGINE**: `scene-close {reason: 'satiety'}` |
| **End: interruption** | a discovery, someone entering, a refusal that ends it | `near-discovery`, `boundary-asserted`, `advance-refused`, a presence change | the **ENGINE**: `scene-close {reason: 'interruption'}` |
| **End: declared** | a beat explicitly declares it ends the encounter | `StoryletOutcome.EndsEncounter` (declared today and read by nothing, `Storylet.cs:23`) | the **ENGINE**: `scene-close {reason: 'declared'}` |

**The clock is never read to decide a boundary.** No tick count, no story-minutes, no gap, no `since(...)` minutes in
the boundary rule. A scene may span many beats or few; **the prose carries the sense of time, not the state machine**.
(The earlier ~20-tick gap is overruled: a beat's duration is not a stable unit, and nothing may build dependencies on
it.) Satiety is one authored state predicate (`SceneSatiety.Expr`, beside the engine's constants), defaulting to
`agent(wife).affect.arousal <= 20 and agent(other).affect.arousal <= 20` or
`agent(wife).affect.oversensitivity >= 75`; it reads dimensions the beats already write, not a timer.

**Identity, not a reset counter (normative).** `scene-open` carries the scene's identity `world.scene.number`, a global
dimension incremented once per open. Every `finish` committed in that scene carries the same number as its `scene` arg
(§B.2), which the **engine stamps** — the effect does not have to know it. Per-scene counting is then
`count(fact('finish', {a: wife, scene: <n>}))`: **no counter to reset**. This is better than a reset counter because a
reset is a hidden mutable that a replayed or retried step can desynchronise; the identity lives in the fact, so replay,
extraction and the panel see the same scene the prose did.

**Where the check runs (normative).** The boundary pass is a new engine responsibility in the **commit stage, after
effects**: at the end of `StateCommitter.CommitCore`, after `CelEffects.Apply` has produced the step's effects and before
the facts are journaled, one pass (i) reads the committed `intimacy-step`/`finish` facts, presence moves, interruption
facts and `EndsEncounter`, and evaluates `SceneSatiety.Expr`; (ii) closes the open scene when a trigger above holds;
(iii) when no scene is open and the step committed an intimacy-step for a pair that is together, increments
`world.scene.number` and writes `scene-open`, **once** (a retried step sees the open scene and does not open a second);
(iv) stamps the current `scene` number on every `finish` fact committed in the step; and (v) writes one `climax-event`
when the step committed finishes (§B.2, decision 6). It is one pass over facts already committed — not a selector input
and not a second source of truth for anything the beats wrote.

**Two consequences worth stating because they decide the counting model:**

1. **Satiety is a reading, not a timer and not a new fact.** It is one content-authored predicate over
   `affect.arousal`/`affect.oversensitivity` (both already written), evaluated by the boundary pass. The close itself is
   the `scene-close {reason: 'satiety'}` fact; an `encounter-sated` fact would be a second record of the same moment
   and is not needed (§B.2, S4 can still add it as analytics if the operator wants it).
2. **The scene-scoped count is `count(fact('finish', {a: wife, scene: <n>}))`** — the identity, not a reset counter.
   The first-vs-subsequent writes (§A.5), the her-finish selection and the per-scene arc reading use it.
   `count(fact('finish', …))` remains the **session** count and is correct only for the once-ever door milestone
   (§E.2), which asks whether she has ever finished, not how many times tonight.

For a group finish the scene remains the wife + primary-man run; the extra participant is named by the shared
`climax-event` (decision 6), not by a second scene.

### A.2 The act vocabulary: 32 rungs stay the acts; the entry predicate becomes state-based

The 32 `ladder.*` storylets remain the entire act vocabulary (converted 1:1 from `ClimaxBeatEntries`; the ladder is
a causal partial order, A-41). What changes is **entry**, per the operator's model: a scene may open mid-ladder and
rungs may be skipped when the body supports it.

**Today** each rung requires the immediately preceding code and a 10-minute gap:

```
# ladder.4a today (payload, verified)
present(wife) and present(other)
and (exists(fact('intimacy-step', {a: wife, b: other, code: '3c'}))
     or exists(fact('intimacy-attempt', {a: wife, b: other, code: '3c'})))
and (since(fact('intimacy-step', … code: '3c'), none: 9999) >= 10 or …)
and clamp(1 - (((boundaryFirmness/100 + conscience/100)/2) - 0.40)/(0.80 - 0.40), 0, 1) > 0
and not exists(fact('intimacy-step', {a: wife, b: other, code: '4a'}))
and not exists(fact('intimacy-attempt', {a: wife, b: other, code: '4a'}))
```

**S2 replaces the chain term with a state term** (the willingness gate and the once-only term stay verbatim):

```
# S2 entry gate — rung C, content level L ∈ 1..5, family F
present(wife) and present(other) and together(wife, other)
and not exists(fact('intimacy-step', {a: wife, b: other, code: 'C'}))
and not exists(fact('intimacy-attempt', {a: wife, b: other, code: 'C'}))
and clamp(1 - ((boundaryFirmness/100 + conscience/100)/2 - 0.40)/(0.80 - 0.40), 0, 1) > 0     # unchanged
and agent(wife).affect.arousal >= 10 + 15 * L                                                 # the body supports it
and (L < 5 or count(fact('intimacy-step', {a: wife, b: other})) >= 1)                         # no cold penetration
and (count(fact('intimacy-step', {a: wife, b: other})) >= 1                                  # mid-ladder opening
     or location(wife).privacy >= 70)                                                         # or a private room opens it
```

| L | rung content level | arousal floor | example rungs |
|---:|---|---:|---|
| 1 | no/tension | 25 | `1a`–`1b` |
| 2 | clothed contact | 40 | `1c`–`1g` |
| 3 | undressing | 55 | `2a`–`2e` |
| 4 | manual/genital | 70 | `3a`–`4d` |
| 5 | oral/penetrative | 85 | `5a`–`8g` |

Three design consequences, stated because they are the traps in this change:

1. **The "deepest code implies every earlier code" shortcut dies.** `FIT` §2.5 keys each finish family on the
   *deepest* code of that family ("reaching `8b` implies every earlier rung was at least attempted"). That holds
   only while the chain holds. Once entry is state-based, a run can reach `8b` without `4a`, so **every family test
   enumerates that family's own codes** (§C.3). This is a correction to `FIT`, not a contradiction of it.
2. **Depth is not lost**, because the ladder still commits `intimacy-step{code}` — the code remains the record of
   "which act was actually played", and the finish family reads it.
3. **The ladder's `relocation: private` stays** (`ladder.1b`–`8g` all declare it, verified: 31 of 32 ladder entries).
   A scene that opens mid-ladder does **not** relocate, which is what makes a watched finish possible (§C.3,
   §D.2) — a dependency of "bystanders may watch" on S2.

### A.3 The finish event: one fact type, two directions, several per scene

A finish is **an event recorded as a fact**, in the same sense the ladder records steps:

* **His**: `finish(a: other, b: wife, place: <one of the 16>, act: <family>, …)`
* **Hers**: `finish(a: wife, b: other, place: <one of the 6 her-locations>, act: <family>, …)`
* **Several**: a second finish is simply a second fact; there is no per-beat limit. `scene.finishCount` (§A.1) is the
  **per-scene** count, and `count(fact('finish', {a: other}))` / `count(fact('finish', {a: wife}))` remain the
  **session** counts — the first-vs-subsequent rules read the former, the once-ever door milestone (§E.2) reads the
  latter.
* **Group finishes**: each finisher gets their own `finish` fact, and the engine writes one shared `climax-event`
  naming the participants for the occasion (§B.2, decision 6), so an arc counts the occasion once rather than once
  per finisher.
* **Not a terminus**: no finish fact closes anything. The scene ends by §A.1's boundaries.

**The argument convention (decided):** on a `finish` fact **`a` is the character who finishes** and **`b` is the
partner**. The alternative was a `who` argument (`finish(a: wife, b: other, who: 'other')`). Rejected because:

1. **Counting is the mechanism decision 2 depends on**, and `a`-as-finisher makes every count a single-agent
   predicate (`{a: wife}`, `{a: other}`). A `who` arg would force every count to *also* fix which of `a`/`b` is
   whose, and a pattern is matched on whatever args it names (`StateCelView.QueryFacts` — "a partial pattern still
   matches; every named argument must match", `AgendaStoryletConverter.cs:170`).
2. **No duplicated truth.** With `who`, `a` and `who` can disagree; with `a` as finisher they cannot.
3. **It is the pack's existing shape.** `intimacy-step{a, b, code}`, `orgasm{a, b}`, `wife-orgasm{a, b}` all name
   two agents and encode the direction in *which* agent is bound where (`wife-orgasm`'s hint: "a is the wife").
   `cum-on-face{a, b}` shows the cost of not stating it: its `a` is the *recipient* (it writes `selfRegard −2`),
   the opposite of the finisher convention — one reason the finish family must never write that fact (§G.4).
4. **The two events are genuinely different keys.** `finish(a=other,b=wife)` and `finish(a=wife,b=other)` are
   distinct propositions, so a scene containing both has both facts and neither shadows the other.

`b` is also the **location's recipient** for every legacy location (all 16 are ways his finish lands on/in her, or
withdraws), so `place` + `b` is complete without a third arg.

**One event, one fact** (normative): the finish family writes `finish` and **only** `finish`. It does not write
`orgasm`, `sexual-release`, `wife-orgasm`, `cum-on-face` or `encounter-completed` (none of which any storylet writes
today — verified: zero hits for `fact('wife-orgasm'`, `fact('orgasm'`, `fact('sexual-release'`,
`fact('cum-on-face'`, `fact('encounter-completed'` across the 145 storylets). The reason is effects: a fact type's
`effects` apply to a prose-originated fact too, so writing two event facts for one release would double every stat
delta. `finish`'s own `effects` are therefore **empty**, and the state moves live on the storylet variant (§B.2, risk
§G.4).

**The five legacy event types stay in the pack as extractor aliases** (decision 8). They are not retired and no storylet
writes them; when prose names one, the extractor **maps it into the `finish` fact's args** — `place` and `volume`, with
`cum-on-face`'s recipient/agent direction swapped because its `a` is the recipient — and does **not** commit the alias
(§D.4). That is why the double-count §G.4 used to warn about cannot happen: one release commits one fact.

The shared `climax-event` is not a second release fact. It is the **occasion wrapper** for a group finish: the engine
writes it once per step that committed one or more `finish` facts (§B.2, §A.1), and arcs count it instead of summing
per-finisher facts.

### A.4 His side: refractory duration is derived from `Recovery`; `Stamina` is time-to-climax

**No `refractory` dimension.** `Recovery` *is* the refractory property; a second attribute would be the
two-sources-of-truth defect §2.2 of `FIT` rejects for receptivity. Refractory is a **duration derived from state**,
read inline in every finish-on-him variant:

```
# ===== his readiness (S4; see the stage note below) =====
agent(other).affect.arousal >= 45 + 0.35 * agent(other).sex.stamina          # time-to-climax
and since(fact('finish', {a: other}), none: 9999)
    >= clamp(70 - 0.55 * agent(other).sex.recovery - 0.25 * agent(other).affect.arousal, 10, 70)
```

`since` takes `none:` mandatorily (V-009) and returns story minutes (`CelFunctions.Since`); `clamp`, `min`, decimal
arithmetic on registry dimensions all exist (`CelFunctions.cs:51-92`). The required wait, computed:

| `recovery` | his arousal 20 | 50 | 80 |
|---:|---:|---:|---:|
| 100 (Near-instant) | 10 (floor) | 10 (floor) | 10 (floor) |
| 85 (Rapid) | 18 | 10 | 10 |
| 70 (Fast) | 26 | 18 | 10 |
| 50 (Average) | 37 | 30 | 22 |
| 25 (Slow) | 51 | 44 | 36 |
| 5 (Very slow) | 62 | 55 | 47 |

Beats are 15-40 story minutes (`ladder.4a` `duration: 15-40`), so a rapid-recovery man can finish twice in a scene
and a very-slow one usually cannot. **`Stamina` is the other half**: the same value raises or lowers the arousal a
man needs to be at the edge (stamina 100 → 80 arousal; stamina 5 → 46.75).

**Stage note (why the full predicate is S4 and not S1).** `agent(other).affect.arousal` is written by **zero**
storylets (verified: 0 hits for `agent(other).affect.arousal` across 145 storylets; the wife's appears in 63). A
gate on a never-written dimension is a guaranteed ineligibility, so S1-S3 wire the *other* halves — `Stamina` as an
interest term (`+ 10 · (1 − stamina/100)`), `EjaculationIntensity` as the recorded `volume` arg, `Recovery` in the
refractory predicate that only evaluates *after* a his-finish exists (where `since` is finite) — and S4 adds the
first "his state" writes (a beat that writes `add(agent(other).affect.arousal, 15)`), which arms the readiness
threshold. This is the one place the plan deliberately delays a piece of decision 3.

**`EjaculationIntensity` is not a gate on *whether*** — it is a property of the event (recorded as `volume`, a
decimal, §B.2) and the one attribute that gates a *location*: a `Light` finish (10) cannot reach a face from a
distance, so facial variants require `agent(other).sex.ejaculationIntensity >= 30` (below average and up). That is
the only place the legacy location table gains a precondition it never had.

### A.5 Her side: oversensitivity is hers and is what makes her stop

`Sensitivity` and `OrgasmicCapacity` decide her finish; `oversensitivity` is the state that **ends her
participation** and is what makes the asymmetry real (his refractory falls with her attention; hers rises with her
orgasms).

**Intent formula:** `oversensitivity ≈ (sensitivity / 100) × (35 + 25 × orgasmsThisScene)`, clamped 0-100.

**Implementation constraint:** a CEL *effect* is a static string — it cannot compute `sensitivity × count`. The
engine therefore gets the derivation as **a small ladder of her-finish variants whose preconditions encode the
inputs** (the same technique the escalation ladder uses for "how far up we are": the count is in the precondition,
the write is a constant).

| her finish | gate | write |
|---|---|---|
| first (`scene.finishCount == 0`) | `agent(wife).sex.sensitivity >= 70` | `set(agent(wife).affect.oversensitivity, 60)` |
| first | `45 <= sensitivity <= 69` | `set(…, 45)` |
| first | `sensitivity <= 44` | `set(…, 30)` |
| subsequent (`scene.finishCount >= 1`) | `sensitivity >= 70` | `add(…, 30)` |
| subsequent | `45..69` | `add(…, 25)` |
| subsequent | `<= 44` | `add(…, 18)` |

The gate is the **scene** counter, not the session count (decision 9): a second night's first finish is a first finish.
The counter is reset by the engine on `scene-open` (§A.1), so no content writer resets it and no "rounds" object exists.

A first her-finish additionally requires `agent(wife).sex.orgasmicCapacity >= 20`, otherwise an *Anorgasmic*
character (5) could be written to climax — a content lie the engine can prevent.

**What it changes (this is the "what makes her stop"):** every her-finish and every penetrative variant carries
`agent(wife).affect.oversensitivity <= 55`; oral-on-her `<= 75`; manual-on-her `<= 80`. Above 55 the only intimate
beats still eligible are the gentler ones; above 70 three beats become available and their `interest` **rises** with
the value, so the scene turns toward them:

| beat (S4) | eligibility | interest |
|---|---|---|
| `aftermath.hold` | `agent(wife).affect.oversensitivity >= 60` | `10 + 0.4 · oversensitivity` |
| `act.change.gentle` | `>= 60` and a manual family code exists | `8 + 0.3 · oversensitivity` |
| `scene.stop` | `>= 75` or `boundary-asserted` | `20 + 0.4 · oversensitivity` |

**Decay:** `drift.affect.oversensitivity`, `perHour: add(agent(self).affect.oversensitivity, -720)` — the applier
scales a per-hour effect linearly by elapsed hours (`DriftApplier.cs:198-221`), so −720/hour is −12 per story
minute and a 60 clears in five minutes ("give her a minute"), while a second orgasm inside those five minutes is
gated out. The asymmetry is the point: **her oversensitivity rises per orgasm, so a second finish in the same scene
is harder for her and easier for him** — the opposite of a symmetric rounds model.

### A.6 What the matrix contributes, and when it is consulted

The legacy matrix contributes four things and nothing else. Each is consulted at a different moment, and none of
them is a new engine mechanism (`FIT` §2.7: the closest precedent is the `ladder.*` family — `preconditions` +
`interest` + the weighted draw).

| Legacy field | Contributes | Consulted at | Mechanism |
|---|---|---|---|
| `EscalationTier` / the live 3 rows (Low/Medium/High, all three band columns equal to the tier) | the **register** — how the finish is delivered and what it may contain | **selection** (`intensityBand` + band predicates) and **contract** (`mustInclude`/`mustIncludeByRung`) | `Storylet.intensityBand`, `StoryletContract.MustIncludeByRung` |
| `PrimaryLocationsJson` / `SecondaryLocationsJson` | the **allowed location set**, first clause primary, second secondary | **contract** and **verification** | `mustInclude` (the finish names it), `mustNot` (the family's forbidden locations) |
| `WifeReceptivity` | the **receptivity label** on the fact and the behaviour clause | **effect** (the fact arg) + **contract** | `finish.receptivity` Text arg + clause |
| `HisControl` | the **control label** + the example dialogue | **effect** + **contract** | `finish.control` Text arg; `mustIncludeByRung` |
| `TransitionAction` (7) | the **repositioning beat** when the current position does not permit the location | **plan**: a `reposition.*` beat (S2) or a clause (S1) | `contract.mustInclude`, and S2's `position-change` fact |
| `FacialTypes` (6) | the visible face at the moment | **effect** (`finish.face`) + **contract cues** | Text arg + `mustIncludeByRung` |
| `ExcludedLocationsJson` | **nothing** — empty in all 81 legacy rows (D8) | — | the exclusions must be **authored** into `mustNot` (§C.3) |

**When it is consulted, in the order the engine runs:** (1) selection — register bands, family depth, attribute
gates, willing gate, refractory, cooldown; (2) contract — location set, transition action, facial cues, behaviour
clause, witness clause; (3) verification — the finish happened and nothing forbidden is on the page; (4)
extraction — confirm the planned finish; (5) aftermath and arcs — the fact's args are the record
(`DirectorPanelView` shows them with no code change, `DirectorPanelView.cs:244-252`).

### A.7 The willing gate — the one decision the whole adoption hangs on

`FIT` §6.2 states the structural conflict exactly: the matrix makes the **most commanding finish most likely
exactly when her self-respect is lowest**, which is precisely the state in which the ladder's own willingness gate
is most likely to have refused the escalation. The operator's decision resolves it by making the **engine's
boundary/pressure state** the arbiter, not the legacy bands. This section is that gate, in full.

**The engine already has the refusal machinery** and the finish family reuses it rather than inventing a second:

* the ladder's resistance, one expression, two constants:
  `resistance = ((boundaryFirmness/100 + conscience/100)/2)`, fully open at 0.40, **ineligible at or above 0.80**
  (`LadderConverter.cs:271-313`) — "a refusal has to be a refusal: at or above the high value the rung is
  INELIGIBLE, not merely less likely";
* `boundary-asserted` — the honoured refusal ("refuses an act, names what they will not do, and the other party
  accepts it"); `advance-refused` — a refused advance;
* hard `BoundaryRule`s, applied at selection, verification and extraction (`ARCHITECTURE-V2.md:733-741`).

**The base gate (every finish, all registers, S1 onward):**

```
# willing-base — prefix of every finish precondition
present(wife) and present(other) and together(wife, other)
and clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100
                 + agent(wife).disposition.conscience / 100) / 2) - 0.40) / (0.80 - 0.40), 0, 1) > 0
and not exists(fact('boundary-asserted', {a: wife, b: other}))
and not exists(fact('advance-refused', {a: wife, b: other}))
```

**The coercive-cell gate** — read by *every* cell whose content is "Commands / Enduring / no agency / Holds in
Place / Pushes Down", i.e. the legacy High row and generation-2 rows 9, 25, 26, 27:

```
# willing-cell — ADDED to the base gate for the commands/* cells only
and agent(wife).disposition.selfRegard >= 40          # she is not degraded into it: the engine REVERSES the legacy axis
and agent(wife).affect.arousal >= 60                  # she wants it now
and agent(wife).affect.thrill >= 45                   # it is charged, not endured
```

**What this means per legacy cell, in the operator's terms — "a low-resistance wife may be in that state, a
resistant one cannot":**

| Legacy cell | Available when | Unavailable when (and *how* unavailable) |
|---|---|---|
| `Commands`, "He commands, she has no say", `Holds in Place`, `Pushes Down` (High row) | base gate **and** `selfRegard >= 40` **and** `arousal >= 60` **and** `thrill >= 45` | resistance ≥ 0.80 → precondition false → **ineligible**; or `boundary-asserted` in the session → **ineligible**; or self-regard destroyed → **ineligible**, and the register falls to `Leads` (a different storylet) |
| `Enduring` ("She has no say and does not expect one") | **never selected in v1** — see below | the variant that would carry it is gated out by construction |
| `CumDodging` ("she instinctively angles away, though she doesn't refuse outright") | **only** the withdrawal cell: `resistance >= 0.40`, `place = 'Pull-out'`, `selfRegard >= 40`, no `boundary-asserted` | any variant where something lands on her → **ineligible** |
| `Tolerating`, `Reluctant` | base gate; low register only | resistance ≥ 0.80 → ineligible |

`Enduring` and `CumDodging` are **kept in the vocabulary as data** (wholesale adoption) and reachable only through
the narrow readings above; `Enduring` is not reachable at all in v1 and that is deliberate: its narrative cue is
"she has no say and does not expect one", which is incompatible with a gate that requires her to be aroused,
thrilled and self-possessed. Shipping it needs an explicit operator boundary exemption, recorded as such — not a
selector tweak. `CumDodging` is reachable only where **nothing is done to her** (he withdraws), which is the one
non-violating reading of the row and keeps it live without an exemption.

**How content expresses the gate** (the two halves, both content):

1. **The precondition** (above) is copied verbatim into the coercive-cell storylets. It is the *only* thing that
   decides availability; the bands never do.
2. **The contract clause** is the legacy sentence **verbatim** (`"He commands, she has no say."`,
   `"She has no say and does not expect one."`) *plus* a leading clause that tells the writer what the state
   already knows: *"She has chosen this — the beat is a power exchange she is inside, not something done to her.
   Show her wanting it: arousal, thrill, and her own yes in the room."* The legacy text is the register; the
   precondition is the consent.

**And the hard rules still win.** A `BoundaryRule` hit rejects at selection/verification regardless of the gate, and
no finish variant may declare itself exempt from one. The gate is *additional*, never permissive.

**Residual risk, stated plainly:** the phrase "she has no say" will still be written about a woman who, by
construction, chose. Some readers will read the page as a violation no matter what the state says. That is a
product decision the operator made (adopt verbatim); this design makes it *coherent* and *auditable* (the panel
shows which gate failed) but it cannot make it *unambiguous*. Recorded in §G.1.

---

## B. State additions

### B.1 Dimensions (exact)

All are `Owner: Agent`, `Type: Number`, `Min 0`, `Max 100`, `Precision 2`, `Overflow Clamp` — the S2 defaults
(`DimensionRegistry.ResolveNumericSpec`, `DimensionRegistry.cs:74-88`) — and each needs a `DimensionDefinition`
payload **and** a line in `DimensionRegistry.AgentDims` (code, the source of truth for CEL paths: an entry not in
that set fails V-001, `DimensionRegistry.cs:17-29`).

| Exact path | owner | range | writableBy | Seeded from | Read by |
|---|---|---|---|---|---|
| `agent.sex.stamina` | Agent | 0-100 | `["Genesis"]` | `Stamina` level table (§B.5) | time-to-climax term (§A.4); interest |
| `agent.sex.recovery` | Agent | 0-100 | `["Genesis"]` | `Recovery` table | refractory duration (§A.4) |
| `agent.sex.ejaculationIntensity` | Agent | 0-100 | `["Genesis"]` | `EjaculationIntensity` table | facial-location gate; the `volume` arg |
| `agent.sex.sensitivity` | Agent | 0-100 | `["Genesis"]` | `Sensitivity` table | her oversensitivity writes (§A.5) |
| `agent.sex.lubrication` | Agent | 0-100 | `["Genesis"]` | `Lubrication` table | v1 prose only; reserved for comfort/roughness gates |
| `agent.sex.orgasmicCapacity` | Agent | 0-100 | `["Genesis"]` | `OrgasmicCapacity` table | first her-finish gate (`>= 20`) |
| `agent.affect.oversensitivity` | Agent | 0-100 | `["Genesis","Effect","Drift"]` | genesis writes **0** | her-finish / penetration gates; the stop beats (§A.5) |

**`writableBy: ["Genesis"]` only for the six body attributes** is load-bearing: these are body properties, not
moods. If a future effect or drift could move one, the number would stop describing the string the writer reads
(§G.5). `oversensitivity` is the opposite — it is *only* ever written by effects and a drift.

**Why every cast agent must have all six** (a correction to `FIT` §4.3 option (a), forced by code): a
`StateCelView` read of a dimension the agent does not have **throws `DRAMA-CEL-003`** ("agent 'x' has no dimension
'y'", `StateCelView.cs:48-57`), and the selector does not catch a runtime error inside a precondition
(`StoryletSelector.cs:312-326`) — one candidate with a missing dimension can fail the step. So "seed nothing when
the attribute is blank" is unsafe; the projection must **always** write the six dimensions: the mapped level when
the string is authored, and **50 + provenance `attribute-default` + a journaled genesis warning** when it is blank.
"Blank is not average" is respected by recording *that* it was defaulted, not by hiding it (`PhysicalAttributes.cs:27`).

**Not added, deliberately:** `agent.sex.refractory` (duplicates `Recovery`), `agent.sex.endowmentLength`,
`agent.sex.endowmentGirth`, `agent.sex.vaginalTightness` (prose-only in the finish model; listed in `FIT` §4.3 as
optional and left out of S1-S4), a round object, and any "orgasms remaining" counter (forbidden by A-38/A-40).

#### B.1.1 The one scene counter — `scene.finishCount` (decision 10)

| Exact path | owner | range | writableBy | Seeded | Read by |
|---|---|---|---|---|---|
| `scene.finishCount` | Session | 0-100, precision 0 | **engine only** (`[]` for content) | 0 | first-vs-subsequent (§A.5), her-finish selection, the panel's finish line |

This is the **one global counter dimension** the scene boundary needs, and it is not an agent dimension: it is reset on
`scene-open`, incremented once per committed `finish`, and closed with the scene. Content may **read** it (it is a
reading, like `world.clock.*`), and may never `set`/`add` it — the only writer is the commit-stage boundary pass
(§A.1). A second counter per pair would be the rounds object A-38/A-40 forbid; the wife-centric model has one active
scene, so one counter is enough, and a group finish still adds to it once per finisher because it is per finish, not
per occasion (`climax-event` is what arcs count, §B.2).

It needs a `DimensionDefinition` payload and a line in `DimensionRegistry.Resolve` under the `scene` root (a new root
that is read-only to content, beside `world` and `session`); it does **not** go in `DimensionRegistry.AgentDims` because
it is not owned by an agent.

### B.2 Fact types (exact)

**`finish`** — the event. One type, both directions, several occurrences.

```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing",
 "args":[
  {"name":"a","type":"Agent","required":true},
  {"name":"b","type":"Agent","required":true},
  {"name":"place","type":"Text","required":true},
  {"name":"act","type":"Text","required":true},
  {"name":"control","type":"Text","required":false},
  {"name":"receptivity","type":"Text","required":false},
  {"name":"face","type":"Text","required":false},
  {"name":"swallow","type":"Text","required":false},
  {"name":"volume","type":"Number","required":false},
  {"name":"herRegister","type":"Text","required":false}],
 "effects":[],"influence":[],"milestoneCandidate":true,
 "extractionHint":"A character reaches orgasm and the prose shows it landing. a is the one who finishes, b is the partner. place is where it went (a finish-locations value). One finish per beat, not arousal without release, not a second time. Do not invite herRegister: the plan decides it."}
```

| Arg | Type | Req | Values | Meaning |
|---|---|---|---|---|
| `a` | Agent | ✔ | cast id | **the one who finishes** |
| `b` | Agent | ✔ | cast id | the partner (and the landing's recipient) |
| `place` | Text | ✔ | 16 legacy + 6 her-location keys (§C.1) | where it went; disjoint domains for his/hers |
| `act` | Text | ✔ | `clothed` \| `grinding` \| `manual` \| `oral` \| `penetrative` | the act family that produced it |
| `control` | Text | — | `Asks` \| `Leads` \| `Commands` | his control label (him-side facts) |
| `receptivity` | Text | — | 8 legacy keys | how she took it (him-side facts only; §G.8) |
| `face` | Text | — | `Open Mouth` \| `Eyes Closed` \| `Eyes Open` \| `Tongue Out` \| `Cringing Turn-away` \| `Smiling Acceptance` | the visible face (facial finishes) |
| `swallow` | Text | — | `yes` \| `no` | oral finishes only; **Text, never a boolean** (`CelEffects.cs:175-178`, `ExtractedFact.cs:339-365`) |
| `volume` | Number | — | `agent(other).sex.ejaculationIntensity` at commit | the body attribute recorded *on the event* |
| `herRegister` | Text | — | the 8 §C.5 keys | **hers only** — how she met her own climax; his facts never carry it, and it is a register, not a band |

Three reasons for the shape: (i) args are `string | decimal` only — a boolean is rejected by design at effect
commit and at extraction, which is why `swallow` is `Text`; (ii) the location and the act are required because they
are the two things aftermath, arcs and the analysers read; (iii) `volume` is a decimal expression evaluated at
commit (`fact('finish', {…, volume: agent(other).sex.ejaculationIntensity})` — object-literal values are evaluated,
`CelEffects.cs:159-192`), so the fact carries *what the body was* at that moment, which is exactly "attributes
wired" in the smallest possible way. A fourth: `herRegister` is the decision-5 label, optional because one FactType
serves both directions and his facts must not carry a her-side register.

**Channel: `Public`.** A finish is an observable event; `Public` means the agents present perceive it and get a
belief, which is what a watching husband or a discovery arc needs (`ARCHITECTURE-V2.md:549-555`). Note the
inconsistency this exposes: `intimacy-step` is written `channel: 'Private'` by every ladder rung. The finish being
Public is deliberate and is recorded as a difference, not an oversight.

**`first-finish`** — the milestone (S2). `{a, b}` Agents, **`a` is always the wife**, `b` the man;
`category: LoadBearing`, `observability: Interpretive`, `outcomeClass: Commitment`, `milestoneCandidate: true`,
`effects: []`. `Interpretive` is deliberate: the milestone is engine-authored by a follow-up beat, and a prose guess
must not open the escalation door or reject a step (`ARCHITECTURE-V2.md:614-621`).

**`position-change`** (S2). `Texture`, `Observable`, `outcomeClass: Presence`, args `a`(Agent), `b`(Agent),
`to`(Text ∈ the 7 transition actions' target positions). Written by a `reposition.*` beat; read by finish variants
that need a position the act did not establish. `Presence` with no `presenceEffect` mirrors `scene-beat`
(`content/drama/FactType/scene-beat.md`).

**`encounter-sated`** (S4, optional). `LoadBearing`, `Interpretive`, `Commitment`, `{a, b}`, `effects: []`.
**Analytics/aftermath only — never a gate** (§A.1).

**`scene-open` / `scene-close`** (S1, decision 10). The derived scene boundary, written by the **engine only** — never by
a storylet and never by extraction. Both are `Texture`, `Observable`, `outcomeClass: Presence`, `effects: []`, with
`{a: Agent, b: Agent}` (the pair whose run it is). `scene-close` adds `reason: Text` ∈ `gap` | `separation` |
`night-end`. `Presence` with no `presenceEffect` mirrors `scene-beat` (`content/drama/FactType/scene-beat.md`), so the
boundary records presence continuity without moving anyone. Channel `Private`: the boundary is bookkeeping, not an event
a character perceives. Arc predicates and content may read them; no content may write them.

**`climax-event`** (S1, decision 6). The **occasion** fact for a group finish, written by the **engine** once per
committed step that contains one or more `finish` facts. `LoadBearing`, `Observable`, `outcomeClass: Crossing`, args:

```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing",
 "args":[
  {"name":"a","type":"Agent","required":true},
  {"name":"b","type":"Agent","required":true},
  {"name":"c","type":"Agent","required":false},
  {"name":"finishes","type":"Number","required":true}],
 "effects":[],"influence":[],"milestoneCandidate":true,
 "extractionHint":"Never extracted. The engine writes one climax-event for an occasion in which one or more finish facts commit."}
```

`a` is **the wife when she is a participant** (so `count(fact('climax-event', {a: wife}))` is her occasion count), `b`
and optional `c` are the men; `finishes` is how many per-finisher `finish` facts the occasion contains. Three Agent args
cover the MFM shape the design names; a fourth participant would be another optional Agent arg, not a second fact type.
Arcs count `climax-event`, never the sum of `finish` facts (§E.1), which is what makes a group occasion count once.

### B.3 Reused state (nothing new is invented that already exists)

| Need | Existing state | Evidence |
|---|---|---|
| Desire band | `agent.sex.libido` (the ratified legacy `Desire` mapping) | `EventTypeConverter.cs:24-32` |
| Self-respect band | `agent.disposition.selfRegard` (writes: `cum-on-face −2`, `degraded −4`, `boundary-asserted +3`) | same |
| His dominance band | `agent(other).disposition.assertiveness` (a property *of that man*; **write** `dyad.power` from the finish, don't gate on it) | same; `FIT` §2.1 |
| Willingness | `agent(wife).disposition.boundaryFirmness`, `agent(wife).disposition.conscience` (the ladder's resistance) | `LadderConverter.cs:277-313` |
| Heat | `agent(wife).affect.arousal`, `location(wife).privacy` | ladder interest |
| Willingness positive signal | `agent(wife).affect.thrill` | registry dim, `DimensionRegistry.cs:27` |
| Refusal facts | `boundary-asserted`, `advance-refused`, `near-discovery` | fact type catalog |
| His state | `agent(other).affect.arousal` (exists on every agent; **never written** — content gap, §A.4) | verified 0 storylet hits |
| Multiplicity | `scene.finishCount` (per scene, §A.1/§B.1.1), `count(fact('finish', {a: …}))` (per session), `since(fact('finish', {a: …}), none: 9999)` (time) | `CelFunctions.Count/Since`; the engine's boundary pass |
| Group occasions | `count(fact('climax-event', {a: wife}))`, `{a, b}` for a pair (§B.2) | engine-written occasion fact |
| Scene location + privacy | `StepPlan.SceneLocationId`, `location(x).privacy`, `relocation: "private"` | `ARCHITECTURE-V2.md:664-731`; 31 ladder entries |
| Retry/repair surfaces | `DirectorPanelView`, journal, replay | §D.5 |

### B.4 Drift rules

| Exact id | owner | `applies` | `perHour` |
|---|---|---|---|
| `drift.affect.oversensitivity` | Agent | `agent(self).affect.oversensitivity > 0` | `add(agent(self).affect.oversensitivity, -720)` (−12/story-minute) |

No drift rule for the six attributes (they are body properties, Genesis-only). No drift for refractory (derived).
`agent.affect.arousal` already drifts (`drift.affect.arousal`, `-2`/hour once nothing sustains it), which is what
makes the second-wind window real.

### B.5 The attribute → number mappings (all six scales, in full)

Rules that apply to every table: **the order is the authored order** (the catalog arrays are ordered most→least);
the number is **rank-preserving, not linear** (the gaps encode how much each step means); the **string stays in the
prompt verbatim** (`DramaScenePromptBuilder.cs:485-503` renders all nine), so prose and number cannot disagree about
what was authored; and the tables live in **one place** (`PhysicalAttributesMapping`, §B.5.7).

#### B.5.1 Stamina → `agent.sex.stamina` (7 levels; high = long time-to-climax)

| Level (verbatim) | number |
|---|---:|
| Tireless — can go for hours | 100 |
| Exceptional — lasts a very long time | 85 |
| Good — well above average endurance | 70 |
| Average — typical duration | 50 |
| Below average — finishes fairly quickly | 35 |
| Quick — rarely lasts long | 20 |
| Premature — almost no control | 5 |

#### B.5.2 Recovery → `agent.sex.recovery` (6 levels; high = fast recovery = short refractory)

| Level | number |
|---|---:|
| Near-instant — ready again almost immediately | 100 |
| Rapid — recovers in minutes | 85 |
| Fast — well above average | 70 |
| Average — typical recovery | 50 |
| Slow — takes a while | 25 |
| Very slow — needs significant time | 5 |

#### B.5.3 EjaculationIntensity → `agent.sex.ejaculationIntensity` (6 levels; high = copious)

| Level | number |
|---|---:|
| Massive — forceful and copious | 100 |
| Heavy — noticeably large volume | 80 |
| Above average | 65 |
| Average | 45 |
| Below average | 30 |
| Light — minimal volume | 10 |

#### B.5.4 Sensitivity → `agent.sex.sensitivity` (6 levels; high = exquisitely sensitive)

| Level | number |
|---|---:|
| Exquisitely sensitive — reacts to the slightest touch | 100 |
| Highly sensitive | 85 |
| Above average sensitivity | 65 |
| Average sensitivity | 50 |
| Below average sensitivity | 30 |
| Low sensitivity | 10 |

#### B.5.5 Lubrication → `agent.sex.lubrication` (6 levels; high = wet easily)

| Level | number |
|---|---:|
| Exceptionally wet — soaks through instantly | 100 |
| Very wet — gets soaked quickly | 85 |
| Easily aroused to wetness | 70 |
| Average | 50 |
| Needs warming up | 30 |
| Slow to lubricate | 10 |

#### B.5.6 OrgasmicCapacity → `agent.sex.orgasmicCapacity` (7 levels; high = easily and repeatedly orgasmic)

| Level | number |
|---|---:|
| Multi-orgasmic and easily triggered | 100 |
| Easily orgasmic | 85 |
| Above average — reliably reaches climax | 70 |
| Average | 50 |
| Needs significant effort | 30 |
| Rarely orgasms | 15 |
| Anorgasmic | 5 |

*(Source for every level string: `PhysicalAttributesCatalog.cs:511-609`; the fields are `PhysicalAttributes.cs:130-150`
and are carried on `CharacterDefinition.cs:64-70`.)*

#### B.5.7 Where the mapping lives, and its contract

* One type, `PhysicalAttributesMapping`, in `DreamGenClone.Domain/Templates/` (next to the catalog it maps): one
  `IReadOnlyList<(string Level, decimal Value)>` per scale, plus `decimal Map(scale, string? level)`.
* `Map` returns the table value for an authored level, and **50 + a flag** for blank/unknown; the caller
  (`GenesisDraftBuilder`) writes provenance `GenesisSource.Genesis` with a `attribute-default` source reference and
  emits a genesis warning naming the character and the field.
* **No second copy anywhere.** The finish storylets never test a level string; they test the number. A content-side
  string test (e.g. `… == 'Rapid — recovers in minutes'`) is a validator warning in S1 and an error in S3.
* `writableBy: ["Genesis"]` on the six dimensions makes an accidental effect fail validation instead of silently
  desynchronising the prompt from the state.
* Re-authoring a character after genesis does **not** move the session's seeded numbers (state is immutable
  history); the editor must warn (§G.5).

### B.6 The band partition — one definition, one place, one mapping rule

**SETTLED (decision 2).** `≤ 33 / 34–66 / ≥ 67`, one constant, generated into CEL, band identity by name/ordinal only,
and the generator refuses a fourth partition. The rest of this section is the argument for that shape and the contract
the generator enforces.

The finish registers need bands (the legacy matrix is a band table), and the engine has none: `DimensionDefinition`
has no bands field (`DimensionDefinition.cs:7-20`), `DIMENSION-BANDS.md` is an explicit proposal whose §9.4 says
"nothing in the engine may branch on a band index", and there is no CEL `band(...)` function. So the partition is
**content-and-code, defined once**:

```
low:   <dim> <= 33
mid:   <dim> >= 34 and <dim> <= 66
high:  <dim> >= 67
```

**Why this partition and not another:** it is the only one of the four in the repo that tiles 0-100 with no gaps and
no overlaps, and it is the legacy code's own numeric definition of the three names
(`FinishingMoveBandMatcher.TryMatchNamedBand`, `<34 / 34-66 / ≥67`). The three legacy partitions (matrix
`0-49/50-74/75-100`, vocabulary columns `0-29/30-59/60-100`, the operator frame `10-30/35-65/70-90`) are the same
three **names** in three encodings, so the adoption maps by **name**, not by number:

| Source | Its low | Its mid | Its high | Maps to |
|---|---|---|---|---|
| matrix (gen 1-3) | `0-49` / `Low` | `50-74` / `Medium` | `75-100` / `High` | low / mid / high |
| vocabulary columns | `0-29` | `30-59` | `60-100` | low / mid / high |
| code matcher | `<34` | `34-66` | `≥67` | low / mid / high — **the engine's encoding** |
| operator frame | `10-30` | `35-65` | `70-90` | low / mid / high, **as a five-band reading**; its 30-35 and 65-70 gaps are not content predicates |

**Mapping rule (the straddle answer):** *band identity is the band's ordinal in its own generation (1st/2nd/3rd =
Low/Mid/High), never an absolute number.* Under that rule **no legacy row straddles** — each row's band string is a
name in disguise. The only genuinely straddling artifact is the operator frame, and it is resolved by declaring it a
**five-band reading** (cold / low / mid / high / saturated): the engine must have an answer for 5 and for 95, the
operator frame does not, so it cannot be the eligibility partition. A **new** hand-authored band predicate that uses
an absolute number (e.g. `>= 50`) is refused by the generator with an error, because it would re-introduce a fourth
partition — the failure mode the lead named as the most likely silent mismatch.

**Where it lives (one place, read by content and code):**

1. **`FinishBands`** — three `const` decimal edges in the generator (`Infrastructure/.../Migration/`), next to the
   `LadderConverter`'s willingness constants and for the same reason: "one expression, so the gate and the weight
   cannot drift apart" (`LadderConverter.cs:277-281`).
2. **The generated storylets** carry the *expanded* comparisons (`<= 33`, `>= 34 and <= 66`, `>= 67`), so no author
   ever hand-writes 24 comparisons and no second interpretation exists. The generator is the only writer.
3. **`Vocabulary finish-bands`** documents the three edges in prose for the editors — a reading, never a rule.
4. **One unit test binds 1, 2 and 3**: the vocabulary's documented edges must equal `FinishBands`, and every
   generated predicate must contain the expansion of exactly one band.

Changing an edge is therefore a one-line change plus a pack bump, and it is a **one-way decision**: adopted at S3,
it moves which content fires, and `DIMENSION-BANDS §9.3`'s warning ("a pack edit that moves a threshold silently
invalidates a band edge") applies — S3 adds a validator warning when a generated finish predicate's numbers are not
`FinishBands`' numbers.

---

## C. Content additions

### C.1 The finish vocabulary as content entries (kind decision)

**Kind: `Vocabulary`** — the existing kind, not a new kind and not a fact type. Precedent: it is the pack's home
for exactly this (`sexual-tags`, `attraction-tags`, `agenda-tags`, `arc-direction-lexicon`, `leak-lexicon` —
6 entries today, `content/drama/Vocabulary/`), it is validated by `PayloadSchemaValidator` as
`{listId, entries[{key,label,description}]}` (`:836-844`), and it is the natural home for prose assets the writer
reads. **No new catalog kind, no engine-side finish selector** (`FIT` §2.7).

**Eight lists:**

| listId | entries | Source | What each entry carries |
|---|---:|---|---|
| `finish-locations` | **16** | legacy `RPFinishLocations`, verbatim names as `key` | `Category` (Internal/External/Facial/OnBody/Withdrawal), `EscalationTier`, the legacy eligibility bands **re-cut** (§B.6), reachable-by act family (§C.3), and for the two aliases `alias-of: On Face`, for the two unreachable a `reachability: needs-act` note |
| `finish-her-locations` | **6** | **new authoring** (§C.5) | the act family that reaches it, the her-finish variant that writes it |
| `finish-her-registers` | **8** | **new authoring** (§C.5, decision 5) | the eight her-side climax registers, each with physical cues, narrative cue and the gate that selects it; a register, not a band |
| `finish-facial` | **6** | legacy `RPFinishFacialTypes` | the legacy physical cues, the narrative cue, the facial variant mapping |
| `finish-receptivity` | **8** | legacy `RPFinishReceptivityLevels` | description, physical cues, narrative cue, the cell's gate (§A.7) |
| `finish-control` | **3** | legacy `RPFinishHisControlLevels` | description + the example dialogue verbatim |
| `finish-transitions` | **7** | legacy `RPFinishTransitionActions` | `TransitionText` verbatim; the coercive-adjacent flag for `Holds in Place`/`Pushes Down` |
| `finish-bands` | **3** | this document, §B.6 | the one partition, as prose for the editors (a *reading*, never a rule) |

**Keys are the legacy names verbatim** (`"In Mouth Swallow"`, `"Facial Open Mouth"`, `"CumDodging"`), not
kebab-cased: the operator's decision is wholesale adoption, and a `finish.place` value that reads exactly like the
legacy row is what makes the journal, the panel and the legacy tables grep-compatible. The validator only requires
a non-empty key (`PayloadSchemaValidator.cs:838-844`); the cost is that nothing prevents a typo, which is why S3
adds the optional `enum: '<listId>'` on `FactArg` (§D.3) and S1 ships a test asserting the 22 `place` values are the
union of the two lists and **disjoint** (his 16 and her 6 share no key).

**Why `WifeReceptivity` is a fact arg and not a dimension** (the lead's constraint, and the reason is not
aesthetic): (i) the engine already has `agent.disposition.receptivity` — how open she is to an approach *at all*
(presets give `wife.reserved` 0-15, `om.dominant` 55-75), so a second "receptivity" dimension is a permanent
ambiguity in every prompt and editor; (ii) the 8 levels are **not a scalar** — `CumDodging` is avoidance at *high*
self-respect and `Enduring` dissociation at *low* self-respect, orthogonal to the Begging→Tolerating axis, and a
dimension demands an order; (iii) every level's eligibility is a rectangle in the same (desire × self-respect)
plane the matrix already enumerates, so a level dimension would be a second source of truth for one fact; (iv) the
engine's precedent for an enumerated event label is a **Text arg** (`intimacy-step.code`, `scene-beat.code`), and a
fact survives the event so aftermath beats can read `exists(fact('finish', {receptivity: 'CumDodging'}))`. If a
continuous read is ever needed, the honest addition is a *differently named* dimension
(`agent.affect.finishReceptivity`), never a reuse of `disposition.receptivity`.

The prose assets (`PhysicalCues`, `NarrativeCue`, `ExampleDialogue`, `TransitionText`) have no home on
`VocabularyEntry` (`{key,label,description}`, `Vocabulary.cs:3-9`). Decision for S1: **fold them into
`description` with a fixed `" | "` convention** (`"Category: Internal | Tier: Low | Cues: … | Narrative: …"`) rather
than extend the schema — cheapest, no editor change, and the writer reads one field. The structured alternative
(`cues`/`example` optional strings) is listed as a follow-up, not a S1 dependency.

### C.2 The finish family as storylets (one terminal edge per act family)

A storylet per **act family × register**, generated (never hand-authored past S1) exactly as the ladder is. The
four edges the brief requires, plus hers, plus the interrupted edge:

| Storylet (S1 bases) | act family | deepest act evidence (§C.3) | his/her | locations |
|---|---|---|---|---|
| `finish.grinding` | clothed/grinding (`1c`–`1g`, `4c`) | any of those codes | his | `On Stomach`, `On Thighs`, `On Pussy`, `Pull-out` |
| `finish.manual.him` | manual on him (`3a`, `3c`, `4a`, `4d`) | any of those | his | `On Tits`, `On Stomach`, `On Back`, `On Ass`, `On Pussy`, `On Thighs`, `On Face`, `Pearl Necklace`, `Pull-out` |
| `finish.manual.her` | manual on her (`3b`, `3c`, `4b`, `4c`, `4d`) | any of those | **hers** | `His Fingers`, `His Thigh`, `Her Own Hand` |
| `finish.oral.him` (S3) | oral on him (`5b`, `6b`, `7b`) | any of those | his | `In Mouth Swallow`, `In Mouth No Swallow`, `On Face`, `On Tits` |
| `finish.oral.her` (S3) | oral on her (`5a`, `6a`, `7a`) | any of those | **hers** | `His Mouth`, `On His Face` |
| `finish.penetrative` (S3) | penetrative (`8b`–`8g`) | any of those | his | `Creampie`, `Pull-out`, `On Pussy`, `On Back` |
| `finish.penetrative.her` (S3) | penetrative | any of `8b`–`8g` | **hers** | `Inside Her` |
| `finish.interrupted` (S2) | any family | the family's codes | — | **writes no `finish` fact**; writes `near-discovery`/`boundary-asserted`/`advance-refused` and hands the scene to the interruption |

`finish.interrupted` is the "plus interrupted" edge and it is deliberately **not** a finish: if it wrote a `finish`
fact, every count and every refractory would treat a non-event as an event. It exists so the family has a way to
end without one, and its `interest` rises when the interruption facts are already piling up.

S1 ships the first three; S3 multiplies each by three registers (`finish.manual.him.asks`, `.leads`, `.commands`,
…), for 18 register variants plus `finish.interrupted`.

**Her register and group finishes.** Every her variant writes `herRegister` from §C.5 — S1's bases write `Welcoming` or
`Yielding`, and S3 assigns the other six as the her families are split; no his variant ever carries it. A **group finish
is not a separate family**: each finisher's own variant writes its own `finish` fact, and the engine writes one shared
`climax-event` for the step (§B.2, decision 6), so a three-way beat commits two `finish` facts (one per man) and one
`climax-event`, and nothing counts the occasion twice.

**Shared family payload (every variant):**

```
tags:               ["finish", "agenda:intimacy"]
intensityBand:      low [1,2] | mid [3,4] | high [4,5]        # the register, from the live matrix rows
duration:           10-25                                       # shorter than a ladder beat: the edge, not the act
gap:                0-0
tempo:              tempo.steady
cooldown:           { "steps": 1, "scope": { "tag": "finish" } }  # a second finish is possible, not on the next beat
exclusivePair:      true                                        # the pair is the pair (added 2026-11-19)
location:           absent — the finish happens where the act is; the family does NOT relocate
roles:              wife + other, both render
```

The `cooldown` is a **tag scope** on `finish`, so after one finish every finish variant waits one step: that is
what makes "several finishes in a scene" possible without making them consecutive. (The ladder's own cooldown,
`{steps:1, scope:{tag:'ladder'}}`, verified in `ladder.4a`, is the precedent.)

**Interest (his variants)** — the pool-crowding lesson from the ladder (base 2 → 6, history 8 → 25,
`LadderConverter.cs:102-115`) applied in advance:

```
clamp(8
      + 18 * (agent(wife).affect.arousal / 100)
      + 8  * (location(wife).privacy / 100)
      + 10 * (agent(wife).sex.libido / 100)
      + 12 * clamp(since(fact('finish', {a: other}), none: 9999) / 45, 0, 1)
      + 10 * (1 - agent(other).sex.stamina / 100), 0, 80)
```

The `since` term is 0 immediately after a finish and 12 once 45 minutes have passed (or if there was none), so the
family is *quiet* right after a finish and *loud* again when the refractory window has elapsed. The stamina term
makes a premature man's finish permanently near the edge.

**Her variants** replace `{a: other}` with `{a: wife}`, drop the stamina term, and carry the oversensitivity
precondition (§A.5).

### C.3 "Available location depends on acts reached", expressed in CEL

The engine has no wildcard on fact args and no list membership over fact args (`CelFunctions` has
`has`/`overlap` for tag lists only), and the designed place is **authored by the storylet**, so the honest
statement is:

> **CEL decides which act families can finish, and which attributes permit which locations. The fine-grained
> location set is content (the variant's `mustInclude` + `mustNot`), because one storylet writes one place.**

`FIT` §2.5 expressed the family test as `exists(fact('intimacy-step', {code:'8b'}))` and justified it with the
chain ("reaching 8b implies every earlier rung"). **Under S2's state-based entry that implication is false**, so
every family test enumerates its own codes. The generated precondition is a disjunction — long, deterministic, and
correct under skipping:

```
# finish.manual.him — act evidence (S2 form; S1 uses the same list)
exists(fact('intimacy-step', {a: wife, b: other, code: '3a'}))
or exists(fact('intimacy-step', {a: wife, b: other, code: '3c'}))
or exists(fact('intimacy-step', {a: wife, b: other, code: '4a'}))
or exists(fact('intimacy-step', {a: wife, b: other, code: '4d'}))
```

**The per-location requirement table** — the CEL each location's variant must carry (this is the "available
location depends on acts reached" answer, one row per location; `∧` = and, `∨` = or):

| Location (16) | Act codes required by its variant | Extra gate |
|---|---|---|
| `Creampie` | `8b`∨`8c`∨`8d`∨`8e`∨`8f`∨`8g` | — |
| `In Ass` | **S3: a new anal act family** (authored, not legacy) | kept; `unreachable: needs-act` until S3 |
| `In Mouth Swallow` | `5b`∨`6b`∨`7b` | `swallow: 'yes'` |
| `In Mouth No Swallow` | `5b`∨`6b`∨`7b` | `swallow: 'no'` |
| `On Tits` | `3a`∨`4a`∨`4c`∨`5b`∨`6b`∨`7b`∨`8b`–`8g` | — |
| `On Stomach` | `4a`∨`4c`∨`4d`∨`8b`–`8g` | — |
| `On Back` | `4a`∨`4c`∨`8b`–`8g` | — |
| `On Ass` | `4a`∨`4c`∨`8b`–`8g` | — |
| `On Pussy` | `4a`∨`4c`∨`8b`–`8g` | — |
| `Pearl Necklace` | `3a`∨`4a`∨`4c`∨`5b`∨`6b`∨`7b` | `agent(other).sex.ejaculationIntensity >= 30` |
| `Facial Open Mouth` | `3a`∨`4a`∨`4c`∨`5b`∨`6b`∨`7b` | **alias** → (`On Face`, `face: 'Open Mouth'`); `ejaculationIntensity >= 30` |
| `Facial Eyes Closed` | `3a`∨`4a`∨`4c`∨`5b`∨`6b`∨`7b` | **alias** → (`On Face`, `face: 'Eyes Closed'`); `ejaculationIntensity >= 30` |
| `On Face` | `3a`∨`4a`∨`4c`∨`5b`∨`6b`∨`7b` | `ejaculationIntensity >= 30` |
| `In Mouth` *(live-matrix token, not a vocabulary row)* | maps to the swallow pair | resolved as (`In Mouth Swallow`∨`In Mouth No Swallow`) + `swallow` arg |
| `On Thighs` | `1c`–`1g`∨`4a`∨`4c`∨`4d`∨`8b`–`8g` | — |
| `On Feet` | **S3: a new foot act** (authored) | kept; `unreachable: needs-act` until S3 |
| `Pull-out` | `4a`∨`4c`∨`5b`∨`6b`∨`7b`∨`8b`–`8g` | — |

**`In Ass` and `On Feet` are authored in, not left dead** (decision 7). S3 adds an **anal act family** and a **foot act**
to the ladder (content, generated like the other rungs), so the two rows stop being unreachable in the same stage that
turns the register matrix on; until that ships they carry `reachability: needs-act` and no variant names them. The
location rows were never dropped — the vocabulary stays whole.

**The `In Mouth` resolution** (it appears in the **live** matrix rows and in no vocabulary row — `FIT` D3): `In Mouth`
is **not added** as a 17th location. It is the *swallow pair*: selection maps it to `In Mouth Swallow`, and the
swallow distinction becomes the `swallow` arg. A 17th row would have made the vocabulary 17 and the live rows
referring to a non-existent 18th thing.

**The facial re-cut** (2 of the 6 are also location tokens — `FIT` D5): the **location** vocabulary keeps `On Face`
(a target); the **facial** vocabulary keeps `Open Mouth`/`Eyes Closed`/`Eyes Open`/`Tongue Out`/`Cringing Turn-away`/
`Smiling Acceptance` (a state). `Facial Open Mouth` and `Facial Eyes Closed` stay in the 16 verbatim, marked
`alias-of: On Face`, and their selection emits `(place: 'On Face', face: 'Open Mouth'|'Eyes Closed')`. Nothing is
dropped; the *canonical* count is 14 locations + 2 aliases, and the legacy rows mean exactly what they said:
"facial, mouth open" = "on her face, mouth open".

### C.4 The matrix rows as content entries with band predicates

**Three registers, from the three live rows** (generation 3, where all three band columns equal `EscalationTier` —
`FIT` §1.6). Each register is a storylet variant, and the whole row is its payload:

| Register (live row) | `intensityBand` | Band predicates (all three axes) | Receptivity | Control | Transition | Locations (primary → secondary) |
|---|---|---|---|---|---|---|
| **Low** ("Enthusiastic, she welcomes the finish.") | `[1,2]` | `libido` low, `selfRegard` low, `assertiveness` low | `Enthusiastic` / `Eager` | `Asks` | `Guides with Hands` | `Creampie, On Pussy, On Stomach` → `On Tits, On Back` |
| **Medium** ("Willing and cooperative.") | `[3,4]` | `libido` mid, `selfRegard` mid, `assertiveness` mid | `Accepting` / `Tolerating` | `Leads` | `Pulls Close` / `Verbal Command` | `In Mouth, Facial Open Mouth, On Tits, On Face` → `Creampie, On Ass, On Back` |
| **High** ("He commands, she has no say.") | `[4,5]` | `libido` high, `selfRegard` **≥ 40 (the gate, not a band)**, `assertiveness` high | `Enduring` *(unreachable, §A.7)* / `CumDodging` *(withdrawal only)* | `Commands` | `Holds in Place` / `Pushes Down` | `Facial Open Mouth, In Mouth, In Ass, On Face` → `Creampie, On Ass` |

**What "the rows as authored" means after the adoption:** the row's *content* (locations, receptivity, control,
transition, behaviour clause) is preserved verbatim; the row's *three band columns* are re-expressed as thresholds
(§B.6) because the engine has no bands (`DimensionDefinition` has no bands field; "nothing in the engine may branch
on a band index", `DIMENSION-BANDS.md:3,142-238,782-799`); and its `SelfRespectBand: High + Enduring` pairing is
**replaced** by the willing cell's `selfRegard >= 40` gate — the one place the adoption deliberately does not
follow the data, for the reason §A.7 states.

**Register selection is not a second selector.** Three variants of one family are three eligible candidates; the
draw picks one, exactly as it picks one ladder rung. The bands only decide *which can be candidates*. If two are
eligible at rung 4 (mid `[3,4]` and high `[4,5]`), the band predicates usually disambiguate; if they do not, the
draw does — which is the same behaviour as two adjacent ladder rungs both being eligible.

**The band edges, one place (§B.6), expanded by the generator, never hand-written:**

```
low:   agent(wife).<dim> <= 33
mid:   agent(wife).<dim> >= 34 and agent(wife).<dim> <= 66
high:  agent(wife).<dim> >= 67
```

### C.5 Her finish vocabulary — new authoring, stated as such

All 16 legacy locations are **his** ejaculation targets; her orgasm appears in the legacy data only as hints inside
the ladder (`7a` "pressing harder through her climax", `8g` "continuing through her orgasm — not stopping"). There
is **no female-finish vocabulary at all** (`FIT` §6.1). Fourteen entries are therefore authored from nothing: six
**locations** and eight **registers** (decision 5). They are two different axes — *where it happened* and *how she met
it* — and a her-finish fact carries one of each.

**The six locations** (the existing list, unchanged):

| `finish-her-locations` key | Act family that reaches it (CEL) | Written by | What the writer is told to show |
|---|---|---|---|
| `His Fingers` | `3b`∨`3c`∨`4b`∨`4d` | `finish.manual.her.*` | his hand working her, her body answering it |
| `Her Own Hand` | `4d` | `finish.manual.her.*` | her own hand, and what she does with it |
| `His Thigh` | `4c` (bare grinding) | `finish.grinding.her.*` | her riding his thigh to it |
| `His Mouth` | `5a`∨`6a`∨`7a` | `finish.oral.her.*` | his mouth on her, and her hips |
| `On His Face` | `6a`∨`7a` | `finish.oral.her.*` | her above him, and what that costs her |
| `Inside Her` | `8b`–`8g` | `finish.penetrative.her.*` | her coming around him, and what he does then |

Design rules for this list: (i) every key names **whose body did it** (not a body part of hers), so it cannot
collide with the 16 and cannot be mistaken for his finish; (ii) every entry must be reachable by an existing act
family or it is not authored — this is the opposite of the legacy `In Ass`/`On Feet` situation and is deliberate;
(iii) her variants carry `place` from this list and **never** `receptivity` (that axis is "how she takes his
finish"), which is why the arg is optional (§G.8).

**The eight her registers** (decision 5, new authoring). `finish-her-registers` is a `Vocabulary` list, and every
her-side `finish` fact carries `herRegister` (`Text`, optional on the shared type, written by every her variant and by
no his variant, §B.2). The keys are verbatim:

| `finish-her-registers` key | What it is — the moment she is in | Physical cues | Narrative cue |
|---|---|---|---|
| `Surprised` | it takes her before she has decided to let it | eyes fly wide, breath catches, hands grab at him; a laugh or a startled sound | it arrives early and she has no time to arrange her face |
| `Fighting` | she fights the **crest**, not him — holding it back and losing | jaw set, hands braced, breath held, hips still, then the break | she tries to keep it and it takes her anyway |
| `Yielding` | she stops holding and lets it through | breath out, body softens, eyes close, hands open | she gives up the last of the control and it is a relief |
| `Welcoming` | she opens to it and meets it | hips rise, arms open, a free low sound | she is not just receiving it; she is in it |
| `Demanding` | she takes what she wants and says so | hands pull, voice sharp, hips driving, eyes on his | she asks for more and means it |
| `Blind` | there is no room left for the room | eyes unfocused or turned up, no name, no language, hands clawing | nothing exists but the crest |
| `Undone` | it leaves her in pieces | shaking, tears, cannot speak, holding on, flinching at touch | afterwards she is not put back together yet |
| `Unable to Come Down` | the aftershocks will not stop | waves through her, oversensitive, curling away then clinging | it keeps breaking over her after the first one |

**Rules, and why this is the same shape as the legacy eight but not a copy of it.** The legacy table gives each level a
name, an `EscalationTier`, an eligible (desire × self-respect) rectangle, physical cues and a narrative cue — a *label
for a cell*, not a scalar (`CumDodging` is avoidance at high self-respect; `Enduring` is dissociation at low). The her
registers keep the name/cues/narrative shape and replace the cell with the state reading that selects them (below). They
are not a scalar either: `Surprised`/`Fighting`/`Yielding`/`Welcoming`/`Demanding` are stances, while `Blind`/`Undone`/
`Unable to Come Down` are states, and there is no order between "she demanded it" and "it left her undone".

* **They are hers.** Every key names her agency or her experience, never his delivery; none collides with the eight
  legacy receptivity keys (`Begging`, `Enthusiastic`, `Eager`, `Accepting`, `Tolerating`, `Reluctant`, `CumDodging`,
  `Enduring`), which stay him-side (how she took *his* finish).
* **One per her event.** A her variant writes exactly one `herRegister`. S1's three base storylets write `Welcoming`
  (the default) or `Yielding` (higher arousal); S3 assigns `Surprised`, `Fighting`, `Demanding`, `Blind`, `Undone` and
  `Unable to Come Down` as the her families are split, each variant's selection reading below being the gate.
* **It is not a band and not a second intensity.** It does not replace §H's `type`/`intensity`/`tier`; it is the fourth,
  orthogonal description of the moment. A variant whose register test is an absolute number is a generator error in the
  §B.6 sense.
* **S3's selection readings** (authored, not a fixed partition; they are rectangles in the same state, and two may be
  eligible — the draw chooses, exactly as registers do in §C.4): `Surprised` high novelty / no her-finish yet;
  `Fighting` high `tension` and `thrill` with a second crest; `Yielding` mid arousal and high `oversensitivity`;
  `Welcoming` the default above the her-finish arousal floor; `Demanding` high `libido`/`need.novelty` with a
  self-regard floor; `Blind` high `arousal`/`thrill`; `Undone` high `oversensitivity` after the crest; `Unable to Come
  Down` the highest `oversensitivity` and a repeat crest. The exact numbers are authored in S3 against the §H formula,
  never hand-written into 24 contracts.

### C.6 Content that is *not* authored here

* **No new act is invented *here*** — but S3 *does* author the two the finish vocabulary needs: an **anal act family**
  and a **foot act**, so `In Ass` and `On Feet` become reachable in S3 (decision 7). Until that stage they stay marked
  `unreachable: needs-act` (§C.3). This is a ladder content change, generated like the other rungs, not part of S1.
* **No `In Mouth` location row** (§C.3).
* **No new tendency bundle.** `tendency.stag-vixen`, `tendency.threesome-exclusion`, `tendency.ntr-open-world`,
  `tendency.exhibitionism` already cover the door's content; a bundle can only weight tags, it cannot read a fact
  (`TendencyBundle` payload is `{tagWeights, recognizers}`), so the *door* must live in the theme storylets (§E.3).
* **No new arc recognizer** in S1-S4. `arc.sanctioned` and `arc.affair` gain a milestone (§E.2); "many partners"
  would need a new recognizer (≥2 basins + unnamed, V-005) and is not part of the finish adoption.

---

## D. Selection and verification

### D.1 How a finish beat wins selection, and how a finish is *reached* in a verification run

Eligibility is the selector's existing ladder: role binding → initiator intention → `preconditions` → hard
boundaries → hard limits → cooldowns (`StoryletSelector.cs:246-348`). A finish candidate therefore fails with a
named reason (`failed: preconditions`, `failed: presence:other`, `failed: cooldown`) that the Director panel shows.
Salience is `intentionStrength × interest × envelopeFit × tendencyBias` with the weighted draw on
`director.select` (`ARCHITECTURE-V2.md:501-508`).

**Reachability is the hard part** and must be stated, not assumed. `ESCALATION-EVIDENCE-2026-11-19.md` measured a
25-beat run reaching `1g` — stage 1, 7 of 32 rungs. A finish on the manual/oral/penetrative families needs stage 3+,
so **a default 25-beat run cannot reach one**. The recipe that can:

```
dotnet run --project DreamGenClone.SessionHarness -- drama-create \
  --source-db DreamGenClone.Web/data/dreamgenclone.dev.db \
  --out artifacts/review-sessions/finish-s1 --scenario "The Party" --seed 20261119 \
  --max-steps 60 \
  --wife-personality wife.uninhibited --wife-sexual-self sexself.high-libido \
  --wife-dimension affect.arousal=70 --wife-dimension disposition.boundaryFirmness=25 \
  --wife-dimension disposition.conscience=30
```

Why this works: `boundaryFirmness=25` and `conscience=30` put resistance at `(0.25 + 0.30)/2 = 0.275`, below the
gate's 0.40 floor, so the ladder's willingness weight is exactly 1; `arousal=70` makes its interest
`6 + 30·0.7·(privacy/100) + 25·min(count,3)` ≈ 50 once the ladder has relocated, against the routine agenda's
constant 7, so the ladder wins nearly every draw; the ladder relocates to the most private place (`privacy 90` in
The Party), which raises that interest further; and 60 steps buys the ~14-20 ladder beats the deeper families need
(the `{steps:1, tag:'ladder'}` cooldown halves the ladder's rate). The 25-beat version of the same command is the
**minimum** acceptance and its evidence is "the finish candidate is eligible in the panel", not "a finish occurred"
(§F S1). CI can run the same reachability proof headless (`headless`, A-44: plans are treated as rendered and
planned facts commit), which needs no provider key.

### D.2 What the contract must require

For every finish variant, in the four parts the operator named:

1. **The finish happens** — `mustInclude` names it explicitly and in plain words ("it ends, and where"), never a
   fade. The ladder's own rung-4/5 hints already include the sentence "The end of it - how it finishes, and what is
   said after" (`LadderConverter.cs:340-346`); the finish family owns that sentence instead of borrowing it.
2. **The location is one of the allowed set** — `mustInclude` names the primary location first and the secondary
   second ("inside her — or across her stomach if he pulls away"), and `mustNot` carries **one short clause per
   forbidden location** (never one long list: the deterministic check fires only when *every* content word of a
   clause is present, §D.3).
3. **Bystanders may watch** — the ladder's existing clause is the precedent and is reused verbatim: *"No other
   character touches either of them, joins in, or takes either part; others may be present and may watch or look
   away."* (`ladder.4a` contract). The finish family adds, for variants eligible at `privacy <= 40`, the positive
   half: *"Name who else is in the room and what they see."* For `privacy >= 60` the negative half alone is right.
4. **The transition instruction** — the legacy `TransitionInstruction`, identical in all 81 rows and already shaped
   like a directive: *"If current positioning does not allow the finish location, include an explicit repositioning
   beat before the finish."* In S1 it is a `mustInclude` clause; in S2 it becomes a real beat (§F S2).

Plus the register clauses: the behaviour sentence (from `finish-receptivity`/`finish-control`), the transition
action's `TransitionText`, and the facial cues, all keyed by rung through `mustIncludeByRung` (1-5) where the
register spans more than one rung — the mechanism the ladder proved necessary because "a tender clause beat a
rung-4 directive" (`Storylet.cs:37-45`, `ContractBuilder.cs:1352-1360`).

### D.3 What the verifier checks (and what it cannot)

**Deterministic** (`DeterministicVerifier.cs`, policy `verifier.default`):

| Check | Status for the finish family |
|---|---|
| `mustNot` term check | **on** (`mustNotTermCheck: true`) — fires when **every** content word of a clause appears (`:598-625`) |
| `mustInclude` term check | **off** (`mustIncludeTermCheck: false`); even when on it fires only when **none** of a clause's words appear (`:565-595`) — a weak check, never a proof |
| content words | words of **≥4 letters**, minus stop words (`:823-849`) — so a forbidden-location clause must be phrased with discriminating words: `"across her ass"` has **no** content word (`ass` is 3 letters) and is skipped; `"across her face"` / `"inside her mouth"` work |
| absent-agent names, covert leak, boundary lexicon, word band | unchanged; the boundary lexicon is what makes "no violation content ships" real |

**Model verifier**: must-include satisfied, must-not absent, stop condition respected, tempo respected, no
knowledge outside the view (`ARCHITECTURE-V2.md:594-603`). The finish's "the location is one of the allowed set" is
therefore checked **lexically and by the model**, not structurally.

**What is missing and what S3 adds:** the plan has no "allowed values for a fact arg" (`FIT` §3.5), so a *committed*
`place` outside the set cannot be refused today. It is moot in S1-S3 because the **storylet authors the place**;
the moment an extracted `place` is trusted, the gap matters. Smallest addition (S3, content/code, small): an
optional `enum: '<listId>'` on `FactArg`, validated by `PayloadSchemaValidator` and by the reconciler, so a `place`
(or `herRegister`) outside the vocabulary is a named deviation instead of a silent record. S3 also uses the same guard
to prove an alias was folded rather than committed (§D.4).

### D.4 What extraction must emit

* **Planned finish**: the storylet commits `finish` with the beat, so extraction only has to *confirm* it. A
  planned outcome that is not confirmed is a violation; an unconfirmed outcome that stays unreadable follows the
  deviation path — the step commits, the branch's effects are **withheld**, and the miss is journaled
  (`ARCHITECTURE-V2.md:605-636`). This matters for the state moves: if the prose does not show the finish, the
  arousal/refusal deltas are withheld and the fact is not recorded — the right failure.
* **`finish` is `Observable`**, so a prose-originated finish **contradicting** the plan rejects the step, while a
  finish that merely **adds** an event is a deviation: recorded, effects applied (`ARCHITECTURE-V2.md:622-634`).
  The extraction hint therefore says *one finish per beat* and *not arousal without release*, and the analyser
  counts what the journal says.
* **What the hint must name**: `a` = who finishes, `b` = partner, `place` = where it went, `act` = family. It must
  **not** invite `receptivity`/`control`/`herRegister` from the model (those are decided by the plan; a prose guess
  would fight the planned fact).
* **Legacy aliases are mapped, never committed** (decision 8). `orgasm`, `cum-on-face`, `sexual-release`,
  `wife-orgasm` and `encounter-completed` remain in the pack as aliases. When prose names one, the extractor folds it
  into the `finish` fact's args and does **not** commit the alias:
  `orgasm`/`sexual-release` → a `finish` with the beat's `place`/`act`; `wife-orgasm` → `finish(a: wife, b: other)`
  with a her-location `place`; `cum-on-face` → `finish(a: other, b: wife, place: 'On Face')` (**direction swapped**:
  the alias's `a` is the recipient, the finish convention's `a` is the finisher); `encounter-completed` → a `finish`
  only when the prose also shows the release, otherwise it is not a finish. Two aliases for one release still produce
  one `finish`. The map lives in **one place** in the extractor and is asserted by a test that a finish beat commits
  exactly one event fact (§F S1; enum/validator guard in S3).
* **Never**: `first-finish` (`Interpretive`, engine-authored only), `scene-open`/`scene-close`/`climax-event`
  (engine-authored only, §B.2), and **never** a second event fact for the same release (§A.3, risk §G.4).

### D.5 What the Director panel shows

| What the operator needs | Today | Change |
|---|---|---|
| which finish, where, with what register | **already visible**: committed facts are listed with their args (`DirectorPanelView.cs:244-252,297-311`) → `finish(a=other, b=wife, act=manual, place=On Tits, control=Leads, receptivity=Eager, volume=65)` | none |
| why no finish was eligible | **already visible**: every candidate with its `failed` reasons (`:138-170`) — this is what makes the willing gate auditable ("`failed: preconditions`" on the commands variant) | none |
| the resolved intensity **rung** | **missing** (`DirectorPanelView` has no rung field, `:78-91`) | small: add the rung to the view (the register is rung-driven) |
| the allowed location set vs the chosen one | **missing** | S3: render the variant's allowed set beside the committed `place` |
| the finish chain of a scene | only by reading facts | S1: the analyser's finish section (§D.6) |

### D.6 Analysers

Both are additive (they read the transcript, so a fact committed by a beat is already on the page):

* `tools/analyse-drama-session.ps1` gains `--- finishes ---`: count of `finish` facts, `place`, `act`, `a`, the
  beat numbers, the gap between consecutive finishes, and an `F` marker in the sequence column (the `*`/`+` columns
  today, `:127-130`).
* `tools/analyse-drama-prose.ps1` gains, per finish beat, the explicit-term count at that rung **and** whether the
  recorded `place`'s own words appear in the prose — the cheap check that the fact and the page agree.

---

## E. Arc semantics

### E.1 Finish facts in arc predicates

`arc.affair`'s `hidden-ongoing` basin is today exactly `count(fact('intimacy-step', {a: wife, b: other})) >= 3`
(verified in the payload). Adding finish facts is a **content edit with a precedence trap**: `NamedBasin` returns
the **first** basin whose predicate holds, in payload order (`ArcRecognizer.cs:217-228`), and `arc.affair`'s order
is `fling-ended`, `feelings`, `hidden-ongoing`, `recommits`. So a predicate added to `hidden-ongoing` that a
recommitment night also satisfies would **shadow `recommits`** and rename the ending.

Rule for S1-S3: **milestones only, no basin predicates.** S4 may add finish terms to basins, and only with a
recomputation of all four predicates against the finish-inclusive state (an overlap table in the change note).

**Count occasions, not finishers** (decision 6). An arc predicate that means "they did it again" reads
`count(fact('climax-event', {a: wife, b: other}))`, because a group finish commits two `finish` facts but exactly one
`climax-event` (§B.2). A per-finisher read (`count(fact('finish', {a: other}))`) answers a different question — "that man
finished" — and is still available.

Reasonable S4 basin/milestone vocabulary, if the operator wants it:

```
# a "she wants him again" basin (new, needs ending.fling-ended-style closing tag)
count(fact('climax-event', {a: wife, b: other})) >= 2

# a stronger hidden-ongoing (replacing, not extending, the step count)
count(fact('intimacy-step', {a: wife, b: other})) >= 3
or count(fact('climax-event', {a: wife, b: other})) >= 1
```

### E.2 The first-finish milestone

**The milestone fact:** `first-finish {a: wife, b: other}`, engine-authored, `Interpretive`, `Commitment`,
`milestoneCandidate: true` (§B.2). Written by a **follow-up beat**, not by the finish itself, because a storylet's
effects are unconditional and only one variant may write it (`FIT` §4.6):

```
finish.first-time          (a situation, the beat after her finish)
preconditions: exists(fact('finish', {a: wife, b: other}))
               and not exists(fact('first-finish', {a: wife, b: other}))
               and agent(wife).disposition.selfRegard >= 40
effects:       fact('first-finish', {a: wife, b: other}, channel: 'Private')
               + the arousal / guilt / need moves the moment needs
interest:      clamp(12 + 20 * (agent(wife).need.novelty / 100) + 10 * (agent(wife).sex.libido / 100), 0, 80)
```

The `selfRegard >= 40` clause is the **second gate** the operator asked for and it is the same value as the
coercive-cell gate: the door opens for a woman who is still someone, not for one who has been emptied out.

**The reading recorded:** "first finish" = **her** climax (`finish(a=wife)`). If the operator meant "the first time
she takes a man to his finish", the trigger becomes `exists(fact('finish', {a: other, b: wife}))` and the fact
should be renamed `first-his-finish`; the two are different milestones (hers is about her appetite, his about her
effect) and the design picks hers, because decision 2 names *her* first finish as the door.

**Arc expression:** add one milestone to the closest recognizer, `arc.sanctioned`:

```json
{"id":"first-finish","label":"Her first finish","repeatable":false,
 "factPattern":"exists(fact('first-finish', {a: wife, b: other}))"}
```

That is a content edit (one milestone) and it makes the arc's `open` basin reachable for the right reason. It does
not change any basin predicate. "Many partners" would need a new recognizer (§C.6).

### E.3 What "the door opens" gates look like

A `TendencyBundle` **cannot read a fact** — its payload is `{tagWeights, recognizers}` (`TendencyBundle.cs`), and
the selector multiplies tags into salience only (`StoryletSelector.cs:738-791`). So the door lives in the **theme
storylets**:

```
# every theme.* storylet that stages "more than one man" / "watched" gains this precondition clause
and exists(fact('first-finish', {a: wife, b: other}))
and agent(wife).disposition.selfRegard >= 40
and agent(wife).disposition.boundaryFirmness <= 60

# and a state-driven interest instead of the constant 7 the theme family uses today
clamp(7 + 18 * (agent(wife).need.novelty / 100) + 12 * (agent(wife).sex.libido / 100)
      + 8 * clamp(count(fact('finish', {a: wife})) / 3, 0, 1), 0, 80)
```

Three properties worth stating because they are what makes this "already existing mechanisms":

1. **The bundle still does the weighting** (`tendency.stag-vixen`, `tendency.threesome-exclusion`,
   `tendency.ntr-open-world`, `tendency.exhibitionism` all exist with their tag weights); the fact gate makes their
   storylets *eligible*, the bundle makes them *likely*. Neither could do both.
2. **The theme family's interest is a constant today** (`"interest": "7"` in the theme payloads) — this is the
   first state-driven theme weight, and it is the same pattern the ladder proves.
3. **`arc.sanctioned` is descriptive only** — it never selects (I-18, `ArcRecognizer.cs:20-32`); the milestone is
   for the inspector and the closing, the *gate* is the fact.

---

## F. Staged plan

Each stage is independently shippable and reversible. **The pack version must be bumped in every stage that
changes content** — `content/drama/pack.json` says `drama-core@1.2.2`, hash `6b3e0a70…`, `entryCount 432`, while
`ESCALATION-EVIDENCE-2026-11-19.md:4` quotes the *same* version `1.2.2` with hash `b52496a3…`: one version string
already covers two packs, so a finish change without a bump makes the existing session evidence unattributable.
Proposed: **1.3.0 (S1), 1.3.1 (S2), 1.4.0 (S3), 1.5.0 (S4)**.

**Baseline:** the current working tree — `git status --porcelain` reports 533 modified/new paths at the time of
writing, none of which this plan touches. The plan's files are **additive** (new content entries, new payloads, a
handful of lines in `DimensionRegistry` and a projection call in `GenesisDraftBuilder`). *Precondition for S1's
evidence*: the tree must be committed (or the finish files staged separately) so a transcript can be attributed to
a pack hash; otherwise S1 inherits the same "two packs, one version" problem.

### S1 — vocabulary + the finish event + the attributes wired

**Changes.**
1. Seven `Vocabulary` entries (§C.1): `finish-locations` (16), `finish-her-locations` (6), `finish-facial` (6),
   `finish-receptivity` (8), `finish-control` (3), `finish-transitions` (7), `finish-bands` (3). The five legacy
   lists are produced by **one deterministic converter** (pattern: `VocabularyConverter.cs`,
   `Infrastructure/RolePlay/Drama/Migration/`) so 40 rows are not hand-transcribed; the two new lists are authored.
2. One `FactType` `finish` (§B.2) via the same converter path (`FactTypeConverter` pattern).
3. Six `DimensionDefinition` payloads + six lines in `DimensionRegistry.AgentDims` + the single
   `PhysicalAttributesMapping` + one projection call in `GenesisDraftBuilder.SampleDimensions` (`:393-457`, which
   already holds the `CharacterDefinition`) writing all six for every cast member with provenance.
4. Three finish storylets: `finish.grinding`, `finish.manual.him`, `finish.manual.her` — the base willing gate
   (§A.7), the act enumeration (§C.3), **one** variant per family carrying the low/mid register's content
   (`Asks`/`Leads`, `Enthusiastic`/`Eager`/`Accepting`, the external location sets), the family contract (§D.2),
   `intensityBand [3,4]` (a finish needs heat; at rung 2 the envelope fit is 0 and it is not drawn), tag-scoped
   cooldown. The register split (3 variants each) is S3; no coercive cell exists until then.
5. `tools/analyse-drama-session.ps1` finish section (§D.6).

**Files.** `content/drama/Vocabulary/*`, `content/drama/FactType/finish.md`, `content/drama/DimensionDefinition/*`,
`content/drama/Storylet/finish.*.md`, `content/drama/pack.json`, `DreamGenClone.Domain/RolePlay/Drama/Catalog/DimensionRegistry.cs`,
`DreamGenClone.Domain/Templates/PhysicalAttributesMapping.cs`, `DreamGenClone.Domain/RolePlay/Drama/Genesis/GenesisDraftBuilder.cs`,
`DreamGenClone.Infrastructure/RolePlay/Drama/Migration/*`, `tools/analyse-drama-session.ps1`, tests.

**Risk: medium.** (a) The attribute projection is the first time a *descriptive* field acquires a numeric twin — the
mapping must exist once and never be re-derived (§B.5.7). (b) A finish storylet with a broad gate can crowd the
pool; the interest is tuned for it (§C.2) but only a rendered run proves it. (c) The `volume` arg reads
`agent(other).sex.ejaculationIntensity`; if the projection misses one agent the effect throws `DRAMA-CEL-003`
mid-step, which is why the projection writes all six for everyone (§B.1).

**Verification.**
* **Unit**: mapping table (every catalog level → the table value, one test per scale; blank → 50 + `attribute-default`);
  the 22 `place` keys are the union of the two lists and disjoint; every finish payload validates (V-001..V-016);
  converter re-run is byte-identical; no storylet tests an attribute string.
* **Rendered (operator machine)**: `drama-create` with the pinned recipe of §D.1 (`--max-steps 60`, `arousal=70`,
  `boundaryFirmness=25`), then
  `tools/analyse-drama-session.ps1 -Path …/run-0/transcript.md` and
  `tools/analyse-drama-prose.ps1 -Path …/run-0/transcript.md`.
* **Negative control**: the same seed with the **loyal profile** (`--wife-personality wife.devoted
  --wife-sexual-self sexself.low-libido`, no pins — resistance 0.83-0.93, the band the ladder's own documentation
  measures) must show **no** finish and the finish candidate failing on `preconditions` in the Director panel — the
  willing gate, proven. (A dimension pin must move *both* axes to reach the band: `boundaryFirmness=95` **and**
  `conscience=85` give resistance 0.90; `boundaryFirmness=85` alone gives 0.575 and is still eligible.)
* **Minimum (25 beats)**: the finish candidate is *eligible* in the panel at 25 steps even when not drawn. This is
  the honest 25-beat claim (§D.1); "a finish occurs" is the 60-step claim.

**Done, observably:** a transcript whose finish beat's `facts:` line contains
`finish(a=…, b=…, act=…, place=…, volume=…)`; the analyser's `--- finishes ---` section counts it; the prose at
that beat names the same place; and the resistant control produces none.

### S2 — destination / position rules and the repositioning beat

**Changes.**
1. **State-based act entry** for the 32 rungs (§A.2) — `LadderConverter` emits the state gate; the chain term and
   its 10-minute wait are removed; the once-only and willingness terms stay.
2. `position-change` FactType + seven `reposition.*` beats, one per legacy `TransitionAction`, each carrying the
   `TransitionText` as its whole contract; a finish variant whose location needs a position the act did not
   establish requires `exists(fact('position-change', {to: '…'}))`.
3. `finish.interrupted` (+ the interruption hand-off, §C.2).
4. `first-finish` FactType + `finish.first-time` (§E.2) — cheap, and it is what makes the door testable.
5. The finish family stops requiring a prior `intimacy-step` when the scene opens privately: a scene may open at
   any rung the state supports, and a finish may follow.

**Files.** `LadderConverter.cs` (regenerates 32 storylets), `content/drama/Storylet/ladder.*`,
`content/drama/FactType/position-change.md`, `content/drama/FactType/first-finish.md`,
`content/drama/Storylet/reposition.*`, `content/drama/Storylet/finish.first-time.md`, pack bump, analyser (gap
between finishes).

**Risk: high.** Rewriting 32 entry predicates changes the escalation itself, not just the finish: every pinned
recipe and every measured session in `ESCALATION-EVIDENCE` and `REVIEW-SESSIONS` becomes unattributable to the new
pack (mitigated by the version bump), and a too-open gate could let a night jump to penetration. The arousal floors
(§A.2) are the brake; they must be measured, not assumed.

**Verification.** (a) A 25-beat run at `arousal=70` reaches a **stage-3+** beat (today's evidence says `1g`), which
is the proof the state gate works; (b) a run that opens the scene at `4a`/`8b` without its predecessors, showing
the enumerations (§C.3) still make the family eligible; (c) a `privacy` test: a finish at `privacy 20` (living
room) is possible only after this stage, and its contract names the watchers — the "bystanders may watch" case;
(d) the repositioning beat is drawn exactly when needed and never otherwise (panel: `failed: preconditions`
`position-change` on the variant).

**Done, observably:** a transcript in which a scene opens mid-ladder (the first intimacy beat is not `1a`), a
reposition beat appears before a finish that needed it, and one finish occurs at a public location with a named
witness.

### S3 — the matrix selector

**Changes.** The full register × family expansion: 18 variants (6 families × 3 registers) from the three live rows
(§C.4), each with the band thresholds (§B.6), the register's location sets (primary → first clause, secondary →
second), its receptivity/control in the fact args, its transition action, its facial cues, and
`mustIncludeByRung` for rungs 3/4/5. The two coercive-cell gates (§A.7) go live here — `Commands`/`Holds in
Place`/`Pushes Down` require `selfRegard >= 40 and arousal >= 60 and thrill >= 45`; `CumDodging` is the withdrawal
cell; `Enduring` is not selectable. Also: the optional `enum` on `FactArg` for `place`, and the Director panel's
allowed-set line.

**Files.** Generated `content/drama/Storylet/finish.*` (18), `content/drama/Vocabulary/finish-*` (register
annotations), `PayloadSchemaValidator.cs` (optional `enum`), `DirectorPanelView.cs`/panel razor (allowed set),
pack bump.

**Risk: high.** (a) **The band edges are a one-way decision** — the partition (§B.6) must be ratified before 18
variants are generated; changing an edge later silently changes which content fires (a validator warning is the
only mitigation). (b) **This is the stage where the consent decision becomes content**, and it is the first content
in the pack that can make an act ineligible because she is *in a particular state* — it must be auditable in the
panel, not just in the prose. (c) The matrix's own contradictions (D6/D7) mean the generated content is a
*re-expression*, not a copy; the register table in §C.4 is the specification and must be reviewed as such.

**Verification.** Three runs pinned to hit each register (`selfRegard`, `libido` and `assertiveness` moved to the
band middles), each showing the finish's `place` inside that register's allowed set (read from `run.json` facts,
not the prose); the **resistant control** (the loyal profile, resistance ≥ 0.83) produces no finish and no coercive
candidate is eligible; the **degraded control** (`selfRegard=20` with the gate's other terms satisfied) produces a
*gentle* finish but never a `Commands` one — the engine reversal of the legacy axis, demonstrated; the `Enduring`
level appears in no candidate list; the panel shows the coercive variant failing with `preconditions`.

**Done, observably:** three transcripts, one per register, each with a different `control`/`receptivity`/`place`
set matching §C.4; and two controls (resistant, degraded) that cannot produce the coercive cell.

### S4 — multi-finish, refractory and oversensitivity tuning

**Changes.** The refractory predicate (§A.4) and the first "his state" writes (`add(agent(other).affect.arousal, n)`
on the ladder rungs and/or a `his-state` beat) so her acts can shorten the wait; `agent.affect.oversensitivity` +
`drift.affect.oversensitivity` + the six her-finish write variants (§A.5); the three stop/change/aftermath beats;
the theme-storylet `first-finish` gates and state-driven interest (§E.3); optionally `encounter-sated` and the
scene-end wiring (`StoryletOutcome.EndsEncounter` is declared and read by nothing — one hit, the declaration —
`Storylet.cs:23`); the arc milestones/basins of §E.1-E.2; the prose analyser's finish-beat check.

**Files.** Content (5-8 storylets, 1 drift rule, ladder arousal lines or a his-state beat, 8-12 theme preconditions),
`DramaState`/orchestrator if `EndsEncounter` is wired, Director panel (scene line), both analysers, pack bump.

**Risk: high — the only stage that changes engine behaviour.** Refractory eligibility is time-dependent and must
replay identically (it will: the finish fact is journaled, `since()` is clock-driven, the recovery dimension is in
state). A scene-end touches selection (suppressing a family), which is exactly where "no counters" bites: the
suppression must be fact/state-driven, never a step count. And the oversensitivity gate is the first content that
can make an act ineligible *because she is overwhelmed* — it must read as her pleasure, not as the boundary model
refusing her agency (the `boundary-asserted`/`self-reclamation` facts stay the voice of her agency).

**Verification.** A run with **two** his finishes (60+ steps, arousal high, `Recovery` "Rapid") and a run with the
same profile but `Recovery` "Very slow" where the second never happens — the negative control; the gap between the
two finishes matches the table (§A.4) from the transcript's beat times; a run where her second finish is gated out
by oversensitivity and `scene.stop`/`aftermath.hold` is drawn instead (panel: the her-finish candidate
`failed: preconditions`); a run that ends by satiety (the intimacy family simply stops winning) rather than by the
clock; the state-hash replay chain still passes; and the theme gates demonstrably fire only after `first-finish`
(two runs differing only in that fact).

**Done, observably:** two transcripts with different `Recovery` strings, one containing two finishes and one
containing one; a third in which her stop is selected and the next her-finish is ineligible in the panel; and a
fourth in which a `theme.*` group storylet appears only after `first-finish`.

---

## G. Risks and open questions

### G.1 The consent gate is the design's load-bearing decision, and it is still a reading

§A.7 makes a coercive cell *unavailable* rather than *less likely* — resistance ≥ 0.80, an asserted boundary, a
refused advance, or destroyed self-regard each make it ineligible. That is the strongest statement the engine can
make with the state it has. What it cannot do is make the *sentence* "she has no say" mean consent to a reader who
does not know the state. The operator adopted the rows verbatim; this design makes them coherent and auditable.
Residual: (a) the phrase is still on the page; (b) `Enduring` is unreachable only by construction — a future
author who reuses its cue in a manual storylet bypasses the gate (mitigation: the vocabulary entry is marked
`unreachable: v1`, and S3's validator can flag the cue string in a contract without the gate); (c) if the operator
ever wants genuinely non-consenting content, that is a `BoundaryRule` exemption with its own design note, not a
finish change.

### G.2 Band semantics vs the engine's band definitions

Three legacy partitions coexist (matrix `0-49/50-74/75-100`; vocabulary columns `0-29/30-59/60-100`; the code
matcher `<34/34-66/≥67`, `FinishingMoveBandMatcher.cs:92-110`) and none of them is the engine's, because the engine
has **no bands at all** (`DimensionDefinition` has no bands field; `DIMENSION-BANDS.md` is a proposal and says
"nothing in the engine may branch on a band index"). **Decision (§B.6):** one partition — `low ≤ 33`, `mid 34-66`,
`high ≥ 67` — because it is the only one that tiles 0-100 with no gaps, and it is the legacy matcher's own
definition; it lives in **one place** (a `FinishBands` constant set beside the generator), is **expanded into
CEL by the generator** so no author hand-writes 24 comparisons, and is documented once in the `finish-bands`
vocabulary with a unit test binding the two. **Mapping rule: band identity is the band's ordinal in its own
generation (Low/Mid/High), never an absolute number** — each legacy scheme is the same three names in a different
encoding, so no row straddles, and the generator refuses (error, not warning) any *new* absolute-number band that
would introduce a fourth partition. The one genuinely straddling artifact is the **operator frame**
(10-30/35-65/70-90), which leaves 30-35 and 65-70 undefined: it is a five-band *reading* (cold/low/mid/high/
saturated) and may be shown in a panel, but it is never a content predicate. Risk if skipped: the same agent is
Low for one rule and Mid for another, which is the "single most likely source of a silent mismatch".

### G.3 The archived rows contradict the live ones, and the design does not preserve either

The evidence is in `FIT` §1.6-1.7: generation 1 (54 rows, `3×3×3` bands, `0-49/50-74/75-100`, free-text behaviour)
and generation 2 (27 rows, same keys, quantized bands, receptivity column) were **deleted** by generation 3's own
seeder when it collapsed to three tier rows (`FinishingMoveMatrixSeedService.cs:71-107`). The contradictions are
not cosmetic: generation 2 rows 9/25/27 pair "No agency"/"Broken, no resistance"/"Fully controlled" with **low**
self-respect, while the live High row pairs "He commands, she has no say" with **High** self-respect — the same
content at opposite corners of the same axis, and 7 of 27 generation-2 rows contradict the receptivity table's own
eligibility (D6). Adopting "the matrix wholesale" therefore cannot mean adopting three generations; this design
adopts the **live three rows as three registers** (the generation-3 collapse, i.e. the operator's own last
decision) and the **vocabulary verbatim** (the 40 rows), and records the archives as evidence, not as content. If
the operator wants the 27-cell cube preserved, S3 becomes "27 storylets whose only difference is a location list"
and the verdict changes from clean to needs-new-kind (`FIT` §6.6) — a different design, not a later stage.

### G.4 Two locations and two facial tokens cannot be reached, and one event can be double-recorded

`In Ass` and `On Feet` have **no act** in the ladder (no anal, no foot act — `FIT` §2.5) and stay in the
vocabulary as `unreachable: needs-act` rows; a content author cannot reach them until the ladder gains the acts.
`Facial Open Mouth`/`Facial Eyes Closed` are locations **and** facial states: they stay as alias rows emitting
`(On Face, face)` (§C.3), so the 16 are all present and the canonical set is 14 + 2. `In Mouth` (in the live rows,
in no vocabulary row) is resolved as the swallow pair + the `swallow` arg, not as a 17th row.
**Double-record risk:** `orgasm`, `sexual-release`, `wife-orgasm`, `cum-on-face`, `encounter-completed` exist and no
storylet writes them; if a finish storylet wrote one *and* extraction emitted another, the stat deltas would apply
twice. Rule: the finish family writes only `finish` (§A.3); the reconciler's "addition is a deviation, effects
apply" rule (`ARCHITECTURE-V2.md:622-628`) means an extracted `cum-on-face` on a finish beat still applies its
`selfRegard −2` — a known, bounded double-count that S3's enum/validator work should close (either retire those
legacy types for finish beats or make the finish variant the only carrier).

### G.5 The descriptive-string → number mapping is lossy, and it is a second source of truth

Six scales become six numbers; a 7-level scale cannot carry more than rank and rough magnitude, and the numbers
are *chosen* (5/20/35/50/70/85/100) rather than measured. Three failure modes, each with a rule (§B.5.7):
**re-derivation** (the table exists once; a content string test is a warning in S1, an error in S3);
**mutation** (`writableBy: ["Genesis"]` on the six — an effect that moves one fails validation);
**re-authoring** (a character edited after genesis keeps the session's seeded numbers; the editor must warn).
Plus the mandatory-default correction: a blank attribute is seeded **50 + `attribute-default` provenance**, not
skipped, because a missing dimension throws `DRAMA-CEL-003` in a precondition (`StateCelView.cs:48-57`) and the
selector does not catch it (`StoryletSelector.cs:312-326`). Cost: the prose says "stamina: (blank)" while the
engine says 50 — visible in the panel, and the honest fix is for the operator to author the attribute, not for the
engine to guess silently.

### G.6 There is no scene object, so count horizons are session-scoped

`count(fact('finish', {a: wife}))` counts the session. In a one-night scenario that *is* the scene; in a 14-day
`timeframe.campground` session it is not, and a second night's first finish would be "subsequent". The design
compensates by making the only scene-scoped quantities **state** (arousal, oversensitivity, thrill — all decaying),
and by using the count only where session scope is right (first-vs-subsequent writes, the door). The alternative —
a scene id or a scene-start fact that counts reset on — is a rounds object with extra steps (A-38/A-40) and is
rejected. If the operator later wants true per-scene counts, the cheapest form is a `scene-close` fact *plus* a
per-scene counter dimension reset by content, which is new state and must be its own decision.

### G.7 The finish may never fire in a measured run; verification must pin

25 beats reach `1g` (`ESCALATION-EVIDENCE`), a manual/oral/penetrative finish needs stage 3+, and the ladder's own
`{steps:1, tag:'ladder'}` cooldown halves its rate. Every stage's acceptance therefore pins
`arousal`/`boundaryFirmness` and runs **60 steps** (§D.1); the 25-beat claim is "eligible in the panel", never "a
finish occurred". CI can only run the headless reachability proof and the converter/validator tests; the rendered
proof runs on the operator's machine (`drama-create` needs real provider keys).

### G.8 Smaller open questions, listed honestly

1. **`receptivity` is him-side only.** The 8 levels describe how she takes *his* finish; her own finish has no
   receptivity and no legacy vocabulary. §C.5 authors her locations but not a receptivity axis — if the operator
   wants "her register" (how she takes her own climax), that is new authoring, not migration.
2. **Group finishes don't fit one fact.** `b` is one partner. A MFM finish with two men would need either two facts
   (double-counting her one event) or a new arg convention. v1 is dyadic; S4 decides.
3. **`swallow` as text.** `'yes'`/`'no'` rather than a boolean because fact args are string|decimal by design
   (`CelEffects.cs:175-178`). It reads slightly odd in the journal.
4. **The transition action is a clause in S1 and a beat in S2** — two stages, one concept; the S2 beat must not
   contradict the S1 clause if both are present in a variant.
5. **The report/panel cannot show a band** — only the number and its thresholds. If the operator wants "she is Low /
   Mid / High" visible, that is a reading to add to the panel (§D.5), not a rule.
6. **`privacy` is per-location, not per-scene.** A "watched" finish is `privacy <= 40` + a present third party; the
   finish family's precondition reads `location(wife).privacy`, and S2 is what makes a public-location finish
   reachable at all (the ladder relocates to private from `1b`).

### G.9 Pack version, baseline, and what this document did not touch

* Version bump mandatory (§F preamble); baseline is the current tree with 533 modified paths, none touched here.
* The `finish` fact is a **new type**, so the pack's `entryCount` moves **432 → 449 in S1** (7 `Vocabulary` + 1
  `FactType` + 6 `DimensionDefinition` + 3 `Storylet` = 17 new entries) — the exact count is asserted by the
  converter test, not by hand.
* Nothing in this document was executed against the DB or the engine: every claim is from code, payloads, or the
  fit analysis, and every line cited exists in the tree at the time of writing.

---

## H. Her orgasm: quality, intensity and the partner effect

**Decision 8. Design only:** one expression, one band table, two vocabularies, five dimensions and a generated variant
set. No engine mechanism is added, no phase state, no counter: the tier is a property of the event, so §A.3's "a finish
is an event, not a terminus" is untouched.

The operator's brief, in its own words: *"For the female orgasm it should have a quality or scale something to describe
how intense it is for her… there should be a difference of her orgasm with a husband who has small penis, not skilled in
bed, vs other man who has large penis very skilled in bed, there should be a 'eyes rolled back' 'almost passed out'
'body convulsing and shaking' vs a normal orgasm or weak orgasm."*

Two things in that brief are load-bearing and easy to get wrong. It asks for **a scale** (a degree) *and* for
**"eyes rolled back" vs "body convulsing"** (two different descriptions of the top, i.e. a quality). And it asks for a
*contrast between two men* — which the evidence says is real but **conditional on her**, not on him. §H.2.2 and §H.6
are where those two points are paid for.

### H.1 Two axes, and why one number is not enough

`type` and `intensity` are stored separately because the research separates them:

* **The scale is real and validated.** Orgasmometer-F is a 0-10 visual analogue scale of *subjective orgasmic
  intensity* (0 = no orgasmic perception, 10 = the maximum ever experienced). The engine therefore does not need to
  invent a scale: 0-10 is the instrument's range, and 0-100 is its storage grid (every dimension in the registry is
  0-100, precision 2 — §B.1). **The 0-10 display is `intensity / 10`, computed, never stored** (§H.8.5).
* **The scale is not the whole experience.** The Orgasm Rating Scale (Mah & Binik) measures two dimensions — a
  **sensory** one (six components, intensity among them) and a **cognitive-affective** one (affection, intimacy,
  ecstasy, transcendence…) — with adjective pairs. Intensity is *one component of the sensory half*. A design that
  modelled only intensity would answer "how much" and not "what it was".
* **The same type spans the whole scale, in the same woman.** The 513-woman semantic-differential study is explicit:
  clitoral orgasms ranged "from very short and almost disappointing to long and all-consuming". So type cannot be a
  band of intensity, and intensity cannot stand in for type. They are orthogonal, and the fact carries both.

**What each axis does to the prose:**

| axis | what it changes | example |
|---|---|---|
| `type` | the **quality** — which adjectives are true, where the sensation is, what it does to her | clitoral: sharp, quick, local, controllable; vaginal: deep, longer, wilder, connected; blended: full, doubled, both at once; whole-body: no edges, out of body |
| `intensity` | the **degree** — how hard, how long, how far gone | the same clitoral finish at 30 is a small tidy event; at 88 it is a clitoral finish that takes the room away |

The vocabulary (§H.5) is where the adjectives live, keyed by type; the tier table (§H.4) is where the degree's
requirements live, keyed by band. **Neither table may carry the other's work.** A type entry that says "intense" is a
validator warning; a tier marker that names a body part only the clitoral route can reach is a contract error.

### H.2 The five dimensions

Four are **numeric twins of descriptive fields that already exist** — the §B.5 mechanism, extended from six scales to
ten. One is **genuinely new authoring**. All five are `Owner: Agent`, `Type: Number`, `Min 0`, `Max 100`, `Precision 2`,
`Overflow: Clamp`, `writableBy: ["Genesis"]` only — they are body properties, not moods (§B.1's rule, unchanged).

| Exact path | Read by | Seeded from |
|---|---|---|
| `agent.sex.endowmentLength` | `sizeFit` (§H.3) | `EndowmentLength` (8 levels, §H.2.1) |
| `agent.sex.endowmentGirth` | `sizeFit` | `EndowmentGirth` (7 levels) |
| `agent.sex.oralSkill` | `partner` (§H.3) | `OralSkill` (6 levels) |
| `agent.sex.sexualConfidence` | `partner` | `SexualConfidence` (7 levels) |
| `agent.sex.vaginocervicalResponsiveness` | `sizeFit`, and the `blended` (≥60) / `cervical` (≥75) gates | **preset range or default 40** (§H.2.2) |

**Naming, stated because the brief writes it differently.** The brief asks for `sex.endowment.length` and `girth`; this
design uses `agent.sex.endowmentLength` / `agent.sex.endowmentGirth`, the two names §B.1's amendment list already used,
because every registry path is exactly two segments below its root (`agent.<group>.<dimension>`) and a third segment
would be the first of its kind in the registry (`DimensionRegistry.Resolve` joins the members and matches a flat set —
`DimensionRegistry.cs:49-67`).

#### H.2.1 The four mapping tables (rank-preserving, one place)

The rules are §B.5's, unchanged: authored order most→least, rank-preserving gaps, the string stays in the prompt
verbatim, **one table** in `PhysicalAttributesMapping`, blank → 50 + provenance `attribute-default` (§B.5.7).

| `EndowmentLength` (8) | # | `EndowmentGirth` (7) | # |
|---|---:|---|---:|
| Exceptionally long | 100 | Extremely thick | 100 |
| Very long | 85 | Very thick | 88 |
| Long | 72 | Thick | 76 |
| Above average length | 60 | Above average girth | 64 |
| Average length | 50 | Average girth | 50 |
| Below average length | 36 | Slender | 32 |
| Short | 22 | Very slender | 14 |
| Very short | 8 | | |

| `OralSkill` (6) | # | `SexualConfidence` (7) | # |
|---|---:|---|---:|
| Exceptional — utterly skilled | 100 | Dominantly assertive | 100 |
| Expert | 85 | Confidently assertive | 85 |
| Skilled | 68 | Playfully confident | 70 |
| Average | 50 | Balanced and adaptive | 55 |
| Below average | 30 | Passively receptive | 38 |
| Inexperienced | 12 | Shyly submissive | 22 |
| | | Submissive | 10 |

*(Both scales: `PhysicalAttributesCatalog.cs:487-533`; the fields: `PhysicalAttributes.cs:121-134`. The gaps are
rank-preserving rather than linear, per §B.5's rule — the numbers are chosen, not measured, and §G.5's warning applies to
these four exactly as it applies to the six.)*

**`SexualSkill` is deliberately not mapped, and this is the one place the design argues with the brief.** The catalog has
a third skill field ("Overall lovemaking skill and technique", `PhysicalAttributes.cs:121-122`), and it is the field the
operator's phrase *"not skilled in bed"* most directly names. Mapping it as well would give three near-collinear 0-100
scales authored from one judgement, and the formula would count the same authored fact three times — the
two-sources-of-truth defect §2.2 of *FIT* rejects for receptivity, in a new costume. `oralSkill` + `sexualConfidence`
carry it. What the omission costs: a man authored "Virtuoso" but "Shyly submissive" scores below his skill on the
technique block, because the block cannot see the field that says Virtuoso. The measured characters are not that man —
Ken is "Below average" on all three, Dean "Virtuoso" with "Confidently assertive" — so the contrast §H.6 needs survives
intact. Recorded here, beside the table it justifies, as a limit rather than a defect to fix.

#### H.2.2 `agent.sex.vaginocervicalResponsiveness` — the conditional trait, and why it is not optional

**The size effect is conditional on her anatomy.** The research says women with *greater vaginocervical
responsiveness* prefer longer penises, and separately that most women do not orgasm from penetration alone. A formula in
which `endowmentLength` raises intensity directly would encode "large penis = better orgasm" as a universal rule, which
is exactly what the evidence does not support. So the size term is multiplied by a her-side trait, and on a woman low on
it the size of the man in her is worth almost nothing (§H.6, case 3).

**It is new authoring, not a mapping.** No descriptive field measures it, and inventing a six-level string scale would
invent authoring the editor cannot display and the catalog does not describe. It is therefore a **preset-range
dimension**, the way personality dimensions already are: a `wife.*` / `sexself.*` preset may carry
`{"path":"sex.vaginocervicalResponsiveness","min":…,"max":…}`, which needs one line in
`GenesisDimensions.RequiredAgentDimensions` (`GenesisInput.cs:39-53`) so `IsAgentDimension` accepts it.

**Default when nobody authors it: 40**, provenance `attribute-default`, and a genesis warning naming the character —
not §B.5.7's 50, and the exception is argued rather than smuggled: the six body scales are symmetric (a blank stamina is
as likely above as below the middle), while this scale is **asymmetric in the population** — most women do not orgasm
from penetration alone, so a 50 default would assert "half of all women are strongly depth-responsive", which the
evidence denies. 40 is the "sometimes, not usually" region. The default is *recorded*, so "blank is not average" still
holds (§B.1).

**The anchors the operator authors against** (a reading, for the editor's help text — not a predicate):

| band | what it means for her |
|---|---|
| 0-20 | depth is neutral or uncomfortable; being filled deep contributes nothing, and the size of the man in her is irrelevant to whether she comes |
| 21-45 | occasionally a deep stroke does something; it is not what gets her there |
| 46-70 | deep penetration is a real contributor; blended finishes are reachable |
| 71-90 | depth is one of the things that works on her; the cervix is a place she can be reached at |
| 91-100 | she is built for it; deep, sustained penetration is her shortest route |

**Every cast member gets it, including the men**, because a dimension read in a precondition that an agent lacks throws
`DRAMA-CEL-003` and the selector does not catch it (§B.1, `StateCelView.cs:48-57`). On a man the value is read by
nothing and describes nothing: **waste, recorded as waste**, which is cheaper than a conditional read.

#### H.2.3 What the state must not become

No `intensity` dimension, no `tier` dimension, no "orgasm quality" dimension: those are per-event values and belong on
the fact (§H.7), where they cannot be overwritten by the next finish. No counter of finishes (§A.3's `count` is the
count). No drift rule for any of the five — body properties do not drift, and oversensitivity already has its own
(§B.4).

### H.3 The intensity expression

**One expression, one place.** It lives as a constant in the generator beside `FinishBands` (§B.6) and is expanded into
two places per variant: the **band test** in the precondition and the **value** in the effect. It may not be typed twice.

#### H.3.1 The block

```
# ===== her finish intensity, 0-100 (FinishIntensity.Expr; ROUTE is the generator's substituted
#        constant and the G block exists only in penetrative variants) =====
clamp(
    6                                                       # an orgasm is an event even at nothing
  + 28 * (agent(wife).affect.arousal / 100)                  # A  her arousal at the finish — dominant
  + 12 * clamp(                                             # B  the build
            0.60 * min(count(fact('intimacy-step', {a: wife, b: other})) / 8, 1)
          + 0.40 * min(since(fact('finish', {a: wife}), none: 9999) / 40, 1)
                   * min(count(fact('finish', {a: wife})), 1), 0, 1)
  + 12 * ROUTE                                               # C  the route constant (H.5)
  +  6 * (agent(wife).sex.orgasmicCapacity / 100)            # D  her threshold
  +  4 * (agent(wife).sex.sensitivity / 100)                 # E  her gain
  + 14 * clamp(                                             # F  his technique
            0.40 * agent(other).sex.oralSkill / 100
          + 0.30 * agent(other).sex.sexualConfidence / 100
          + 0.30 * agent(other).sex.stamina / 100, 0, 1)
  + 10 * clamp(                                             # G  the size fit — penetrative variants ONLY
            (0.60 * agent(other).sex.endowmentLength / 100
           + 0.40 * agent(other).sex.endowmentGirth / 100)
          * agent(wife).sex.vaginocervicalResponsiveness / 100, 0, 1)
  +  4 * clamp(                                             # H  the bond
            0.40 * dyad(wife, other).attraction / 100
          + 0.25 * dyad(wife, other).closeness / 100
          + 0.20 * agent(wife).affect.thrill / 100
          + 0.15 * (1 - dyad(wife, other).familiarity / 100), 0, 1)
  +  4 * clamp(count(fact('finish', {a: wife})) / 2, 0, 1)    # I  escalating early
  -  8 * (agent(wife).affect.oversensitivity / 100)           # J  diminishing late (the gate's own number)
  -  6 * clamp((count(fact('finish', {a: wife})) - 2) / 3, 0, 1)   # K  diminishing late (the count)
, 0, 100)
```

**Two structural facts about it, both deliberate:**

1. **The G term is absent, not zero, in the clitoral variants.** "Only for vaginal/cervical routes" is enforced by
   *which expression the variant carries*, not by an `if` — the engine has no conditional and does not need one, because
   one storylet fixes one type (§C.3's rule, applied to a different axis). The consequence is stated openly: **a clitoral
   finish tops out at 90** (100 − 10), i.e. it can reach the top of `eyes-rolled` and can never reach `overwhelm` — and
   the evidence says exactly that, since clitorally-activated orgasms score below vaginally-activated and blended ones
   while still ranging, in one woman, from "almost disappointing" to "all-consuming".
2. **The expression reads `oversensitivity` before her finish writes it.** An effect list is evaluated against the
   beat's opening state and the updates are collected and committed after (`CelEffects` collects `newFacts`/`updates`),
   so J reads the value she *arrived* with, not the 60 that §A.5's first-finish write is about to set. That is the
   correct reading: the penalty belongs to the *next* finish, not to the one that caused it.

#### H.3.2 The weights, and the justification for each

| # | Term | Weight | Why this weight |
|---|---|---:|---|
| A | her arousal at the finish | **28** | The largest lever, and the one the *scene* has to earn. An orgasm at arousal 30 and one at 95 are not the same event; everything else in the formula is a modifier on that. It is also the term the willingness gate already governs (§A.7), so intensity and consent move together. |
| B | the build | 12 | Ten minutes of a man's fingers and forty minutes of the same are different orgasms, but build is *cumulative*, not a spike: it gets 12, not 28. Its two halves are justified in H.3.3. |
| C | the route | 12 | Blended > vaginal > clitoral is measured (CaVAO > VAO > CAO), so the route is worth real points. 12 is less than arousal because the route is a *type* fact and A is a *degree* fact — if the route outweighed arousal, a clitoral finish at 95 would lose to an average vaginal one, which the "short and almost disappointing to all-consuming" finding forbids. |
| D | `orgasmicCapacity` | 6 | Her threshold: how much stimulation it takes to get there. It is static and genesis-only, so it must not be a large constant bonus; 6 keeps a "rarely orgasms" woman able to reach `weak` and an "easily orgasmic" one able to reach `strong` without either being decided by the number. |
| E | `sensitivity` | 4 | Her gain: how much each unit of stimulation is worth. Small because it overlaps D (an easily orgasmic woman is usually highly sensitive — `char.becky` is both) and two correlated terms must not double-count. |
| F | his technique (`oralSkill`, `sexualConfidence`, `stamina`) | **14** | The operator's "not skilled vs very skilled", in one number. Weights 0.40/0.30/0.30: mouth first (it is the most practised route to *her* finish), then direction (a man who does not lead leaves her doing the work), then endurance (his rhythm is what a build is made of). |
| G | the size fit, `size × her responsiveness` | 10 | Conditional, therefore deliberately **behind** technique, and only the fourth-largest weight in the block. The evidence is that reducing penetration depth by ~15% cost ~18% of overall pleasure *and* that angling and rocking matter as much as size; size 10 against technique's 14 is that sentence in numbers. It is multiplied by her trait, so on a woman at 15 it is worth 1.5 points, not 10. |
| H | the bond | 4 | Attraction, closeness, thrill, novelty. Deliberately small: the ORS says these belong to the *cognitive-affective* dimension, a different axis, and a formula that paid for them heavily would be modelling the wrong thing (it would make closeness produce physical intensity). 4 is "it colours the finish", not "it causes it". |
| I | escalating early | +4 | The second finish in a scene is often the better one: the body is already open and the fear is already gone. Caps at the third finish. |
| J | oversensitivity | −8 | §A.5's state, and the fastest-decaying term in the formula. Its main job is the *gate* (a her-finish needs ≤55); −8 is the echo on top: a woman who is flooded does not have her best orgasm. |
| K | the count, diminishing late | −6 | Past the third finish the returns fall — that is what "spent" means. Deliberately a separate term from J because one is her body's state and the other is arithmetic: a scene can hold J low (she rests) while K is high (it is her sixth). |

Positive weights sum to **100**; the two negative terms can take at most 14 off. So **the scale is closed**: a perfect
state computes a perfect 100, and the clamp at 100 is only there for the arithmetic's edges.

#### H.3.3 The caps — what cannot be farmed

The brief's requirement is that one variable must not be able to buy the top band. Each cap and its reason:

| Term | Cap | The farm it stops |
|---|---|---|
| **A** arousal | 28 (it is a 0-100 read) | — (her arousal is earned by the scene, not by a lever; it is also the only term above 14) |
| **B** build, rung half | `min(rungs / 8, 1)` → 0.60 | playing forty rungs instead of eight: a long scene is not six times the build |
| **B** build, clock half | `min(minutes / 40, 1)` × 0.40, **and zero on her first finish** | waiting three hours to "charge" the meter: 40 minutes is a full rebuild, and a first finish has nothing to rebuild from |
| **C** route | a constant per type, never a sum of acts | stacking every act in the scene to add routes: the type is one type |
| **D+E** her body | 10 together, genesis-only | a character re-authored mid-session to raise her numbers (§B.5.7's `writableBy` rule) |
| **F** technique | 14, each sub-term capped at 1 | a man authored at 100/100/100 gets 14, not 14 × 3 |
| **G** size | 10, and multiplied by her trait, and **structurally absent** on clitoral variants | "bigger is better": the term cannot exceed her responsiveness, and it does not exist where size is not in play |
| **H** bond | 4, and its own four inputs are partly exclusive — `closeness` and `novelty` trade off by construction (`novelty = 1 − familiarity`), so a husband cannot max both and neither can a stranger | a bond that is simultaneously deep and new |
| **I / K** the count | +4 at the second finish, −6 past the third | a sixth finish being better than a third |
| **J** oversensitivity | 8 (it is a 0-100 read, and §A.5's gate already refuses her finish above 55) | — |

**Nothing else in the state can move the number.** No term reads a fact's presence as a bonus, none reads a storylet's
tag, and the four terms the model could write prose about (arousal, thrill, oversensitivity, the finish count) are all
engine-written dimensions or engine-written facts.

### H.4 The tiers — bands, and the markers each band requires

Six bands over the 0-100 value. They are the operator's own example bands, with keys so the fact can carry one.

| Tier key | Band | The prose must show |
|---|---|---|
| `faint` | 0-15 | 1-3 contractions she could ignore; no myotonia; her breathing does not change; no sound, or one caught breath; no flush; she is entirely present and may keep talking; afterwards: she is not certain it happened, and nothing in the room changes. |
| `weak` | 16-35 | 3-5 contractions, small; her hands close and release; one sharp breath; a sound she swallows; faint flush at the collarbones; entirely present; afterwards: a shrug, a joke, or an apology — and possibly relief that he did not notice. |
| `normal` | 36-55 | 5-8 contractions at roughly 0.8 s; thighs and belly tighten and let go; breathing ragged, then steady; a low sound she does not try to hide; flush across chest and neck; eyes close but she still tracks the room; afterwards: satisfied, able to talk, limbs warm. |
| `strong` | 56-75 | 8-12 contractions he can feel; back and shoulders rigid, then released; she holds her breath and it breaks; a cry; flush across the breasts; nipples tight; eyes shut and she loses the thread of the room; afterwards: a moment before speech, heavy limbs, slow. |
| `eyes-rolled` | 76-90 | 12-15 contractions, and he feels every one; back arches, hands claw, toes curl; breath stops, then a gasp that is almost a sob; a sound torn out of her rather than chosen; flush across chest, neck and face, pulse visible in her throat; eyes go up and unfocused, she does not track, and there is no name in her for anything; afterwards: cannot speak for a beat, trembling, holding on to him. |
| `overwhelm` | 91-100 | past 15 in waves, or one long cramp that does not let go; the whole body rigid and then convulsing, shaking after; hyperventilation, then a held silence; the sound stops mid-way or turns into crying; deep flush over the whole torso; she is not there — no room, no language, no name; afterwards: shaking, cold, tears, cannot be touched yet, and may not remember the last minute. |

**Where the numbers in that table come from.** They are not invented: the physiological literature describes rhythmic
contractions of the outer third of the vagina / pelvic floor, typically ~3-15 at ~0.8 s intervals lasting 2-4 s or
longer, with myotonia, sex flush, hyperventilation, a systolic rise of ~20-60 mmHg and nipple/areola tumescence. The
contraction count is the **spine** of the table because it is the one marker with a published range and a published
interval, so `faint` → 1-3, `weak` → 3-5, `normal` → 5-8, `strong` → 8-12, `eyes-rolled` → 12-15, `overwhelm` → past 15.
The rest of each row is the other markers distributed along that spine. The blood-pressure rise is written as what it
*looks* like (the pulse in her throat), never as a number.

#### H.4.1 The tier is selected, not computed (and why that is not a compromise)

The engine has **no conditional in CEL and no `band()` function** (§G.2), so a storylet cannot compute `tier` from
`intensity` inside one fact. The answer is the technique §A.5 already uses for oversensitivity: **the tier is a
selection**, not an expression. Each tier is its own variant, whose precondition carries the band test over the one
expression and whose effect writes `intensity: <expr>, tier: '<key>'`. Consequences, stated:

* **The contract can require the tier's markers**, because the variant *is* the tier — `mustInclude` is a constant list
  per variant, no new contract mechanism (§D.2's `mustIncludeByRung` is keyed on rung and is not needed here).
* **The model cannot write a weak finish at 95**: the variant that can fire at 95 requires the `overwhelm` markers.
  It also cannot write a screaming one at 30: the `weak`/`normal` variants' `mustNot` carries the disqualifiers.
* **The cost is variants, not mechanism** (§H.8.3): 6 tier variants per (family, type), plus the two extra `whole-body`
  variants at the top of each family, and the tier bands *partition* the range, so **at most one tier per (family, type)
  is ever eligible on a beat**. The candidate pool does not grow.

**The `mustNot` half, and its phrasing rule.** `mustNot` fires only when **every** content word of a clause appears, and
content words are ≥4 letters (`DeterministicVerifier.cs:598-625,823-849`). So the disqualifiers must be phrased with
discriminating long words:

| tier | `mustNot` clauses (each its own clause, never one list) |
|---|---|
| `faint`, `weak` | "convulsing", "blacking out", "passed out", "screaming", "shaking uncontrollably" |
| `normal` | "convulsing", "passed out", "eyes rolled back", "trembling for minutes" |
| `strong` | "passed out", "convulsing", "she barely notices" |
| `eyes-rolled`, `overwhelm` | "a small quick finish", "she barely comes", "over in seconds", "she shrugs it off" |

"cry" (3 letters) and "cum" (3) do not qualify as content words; "convulsing", "screaming", "trembling", "shaking" do —
which is why the table is written the way it is written.

#### H.4.2 Why the six bands are not a fourth partition

§B.6 establishes that the engine has **one** partition (≤33 / 34-66 / ≥67) for the register dimensions, and §G.2 records
that three incompatible partitions are the repo's most likely source of a silent mismatch. The six tier bands are not a
fourth instance of that, and the difference has to be said out loud:

* §B.6 partitions the **register** dimensions (`libido`, `selfRegard`, `assertiveness`) — *who she is*;
* H partitions a **different quantity** — the intensity of one event, computed from state — and the register partition
  never reads it.

What the two *do* share is the discipline, and it is copied exactly: **one table, one place, expanded by the generator,
never hand-written**. `FinishTiers` is six `const` edges beside `FinishBands`; the generator expands each band into its
comparison; `Vocabulary finish-tiers` documents them for the editors; one unit test binds the three. And the §B.6 guard
carries over unchanged: **a finish variant whose band test is not the expansion of exactly one tier edge is a generator
error, not a warning.**

Changing an edge is a **one-way decision** like §B.6's: it moves which variant fires and which markers are required, so
it needs a pack bump (S5, §H.8.4).

### H.5 The type vocabulary — eight keys, of which five are reachable

`type` is **one arg**. `act` is already the route (`clothed | grinding | manual | oral | penetrative`, §B.2), so a second
`route` arg would duplicate it and could disagree with it — the argument §A.3 makes against a `who` arg, applied to a
different pair.

| `type` | reached by | `ROUTE` | gate (in the variant's precondition) |
|---|---|---:|---|
| `clitoral` | grinding / manual / oral on her | 0.45 / 0.60 / 0.70 | — |
| `vaginal` | penetrative | 0.85 | — |
| `blended` | penetrative | **1.00** | `agent(wife).sex.vaginocervicalResponsiveness >= 60` and `agent(wife).affect.arousal >= 75` |
| `cervical` | penetrative, `place = Inside Her` | 0.95 | `vaginocervicalResponsiveness >= 75` and `agent(other).sex.endowmentLength >= 60` |
| `whole-body` | any family, high state | **1.00** | `agent(wife).affect.thrill >= 60` and `affect.arousal >= 85` and `affect.oversensitivity <= 20` |
| `anal` | — | — | **no anal act exists** (§G.4): authored, `unreachable: needs-act` |
| `g-area` | — | — | **no internal-manual act code exists**: authored, `unreachable: needs-act` |
| `non-genital` | — | — | **no non-genital act code exists**: authored, `unreachable: needs-act` |

The three unreachable keys are kept for the same reason `In Ass` and `On Feet` are kept: the vocabulary is the whole
phenomenon, and a future anal / internal-manual / non-genital act rung enables them without a redesign. They are marked,
not deleted, and no variant carries them — so they cannot be selected, which is a stronger guarantee than a low weight.

**What each reachable type tells the writer** (the adjectives, which is the axis type owns):

| type | the quality (the vocabulary entry's description field) |
|---|---|
| `clitoral` | Sharp, local, quick — it arrives from one place and can be the shortest thing in the scene or a long slow climb. Easy to reach, easy to control, and often over before she has decided to let it be. |
| `vaginal` | Deeper, longer, wilder — it comes from inside and takes the whole pelvis with it. Less controllable than the clitoral, more exhausting, and it leaves her more connected to the person inside her. |
| `blended` | Both at once, and the two do not simply add: the clitoral sharpness rides on the vaginal depth, so it is fuller and longer than either. |
| `cervical` | Deep and calm — a pressure that goes through her rather than a spike, like crossing a hill. Quieter than it is intense, and it does not usually make her loud. |
| `whole-body` | The superlatives: no edges to it, no place it is happening, the body numb or ringing, and afterwards she is not sure where she was. |

**The two axes must stay orthogonal in the contract, and this is where a reviewer will look.** A `cervical` variant at
`strong` (56-75) and a `cervical` variant at `overwhelm` (91-100) differ only in the tier's markers — the type entry
supplies the *quality* words ("deep", "calm", "through her") and the tier supplies the *degree* words ("rigid then
convulsing", "no language"). A type entry that says "the most intense" is a defect, because it would make type a
back-door band.

**And the research's own caution is in the design:** the clitoral range in the same woman ran from "very short and
almost disappointing" to "long and all-consuming". That is *why* the clitoral route constant is 0.45-0.70 rather than a
verdict: those numbers put a clitoral finish *below* a blended one on average, while the tier it lands in is decided by
her arousal and her build — so the same woman can have a `faint` clitoral finish and a `strong` one, in one night.

### H.6 The contrast, computed

The engine has the cast the operator is describing: **Ken** (husband, `char.party-husband` / `char.campground-ken`) is
authored "Below average length", "Slender", "Below average" oral skill, "Shyly submissive", "Quick — rarely lasts long";
**Dean** (`char.dean`) is "Long", "Thick", "Exceptionally — utterly skilled", "Confidently assertive", "Tireless". Same
wife, **Becky** (`char.becky`: "Highly sensitive" → 85, "Multi-orgasmic and easily triggered" → 100).

The inputs, read through §H.2.1's tables, with the state values pinned the way §D.1 pins dimensions (a run samples them
from the preset bands; the arithmetic here is the claim):

| input | Ken (husband) | Dean (other man) | source |
|---|---:|---:|---|
| `oralSkill` | 30 | 100 | §H.2.1 |
| `sexualConfidence` | 22 | 85 | §H.2.1 |
| `endowmentLength` | 36 | 72 | §H.2.1 |
| `endowmentGirth` | 32 | 76 | §H.2.1 |
| `stamina` | 20 | 100 | §B.5.1 |
| `affect.arousal` at her finish | 48 | 88 | pinned: he lasts ~4 min and does not build her; the other man has taken an hour |
| rungs played (session) | 5 | 9 | pinned |
| `type` / `ROUTE` | `vaginal` / 0.85 | `blended` / 1.00 | §H.5's gates |
| `dyad.attraction` | 13 | 44 | derived, below |
| `dyad.closeness` | 60 | 0 | §H.8.1's fix, and a stranger |
| `affect.thrill` | 30 | 45 | genesis seed `seed.affect.thrill` = 30; the party raises his |
| `dyad.familiarity` | 80 | 50 | §H.8.1's fix; `origin.club-acquaintance` 35-65 |
| `vaginocervicalResponsiveness` | 70 | 70 | **pinned: she is one of the minority who come from penetration** |
| `orgasmicCapacity` / `sensitivity` | 100 / 85 | 100 / 85 | same wife |

`dyad.attraction` is not pinned, it is *derived*, and the derivation is the engine's
(`GenesisAttraction.Derive`, `GenesisAttraction.cs:146-161`): `appeal(ken) ≈ 35` (`husband.oblivious` 25-45) × the
appetite gate (0.15 + 0.85·appetite/100 ≈ 0.53) × the spouse modifier (0.60 + 0.25·commitment − 0.35·resentment ≈ 0.72
with `marriage.routine`'s 70/15) ≈ **13**; `appeal(dean) ≈ 82` (`om.charmer` 72-92) × 0.53 ≈ **44**, no spouse modifier.
That is the honest shape of the contrast: she is not more attracted to Dean because he is a novelty — she is more
attracted to him because he is *more appealing*, and the marriage's own numbers only modulate it.

**The arithmetic, term by term:**

| term | Ken | Dean |
|---|---:|---:|
| base | 6 | 6 |
| A arousal (28 × ·/100) | 13.44 | 24.64 |
| B build | 4.50 (5 rungs → 0.375) | 7.20 (9 rungs → 0.60) |
| C route | 10.20 | 12.00 |
| D capacity | 6.00 | 6.00 |
| E sensitivity | 3.40 | 3.40 |
| F technique (14 × ·) | 3.44 (0.246) | 13.37 (0.955) |
| G size fit (10 × ·) | 2.41 (0.241) | 5.15 (0.515) |
| H bond (4 × ·) | 1.17 (0.292) | 1.36 (0.341) |
| I early | 0 | 0 |
| J oversensitivity | 0 (she arrived at 0) | 0 |
| K late | 0 | 0 |
| **intensity** | **50.6** | **79.1** |
| **tier** | **`normal`** (36-55) | **`eyes-rolled`** (76-90) |
| **type** | `vaginal` | `blended` |

So the operator's contrast exists, it is computed, and it is a **28.5-point gap across two tier boundaries**: her husband's
finish
is a genuine, warm, five-to-eight-contraction `normal` — the prose says her thighs tighten, her breath goes ragged, she
makes a low sound, she comes and she can talk afterwards. Dean's is the table's `eyes-rolled` row: twelve to fifteen
contractions he can feel, her back arching, her hands clawing, breath stopping, a sound torn out of her, eyes up and
unfocused, and a beat afterwards where she cannot speak. **The same wife, the same night, the same words for her body.**

Note what did *not* drive it: the size term is 2.4 vs 5.2 — **under three points of the 28.5**. Arousal (11),
technique (10), build (3), route (2) and the bond (0.2) make up the rest. That is the design's central claim in one
line: **a bad lover is bad because of what he does and what he brings to her state, and his size is a smaller part of it
than the operator's framing assumes.** §H.9.2 is where that is pushed back on.

#### Case 3 — the same two men, a wife with **low** vaginocervical responsiveness (15)

Same scenario, same arousal, same rungs, same man. Only her trait changes, and with it the `blended` gate (which
requires ≥60) fails, so Dean's type falls back to `vaginal`:

| term | Ken | Dean |
|---|---:|---:|
| C route | 10.20 | 10.20 (**was 12.00** — `blended` is now ineligible) |
| G size fit | 0.52 (**was 2.41**) | 1.10 (**was 5.15**) |
| **intensity** | **48.7** | **73.3** |
| **tier** | `normal` | **`strong`** (56-75) — **was `eyes-rolled`** |

**The gap shrinks from 28.5 to 24.6 and one of the two men drops a tier.** The size contribution collapses by ~79% for
both men (2.41 → 0.52; 5.15 → 1.10), and the type loses its "both at once" quality because her anatomy does not provide
it. The gap does not *vanish*, and it should not: Dean is still the more skilled, longer-lasting, more novel and more
attractive man, and none of that depends on her being depth-responsive. **A design where the gap vanished would be
claiming size is the whole effect, which the evidence does not support either.**

#### The fourth case — where `weak` comes from

The operator also asked for "a normal orgasm or weak orgasm", and with a highly orgasmic woman the husband produces
`normal`, not `weak` — because a woman who comes easily does not stop coming because the man is bad at it; she comes,
and it is smaller. `weak` needs her body to be the limiting factor too. The same Ken, same night, against a woman
authored "Rarely orgasms" (15), "Below average sensitivity" (30), responsiveness 20, arousal 30, three rungs:

```
6 + 8.40 + 2.70 + 10.20 + 0.90 + 1.20 + 3.44 + 0.69 + 1.17 = 34.7  → tier `weak` (16-35)
```

and with Dean against her, the same night: **66.3 (`strong`)**. **The partner gap for a woman who rarely orgasms is
wider, not narrower** — because her own body contributes little in both cases, so what he does is a larger share of a
smaller number. That is the formula behaving sanely on a case the operator did not ask about.

#### What the top band costs

`overwhelm` (91-100) is reachable, and this is what it takes: Dean, her **third** finish, the `whole-body` type
(`thrill` 80, arousal 95, oversensitivity 15), a full 40-minute rebuild, 12 rungs, and an **"Exceptionally long" /
"Extremely thick"** endowment on a woman at responsiveness 85:

```
6 + 26.60 + 12.00 + 12.00 + 6.00 + 3.40 + 13.37 + 8.50 + 1.84 + 4.00 - 1.20 = 92.5  → `overwhelm`
```

With **Dean's own** endowment (72/76, not 100/100) the same beat computes **90.3** — `eyes-rolled`, under a point short.
So on the shipped cast the top band is a **ceiling, not an event**: it needs the top of both scales (a top-level
endowment *and* a responsiveness above 80) and a scene that has already taken her apart twice. An operator who wants it
can author it — that is what the top level of the endowment scale is for. An operator who wants it *for Dean as he is
written* is asking for a different weight table, and §H.3.2's G row is where that trade is priced: raising G would make
size out-weigh a partner who pays attention, which is the one thing the evidence does not say, so it is recorded as a
decision for the operator rather than taken here.

### H.7 The fact shape

`finish` gains three optional args. Optional, because one FactType serves both directions and his facts must not carry
them; **every her variant writes all three, and one test asserts it**.

```json
{"name":"intensity","type":"Number","required":false},
{"name":"tier","type":"Text","required":false},
{"name":"type","type":"Text","required":false}
```

| Arg | Type | Req | Values | Meaning |
|---|---|---|---|---|
| `intensity` | Number | — | 0-100, decimal | the value §H.3's expression computes at commit; **0-10 display = this ÷ 10** |
| `tier` | Text | — | `faint` \| `weak` \| `normal` \| `strong` \| `eyes-rolled` \| `overwhelm` | the band the variant was selected in |
| `type` | Text | — | the 8 §H.5 keys | the quality axis |

**No marker args, deliberately.** The markers are prose and belong to the contract; a `contractions` number would be the
one thing that looked like data and could not be checked (nothing can count contractions in a paragraph), so it would be
a guess printed in the journal — a second source of truth for a fact nothing reads. The analyser checks markers
**lexically against the tier**, which is checkable (§H.10).

**`tier` is redundant with `intensity` on purpose, and it is the one redundancy this design accepts.** The fact has to
be readable without a band function — CEL has none (§G.2) — and both values are written by the same variant from the
same constant, so at commit they cannot disagree. What could disagree is a later edit or an extracted fact; the guard is
a test, not a hope: **for every committed `finish` with an `intensity`, `tier` must equal `band(intensity)`**, asserted
by the analyser and by a unit test over the generated payloads. If the operator prefers one source, drop `tier` and let
the panel compute the band — the panel already has to render it (§G.8.5) — and the cost is that the journal no longer
says `tier=` in so many words. Recorded as a choice, not an oversight.

**`type` is one arg, and `act` is the route** (§H.5). The pair `act: penetrative` + `type: clitoral` is *legal in the
schema* — she can come from the shallow friction of penetration rather than from the depth — but no v1 variant offers
it: the penetrative family's types are the depth ones. That is a content gap, not a schema one.

**The name collision, stated:** `{"name":"type","type":"Text"}` reads badly in the payload, because `type` is also the
JSON key that names the CEL type. It is unambiguous to the serializer and it is the operator's word. The alternative
name is `quality`; it is a one-token change to this table and to the three call sites if the operator prefers it.

**Extraction must not be invited to emit them** — an amendment to §D.4: like `place`, `control` and `receptivity`, these
are decided by the plan. A prose guess at the number would fight the planned fact, and an `Observable` finish whose
extraction contradicts the plan rejects the step.

### H.8 What this costs, where the numbers come from, and the stage

#### H.8.1 Dimensions, drift, seeding

* **Five new dimensions** (§H.2), each needing a `DimensionDefinition` payload **and** a line in **two** code lists —
  `DimensionRegistry.AgentDims` (V-001's source of truth, `DimensionRegistry.cs:17-29`) and
  `DimensionDefinitionConverter.AgentDims` (which generates the payloads, `DimensionDefinitionConverter.cs:15-29`).
  Four are twins of existing descriptive fields; one is new authoring.
* **Four new mapping tables** in `PhysicalAttributesMapping` (§B.5.7), which grows from six scales to ten. The
  blank→50 rule, the `attribute-default` provenance and the genesis warning are unchanged; **the vcr default is 40**
  and the exception is argued in §H.2.2.
* **No drift.** Body properties do not drift (`writableBy: ["Genesis"]`). Oversensitivity's drift already exists (§B.4)
  and H adds nothing to it.
* **One line in `GenesisDimensions.RequiredAgentDimensions`** so a preset range for `sex.vaginocervicalResponsiveness`
  validates (`GenesisInput.cs:39-53`).
* **Three engine bugs are prerequisites, not part of the design**; each is a one-place fix and each blocks H otherwise:

| # | defect | evidence | fix |
|---|---|---|---|
| 1 | **`dyad.familiarity` is unreadable in one direction.** Symmetric dyad dimensions are merged only into the ordinal-sorted key; `RequireDyad` returns the *exact* direction first, so `dyad(a, b).familiarity` throws `DRAMA-CEL-003` whenever `a` sorts after `b` | `GenesisStateBuilder.cs:140-172`; `StateCelView.cs:296-311`; `GenesisProposal.cs:663-666` (both directions exist) | in `StateCelView.DyadDimension`, when the exact dyad lacks a dimension that `GenesisDimensions.IsSymmetricDyadDimension` names, read the ordered key. One conditional, using a predicate that already exists |
| 2 | **the husband's `familiarity` is 0**, so novelty reads 100 for the *most* familiar man — the exact inversion of the intent | `GenesisDraftBuilder.cs:1240` (initialised 0), `:1075-1077` (the only writer is an origin type, and a marriage has none) | seed it from the marriage preset in `ApplyCoupleVector` (`:1258-1274`): `familiarity = 0.9 × (love + commitment) / 2`, `closeness = 0.8 × love`, `trust = 0.8 × love`, provenance `Preset`. Derived once at genesis from values already there — no schema change |
| 3 | **the husband's `closeness` and `trust` are 0**, so `bond`'s closeness term is dead in a marriage and `SpouseModifier` loses its closeness/trust weight (`GenesisAttraction.cs:93-106`), depressing the husband's attraction for a missing input rather than for a real one | same two lines as #2 | same fix as #2 |

Bug 1 is the one that bites hardest: the novelty term reads `dyad(wife, other).familiarity`, and on a cast where the
other man's id sorts before the wife's (`aaron` < `becky`) the whole expression throws inside a precondition — a
`DRAMA-CEL-003` the selector does not catch (§B.1). The fix is one conditional; **H must not ship before it.**

#### H.8.2 Amendments this section makes to §A-G

| § | says today | H amends it to | why |
|---|---|---|---|
| §B.1 | "Not added, deliberately: `agent.sex.endowmentLength`, `agent.sex.endowmentGirth`" | both are added, plus `oralSkill`, `sexualConfidence`, `vaginocervicalResponsiveness` | decision 8: size is unreadable without them, and the conditional trait is what answers §B.1's own objection (a universal rule) |
| §B.5.7 | six scales | ten | the same mechanism, four more rows |
| §C.2 | S3 multiplies "each" family by three registers (18 variants, hers included) | **her four families are not register-split**; they are tier- and type-split in S5. The register is how *his* finish is delivered (§G.8.1: hers has no receptivity axis) | a Commands/Leads/Asks register on her orgasm would be a category error: the register names *his* control |
| §D.4 | extraction confirms `place`/`act`; must not invite `receptivity`/`control` | also must not invite `intensity`/`tier`/`type` | the plan decides the number |
| §D.6 | the finish section prints `place`/`act`/`a`/gaps | also `type`/`intensity`/`tier` and the tier's markers | §H.10 |
| §G.9 | pack `432 → 449` at S1 | `+44` at S5 | 5 `DimensionDefinition` + 2 `Vocabulary` + 37 `Storylet` |

#### H.8.3 The variant count, and why it multiplies content rather than candidates

Her four families (`finish.grinding.her`, `finish.manual.her`, `finish.oral.her`, `finish.penetrative.her`, §C.5) become
**37 generated variants**:

| family | tiers × type | variants |
|---|---|---:|
| `manual.her` | 6 × `clitoral` + 2 × `whole-body` (tiers 5-6) | 8 |
| `oral.her` | 6 × `clitoral` + 2 × `whole-body` | 8 |
| `grinding.her` | 6 × `clitoral` + 2 × `whole-body` | 8 |
| `penetrative.her` | 6 × `vaginal` + 3 × `blended` (tiers 4-6) + 2 × `cervical` (5-6) + 2 × `whole-body` | 13 |
| | | **37** |

The authored rows are **6 tier marker lists + 5 type adjective sets**; the generator composes each variant's
`mustInclude` from the two, exactly as `LadderConverter` composes a rung's contract from its level. The plan never
hand-writes 37 contracts.

**The tier bands partition the range, so per beat at most one tier of a (family, type) can be eligible**, and the type
variants that can be eligible together (vaginal/blended/cervical/whole-body at tier 5) differ by gate. The candidate
pool therefore grows by at most three, not by 37 — this is why the addition does not crowd the draw the way a broad
family does (§C.2's interest tuning exists for that problem, and it is not needed here).

#### H.8.4 The stage this implies

**S5, pack `drama-core@1.6.0`**, after S3 (registers) and S4 (oversensitivity, multi-finish), because H reads
`affect.oversensitivity` and the finish count and depends on the her-finish family that S1/S3 ship. It is additive
content plus five dimensions plus the two fixes §H.8.1 lists; the only behaviour it changes is the expression itself, and
the only engine change is §H.8.1's bug 1.

#### H.8.5 The display

**`intensity` is stored 0-100 and displayed 0-10 (`intensity / 10`, one decimal), computed at render, never stored a
second time.** 0-10 is the validated instrument's range, so the number the operator reads is comparable to the
literature; 0-100 is the registry's grid, so the number the engine stores is comparable to every other dimension. A
second arg (`intensity10`) would be the two-sources-of-truth defect in its purest form.

### H.9 Honest limits

#### H.9.1 The formula models one component of the experience, and the ORS is the proof

Mah & Binik's scale has a sensory half (six components, intensity among them) and a cognitive-affective half (affection,
intimacy, ecstasy, transcendence). §H.3's expression is a model of *the sensory half's intensity component plus a
four-point nod at the other half* — the `bond` term. So the design can say **how much**, and it can say **what kind**
(`type`), and it cannot say **what it meant**. A finish at 60 with a husband she loves and a finish at 60 with a man she
will never see again are the same number in the journal, and the difference lives in the affect writes the beat carries
(`guilt`, `thrill`, `attachment`) and in the prose — not in this number. **That is why `bond` is only worth 4 points:
making it worth 20 would be pretending the formula measures the thing the ORS says it does not.**

#### H.9.2 The size effect is conditional and second-order, and the design says so in three places

(i) The research supports "larger **can** help women who are vaginocervically responsive", not "larger is better": the
term is multiplied by her trait and structurally absent from clitoral variants, so a large man with a woman at 15
responsiveness is worth 1.5 points. (ii) Technique, angling and rocking are cited alongside size, so the skill block (14)
out-weighs the size term (10) — and in the worked example the size term is under 3 of the 28.5-point gap. (iii) Most
women do not orgasm from penetration alone, which is why the penetrative family is one of four and why the clitoral
routes carry their own tiers rather than being a lesser version of the "real" one. **What the design deliberately does
not do:** let size dominate, even though the operator's framing would justify it. If the operator wants that, §H.6's
last two paragraphs price it.

#### H.9.3 Three things the tier table cannot tell the model, and should not

**(a) Pain.** The 513-woman study lists pain among the qualities of orgasm; a dyspareunia beat is a *contract* about what
hurts, not a low `intensity`, and folding pain into the scale would make "it hurt" read as "it was small". Pain lives in
the boundary/hard-limit machinery (§A.7) and in prose. **(b) Dissociation.** "She goes away" is not `overwhelm` (which is
*more* experience, not less): `Enduring` is already refused by §A.7's gate for exactly this reason, and a low-intensity
finish with an absent woman is a *state* problem (oversensitivity, self-regard, coercion), never a tier. **(c) Bonding.**
The aftermath — what she feels about him afterwards, whether she wants him again — is §E's business (milestones, basins),
not H's; H records the event, and the door milestone (§E.2) stays the thing that changes her. Modelling any of the three
inside `intensity` would make one number carry three axes, which is the mistake §H.1 exists to prevent.

### H.10 How a rendered session would prove it

**The deterministic proof (CI, no provider key).** One fixture, two states differing **only** in the partner's five
dimensions and the dyad's acquaintance values, evaluating the tier band tests:

| assertion | expected |
|---|---|
| Ken, `vaginocervicalResponsiveness` 70 | intensity **50.6**, tier `normal`, type `vaginal` |
| Dean, same wife, same night | intensity **79.1**, tier `eyes-rolled`, type `blended` |
| the gap | **28.5**, and it crosses two tier boundaries |
| Ken, responsiveness **15** | **48.7**, `normal` |
| Dean, responsiveness **15** | **73.3**, `strong`, and the `blended` variant is **ineligible** (§H.5's gate) |
| the size term's contribution | falls from 2.41/5.15 to 0.52/1.10 (≈ −79%) in both directions |
| the wrong tier can never be selected | at 79.1 no `normal`/`strong` variant's band test passes; at 50.6 no `eyes-rolled` one does |

The fixture binds `other` to the husband, which the engine permits — the finish family's `other` role is not restricted
to a named character (§C.2 gives it "wife + other, both render"), so only the *scenario's cast* keeps him out of that
slot. That is why the contrast is proven here rather than in a session: **the shipped scenarios stage intimacy with the
other man only** (the ladder's roles are `wife + other`, §A.2), and a husband-slot run needs a scenario the pack does not
have. Recorded as the honest boundary of the session-level claim.

**The rendered proof (operator machine), after §D.1's recipe.** `drama-create` with `--max-steps 60`, the pinned
dimensions of §D.1, then both analysers. What each must show:

1. **A her-finish fact with the three args**: `finish(a=wife, b=other, act=penetrative, place=Inside Her, intensity=…,
   tier=…, type=…)`.
2. **The prose matches the tier**: the `eyes-rolled` markers present (twelve to fifteen contractions *as felt*, arching,
   clawing, breath stopping, eyes unfocused, the beat before speech) and the `normal` disqualifiers absent.
3. **The tier is not a free choice**: a beat where the band test puts her at 60 selects a `strong` variant and its
   contract, and the panel shows the `overwhelm` variant failing on `preconditions` (§D.5's existing visibility).
4. **The low band is reachable**, or `faint`/`weak` are dead content: the "Rarely orgasms" control of §H.6 computes 34.7
   and must select `weak`; if it selects `normal`, the formula is bottom-heavy and `base`/`D`/`E` need reducing.
5. **The conditional trait is load-bearing in a run too**: two runs differing only in `vaginocervicalResponsiveness`
   (pinned 70 vs 15) must show the `blended` variant disappearing from the candidate list in the second.

**Analyser additions (named, additive, transcript-only):**

| tool | addition |
|---|---|
| `tools/analyse-drama-session.ps1` | a `--- her finishes ---` section after `--- escalation ---` (`:99-104`): per `finish` fact with `a=wife`, the beat, `type`, `intensity`, the derived 0-10, `tier`, and the gap to her previous finish. Plus a `T` marker in the sequence block (`:127-130`) for a beat that committed one |
| `tools/analyse-drama-prose.ps1` | per her-finish beat: the tier's required markers found/missing, and the neighbouring tier's disqualifiers absent. It already holds the beat text and the `facts` line (`:56-70`), so no new parsing; the marker table is generated from `Vocabulary finish-tiers` and a test asserts the two are equal, the §B.6 pattern |
| both | a `tier == band(intensity)` assertion (§H.7) — the one check that keeps the redundancy honest |

**The marker check inherits the prose analyser's own rule** (`:16-29`): a word that is also ordinary furniture of a room
is counted only when the beat already carries an unambiguous term — "shaking" can be a floorboard, so it counts at a
finish beat, not at a party beat. Without that rule the check would pass a beat where "the door was shaking".

### H.11 The evidence this section rests on

Read before the design, and cited so the next reviewer can re-check the claims rather than the rhetoric.

| What it grounds in §H | Source |
|---|---|
| the **scale**: a validated 0-10 visual analogue of subjective orgasmic intensity, 0 = no orgasmic perception, 10 = the maximum experienced — §H.1, §H.8.5 | Orgasmometer-F, PLOS ONE: https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0202076 |
| the **second axis**: orgasm experience has a sensory dimension (six components, intensity among them) and a cognitive-affective dimension, measured with adjective pairs — §H.1, §H.9.1 | Orgasm Rating Scale (Mah & Binik): https://scales.arabpsychology.com/s/orgasm-rating-scale/ |
| the **route ordering**: clitorally-and-vaginally-activated > vaginally-activated > clitorally-activated, measured with the Orgasmometer — §H.5's `ROUTE` constants | Nature (2024): https://www.nature.com/articles/s41443-024-00999-z |
| the **type adjectives** (513 women): clitoral sharper/easier/more controllable/shorter; vaginal deeper/longer/wilder/more connected; blended more intense/fuller; whole-body out-of-body; cervical deep and calm; anal strongest for some; G-area; non-genital; **and the same type spanning "almost disappointing" to "all-consuming"** — §H.1, §H.5, §H.4.2 | PMC: https://pmc.ncbi.nlm.nih.gov/articles/PMC10903554/ |
| **why size is conditional**: women with greater vaginocervical responsiveness prefer longer penises — §H.2.2, §H.9.2 | J Sex Med 2013: https://academic.oup.com/jsm/article-abstract/10/11/2875/6940369 |
| **why size is second-order**: a ~15% reduction in penetration depth cost ~18% of overall pleasure, with angling and rocking technique cited alongside size; most women do not orgasm from penetration alone — §H.3.2 (F vs G), §H.9.2 | BJUI: https://bjui-journals.onlinelibrary.wiley.com/doi/pdf/10.1111/bju.15502 |
| the **markers** the tiers require: rhythmic contractions of the outer third of the vagina / pelvic floor at ~0.8 s for 2-4 s or longer, myotonia, sex flush, hyperventilation, systolic rise ~20-60 mmHg, nipple/areola tumescence — §H.4's table | ScienceDirect topic: https://www.sciencedirect.com/topics/biochemistry-genetics-and-molecular-biology/orgasm |

---

## Appendix — evidence index

| Claim | Evidence |
|---|---|
| no `Scene`/`Encounter` object; the only terminus is the session closing | `FIT` §4.1; `CompletionCheck.cs:37-48,99-140` |
| a fact's args are a string or a decimal; booleans rejected at effect commit and extraction | `CelEffects.cs:175-178`; `ExtractedFact.cs:339-365` |
| partial fact patterns match (every named arg, rest ignored) | `AgendaStoryletConverter.cs:170`; `StateCelView.QueryFacts` |
| `count`/`exists`/`since(none:)`/`clamp`/`min` exist | `CelFunctions.cs:51-92` |
| a missing agent dimension throws `DRAMA-CEL-003`; the selector does not catch it | `StateCelView.cs:48-57`; `StoryletSelector.cs:312-326` |
| the ladder's willingness gate: resistance ≥ 0.80 → ineligible | `LadderConverter.cs:271-313` |
| ladder entry requires the immediately preceding code + 10 minutes | `content/drama/Storylet/ladder.4a.md` payload |
| the ladder relocates to `private` from `1b` | 31 ladder payloads with `"relocation":"private"` |
| ladder cooldown is `{steps:1, tag:'ladder'}`; duration 15-40 | `ladder.4a` payload |
| ladder bands: `[content level, level+2]`, stage→level table | `LadderConverter.cs:636-696` |
| `mustIncludeByRung` is per resolved rung | `Storylet.cs:37-52`; `ContractBuilder.cs:1352-1360` |
| `mustNot` fires only when every content word appears; `mustInclude` only when none does; words ≥ 4 letters | `DeterministicVerifier.cs:555-627,823-849` |
| `verifier.default`: mustNot on, mustInclude off | `content/drama/VerifierPolicy/verifier.default.md` |
| basin = first matching predicate in payload order | `ArcRecognizer.cs:217-228` |
| `arc.affair` `hidden-ongoing` = `count(intimacy-step) >= 3` | `content/drama/ArcRecognizer/arc.affair.md` |
| `arc.sanctioned` milestones/basins (and no `hidden-ongoing`) | `content/drama/ArcRecognizer/arc.sanctioned.md` |
| tendency bundles are tag weights only | `content/drama/TendencyBundle/tendency.stag-vixen.md`; `TendencyBundle.cs` |
| the six attributes are descriptive strings, catalog arrays | `PhysicalAttributes.cs:130-150`; `PhysicalAttributesCatalog.cs:511-609` |
| they are rendered into the scene prompt | `DramaScenePromptBuilder.cs:485-503` |
| blank is "not decided", not average | `PhysicalAttributes.cs:27` |
| genesis assembles dimensions from preset ranges | `GenesisDraftBuilder.cs:393-457` |
| one drift rule per owner; per-hour scaled by elapsed hours | `content/drama/DriftRule/drift.affect.arousal.md`; `DriftApplier.cs:198-221` |
| `EndsEncounter` is declared and read by nothing | `Storylet.cs:23`; repo grep = declaration + editor fields only |
| the panel shows facts with args and candidate failures, no rung | `DirectorPanelView.cs:78-91,138-170,244-311` |
| the analysers know no finish | `tools/analyse-drama-session.ps1:99-131`; `tools/analyse-drama-prose.ps1` |
| 25 beats reach `1g`; pack `1.2.2` has two hashes | `ESCALATION-EVIDENCE-2026-11-19.md:4,9-53` |
| live three rows are a tier collapse; 54/27 archived | `FIT` §1.6; `FinishingMoveMatrixSeedService.cs:71-107` |
| three incompatible band partitions | `FIT` §1.7 D1-D2; `FinishingMoveBandMatcher.cs:92-110` |
| no `band()` function; bands are a reading | `FIT` §2.1; `DIMENSION-BANDS.md:3,782-799` |
| no storylet moves the other man's arousal | verified: 0 hits for `agent(other).affect.arousal` in `content/drama/Storylet` |
| no storylet writes a finish/orgasm fact | verified: 0 hits for `fact('wife-orgasm'`, `fact('orgasm'`, `fact('sexual-release'`, `fact('cum-on-face'`, `fact('encounter-completed'` |
| attribute→dimension precedent (Desire/SelfRespect/Dominance) | `EventTypeConverter.cs:24-32` |
