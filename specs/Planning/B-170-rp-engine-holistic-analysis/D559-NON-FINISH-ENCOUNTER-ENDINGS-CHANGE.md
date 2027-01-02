# D-559 — CHANGE: encounters need a non-finish ending and multi-encounter wear-down

**Status:** OPEN CHANGE / design. **Not a bug.** Backlog **D-559**. No code/content/pack changes. Separate from D-553
(Covert near-discovery close, fixed at source; acceptance owed), D-546 (parked watcher/camera special), D-551/D-545,
and the D-554..D-558 split of D-552. This is not a reopen of the closed D-552 budget-axis observation; it is the
**ending condition** of an encounter.

**Operator request (verbatim).** "write this down as backlog item, not a bug but a change."

**Operator intent (verbatim).** "the issue is the beat budget, it seems to me what is happening is that her stats do not
allow the finish, so the encounter will not end until it does, which is not the intended design, the other man should
have to 'wear her down' over several encounters, keep pushing the flirts, and propositions and encounters that end
without a finish, he may finish her though. so this gets into how the encounter is hard coded the finish correct?"

## Current behavior (evidence, not a defect claim)

- Session `c52586d4-5e3b-4db3-b91e-f27e1d4c54ea`: encounter `enc:22:1` starts at step 22, frame
  `policy.private.long.one` (Private/None/Absent/Long/Planned/One), **actBudget 5**, finish allowed,
  `SingleFinishEnds`. `[journal: c52586d4 step 22]`
- By head 34 it has **13 committed act beats** (steps 22-34) and is still open; step 35 failed. The committed acts are
  all warm-up/clothed `1c`/`1d`/`1e`/`1f`/`1g` (kiss/neck/hold/touch/clothed grind); no manual/oral/penetrative act
  has been committed. `[journal: c52586d4 steps 22-35]`
- `finish.him` is ineligible at every step 26-34 with `finish:no-permitted-move`. The exact blocker is the open
  **act family**: `ActFamilyOf` puts 1a-1f in no finish family; D-457 excludes the clothed grind 1g from finishing;
  the finish-locations catalog only lists manual/oral/penetrative/bare-grinding moves. Her limits are empty and the
  per-act `advance-answered` verdicts are all accept; `act.manual.*` and `act.oral.*` are eligible at step 34. The
  engine simply has not reached a finishable act. `[journal: c52586d4 eligibility; code: FinishMoveSelector.ActFamilyOf/FinishFamilyOf; finish-locations]`
- `finish.her` (her orgasm) is explicitly **non-terminal** — "Her ending does not close the encounter — only his
  does." `FinishTerminal` makes a planned/terminal finish the close; a prose/in-act orgasm does not close. `[code:
  finish.her; FinishTerminal.cs]`
- The encounter frame's **actBudget is a finish-promotion threshold, not a stop**: at budget spent it sets
  `FinishPending`/reserves an eligible finish, but it does not close the encounter on its own. With no permitted
  finish move, the encounter has no normal end and runs on; the only other closes are real interruption, separation,
  satiety or declared ends. None happened in this session. `[code: SceneBudget/FinishPending; ENCOUNTER-ENGINE-REFERENCE §4.3]`

## Desired change (operator intent — to be designed)

- Encounters can **end without a finish**. The other man should have to **wear her down across several encounters**,
  keep pushing flirts and propositions, and the encounter should be able to end without a finish.
- His terminal finish remains **one possible ending** when a finishable act and a permitted finish move allow it.
- **He may finish her** (her orgasm, `finish.her`), but that remains non-terminal and does not end the encounter.
- The budget/ending mechanism must be able to close an encounter that has not reached a finishable act — it must not
  be possible to run indefinitely because "her stats do not allow the finish" or because the open act is a warm-up
  family.
- The repeated encounters should carry the wear-down across the night/session, not just reset each time.

## Open design questions

1. What is the non-finish ending mechanism? A **budget cap** that closes the scene without a finish, a new ending type,
   an interruption/withdrawal, or one of the existing close triggers? The operator explicitly wants the encounter to
   end without a finish; the current "budget is not a stop" must be revisited.
2. Does the budget close the encounter when no permitted finish exists, or should the selector be forced/able to reach
   a finishable act first? The current evidence says warm-up acts can run 13 beats with a 5 budget and no finish.
3. How is "wear her down over several encounters" modeled? Persistent boundary/conscience/`refusalWear`/dyad state,
   multiple encounters with different encounter ids, and a non-finish close each time; no new universal gate.
4. `finish.her` stays non-terminal; his finish stays terminal when permitted. Do not remove either.
5. Keep D-553's public-page-only near-discovery rule and D-546's parked watcher/camera special untouched; interruptions
   and the camera remain allowed.

## Current act budget context

The authored frame budget is **5**; the actual committed acts are **13**. The budget itself is the intended authored
value; the missing piece is the **ending behavior**. This item is the change to add/honor a non-finish end, not a
request to alter the budget value. `[journal: c52586d4 step 22/34]`

**Acceptance (once designed).** A new session can enter an encounter with warm-up acts only, reach the budget with no
permitted finish, and the encounter ends without a finish; a finishable act can still end on his terminal finish; her
orgasm does not end; repeated encounters can occur; no indefinite run. No implementation in this log pass.

---

## Related discussion (2027-01-01, D-625)

The low-willingness encounter path is recorded in `D-625-LOW-WILLINGNESS-ENCOUNTER-PATH-PLAN.md`: session `3018b7e7` step 16 (open encounter with no accepted ladder act after the S2 husband seam is spent), the per-act target-state willingness gate verified working, the warm-up band being unable to finish while the frame expects a finish, and the give-the-room opportunity (60) not re-resolving the `Brief`/actBudget-2 frame or feeding willingness / the private-route gate. Option 5 there (graceful no-act/partial exit) is the same non-finish-ending mechanism this change asks for; the operator's shortlist is that option plus making give-the-room's opportunity pay off. No code/content change in that pass. [code; journal; docs]
**D-628 route requirements (2027-01-01).** The independent route beats (`cover.pair.take`, `brief.slip-away`, `world.commit.a-private-room`), the private-room willingness semantics, and the slip-away may-be-talk semantics are recorded in `D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md`; they bear on when an encounter may end without a finish (a private-room or slip route may not put every act or a finish on the table; D-559). No code/content change in that pass. [code; docs]

**Slice 6 status (2027-01-02).** D-559 non-finish endings are part of the D-628 manifest at `drama-core@2.0.54`;
the read-only seed check validates the 988-entry pack. No live session or DB write was used for the closeout.