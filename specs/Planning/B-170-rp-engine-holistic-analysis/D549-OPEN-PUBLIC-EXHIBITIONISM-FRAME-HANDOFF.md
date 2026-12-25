# D-549 — the second public encounter uses the old Open/0 plan against a Public+Covered frame: fix handoff

**Status:** OPEN DEFECT. No fix implemented. Root cause identified and implementation plan recorded below
(analysis pass 2026-12-24; no code/test/content change). Backlog **D-549**. Session `21984a4b` second encounter
`enc:25:2` (steps 25-26). **D-546 remains parked** (special watcher situation; not judged here). D-543/D-544/D-540
accepted on this session; D-545 acceptance still owed. D-441/D-442 closed (D-542); D-447 accepted-advance remains.
**Operator ruling (2026-12-24).** D-549 is the **covered-facade** fix only. Exhibitionism in Public
(`policy.public.exposed.exhibition`) is **out of scope and is not to be enabled or made to work in this item**; its
absence is not a defect and must not be tested or included in acceptance. The old `Open/0` row must not drive a
Public+Covered v2 encounter plan.

**What happened.** After the first encounter and its return/post-encounter, the wife displays to the other man,
the other man makes an overture, and the husband takes cover. The second encounter opens in the **living room** at the
Long Dining Table while the party is still at the cards/hearth. The pair's page is public view (`Nobody turned`; Dana
passes close) and the husband has a `WatcherPov`; the party guests are in the room. Engine data:

- **Plan step 25 [journal]:** `act.grind.through-cloth.other`, living-room, 3 positions; `brief.actKind: open`;
  `brief.situation: Open` with `actBudget: 0`, `finishAllowed: false`; `brief.actBudget: 0`,
  `brief.actFinishAllowed: false`; `sceneOpens: true`; **no** `facadeSightline`, **no** cover. The pair contract is
  the **conceal** frame ("Nobody knows where she is: her husband is somewhere else..."; "a witness may be present and
  may watch"), the third position is husband `WatcherPov`. Steps 25-26 both have this shape.
- **Encounter frame step 25 [journal]:** `policy.public.covered.brief`; axes
  `Public/Covered/Absent/Brief/Spontaneous/One`; `actBudget: 2`; `finishAllowed: 1`; `materialContext:
  living-room|...|living-room.couch-back-hearth|...`. No `cover` fact at step 25; the husband is `concealed dark`
  (step 24, the parked D-546 watcher special).
- **Page [journal]:** Becky and Dean at the **near end of the long dining table** in the living room; Priya, Marcus,
  Dana and Graham at the card table/hearth; "Nobody turned"; Dana passes close; the room is a party. They are not
  behind the long couch/couch-back cover.
- **Policy content:** `policy.public.exposed.exhibition` (Public+Exposed, the Exhibitionism-in-Public policy) exists
  and is active; it is **not** the frame selected. The plan is the old Open/0 row; the frame is Public+Covered.

**Defect.** The second encounter has three mutually inconsistent representations:

1. **Plan:** old `Open/0` with no finish and no cover; no `FacadeSightline`.
2. **Encounter frame:** Public+Covered/Brief, budget 2, finish allowed, room-cover context.
3. **Page:** an open/public party scene at the dining table, with the husband hidden and watching.

The old `Open`/`0/no-finish` plan is the exact legacy kind the operator said should be removed and replaced by
**Exhibitionism in Public (Public+Exposed)**. Because the plan's `actKind` is `open`, the D-544/D-545 cover-placement
and hidden-frame rules (which key on the facade/covered beat) do not apply; because the frame says `Covered`, the page
is claiming a cover the pair are not behind. The Exhibitionism policy `policy.public.exposed.exhibition` is not
selected. The plan's 0/no-finish also disagrees with the frame's budget 2/finish allowed — the second encounter's
finish is at risk or will use the wrong budget.

This is **not D-546**: the husband hiding in the alcove and watching is the parked special watcher situation, and its
keep-hiding design is not judged here. The defect is the old Open/0 plan vs Public+Covered frame vs the public page,
and the missing Exhibitionism policy.

**Evidence [journal; code; content].**

- Session `21984a4b` steps 25-26: plan `actKind open`, `situation Open/0`, no `facadeSightline`; frame
  `policy.public.covered.brief` Public/Covered/Absent/Brief/Spontaneous, budget 2, finish true; page at the dining
  table with the party; no cover fact at 25.
- `ActSituationKind.Open` / `actsituation.open` still exist in the v2 code; the old `Open` row has `actBudget: 0`,
  `finishAllowed: false` (D-527 cleanup gap previously recorded). The session now shows the old kind in the live plan.
- `policy.public.exposed.exhibition` content exists (Public+Exposed, budget 2, finish allowed, CurrentOnly, floor 0);
  it is not selected.
- D-544's `FacadeCover.RoomCoverHidesPair` and the D-545 `FacadeCoverClause` placement clause apply to covered
  facade/contact beats; the plan's `actKind open` bypasses them. The D-545 fix was therefore not exercised on this
  second encounter either.

**Observed outcome after the public opening (session continued to head 38) [journal].** The second encounter did not
finish under the old Open/0 plan. Step 27 `world.commit.a-private-room` routed the pair to `bunkie-one`; the successor
frame is **`policy.private.long.one`** (Private/None/Absent/Long/Spontaneous/One, `actBudget: 5`, finish allowed,
`routeCompletedAtStep: 27`). Steps 28-31 are private `act.kiss` / `act.kiss.other.hungry` / `act.oral.mutual` /
`finish.him`; step 31 finishes In Mouth Swallow and closes scene 2 (`reason: satiety`); step 33 `finish-resolved`. The
finish therefore used the private-long frame, not the old Open/0. The public opening beats 25-26 still have plan
`Open/0` vs `policy.public.covered.brief` and a public page; the plan's old Open label also persists on the route at 27
while the frame is private. **D-549 remains open as the plan/frame/contract mismatch at the public opening (and the old
Open label on the route), not as a finish block.** Step 32 `conceal.watcher.follow` / step 34
`conceal.watcher.return` are the parked D-546 special watcher situation and are not judged here.

**Required behaviour (operator ruling: covered facade only).**

- The second encounter uses the covered/facade plan: place the pair at the room cover (the long couch/bar, per D-545),
  use the hidden frame and cover clause, and make the page match the cover; no public-view staging.
- The plan, the encounter frame and the page must agree; the plan's old `Open/0` must not be the source of a
  Public+Covered v2 encounter, and the encounter budget/finish must come from the frame/policy.
- Retire the old `ActSituationKind.Open`/`actsituation.open` from the v2 plan path for this encounter (keep only the
  v1 compatibility/replay if still needed).
- Exhibitionism in Public is out of scope: do not select, enable, test, or add content/policy wiring for
  `policy.public.exposed.exhibition` in this item.
- No universal pre-encounter gate; D-441/D-442 stay closed; D-447 accepted-advance stays.

**Tests to add.**

- Public+Covered test: pair at the authored cover → facade/covered plan, hidden frame + cover clause, no public-view
  page; D-544/D-545 rules still hold.
- Frame-source test: a Public+Covered opening beat with a concealed husband and visible guests resolves plan `Facade`
  with the frame's budget/finish and a populated `FacadeSightline`; no old `Open/0` row.
- Regression: old `Open` is absent from the Public+Covered v2 plan path; `Open` legacy row remains only for v1 replay
  if required; plan/frame budget/finish agree. Do not add a Public+Exposed requirement.
- Targeted tests only; report pre-existing reds separately.

**Acceptance.**

- New session: the second public encounter's plan, frame and page agree. It is Public+Covered → plan `Facade`, the
  pair are at the authored cover, and the hidden frame/page hide them. No old `Open/0` with a Public+Covered frame
  and a public page. The watcher POV remains; D-546 is not judged. D-545 acceptance remains separate.
- Session `21984a4b` is evidence, not a test bed.

**Out of scope.** Exhibitionism in Public / `policy.public.exposed.exhibition` (not to be enabled, tested, or made to
work here); D-546 (parked special watcher design); D-543/D-544 accepted; D-545 covered-facade location acceptance;
D-447 accepted-advance; D-441/D-442 closed.

---

## Root-cause analysis (2026-12-24, analysis pass; no code/test/content change)

**One-line cause [code; journal].** Two scene-kind models still coexist. The encounter **frame** is resolved from the
D-527 axes/policy model, while the **plan's** `brief.situation` / `actKind` / `brief.actFinishAllowed` are resolved
from the old four-kind `ActSituationDerivation`. In the second encounter the frame says `Facade` (Public+Covered) and
the old derivation says `Open`; `SceneBudget` copies the old derivation into the selector/open-encounter context, and
`BuildSceneBrief` uses it for the plan. The frame is therefore correct and the plan is the outlier.

**The causal chain, step by step.**

1. **Frame [code].** `EncounterPolicyContext.Open` resolves the frame through `EncounterAxesDerivation.Derive`
   (`EncounterAxes.cs:65-106`): the visible outsiders are the party guests/host, the room graph's warm-up cover exists
   for that audience (`living-room.couch-back-hearth`), the concealed husband is not a visible outsider, and the
   window is Brief. `EncounterFrameResolver.Resolve` maps Public+Covered to `ActSituationKind.Facade`
   (`EncounterFrameResolver.cs:24-26, 34-43`) and selects `policy.public.covered.brief` with budget 2 and
   finish allowed. The journaled step-25 frame is exactly that: `situationKind: Facade`,
   `policy.public.covered.brief`, axes `Public/Covered/Absent/Brief/Spontaneous/One`, `actBudget: 2`,
   `finishAllowed: true` [journal: session `21984a4b` step 25 `encounter-frame` fact].
2. **Plan [code].** `ActSituationDerivation.Derive` (`ActSituationDerivation.cs:263-289`) sees a concealed husband
   (`HusbandPresent` is false because `Facts` drops concealed agents, lines 206-210), no pair cover in force, and a
   non-private room, so it returns the `Open` complement. `DramaStepPlanner.SceneBudget` writes that result into the
   open encounter's `ActKind` (`DramaStepPlanner.cs:164-176`) instead of reading the frame's `SituationKind`.
   `DramaStepOrchestrator.BuildSceneBrief` maps `openEncounter.ActKind` back to the `Open` row
   (`DramaStepOrchestrator.cs:5048-5064`) and sets both `briefSituation` and `EncounterSituation` from it
   (`:5080-5083`). On the opening beat the brief is built at `:1350-1367` **before** the pending frame is resolved
   at `:1384-1388`, so the plan takes the pre-commit `sceneSituation` (`Open/0/false`) while the pending
   `encounterFrame` is `Facade/2/true`.
3. **Plan/frame facts in the journal [journal].** Step 25: `brief.situation` `Open`, `actBudget: 0`,
   `actFinishAllowed: false`, no `facadeSightline`; `encounterFrame.situationKind: Facade`, `actBudget: 2`,
   `finishAllowed: true`. Step 26: `brief.actKind: open`, `encounterSituation: Open`, `actBudget: 2` (the frame
   budget) but `actFinishAllowed: false` (the Open row) — the budget and finish come from two different sources.
   Step 27 (route): plan still `actKind: open`; the successor frame written by the commit is `policy.private.long.one`
   (budget 5). Step 28: plan `Private` row shows budget 3 while `encounterActBudget` is 5 — the same split persists.
4. **Why the covered-facade rules did not run [code].** `SceneBriefBuilder` computes `FacadeSightline` only when
   `frame.Situation?.Kind == ActSituationKind.Facade` (`SceneBriefBuilder.cs:213-215`); with the plan's `Open` it is
   null. `ContractBuilder` adds `FacadeCoverClause` only for `ActKind: "facade", ContactAct: true,
   FacadeSightline != null` (`ContractBuilder.cs:396-397`); `FacadeCover.RoomCoverHidesPair` requires the same
   (`FacadeCover.cs:56-60`); and `FacadeCover.Effects` receives `facadeContactAct` only when
   `sceneBrief.ActKind == "facade"` (`DramaStepOrchestrator.cs:2424-2431`). So the plan's `Open` label bypasses
   D-544's hidden stance and D-545's placement clause **and** prevents the `cover`/`cover-change` facts from being
   written at the opening commit. The next beat therefore cannot converge to the covered facade the frame already
   selected.
5. **Scope ruling [operator, 2026-12-24].** D-549 is the covered-facade fix only. Exhibitionism in Public is out of
   scope and is not to be enabled, tested or made to work in this item; its absence is not a defect. Do not
   reclassify a Covered act as Exposed and do not change `policy.public.exposed.exhibition` wiring. The plan must
   become `Facade`, the D-544/D-545 sightline/placement clauses must run, and the beat must put the pair at the
   authored cover (the long couch/couch-back zone) before contact.

**Implementation plan (covered-facade fix; Exhibitionism out of scope).**

1. **Make the frozen frame the one source for a v2 encounter beat [code].** In `DramaStepPlanner.SceneBudget`, set
   the selector/open-encounter `ActKind` (and budget/finish) from the latest frame's `SituationKind`,
   `ActBudget`, `FinishAllowed`, `PrivacyFloor` instead of re-deriving `ActSituationDerivation.Resolve`. In
   `DramaStepOrchestrator.BuildSceneBrief`, build `briefSituation`, `EncounterSituation`, `EncounterActBudget`
   from the frame (synthesize the `ActSituation` row from the frame's values, or add explicit
   `EncounterFinishAllowed`), so `brief.ActKind`, `brief.ActBudget` and `brief.ActFinishAllowed` all come from one
   policy. Remove the Open row's 0/false from the live plan path. Fail loudly (`DRAMA-CFG-003`/`002`) if a v2
   encounter plan's kind/budget/finish disagrees with its frame — no fallback.
2. **Resolve the pending frame before the opening brief [code].** Move the `ResolvePendingFrame` step above
   `BuildSceneBrief` (or pass a pre-resolved pending frame into it). Allow `SceneBriefBuilder` to carry
   `EncounterActBudget`/`EncounterSituation` on an opening beat (`SceneOpens`), not only when `HasOpenScene` is true
   (`SceneBriefBuilder.cs:67-75`). With a Framed `Facade` kind, `FacadeSightline` is computed, the hidden
   stance/`FacadeCoverClause` apply, and `FacadeCover.Effects` writes the cover/cover-change at the opening commit.
   `ContractBuilder` and the orchestrator must then place the pair at the authored cover (D-545).
3. **Align the selector's pre-pick kind [code].** A beat that may open an encounter currently reads
   `SceneSelectionContext.ActKind` default `"open"` before any frame exists; this still feeds D-271's shape gate and
   the shared-cover legality checks. Either resolve a prospective frame kind for the opening candidates (same axes
   resolution, before selection) or pass the pending frame's `SituationKind` into the selection context; do not use
   the legacy `Open` designation for a v2 opening candidate. Add a selector test that a Public+Covered opening
   candidate is evaluated as `Facade` (Quick), not `Open`.
4. **Retire old `Open` from the Public+Covered v2 plan path [code; content; tests].** Ensure no v2 plan for this
   covered encounter selects the old `actsituation.open` row. Update the remaining legacy consumers of the scene-kind
   string (`StoryletSelector.ApplyShapeGate`, `EncounterLegalityEvaluator`, `SceneBrief.ActKindPhrase`, validators/
   editor descriptors, the `Open` `ActSituation` row mapping) as needed for the public-covered facade path. Keep the
   enum/row only for v1 journal compatibility/replay if required by pinned sessions; legacy replay must read old
   journals without rewriting them. Do not add or change Public+Exposed exhibitionism selection/content wiring in
   this item.
5. **Keep the parked/special scope out.** Do not change D-546 watcher keep-hiding/return code or content; the
   concealed husband's WatcherPov behaviour in the session is the parked special situation. Do not reopen
   D-441/D-442; D-447 accepted-advance remains. Do not change D-543/D-544 accepted behaviour; D-545's acceptance is
   still separate.

**Tests to add (targeted only, per the handoff).**

- `DramaStepPlannerTests` / `SceneBriefBuilderTests`: `APublicCoveredOpeningEncounter_UsesTheFramesFacadeSituation`
  — frame Public/Covered/Absent/Brief with a concealed husband and visible guests; opening brief is `Facade`,
  budget/finish from the frame, `FacadeSightline` populated, no `Open` row. `AnOpenEncounterBeat_UsesTheFrozenFrames
  Kind_NotTheLegacyDerivation` — the step-26 shape; budget and finish both from the frame. Do not add a
  Public+Exposed/exhibitionism test.
- `SceneFrameContentTests`: `ACoveredPublicOpeningBeat_UsesTheHiddenFrameAndPlacesThePairAtTheCover` (reuse the
  D-544/D-545 fixtures; assert the hidden frame, cover placement clause, and no watch frame in the covered case).
  Keep `ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone` green.
- `FacadeCoverCapacityTests`: opening-axes test for the concealed-husband/guest case resolving Public+Covered, and a
  regression that a Covered contact under a Public+Covered frame stays legal behind the room cover.
- `D142ActSituationTests` / `SceneActBudgetTests` / `EncounterBudgetAccountantTests` / `SceneFrameStateTests`:
  update fixtures that construct a live v2 plan from the old Open row; add a negative test that a v2 plan/frame
  mismatch throws instead of falling back. Keep an explicit legacy/replay test for the old `actsituation.open` row.
- Run only the named classes/filters (e.g. `DramaStepPlannerTests|SceneBriefBuilderTests|SceneFrameContentTests|
  FacadeCoverCapacityTests|D142ActSituationTests|SceneActBudgetTests|EncounterBudgetAccountantTests|
  SceneFrameStateTests|ContractBuilderTests|RolePlayNoFallbackGuardTests`), report pre-existing reds separately;
  no full suite/harness.

**Acceptance (covered facade only).** A new session's second public encounter: plan, frame and page agree;
Public+Covered → plan `Facade`, the pair at the authored room cover, hidden frame + cover clause, no public-view
page; old Open is absent from the Public+Covered v2 plan path; watcher POV remains (D-546 not judged); D-545
acceptance remains separate. Exhibitionism in Public is not an acceptance item and must not be enabled or tested.

**Evidence inventory for this analysis.** Session `21984a4b` steps 25-28 `PlanJson`/`FactsJson` in
`DreamGenClone.Web/data/dreamgenclone.dev.db` [journal]; `EncounterAxes.cs:65-106`,
`EncounterFrameResolver.cs:24-43`, `ActSituationDerivation.cs:206-210, 263-289`,
`DramaStepPlanner.cs:148-181`, `DramaStepOrchestrator.cs:1350-1388, 2424-2431, 5048-5090`,
`SceneBriefBuilder.cs:213-215`, `ContractBuilder.cs:396-397`, `FacadeCover.cs:56-60, 97-110`,
`StoryletSelector.cs:3445-3465` [code]; `content/drama/Storylet/act.grind.through-cloth.other.md` and
`.hungry.md` `publicContact: Covered`, `content/drama/EncounterPolicy/policy.public.covered.brief.md` [content].
No code, test or content was changed in this pass.
