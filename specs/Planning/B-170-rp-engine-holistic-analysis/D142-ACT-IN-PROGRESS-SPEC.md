# D-142 — ACT IN PROGRESS (spec v2, revised after review)

**Status: revision for approval. Nothing implemented.** v1 was reviewed against the code and rejected as
not-implementable; this version answers each of the ten findings and changes the design where the review required it.

---

## Review responses (the ten findings)

| # | finding | decision |
|---|---|---|
| 1 | the one-act-per-beat conflict is unanswered | **resolved (§3)**: while an act is open the act storylet's "one act per beat" clause and its "a new act starting" must-not are **suppressed for that act** and re-emitted as "continue or escalate this act"; the suppression is a contract-builder rule keyed on the open act, with a content-visible marker. |
| 2 | a bonus cannot beat eligibility gates | **accepted**: the budget cannot make an ineligible finish eligible. §4 now separates **promotion** (what the budget does) from **eligibility** (unchanged gates), and adds a required **brief-path eligibility audit**; the acceptance is weakened to "the finish lands on the first eligible beat", not "within two beats". |
| 3 | existing finish machinery is ignored | **resolved (§5)**: the budgeted finish uses the **existing** `FinishAtCeilingInterestMultiplier` term (scaled, not stacked) and is **exempt from the escalation reservation** only on a budget-spent beat; acceptance asserts **ranking**, with the seeded stream pinned for a deterministic test. |
| 4 | "once per scene" contradicts interruption; rows don't partition | **resolved (§2)**: re-derived **per beat** as a pure function of journal facts, with four exhaustive kinds and an explicit precedence; the minutes column is **deleted** (nothing consumes it). |
| 5 | I-18 (no script) not reconciled | **resolved (§6)**: the budget is state-derived, bounded, named-constant, and documented as a **suppression/promotion** rule, citing I-18; a measured-evidence requirement is added. |
| 6 | where the numbers live | **resolved (§7)**: the kind table lives in **`PacingBudget` catalog entries** (the kind already exists, 3 active) with provenance; only the bonus multiplier is a bounded code constant with a named identifier. |
| 7 | clause leaks to the unaware husband position; fixed dressing | **resolved (§8)**: per-position scoping — the named-act clause goes to rendering participants only; the husband position gets a **soft** clause (no act named); the "brief quiet" dressing is **derived from the place's label**, not fixed words. |
| 8 | record has no subject args | **resolved (§9)**: `{a, b, code, what, started, scene}`; clearing is a **superseding fact** (`act-closed`), appended; group scenes carry the acting pair; facade scenes have no act record — **accepted and stated**. |
| 9 | missing tests | **added (§10)**: the contradiction case, no-matching-finish, the uncovered kind, mid-scene change, husband-position clause, group pairs, and the selector interaction; plus a debug event. |
| 10 | naming/placement duplicates SceneBrief | **resolved (§1)**: the kind and budget live on the **existing `SceneBrief`/`SceneFrame`** path (already journalled and replayed); no new `Situation` type, no new parallel request field. |

---

## 1. Where the scene's kind lives

The existing `SceneBrief` already carries the pacing budget, the committed beats and the window bands, is journalled on
the step and compared on replay. The scene kind and its act budget are added **there**, not in a new type:

```
SceneBrief.ActKind : facade | brief | private | open
SceneBrief.ActBudget : the number of act beats this scene allows before the finish is promoted
```

`open` is the fourth kind: a public/near-public place with no cover, no slip-away and no husband — the case v1's
three rows could not classify.

## 2. Derivation (per beat, pure, exhaustive, ordered)

Re-derived **every beat** from journal facts — not cached, not once per scene:

| precedence | kind | predicate (journal facts only) |
|---|---|---|
| 1 | `brief` | `cover{a,b}` in force **or** `slipped-away{a}` |
| 2 | `private` | the scene's place is private — `location.privacy ≥ the kind entry's `privacyFloor` (recommended: the entry carries it; otherwise the named constant `LocationMap.PrivateEnoughPrivacy = 67m`) — **and** no one else present |
| 3 | `facade` | the husband is present in the scene |
| 4 | `open` | everything else (the total case) |

The kinds are exhaustive by construction: `open` is the complement. A mid-scene change is therefore a **new kind on the
next beat**, and the budget is recomputed from the *current* kind plus the acts already landed in the scene. The
minutes column is deleted — `SceneBoundary` has no time-based close, and nothing consumes minutes.

## 3. The one-act-per-beat conflict (finding 1)

Every ladder act carries:

```
must-include: "The beat ends on this act, not on the next one: one act per beat."
must-not:     "a new act starting in this beat"
```

While an act is open, an act beat would carry both those and the continuity clause. **Resolution:** when an act is
open, the contract builder **suppresses** that act's one-act clause and its "new act starting" must-not, and emits in
their place:

> *"This beat continues the act in progress, or escalates it. It does not start a different act and it does not stop
> the open one."*

The suppression is keyed on the open act's code (not on a free-text match), is visible in the clause list, and is
covered by a test (`OpenAct_SuppressesTheOneActClause_AndReplacesIt`). This is a **code + content** change: the
suppressed text is in the storylets, so the change is a builder rule, not an edit of 18 files.

## 4. Promotion vs eligibility (finding 2)

The budget **promotes** the matching finish; it does **not** make it eligible. The finish gates are unchanged:
matching `intimacy-step` code, wife arousal ≥ 50, thrill ≥ 25, the other's arousal ≥ 45 + 0.35·stamina, his recovery
cooldown (2–8 beats since his last finish), the refusal guards, and the per-variant gates.

**Required before implementation: a brief-path eligibility audit.** For each of the 12 finishes, record on a real
seed whether the gates can be met in 1–2 acts (arousal, thrill, his arousal, cooldown). If a gate cannot be met, the
choice is explicit: change the content (with provenance) or accept that some briefs end without a finish and clear the
open act by the return. **Acceptance is weakened accordingly:** *the budget promotes the matching finish on the first
beat it is eligible; if none is eligible before the scene's last act beat, the act closes with the return and no
finish.*

## 5. Interaction with the existing finish machinery (finding 3)

`StoryletSelector` already owns:

- `FinishAtCeilingInterestMultiplier = 3m` — promotes a finish at the ladder ceiling;
- the escalation reservation (`EscalationReservationEveryBeats = 3`, finishes included);
- `SceneOrdinaryInterestCap`;
- `StopPointPolicy` (`finish-in-act` at arousal ≥ 85);
- the scenario's `sceneSatiety` CEL predicate.

The budgeted finish therefore **scales the existing term, it does not add a new one**:

```
finish interest = base interest × FinishAtCeilingInterestMultiplier × (budgetSpent ? BudgetFinishBonus : 1)
```

- `BudgetFinishBonus` = **1.5m**, a named code constant, bounded, never stacked with itself.
- **Amendment 1 (reviewer, required):** a budget-spent beat promotes the matching finish family **even below the
  intensity ceiling**. It keeps `FinishAtCeilingInterestMultiplier × BudgetFinishBonus` on that beat regardless of
  `LadderDepth ≥ Ceiling` — otherwise a brief at depth 1–2 never reaches the window ceiling and the promotion is dead
  code in its primary case. The bonus applies once and the ceiling term is never re-applied on top of it.
- A **budget-spent finish is exempt from the escalation reservation** (which otherwise excludes it), because the
  reservation exists to force variety and the budget is the stronger state signal; this exemption is bounded (once per
  scene) and journaled as `budget-finish-exempt`.
- **Acceptance asserts ranking, not landing**: a deterministic test pins the seeded draw stream and asserts that the
  matching finish is the top-ranked candidate on the budget-spent beat; the night asserts *that a finish lands* only in
  the aggregate (over N briefs, most end with one).

## 6. I-18 (no script) (finding 5)

The budget is a **counter that promotes and suppresses**, never a gate that requires an action. It is:

- **state-derived** (the kind of the current scene and the acts already landed);
- **bounded** (`0 ≤ acts ≤ 6`, one exemption per scene);
- **named** (`BudgetFinishBonus`, `PacingBudget` entry ids);
- **measured** (each night records `budget-spent`, `budget-finish-exempt`, and the finish that followed, in the debug
  events);
- cited in the code comment as **I-18**: *a counter may suppress repetition or promote an eligible outcome; it may not
  script a beat.*

## 7. Where the numbers live (finding 6)

- **The kind table and the act budget live in `PacingBudget` catalog entries** — the Kind already exists (3 active),
  it ships seeded with provenance, and it has an editor surface. New entries: one per kind (`facade`, `brief`,
  `private`, `open`) with `actBudget`, `finishAllowed`, and the precedence note.
- **The bonus multiplier** is a bounded salience constant in code (`BudgetFinishBonus = 1.5m`), beside
  `FinishAtCeilingInterestMultiplier`, with its measured rationale in the comment.

## 8. Clause scoping and dressing (finding 7)

- **Wife and other positions** get the named-act clause.
- **The husband position gets a soft clause** — *"Something is being kept from you; do not name it"* — never the act's
  name, never the pair's mechanics. Tested (`HusbandPosition_NeverReceivesTheNamedAct`).
- **The brief suffix is derived from the place's label** (`SceneBrief` already carries it): *"brief, quiet, half-undone,
  the party audible"* only when the place is indoors and the party is audible; a garden/corridor brief gets its own
  derived dressing, never the indoor words.

## 9. The record (finding 8)

```
act-in-progress {a: <agent>, b: <agent>, code: '3a', what: 'her hand on his cock', started: <beat>, scene: <n>}
act-closed      {a: <agent>, b: <agent>, code: '3a', how: finished|escalated|scene-closed|separated, scene: <n>}
```

- **Subject args** are mandatory (`a`, `b`) so a group scene names *whose* act is open; the record is written by the
  pair that lands it.
- **Clearing is a superseding fact** (`act-closed`), appended — never an edit of the open record.
- **Escalation** writes `act-closed{how: escalated}` then a new `act-in-progress` for the higher code.
- **Facade scenes have no act record** (display/facade beats write no `intimacy-step` and have no `betrayalWhat`) —
  accepted and stated: the facade is a *display*, not an act, and it has no finish.

## 10. Tests (finding 9)

1. `OpenAct_SuppressesTheOneActClause_AndReplacesIt` — the contradiction case.
2. `BudgetSpent_PromotesTheMatchingFinish` — ranking on a pinned stream.
3. `BudgetSpent_NoEligibleFinish_ClosesWithTheReturn` — no matching finish for the open code.
4. `Open_IsTheComplement` — the third/uncovered case.
5. `MidSceneChange_RecomputesTheKindAndBudget`.
6. `HusbandPosition_NeverReceivesTheNamedAct`.
7. `GroupScene_RecordsTheActingPair`.
8. `BudgetFinishExemption_IsOncePerScene`.
9. `Facade_NeverFinishes` (already true by content).
10. A debug event `budget-spent` / `budget-finish-exempt` per beat, asserting id, kind, budget, acts landed.

## 11. Acceptance (weakened, per finding 2)

- **brief:** 1–2 acts; the matching finish **on its first eligible beat**; the return after it. If no finish is
  eligible, the act closes with the return — recorded, not a failure.
- **facade:** displays/contact only, no finish, the husband present, the husband position never names the act.
- **private:** 3–6 acts climbing, a finish, an aftermath.
- **open:** contact only; no finish.
- No act beat anywhere without a kind that permits it.

## 12. Not in scope

The husband's stance/awareness (D-124/D-090/D-137), the night's ending (D-040/D-042), the prose rung over-classification
that fails act beats (separate defect), and the oral-finish code lists flagged in D-143.

---

## 13. Implementation order (reviewer-corrected)

1. **The eligibility audit** — `D142-ELIGIBILITY-AUDIT.md`, one row per finish × seed, dated, so "content change or
   accept no finish" is recorded rather than remembered.
2. **The `PacingBudget` kind entries** (and the schema amendment: exactly one of Mode/Kind, fail fast).
3. **§1 + §2 + §9 together** — the per-beat kind derivation, the `SceneBrief` fields, and the
   `act-in-progress` / `act-closed` records. The clause rule is unimplementable without the record it keys on, so
   these land as one change, not three.
4. **The builder suppression + continuity clause** (per-position scoping).
5. **The budget promotion** (Amendment 1) and its journaled exemption.
6. **The tests, then one night per kind.**