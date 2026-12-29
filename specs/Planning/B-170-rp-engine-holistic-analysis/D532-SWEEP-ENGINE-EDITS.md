# D-532 sweep — the Class B + C engine edits (applied then reverted; not in the tree)

> Record of the engine edits made earlier this session for the storylet sweep, and their current state.
> **Current state: REVERTED.** None of this is in `ContractBuilder.cs` now; it was applied, then rolled back on
> operator order ("UNDO THEM"), never committed, never rebuilt, never tested.

## Class B — two cross-family staging transitions (facial-from-open-act; On Hand from 3b)

In `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs`, inside the finish block (the
`if (request.Finish is { } finish)` region, after the facial "Name what lands" clause):

1. **Facial landing from an open act.** When the landing is a facial (`finish.Facial is not null` or the move key
   contains "Facial" or equals "On Face") AND an open act exists (`request.ActInProgress is { } openFacialAct`),
   add `FacialLandingTransitionClause` to the must-include and the must-not "the open act and the facial landing held
   as two positions at once". Rationale: `FinishWithdrawalClause` explicitly excludes facials ("not inside (a Facial)")
   and the mouth clause is mouth-only, so nothing told the writer how an open oral/penetrative act becomes the face.
2. **On Hand from open manual 3b.** When the landing is "On Hand" AND the open act's code is "3b"
   (`act.manual.her`, his hand between her legs), add `HandFromBetweenLegsTransitionClause` and the must-not "his hand
   on her and her hand on him held at once". Rationale: the hand-finish clause asserts "her hand is already on him,"
   which 3b contradicts, with no transition for her hand reaching him.

The two clause constants (added beside `MouthLandingSimultaneityProhibition`):

- `FacialLandingTransitionClause` = "The open act above ends and he withdraws to her face to finish: the page shows the
  withdrawal and the landing as one motion, not two positions held at once."
- `HandFromBetweenLegsTransitionClause` = "The open act is his hand between her legs and this finish lands in her hand:
  the page shows her hand leaving between her legs and reaching him in one motion; the page does not hold his hand on
  her and her hand on him at once."

## Class C — the watcher fallback extended to pair beats

The open-watcher position append (the `else if` on `request.WatcherAgentId`) was extended from
`(frame is { Id: "watch" } || IsFinishOrResolveBeat(request.Storylet))` to also fire on `IsPairBeat(request.Storylet)`.
`IsPairBeat` (new private helper beside `IsFinishOrResolveBeat`) returns true when the storylet's rendering roles
include both `wife` and `other`. Rationale: on a pair beat with no rung code (flirt, pursuit, collection, rivalry,
frame, cover, brief-slip, group-join) the unbound watching husband was a bystander of an intimate moment with no
position, so the writer gave him dialogue; world/ambient beats render only background and stay free guests.

## What was NOT done with these edits

No rebuild, no targeted test run, no pack bump/seed, no doc trail beyond this file. The Class A storylet rewords (26
clauses / 24 files) were never applied either — the sweep's Class A findings remain report-only.