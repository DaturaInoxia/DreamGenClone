# D-543 — first encounter's concealed watcher POV is missing: fix handoff

**Status:** **ACCEPTED** on session `21984a4b-eaa6-42d6-8e58-824f09414942` step 8 (2026-12-24): the first encounter's
brief act after the watcher trail has the third husband `WatcherPov` position, the `watch` covert + private, and the
pair contract on the conceal frame with no stale cover. D-540 (the facade-cover release) is implemented in the tree and
has the exact-path integration regression test. Session `1be74b5d` remains the committed defect evidence and must not be
mutated. Backlog item **D-543**; fix decision **D-540**; D-441/D-442 were closed by **D-542** (D-447's accepted-advance
model remains the rule). Acceptance notes:
[21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

**Operator report (verbatim).**

> "session 1be74b5d-f68a-417e-b13d-f02080f90e17 step 1be74b5d-f68a-417e-b13d-f02080f90e17:step:8:1 (step 8) Missing Husband Concealed watcher prose and private"

> "WAS NOT SUPPOSED TO BE FACADE it was a brief entounter on iis own"

**Defect.** The first encounter `enc:5:1` has no concealed-watcher POV in its brief acts. The encounter opened at step
5 (`scene-open enc:5:1`, living-room); the step-6 route `brief.slip-away.hungry` moved it to the garden as
`policy.private.long.one` (Private/None/Absent/Long); step 7 `conceal.watcher.trail` established the husband as
`concealed {cover: dark}`, `moved {husband, garden}` and `vantage`. Step 8
(`act.grind.through-cloth.other.hungry`, garden) has only the wife and other positions; no husband `WatcherPov`, no
husband `<covert id="watch">` and no husband `<private>`. The step is a **brief**, not a facade; the only facade element
is the stale step-5 `cover {kind: sofa, scope: facade}` that was never released when the pair slipped. Step 12's finish
released the cover (`cover kind: none`); step 13 `finishresolve.mouth.swallow` then got the `WatcherPov` position and
the `watched` fact. The first encounter's brief acts (steps 8-11) are the defect window.

**Evidence [journal].**

- Step 5: `scene-open enc:5:1`; `encounter-frame policy.public.covered.brief`; `cover {a: wife, b: other, kind: sofa,
  scope: facade}`; `cover-change {to: sofa, how: taken, scene: 1, scope: facade}`; dyad concealment 50.
- Step 6: successor `encounter-frame policy.private.long.one`, `currentLocationId: garden`,
  `routeCompletedAtStep: 6`, `MaterialChangeSeq: 1`, `husbandRole: Absent`; `slipped-away {how: unnoticed}`.
- Step 7: `concealed {agent: husband, cover: dark}`, `moved {husband, garden}`, `vantage {agent: husband, ...}`.
- Step 8 plan: only `4a3e7417...` (wife) and `a9e0782a...` (other) positions; the pair contract includes “He is in the
  room but the cover hides them from him: he cannot see what they are doing, he does not watch…” (the `hidden`
  frame). No `WatcherPov` position.
- Step 12: `finish` + `scene-close enc:5:1 reason: satiety`; `cover` release `{a: wife, b: other, kind: none}`.
- Step 13: `finishresolve.mouth.swallow` has the third position
  `e5043e83...` (husband) `kind: WatcherPov`, `covertActionIds: ["watch"]`; `watched {a: husband, b: wife}`.

**Root cause.**

1. D-521's opening facade contact act auto-wrote the room cover into the same commit
   (`FacadeCover.Effects`): `cover {kind: sofa, scope: facade}`.
2. D-523's `scope: facade` keeps that cover out of the Brief-kind derivation (`SceneSituationFacts` /
   `FacadeCover.IsFacadeScopedCover`) but does not scope it to a location. `ConcealmentState.InForce` is
   locationless, so the sofa cover continued to hide the pair from the husband in the garden.
3. `WatcherPov.AgentId` requires the concealed husband to perceive at least one participant
   (`ConcealmentState.Perceives`). With the pair still under the sofa cover, `Perceives` is false and
   `WatcherPov.AgentId` returns null.
4. With no watcher id, `ContractBuilder` selects the `hidden` frame (no watcher POV, “he cannot see”); no husband
   position is appended. Step 13 only recovers after step 12 releases the cover.

**Required behaviour (spec).**

- D-316: on an act beat where the concealed husband is in the place and can see a participant, the engine appends a
  `WatcherPov` position after the pair's positions: the pair's act is the public scene, his view is the `watch` covert
  and his private. The pair's page stays from their own belief; the watcher is not part of the pair's plan.
- D-534: the `hidden` frame is for a covered pair the husband cannot see. It must not be used when the husband is a
  concealed watcher with a vantage. The pair's scene uses the `conceal` frame (D-316 W4b); his `WatcherPov` carries
  what he sees.
- D-535: the facade-to-brief slip is the route; the facade sofa is not the pair's brief cover.
- D-540: `SceneBoundary.ReleaseFacadeCoverOnRoute` releases a facade-scoped cover for the pair on the committed route
  (a `cover` release `kind: none` plus `cover-change {to: none, how: left, scope: facade}`); ordinary pair covers are
  untouched and the route successor frame is still written. With the pair no longer concealed, the existing D-316
  predicate returns the concealed husband and `ContractBuilder` appends the `WatcherPov` position.

**Current fix [code; test].** D-540 is implemented: `SceneBoundary` Stage 3b calls
`ReleaseFacadeCoverOnRoute`; `FacadeCover.LeftHow` is the cover-change word. Tests:
`FacadeCoverTests.FacadeCover_IsReleasedWhenThePairRouteToTheBrief`,
`FacadeCoverTests.OrdinaryPairCover_IsNotReleasedWhenThePairRoute`,
`WatcherPovTests.AReleasedFacadeCover_DoesNotHideThePairFromTheConcealedWatcher`. The exact-path regression test is now
present: `FacadeCoverTests.ReleasedFacadeCover_BindsTheConcealedWatcherOnTheNextBriefAct` (opening facade cover ->
committed private route -> trail `concealed`/`vantage` -> `ConcealmentState.Perceives` true -> `WatcherPov.AgentId` is
the husband -> contract frame `conceal` -> wife/other/husband `WatcherPov` with the `watch` covert and no hidden
clause). Targeted: `FacadeCoverTests` **17/17**; union of `FacadeCoverTests` + `WatcherPovTests` +
`WatcherPovContractTests` + `PrivateRouteFrameTests` + `SceneBoundaryTests` + `ConcealmentMultiParticipantTests` +
`PrivateRouteTests` + `FacadeCoverCapacityTests` **149/149**; build **0 errors**. No content/pack change.

**Remaining agent work.**

1. Rebuild/restart the app and create a **new** session (session `1be74b5d` is evidence; do not mutate it). Use the
   normal flow: facade contact opens the encounter with the room cover, route to the brief, `conceal.watcher.trail`,
   then the next act.
2. On the first brief act after the trail, require the plan to have **three** positions: wife, other, husband
   `WatcherPov`; the pair's contract on the `conceal` frame (no “the cover hides him / he does not watch”); the
   render contains the husband's `<covert id="watch">` and `<private>`; the old sofa cover is not in force in the
   garden; no `hidden` frame on the watcher act.
3. If it is still missing, check in this order: the route step wrote the `cover` release and `cover-change`; the
   next beat's `ConcealmentState.Perceives` is true; `WatcherPov.AgentId` returns the husband (concealed, colocated
   with the scene, sees a participant, encounter beat, not already rendered); the husband's `AgentControl` is Engine;
   `ContractBuilder` appends the `WatcherPov` position; the prompt/render includes his positions. Do not add a new
   preference rule, do not restore D-441/D-442, and do not use the old Open/exhibitionism path as a workaround.
4. Done: the integration test for the exact path (facade cover → route → watcher trail → first brief act) is
   `FacadeCoverTests.ReleasedFacadeCover_BindsTheConcealedWatcherOnTheNextBriefAct`: the plan/contract has the third
   `WatcherPov` position, the pair contract is the conceal frame with no hidden clause, and the `ConcealmentState` no
   longer hides the pair from the watcher. It is a targeted xUnit test, not a SessionHarness night.
5. Acceptance is a new session; the committed `1be74b5d` step 8 remains the original defect evidence.

**Out of scope / separate.** The opening facade beat's own `watch` frame (`watched`/`husband-stance watches` at step 5)
is the D-534 opening-beat gap; D-540 does not change the opening beat's already-built contract. The D-441/D-442
pre-encounter gate is closed by D-542; D-447's accepted-advance model remains the rule. The old
`ActSituationKind.Open`/`actsituation.open` legacy row is a separate cleanup item.

**Evidence paths.** Session `1be74b5d` steps 5/6/7/8/12/13 (`DramaSteps.PlanJson`, `DramaFacts`,
`DramaStateSnapshots`); `artifacts/analysis/1be74b5d-beat-by-beat-notes.md`; D-540 and D-542 in
`DECISIONS.md`; D-316/D-521/D-523/D-534/D-535/D-540 in `ENCOUNTER-ENGINE-REFERENCE.md`.

**Acceptance (met — 2026-12-24, session `21984a4b` step 8).** New session on the fixed build: step 5 opening facade
hidden behind the long couch; step 6 route writes the cover release and moves the pair to the hot-tub; step 7
`conceal.watcher.trail`; step 8 `act.penetrative.missionary` has 3 positions, the third husband `WatcherPov` with
`covert {actionId: watch}` and private, and the pair contract is the conceal frame (not hidden). D-543 is accepted; the
D-544 opening is accepted on the same session at step 5. Acceptance notes:
[21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md). D-545 (cover-location) is
fixed at source + targeted tests and awaits a new-session acceptance; D-546 (keep-hiding design issue) remains open;
the checklist above is now regression history.
