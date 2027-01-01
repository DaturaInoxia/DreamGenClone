# Contract contradiction audit (2026-12-26, operator: "FIX EVERYTHGN BUT PROPERLY")

**Scope.** `ContractBuilder.Build` and the clause sources it composes for one beat. This is the audit requested after session
`0bbe28ed` exposed D-576/577/578 and the step-9 fact error D-579. The owner is the composer (`ContractBuilder`), the staging
(`ActStaging`), the target-answer clauses (`AdvanceResponse`), the storylet content, and the extraction hints. The test
proves the changed conditions; the new guard is the regression net for the four composed-contract classes.

## 1. Clause sources (what the composer adds, and its consumer)

The `Build` loop's `AddDistinct(mustInclude|mustNot|privateDirectives, …)` sites (checked-in line numbers are in
`ContractBuilder.cs`; the consumer is the writer contract unless noted):

| # | source | condition | consumer / note |
|---|---|---|---|
| 1 | `SceneContinuityClause` | every beat | writer |
| 2 | `EuphemismProhibition` | ordinary acts | writer |
| 3 | husband watcher/knows/return/watched clauses | watcher frame, husband stance, watched acts | writer; D-325/D-534/D-542 |
| 4 | `FrameContinuityProhibition`/`FrameContinuityClause` | `content:frame`/`agenda:frame` | writer; D-241 |
| 5 | **`FacadeSharedSpaceProhibition`** | `request.Brief is { ActKind: "facade" }` | writer; **D-576** |
| 6 | finish landing/target/receptivity/facial clauses | finish | writer; D-453/D-465 |
| 7 | inherited staging + recent finish | previous staging / finish | writer |
| 8 | **storylet `mustInclude`/`mustNot`** (base, branch outcomes, `ContractAction`, rung, display witness) | content/branch/rung | writer + **ActDefining** (the verifier's hard act clause) |
| 9 | **`ContinuityClause` / `EscalatedContinuityClauseBody`** | open act; same code / different code | writer; **the "same act" / "escalates" question** |
| 10 | marital-room requirement/prohibition + scene condition | marital room / scene | writer |
| 11 | **`ActStaging.Clauses`** (position + entry/continuation + **control** + exposure + body naming + step + garments + stay) | act staging from the brief's surfaces/undress limit and the act's own mechanics | writer; **D-577** |
| 12 | frame, facade cover, confession, betrayal clauses | frame/cover/confession/betrayal | writer |
| 13 | hidden/exclusive-pair, other-man-target, group/pair, humiliation, binding clauses | cast/knowledge/group | writer; D-534 |
| 14 | `ContinueEncounterClause` / `RelocationClause` | open act / route | writer; route/relocation |
| 15 | claim / claim-mode / register clauses | claim/register | writer |
| 16 | private husband/return clauses | return/watcher | writer private |
| 17 | **`WifeClothedTouchEndowmentClause`** | `IsClothedTouchOfHim` + other binding | writer private; **D-578** |

The target-answer clauses (`AdvanceResponse.Clauses`) are a separate source added by the advance-response path, not by the
`Build` loop: `display` ("takes the display"), `act` (target acceptance), `formal`/immediate ("answers YES"). The target is
the consenter, not the initiator.

## 2. Conflict matrix (pairs that can be true on the same beat)

| conflict | clauses on the beat | authority / ruling | fix |
|---|---|---|---|
| **D-576** | facade no-retreat ("the pair leaving the shared space or retreating to a private room") + a route/relocation storylet's own "she leaves the room / he is there or arrives" (`brief.slip-away*`, tags `content:route`/`content:relocation`) | the authored route wins; D-241's prohibition stays on the non-route facade display/contact beats. D-535 adds `Facade → brief.slip-away`; D-540 releases the cover on the route; intent L123-136. | `ContractBuilder` skips `FacadeSharedSpaceProhibition` when `IsRelocationBeat`; guard rejects the pair |
| **D-578** | D-475 wife-palm private ("Her palm is on the front of his trousers …") + other-initiated `act.touch.clothed.other*` ("His hands on her") | the initiator is authoritative (D-524); the wife palm/endowment belongs only to the wife-initiated variants (D-573) | `IsClothedTouchOfHim` also requires `Initiator.Role == wife`; guard rejects the pair |
| **D-577** | other-initiated grind content ("He grinds her on him … he moves first") + base-copied `BetrayalWhat` "grinding herself…" / Cowboy control "She sets the rhythm" / `The act: grinding herself…` | the storylet's initiator and its authored active words decide. `act.grind.*.other*` = his act, his rhythm; `act.penetrative.ride.other` stays her ride because its content says "letting her ride: his first pace, then hers". The position control is a default, not the authority. | 12 `act.grind.*.other*` files: other-active `betrayalWhat`/body/contract; `ActStaging` control `him` for other-initiated grind; guard rejects "She sets the rhythm"/"herself"/"against him" |
| **D-577 target wording** | `AdvanceResponse.Clauses` "The wife takes the act" (target acceptance) read as the wife driving an other-initiated act | the target **accepts**; it is not the initiator | `AdvanceResponse.Clauses` says "accepts the act"; guard rejects the old "takes the act" phrasing |
| **D-579** | step-9 `overheard.what` "her name spoken out in the dark" + the page's only spoken name "Ken" (the watcher's) | the journal/page is the truth; the extraction hint must name the spoken name and whose it is | `FactType/overheard` extractionHint names the owner ("Ken's name"), not the speaker/hearer; probe/guard test pins the hint |
| **Menu / "same act"** | `ContinuityClauseBody` "does not start a different act" (same code) + `EscalatedContinuityClauseBody` "escalates the encounter" (different code) vs D-462's act menu and D-518 | same act code = continue the open act; different code = a new act (not necessarily "deeper"). The `escalated` journal value is a legacy replacement marker; the contract says "moves". The `act-closed` FactType description is operator-edited in the DB and was not overwritten. | `EscalatedContinuityClauseBody` "moves the encounter"; `ActContinuity` comment; D-142 tests; docs. The same-code continuation stays "same act" |

## 3. Authority per axis (the rulings)

- **Who acts**: the storylet's `initiator` + its authored mechanics/contract. The target's response only accepts/refuses. A
  target-acceptance clause ("The wife accepts the act", "The other man accepts the act") is not the initiator.
- **Who controls the rhythm**: the act's authored active body/mechanics. The `FrameBands` position control is the default
  for a wife-initiated/general act; the other-initiated grind is his (its mechanics move her, its register says he moves
  first). The other-initiated ride remains hers (its content says she rides).
- **When the route is allowed**: the authored route/relocation beat (`content:route`/`content:relocation`; D-535/D-540) is
  the one exception to the facade shared-space prohibition; the no-retreat clause remains on facade display/contact beats.
- **Which private clauses apply**: the wife's D-475 palm/endowment private only for the wife-initiated
  `act.touch.clothed*` variants; the other-initiated variants get his-hands-on-her, no wife palm (D-524/D-573).
- **What "the same act" means**: the act code. Same code = continue the open act; different code = the new act, with the
  neutral "moves the encounter" continuity clause. The acts are a menu; a lower/different code is legal. The `how:
  escalated` value is legacy (a different act replaced it, not necessarily deeper).
- **The guard**: `ContractContradictionGuard` (`DRAMA-CFG-006`) fails the build when one of the composed-contract pairs
  above is present. Primary fixes are at the clause sites; the guard is the regression net.

## 4. What changed (this pass)

- **Code**: `ContractBuilder` (route exemption, wife-initiated gate, guard call, "moves" wording), `ContractContradictionGuard`
  new file, `ActStaging` other-initiated-grind control, `AdvanceResponse` "accepts the act", `ActContinuity` comment.
- **Content**: 12 `act.grind.*.other*` storylets (other-active `betrayalWhat`/body/contract; `act.grind.through-cloth*`
  body/contract); `FactType/overheard` extractionHint; `FactType/act-closed` description (source; DB operator-edited
  entry skipped). Pack `drama-core@2.0.11`; manifest + seed. Seed report: 981 entries; `upgraded=13` (the 12 grind acts +
  `overheard`), `skippedOperatorEdited=2`, `unchanged=966`; the 12 grind acts and `overheard` have 2.0.11 catalog rows
  with the corrections; the `act-closed` 2.0.11 row is absent because that FactType entry is operator-edited (its 1.7.0
  row remains; the contract/code wording is fixed, the DB operator description was not overwritten).
  **Concurrent re-manifest (2026-12-26 02:29Z):** the concurrent agent re-manifested and re-seeded the pack after this
  pass — `pack.json`/`DramaContentPackState` now carry hash `265f7ee14d86ccfce705b2ab1ec17810a293914b498e0d0fef9cb63eaf84dba2`
  (our seed-time hash was `3d35552f…`); the 13 corrected rows were re-verified present.
- **Tests**: `ContractBuilderTests` (facade route, other-initiated touch private, other-initiated grind, four guard
  throws), `ActStagingTests` (other grind him / base grind her), `ActAgencyContentTests` (all other-initiated active words;
  all other-initiated grind body; overheard hint; group-act counterpart policy — the pre-existing `act.group.shared-intimacy`
  group act is multi-participant and no longer forced through the one-wife/one-other counterpart test),
  `AdvanceResponseTests` (target acceptance says "accepts" not "takes"). Targeted union **153 passed**; pack/content run
  **44 passed, 1 pre-existing red** (`PackMappingAuditTests.EveryFactTypeAndDimension_AStoryletNames_Exists`:
  `wife.realizes` names `thread-start`; unrelated to this pass) — reported separately; a separate
  `D142ActSituationTests` run is **19/20**, the pre-existing red `ActSituation_IsRefusedWhenARuleIsBroken`
  (`actBudget:7` not refused; the modified `PayloadSchemaValidator`/ActSituation schema, not the contract composer) —
  also reported separately.
- **Trail**: D-576/577/578/579 updated; D-576's earlier D-549 mis-citation corrected (D-549 is the old Open/0
  covered-facade fix, not the route; D-535/D-242 + D-540 are the route/cover). `DECISIONS` entry appended; HOLISTIC
  re-stamped; session notes and VERIFICATION-LOG updated.

## 5. Residual / acceptance

- A **new session** on the rebuilt app + pack 2.0.11 is the acceptance: the slip-away page shows the pair leaving
  together; the other-initiated clothed-touch wife private does not claim her palm on him; `act.grind.her` →
  `act.grind.her.other.hungry` continues in the staging with him moving first and no replay; the finish remains its own
  beat. The old `0bbe28ed` step 12 is evidence, not the test bed.
- Still open and not in this pass: **D-575** (display reveal/flash/facade weighting — an operator design question), the
  D-568 watcher-hearing-facade acceptance (this session's watcher is in the private garden, not a covered facade), the
  D-574 option-A stale-appointment design, the pre-existing `PackMappingAuditTests` and `D142ActSituationTests` reds
  above, and the operator-edited `act-closed` FactType description. No harness night, no publish/restart was performed.

---

## Addendum (2027-01-01) - D-621u: withdrawal vs stay-put place clause

| conflict | clauses on the beat | authority / ruling | fix |
|---|---|---|---|
| **D-621u** | generic `ScenePlaceClause(..., movement: false)` "Do not ... move anyone out of it" + a storylet carrying `withdraw('agent')` (`facilitate.give-the-room*`, `facilitate.retire-early`) | the authored `withdraw` is the beat's movement; the place clause names the departure, not a stay-put | `ContractBuilder` emits only `SceneWithdrawalPlaceClause` on a withdraw beat (departing name from role or agent id); the guard rejects a withdraw beat carrying `do not move anyone out of it` |

Evidence: session `3018b7e7-507b-47fa-9740-5bc29a76545c` step 15; tests `ContradictionGuard_RejectsAStayPutClauseOnAWithdrawalBeat`, `Build_AWithdrawalBeat_CarriesTheDeparturePlaceClause_NotTheStayPutClause`; DECISIONS D-621u; pack `drama-core@2.0.52`.