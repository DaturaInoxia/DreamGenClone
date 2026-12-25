# D-549 — the second public encounter uses the old Open/0 plan against a Public+Covered frame: fix handoff

**Status:** FIXED at source + targeted tests; **rebuild/restart + a new operator session is the acceptance**.
Backlog **D-549**. Session `21984a4b` second encounter `enc:25:2` (steps 25-26). **D-546 remains parked** (special
watcher situation; not judged here). D-543/D-544/D-540 accepted on this session; D-545 acceptance still owed.
D-441/D-442 closed (D-542); D-447 accepted-advance remains.
**Operator ruling (2026-12-24).** D-549 is the **covered-facade** fix only. Exhibitionism in Public
(`policy.public.exposed.exhibition`) is **out of scope and is not to be enabled or made to work in this item**; its
absence is not a defect and must not be tested or included in acceptance. The old `Open/0` row must not drive a
Public+Covered v2 encounter plan.

**Fix (2026-12-24, implemented) [code; test].** The root cause was the two scene-kind models: the live
`ActSituationDerivation` had only the visible-husband reading for `Facade`, while the frozen D-527 frame was
Public+Covered/Facade. The fix adds the frame's `Public/Covered` reading (`ActSituationFacts.PublicCovered`) to the
live kind, so a covered public encounter derives `Facade` even with a concealed husband and no pair-cover fact yet
(`ActSituationDerivation.cs`; `DramaStepPlanner.SceneSituationFacts` reads the frame axes). The opening beat now
resolves its pending frame **before** the live kind/brief (`DramaStepOrchestrator.cs`) and the brief carries the
pending frame's budget/finish (and the open beat carries the frozen frame's budget/finish), so plan and frame no
longer disagree; `SceneBriefBuilder` accepts encounter budget/situation on an opening beat (`OpensScene`). The old
`Open/0` row is no longer the source for this Public+Covered encounter; D-544/D-545's sightline/cover clauses and
`FacadeCover.Effects` can now run on the opening beat. Exhibitionism in Public wiring/content is unchanged and out of
scope.

**Tests [test].** New `D142ActSituationTests.APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband`,
`SceneActBudgetTests.APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed`,
`SceneActBudgetTests.AnOpeningPendingFrame_FeedsTheBriefBudgetAndFinish`; updated fixtures for the required
`PublicCovered` reading and the `SceneBriefBuilder` opening-message assertion. Build **0 errors**. Targeted union
(`D142ActSituationTests`, `WatcherVisibilityTests`, `SceneActBudgetTests`, `DramaStepOrchestratorTests`,
`FacadeCoverCapacityTests`, `SceneFrameContentTests`, `SceneBriefBuilderTests`, `EncounterBudgetAccountantTests`,
`DramaStepPlannerTests`, `ContractBuilderTests`, `FacadeCoverTests`, `ExclusivePairContractTests`,
`RolePlayNoFallbackGuardTests`, `SceneFrameStateTests`, `EncounterFrameTests`, `ActBudgetPolicyTableTests`,
`EncounterRouteTests`, `PrivateRouteTests`) **382 passed / 4 pre-existing skipped / 1 pre-existing red** — the red is
`D142ActSituationTests.ActSituation_IsRefusedWhenARuleIsBroken` (the `ActBudgetCeiling` is 8 in the current tree while
the test still expects budget 7 to be refused); not caused by this change. No full suite/harness.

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

**Implemented shape (see the Fix section above; Exhibitionism out of scope).**

1. **The live kind reads the frame's Public+Covered reading [code].** `ActSituationFacts` gains the required
   `PublicCovered` reading; `ActSituationDerivation.Derive` treats it as `Facade` after `Brief`/`Private`
   precedence. `DramaStepPlanner.SceneSituationFacts` reads the frame's `Axes` (Public+Covered), and `SceneBudget`
   passes the latest frame. This keeps design §2B.3's live-kind/frozen-budget split instead of replacing the live
   kind with the frame's kind. `BuildSceneBrief` carries the frozen frame's budget/finish in the plan's situation row
   for both an open encounter and the opening beat's pending frame, so `brief.ActKind`, `brief.ActBudget` and
   `brief.ActFinishAllowed` agree with one policy. A missing pending frame on an opening beat throws `DRAMA-CFG-003`.
2. **The pending frame is resolved before the live kind/brief [code].** `DramaStepOrchestrator` pre-resolves the
   opening frame and passes it to the live derivation and `BuildSceneBrief`. `SceneBriefBuilder` accepts
   `EncounterActBudget`/`EncounterSituation` on an opening beat (`OpensScene`), not only when `HasOpenScene` is true
   (`SceneBriefBuilder.cs:67-75`). With a live `Facade` kind, `FacadeSightline`, the hidden stance/`FacadeCoverClause`
   and `FacadeCover.Effects` can run on the opening beat; the pair are placed at the authored cover (D-545).
3. **Follow-up, not included in this pass.** A beat that may open an encounter still reads
   `SceneSelectionContext.ActKind` default `"open"` before any frame exists, so D-271's shape gate and the
   shared-cover selection checks pre-pick still use that default. The selected opening act in this defect
   (`act.grind.through-cloth.other`) is not shape-exclusive, so the observed D-549 path is fixed; aligning the
   pre-pick kind needs a separate selector change/test and must not be smuggled into this defect fix.
4. **Old `Open` on the Public+Covered path [code; content; tests].** The Public+Covered covered encounter no longer
   derives/plans `Open`: the live kind is `Facade` and the brief budget/finish come from the frame. The legacy enum/
   row remains for old journal compatibility and other paths; no public-covered v2 plan selects the old Open/0 row.
   Exhibitionism in Public selection/content wiring is unchanged and out of scope.
5. **Keep the parked/special scope out.** Do not change D-546 watcher keep-hiding/return code or content; the
   concealed husband's WatcherPov behaviour in the session is the parked special situation. Do not reopen
   D-441/D-442; D-447 accepted-advance remains. Do not change D-543/D-544 accepted behaviour; D-545's acceptance is
   still separate.

**Tests added / existing coverage (targeted only).**

- `D142ActSituationTests.APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband` — the new reading returns
  `Facade` when the husband is concealed/absent, while `Brief` and `Private` still win by precedence.
- `SceneActBudgetTests.APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed` — the open beat's
  `SceneBudget` reads the frame's Public+Covered axes: live kind `facade`, budget/finish from the frame.
- `SceneActBudgetTests.AnOpeningPendingFrame_FeedsTheBriefBudgetAndFinish` — the opening brief takes the pending
  frame's budget/finish (`2`/true) and the live `Facade` kind even when the supplied situation row differs.
- Existing D-544/D-545 coverage remains green: `SceneFrameContentTests` hidden/cover-placement cases,
  `FacadeCoverCapacityTests`, `ContractBuilderTests`, `DramaStepPlannerTests`, `FacadeCoverTests`,
  `RolePlayNoFallbackGuardTests` (the new public-covered reading added no fallback).
- Run only the named classes/filters; report pre-existing reds separately; no full suite/harness. The one red in the
  targeted union is the pre-existing stale `D142ActSituationTests.ActSituation_IsRefusedWhenARuleIsBroken` (budget 7
  vs the tree's `ActBudgetCeiling = 8`).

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
Code and tests were changed for the covered-facade fix (see the Fix section above); no content/pack change, and
Exhibitionism in Public wiring/content was not touched.

**Acceptance session `27b5ca1e` (2026-12-24) — D-549 opening passes; flow blocked by D-553 (premature near-discovery close).** The Public+Covered opening at step 5 passes (plan Facade, frame Public/Covered/Brief, page behind the long couch). The flow fails at step 9: step 9 is `act.penetrative.missionary.hesitant` and the page shows the act continuing; the prose-extracted `near-discovery` fact is not supported by the page (Ken comes out and speaks at step 11), yet the engine writes `scene-close enc:5:1 reason: interruption`; step 10 `display.upskirt.daring` is the woman's offer inside the same encounter, and steps 11-16 (Ken's camera visit, the flirt, pounding, manual, finish at 16) continue the same encounter; 17-21 are resolve/return/compose/probe. The new `enc:13:2` at step 13 is downstream. The D-549 selector pre-pick / plan-frame follow-up remains a separate open item; it is not the cause of the step-9 close. D-546 stays parked (camera/watcher special; not judged). See [D553-POST-INTERRUPTION-FLOW-HANDOFF.md](D553-POST-INTERRUPTION-FLOW-HANDOFF.md); backlog D-553. D-553 is fixed at source + targeted tests (2026-12-24); D-549 acceptance remains pending the D-553 fix's new-session acceptance.