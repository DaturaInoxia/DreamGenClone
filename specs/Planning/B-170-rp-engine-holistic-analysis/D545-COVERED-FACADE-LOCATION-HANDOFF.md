# D-545 — covered facade's hidden frame is not the act's location (second encounter): fix handoff

**Status:** FIXED in code + targeted tests (2026-12-24); **acceptance still owed** — session `21984a4b` continued to
head 17 but did not exercise D-545 (its only covered facade is step 5, pre-fix, behind the sofa; no card-table/bar).
D-544 (opening contract reads the room cover at contract time) was **accepted on session `21984a4b` step 5**; D-543
(first-encounter brief watcher POV) was **accepted on step 8** of the same session; both are no longer acceptance-pending.
Backlog item **D-545**; decision D-545 in `DECISIONS.md`; Phase 8 tracker
[PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md). D-544's fix reads the room cover, not the pair's
actual place; D-545's contract placement is the separate location half. D-534 is the governing rule;
D-521/D-523/D-540/D-544 are the facade-cover chain. D-441/D-442 are closed by D-542; D-447 remains the rule.

**Defect.** In the second encounter (`enc:21:2`, `policy.public.covered.extended`, game-room, Public/Covered/Facade),
the opening act at step 21 uses the **watch** frame and stages the pair at the card table with Ken watching (D-544
recurrence). The step-21 commit writes `cover {kind: bar, scope: facade}`. From step 22, the contract uses the
**hidden** frame ("He is in the room but the cover hides them from him: he cannot see... he does not watch") and drops
the husband position — but the pair are still at the card table and Ken is still at the table, speaking in the same
room. The cover is the **bar**; the act is at the **card table**. The hidden frame is false: the cover zone is not the
act's location.

**Evidence [journal; code].**

- Step 21 plan: `actKind: facade`, `contactAct: true`, `coverKind: none`, `sceneOpens: true`,
  `facadeSightline.zoneId: game-room.bar`, `zoneLabel: "the bar"`, `reveals: "heads over the bar; the pool table cuts
  the low line"`. Contract carries the watch frame; 3 positions (wife/other/husband). Page: "At the card table by the
  window in the game room, Becky, Dean and Ken sat with the cards between them"; "Ken's chair ..."; "Ken watched from
  his chair." Facts: `scene-open enc:21:2`, `cover {kind: bar, scope: facade}`, `watched`,
  `husband-stance {stance: watches}`.
- Step 22 plan: `act.touch.clothed.other.hungry`, `coverKind: bar`, `coverEvent: "taken (bar)"`, same
  `facadeSightline` bar; 2 positions. Contract carries the hidden frame ("the cover hides them from him ... do not
  write his eyes on them"). Page: still under the card table; "Ken's voice came easy across the carpet"; the pair
  remain at the table. No husband `WatcherPov` position; no `watched` fact.
- Step 22 facts: `encounter-frame policy.public.covered.extended`, `materialChangeSeq: 1`,
  `materialContext: game-room|...|game-room.bar|bar`; no watcher position.
- The cover is room-level and locationless: `[code]` `DramaStepPlanner.cs:600-608` reads
  `ConcealmentState.InForce(view.State)`; `FacadeCover.Effects` / `FacadeCover.IsFacadeScopedCover` writes the bar
  cover; `ContractBuilder.cs:392-403` selects hidden vs watch through `ActFrames` (`ActFrames.cs:69`); the cover zone
  (`game-room.bar`) is never checked against the act's actual place (`card table`). The cover is written at the end of
  the opening commit, so the opening beat is watch (D-544), and the next beat is hidden (D-545); neither beat uses the
  pair's actual position relative to the bar.

**Effect of the D-544 fix (current tree) [code].** D-544's `FacadeCover.RoomCoverHidesPair` makes the opening facade
contract read the room cover before the cover fact exists. In this second encounter it would make the step-21 opening
**hidden** rather than watch, while the pair still stand at the card table and Ken is still at the table. D-545
therefore remains: the timing fix changes *when* the room cover is read, not *where* the pair are. `[code]`
`FacadeCover.cs:56-60` returns true solely on `ActKind == "facade" && ContactAct && FacadeSightline is not null`; the
room-graph overload at `FacadeCover.cs:68-89` reads the room cover for the audience; `DramaStepPlanner.cs:648-652` and
`DramaStepOrchestrator.cs:1696` call it. None checks the pair's position within the room. The D-544 tests are
targeted; a new-session acceptance is owed.

**Why the D-544 fix alone does not cover this.** D-544 (fixed in the tree; acceptance pending) makes the opening
contract read the room cover at contract time, so in a new session the step-21 opening would be **hidden** rather
than watch. But it still reads the room-level bar cover and does not check that the pair are behind the bar; the pair
remain at the card table, Ken at the table. D-545 is the hidden frame applied from the room cover without the pair
being at the cover zone. A Take Cover/route that actually moves the pair behind the bar, or a legality check on the
act's location, is required. The two defects share D-534's "the cover hides them" requirement; D-545 is the location
half, not fixed by timing.

**Required behaviour.**

- A covered facade's hidden frame requires the pair to be physically at the cover zone. If the pair are at the card
  table with Ken at the table, they are observable: use the watch frame and the husband's `WatcherPov`, not hidden.
- If the pair are behind the bar (the `FacadeSightline` zone), the hidden frame is valid and the husband is in the
  room, not watching; no `watched`/watch frame, no watcher position.
- The opening facade cover must be taken before the contact (D-544) and must place the pair at the cover; the hidden
  frame must not be applied from the room-level cover alone.
- No new preference rule and no universal pre-encounter gate (D-441/D-442 closed; D-447 remains).

**Fix options (operator/agent to choose).**

1. Make the facade act require the pair to route/take cover at the sightline zone (`game-room.bar`) before the
   contact; the hidden frame then follows a real covered position.
2. Make the opening facade stance/contract read the room cover the act itself uses and require the pair to be at
   that cover; if the act stays at the card table, it is a public/watched act (watch/watcher POV).
3. If the content cannot stage the act behind the bar, author a different cover zone/sightline for the card table or
   stage the act at the bar; do not claim the bar cover hides them at the card table.

**Tests to add.**

- Planner/contract/selector test for a Public+Covered facade: act at the card table (not the cover zone) → watch
  frame + husband `WatcherPov`; act behind the bar → hidden frame, no watcher position, no `watched`.
- Second-encounter route: after the opening facade act, the pair either move behind the cover (hidden valid) or the
  watcher POV is present (hidden invalid). The cover zone and the act's place must agree.
- Regression: an ordinary covered pair at the cover still hides; an ordinary public act with the husband present
  keeps watch; the D-544 opening beat uses the cover (not public view).
- Targeted tests only; report pre-existing reds separately. No full suite/harness.

**Fix implemented (2026-12-24) [code; test].** Chosen route: option 1 — the covered facade beat places the pair at the
authored cover before the contact; no content Take Cover phase and no new preference rule. `ContractBuilder` now
composes `FacadeCoverClause` as: the pair are in the shared room with the husband, the authored zone is the cover and
the reveal is what he would see, **the pair are at the cover and that cover is where the act happens**, and if the last
page left them elsewhere in the room this beat puts them behind it before the contact. The clause remains a must-include
on every rendering position of a covered facade contact (the `hidden` frame and the D-396 `conceal` replacement), so
both the opening beat and the following hidden beat establish the act's location at `FacadeSightline.ZoneId` — the bar
in session `1be74b5d` step 22. The hidden frame no longer rests on the room-level cover alone: the beat's contract
makes the cover the location it stages. The session committed no sub-room place fact (it has no `at-table` fact; the
card-table position was page text only), so there is no state input from which a watch fallback could be selected on a
location mismatch; the engine makes the cover the beat's location instead. An uncovered facade (no sightline) keeps
the watch frame and the husband's `WatcherPov` unchanged. No state/fact/content/pack change; `FacadeCover.Effects`
still writes the cover/cover-change/concealment in the opening commit.

**Tests [test].** New `SceneFrameContentTests.ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone`: a game-room
card-table chair -> bar sightline, `act.touch.clothed`, hidden frame, two positions and no husband; every position's
must-include names the bar as the cover between them and him, states the pair are at the cover and that the bar is
where the act happens, and requires the move behind it before the contact when the last page left them elsewhere;
no watch frame/watcher position. Targeted: new test **1/1**; `SceneFrameContentTests` +
`FacadeCoverCapacityTests` + `DramaStepPlannerTests` + `DramaStepOrchestratorTests` **104/104**; adding
`ContractBuilderTests` + `ExclusivePairContractTests` + `SceneBriefBuilderTests` + `FacadeCoverTests` +
`WatcherPovTests` + `RolePlayNoFallbackGuardTests` **146 passed / 4 pre-existing skipped / 0 failed**; build
**0 errors**. No full suite/harness.

**Acceptance.**

- A new first/second encounter on the republished build: the opening facade beat places the pair behind the authored
  cover; the next beat either is hidden with the pair behind the bar (Ken not at the act) or is watched with a
  `WatcherPov` (Ken at the table); the page's Ken/positions match the contract; no false hidden frame and no missing
  watcher.
- `1be74b5d` is evidence, not a test bed. D-545 is separate from D-544 (opening) and D-543 (first-encounter brief
  watcher).

**Acceptance-session continuation check (2026-12-24, session `21984a4b` steps 9-26) [journal].** Not exercised for
D-545: steps 9-11 are the hot-tub watcher acts/finish/resolve; step 12 is `conceal.watcher.return` (D-546 design
issue); steps 13-17 are the wife return/post-encounter. No second covered facade, and step 5's covered facade was played
before the D-545 fix (its plan lacks the new "The pair are at the cover..." clause) and is the long-couch Brief. The
session therefore cannot accept D-545; the fix remains source + targeted tests, acceptance owed from a new session with
a covered facade at the authored cover (the game-room bar/card-table case). D-544 and D-543 are accepted on that
session (steps 5 and 8); D-545 is separate. The second arc (steps 18-26) adds a second encounter at 25-26 using the old
`Open/0` plan against a `policy.public.covered.brief` frame and a public page — that is **D-549**, still not a D-545
covered-facade case.

**Out of scope.** D-543/D-544 implementation and acceptance; D-540 route release; D-447 accepted-advance path;
D-441/D-442 closed; D-519 grind repetition; multi-man rows of the Phase 8 matrix not exercised by this one-other-man
session.

**Operator direction after the session (D-551, 2026-12-24).** D-545's contract-placement fix did not block facade starts; the second encounter at 25-26 was old Open/0 (D-549), not a covered facade. D-545 acceptance remains owed, and the operator wants the facade take-cover to be a pre-encounter move by the wife or other man, like a flirt, as the opening, with the other actor able to follow. That is **D-551** ([D551-FACADE-TAKE-COVER-OPENING-DESIGN.md](D551-FACADE-TAKE-COVER-OPENING-DESIGN.md)); flow questions are pending, no implementation. Do not mark D-545 accepted from the current contract-placement fix alone.