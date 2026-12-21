# Acceptance report — SESSION 4b579265 FIX BRIEF §5

**Night:** session `9f025383-b2f2-4e62-8d74-2df610696fbc`, `artifacts/analysis/night-20261126-011920`
**Run:** 60-beat cap, ended by itself at beat 49 (`closing.arc.affair.unnamed`), clock 0 → 733 minutes.
**Pack:** `drama-core@1.6.27` @ `1b24b59…` (hard must-not class; `om` family complete; `intention`, `missed`).

## Night-report output

```
SESSION 9f025383-b2f2-4e62-8d74-2df610696fbc
  status            : Completed
  beats             : 49
  clock             : 0 -> 733  (minutes after 19:00)
  silent beats      : 0
  longest family run: 3 x ladder
  husband-bound     : 23 of 49
  finish facts      : 3
  verdicts          : Play=22, Skip=5, Deviate=4
  beats failing     : 13
  last storylet     : closing.arc.affair.unnamed
```

## The twelve acceptance lines

| # | line | verdict | evidence |
|---|---|---|---|
| 1 | no committed beat has `pass=false` | **NOT MET — 13** | all 23 unresolved violations: `mustIncludeMissing` 18, `proseContradiction` 2, `ladderRungOutrun` 2, `wordBandMissed` 1. Ten are the model over-judging an authored clause (*"and he looked"* against a clause asking the page to say whether the display landed). Decision needed — see DRAMA-BACKLOG "THE FULL NIGHT". |
| 2 | no fact names an agent who did not act | **PASS** | the only role-substitution claims in the night are `proseContradiction: … the Disclosure check 'beat' is bound to 'a9e0…', but the confirming fact 'decided' was authored from '4a3e…'` — the engine **caught** it and refused the check. B1's verifier working on a real night. |
| 3 | the party arrival is staged once, in the prologue | **PASS** | prologue: *"Becky set her bag down in the narrow carpeted hall…"*; no later beat stages an arrival at the house, and one beat was flagged by B2's own clause: *"Becky comes into this scene during the beat… the prose instead: 'Ken came through the living-room door behind Becky'"*. |
| 4 | state locations equal prose locations at every boundary | **PASS (no disagreement found)** | `DRAMA-STG-023 locationDisagreement` fired **0** times: the cast never scattered further than the beat's own place, so there was nothing to report. |
| 5 | a display whose target does not look records `missed`, not `watched` | **PASS** | `missed(a=Becky, by=Ken, what=her top lifting as she reached for the towel) (Public)` — the one display that went unseen is recorded as unseen, and no `watched` stands in its place. |
| 6 | a prologue prompt contains no `encounter` wording and its band is 1,500–2,500 | **half** | wording: **0** occurrences of "encounter" in the prologue (A2 ✔). Band: the prologue wrote **1,044** words, tolerated floor 1,050 — **9 words short** (A3 open; decision needed). |
| 7 | the belief header never claims solitude with 2+ present, and never omits a present principal | **PASS (prompt level)** | verified in the prologue and 3-person prompts: pair-only scenes print no company line, multi-principal scenes name every present principal (`Also here: A, B.`). |
| 8 | an `om.*` beat contains a quotable move | **PASS** | beat 5 `om.claim`: *"You've got that look," Dean said. "The one where you've already decided something and you're waiting to see if I'll make it easy."* — a demand with an object, not a goal. |
| 9 | the prologue states the couple's sexual situation, and two casts state different ones | **PASS** | *"You know, I'd have dressed for this if you'd told me we were staying the night." … "I did tell you. Tuesday, I said it."* — the marriage on the page in the first two sentences; two-cast difference proven by `OpeningSituationTests`. |
| 10 | no `courted`/`noticed` claim is discarded on prose that plainly shows it | **PASS** | `courted` committed **9** times, none in `discardsByFactType`; the surviving discards are `alibi`, `betrayal-committed`, `intimacy-step` and similar load-bearing kinds, not the qualitative set. |
| 11 | `advance-refused` appears only where the page shows a refusal | **PASS** | `advance-refused` committed **4** times, and `DRAMA-EXT-021 advanceNotAttempted` never fired, i.e. every one had an advance behind it. |
| 12 | a beat that declares an intention is followed by a beat that discharges or abandons it | **PASS** | `intention` committed **9** times: `intention(a=Becky, what=I'm going to be in the garden before the hour's out)`, `intention(a=Ken, what=I'll take the bags up first…)`. `StatedIntention` reads them and the abandon clause is wired; no `intention:due` refusal was needed because a beat binding the named person was always available. |

## Real-night prompt evidence (all 11,048 LLM calls of the night)

| check | count | reads as |
|---|---|---|
| `Nobody else is` / `no one else is` in any prompt | **0** | A1: the solitude claim never printed, in a night with a husband, a wife and up to two other men |
| `Also here:` clauses | **25** | A5: the company line names every present principal in multi-principal scenes |
| `comes into this scene` (first arrival) | **6** | B2: the clause used where the agent was not yet in the house |
| `from elsewhere in the house` (room to room) | **31** | B2: the move clause used for an agent already inside — the party arrival cannot be replayed |

That is the difference between a rule that exists and a rule that runs: these counts come from the night's own stored requests,
not from reading the code.

## Summary

**9 pass, 1 half, 1 not met, 1 pass-with-no-case-to-test.** The two items that are not green are the two the operator has been
asked to decide: **A3**'s band (wrote 1,044 against a 1,050 floor) and **A4**'s acceptance line (13 beats published with a
journaled deviation).

## New vocabulary in real use (not just in tests)

| fact | committed | note |
|---|---|---|
| `intention` | 9 | B10 — the hand-off is state now |
| `decided` | 4 | B5 — including *"The garden, or the thing in the game room?"* |
| `missed` | 1 | B4 — the offer that landed on nobody |
| `courted` | 9 | B8 — none discarded |
| `advance-refused` | 4 | B9 — all corroborated |
| `planned` / `befriended` / `backed-off` | 1 / 1 / 1 | B5 vocabulary |
| `overheard` | 0 | authored, never fired this night — no `om.brag` beat was drawn |

## What this report cannot claim

The prose reading as one continuous story, and the app path. Those need a human read; the acceptance script says so too.
