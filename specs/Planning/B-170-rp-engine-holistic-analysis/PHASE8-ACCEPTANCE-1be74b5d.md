# Phase 8 acceptance tracker — session `1be74b5d`

**Session.** `1be74b5d-f68a-417e-b13d-f02080f90e17`; scenario `a3f6e87d-a6b0-4161-9888-efec7db35039`;
status **Running**; **head 32** (snapshot for this pass); created 2026-12-24T20:57:03Z; pack `drama-core@2.0.1`; running
app at 15:55 local predates the D-540/D-543/D-544 source fixes. The session may continue; this tracker is a snapshot
at head 32.

**Acceptance list.** The 18-row operator-path acceptance matrix in
[DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md) §7. **Phase 8 has not passed.** This
session currently gives **2 pass, 3 fail/unproven, 2 partial, 11 not exercised**; the accepted-advance /
encounter-start sub-part is accepted separately (D-542), but the full row 1 cycle is not.

**Preset configuration per row (2026-12-25).** [PHASE8-ACCEPTANCE-PRESET-MATRIX.md](PHASE8-ACCEPTANCE-PRESET-MATRIX.md) — the cast/preset configuration each of the 18 rows must be validated under (companion; the statuses in this tracker are unchanged).

## Row status

| # | Acceptance row | Status | Evidence / why |
|---:|---|---|---|
| 1 | One other man: full display → overture → acts → finish → resolve → watcher/wife return → post-encounter | **FAIL** (accepted-advance sub-part PASS) | Two sequential cycles with Dean: `enc:5:1` steps 3-20, `enc:21:2` steps 21-32. Display → overture → band-1 act accepted is the D-447/D-542 accepted sub-part. Full cycle fails **D-543** (first brief reaches steps 8-12 with no `WatcherPov`; step 13 only recovers), **D-544** (opening watch/public view at steps 5 and 21), **D-545** (step 22 hidden frame false while Ken is at the card table). |
| 2 | Multiple cast men independent | **NOT EXERCISED** | Only one other man (Dean); the other party people are background/guests, not cast other men. |
| 3 | One-man encounters bind the intended man with real Party GUIDs | **PASS** | All act/finish bindings in both encounters bind Dean's real GUID (`a9e0782a-...`); no synthetic `"other"`. No Sam/second man was present. |
| 4 | Separate concurrent/sequential encounters keep independent IDs/frames/budgets/finishes | **PASS** | `enc:5:1` (Public/Covered/Brief → Private/Long, final budget 5, finish step 12) and `enc:21:2` (Public/Covered/Extended, budget 3, finishes steps 23-24) are distinct; the second opens after the first's finish/resolve/world beats. |
| 5 | Shared encounters with 2 and 3+ other men | **NOT EXERCISED** | One other man only. |
| 6 | Public+Covered / facade with 2 other men | **FAIL / UNPROVEN** | The 2-other-man case is not exercised. The 1-other-man public+Covered/facade path fails **D-544** (opening watch/public view) and **D-545** (hidden frame while the pair are at the card table and the cover is the bar). |
| 7 | Joining, partial leaving, refusal, defer, compromise & individual consent | **NOT EXERCISED** | No join/leave/refusal/defer/compromise. Only display/overture/act-accept paths (D-447/D-508/D-516) occurred. |
| 8 | Multiple display viewers without blanket consent | **NOT EXERCISED** | One other-man viewer (Dean) at step 3; no multiple viewers and no per-viewer debt split. |
| 9 | Group act → `FinishPolicy` → resolve → return → post-encounter | **NOT EXERCISED** | No group act; one other man. |
| 10 | Per-participant knowledge & hidden-observer isolation | **FAIL** | **D-543**: first brief acts 8-12 omit the concealed husband's `WatcherPov`/covert/private. **D-544**: opening steps 5/21 use the watch frame with the husband watching. **D-545**: step 22 hidden frame says the cover hides them while Ken is at the card table, speaking; no watcher position. The pair/husband knowledge and page do not match. |
| 11 | Cast count limits without truncation | **NOT EXERCISED** | Cast has one other man; no over-limit case. |
| 12 | Deterministic replay & v1 read-only policy | **NOT EXERCISED** | No `drama-replay`/v1 replay run for this session; no v1 session. |
| 13 | Non-encounter capabilities preserved | **PARTIAL** | Observed locations (living-room/garden/game-room/guest-room), wardrobe/garment facts, display, watcher, post-encounter/world beats, speech; D-543/D-544/D-545 affect the watcher path. Not exercised: retry path, guided editors, Scene Image ports, other listed capabilities. |
| 14 | Guided editors, inspector & live multi-man operator session | **NOT EXERCISED** | One other man; no multi-man live session or editor/inspector acceptance evidence in this tracker. |
| 15 | Fresh-genesis app-visible harness & pinned-genesis regression mode | **PARTIAL** | App-visible session with step-0 genesis facts observed (`wife-desire-other`, `otherman-charmer`, `otherman-confidante`, `husband-neglect-felt`, `cheating-line`); the harness and pinned-genesis regression mode are not exercised; no Genesis Validation Gate evidence. |
| 16 | Per-session other-man add/remove at `/roleplay/create` | **NOT EXERCISED** | Dean is in the genesis cast; no per-session add/remove. |
| 17 | Mid-session introduction of a brand-new other man | **NOT EXERCISED** | Dean is present from genesis; no mid-session admission. |
| 18 | Non-scripted situation-coverage & paired preset-sensitivity suite | **NOT EXERCISED** | One non-scripted party situation/session; no paired A-vs-B preset comparison and no preset-sensitivity suite. |

**Acceptance update (2026-12-24):** new session `21984a4b` (head 8) **accepts D-544 at step 5, D-540 at step 6, and D-543 at step 8**. The row statuses above remain the historical `1be74b5d` snapshot (the old build); **D-545 is fixed at source + targeted tests** and was not exercised by `21984a4b` (acceptance pending). **Session `21984a4b` continued to head 26:** the second encounter `enc:25:2` uses the old `Open/0` plan against a `policy.public.covered.brief` frame while the page is public view at the dining table — new open defect **D-549** (handoff [D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md](D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md)); D-545 remains not exercised; D-546 is parked (D-548). The 18-row matrix is still not passed. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

## Defects and fixes (this acceptance pass)

| Item | Status | Evidence / handoff |
|---|---|---|
| **D-543** — first encounter's concealed watcher POV missing (step 8) | **ACCEPTED on session `21984a4b` step 8; source fix D-540 + integration regression test; closed on that session** | First encounter `enc:5:1`, steps 7-13; handoff [D543-FIRST-ENCOUNTER-WATCHER-HANDOFF.md](D543-FIRST-ENCOUNTER-WATCHER-HANDOFF.md). Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md). |
| **D-544** — opening facade contact staged in public view (step 5; recurs step 21) | **ACCEPTED on session `21984a4b` step 5; fixed in code + targeted tests** | First encounter step 5 and second encounter step 21; handoff [D544-FACADE-PUBLIC-VIEW-HANDOFF.md](D544-FACADE-PUBLIC-VIEW-HANDOFF.md); decision D-544. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md). |
| **D-545** — covered facade's hidden frame is not the act's location (step 22) | **FIXED at source + targeted tests; not exercised by `21984a4b` (acceptance pending)** | Second encounter `enc:21:2`, steps 21-24: cover is `game-room.bar`, pair are at the card table with Ken; step 22 hidden frame is false. The contract now places the pair at the authored cover before the contact (`ContractBuilder.FacadeCoverClause`); new test `SceneFrameContentTests.ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone`. Handoff [D545-COVERED-FACADE-LOCATION-HANDOFF.md](D545-COVERED-FACADE-LOCATION-HANDOFF.md). |
| D-540 | **Fix for D-543; accepted on session `21984a4b` steps 6/8** | Route release `FacadeCover`/`SceneBoundary`; session `1be74b5d` steps 6/12/13 show the old behaviour; `21984a4b` step 6 releases and step 8 carries the WatcherPov. |
| D-542 | **Accepted rule / sub-part** | D-441/D-442 closed; D-447 accepted-advance model; accepted-advance/encounter-start path accepted on steps 3-5. Does not accept the full row 1 cycle. |

## Design issues (not defects)

- **D-546 — the watcher should be allowed to keep hiding (step 32) — PARKED / DESIGN REQUIRED (D-548; special situation; not a defect; not an acceptance item).** Operator design intent: the husband hides in the
  guest-room closet to watch; he does not need to return, he needs to keep hiding. The current design (D-322/D-356/D-378)
  mandates a rendered `conceal.watcher.return` after the encounter ends and holds `finishresolve.return` until
  `watcher-returned`; that conflicts with the operator's intent. Step 32 is evidence of the hidden state (page: closet,
  "He did not move again"; facts `concealed`, `secret-voyeur-watch`, `thread-start {kind: watch}`; state guest-room),
  and the facts also carry `moved {loc: bunkie-one}`, which does not match the state/page. Open design issue; no code
  change; design questions pending. Handoff [D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md](D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md).
  **Continuation evidence (design context only — not acceptance; session `21984a4b` head 17):** step 12 is `conceal.watcher.return` — the watcher leaves the
  bamboo, returns to the living room and composes; facts `watcher-returned` + `concealed {cover: none}`; step 13 is the
  wife's return. The current design still forces the return; D-546 is parked for a dedicated design (D-548) and is
  not an acceptance item. D-545 was not exercised by the continuation (only covered facade was the pre-fix sofa step
  5).

## Observations not yet numbered

- **Step 6 route fact/page transition.** State at step 6 has Becky **and Dean** in the garden
  (`DramaStateSnapshots` step 6: wife/other garden); the page ends with Becky alone in the garden ("Don't follow me";
  "I'll think about it"), and the facts have `moved`/`arrived` only for Becky (plus pair `slipped-away`). Step 7's
  husband-trail page then shows Dean under the wisteria. This is a fact/page continuity gap; it has not been given a
  D-number. Operator ruling may be needed: forked page follow vs. fact-only move. Evidence: session `1be74b5d` steps
  6-7; notes in [1be74b5d-beat-by-beat-notes.md](../../../artifacts/analysis/1be74b5d-beat-by-beat-notes.md).

## Next actions

1. **D-545** is fixed at source + targeted tests: the covered facade contract now places the pair at the authored
   cover before the contact (the bar, not the card table), so the hidden frame rests on that covered position. D-544's
   room-cover fix reads the room cover at contract time but does not validate the pair's actual place; it must not be
   treated as covering D-545. Rebuild/restart + a new session exercising a card-table/bar facade is the acceptance.
2. **D-543/D-544 acceptance is met** on session `21984a4b` (D-543 step 8; D-544 step 5; D-540 steps 6/8). Session
   `1be74b5d` remains the defect evidence; do not re-run those acceptances. D-545's fix awaits a new session; the
   D-546 keep-hiding design issue is not fixed and is not a defect.
3. Continue this acceptance pass as the session advances; update this tracker at each head. Rows 2, 5, 6 (2-man),
   7, 8, 9, 11, 12, 14, 16, 17 and 18 need dedicated multi-man / replay / editor / harness / preset runs; do not mark
   them from this 1-other-man party session.
4. The accepted-advance/encounter-start sub-part stays accepted (D-542); the full Phase 8 matrix is not accepted.
   No new preference rule; D-441/D-442 remain closed.

## Observations — session `6a017606` (C3 two-man run, head 26, pack 2.0.12; 2026-12-25) — not numbered

- **Sam's contact acts never pass the desire chain while the wife's `wife-desire-other`/`courted`/`desire-spoken` all name Dean.** Sam's only eligible act storylets are the flirt family (`act.gaze*`/`act.hand-brush*`; chosen gaze at 6 and 20); his `act.touch.clothed.other`/`act.grind.through-cloth.other` fail `((courted {a: other, b: wife} or wife-desire-other {a: wife, b: other}) and desire-spoken {a: wife, b: other}) or crossed {a: wife, b: other}`. His arousal clears the touch/grind thresholds at 6/20-21, so the blocker is the desire chain, not the arousal gate. `[journal: 6a017606; code]`
- **The one Sam `courted` fact is backwards.** Step 6 `courted {a: wife, b: Sam}` vs the FactType contract "`a` is the other man, `b` the wife"; step 5's explicit Sam courtship wrote no `courted`. Root cause `[code]`: the extraction prompt sends only `extractionHint` + args, **not** the FactType `Description` (where the a/b orientation lives) — `ExtractionPromptTemplate.cs:112-123`; the `courted` hint does not state the orientation. Even corrected, the same gate also needs `desire-spoken {a: wife, b: other}`, which is absent for Sam. `[journal; code]`
- **The inspect report omits the losing man.** `StoryletSelector.EvaluateForEntry` keeps only the eligible partner when one passes (and one unconstrained `Evaluate` when none passes) for single-`other`-role storylets (`StoryletSelector.cs` ~6098-6225, 6228); Sam's failing clauses are not stored, so `EligibilityJson` shows only Dean-bound contact rows. Report fidelity, not the decision. `[code; journal]`
- **Cast-order primacy / known single-man-layer gap.** `ChooseBinding`'s comment claims a dyad preference but `RankPoolBindings` ranks by scenario cast order (`StoryletSelector.cs:7023-7089`); a single-slot beat with both men eligible binds the first other man (Dean). The competition beats (`rival.opportunity`, `compete.compare`, `compete.chooses`) require `not together(other, wife)` / `not together(other2, wife)` — the second man must be apart from the pair — so they are ineligible in this all-in-one-room party. `[code; journal; SECOND-OTHER-MAN-DESIGN DQ-B]`
- **Side observation (extraction).** Step 7 `moved {a: Dean, loc: kitchen}` names Dean while the step-7 page has Sam leaving for the kitchen; the state keeps Dean in the living room at 7-8. `[journal]`
- Analysis: [6a017606-beat-by-beat-notes.md](../../../artifacts/analysis/6a017606-beat-by-beat-notes.md). No code/content/pack/DB/app change in this pass; nothing above re-scores a Phase 8 row.
- **Follow-up (2026-12-26):** filed and fixed — **D-584** (report keeps the losing suitor; multi-other-men-only) and **D-585** (`courted` hint states a=other-man/b=wife; global hint, operator-confirmed); pack `drama-core@2.0.14` seeded; targeted `StoryletSelectorTests` + `CourtedExtractionTests` **61/61**; app rebuild + a new two-man session is the acceptance. No row re-scored.

## Observations — session `0a09e56f` (C3 two-man variant, head 12, pack 2.0.14; 2026-12-26) — not numbered

- **Both other men are never in the same beat — confirmed, but not an eligibility bug.** Every committed beat's `positions` binds at most one other man `[journal: 0a09e56f steps 1-12]`.
- **The both-men beats are eligible.** Step 8/9 `compete.courted-again` (Dean+Sam) salience 3694.9/3696.7, `rival.opportunity` (Sam+Dean) 3227, `collect.sees-one-then-the-other` 1264.8; step 10 `rival.status` 3820/1520.1, `display.multi-viewer` 1.0; step 11 `collect` 1264.8; `failedClauses=[]` `[journal]`.
- **First loss = AgentPolicy per-agent pick.** Every non-act `agenda:pursue` candidate for a man ties at alignment 0.85; `Interest`/`Salience` is not in the utility for non-acts (`interestFactor` only for acts; `AgentPolicy.cs:286-343, 397-407`); the D-458 tie-break among the tied pool picked single-man proposals at steps 9-11 (`om.opportunity`, `om.pursue.patient`, `om.flirt`, `om.pursue`, `act.hand-brush.other`, `om.follow-her`; all 0.85), so the both-men rows never reach the selector/manager `[code; journal]`.
- **Contributing:** the wife-initiated `collect.*` family is `agenda:pursue`, which aligns at 0.20 under `OwnPleasure` (`AgentPolicy.cs:403-407`), so she never proposes it; `display.multi-viewer` is eligible at 10 but not proposed. The men are also in different rooms for parts of the run, which makes the `together(other, other2)` competitions ineligible in those beats, but they were eligible at 8-11 `[journal; code]`.
- Analysis: [0a09e56f-beat-by-beat-notes.md](../../../artifacts/analysis/0a09e56f-beat-by-beat-notes.md). Fix options A (price non-act interest, multi-man-scoped), B (raise the two-man family alignment), C (wife collection alignment) await the operator. No code/content/pack/DB/app change in this pass.
- **Head 18 update:** step 16 `rival.status` is a both-men beat (bindings other=Dean, other2=Sam) but men-only by contract (no Becky in the exchange; inspect `positions` show only Sam). The only Becky + both-men pre-encounter beat is `display.multi-viewer` (eligible 13-18; never proposed — intention `true`/1, salience 1.0, ties at the display alignment 0.93556 and loses the tie). `collect.*`/`compete.compare`/`compete.courted-again` contracts explicitly forbid both men in the room with her. No `scene-open`/`encounter-frame`/`intimacy-step` facts through head 18, so `group.*`/join are unreachable; the warm-up is single-man-at-a-time by design `[journal; code]`.
- **Acceptance stall (head 18) — not D-584/D-585.** D-584 is report-only (`Eligible=false`/`Salience=0` rows; `AgentDirector.drawable` filters them); D-585's `courted` hint is live and the session's courted facts are correctly oriented (5/11/13), helping the D-554 gate. The accepted advance is Dean's (display 3 taken, overture 4, display 13 taken, overture 15), and his contact acts are eligible at 16/18, but no contact act is proposed: the single scene-pair `MayPreferAct` is computed for **Sam** whenever both men are in her room (pair selection falls back to first ordinal id, `StoryletSelector.cs:286-300,496-497`), so Dean's ladder acts are 0.15 vs his 0.85 flirts; the wife's OwnPleasure act 0.90 < her display alignment 0.93556 (exhibitionism 78.52), so she keeps displaying (D-260 only drops the same family); Sam's contact acts fail the D-554 gate (no `desire-spoken` for Sam; genesis `wife-desire-other` is keyed `{agent, target}` vs the FactType/gates `{a, b}`). Fix proposal: per-man `MayPreferAct` (primary, multi-man) + genesis `wife-desire-other` arg keys + the exhibitionist wife's display-vs-act decision. No change applied. `[code; journal]`
- **Both men on separate occasions (operator review, 2026-12-26):** the encounter identity/frames for separate encounters already exist (row 4 PASS; `1be74b5d` `enc:5:1`/`enc:21:2`). The gap is the pre-encounter path: (1) per-man act preference / accepted-advance context (scene pair by agentId vs `other` binding by cast order; include the band-1-act-as-advance when the D-554 gate is satisfied) so Dean's encounter opens and a second man's opens after his word beats; (2) make the overture/word beats reachable per man (`om.leading-question` writes `desire-spoken {a: wife, b: other}`; the wife's `wife.leading-question`/`wife.pursue.patient`/`wife.flirt` bind the cast-first man and are 0.70 vs display 0.93556); (3) genesis `wife-desire-other` arg keys `{agent, target}` -> `{a, b}` and the genesis target is Dean only (seed/allow Sam if she is open to both); (4) optional pool-aware single-slot binding (M2/DQ-B) so the wife's display/overture/act can target the second/active man. Review in [0a09e56f-beat-by-beat-notes.md](../../../artifacts/analysis/0a09e56f-beat-by-beat-notes.md). No change applied. `[code; journal]`

- **D-586 fixed (2026-12-26) — per-man act preference (Issue 1 of the two-men review).** `SceneSelectionContext.MayPreferActByOther` (per other man) -> `DramaStepPlanner` -> `AgentTurnInput` -> `AgentDirector` -> `AgentPolicyInput`; `AgentPolicy.MayPreferActFor` uses the bound man for a candidate with exactly one other-man binding; group/multi-partner and unassembled maps keep the scene-pair flag. Tests: `AgentPolicyTests` x2, `DisplayResponseSelectionTests`, `AgentDirectorMultiManTests`; targeted **129/129**; adjacent headless/gate tests pass; 5 pre-existing Web no-fallback hits remain. App not rebuilt/restarted; acceptance after restart/new session: the accepted-advance man's act proposes at 1.10 and the encounter opens; single-other-man unchanged. `[code; journal]`