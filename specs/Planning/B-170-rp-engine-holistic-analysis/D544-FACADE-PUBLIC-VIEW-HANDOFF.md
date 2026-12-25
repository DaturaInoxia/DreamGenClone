# D-544 — the opening facade contact is staged in public view, not behind the room cover: fix handoff

**Status:** **ACCEPTED** on session `21984a4b-eaa6-42d6-8e58-824f09414942` step 5 (2026-12-24): the opening
`act.touch.clothed.other` has 2 positions, the hidden frame + the long-couch `FacadeCoverClause`, the page places them
behind the long couch with Ken in the couch not watching, and there is no `watched`/`husband-stance`. Backlog item
**D-544**; decision D-544 in `DECISIONS.md`. D-540 (routing cover release) does **not** fix the opening beat; D-543
covers the separate missing brief watcher POV (also accepted on `21984a4b`). D-441/D-442 are closed by D-542; D-447's
path-aware accepted-advance model remains the rule. Acceptance notes:
[21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

**Operator report (near-verbatim).** "the did a Grind in public view not concealed" — session `1be74b5d`, step 5
(`act.grind.through-cloth.other`).

**Defect.** The opening facade contact was staged in the open, in front of the room, with the husband watching, even
though the plan carried a facade sightline and the commit wrote the sofa cover. The page is a public-view grind, not a
covered facade act; the cover fact written afterwards does not match the page.

**Evidence [journal; content; code].**

- Step 5 plan `facadeSightline`: vantage/zone `living-room.couch-back-hearth` ("the long couch's back", kind
  `sofa`, state `partial`, reveals "heads above the back; the hands and lap behind it hidden"); `actKind: facade`;
  `contactAct: true`; `coverKind: none` at plan time; `sceneOpens: true`.
- Step 5 positions' contract carries the **watch** frame: "He is in the room and excluded from it: he watches, his
  hands do not touch her, and he is not spoken to. Write what he sees she is doing, not what he feels." and "a witness
  may be present and may watch." It does **not** carry the facade cover clause ("heads above the back; hands/lap
  behind it hidden").
- Step 5 page: "at the end of the dining table"; "the edge of it against the back of her hips"; "the wide front
  window over the table"; "the room had filled up; there were people on the floor"; "Ken ... watched them"; "he did
  not look away." The act is not behind the couch; the hands/lap are not hidden by the sofa; the husband watches.
- Step 5 commit: `cover {kind: sofa, scope: facade}`; `cover-change {to: sofa, how: taken, scope: facade}`; dyad
  concealment 50; `watched` + `husband-stance {stance: watches}` from the prose.
- Code path (re-verified 2026-12-24): `[code]` `DramaStepPlanner.cs:600` reads
  `ConcealmentState.InForce(view.State)`; lines 601-603 compute `husbandCanSeePair`; line 608 passes it to
  `SituationStance.Of`. `DramaStepOrchestrator.cs:2419-2426` builds `FacadeCover.Effects` in the commit, after the
  plan/contract is built. `ContractBuilder.cs:392-403` applies `FacadeCoverClause(facadeSightline)` only when
  `frame is { Id: "conceal" }`; the clause is at `ContractBuilder.cs:3470-3473` and begins "They are in the same shared
  space as the other people and her husband: ... is the cover between them and him — ...". Step 5 selected `watch`, so
  the opening contract never received that clause; the D-534 hidden frame only applies to a later beat.
- The authored Take Cover beats cannot fill the gap: `cover.pair.take` requires `exists(fact('intimacy-step'))`;
  `frame.cover.take` requires an open scene (`scene-open` > `scene-close`); at step 6 `frame.cover.take` is also
  blocked by `dyad.concealment` (D-521 set it to 50), and `cover.pair.take` by
  `encounter:the-open-act-owns-the-beat`. D-521's auto-cover pre-empts the authored beat.

**Verified checks (2026-12-24) [journal; code].**

- Data read from session `1be74b5d`: `DramaSteps.PlanJson` step 5, `DramaSteps.EligibilityJson` steps 5 and 6,
  `DramaFacts` step 5, and `RendersJson` step 5.
- Plan step 5: `coverKind: "none"`, `coverLift: "none"`, `facadeSightline.zoneId: "living-room.couch-back-hearth"`,
  `zoneKind: "sofa"`, `reveals: "heads above the back; the hands and lap behind it hidden"`, `actKind: "facade"`,
  `contactAct: true`. The `FacadeCoverClause` text ("They are in the same shared space as the other people and her
  husband: ... is the cover between them and him — ...") is **absent**; the watch text ("He is in the room and
  excluded from it: he watches...") is **present**.
- Render step 5: "at the end of the dining table", "the wide front window over the table", "there were people on the
  floor", "Ken ... watched them", "he did not look away."
- Facts step 5: `cover {kind: sofa, scope: facade}`, `cover-change {to: sofa, how: taken, scope: facade}`, `watched`,
  `husband-stance {stance: watches}`.
- Eligibility step 5: `frame.cover.take` failed `["fact:scene-open", "fact:scene-close"]`; `cover.pair.take` failed
  `["fact:intimacy-step"]`. Step 6: `frame.cover.take` failed `["dyad(wife, other).concealment"]`; `cover.pair.take`
  failed `["encounter:the-open-act-owns-the-beat"]`.
- Frame mapping: `[code]` `ActFrames.cs:69` returns `SceneStance.Watches` when `husbandCanSeePair` is true, else
  `SceneStance.Hidden`; the watch frame and its `watched` marker are at `ActFrames.cs:93-100`; the hidden frame is at
  `ActFrames.cs:102-109`. Step 5's plan uses the watch frame, matching `husbandCanSeePair == true` at that point.
- The planner/code path: `[code]` `DramaStepPlanner.cs:600-608`; commit effects: `DramaStepOrchestrator.cs:2419-2426`;
  cover-clause gate: `ContractBuilder.cs:392-403`; clause text: `ContractBuilder.cs:3470-3473`.

**Spec.**

- D-534: in a covered facade the husband is in the room and not watching; the cover hides the pair from him; the
  pair's contract must say the cover hides the act, not "he watches." The opening beat's page violates this.
- D-521/D-523: the facade contact act is legal through the room-cover reading; D-521 writes that cover into the
  same commit; D-523 scopes it so the encounter does not become Brief. The bridge did not make the opening contract
  covered; it wrote the state after the page was already public.
- D-535: the route to the brief is separate; the D-542 closing of D-441/D-442 does not change the visibility rule.
- D-447: the path-aware accepted advance allows a band-1 immediate act as the advance. That is a **consent** rule,
  not a visibility rule; the public-view staging is still a D-534 defect. Do not "fix" this by rejecting the
  band-1 act as the accepted advance (the operator closed D-441/D-442 in D-542).
- The operator's earlier expectation: the facade has its own Take Cover beat before the contact; the engine currently
  bypasses it with D-521's auto-cover. The fix must either make the cover beat play before the contact (content/phase)
  or make the opening contract/stance read the room cover the act itself uses. No new preference rule is needed.

**Code map.**

- `DramaStepPlanner.cs:600-608`: stance/perception from committed concealment; the opening beat has no cover fact.
- `ActFrames.cs:69` and `93-109`: `husbandCanSeePair` selects watch vs hidden; watch text and `watched` marker; hidden
  frame.
- `ContractBuilder.cs:392-403`, `3470-3473`: `FacadeCoverClause` only when `frame is { Id: "conceal" }`; the clause
  text; watch frame selected at step 5; hidden frame is not applied.
- `FacadeCover.Effects` / `FacadeCover.IsFacadeScopedCover`; `DramaStepOrchestrator.cs:2419-2426` commit call.
- `SceneBriefBuilder` / `RoomGraph.ReadFacadeForAudience`: the `FacadeSightline` is authored and present.
- `ActFrames.Select` / `SituationStance.Of`; `ConcealmentState.InForce`/`Perceives`.
- Content: `cover.pair.take`, `frame.cover.take` (post-open gates); `publicfacade.*` (unaware/inattentive gates).
- `D-521`, `D-523`, `D-534`, `D-535`, `D-540`; D-543 handoff for the separate brief watcher POV.

**Required behaviour / acceptance.**

- The opening facade contact must be staged behind the room cover the facade legality used (the `FacadeSightline`):
  the cover clause is in the pair's contract; the husband is in the room and not watching; no `watch` frame, no
  `watched`, no `husband-stance watches` from the frame.
- The pair either plays the authored Take Cover beat before the contact or the opening contract/stance reads the room
  cover the act takes; in both cases the cover state is in force **at the contract**, not only at the commit.
- After the cover, the route to the brief and the watcher POV follow D-535/D-316/D-540. D-543's brief POV remains a
  separate defect.
- Acceptance is a new session: the opening facade act is behind the cover (no public-view staging), the page matches
  the cover, and the D-534 hidden-frame acceptance is met on the opening beat; do not mutate `1be74b5d`.

**Tests to add.**

- Planner/contract test for an opening covered facade: `SceneStance.Hidden`, contract carries the facade cover clause,
  no watch frame, no `watched`/`husband-stance watches` from the frame; an ordinary (uncovered) facade still uses
  watch as D-534 intends.
- If the content Take Cover route is chosen: a selector/content test that the cover beat is eligible before the first
  true act and is chosen before the contact; no D-521 auto-cover pre-emption.
- Targeted tests only; report pre-existing reds separately. No full suite/harness.

**Out of scope.** D-543 brief watcher POV; D-540 route cover release; D-441/D-442 closure (D-542); D-447 accepted
advance; D-519 grind repetition; old `ActSituationKind.Open` legacy cleanup. No code/content/pack change in this
defect-logging pass.

**Fix implemented (2026-12-24) [code; test].** The opening contract/stance route was chosen (not the content Take
Cover route): the room cover the facade act is legal through is read at contract time, before the commit writes it.

- `FacadeCover.RoomCoverHidesPair(SceneBrief)` (orchestrator) and `FacadeCover.RoomCoverHidesPair(LocationDefinition,
  StoryletEntry, IReadOnlyList<string>, int)` (planner) expose the same room-graph reading the selector and the brief
  use: the selected beat's facade family hidden from every visible audience vantage. A missing beat or audience fails
  loudly; no audience or no room cover is false, never an invented cover.
- `DramaStepOrchestrator` computes `husbandCanSeePair` with `!FacadeCover.RoomCoverHidesPair(sceneBrief)`, so the
  opening facade contact's `sceneStance` is `Hidden` while no cover fact exists yet; `watcherId` is therefore null
  (no watch frame, no watched fact, no watcher position).
- `DramaStepPlanner.StanceForBeat` (and `Direct`) reads the room cover before the committed concealment, so the
  director's Terms are the hidden stance on the opening beat too. Existing D-534 concealment perception is unchanged.
- `ContractBuilder`: a `hidden` frame on a facade contact act with an authored `FacadeSightline` now composes the
  `FacadeCoverClause` beside the hidden frame clause (the conceal-frame D-396 replacement is unchanged). The opening
  contract therefore says the couch hides the hands/lap and that he does not watch, and uses the hidden
  exclusive-pair clauses (no "a witness may be present and may watch").
- No content/pack change. `FacadeCover.Effects` still writes the cover/cover-change/concealment in the opening
  commit; the contract and the commit now read the same cover.

**Tests [test].** `SceneFrameContentTests.AnOpeningCoveredFacadeContact_UsesTheHiddenFrameAndTheRoomsCoverClause`
(hidden frame, no `watched` write, facade cover clause + reveal, no watch clause, no watcher position);
`AnUncoveredFacadeContact_StillUsesTheWatchFrame` (ordinary uncovered facade keeps the watch frame/watcher);
`DramaStepPlannerTests.OpeningCoveredFacade_StanceReadsTheRoomCover_NotOnlyACommittedCoverFact`;
`FacadeCoverCapacityTests.RoomCoverHidesTheOpeningFacadeAct_FromTheVisibleAudience` (husband/guest vantages; clear
guest line is not cover). Final targeted union (`SceneFrameContentTests` + `DramaStepPlannerTests` +
`FacadeCoverCapacityTests` + `FacadeCoverTests` + `ArcSliceOneCoreTests` + `ContractBuilderTests` +
`ExclusivePairContractTests` + `SceneBriefBuilderTests` + `DramaStepOrchestratorTests` +
`RolePlayNoFallbackGuardTests`) **252 passed / 4 pre-existing skipped / 0 failed**; build 0 errors. No full
suite/harness.

**Acceptance (met — 2026-12-24, session `21984a4b` step 5).** The new session's opening `act.touch.clothed.other` in
the living-room has 2 positions; both pair contracts carry the hidden frame + the long-couch `FacadeCoverClause`; the
page places them on the floor behind the long couch with Ken in the couch not watching; there is no `watched` fact and
no `husband-stance watches` from the frame. D-544 is accepted. Session `1be74b5d` remains evidence, not a test bed;
D-543's brief POV and D-540's route release were accepted separately on the same new session.

**Phase 8 tracker / D-545 cross-reference (2026-12-24).** Session `1be74b5d` exposes the same opening facade pattern at **step 21** (second encounter `enc:21:2`, `act.touch.clothed`, game-room). The separate **D-545** defect is the cover-location half: the pair remain at the card table with Ken at the table while the cover is the bar; the D-544 room-cover fix reads the room cover at contract time but does not validate the pair's actual place, so it does not resolve D-545. D-545's separate contract-placement fix is now in the tree (`ContractBuilder.FacadeCoverClause`; see its handoff) and awaits a new-session acceptance. See [D545-COVERED-FACADE-LOCATION-HANDOFF.md](D545-COVERED-FACADE-LOCATION-HANDOFF.md) and the Phase 8 tracker [PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md).