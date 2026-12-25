# D-546 — the watcher should be allowed to keep hiding (design issue, not a bug)

**D-565 update (2026-12-25):** the camera-plant family was re-enabled with its own device -> engine capture -> separate
view flow ([CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md)). The camera is **not** the live watcher: it does not start
a watch thread, use `WatcherPov`, or depend on `conceal.watcher.return`. **This D-546 keep-hiding design remains open**
for the live concealed watcher; the camera change does not settle it.

**Status:** **PARKED — DESIGN REQUIRED** (operator, D-548, 2026-12-24). This is **not a defect**, **not a Phase 8
acceptance row**, and **not to be judged or implemented from session `21984a4b`** (including the step-12
`conceal.watcher.return`). It needs a **dedicated design** for the special situation: the husband hides in a closet to
watch; he does not need to return; he needs to keep hiding. No ad-hoc code/content and no session acceptance until that
design is agreed. Backlog **D-546**. The current design deliberately returns the watcher when the encounter ends
(D-322/D-356/D-378); the design questions below are for the separate design pass. Phase 8 tracker:
[PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md).

**Operator statement (verbatim).** "Here is a good one, not a bug but a desing isuse husband hide closet to watch, he
does not need to return he needs to keep hiding, session 1be74b5d-f68a-417e-b13d-f02080f90e17 step
1be74b5d-f68a-417e-b13d-f02080f90e17:step:32:1 (step 32)"

**What the session shows at step 32 [journal].**

- Step 32 is `conceal.watcher.take.predatory` in the **guest-room**, three positions (husband/wife/other). The page
  has Ken leave the bed, ease the **louvered closet doors** open, shut himself inside, put his eye to the slats, and
  watch Becky and Dean at the doorway; the page ends "He did not move again." He is **hiding in the room and watching**.
- Facts: `concealed {agent: husband, cover: dark}`; `secret-voyeur-watch {a: husband, b: wife}`;
  `thread-start {kind: watch}`; `seen` at guest-room (husband sees wife/other); `husband-stance {stance: watches}`.
- State at step 32: wife, other and husband all in `guest-room` (`DramaStateSnapshots` step 32).
- Also in the step-32 facts: `moved {agent: husband, loc: bunkie-one}`. This does not match the state snapshot or the
  page (husband guest-room, in the closet). Whether this is the wife's believed-place/return target or an unrelated
  move needs confirmation; it is a design question, not a code bug established here.

**Current design (what the operator is objecting to) [code; spec; content].**

- **D-322/D-356:** the concealed watcher must be back where he was supposed to be when the encounter ends; the
  concealment is released and he is moved to the wife's latest sighting of him (the believed place), so the pair's
  return plays as if there were no watcher. [decision: DECISIONS.md D-322/D-356; code `WatcherReturn.cs:8-24`]
- **D-378:** the return is a rendered beat. `WatcherReturn.AwaitingReturn` requires a terminal finish + scene-close +
  finish-resolved + still concealed + no `watcher-returned`; `StoryletSelector.WatcherReturnPending` reserves
  `conceal.watcher.return`; `FinishReturnPending` is held false until the `watcher-returned` marker commits, so
  `finishresolve.return` cannot start before the visible return. [code: `StoryletSelector.cs:295-297`, `441-445`;
  `WatcherReturn.cs:140-205`; decision: D-378]
- The content `conceal.watcher.return` is "The watcher hurries back to where he is supposed to be"; it says it is
  "the only rendered bridge between `finish-resolve` and `finishresolve.return`; skipping it is the teleport", and
  its `relocation` is `believed-place`. [content: `content/drama/Storylet/conceal.watcher.return.md`]
- At step 32, the **watch is only starting**. Under the current design, the next encounter's finish/resolve would
  require the watcher-return beat before the wife's return. The operator's intent is the opposite: he has chosen the
  closet to watch and should be allowed to **keep hiding**, not be forced back.

**Design issue.** The watcher's hidden state is treated as a transient state that must be resolved by a mandatory
return after the encounter; the operator wants the hidden state to be a legitimate persistent choice. A watcher who
has taken cover to watch should be able to remain hidden and keep watching — including past the encounter end, the
wife's return, and subsequent beats/encounters — and should not be forced to return to the believed place. The return
may remain a possible branch (he chooses to come out / the story requires it), but not a mandatory lifecycle step.

**Design questions (need the operator's ruling before implementation).**

1. **Wife return/ending with the watcher still hidden.** If the encounter ends and he stays hidden, does the wife
   still return and the post-encounter continue without him? Does the engine keep `finishresolve.return` blocked until
   a return (current D-378), or remove that dependency when he is staying hidden? Does she believe he is in the
   believed place, and does the fiction survive seeing him absent?
2. **When may he emerge?** Never until the operator/story says? At the end of the night? At the end of the watch
   thread? When the pair leave the room? Is "keep hiding" a new state/option, or simply an allowed continuation of the
   watcher lifecycle? Can he stay hidden across multiple encounters?
3. **Is `conceal.watcher.return` still used?** Does it remain an optional beat if he chooses/needs to come out, or is
   it replaced by the persistent-hidden design? Do D-322/D-356/D-378 remain for other watcher cases (a watcher who
   must return to keep a scene coherent) or are they superseded generally?
4. **The step-32 `moved {loc: bunkie-one}` fact.** Is that the believed-place/return target the engine has already
   applied? Should it be written while he is still hiding? The state/page at step 32 say guest-room; the fact says
   bunkie-one; what should the watcher's location and the wife's belief be while he keeps hiding?
5. **What does the watch thread do?** The `secret-voyeur-watch`/`thread-start {kind: watch}` should persist while he
   is hidden. Does the next beat use `WatcherPov` with him still concealed? Should the `conceal.watcher.return` marker
   no longer be required for the wife's return? What about the post-encounter world/regular-life beats?
6. **Scope.** Does this apply to any concealed watcher (closet, doorway, curtain, car, camera) or specifically to the
   husband hiding in a closet at this moment? Does it apply only to the husband, or also a participating watcher?
7. **Acceptance.** A new session must show: he takes cover and watches, the encounter ends, the wife returns and the
   night continues with him still hidden (if that is the ruling), no forced `conceal.watcher.return`, his knowledge
   preserved, and no teleport. If he emerges later, the emergence is staged, not a silent state move.

**Current state / no change.** No code/content/pack change. D-322/D-356/D-378 remain the current implementation and
the decision log; this issue records the operator's differing intent. If the operator rules to supersede them, add a
new decision entry, implement the watcher-persistence slice, add targeted tests, and accept on a new session.

## Discussion pass (2026-12-24) — verified evidence and hard constraints (no ruling yet; no code change)

- **Q4 (the `moved {bunkie-one}` fact) is answered [journal; code].** Step-32 `DramaFacts` has `f32:4 moved {a: husband,
  loc: bunkie-one}` (Prose, Public, truth 1). The step-32 `VerificationJson` records a `presenceRejections` entry with
  `DRAMA-PRES-004`: guest-room → bunkie-one has no declared adjacency, "the movement was discarded and nobody moved."
  The state snapshot at step 32 has wife, other and husband all in `guest-room`; the wife's latest `seen` of the husband
  is `guest-room` (same step). A rejected presence fact still commits as an event (`PresenceFacts.cs:8-13`), which is
  why it is in the journal. It is **not** the believed-place/return target and the engine did not apply it. The step-32
  page says the guest-room closet, not bunkie-one; how the Prose extraction arrived at that fact is not established
  [inference]. This is a separate extraction-quality/observability point, not part of the keep-hiding design.
- **A same-room watcher cannot satisfy the mandatory return [code; content; inference].**
  `conceal.watcher.take.predatory` requires `together(husband, wife)` (content line 16), and `together` is co-location
  only (`CelFunctions.cs:153-184`), so the take hides him in the room where they are. `conceal.watcher.return` requires
  `not together(husband, wife)` (content line 16). A husband concealed in the same room therefore cannot be eligible for
  the return beat. `WatcherReturnPending` (`StoryletSelector.cs:295-297`) is true when `AwaitingReturn` holds and a
  believed place exists; `ApplyWatcherReturnReservation` throws `DRAMA-CFG-003` if it is pending and no eligible
  `content:watcher-return` storylet exists (`StoryletSelector.cs:4240-4265`), and `conceal.watcher.return` is the only
  `content:watcher-return` entry. **Inference:** after this session's next finish + resolve, if he is still concealed in
  the guest-room with the pair there, the next planning step would hit that throw. This is a live risk for session
  `1be74b5d` if continued, separate from the preference question. (Not observed in a night yet.)
- **The wife's return/compose assume a visible husband [code].** `finishresolve.return` requires `present(husband)`,
  binds the husband as a rendering role, and does `move_to('wife','husband')` (content line 16). `wife.composes`
  requires `together(wife, husband)` and binds him as a rendering role (content line 16). `WatcherPov.IsEncounterBeat`
  deliberately excludes the finish-return (WatcherPov.cs:134-142). Keeping him hidden therefore needs the wife's
  return/compose to proceed from her belief without rendering him visible (or a hidden variant), which is content/engine
  work.
- **A live watch thread excludes `wife.composes` [code].** `StoryletSelector.ApplyThread` excludes a Conceal beat
  (compose is `agenda:conceal` → Conceal) under a live watch unless it is an escalation/display-overture/relocation; the
  watch lane exemption covers those only (`StoryletSelector.cs:3588-3614`, 3622-3631). D-469 ended the watch on
  `watcher-returned` so compose could play. If he keeps hiding and the watch thread stays live, the wife's
  post-encounter beats need an exemption or the thread must end at resolve while the concealment persists.
- **Proposed shape (pending operator ruling, not implemented).** Separate the watch thread from the concealment state;
  make the return optional (no mandatory chain and no throw when a return is ineligible); distinguish a different-place
  return (trail) from a same-room emergence (take/closet); let the wife's return/compose and post-encounter window
  proceed from her belief without treating the concealed husband as visible; let emergence be a story beat
  (manager/operator), not a timer; keep the existing rendered-return rules when he does return (no teleport,
  believed-place move, knowing private); scope to the husband watcher.

**Continued-session evidence (2026-12-24, session `21984a4b` steps 9-17; design context only — not acceptance; parked by D-548) [journal].** The same acceptance session continued on the fixed build to head 17. The first encounter's watcher POV is present at steps 9-11 (three positions; the husband `WatcherPov` with covert + private); step 10 is the finish + scene-close; step 11 is the resolve. **Step 12 is `conceal.watcher.return`** — exactly the mandatory return D-546 objects to: the page has Ken leave the bamboo, go back through the kitchen, sit in the long couch and compose himself ("where he was supposed to have been sitting all evening"); facts `watcher-returned`, `concealed {cover: none}`, `moved` kitchen/living-room; step 13 is the wife's return, then post-encounter. So the current D-322/D-356/D-378 design still returns the watcher after the encounter; the operator's keep-hiding design is not implemented. This is evidence for the open design issue, not a defect acceptance. No code/content change.