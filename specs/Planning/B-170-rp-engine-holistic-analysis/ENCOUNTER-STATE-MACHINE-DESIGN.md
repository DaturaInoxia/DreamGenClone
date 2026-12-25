# The encounter state machine — design

**Status: design discussion, 2026-12-06 (rev 8 — the act never owns a finish; the finish is its own beat; the
manager ensures the act is chosen (§12); the §11 acceptance force is superseded). No code.**
**The one-page encounter model, for correction before any code:** [`ENCOUNTER-MODEL-ONE-PAGE.md`](ENCOUNTER-MODEL-ONE-PAGE.md).
The problem it answers: the encounter does not reach its finish → resolve → return; the wrong beat can take the
post-finish slot and can close the scene itself.

**Operator rulings (2026-12-05, binding):**

- **A — a prose orgasm is recorded but does not finish the act.** *"if the prose has an orgasm fine it can and should
  be recorded, it should not finish the act."* The `finish` record stays; it is **non-terminal** when it comes from
  prose on a stop-at-act beat. It does not close the act, the ladder or the scene. The **planned** finish is the
  terminal one.
- **B — the next act is any sex act.** *"the next sex act should be any act position, no reason it cant eveny go to
  blowjob or handjob ... they are have sex now do SEX ACTS."* The ladder's order and the "no backwards" rule are not
  gates. The act's own state gates (arousal, boundary, place, limits) decide; the only ordering left is anti-repeat.
- **C — give the finish-in-act a place.** *"SO GIVE IT A PLACE"* — the missing `place` is a one-line content/engine
  fix, not a design question. Every **terminal** finish carries the move's place.

These supersede the rev-3 framing: U-1 is no longer "refuse the finish" but "record it non-terminal"; U-3 is not an act
fix but the **finish model** (the act owns no landing); and the phase's `finish` is the **planned** finish, not any
orgasm.

**The three open questions, ruled (2026-12-06):**

1. **Anti-repeat** — the next beat cannot repeat the act just played; any lower or different act is legal.
2. **No floor** — a new scene may start lower than the last scene's code; the D-158 opening floor is retired (his
   refractory stays — it is a state, not a ladder order).
3. **Empty set** — journal it (the phase and the gate that zeroed it) and fall back to the best non-act; do not
   hard-fail the step.

---

## 1. The evidence (session `abb4649d`, steps 25–27) — corrected from the journal

The first version of this section read two committed beats and concluded that the encounter was still in progress and
that the ladder went backwards. The journal does not support that reading. **His finish committed at step 25, on a
`stop-at-act` beat, with `Provenance: Prose`.** The journal's fact is real. The two readings are not competing diagnoses — they describe the old code and the ruled
one:

- **under ruling A (the rule now)**, the prose orgasm is recorded **non-terminal**; step 26 stays `escalating`, and
  the missing beat is any next **sex act** (ruling B) — the escalation reading;
- **in the current code**, the fact is terminal; step 26 is `finish`, and the missing beat is the **resolve** — what
  the journal shows today.

The current code's terminal reading is the defect; the record itself is not. The step-26 flirt is the missing
finish-resolve *of the current code's state*, not evidence that the escalation model was wrong.

| step | committed | the scene | the facts that matter |
|---|---|---|---|
| 24 | `brief.slip-away` | scene 1 closed; kind private | the slip-away / the cover |
| 25 | `act.penetrative.lap` (attempt 1 `DRAMA-VER-001`; attempt 2 committed) | **opens scene 2**; kind brief, budget 2, rung 5 | `intimacy-step 8f`, `scene-open{scene:2, loc:bunkie-one}`, `act-in-progress 8f` (Engine); **`finish{place:inside-her, scene:2}` — `Provenance: Prose`** |
| 26 | `om.flirt` | scene 2 **open**, kind brief | chosen `om.flirt`; `advance-refused` (Engine) + `boundary-asserted` (Prose) → **`scene-close{reason:declared}`**, `act-closed{how:scene-closed}` |
| 27 | `finishresolve.body.clean` | scene 2 **closed** | `finish-resolved{how:clean}` (Engine); the full pool: `pussy.clean/hold/leak` ineligible (`preconditions`), `body.clean`/`body.leave` eligible |

**The branch, from the facts.** In the current code the phase at step 26 is **`finish`**, not `open`/`escalating`
(ruling A makes it `escalating`, because the prose orgasm is recorded non-terminal):

- the finish closes the ladder (`LadderPolicy.Deny` → `ladder:closed-by-finish`), so no act is legal — the current
  behavior that ruling A removes (the orgasm is recorded, non-terminal);
- the finish is **unresolved**, so the beat belonged to the resolve. The **pussy** resolve family — the one for a
  finish `inside-her` — gates on `Creampie` / `In Ass`; no `finishresolve.*` entry names `inside-her`, so the family
  that must follow a creampie could not match;
- the only nominated beats were `wife.keep-distance` and `om.flirt`; the flirt's `falls-flat` wrote
  `advance-refused`, the prose wrote `boundary-asserted`, and `SceneBoundary.CloseReason` turns either into
  `declared` — **the flirt ended the encounter**, one beat after his finish;
- the resolve arrived at step 27, after the close, and it was the **body** family, matched by the **scene-1
  `Pull-out` finish** (step 11), not by the step-25 `inside-her` one. The place predicates are session-scoped while
  `beats_since(fact('finish', {}))` reads the newest finish, so the night resolved a **body** residue after a
  **creampie**.

The observed order is **finish → flirt → declared close → late, wrong-family resolve**, not *act → drift*. The full
evidence and the queries are in `artifacts/analysis/abb4649d-step25-26-encounter-branch.md`.

### 1a. The three findings, as ruled

**U-1 — the prose orgasm (ruling A).** The writer put his orgasm on a `stop-at-act` beat; the engine keeps the fact
("the prose wins the RECORD", `DRAMA-EXT-014`) so the reader's page is the record. **It is non-terminal**: it does not
close the act, the ladder or the scene. The contract violation remains a deviation; the **planned** finish is the
terminal one. The current code treats the fact as terminal (`LadderPolicy` → `ladder:closed-by-finish`), which is what
turned step 26 into a resolve with no eligible resolve; the ruling removes that transition.

**U-2 — the finish-place vocabulary (small fix).** One vocabulary for the terminal finish's move, the `place` arg and
the resolve family (`inside-her` ↔ `Creampie`/`In Ass`); scene-scope the resolve's place predicate so an older finish
cannot satisfy it. A content/reader fix, not a phase question.

**U-3 — the finish is its own beat, not an act property.** A finish is a separate event with its own terms (where it
lands, who controls it, her receptivity, the facial); a finish on the tits can follow a handjob, oral or penetration, so
no act may own a landing. `act.penetrative.pounding` and its three register variants were the violation: a
`finish-in-act` act whose authored `finish` effect stamped **his** finish — and at session `abb4649d` step 42 the page
showed only **her** climax, so the engine minted a finish the prose never wrote, and the one-finish rule then dropped
her climax. **The act is now stop-at-act and writes no finish.** Her climax in the act's prose is recorded
non-terminal (ruling A); **his** finish is the next beat, written by the finish renderer (the finish model). The act's
contract says so: show the act; her climax may happen and is recorded; do not write his finish.

**What the night becomes under the rulings.** The prose orgasm at 25 is recorded as non-terminal; step 26 stays
`escalating`; ruling B makes any sex act legal (a blowjob or handjob after penetration included); the flirt is not a
candidate while the act is in progress; a sex act plays; the **planned** finish ends the encounter, with the engine's
place; the resolve follows. While the act is open, no sex act being state-legal is a gate defect, not a state to
design for.

### 1b. The evidence gap (and why the first reading was possible)

The step-26 `EligibilityJson` holds **one** candidate (`om.flirt`) and `DramaEligibilityThin` reports "only 1
eligible". That is the **pinned re-selection** report (the agent director re-selected `om.flirt` via
`PickedStoryletId`), not the baseline pool — and the orchestrator journals that report. The baseline must have held
at least two eligible beats (the director proposed two different storylets), so "thin" is an artifact. The design
therefore cannot use the journaled eligibility at a re-selected step as its evidence; the fact sequence is the
evidence.

---

## 2. The encounter's phases

```
none
  -> open          (the first sex act; a planned finish opens its own scene too)
    -> escalating  (any later sex act — the ladder orders, it does not gate)
      -> finish    (the PLANNED finish; a prose orgasm is recorded there but stays non-terminal)
        -> resolve (the residue/cleanup)
          -> return (the composed return)
    -> interrupted (a genuine interruption)
      -> resolve
        -> return
    -> satiety | declared | separation   (a typed close — no resolve/return)
```

`finish` is reachable directly from `open` (a finish on the opening rung), and the `satiety`/`declared`/`separation`
arms are the scene's typed closes, not a phase. **The `finish` phase is the terminal event**, not every orgasm (ruling
A).

The phases are **derived from the committed facts**, never stored (the A-38 rule: no cursor, no progress state; a
fresh run and a replay agree). The revised derivation — with the fact that ends each phase and the pair/scene scope;
the old table conflated one orgasm with the terminal finish and left three of the four close reasons
unrepresented:

| phase | derived from |
|---|---|
| `none` | no sex act/terminal `finish` for the pair in the open scene (or the pair's last scene closed) |
| `open` | the first sex act of the scene (any code); a planned `finish` opens the scene it caused (`SceneBoundary`) |
| `escalating` | any later sex act in the same scene (any code); a **non-terminal** prose orgasm is recorded and stays in this phase |
| `finish` | the **planned/terminal** `finish` (the planned finish or `finish-in-act`); a non-terminal prose orgasm does not enter this phase |
| `resolve` | a **terminal** finish with no `finish-resolved` after it (`SceneSelectionContext.FinishUnresolved`) |
| `return` | resolved, not yet returned (`FinishReturnPending`; `aftermath{kind:return}`) |
| `interrupted` | `scene-close.reason = interruption` (a `discovered`, a **Public** `near-discovery` recording `how: saw`; a Covert/Private watcher near-discovery is risk/knowledge only — D-553) |
| — | `satiety` / `declared` / `separation` are close **reasons**, not phases: each ends the scene |

Every row is per **pair and scene** (the `scene-open` names `a,b`; a group scene names a third participant); a
session-global phase would let one pair's finish suppress another pair's scene.

---

## 3. The two options

### Option 1 — the manager owns the phase

`EncounterManager`/`EncounterIntent` computes and holds the phase and enforces the legal next phase.

**Pros:** one authority (the phase, the intent, the pick together); the manager can enforce the next phase directly;
fewer components.

**Cons:** the manager becomes a state machine with a held phase — the *"no progress state"* rule (A-38) is broken or
bent; the phase is only visible to the manager (the selector/panel/completion can't read it); the manager's designed
role (the intent/conditions/pick) is blurred.

### Option 2 — a separate reader the manager consumes

A small pure reader (`EncounterPhaseReader`) derives the phase from the committed facts; the manager and the selector
**read** it. The manager stays the intent/conditions/pick.

**Pros:** the phase is derived from the facts — replay/fresh-run agree, no cursor (A-38); the reader is pure,
unit-testable, and reusable by the selector, the panel, the completion, the summary, the headless sim; the manager
stays the intent/conditions; the phase is one source, not duplicated.

**Cons:** two components to wire (or one field on the existing `SceneSelectionContext`); the reader must be **used**
somewhere or the encounter still drifts — and *how* (a filter, a share, a route) is the open decision (decision 3),
not a property of the reader.

---

## 4. Evaluation against the system's goals

The goals (`DRAMA-ENGINE-INTENT.md`): the encounter is the goal; the people/state drive; the manager decides; the
gates are routes; the state is the truth; no script; the arcs/state are derived, not stored.

- **the derived phase is required** — the A-38 rule means the phase must be read from the facts, not held. Option 2
  satisfies it; Option 1 either stores it (forbidden) or recomputes it (so the "ownership" is cosmetic).
- **the manager's role is the intent/conditions/pick** — Option 2 keeps it; Option 1 blurs it.
- **the rulings simplify the phase** — A makes the prose orgasm non-terminal (the phase stays `escalating`); B makes
  any sex act legal (no next-code); the phase's `finish` is the **planned** finish. The remaining work is to prove the
  invariant (an open encounter always has a sex act); the phase is a derived report/share (decision 3), not a new
  defect layer.
- **the mechanism already exists in part** — `SceneBoundary.PairState` (open/close and the four close reasons),
  `ActContinuity.Open` (the act in progress), `SceneSelectionContext` (`IsOpen`, `PairTogether`, `GapActive`,
  `FinishUnresolved`, `FinishReturnPending`, `ActsLanded`, `ActBudget`, `FinishPending`) and the finish/resolve/return
  **reservations** already derive and use most of the phase rows. A fifth reader that does not extend these will
  disagree with them; the reader's home is the existing `SceneSelectionContext` (decision 4).
- **the other consumers** (the panel, the completion, the summary, the headless) all want the phase — a separate
  reader serves them; a manager-owned phase locks it away.

**Conclusion (rev 4): Option 2 is the right shape, and the rulings reduce the phase to a report plus one route.** The
phase is derived from the facts; whether it also **filters** is the operator's decision (decision 3), because a filter
is a veto and the intent page allows only the genuine boundary/limit/consent as a hard no. The review's recommendation
is a share/reservation plus the invariant (decision 2), not a new exclusion layer.

---

## 5. The mechanism (the pool constraint)

While an encounter is open, the mechanism **would constrain** the candidate pool by the phase — the *how* (a filter,
a share, or a route) is decision 3:

| phase | the legal next beats |
|---|---|
| `none` | anything (the encounter has not begun) |
| `open`/`escalating` | **any sex act** the state admits (any code; the act's own arousal/boundary/place/limits gate it), the terminal finish (if legal), or a genuine interruption. A seduction/flirt is **not** legal while the act is in progress. |
| `finish` (terminal, unresolved) | the resolve beats. The terminal finish carries the move's place and the resolve family covers every place (U-2), so an unresolved finish with no resolve is a **content gap — a defect**, not a fall-through |
| `resolve` | the return beats |
| `return` | the encounter is closed — ordinary play resumes |

**The invariant.** While an encounter is open, **at least one sex act is legal**. An empty set is not a state to
design a fallback *for*; it is a defect in the gates (the terminal-finish transition, the backwards rule, the envelope,
a cooldown). When it happens the engine **journals it** with the phase and the gate that zeroed it and **falls back to
the best non-act** (ruling 3), so the session continues — but the journal names it as a gate defect. The only legal
exits are **facts** — the terminal finish, an interruption, or a typed close (`separated`/`satiety`/`declared`) — never
a silent fall-through. This is ruling B, and it is why `abb4649d` is a defect and not a design case: the flirt was legal
only because the terminal finish had zeroed the sex acts.

---

## 6. The open decisions

1. **the phase names/semantics** — confirm the revised seven (none/open/escalating/finish/resolve/return/interrupted)
   and the fact that ends each; the `finish` phase is the **terminal** event (ruling A), and the four close reasons
   (`separation`/`satiety`/`interruption`/`declared`) are terminals, not the interruption alone.
2. **the invariant (ruled 2026-12-06)** — while an encounter is open, at least one sex act is legal; an empty set is a
   defect to eliminate (A/B + the gate audit), not a state to design for. **Ruled:** journal it with the phase and the
   gate that zeroed the set, then fall back to the best non-act; do not hard-fail. The only legal exits are facts: the
   terminal finish, an interruption, or a typed close.
3. **the pool constraint's scope** — the manager's check, the selector's eligibility, or a **share/reservation**.
   A hard filter is a veto on the pick and sits against the intent page's "only boundary/limit/consent is a hard
   no"; the review recommends the share plus the invariant. Operator decision.
4. **the reader's home** — not a new reader: extend the existing derived `SceneSelectionContext` (it already carries
   the open scene, the act budget, the finish flags and the reservations) and reuse `SceneBoundary`/`ActContinuity`.
   Pair-and-scene scope, not session scope.
5. **ruling B — the ladder: any sex act** — the act's own gates decide; drop the "no backwards" rule (a blowjob or
   handjob after penetration is legal); **the only ordering is the next-beat anti-repeat** (the act just played cannot
   be drawn again). **Ruled:** the D-158 opening floor is retired (a new scene may start lower than the last one); the
   refractory stays. A flirt/seduction is never legal while the act is in progress.
6. **ruling A — the non-terminal finish** — the fact shape (`terminal: false` / `in-act` on `finish`, or a separate
   `orgasm` fact), and every reader that must ignore it: `LadderPolicy.Deny`'s `sceneFinished`,
   `HasHisFinish`/`FinishPending`/`FinishUnresolved`, the refractory and the arcs. The `ladderClimax` deviation
   stays (the prose is the record) but no longer ends the act.
7. **the small fixes** — U-2 (one finish-place vocabulary and a scene-scoped resolve predicate) and U-3 (the finish
   model: the `finish-in-act` act writes no finish; the engine's finish-move path stamps place/control/receptivity).
   Content/reader work, not design decisions.
8. **the pace decisions** — see §7/§8: one urgency source, one budget source, and no clock/duration rule without a
   ruling.

---

## 7. The pace: quick and brief vs slow and long

The encounter's **window** (the scenario's available time) is the pace control. The phases do not change; the
**budget and the urgency** scale them.

**Rev 4 note:** the bands below are the proposed target, not the current state. The authored `ActSituation` budgets
are `open` 0, `facade` 2, `brief` 2, `private` 3; the window does not scale them today. `EncounterIntent.Urgency` in
the code is derived from proximity, not from the window's remaining fraction, and the scene boundary's rule is that
the clock never decides a close — so §8.3's duration rule is a new mechanism, not a restatement.

| the window | the act budget | the escalation |
|---|---|---|
| **a few minutes** (the quickie/the supply closet/the 10-minute slip) | **1-2 acts** — the entry -> one act -> the finish | fast: the acts are chosen for speed (the grind/the handjob/the quick penetrative), the finish follows almost immediately, the resolve is minimal, the return is quick |
| **an hour or two** (the party/the long evening) | **3-4 acts** | the ladder runs: the warm-up (the grope/the grind), the oral, the penetrative, the finish — the acts get their beats |
| **several hours/the night** (the weekend/the whole night) | **5-6 acts** | the slow burn: the acts, the interruptions, the talk — the encounter can pause and resume; the resolve/the return are unhurried |

**How it is driven:**

- the **timeframe/scenario** sets the available window; the **scene kind** (`ActSituation.ActBudget`) carries the act
  count — so the window **selects/scales** the kind's budget, not a fixed number;
- the **urgency** (`EncounterIntent.Urgency`) should be the window's remaining fraction — a short window raises the
  urgency, which raises the finish's salience. The current `EncounterIntentBuilder` derives it from proximity
  (1 / 0.9 / 0.7 / 0.5); one source must be chosen (decision 8).
- the **intensity** (the timeframe's `IntensityEnvelope`) widens/narrows the acts' band fit — a short window can jump
  to a higher rung because there is no time for the slow climb;
- the **interruption** (the husband/the party) gives the short encounter its tension and the long encounter its pauses.

**The consequence:** the state machine's phases stay the same; **the window spends the budget** — the short window
makes `open -> escalating` brief (1-2 acts) and the finish immediate; the long window makes `escalating` long (the
acts, the pauses, the interruptions) and the finish earned.

---

## 8. What the pace design is missing (the hard half)

The budget/urgency/pace rules are the easy half. The hard half:

1. **The window caps the acts; the state decides whether they are legal.** A few minutes with a cold wife produces **no
   acts** (the arousal gate is not met), not a quickie. The short window needs the warm-up to be **compressible** or the
   window to be **elastic**, or the "quick encounter" stalls.
2. **The interruption is the point, not the exception.** A short window's tension is the **risk** (the husband/the
   party). The interruption must be scheduled against the window (the party's timetable/the timeframe's schedule) and
   must be able to **abort** the encounter mid-act (`interrupted` -> resolve -> return). The phase table has the exit;
   the content must make it likely.
3. **Time is not a counter.** The budget counts acts; the **clock** is the window. An act takes its `duration`; a
   "few minutes" scene with a 15-minute act overruns its own window. The short window must constrain the acts'
   **durations**, not just their count. But the scene boundary's own law is that the clock never decides a close, so
   a duration constraint is a **new mechanism** and needs a ruling (decision 8).
4. **The same scene kind has one `ActBudget`.** The window must **scale** it, but the payloads are fixed (`open` 0,
   `facade` 2, `brief` 2, `private` 3 — not "0-6"), so scaling is a new authored field or a ruled mapping.
5. **The warm-up is the whole point.** The short window cannot show the warm-up, so the encounter must either **start
   warm** or the window must be longer than the warm-up — otherwise the ladder's first rung never opens.

---

## 9. Ledger

This document has no backlog id yet. When the discussion closes, assign the next free id and add the item to
`DRAMA-BACKLOG.md` plus the §2/§4 line in `HOLISTIC-STATE-2026-11-29.md` (AGENTS.md: "not logged = not done"). The
evidence for rev 5 is `artifacts/analysis/abb4649d-step25-26-encounter-branch.md`; the queries are in
`artifacts/tmp/abb-*.sql`.

---

## 10. Implementation status (2026-12-06, steps 1–2 core)

- **A — non-terminal orgasm.** `FinishTerminal` (Domain/Journal) reads the `in-act` argument; the ladderClimax path
  adds it to the kept prose finish; `sceneFinished` (selector), `FinishUnresolved`/`FinishReturnPending` (terminal-only
  `NewestFinishOf`), and `HasHisFinish`/`FinishPending` ignore it. The refractory still reads every finish.
- **B — any sex act.** `LadderPolicy.Deny` now refuses only the **act just played** (next-beat anti-repeat); a lower
  rung is legal. The D-158 opening floor (`DenyOpening`) is removed; the refractory stays.
- **C — the act never owns a finish; the finish is its own beat.** `act.penetrative.pounding` **and its three register
  variants** (`hesitant`/`hungry`/`performative`) no longer write a `finish` effect and are **stop-at-act**. Their
  contract says: show the act; **her** climax may happen and is recorded (non-terminal, A); **his** finish is its own
  beat (the finish renderer / finish model). `ActRegisterConverter` no longer sets a stop point for them (the `StopPoint`
  field remains for any future beat that declares one). The `finish-in-act` engine path is therefore unused by the act
  library; the finish renderer writes the finish from the move catalog. `watch.confront` is a watcher/discovery beat, not
  an act, and keeps its authored finish.
- **E — a non-act theme beat cannot take an in-act beat** (2026-12-06, the step-43 read). The continuity pass exempted
  the whole live-theme family, so `reawaken.attention-lands` (a social theme beat) could play while an act was open.
  It now uses `IsSexAct` — a ladder/finish beat, a `content:display` (exhibitionism) act, or any beat whose own effects
  write an `intimacy-step` — and no longer exempts a social theme beat. Genuine interruption families stay exempt.
- **D — the scene's end is reserved before the story passes** (2026-12-06, session `abb4649d` step 43). The finish /
  finish-resolve / finish-return reservations ran **last**, after the thread/theme/continuity/alternation/rotation
  passes. The step-43 journal shows every resolve beat ineligible: `thread:escalation` excluded `body.leave` and
  `pussy.clean/hold/leak`, `body.clean` was on its 99-step cooldown, the facial/mouth places did not match, and `return`
  needed the husband — so a live `wife-reawakening` theme beat (`reawaken.attention-lands`) played instead of the
  aftermath. The three reservations now run **before** those passes. `SceneThreadTests` + `FinishReservationTests`
  **59/59**, including `AFinishResolveBeat_SurvivesALiveEscalationThread_AndIsReserved`.
- **F — her climax is recorded** (2026-12-06, ruling A). `FinishAliasFolder` no longer drops a release alias when no
  finish of the **same finisher** exists: it is kept as its own fact. On a finish beat it folds an alias only into a
  finish by the same finisher, so a her `wife-orgasm` is not swallowed by the plan's his finish (the step-42
  `continue`). `FinishAliasFoldResult.Kept` carries the record note; the orchestrator resolves the planned finish's `a`
  role through the plan's bindings. The same-finisher fold still prevents a duplicate finish fact.
- **Tests:** the alias/finish/ladder/reservation/pack/register classes — **140/140** green (including the rewritten
  `FinishAliasFolderTests`). A separate theme run stays 190/194 with the four pre-existing theme reds.
- **Pack manifest + seed:** rebuilt and seeded into the dev DB — `drama-core@1.9.44`, hash `256f483d…`,
  `inserted=0 upgraded=4 skippedOperatorEdited=1` (the pounding base + three register variants). The dev DB now serves
  the new pack for **new** sessions; the old `abb4649d` session pins the old versions. The running app is still the
  **23:58 runtime copy** (`artifacts/runtime/web/20261205-235654`), so a republish/restart and a new session are
  required before the code changes are live.
- **Full Drama suite (the A/B build; not re-run after the C/D/E/F changes):** 138 failed / 2,362 passed / 94 skipped,
  host crash at 5m12s. The sampled failures are pre-existing (manager soft conditions, pack/fixture drift, pinned
  selector, intensity) and the repo carries the documented D-132 debt; no clean baseline exists in this shared tree, so
  the full-suite delta is **unproven**. The directly affected classes are green.
- **Still to do:** the act-choice plan (§12; §11's acceptance force is superseded), the empty-set journal + best-non-act
  fallback (ruling 3; the fallback exists, the `ActChain` is the journal but the pinned re-selection still overwrites the
  baseline report), the resolve's scene-scoped place, the app republish + a new session, and a night.

---

## 11. How to do this — proposition accept → accepted phase → forced act

> **Superseded by §12 — not the implementation plan.** It fires only on a landed proposition; the observed step-26/23
> failure is the choice (an eligible act was on the table and the non-act was picked). The acceptance force is a second
> mechanism on top of the choice; the one plan is §12.

> The smallest real fix: wire the proposition's `lands` outcome to an `accepted` phase, and have the manager force the
> act on the next beat. Without that, no amount of additional gates will make the acceptance mean the encounter.

### 11.1 The gap, measured

`om.proposition` (`content/drama/Storylet/om.proposition.md`) is a `Disclosure` check. Its `lands` outcome writes
`asked`, `desire-spoken`, `+6 wife.arousal`, `+4 other.tension`, `endsEncounter: false`. It writes **no** state that a
selector, manager or scheduler consumes: the wife's yes is a warm-up fact. The next beat is then chosen by the same
weighted auction as before — session `2d7b6513` steps 8, 23 and 26: at 23 the wife offers `act.oral.her` at 0.5683 and
the other's `om.flirt` wins at 0.5787; at 8/26 the proposition falls flat and the encounter never starts.

`EncounterManager.Check` (`EncounterManager.cs:80-85`) returns `Allowed = true` for **every** non-act beat and returns
no `IntentMatch`; the manager is a gate for acts, not the owner of the phase. `AgentDirector` records the verdict's
`IntentMatch` but does not filter on it (`AgentDirector.cs:57`); it is a journal note only.

The acceptance therefore has no owner. The fix gives it one: **a fact for the yes, a derived `Accepted` phase, and an
envelope that makes the act the next beat.**

### 11.2 Step 1 — the acceptance is a state fact

1. In `om.proposition`'s `lands.effects`, add:
   `fact('encounter-accepted', {a: wife, b: other}, channel: 'Private')`. Leave `falls-flat` unchanged.
2. Add `content/drama/FactType/encounter-accepted.md`:
   - `category: LoadBearing`, `observability: Observable`, `outcomeClass: Disclosure` (the wife has said yes: a
     disclosure threshold, not a commitment settlement — `commitment-settled` remains the settlement of an appointment);
   - args `a`/`b` (Agent, required), `effects: []`, `influence: []`, `milestoneCandidate: false`;
   - extraction hint: "Not extracted: the proposition's `lands` outcome writes this fact. The wife has accepted the
     encounter; a = wife, b = the other man."
3. `pack-manifest` + `drama-seed`; the new FactType and the storylet effect upgrade the dev DB. Old sessions pin the
   old pack, so nothing replays.

### 11.3 Step 2 — the selector derives the phase

- `SceneSelectionContext` (`StoryletSelector.cs:20`) gains `public bool Accepted { get; init; }` (default false; the
  30+ fixtures that call the positional constructor keep compiling).
- In `SceneSelectionContext.For(...)` (`StoryletSelector.cs:135-268` — the factory that already has `facts`, `wife`,
  `other`, `head`), set:
  - `Accepted = true` when the newest committed `encounter-accepted{a: wife.AgentId, b: other.AgentId}` is **newer
    than** the newest `scene-open`, `intimacy-step` or `finish` of the pair (the yes has not been spent yet);
  - otherwise false. The fact stays in the append-only journal; "spent" is the newness rule, not a consume fact.
- This is a derived phase, not a new `DramaState` field: the snapshots and serializers do not change.

### 11.4 Step 3 — the manager owns the phase

- `EncounterIntent` (`EncounterManager.cs:15-21`) gains `bool Accepted = false` (optional, so the existing test
  constructors still compile). `EncounterIntentBuilder.Build` (`EncounterIntentBuilder.cs:83`) sets it from the same
  derived phase.
- `EncounterManager.Check` non-act branch (`EncounterManager.cs:82-85`): return `Allowed = true` with
  `IntentMatch = intent.Accepted ? false : null` and `MatchNote = "the encounter is accepted; this beat is not the
  act"`. The `IntentMatch` remains data, not a hard veto.
- `AgentDirector` (`AgentDirector.cs:109-118`): when `input.Intent.Accepted`, drop a candidate whose verdict has
  `IntentMatch == false` (a **phase filter**, distinct from the hard boundary veto). Add it to `blockedCandidates`
  with the reason `accepted-phase:not-the-act`. The scheduler's proposals are then act-only; the flirt cannot be the
  pick after the yes.
- This is the "manager forces the act" in the agent path: the manager states the phase, the director obeys it.

### 11.5 Step 4 — the selector forces the act (the envelope)

- The continuity stand-down (`StoryletSelector.cs:1045-1082`) currently runs only when
  `request.Scene is { IsOpen: true, PairTogether: true }`. Add the accepted opening:
  `request.Scene is { PairTogether: true, Accepted: true }` runs the same pass (keep the `IsOpen` case for the normal
  scene).
- The exclusion set in the accepted opening is the **contact acts** (`IsEscalation` — ladder/finish) plus the genuine
  `IsSceneInterruption` families. The display/om/world beats are excluded: a display is a `content:display` sex act for
  the normal scene, but the accepted opening is the **act**, not the exhibition.
- `ApplyEscalationShare` and the reservations are not needed for the opening; the accepted envelope does the forcing.
  The draw picks among the legal acts; the act chain's rung and the wife's gates decide which.
- The act lands (`scene-open`/`intimacy-step`). On the next step the accepted fact is older than the act, so
  `Accepted` is false and the normal open-scene logic resumes. The first rung is the opening; the finish is not forced
  on the accepted beat.

### 11.6 Step 5 — the reject

`falls-flat` is unchanged: `advance-refused` / `boundary-asserted`. `Accepted` is false; the boundary's normal gate and
the scene's refusal logic apply. The proposition may be attempted again when the state changes; the accepted phase does
not convert a no into a yes.

### 11.7 Step 6 — tests

- Content/pack: the `lands` outcome writes `encounter-accepted`; the FactType validates; `PackValidity`/manifest.
- Context: a fact after the pair's scene-open/finish → `Accepted = true`; an act after the fact → `Accepted = false`.
- Manager: `Check(flirt, intent Accepted = true)` → `IntentMatch == false`; `Check(act, ...)` → allowed.
- Director: with `Accepted = true`, the flirt proposal is dropped, the act proposal survives.
- Selector: `Accepted = true`, `PairTogether = true`, `IsOpen = false`, a flirt + an act eligible → the flirt is
  excluded and the act is picked (the `2d7b6513` step-23 shape).
- Orchestrator: a step whose `om.proposition` outcome is `lands` → the next step's storylet is an act, `scene-open`
  lands, and the act chain reports `selectedIsAct = true`.
- Night: a new session on the seeded pack; the acceptance → act → finish → resolve chain on the page.

### 11.8 Order and risk

1. FactType + storylet effect + pack/seed. 2. `SceneSelectionContext.Accepted` + derivation. 3.
`EncounterIntent.Accepted` + manager `IntentMatch`. 4. `AgentDirector` phase filter. 5. Selector accepted envelope.
6. Tests. 7. New app + new session.

- The accepted filter must never override a hard boundary: the accepted exists only after a `lands`; the act's gates
  and the manager's hard conditions still run. The filter removes **non-acts** in the accepted phase; it does not admit
  an act that is otherwise illegal.
- The accepted fact is per pair; a third party's proposition/acceptance is a different pair's fact. The `2d7b6513`
  shape (wife + other man) is the target.
- The `world.*` party beats are excluded by the envelope (they are neither `IsEscalation` nor `IsSceneInterruption`);
  the genuine interruption families stay legal, so the scene can still be seen, heard or covered.
- The plan/midnight (`planned`) is unchanged: the accepted starts the encounter now; the plan remains a separate
  commitment.

---

## 12. Implementation plan — the manager ensures the act is chosen

> 1. Evaluate the goal for every proposal, not only acts: `IntentMatch` = does this beat advance the encounter now? A
>    non-act that does not, while an act is legal, is `IntentMatch = false`.
> 2. Make that match a filter/weight the scheduler obeys — the phase filter in 12.4, not a note. When an act that serves
>    the goal is on the table, the non-serving beat is not the pick.
> 3. Carry the intent's urgency into the choice (the 0.70 vs the agent's own 0.83), so the encounter's urgency is not
>    outranked by the other man's pursuit.
> 4. Own the phase: `none → act → finish → resolve`; the manager's goal is the state, the selector/scheduler
>    are its mechanics.

**Implement §12 only.** §11's acceptance force is not part of the plan: it fires only on a landed proposition (the
step-26/23 propositions fell flat), and it is a second mechanism on top of the choice. The observed failure — an
eligible act on the table and the non-act picked (session `2d7b6513` steps 23/26) — is a choice failure: the manager
must ensure the act is chosen. If a landed acceptance cannot make an act legal, that is an act-gate/warm-up problem
(the gates are routes), not a force.

### 12.1 New pieces

- `Domain/RolePlay/Drama/Director/EncounterPhase.cs`
  - `enum EncounterPhase { None, Act, Finished, Resolved }`
  - `sealed record EncounterState(EncounterPhase Phase, bool ActAvailable, EncounterIntent Intent,
    string WifeId, string OtherId, int HeadStepIndex)`
  - `static EncounterPhasePolicy`
    - `Derive(IReadOnlyList<DramaFact> facts, ScenePairState pair, int head, bool actAvailable, EncounterIntent intent)`:
      the phase from the journal (rules in 12.2). Pure; no clocks.
    - `Serves(AgentCandidate candidate, EncounterState state)`: the `IntentMatch` rule in 12.3.
- The phase is derived once in the orchestrator and passed to the selector context and `AgentTurnInput`; it is not a
  new persisted `DramaState` field (the facts are the state).
- Reuse `SceneBoundary.PairState` for open/close. Factor the selector's `NewestFinishOf` / `ResolvedAfter` /
  `ReturnedAfter` into a shared `EncounterTimeline` (move, do not duplicate) so the phase policy and the selector read
  the same rules.

### 12.2 The phase, from the facts

| phase | derived when |
|---|---|
| `None` | no open scene, no terminal finish newer than its resolve |
| `Act` | `SceneBoundary.PairState` is open |
| `Finished` | the newest **terminal** finish is newer than its resolve |
| `Resolved` | a resolve follows the newest terminal finish, and no return yet |

`ActAvailable` is computed by the caller from the current **candidate set** (the selector's eligible report rows on
`AgentTurnInput.Candidates`), not from the act chain alone: `any candidate.Eligible && (tags has ladder or finish)`.
Step 26 is the proof: the act chain reported 0 candidates, yet `act.oral.mutual` was a real eligible candidate and was
proposed. The act chain's 0 is a separate defect; the manager must judge the pool it is actually given.

There is **no acceptance fact and no accepted phase** in this plan. The wife's yes is the storylet's `lands` outcome
(its facts/arousal); the act becomes legal through the act gates. If it does not, the act gate/warm-up is the route,
not a force. `ActAvailable` is the whole switch: with an act legal, a non-act is not the encounter.

### 12.3 The manager's `Check`: a match for every proposal

`EncounterManager.Check(AgentCandidate candidate, EncounterState state, string placeUndressLimit,
IReadOnlyCollection<string> coLocatedAgentIds)` (replace the `EncounterIntent` parameter with the state; the state
carries the intent).

- **Allowed** stays false only for the hard boundary/consent. The soft conditions keep routing; nothing new is a veto.
- **IntentMatch** is computed for **every** candidate, act or not, by `EncounterPhasePolicy.Serves`:

| phase | act (`ladder`/`finish`) | interruption (`IsSceneInterruption`) | ask/warm-up (`om.*`, `display.*`, world, other) |
|---|---|---|---|
| `None`, `ActAvailable = true` | **true** | true | **false** (the act is legal; the ask/seduction is not the encounter) |
| `None`, `ActAvailable = false` | true | true | **true** (the warm-up/setup is the only way to reach an act) |
| `Act` (open scene) | true (the act/finish) | true | false (the scene's own act logic applies; the ordinary pool is out) |
| `Finished` | false | false (unless it is the interruption that ends the scene) | false; only the resolve/aftermath (`content:finish-resolve`) is true |
| `Resolved` | false | false | false; only the return/close is true |

- `MatchNote` names why: `"the act is legal and this is not the act"`, `"the warm-up is allowed; no act is legal
  yet"`.

### 12.4 The scheduler obeys the match

- `AgentTurnInput` (`AgentDirector.cs:11-17`) gains `EncounterState State` (optional last parameter, so the existing
  test constructors compile). The orchestrator's `AgentDirector.Decide` call (`DramaStepOrchestrator.cs:5664`) passes
  the derived state.
- `AgentDirector.Decide` (`AgentDirector.cs:63-66`), candidate loop (`:74-121`):
  - after `if (!verdict.Allowed) { blocked; continue; }`, add:
    `if (state.Phase is EncounterPhase.Act or EncounterPhase.Finished or EncounterPhase.Resolved
    || (state.Phase is EncounterPhase.None && state.ActAvailable)) { if (verdict.IntentMatch == false) {
    blockedCandidates.Add(new AgentBlocked(agentId, entry.Id, "phase:not-the-encounter")); continue; } }`
  - `blockedCandidates` is journaled, so the UI shows *why* the proposition was not offered.
- `AgentCandidate` (`AgentPolicy.cs:38-43`) gains `bool ServesIntent = false`; the director sets it from the verdict
  when it builds the candidate.
- `AgentPolicyInput` (`AgentPolicy.cs:50-55`) gains `decimal ManagerUrgency` (the intent's urgency; 0.70). The director
  passes `input.Intent.Urgency`.
- `AgentPolicy.Propose` (`AgentPolicy.cs:79-102`): the urgency used in the utility is the **goal floor** for a serving
  candidate:
  `var effectiveUrgency = candidate.ServesIntent ? Math.Max(urgency, input.ManagerUrgency) : urgency;`
  `var utility = Alignment(...) * effectiveUrgency * Feasibility(...) * managerBias;`
  The filter is the guarantee; the floor is the tiebreaker in phases where the ask is still legal.
- `TurnScheduler` (`TurnScheduler.cs`) is unchanged: it sees only surviving proposals.

### 12.5 The selector's envelope

`SceneSelectionContext` gains `EncounterPhase Phase` and `bool ActAvailable` (no `Accepted`). The continuity stand-down
(`StoryletSelector.cs:1045-1082`) excludes the non-serving beats whenever the phase expects the act: `Act`, `Finished`,
`Resolved`, or `None && ActAvailable`, with `PairTogether`. The `None && ActAvailable` case is the step-26 fix; the
`Act` case is the scene's ordinary-pool rule. The selector's envelope and the agent filter are the same rule on two
paths (selector candidates and agent candidates); both must run.

### 12.6 Orchestrator wiring

In `DramaStepOrchestrator` where the facts/head and the selector's eligible report exist:

1. `var state = EncounterPhasePolicy.Derive(facts, pair, head, actAvailable: candidates.Any(...ladder/finish...),
   intent);`
2. pass the state to `SceneSelectionContext.For` (phase/act available) and to `AgentTurnInput`.
3. pass `intent.Urgency` to the agent policy input.
4. journal the phase (`DirectorPanelView` already prints the intent; add the phase and the `IntentMatch`/blocked
   reasons — they are in `AgentTurnJournal` already).
5. no acceptance fact: the phase is `None`/`Act`/`Finished`/`Resolved` from the scene/finish facts; the
   `None && ActAvailable` rule makes the act the beat.

### 12.7 Tests

- `EncounterPhasePolicy.Derive`: none / act / finished / resolved from a fact list.
- `Serves`: the table in 12.3, each phase × act/interruption/ask/warm-up, with `ActAvailable` true/false.
- `EncounterManager.Check`: a proposition with an act available → `Allowed=true, IntentMatch=false`; the same with no
  act → `IntentMatch=true`; an act always `IntentMatch=true`; the hard boundary still `Allowed=false`.
- `AgentDirector`: the **step-26 shape** — `act.oral.mutual` eligible + `om.proposition` eligible + `ActAvailable=true`
  → the proposition is blocked (`phase:not-the-encounter`), the act proposal is the only one, the scheduler picks it.
  The step-23 shape: the flirt blocked, the act picked. The no-act phase: the proposition survives.
- `AgentPolicy`: the serving candidate's urgency is floored at 0.70; a non-serving 0.83 cannot outrank a serving act
  in a phase where the non-serving is not filtered (the floor + the alignment).
- `StoryletSelector`: `None && ActAvailable && PairTogether` excludes the flirt/world and leaves the act.
- Orchestrator: the step-26 shape → the proposition blocked, the act is the next storylet; the page shows the act.
- Night: the `2d7b6513` shape (the wife offers the act) on a new session.

### 12.8 Order and risk

1. `EncounterPhase`/`EncounterState`/`EncounterPhasePolicy` + the timeline factoring + tests.
2. The manager `Check` signature/`Serves` + tests.
3. `AgentTurnInput.State` + the director filter + `AgentCandidate.ServesIntent` + tests.
4. The policy `ManagerUrgency` floor + tests.
5. The selector context phase + the envelope + tests.
6. The orchestrator wiring + the orchestrator test.
7. New app + new session.

- The filter is **not** a hard veto: the hard boundary remains the only `Allowed=false`; the filter removes
  non-serving beats only when a serving act is available/expected, and the genuine interruption families stay
  `IntentMatch=true`.
- The `ActAvailable` must come from the candidate pool the agent actually received; the act chain's 0-candidate state
  is a separate bug and must not be used to declare no act.
- The manager remains a pure checker; the phase is derived data; the selector and scheduler are the mechanics. That is
  the "goal is a decision, not a caption."
- No pack change: the plan is engine-only (the `om.proposition` content and facts stay as they are). The app
  republish + new session are part of the verification.

### 12.9 Implementation status (2026-12-06)

- **Landed:** `Domain/RolePlay/Drama/Director/EncounterPhase.cs` (the phase enum, `EncounterState`,
  `EncounterPhasePolicy.Serves`); `EncounterManager.Check(AgentCandidate, EncounterState, ...)` computes the
  `IntentMatch` for every proposal; `AgentDirector` computes `ActAvailable` from the actual candidate pool, filters a
  non-serving proposal (`phase:not-the-encounter`) when the phase expects the act, and passes the intent urgency;
  `AgentPolicy` floors a serving candidate's urgency; `SceneSelectionContext.Phase` is derived in
  `SceneSelectionContext.For`; the selector's pre-scene stand-down runs for `None && ActAvailable` and never for
  `Finished`/`Resolved`; the orchestrator passes `selectionRequest.Scene?.Phase` to `AgentTurnInput`.
- **Tests:** `EncounterPhaseTests` (the `Serves`/manager match), the `AgentDirectorTests` step-26 regression
  (`AnAvailableAct_BlocksTheNonActProposition_AndTheActIsChosen`), and the `SceneThreadTests` pre-scene regression
  (`APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct`) pass. The affected set is **165 passed / 28 failed**; the 28
  are the pre-existing failures in the earlier A/B full-suite log (the four theme reds, the stale soft-veto manager
  tests, the complete-tests) and none is introduced by this change. The full suite was not re-run.
- **Page-proven (session `106e9af8`, 2026-12-06):** step 6 `brief.slip-away` moved **both** to the bunkies
  (`moved` wife + `moved` other) + `slipped-away`, so the pair were together; step 7 `act.gaze` opened the scene
  (`scene-open` 1, `intimacy-step` 1a, act chain 1/1/1 `selectedIsAct=True`); step 8 `act.grind.through-cloth`
  (1/1/120, `selectedIsAct=True`); step 9 `finish.him` (`finish{a: other, act: grinding, place: On Ass, control: Leads,
  receptivity: Reluctant, willingness: comply}`) with the **`wife-orgasm` kept** (f9:12) and the `climax-event`;
  step 10 `finishresolve.body.clean` (`finish-resolved{how: clean}`); step 11 husband check-in. The scene close/return
  is not yet at head 12 (the session is Running) — that is the remaining observation, not the encounter core. Old
  sessions still pin the old pack; this session is the new-build proof.




## D-466 - the PostEncounter state (state-machine note)

`EncounterPhase.PostEncounter` is entered when the latest return aftermath has landed, no scene is open, and the wife has not yet realised she got away with it SINCE that return; it closes on that `got-away` (or the bounded window). **D-482:** the window is PER ENCOUNTER — the state is derived from the latest return, so a later finished encounter's return opens a fresh window and the earlier `got-away` does not close it. The serial is: composure/read (`wife.composes` / `husband.reads`, `content:return-settle`) -> **two** scenario generic world/ambient/timetable beats (D-478) -> `wife.realizes` (`content:realization`, reserved exit) -> fresh pre-scene. `OtherManAway` is Active + Settling **or World**; he stays away through the world beats and the realization and returns for the next approach (D-478; D-466's return-at-the-World rule is superseded). The old hardcoded unaware reading is replaced by real `SituationKnowledge`/`SituationStance`; the post intent is `aftermath` and the next intent is rebuilt. The D-188 exposure/social direction is unchanged; `[Social] = [Conceal]` is the one new thread relation. The realization is generic/stat-dependent and writes only `got-away`; it does not arm wife-reawakening (1.23 shortfall observation). No full situation/configuration model in this pass.

**D-517 (2026-12-20).** The composure/read is the return handling (`wife.composes`; its `falls-flat` notice is the husband's read), not the wife's probe of him. The wife's probe is a world/regular-life beat in the world window: `world.movement.wife-husband-probe` (wife + husband, `move_to`, `scene-beat`, per-return gate; no `got-away`/`noticed`; no other man). The post-encounter world window is the couple's ordinary life: a solo wife world movement (`world.movement.*`) is excluded in `PostEncounter` (`post-encounter:wife-alone`) but remains an ordinary pre-encounter beat; while `OtherManAway`, a world movement at the other man's location is excluded too (D-478 away by destination, not only by binding). Two world beats remain before the realization; the probe is one. The F2 compose prose/contract contradiction remains open.
