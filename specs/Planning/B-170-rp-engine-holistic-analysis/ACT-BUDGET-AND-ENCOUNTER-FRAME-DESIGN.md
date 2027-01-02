# Act Budget and Encounter Frame — design

## D-527 policy-source override (2026-12-21)

`[code]` Production opening frames use `EncounterPolicyResolver`, not `ActBudgetPolicyTable`: the exact ten authored
`content/drama/EncounterPolicy` rows select budgets/finish/routes from participant-aware axes. Time is the existing
place/environment `OpportunityBand` narrowed by `FrameBands.Narrower`, with `Open` folded into `Long`; no time matrix
or new threshold exists. Required maximum budget comes from UI-backed `EngineSettings.encounter.maxActBudget`.
Genesis records the scope-resolved `EncounterPolicy` versions in the session pin; the runtime does not substitute
active-catalog policy rows when the session pin is absent.
`[code]` `SceneBoundary` re-resolves material successors after presence/membership changes; `EncounterPolicyContext`
keeps ordinary unchanged frames frozen. Identity, opening location and landed intimacy-step history survive a revision.
`[code]` This slice preserves distinct landed-step accounting, not DQ-2's unimplemented weighted `storylet.budgetCost`
accountant. See handoff 01 §6 and `EncounterPolicyResolverTests`; no night acceptance is claimed.

**Status: planning contracts locked 2026-12-14; S1 and S2 landed 2026-12-14/15; S3 (start-rung preference and state-aware exposure) landed 2026-12-15; S4 (failed-act consistency) landed 2026-12-15; the D-382 finish-promotion ordering fix landed in the S2 pass (2026-12-15); the D-379 correction after the failed night `1e56d413` is source + targeted-tested (2026-12-15, §13.15); D-379 is not accepted and the fresh non-harness night is still owed.** This is the design for the
encounter's budget and placement. It supersedes the implementation choice in D-227 that made `OpportunityActBudget` the
primary budget source over the situation. It does not supersede D-226's ruling that a short budget may start high and a
long budget may build slowly: it implements that ruling without flattening every situation into the same budget.

**Phase gate.** The architecture is settled; the next phase is S1 only after an explicit implementation **go**. The
four open implementation choices have been resolved by the operator (see §2A). They are contracts, not options to
re-decide during coding. Draft D-379 code exists, but it is incomplete and must not be treated as a working subsystem.
No runtime code is part of this documentation pass.

**Review gate (2026-12-14, later).** An independent plan review verified the cited session journal and code claims.
Its findings in §2B are now part of the plan. S1 was **blocked by two contract gaps (§2B.1 and §2B.2)**; those gaps
were then resolved by the operator's per-kind packet/one-budget-one-finish-behavior ruling (D-379B). S1 may therefore
proceed when the operator says **go** and is handed over with the scope below.

**Evidence.** The independent verification is recorded in §11. It confirms the Brief situation 2 -> effective 8,
the co-located concealed husband, `presence:scene` failures, open-garden undress, and removed-clothing failures. `[journal:b1ed44a5]`
It confirms the D-227 source line, the `FactArgs` boolean rejection, the draft frame read/write defects, and the
absence of a working resolver. `[code: DramaStepOrchestrator.SceneBudget; FactArgs; EncounterFrame; DramaStepCatalog]`
It catches two errors in the draft plan that this document must resolve before S1.

**Evidence.** Session `b1ed44a5-6651-4c90-b454-fc3cee359620` (the Party) steps 8-14. The frame is `situation.kind=brief`,
`situation.actBudget=2`, and the effective budget is `actBudget=8` because the garden place and party environment are
both `long`. Step 13 `act.undress` is selected in `Secluded Garden — Hot Tub Overlook`; step 14 select `act.bare-skin`
with mechanics that require a shirt/top after they were removed. Earlier high acts failed `presence:scene` because their
`private-if-needed` relocation returned null while the wife and the other man were in the same garden as the concealed
husband. The budget's primary source is `DramaStepOrchestrator.SceneBudget` line
`OpportunityActBudget(catalog, state, sceneLocation) ?? situation.ActBudget`, added by D-227. [journal/code]

---

## 1. The problem in one sentence

The engine conflates **the situation** (what kind of encounter this is), **the opportunity** (how much time/room exists),
**the place** (where it happens), and **the act** (what the state permits), so a brief quickie in a long opportunity becomes
an eight-act encounter in a public place, and the higher acts that should route away collapse to `presence:scene`.
[code/journal]

### What must remain true

- A brief encounter can be 2 acts, start at any rung the wife's state admits, and finish there.
- A private planned rendezvous can be 3-8 acts, build gradually, and stay in one private place.
- An act can route the pair to a private place once; after that repeated relocation is not required.
- Exposure/undress is constrained by the place; an open party garden cannot host nudity/full ladder.
- World beats never alter the encounter frame.
- Lateral/state-driven ladder semantics remain; this design does not force an ascending sequence.
- No fallback/default values: missing required budget/route configuration fails with a named diagnostic.

---

## 2. Separate the three decisions

| decision | owner | what it answers |
|---|---|---|
| **Situation** | `ActSituationDerivation` + `ActSituation` table | What kind of encounter is this? |
| **Encounter frame** | new `EncounterFrameResolver` + `ActBudgetPolicy` catalog data | How many acts, which start-rung rule, current vs routed location, and whether the actors choose a route? |
| **Act/finish choice** | `StoryletSelector`, `LadderPolicy`, finish reservations | Which state-legal act is next, and when is the finish? |

**The frame is not the selector.** The selector must not infer an 8-act budget from a long room, and the frame must not
pick an act.

## 2A. Locked implementation contracts (operator-approved 2026-12-14)

These four decisions close the design review. They are the implementation authority unless superseded by a later
append-only operator decision.

### 2A.1 The policy key is `durationIntent`, not the director's `intent`

The policy's `Urgent | Ordinary | Lingering` value MUST be named `durationIntent` in the implementation.
`EncounterIntentBuilder` already produces a different kind of `Intent` (the situation terms used by the director), and
the two must not be unified or allowed to share a vague label. `[code: EncounterIntentBuilder, DramaStepOrchestrator]`

Phase 1 uses one authored policy row per situation kind. The row key is `(situationKind, durationIntent)`, with the
orthogonal field made explicit. Multi-row selection, when introduced, MUST use a separately documented, deterministic
input rule; it must not infer the duration from the director's situation intent by assumption.

### 2A.2 A policy resolves exactly one budget number

The implemented `ActBudgetPolicy` contract is a **single** `ActBudget` value per `(situationKind, durationIntent)` row.
`AllowedBudgets` is not wired into runtime resolution in this phase. Multiple candidates remain a future extension and
require authored selection rules that map explicit state/time inputs to a single result.

The resolver MUST NOT invent a best/average/nearest candidate, evaluate hidden prose, or call `FrameBands.ActBudget` to
enlarge a policy row. Opportunity may be retained only as a diagnostic/narrowing input inside authored policy.
Configuration chooses the number; missing configuration fails `DRAMA-CFG-002`.

### 2A.3 Existing routing machinery is the only router

The private route MUST reuse the existing selection/reservation and D-284 route-out machinery. Do not add a second
router. The route producer is an ordinary eligible, selected storylet/action with an authored relocation destination.

The contract is:
- an act that requires private satisfies that requirement where the pair currently are, or requires an eligible route;
- only a route reserved/selected by the existing path can become the route producer;
- resolution happens once, for that selected route;
- the rendered beat moves the pair and writes the route result into the frame;
- subsequent acts read the frame's location and do not re-run `private-if-needed`;
- no destination means the route is ineligible with a named reason; it does not fall back to the current public place;
- an interrupted route leaves the frame unchanged and cannot be silently consumed by a later act.

The route producer, destination-resolution call, reservation path, and frame write must be named in the S2
implementation plan before code starts.

### 2A.4 Frame persistence uses canonical fact values

`EncounterFrame` uses a sibling `encounter-frame` fact, not an extension of `scene-open`. This keeps the scene boundary
record stable while the frame receives route updates. `[code: FactType scene-open; EncounterFrame design §3]`

`FactArgs.Require` permits only strings and decimals, so every persisted frame argument MUST be one of those. Booleans
are persisted as numeric `0`/`1`, never JSON booleans. Every field has its own canonical argument:
`encounter`, `scene`, `policyId`, `situation`, `durationIntent`, `actBudget`, `startRungMode`, `locationPolicy`,
`routeRequired`, `mayRouteToPrivate`, `privacyFloor`, `openSceneLocationId`, `currentLocation`, optional
`routeDestination`, `routeCompletedAtStep`, and `budgetReason`.

`FromFact` must read the same field names it writes: policy id from `policyId`, opening location from
`openSceneLocationId`, current location from `currentLocation`, and route location from `routeDestination`. The draft
implementation's shared `currentLocation` and `budgetReason` reads are defects, not accepted behavior.

---

## 2B. Independent plan review - required corrections (2026-12-14)

The review verifies the architecture and the earlier four controls. It also identifies two contracts that the
implemented design must answer; §2A must not be read as authorizing code around them.

### 2B.1 RESOLVED - a per-kind policy packet selects one complete policy

Operator, 2026-12-14: **"we should have 1 policy per matrix cell, so we can make any variation we want for any
combination. For example Facade Brief could have a low, mid, high variant. We may want something different in each one.
We then pick ONE, and that is the one that is used for that encounter."** The same decision applies to the budget:
**"this will also need to be a poilcy picked by the per-kind packet."** and the packet has **"one selector, which
selects ONE budget and ONE finish behavior."**

S1 therefore has these contracts:

- a `BudgetPolicy` is a **matrix cell** keyed by every independent policy axis needed to describe the encounter
  (`situationKind`, `durationIntent`, privacy/route class, and any future explicit axis). Each cell owns its own
  budget, start-rung mode, route fields, and finish behavior. Low/mid/high variants are separate cells, not values in
  a list inside one row and never options the resolver ranks here.
- a `PerKindPolicyPacket` is the selection unit for a situation kind. It carries one explicit selector value and
  resolves exactly one cell. A Facade brief packet selects one Facade policy; a Private packet selects one Private
  policy. Brief and Private can have different matrix shapes without flattening into one shared table.
- The selector is one explicit input. For S1 it is a **session/scenario-authored `budgetPolicyId`**, supplied by the
  guided editor and persisted on the session (the same pattern as authored setting choices). It is not inferred from
  the director's `Intent`, from `FrameBands`, or from prose. The authoring UI must display the cell chosen and its
  resolved values. The draft per-`(kind, intent)` `ActBudgetPolicyTable.Resolve` key does not choose a cell.
- The selected id must exist in the matching per-kind packet and must match the packet's kind and every axis in the
  cell. A missing, duplicate, mismatched, or ambiguous cell is `DRAMA-CFG-002` naming the packet and cell. No ordinary
  fallback, no alphabetical first, no nearest budget, and no code default. Delete the draft's Ordinary-row fallback.
- A `BudgetPolicySelection` is a distinct resolver output, not a raw policy row: `(packetId, selectedPolicyId,
  actBudget, finishAllowed, startRungMode, route fields, budgetReason)`. The `budgetReason` names the packet and
  selected cell; it does not alter behavior.

This supersedes only the earlier *mechanism* of one row per `(situationKind, durationIntent)` and the draft
`AllowedBudgets` array. The operator-approved direction remains: many variations are authored, the packet selects
one, and that one is frozen on the encounter frame. **One selected policy, one budget, one finish behavior.**

### 2B.2 RESOLVED - the selected policy owns finish behavior

The selected matrix cell carries `finishAllowed` itself. It is frozen onto `EncounterFrame` with the selected budget.
`FinishPending` remains derived, never authored:

```text
FinishPending = frame.finishAllowed
                && frame.actBudget > 0
                && (ActsLandedInKind >= frame.actBudget || ActRungs.IsTop(openActCode))
                && !HasHisFinish(scene)
```

This preserves the current facade behavior (`Facade` budget 2, finish permitted), Brief 2, Private 3+, and Open 0
without a finish. `ActSituation.FinishAllowed` is not consulted at runtime after the policy/frame is selected. The
current content migration must carry the existing `ActSituation` value into every authored cell, not silently change
it. S1 tests each of those four kinds' selected behavior.

**Implication:** the frame is now resolved from the per-kind packet selection, not re-derived from a single generic
`(kind, durationIntent)` lookup. `situationKind` only tells the selector which packet to read; the packet's explicit
selector names the exact policy.

### 2B.3 Frozen policy kind and live situation kind are different readings

The frame's `situationKind` governs **budget and route policy only**. It does not replace the per-beat live
`SceneSituationFacts` derivation for act legality, contracts, exposure, or facade behavior. A mid-scene change (for
example a visible husband arrives) may change the live kind without rewriting the frame's budget or route.
`ActsLandedInKind` keeps its present live-kind accounting; it is not retargeted to the frozen kind. A world beat still
reads the stable frame. [code: `SceneSituationFacts`, `ActsLandedInKind`, D-368]

### 2B.4 `privacyFloor` has one owner; `opportunityFloor` is not a hidden budget selector

The design must name one authored source for private-place legality. The options are the existing `ActSituation.Private`
row for situation derivation or the policy row for route/exposure policy; the two fields must not be alternative
sources. The S1 plan must state the owner. **STATED (S1, 2026-12-14):** the CELL owns route/exposure privacy — its
`privacyFloor` is frozen on the encounter frame for the route/exposure policy; the `ActSituation` row's floor remains
the live `Private`-derivation input only (the same frozen-kind/live-kind split as §2B.3). The two readings are
different questions and never substitutes.

`opportunityFloor` is **excluded from S1** unless it has an authored, exact meaning. It may not narrow or reject a budget
in phase 1 unless the operator adds that rule with a named input and test. Opportunity remains diagnostic outside
the authored row; the D-227 `FrameBands.ActBudget` override is not restored by a differently-named field. **S1
authored no `opportunityFloor` field at all.**

### 2B.5 Frame update and journal semantics

- Readers take the **latest** `encounter-frame` fact for the open encounter by committed step/fact order. The first
  fact opens the frame; a route appends a successor; no reader uses a latest-by-writer accident. The round-trip and
  route tests must pin this.
- A session with no `encounter-frame` must not silently fabricate one for an already-open encounter. S1 must choose a
  named fail-fast/restart/re-pin policy for pre-frame open sessions. A newly opened encounter resolves its frame once.
  Current sessions created before the pack/policy exists are not retroactively migrated by a hidden code path.
- Rename the value type to `DurationIntentKind` and the frame's `DurationIntent`; this is stronger than the earlier
  `durationIntent` field rename, because it removes the draft enum/type collision with `EncounterIntent`.
- Malformed/missing frame facts use `DRAMA-CFG-003` with fact id and argument. Missing policy rows use
  `DRAMA-CFG-002`. The S1 tests pin both.
- Canonical argument naming uses one consistent suffix style when the fields are written. If `openSceneLocationId`
  is kept, `currentLocationId` and `routeDestinationId` are also canonical; writer and reader use exactly the same
  names.

---

## 3. The encounter frame — one stable state object

A new immutable `EncounterFrame` is resolved when the encounter opens and stored in the sibling `encounter-frame`
fact (not `scene-open`). It is not recomputed for world beats. It is refreshed only by a deliberate routed location
transition, which records the new frame rather than replacing the old one. The persisted argument names are the
canonical names in §2A.4; `EncounterFrame.ToFact` / `FromFact` must round-trip every one.

```text
EncounterFrame
  encounterNumber
  sceneNumber
  situationKind          Brief | Private | Facade | Open
  durationIntent         Urgent | Ordinary | Lingering
  policyId               authored diagnostic id of the selected matrix cell
  actBudget              integer (the one selected budget)
  finishAllowed          bool (the one selected finish behavior)
  budgetReason           packet id + policy id + source/read diagnostic, not behavior
  startRungMode          Any | State | Low | High
  locationPolicy         CurrentOnly | RouteIfNeeded | RouteRequired
  routeRequired          bool
  mayRouteToPrivate      bool
  privacyFloor           number
  openSceneLocationId    string
  currentLocationId      string
  routeDestinationId     string?  (null until resolved)
  routeCompletedAtStep   int?
```

### Continuity rules

- A world beat, a watcher beat, or an ordinary continuation reads the same frame. It may not reset kind, budget, or
  route.
- A route is a real selected beat. It must be eligible on its own and must render the move. It updates only
  `routeDestinationId`, `routeCompletedAtStep`, and the location fields; it does not silently re-open a different
  budget.
- If a route cannot resolve a destination, the route candidate is ineligible with a named reason. Private acts that
  require it are excluded. There is no fallback to the current public place.
- If the current location changes without a route, the open frame remains the authority until the scene closes or a
  route legitimately changes it (the D-366/D-368 world-beat fix).

---

## 4. The budget policy — authored data, not code literals

`ActBudgetPolicy` is a new catalog kind (DECISION D-379B). It must be UI-backed/seedable like other behavior controls.
The policy is the one source for budget/finish behavior, because one situation kind can have several different
durations. The per-kind packet is the selection unit: a selector names one policy cell, and the selected cell supplies
one complete behavior.

```text
BudgetPolicy (one matrix cell)
  id                     actbudget.<kind>.<variation>
  situationKind          Brief | Private | Facade | Open
  durationIntent         Urgent | Ordinary | Lingering
  variation              Low | Mid | High | <authored id>
  actBudget              integer                  # exactly one
  finishAllowed          bool
  startRungMode          Any | State | Low | High
  mayRouteToPrivate      bool
  routeRequired          bool
  privacyFloor           int?                    # route/exposure policy
  opportunityFloor       Brief | Some | Long | Open (optional; not active in S1)

BudgetPolicyPacket
  id                     budgetpacket.<kind>
  situationKind          Brief | Private | Facade | Open
  policyIds              [cell ids]
  defaultSelector        policy id (authoring default only, visible and persisted)
```

### Resolution (per-kind packet -> one cell)

1. Resolve the **situation kind** once from the existing derivation.
2. Load that kind's `BudgetPolicyPacket` and the session's authored `budgetPolicyId` selector.
3. Require exactly one packet cell with that id. If none exists, the selector is not in this packet, or the cell's
   axes disagree with the packet kind, fail `DRAMA-CFG-002`; never fall through to Ordinary.
4. Copy that cell's exact `actBudget`, `finishAllowed`, start rung, and route behavior. The resolver does not rank
   cells, compute a number, read `AllowedBudgets`, call `FrameBands.ActBudget`, or infer a variation from prose.
5. Publish a `BudgetPolicySelection` with `packetId`, selected `policyId`, the one selected budget, finish permission,
   and a reason naming both ids. Freeze it on the encounter frame.
6. Start-rung mode is a preference, not a forced act. The manager/selector still chooses among state-eligible acts.

Opportunity, wife/other state, pair history, and scene state remain available as frame/report diagnostics. They do not
switch the selected policy cell in S1; that would be another explicitly authored packet/selection rule, not a hidden
runtime choice. The one-packet/one-selector model supports later state-driven cell selectors, but every such selector
must be designed and persisted separately.

**No code literal budgets.** `FrameBands.ActBudget` may remain a mapping helper for authored opportunity bands, but it
may not be the sole source of truth and may not turn a Brief 2 into 8. Tests must prove the override no longer happens.

### Current content migration

Until the richer policy is authored, seed a compatibility policy that preserves D-142's intent:

| kind | immediate budget source | intent of the temporary policy |
|---|---|---|
| Brief | authored `ActSituation.Brief.ActBudget` (2) | quickie, stable in one place |
| Private | authored `ActSituation.Private.ActBudget` (3), with the private-rendezvous route | climb in one private place |
| Facade | authored row (2) | exposure/cover, no generic long ladder |
| Open | authored row (0), no finish | location-constrained contact |

This is explicitly authored seed data, not a hardcoded fallback.

---

## 5. Route semantics

### Which acts need privacy

- `act.undress` requires a private place **or an eligible private route**.
- Higher intimate acts may require privacy depending on their authored exposure/limits; this is a property of the act
  payload, not a guess in the selector.
- Brief/quickie acts do not all require privacy. A kiss, a touch, or a grind can use the current place's cover. A quickie
  becomes a private quickie only when the route exists and the actors take it.

### The route is a beat, not an ambient side effect

- `StoryletSelector` evaluates route candidates (e.g. the existing `content:relocation` / slip-away family) like any
  other storylet, with `Relocation` resolved once.
- `private-if-needed` on every individual act is retired for encounter continuation. The route writes the destination
  into the encounter frame; subsequent act placement reads the frame's `currentLocationId` / `routeDestinationId`.
  `scene-open.loc` remains the scene's identity and the opening frame's input, not a second runtime source.
- If the route is needed and no route is eligible, the private act stays ineligible with a named route/privacy reason.
  The beat may take a non-private act or a visible route beat; it does not fall back to the garden.

### Concealed vs visible husband

- The D-317 semantics are authoritative: a concealed husband is not a visible occupant and the pair believe they are
  alone. This must reach `AffairContext`/route eligibility, which currently receives only the husband's location.
- A visible husband still makes the room unavailable for a private route, preserving D-179.

---

## 6. Start-rung / situation+arousal band-fit preference

> **D-594 update (2026-12-27):** After D-462 removed `StartRungRanking` and D-527 replaced `ActBudgetPolicyTable` with
> `EncounterPolicy` (setting `StartRungMode.Any`), D-226's short-urgent vs. long-lingering opening/pacing preference is
> now active in `AgentPolicy.Propose` via `EncounterFrame.DurationIntent` (`Brief -> Urgent`, `Some -> Ordinary`,
> `Long -> Lingering`) combined with live actor urgency/arousal (`EngineSettings.director.actBandFitSpread` and
> `actBandFitFloor`), paired with D-459 rolling act-family variety (`recentActFamilyWindow`, `recentActFamilyPenalty`,
> `recentActFamilyPenaltyFloor`). Both are normalized act-vs-act soft preferences (never gates, never step/act counters),
> preserving D-462, D-519, D-522, and I-18. Plan: `D558-ACT-VARIETY-AND-PACING-PLAN.md`.

The policy's `startRungMode` is a preference, not a new gate:

- `Any`: any state-admitted act; a quickie can open at hand/oral if the gates pass.
- `State`: prefer the act the current state opens; the manager chooses among eligible acts.
- `Low`: prefer lower bands for a slow build.
- `High`: prefer higher state-admitted bands for urgency.

`LadderPolicy` remains unchanged in its core duties: lower bands may be refused, lateral positions are legal, the exact
act may not repeat, and the top rung hands to the finish. Start-rung preference does not bypass the act's own gates.

---

## 7. Failure modes the design removes

| current failure | new owner |
|---|---|
| Brief `situation=2` becomes effective `8` | authored policy resolver; opportunity can only narrow within authorized candidates |
| every act chooses `private-if-needed`, returns `presence:scene` | explicit route once; private destination stored on frame |
| concealed husband occupies private eligibility | visible-cast reading reaches relocation/route |
| undress in an open garden | privacy requirement on undress/exposure, route required if not private |
| post-undress bare-skin requires shirt/top | state-specific mechanics/exposure cap; current wardrobe at frame time |
| failed selected act leaves attempt/open-act inconsistency | act-defining clause miss is RejectStep; attempts are not ladder history |
| world beat resets budget/kind | one stable frame on scene-open, world beat only supplies its own location |

The failed-act consistency correction is tracked separately in the implementation slices but is required for the frame
to be trustworthy.

---

## 8. Implementation slices

### S1 — Budget identity and D-227 correction (no route yet)

**Approval unit.** S1 is the accepted next phase after the operator says **go**. §2B.1 and §2B.2 are resolved by the
operator's **per-kind packet, one selector, one budget + one finish behavior** decision. The remaining pre-code work is
mechanical: update the draft payload/content to the packet shape and create the packet/editor seed. No unresolved
policy-selection question remains for S1.

**S1 EXECUTED (2026-12-14, source + targeted tests; no publish/restart/seed/harness/night).** Evidence: the targeted
runs below in §12's implementation record; `OpportunityActBudget` is gone from the tree.

**S1 remains bounded to:**

- Add one pure `EncounterFrameResolver`; it consumes the authored `budgetPolicyId` selector, resolves exactly one
  per-kind packet cell, and produces one frame with one budget and one finish permission. Delete the forbidden
  Ordinary-row fallback in the draft table.
- Add `ActBudgetPolicy` as a matrix-cell kind and `ActBudgetPolicyPacket` as the per-kind packet with one `policyIds`
  list and one visible/persisted selector default. Update all current draft rows (`allowedBudgets` is removed), the
  packet entries, and the guided editor. Rename the draft `EncounterIntentKind` to `DurationIntentKind`.
- Carry `finishAllowed` on every cell and freeze it with the budget. The existing `ActSituation` values must be
  preserved in the migration (especially Facade true).
- Add the selector's UI-backed persisted field, and fail fast if it is absent/not a member of the matching packet.
  A missing/ambiguous packet or selector is `DRAMA-CFG-002`; no first-row or Ordinary fallback.
- Correct `EncounterFrame` persistence: use the `encounter-frame` fact; booleans are numeric `0`/`1`; each field has
  its own consistent argument name; `FromFact` round-trips the same names. The current draft fact shape is not
  accepted.
- Resolve/read the frame once for the newly opened encounter and persist it; continuation reads the latest frame.
  World bets must not resolve a new budget. A pre-existing open encounter without a frame follows §2B.5.
- Replace `OpportunityActBudget(...) ?? situation.ActBudget` in `SceneBudget` with the frame's budget. This removes the
  D-227 opportunity-primary path; it is not a fallback-compatible migration.
- Keep the selector's finish promotion mechanism unchanged, re-derived from the frame's budget and authored finish
  permission. The frame's frozen situation kind does not override live act legality (§2B.3).
- Add targeted tests:
  - a long-place Brief (`Brief`, long place/environment) still resolves 2;
  - a Private resolves its authored 3;
  - a Facade preserves its authored finish permission with budget 2; an Open has no finish;
  - the same open frame is read by a world beat in another location;
  - a live kind change from open to facade does not rewrite the frame's budget/route policy;
  - a frame fact round-trips all fields, including false booleans as 0 and separate open/current/route locations;
  - a route fact supersedes the prior frame for readers, while the earlier fact remains in history;
  - missing `(situationKind, durationIntent)` policy is `DRAMA-CFG-002`, never the Ordinary fallback;
  - malformed/missing frame is `DRAMA-CFG-003` with fact id and argument;
  - an already-open session without a frame follows the chosen §2B.5 behavior;
  - `AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation` is updated from Brief 8 to Brief 2.
- Update `ENCOUNTER-ENGINE-REFERENCE.md`, `NIGHT-INVARIANTS.md`, and the backlog in the same pass.

**S1 is not done when it compiles.** It is done only when the named targeted tests pass and the resolver has one
budget path. No publish, restart, seed, harness run, or night acceptance is part of S1.

### S2 — private route once

- Implement only after S1 is green and only with the operator's `go`. Use the existing route/reservation machinery;
  name the exact route producer and reservation call below.
- Add `routeRequired`/destination to the frame and an explicit relocation storylet selection path.
- Retire `private-if-needed` from continuation acts as needed; keep authored relocation only on route-producing beats.
- Add tests: route resolves once; subsequent acts use the same destination; no route means no private acts; world
  beats do not move the frame; visible husband blocks, concealed watcher does not.
- **The complete, not-yet-approved S2 handoff is §13.** S2 is deliberately split into S2a (deterministic route
  bridge + tests, one selected route producer), S2b (occupancy/route scoring), and S2c (content migration),
  because the trigger and occupancy decisions have different consumers. The shortlist is recorded in §13.2.

### S3 — start-rung preference and state-aware exposure

**S3 EXECUTED (2026-12-15, source + targeted tests; no publish/restart/seed/harness/night).** Evidence and the test
record are in §13.13. Source + targeted tests only; the fresh non-harness night is the acceptance and is still owed.

- Add `startRungMode` to the policy and to the selector/director's candidate ranking (not a new gate).
- Make `act.undress` and exposure mechanics state-aware; post-undress bare-skin has no removed-clothing clauses.
- Add tests for quickie starting high, post-undress bare-skin, and no public naked ladder.

### S4 — failed-act consistency (co-requisite)

**S4 EXECUTED (2026-12-15, source + targeted tests; no publish/restart/seed/harness/night).** Evidence and the test
record are in §13.14. Source + targeted tests only; the fresh non-harness night is the acceptance and is still owed.

- Make an act-defining `must-include`/mechanics omission on a ladder/finish beat a `RejectStep` even where ordinary
  `Commitment` is `AcceptWithDeviation`.
- Ensure the fail path does not commit a malformed current-act record.
- Keep attempts as diagnostics only; they do not move ladder history.

### S5 — docs and evidence

- Update D-142, `ENCOUNTER-ENGINE-REFERENCE.md`, `NIGHT-INVARIANTS.md`, `DRAMA-BACKLOG.md`, `DECISIONS.md`, and the
  HOLISTIC index in the same pass.
- Record the D-227 correction explicitly; do not rewrite D-227's history.

---

## 9. Acceptance

1. A `brief` quickie in a long opportunity remains **2**, can start at hand/oral if the wife's state allows, and may
   finish.
2. A private planned rendezvous routes **once** to a private place and plays its budget in that one place.
3. An open/facade public place cannot produce full undress/naked ladder acts.
4. A concealed watcher does not cause `presence:scene` across otherwise eligible private acts.
5. A wrong-act render (the selected act's defining clauses missing) is rejected, never committed as a warped act.
6. World beats preserve the frame; actor routes are explicit and rendered.
7. No code-level fallback produces a budget/destination when configuration is missing.

## 10. Closed decisions and the next review

Closed by the operator on 2026-12-14:

1. `durationIntent` is separate from the director's situation `Intent`.
2. Phase 1 policy rows select exactly one authored budget; multi-candidate selection is deferred and requires authored
   rules.
3. Private routing reuses the existing selector/reservation/D-284 route-out path; no second router.
4. `encounter-frame` is a sibling fact and uses canonical string/numeric args; the draft `EncounterFrame` persistence is
   corrected in S1.
5. The independent review is recorded in §2B. Later operator rulings resolved its two blocking gaps: one per-kind
   packet, one selector, and one budget + one finish behavior per selected cell (§2B.1/§2B.2). S1 now needs only the
   operator's RP-engine **go**. It is not an authorization to publish/restart, seed, run a harness night, or implement
   S2+.

**S1 review checklist.** The result must show the selected packet and exact policy cell, the one budget and its own
finish permission, one active selector path, no ordinary-row fallback, the old D-227 line removed, and the named
targeted tests passing. A real night is a later acceptance gate, not part of S1.

---

## 12. S1 HANDOFF - the implementation-ready contract (2026-12-14)

**Handoff state.** Planning is complete. S1 may be assigned as an RP-engine implementation task. The operator's
"go" at assignment is the RP-engine plan approval required by `AGENTS.md`; the implementer must not broaden S1.
No publish/restart, reseed, harness run, or night is part of S1. Do not implement S2 routing, S3 start-rung ranking,
S4 wrong-act policy, or S2+ exposure changes in this assignment.

**S1 IMPLEMENTATION RECORD (2026-12-14, executed against the operator's `go`).**

- **Where the selector lives (the §12 touch-point decision).** D-379B's own ruling sentence — *"A per-kind packet
  contains the row ids for that kind and one visible, persisted selector. The selector picks exactly one row"* — is
  the implementation: the packet's `defaultSelector` IS the kind's UI-backed persisted selector (the guided editor's
  Picker over the packet's cells; the entry is catalog data pinned by the session, so the chosen value is persisted
  and travels with the session's pins; a missing packet/selector/cell is `DRAMA-CFG-002`). The scenario-field and
  session-field alternatives of this handoff were not needed; a later state-driven selector replaces the packet's
  value by a new authored, persisted rule, never by a second code path.
- **Landed.** `DurationIntentKind` (renamed from `EncounterIntentKind`); `ActBudgetPolicy` as one matrix cell
  (`variation` axis, one `actBudget`, one `finishAllowed`, no `AllowedBudgets`); `ActBudgetPolicyPacket` (new catalog
  kind, validator, editor descriptor, catalog group, loader/pinner); `ActBudgetPolicyTable` rebuilt as the packet-cell
  resolver (the Ordinary fallback deleted); `EncounterFrame` rewritten to the canonical `encounter-frame` args
  (booleans 0/1, per-field names, latest-wins reader, `DRAMA-CFG-003` on malformed); `EncounterFrameResolver` (pure);
  `SceneBudget` reads the frame (missing = `DRAMA-CFG-003`) and the D-227 line is deleted; the opening beat resolves
  the frame as plan data and the boundary writes it beside the `scene-open` (the boundary's own scene number); the
  pack is `drama-core@1.9.129` (8 cells + 4 packets).
- **§2B.4's named owner.** The CELL owns route/exposure privacy (`privacyFloor` frozen on the frame); the
  `ActSituation` row's floor stays the live Private-derivation input. The two are never alternative sources of the
  same decision. `opportunityFloor` is not authored in S1.
- **Targeted proof (all green).** `EncounterFrameTests` 9, `ActBudgetPolicyTableTests` 10 (one packet selects one
  cell; no Ordinary fallback; one budget + one finish per cell; the four kinds' D-142 values; payload `DRAMA-SEED-001`
  cases), `SceneActBudgetTests` (Brief 2 in the long den; world beat reads the same frame; live-kind change does not
  rewrite the frame; missing frame = `DRAMA-CFG-003`), `SceneBoundaryTests` (the pending frame written beside the
  scene-open with the boundary's scene number). Commit/watcher/editor union 199 passed / 1 pre-existing skip. Pack
  validity 6/6 on the re-manifested pack.
- **Pre-existing reds (NOT this change; identical at HEAD, proven by a HEAD worktree run).**
  `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`;
  `DramaStepOrchestratorTests.PlayStep_ExtractionWithOneInvalidFact_CommitsTheRestAndJournalsTheDiscard` and the
  SceneThread/BeatChanges/SessionSurvival reds (the in-flight verifier clause "This beat happens in…" vs scripted
  scenes); the `DramaEditorChecklistTests` ArcRecognizer descriptor gap; `DeterministicVerifierTests.
  PrivateTextOverThePrivateTarget_…` (the D-374 note).

### The one rule to preserve

```text
situation kind -> per-kind BudgetPolicyPacket -> authored budgetPolicyId selector
  -> exactly one BudgetPolicy matrix cell
  -> { one actBudget, one finishAllowed, startRungMode, route fields, privacy fields }
  -> EncounterFrame (frozen for the encounter)
```

The selector and packet metadata live in the catalog/UI/session setting; the selected values live on the frame.
There is no second budget path. `ActRungs.IsTop` and live cook state may still trigger the derived `FinishPending`
independently of the budget count; they do not select a policy.

### Touch points for S1 (and why)

| file/area | required S1 change |
|---|---|
| `content/drama/ActBudgetPolicy/*.md` | convert the 8 draft cells from `allowedBudgets` to one `actBudget` + `finishAllowed`; preserve existing ActSituation values (Brief 2, Private 3, Facade 2/finish, Open 0/no finish) |
| `content/drama/ActBudgetPolicy/packets/*.md` (or same folder, one packet per kind) | add the four explicit packets and their visible default selector id |
| `ActBudgetPolicy` payload + `EncounterPolicyEnums` | remove `AllowedBudgets`; rename `EncounterIntentKind` to `DurationIntentKind`; add `finishAllowed`; align the selector/id contract |
| new packet payload/catalog kind | `ActBudgetPolicyPacket`, validator, editor descriptor/group, pack manifest, catalog loader/pinner |
| `ActBudgetPolicyTable` | replace the draft `(kind, intent)` ordinary-fallback table with one selected packet cell resolver; `DRAMA-CFG-002` for missing/duplicate/mismatched packet, selector, or cell |
| `EncounterFrame` + `content/drama/FactType/encounter-frame.md` | canonical args; `DurationIntentKind`; `policyId`, `finishAllowed`, `openSceneLocationId`, `currentLocationId`, `routeDestinationId`; numbers 0/1 for booleans; reader/writer use the same names; latest frame wins; malformed frame = `DRAMA-CFG-003` |
| `DramaStepOrchestrator.SceneBudget` | resolve/read one selected frame; delete `OpportunityActBudget(...) ?? situation.ActBudget`; expose frame budget/finish permission to the existing finish promotion; do not let the frozen kind change live legality |
| selector/session setting | add the UI-backed persisted `budgetPolicyId` selector. If the implementation chooses a scenario-authored field instead of a session field, that must be the same value shown in the UI and available at session start, and a session with no field must fail explicitly |
| `DramaStepCatalog`/fixtures | load/require the packet/cells; tests must use explicit fixture packets, never an engine default |
| policy editor | display the packet selector as a picker; show the selected cell's exactly-one budget and finish behavior |

**Do not** add a second packet/selector implementation after this handoff without changing the design first.

### S1 code order (small, independently buildable checkpoints)

1. Fix payload/enums/pack first; run the catalog payload/editor tests.
2. Add packet loading + one-cell resolver; test missing/duplicate/mismatched selector and no ordinary fallback.
3. Fix frame round-trip and latest-wins; test booleans as 0/1 and every field.
4. Wire the frame into `SceneBudget`; remove the D-227 primary `OpportunityActBudget` line; keep the live kind for
   act legality, exposure and `ActsLandedInKind`.
5. Run only the targeted tests listed below, then update docs and report.

### Diagram/reading order for the implementer

1. `AGENTS.md` and `DRAMA-ENGINE-INTENT.md` (the pick is law; gates route; no script).
2. This file §2A, §2B.1-§2B.2, §4, §8, §10, and this handoff.
3. `ENCOUNTER-ENGINE-REFERENCE.md` §3-§5 and `NIGHT-INVARIANTS.md` invariants 2/4.
4. `SceneBudget`, `SceneSelectionContext`, `StoryletSelector`, `EncounterFrame`, `ActBudgetPolicyTable`,
   `PayloadSchemaValidator`, `DramaStepCatalog`.
5. D-226/D-227/D-379A/D-379B in `DECISIONS.md` to preserve the dynamic ladder and understand the superseded
   budget source.

### Explicit non-goals (stop and ask if encountered)

- Do not choose a new policy automatically based on arousal, time, prose, candidate count, or the director's
  `EncounterIntentBuilder.Intent`.
- Do not make the live situation kind rewrite the frame's budget/finish/route.
- Do not alter `StartRungMode` behavior in S1 (only persist the selected value); start-rung ranking is S3.
- Do not change watcher POV/return, `AffairPlacement`, `private-if-needed` content, repair/verifier behavior, or
  `LadderPolicy` in S1.
- Do not run a harness/seeded night, publish, restart the app, or reseed the dev DB.
- Do not invent values for legacy sessions that predate a frame. Implement the exact selected §2B.5 behavior; S1's
  conservative behavior is **fail-fast with `DRAMA-CFG-003` for an already-open encounter missing a frame**.

### Required targeted test proof

Run only focused filters over the changed classes after the last build (not `--no-build`, never the full suite):

- packet/payload/editor contract tests;
- one packet selects one cell; missing selector, duplicate cell, wrong-kind selector fail by name; Ordinary fallback absent;
- one cell returns one budget AND one `finishAllowed` together;
- long-place Brief 2, Private 3, Facade 2 + finish true, Open 0 + finish false;
- world beat reads the same frame; live kind change does not rewrite it;
- frame round-trip all fields, booleans 0/1, separate location ids, latest frame wins;
- missing/malformed frame `DRAMA-CFG-003`; missing selector/cell `DRAMA-CFG-002`;
- `SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation` now expects identity/budget 2.

Report build result and test names/counts, then stop. A fresh non-harness night is a separate operator-requested
acceptance step.

**Final policy-selection contract:**

- per-kind packet, `.policyIds` lists the legal matrix cells for that kind;
- one session/scenario-authored selector picks exactly one cell; UI displays it and the app persists it;
- the selected cell supplies everything: `actBudget`, `finishAllowed`, start mode, route fields, privacy fields;
- packet/selector/cell mismatch is `DRAMA-CFG-002`; malformed/missing frame is `DRAMA-CFG-003`; no fallback;
- matrix cells may differ in any combination a future design needs (brief low/mid/high, private low/mid/high,
  facade variations) without changing the resolver;
- the selection itself may become more elaborate later, but it must always return exactly one named cell to the
  stable frame.

**Already settled by this review:** frame kind is budget/route only; live kind remains live; latest frame wins;
`DurationIntentKind` naming; no ordinary fallback; no `opportunityFloor` behavior in S1 unless explicitly authored;
pre-frame open sessions need a named restart/fail-fast policy; malformed frames use `DRAMA-CFG-003`, missing policy
rows `DRAMA-CFG-002`.

---

## 13. S2 HANDOFF — private route once, producer/reservation, concealed-husband tests

**Status: proposed for operator review; S2 is NOT approved and must not start from this section.** S1 is the
prerequisite and is source + targeted-tested in the current tree; S1 night acceptance is still owed. This section
turns the short S2 slice in §8 into a concrete implementation plan with the exact producer/reservation choices and
the test matrix. The S2 plan requires its own **go** under the RP-engine plan gate.

**Reachability gate (read first).** A `Private` scene kind can only be derived when the place already satisfies the
private privacy floor and only the pair is present; an encounter frame is created only when a beat opens a scene.
The currently authored `RouteRequired` **Private** cells may therefore be unreachable as route producers: they need
an already-private place before the frame exists. The dev agent must first prove one of two paths in the real code
and pack:

1. an explicit pre-scene private-room transition opens the frame and enables the private routing; or
2. if the operator intends Private to mean already-private-only, the Private cells' route policy is corrected so a
   `RouteRequired` Private cell is not authored. `RouteRequired` is then used only on a kind/cell whose route can
   actually execute.

No S2 routing code may be called complete until one path is demonstrated by a targeted test. This is a reachability
design check, not permission to add a fallback.

### 13.1 The S2 decision model — three separate choices

S2 must not conflate "I need private" with "the route exists" or "the pair moved." They are three decisions:

| decision | owner | S2 rule |
|---|---|---|
| **Need** | trigger/reservation | The selected act requires a private place; the frame says whether one is owed. |
| **Producer** | one authored route storylet + existing resolver | The route is a selected, rendered actor action. It is not an ambient side effect and never an act's fallback destination. |
| **Journey** | content relocation + commit movement | Only the selected route moves the pair; the frame records the destination; subsequent acts read the frame. |

The existing S1 frame fields `routeRequired`, `mayRouteToPrivate`, `locationPolicy`, `privacyFloor`,
`openSceneLocationId`, `currentLocationId`, `routeDestinationId`, and `routeCompletedAtStep` are sufficient. Do not
add a second location model to the frame.

**Non-negotiable S2 semantics:** one route per open encounter; the route is deliberately selected and rendered; a
failed/interrupted route leaves the frame unchanged; a route cannot be silently consumed by a later act; no route
producer is the result of an act-level `private-if-needed` side effect; visible husband blocks a destination only when
he is actually visible there; a concealed husband does not cause a false occupied/co-present result.

### 13.2 Route-producer options

> **D-628 route independence landed (2027-01-02, `drama-core@2.0.54`).** `cover.pair.take` (with standalone
> `cover.pair.leave`), `brief.slip-away.talk` / willing `brief.slip-away*`, and `world.commit.a-private-room` are
> independent route beats: closed-scene selection no longer binds one producer per frame (`ApplyCoverStarterReservation`
> and `ApplyClosedPairRouteReservation` are retired), `world.commit.a-private-room` is wife-initiated and gated by
> `RouteReadiness.Evaluate` (`EngineSettings.routes`) with live admitted-act families in wife `PrivateDirectives` only,
> and open non-`Private` escalation (`ProducersForFrame`) admits both `brief.slip-away` and
> `world.commit.a-private-room` while excluding `brief.slip-away.talk`. See
> [D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md](D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md).
> `[code; content; test; docs]`

The current candidates are the authored `content:relocation` rows:

| producer | what it is | pros | cons / constraints |
|---|---|---|---|
| **`brief.slip-away`** | the wife's authored slip-away; `relocation: private-if-needed`, writes `slipped-away` | natural for the Brief quickie and the operator's party arc; already `content:relocation`; destination ranking exists; movement is authored | It is a slip, not a planned private-room commitment; its own precondition/route semantics must not be widened accidentally; route destination may stay in place if the score says "private enough". For a private-rendezvous it is not the semantic producer. |
| **`world.commit.a-private-room`** | the authored "she takes him to a room" route; `relocation: private-room`, always moves to a real room | matches the Private planned-rendezvous intent; always a room (never a "private enough" garden); clearly rendered; `ChooseRoom` already bypasses shared places; best fit for create-a-plan/then-private | Higher preconditions (arousal/tension/attraction/risk); it is a world-routed commitment, not every Brief. Its `ChooseRoom` currently scores with `AffairContext`, so S2 must fix concealed-husband occupancy for it. |
| **new route beat** | a purpose-built S2 route storylet | exact narrative/trigger control for future path variants; can encode "the actors want to move" clearly | More content and new migration/selection surface; not needed for S1's actual failure; creates a parallel route path unless both existing producers are retired; no evidence yet that the two existing routes cannot express it. |
| **allow the current act's `private-if-needed`** | keep relocation on continuation acts | no new selector trigger; smallest apparent change | **Reject.** It is the current defect: every act re-resolves and can hit `presence:scene`; it makes a route an ambient side effect; it violates "route once"; it can move the pair on an act while the contract says the act is already where it is. |

**Recommendation:** keep BOTH existing producers, but use them only where the frame/trigger can actually reach them:

- a **Brief** quickie that chooses to go private uses `brief.slip-away` (the actor slip), and its route obligation is
  optional (`mayRouteToPrivate` / `RouteIfNeeded` tested by the manager against the current cover);
- an **explicit private-room transition** uses `world.commit.a-private-room` (the actor commitment to a private room).
  This is the only recommended route for private-only continuations, and it must first pass the reachability gate
  above: it may be the route that opens/updates the frame, not a route required by an already-Private frame.

The route trigger is the frame's route policy plus the pair's selected need; the exact row is not guessed from a
location and is not picked by a new router. One selected route may satisfy many eligible private acts; after it
completes, ordinary acts read the frame destination. If reachability path 2 is selected, `RouteRequired` is not the
executor: the explicit transition is the route and every Private continuation must have a completed frame route
before it can be eligible.

### 13.3 Reservation options

The existing `StoryletSelector.ApplySceneExitReservation` is the D-284 route-out for a scene that **cannot finish**
(`FinishPending`, no eligible his-finish and no finishable act). That is a different trigger from a healthy encounter
that needs privacy for a planned private act. S2 needs a new reservation/trigger vocabulary, not a widened D-284.

| option | pros | cons | verdict |
|---|---|---|---|
| **R0 — widen D-284's `ApplySceneExitReservation`** | one reservation; tiny code diff | Wrong semantics: a healthy private encounter would be treated as "cannot finish"; could route when an eligible act is available elsewhere; conflates route-out with privacy intent; alters an already-tested shared reservation | **Reject.** |
| **R1 — route-required reservation inside the existing selection pass** | deterministic: it runs before ordinary draw only when the frame's route obligation is unmet; executes only when the named producer is eligible; keeps manager choice law by making the route a real candidate; no second router | Requires a new frame read in `SelectionRequest`/selector and a carefully named pass/order | **Recommended.** Add `ApplyPrivateRouteReservation` after the generic candidate evaluations and before the normal finish/route-out passes? It must be ordered with the open-encounter ownership: while an act is open and a real ladder act is available, that ownership decides. The route is required when the *next required act cannot play here*, not simply because a private-route cell was configured. |
| **R2 — manager score/utility only** | preserves manager freedom more directly | The manager could pick a non-private act despite `routeRequired`; no eligibility guarantee; frame obligation not enforced; harder to prove "route once" | **Reject for required routes; use only for optional route preference.** |
| **R3 — orchestrator pin before selection** | strongest guarantee | Bypasses the manager and the normal eligibility report; duplicates pin-is-law workarounds; changes direct selection/headless paths | **Reject.** A route must be eligible and rendered; do not force-pin it. |

**Recommended R1 trigger, precisely:** a route is reserved only when all of these hold:

1. the latest frame is open and `routeRequired || routeDestinationId == null && mayRouteToPrivate` applies;
2. the encounter's selected/next eligible act or the frame's policy requires a private place (the route is a
   prerequisite of the encounter's continuation, not a free relocation);
3. the current place does not satisfy the frame's `privacyFloor`;
4. no matching route has completed in this frame;
5. the exact producer for that frame's route obligation is a candidate and its own eligibility passes;
6. the route is not hidden by watcher/return/terminal reservations.

For an optional Brief route, use a manager preference weight instead of R1 reservation when the state allows the act
in the current place; do not force the pair away for privacy they do not need.

**Reservation order matters.** The S2 implementation plan must place the route reservation relative to
`ApplyLadderOwnsTheOpenAct`, finish reservations, watcher return, and D-284. The route cannot suppress an eligible
finish, and D-284's terminal cannot-finish route must remain distinct. A route that loses its precondition must leave
the frame unchanged, never fall through to another route by accident.

### 13.4 Route resolution and frame write

- Use `ScenePlacement.TryResolve` with the selected storylet's own `relocation` (`private-if-needed` for the slip;
  `private-room` for the planned room). Resolve once during selection and journal the destination in the plan.
- Reuse `ScenePlacement.ArrivedAgentIds`/movement application in commit: the route's rendered movement is the
  authoritative location change; do not write a second manual move.
- Add a route fact writer (or an `EXTRA effects`-equivalent deterministic engine effect) for the route beat. It emits
  the successor `encounter-frame` with `RouteDestinationId = plan.SceneLocationId`,
  `RouteCompletedAtStep = plan.StepIndex`, and `CurrentLocationId = plan.SceneLocationId`. The other frame values are
  copied exactly from the latest frame; no second policy resolution.
- The fact is appended only when the route beat commits. If the route is refused, fails verification, or is superseded,
  no successor frame is written. A later retry may select the same route fresh; an already-completed frame never
  routes again.
- `SceneBudget` and act placement read the latest frame. The route does not change budget, finish permission, start
  mode, situation kind, or policy id.
- `OpenSceneLocationId` remains the opening place for identity/history; `CurrentLocationId` tracks the latest routed
  encounter place. World/state location remains the concrete world truth; the frame must not become a second location
  engine. S2 tests the relation between those two values.
- The frame's `scene` is the boundary's recorded scene number; the route fact must carry the same scene.

**Consumer audit before code (mandatory, because this touches movement/relocation):**
`ScenePlacement.TryResolve`, `RelocationApplied`, `ArrivedAgentIds`, `Movements`; `StateCommitter` stage 0 relocation
and `PairPlacementIntegrity`; `StoryletSelector` evaluation/reservation/exposure; `PairPlacement`; `WatcherPov`; `SceneBriefBuilder`
place/exposure; `DeterministicVerifier` location checks; `CloseRelocation`; `SceneBoundary`; `LocationMap`;
`AffairPlacement`. Every consumer needs a regression or an explicit not-affected reason.

### 13.5 Concealed husband: one visible-occupancy rule

`ActSituationDerivation.Facts`/`PairAlone` already distinguish visible from concealed watchers. `AffairContext` does
not: it gets `HusbandLocationId` and treats any co-located non-participant as an occupant. In `b1ed44a5`, the husband
is in the same garden and `concealed`, so route destination selection sees him as occupying the room even though the
pair believes they are alone. [journal/code: `b1ed44a5` steps 7-11; `ActSituationDerivation`; `AffairPlacement`]

**Recommendation:** introduce one intent-facing **visible occupancy** read and use it everywhere route decisions need
presence. Do not pass raw `HusbandLocationId` into route legality as truth. Options:

| option | pros | cons | verdict |
|---|---|---|---|
| **V1 — add `HusbandVisible` to `AffairContext`** (computed once in `AffairPlacement.Ambient` from `ConcealmentState.InForce`) | smallest change; route scoring and `OccupiedByHusband` can share it; preserves current scoring API shape | needs the full agent state (or explicit visible-occupant ids) at `Ambient`; risk scoring still uses location for proximity | **Recommended for S2a/S2b.** `OccupiedByHusband` becomes `!HusbandVisible` → false, and the husband factor for a hidden co-located husband becomes the explicit authored "hidden" factor (or the existing appropriate factor chosen in design), not co-present. |
| **V2 — pass a visible `AffairContext` built per candidate from `AgentPresence`** | exact per-beat view; aligns with D-317's `AgentPresence`/`ConcealedFromAgentIds` | more signature churn in selector and tests; `AgentPresence` is a verifier concept and must not leak into placement as a second presence model | Viable but larger; use only if V1 cannot prove visibility from state. |
| **V3 — reuse `ActSituationDerivation.Facts` output for the route** | one already-tested visible-cast code path; no duplicate concealment logic | It is the situation's reason over presence; passing it into `AffairPlacement` would mix lanes and lose route-specific scoring inputs | **Do not call it from `AffairPlacement`.** Extract/reuse the narrow visibility predicate instead. |
| **V4 — only change the specific private-route call site** | minimal blast radius | leaves `private`, `private-room`, scoring and other route calls inconsistent; hidden husband can still break one path | **Reject.** |

The single predicate should be named (for example `VisibleOccupancy.ForAffair` / `HusbandIsVisible`) and tested
against `ActSituationDerivation.Facts` on the same state, so the pair's belief and route eligibility cannot diverge.
`ConcealmentState` itself is the shared source: `IsConcealed(agentId)`. Pair cover semantics must remain distinct
from a self-willing watcher hiding (`WatcherPov` already keeps these separate).

**Risk formula note:** this is not a "don't count the husband" hack. A concealed watcher changes **visibility** for
the pair's "alone/private" decision and must not trigger D-179's occupied-room block. The route ranking should
still account for proximity/risk according to the authored place's `encounterRisk`; S2 must decide and document the
husband factor for a hidden co-located husband rather than silently treating him as absent.

### 13.6 S2 slices

**S2a — reachability proof then deterministic route bridge (one producer at a time)**

0. **Reachability probe (no implementation claim before this passes).** Reproduce the real Pack state routes:
   - show which selected beat opens the frame and whether an explicit `private-room` route can satisfy Private's
     preconditions;
   - show whether `routeRequired` Private cells can ever be selected in the current derivation;
   - if private-only acts are only legal after a private frame exists, prove the `brief.slip-away`/private-room
     transition can be selected while the frame can still be created. Publish the call/selection sequence in the
     S2 implementation record. If no legal transition exists, stop and report to the operator; do not invent a
     route-required path or make a private-only act open a private frame in a public place.
1. Add the route writer/resolver using the frame's existing fields; no content migration yet. Start with the
   **explicit private-room transition** (`world.commit.a-private-room`, `private-room`) because it gives the
   clearest one-destination proof.
2. Add only the reservation/trigger approved by the probe. The reservation must be named and ordered against
   `ApplyLadderOwnsTheOpenAct`, finish reservations, watcher return, and D-284; do not widen D-284 blindly.
3. Test: required/explicit route selects the exact producer; route resolver returns one destination; commit appends
   one successor frame; subsequent act placement reads it; world beat reads the same frame; failed route does not
   append; already-complete frame never routes; no second policy resolution.
4. Do not change `private-if-needed` act content in this slice.

**S2b — visible occupancy**

1. Implement V1 (or the approved alternative) around one `ConcealmentState` read in `AffairPlacement` and every route
   consumer.
2. Test: concealed husbandry is not an occupant; visible husband still blocks; no room => `presence:scene`;
   pair cover semantics unchanged; WatcherPov semantics unchanged; risk reasons name the hidden-husband treatment.
3. Verify the consumer list from §13.4.

**S2c — optional Brief route + content migration**

1. Add `brief.slip-away` as the Brief route producer and an optional manager preference (not a mandatory route when
   current cover suffices). If the operator decides the slip is always required to leave public exposure, record that
   explicitly first.
2. Retire `private-if-needed` from ordinary continuation acts in the pack: use content-only edits to
   `act.*.md` and re-manifest. The acts must remain eligible where the frame says they can be; no fallback. Do not
   edit migration converters (AGENTS rule).
3. Add state/place-aware undress gating: `act.undress` requires current private placement or a completed route to a
   private destination (or an eligible route, if the operator chooses route-before-act); an open garden is never
   enough because of a `slipped-away` fact.
4. Update the pack version and tests that currently assert every act carries `private-if-needed` (their intent must
   change deliberately, not be deleted). Re-manifest via the approved command; do not hand-edit `pack.json`.

### 13.7 Required S2 tests

**Reachability and route producer/reservation**

- `PrivateRoute_ReachabilityProbe_MapTheLegalOpeningTransitions` — dump the legal transition sequence for a
  public-start Private intent; it must show where the frame is created and where the route can be selected. If none
  exists, this test and the probe are a design stop, not an implementation failure to be hidden.
- `PrivateRoute_RequiresPrivate_ReservesNamedProducer` — a required frame selects only the intended route.
- `PrivateRoute_OptionalBrief_PrefersSlipButDoesNotForceItWhenHereIsPrivateEnough`.
- `PrivateRoute_ReservesOnlyWhenNextActNeedsPrivateAndNoCompletedRoute`.
- `PrivateRoute_NoEligibleDestination_LeavesFrameUnchangedAndNamesPresenceScene`.
- `PrivateRoute_FailedOrInterruptedRoute_DoesNotAdvanceFrame`.
- `PrivateRoute_OptionalRoute_DoesNotBeatFinishReservation` / `D284DoesNotTreatHealthyPrivateAsUnfinishable`.
- `PrivateRoute_NoSecondRouter` — only the existing route/reservation path produces the route.

**Frame/location**

- `PrivateRoute_Completed_AppendsSuccessorFrame_AndDoesNotRebudget`.
- `PrivateRoute_SubsequentAct_ReadsRoutedLocation_NotItsOwnPrivateIfNeeded`.
- `PrivateRoute_WorldBeat_ReadsSameFrame_AndDoesNotRewriteBudgetOrDestination`.
- `PrivateRoute_SuccessorFrameIsLatest_AndS1FieldsAreUnchanged`.
- `PrivateRoute_ResolutionMatchesPlanSceneLocationAndCommitMovement`.
- `PrivateRoute_OpenSceneLocationStaysOriginal`.

**Concealed husband (the original bug)**

- `Occupancy_ConcealedHusband_IsNotAnOccupant_ForPrivateAndPrivateRoute`.
- `Occupancy_VisibleHusband_StillBlocksPrivateDestination`.
- `Occupancy_AllRoomsVisibleHusband_YieldsNoDestinationAndPresenceScene`.
- `Occupancy_ConcealedHusband_DoesNotChangeActSituationKindOrWatcherPov`.
- `Occupancy_PairCover_IsNotConfusedWithSelfConcealment`.
- `Occupancy_RouteReasons_NameHiddenHusbandTreatment`.

**Exposure/content migration (S2c only)**

- `Undress_PublicOpenPlace_IsIneligible_EvenWithSlippedAway`.
- `Undress_WithCompletedPrivateRoute_IsEligible`.
- `ContinuationAct_NoLongerResolvesPrivateRouteOnItsOwn`.
- `Content_AllActRows_NoLongerCarryPrivateIfNeeded_ExceptExplicitRouteProducers`.
- `Pack_OneAuthoritativeRouteProducerPerIntent_NoParallelAmbientPath`.

### 13.8 Pros, cons, and effects of the recommended S2

**Pros**

- **Fits the intent.** The actors choose to move; the pair's encounter remains the goal; the model does not force a
  scene change just because a room is long. `[spec: DRAMA-ENGINE-INTENT]`
- **Fixes the measured failure.** A long Brief 2 remains 2; private acts that previously failed `presence:scene` can
  use one deliberate private destination; the watcher's concealment no longer fakes occupancy. `[journal/code:b1ed]`
- **Preserves state-driven ladder.** Choosing a destination does not choose the next act; the manager still picks
  among state/privacy-eligible acts, and a quickie can still start high. `[code: LadderPolicy]`
- **One destination code path.** Both producers use `ScenePlacement`; there is no hidden second resolver.
- **Future extensibility.** Additional route producers are matrix/content data; the frame fields stay stable; a
  future state-driven route policy can choose a producer without changing the frame shape.

**Cons and risks**

- **Reachability is the first risk.** S1's Private derivation needs an already-private place, so a route-required
  Private cell may be structurally unable to route. The opening/transition proof must come before code. This is the
  single most likely place S2 could look fixed while never actually executing.
- **Selection/reservation order is delicate.** A route that fires too early can steal an act's beat; too late can
  leave a private act ineligible. The reservation must be proven against finish and D-284.
- **Two producers add matrix complexity.** Brief-slip and private-room semantics must be documented so an author
  cannot accidentally choose the wrong one; a per-kind packet may need to name the route producer explicitly.
- **Shared relocation blast radius.** Changing `AffairContext`/occupancy can alter existing relocation behavior in
  other families; the §13.4 consumer audit is mandatory.
- **Content migration is broad.** The 79 act rows carrying `private-if-needed` and their tests must be converted
  deliberately; a naive delete could make acts unreachable.
- **Night acceptance required.** The engine may choose a route correctly in tests and still produce awkward prose;
  one night must prove the route reads as actor choice and the pair remains where they believe they are.

### 13.9 Alignment with the overall design and expected outcome

| requirement | S2 alignment |
|---|---|
| encounter is the goal | routing exists to reach a real encounter, not to spend beats on movement |
| manager decides; pick is the law | the producer is a normal eligible candidate/manager proposal; R1 reserves only a genuine composed prerequisite and never bypasses hard limits |
| ladder is state-driven, not a script | route changes place, not act order; start-rung preference remains separate (S3) |
| actors drive the night | the wife chooses the slip; the private-room commitment is the pair's authored action; no ambient teleport |
| no fallbacks/defaults | route producer, destination, packet selector, and frame are explicit; missing one fails by name |
| watcher concealment means the pair alone | S2 makes occupancy use the same visible-presence truth as D-317; the husband's return remains a separate D-378 path |
| one shared component per surface/decision | reuses `ScenePlacement`, `AffairPlacement`, `StoryletSelector`, `ConcealmentState`, `encounter-frame`; no second router |
| future subsystem depth | route need/trigger, producer, and frame-write are separate; producers are data; budget/matrix selection remains independent |

The recommended S2 changes **where the actors go**, not **which act they choose**, and therefore fits the overall
design. The one design decision that requires operator confirmation is the producer model: **Brief slip for an
optional private quickie; private-room commitment for a required planned rendezvous**, rather than one universal
producer for every privacy need.

### 13.10 S2 acceptance (no harness unless requested)

A fresh non-harness session must show:

1. a Brief quickie in a long opportunity stays at 2, and if the pair slip, the route is selected once;
2. a private planned encounter names the route producer, renders the walk/door, and stays in that one place for its
   acts;
3. a concealed husband does not cause `presence:scene` and is not treated as an occupant;
4. a visible husband at the only private room does cause `presence:scene` with a named route report, not a fallback;
5. world beats do not rewrite the frame, budget, finish permission, or route destination;
6. the watcher return still waits until finish/resolve and does not use the pair's private route;
7. no act-level `private-if-needed` relocation moves the pair.

Before S2 starts, the operator must settle the §13.2 producer model and §13.5 occupancy treatment (V1 is
recommended). That decision is part of S2's RP-engine **go**, not an implementer choice.

### 13.11 S2 IMPLEMENTATION RECORD (2026-12-15, executed against the operator's S2 handoff)

**Scope.** D-379 S2 only — the private route once, the visible-occupancy rule, and the S2c content migration. No
S3 start-rung ranking, no S4 wrong-act policy, no D-378 change, no publish/restart/reseed/harness/night. Source +
targeted tests only; **a fresh non-harness night is the acceptance gate and it is still owed.**

**1. The reachability gate — Path A proven, with one finding to carry.**
`[code: ActBudgetPolicyTable.Resolve; ActSituationDerivation.Derive; SceneBoundary.Stage 1;
DramaStepOrchestrator.SceneOpens; content/drama/ActBudgetPolicyPacket/budgetpacket.private.md]`

- The Private packet's one selector is `actbudget.private.ordinary` — `routeRequired: true`, `mayRouteToPrivate:
  true`, `privacyFloor: 67`. That cell is selected whenever the encounter's frozen kind is Private; there is no
  variation ranking and no duration-inference.
- A Private frame opens only at the FIRST intimate act (`SceneBoundary` Stage 1: an `intimacy-step`/`finish` for a
  pair with no open scene), and `Private` derives only where the place is already private (`ActSituation.Private`'s
  floor 67) with nobody else visibly present, no cover in force and no live slip.
- **The legal opening sequence (Path A).** `world.commit.a-private-room` is state-gated only (no intimacy-step, no
  scene-open in its preconditions), so it can be selected PRE-SCENE; the first intimate act in the room it delivered
  then opens the scene and derives `Private`, and the frame opens with the room as BOTH `openSceneLocationId` and
  `currentLocationId`. Mid-encounter, the same beat is the route that UPDATES the open frame (the successor write,
  §13.4). Probe test: `PrivateRouteTests.ReachabilityProbe_MapsTheLegalOpeningTransitions` (real pack, real
  derivation, real cell).
- **The finding (carried, not silently fixed).** The `RouteRequired` flag on a Private cell is a POLICY RECORD, not
  an active trigger in the shipped pack: a Private frame can only open where the place already satisfies its own
  floor, and no authored beat moves the pair below the floor while their scene is open (the only pair-moving beats
  are the two producers, both toward private). The executable triggers are (a) the policy branch — the frame's floor
  against the pair's CURRENT place, constructible and tested — and (b) the stuck branch — the encounter's ladder
  cannot continue where the pair are. The flag also stays the design's honest reading: a Private encounter requires
  a private place, and the frame records that it has one.

**2. The producer model (§13.2, executed as recommended).** Both producers kept; the frame's frozen kind names the
route producer — `Brief` → the `brief.slip-away` family (the actor slip; `RouteIfNeeded` → optional, never
reserved), `Private` → `world.commit.a-private-room` (the actor commitment to a real room; `RouteRequired`). One
match point: `StoryletSelector.ProducerForFrame`. No second router: the route is a normal eligible candidate the
manager may draw, the reservation only hands it the beat when the frame's policy or the stuck ladder requires it,
and the pack scan pins that the private-policy storylets are exactly the two producer families
(`PrivateRouteTests.NoSecondRouter_OnlyPrivatePolicies_AreRoutes`,
`PrivateRouteContentTests.Content_AllActRows_NoLongerCarryPrivateIfNeeded_ExceptExplicitRouteProducers`).

**3. The reservation (§13.3 R1).** `StoryletSelector.ApplyPrivateRouteReservation`, ordered after the
finish/finish-resolve/watcher-return/finish-return/return-settle reservations and before D-284 — a beat those
reservations took is never beaten by the route. Two named branches, neither a fallback:

- *policy branch* — the frame's `routeRequired` is set and the pair's current place is below the frame's own
  `privacyFloor` (the `RouteIfNeeded` frames never reserve: their route is the manager's optional preference);
- *stuck branch* — the scene is open, the budget is not spent, no finish is pending/reserved, no watcher return is
  pending, and NO real ladder act is eligible (`IsLadderActReady`, the same predicate `ApplyLadderOwnsTheOpenAct`
  reads): the route the frame owes is then the encounter's designed continuation. A Brief frame's cover or live slip
  keeps its private acts eligible, so this branch never forces a route the pair do not need.

The producer must already be eligible (never promoted, never substituted); the reserved pool excludes the rest with
`route:private-reserved`. A frame whose route has completed never routes again: the producers lose the ordinary draw
with `route:completed` (except D-284's terminal cannot-finish case, which keeps its own trigger and may still use
the same relocation beats to reach a place a finish can happen in). `EnforceOpenEncounterHasAction` (D-372)
recognizes the reserved pool, so the invariant is met by the route and a dead ladder is not thrown away while a
designed transition exists.

**4. The frame write (§13.4).** `EncounterFrame.Routed(destinationId, completedStep)` is the one successor factory
(every policy field copied, only the three route fields move). The plan carries `RouteRelocation`/`RouteApplied` —
the orchestrator's own relocation computation with W6b's act rule included, so an act's declared policy is never a
route — and `SceneBoundary` Stage 3b appends the successor when a private-policy relocation actually fired for a
pair whose scene REMAINS open after this pass's closers. A refused/suppressed route carries `RouteApplied: false`
and writes nothing (a failed route leaves the frame unchanged; a retry runs fresh). A route for an open scene with
no frame is `DRAMA-CFG-003`; a scene this pass closes takes no route. `OpenSceneLocationId` stays the opening place;
`CurrentLocationId` follows the route. One decision path: the headless simulator journals the same two plan fields.

**I-59 correction (2026-12-22).** A private move before an encounter opens commits movement but does not declare
an encounter route. Opening/open encounters still require durable route identity and reject repeated routes.
The live orchestrator has targeted regressions for both pre-encounter movement and an open-encounter route;
headless planning parity remains a separate open D-527 task.

**5. Visible occupancy (§13.5, V1).** `AffairContext.HusbandVisible` is computed once in `AffairPlacement.Ambient`
from `ConcealmentState.InForce` (the caller passes the committed facts; a fixture without the read derives the
empty-fact answer — nobody hidden — which is the pre-S2b behavior, never a second default). `OccupiedByHusband`
requires visibility: a husband hidden under an in-force concealment is not an occupant of the room he hides in (the
pair believe they are alone — `b1ed44a5`'s measured `presence:scene`), a VISIBLE husband still blocks his room
(D-179), and all destinations visible-occupied still answer "nowhere" with `presence:scene`.
**The hidden-husband risk factor (documented per the handoff):** a co-located hidden husband keeps the co-present
factor (1.25) — he IS in the place, and the risk model never silently treats him as absent — while the occupancy
block lifts; the score's reason names the treatment ("husband hidden in the room (concealed): not an occupant for
the pair's alone-decision, proximity priced at the co-present factor"). The orchestrator and the headless simulator
pass the same concealment read, so direct selection and the engine cannot disagree. WatcherPov, the situation
derivation and the pair-cover/self-concealment split are untouched and pinned
(`OccupancyTests.AConcealedHusband_DoesNotChangeTheSituationKind_OrTheWatcherPov`,
`OccupancyTests.PairCover_IsNotConfusedWithSelfConcealment`).

**6. Content migration (§13.6 S2c, after the route tests were green).** The 76 exposed act rows' `relocation:
private-if-needed` removed by content-only edits (W6b had already suppressed their movement); the four undress
rows' bare `exists(fact('slipped-away'…))` disjunct removed — the gate is now the place (`privacy >= 50`), a cover
or being alone together, never a slip fact alone. Pack **`drama-core@1.9.130`** (893 entries, hash
`bf02696c351af5a6ba19f02eed8b9ca94707227c27f2b35768e9f828f5362dd4`), re-manifested with the approved pack-manifest
tool; `pack.json` not hand-edited. The migration converters are untouched (the pack is the content's source;
`Phase3FinalBatchTests` carries the named delta so the table lint keeps proving "the variants inherit the base").
An act is now judged WHERE THE PAIR ARE: in a public room without a window the exposed acts are ineligible (the
route is what makes them legal), and a subsequent act reads the routed place through the state the route's own
movement wrote.

**7. Targeted proof (all green on rebuilt binaries).** `PrivateRouteTests` 8 (the reachability probe, the named
producer only, the ineligible-producer failure by name, the stuck Brief slip once + the completed-route exclusion,
the optional Brief not forced, the route does not beat the finish, D-284 not treating a healthy private encounter as
unfinishable, no-second-router); `PrivateRouteFrameTests` 4 (one successor frame with every S1 field copied, the
failed route advances nothing, a pre-scene route writes none, the committed route moves the pair and names that
place on the successor with the budget untouched); `OccupancyTests` 8 (the six concealed/visible cases, the ambient
read, the reasons naming the hidden treatment); `PrivateRouteContentTests` 8 (the pack scan, the undress gate
matrix, the continuation act ineligible without a window and eligible after one); plus the touched families:
`SceneActBudgetTests`, `SceneBoundaryTests`, `EncounterRouteTests`, `ActBudgetPolicyTableTests`,
`EncounterFrameTests`, `ActRelocationTests`, `PreconditionWindowTests`,
`Phase3FinalBatchTests.EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` — the union **90 passed / 0
failed**; the wider targeted union (content/consumers) **138 passed / 1 pre-existing red**.

**8. Pre-existing reds (NOT this change; identical sets proven by a HEAD worktree run of the same filters).**
`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`; `ConcurrentArenasTests`
(4), `BeatLocationTests` (5), `CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation`,
`ThemeFocusActTests` (the theme-act fixtures, 23), `ActCycleTests.APublicPlace_AllowsTheActsOnlyInsideAWindow`
(rewritten to the new intent and now green in this tree),
`Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact` (the
`awaken.directs-him` drift), and the in-flight `D142ActSituationTests.
OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat` (an uncommitted D-382 test whose fixture fails
`IntentionCalculator`'s agenda-tag validation — a path this change does not touch).

**8b. The §13.4/§8 blast-radius audit — every consumer with its proof.**

| consumer | proof |
|---|---|
| `ScenePlacement.TryResolve` | `OccupancyTests` (the destination stays/nowhere reads through the selection), `PrivateRouteContentTests` (the acts place where the pair are), `RelocationTests` (fixtures, unchanged), `BeatLocationTests` (reds identical at HEAD) |
| `ScenePlacement.Movements` | `PrivateRouteFrameTests.TheCommittedRoute_MovesThePair…` (the route's movement IS the commit's movement); the acts' movement shape unchanged (`ActRelocationTests`, `RelocationTests`) |
| `ScenePlacement.RelocationApplied` | the plan's `RouteApplied` derives from the orchestrator's existing computation (one decision path); `RelocationTests` + `PrivateRouteFrameTests` (a suppressed route writes no successor) |
| `ScenePlacement.ArrivedAgentIds` | `PrivateRouteFrameTests.TheCommittedRoute_MovesThePair…` (the pair move through the plan's arrived list); `BeatLocationTests` (reds identical at HEAD) |
| `StateCommitter` stage-0 relocation | `PrivateRouteFrameTests.TheCommittedRoute_MovesThePair_AndNamesThatPlaceOnTheSuccessorFrame` (the commit moves the pair AND writes the successor); `StateCommitterTests` (green in the touched union) |
| `PairPlacementIntegrity` | not affected — it reads the plan's movers/storylet shape, neither changed; `GatheredIntegrityTests`/`LocationAgreementTests` green in the audit run |
| `StoryletSelector` | the new pass sits between `ApplyReturnSettleReservation` and `ApplySceneExitReservation` with early-outs; `EscalationIsNeverExcludedTests` (46/1 pre-existing), `WatcherTrailTests`, `FinishReservationTests`, `FinishableLastActTests`, `EncounterRouteTests`, `SceneThreadTests` (reds identical at HEAD) all green/unchanged |
| `SceneBriefBuilder` | not affected — the brief reads no route field; `SceneBriefBuilderTests`/`SceneFrameContentTests`/`SceneFrameStateTests` green in the audit run |
| `DeterministicVerifier` | not affected — no verifier input changed; `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_…` is the in-flight word-band red (the S1 record already lists it) |
| `CloseRelocation` | not affected — a route never closes a scene (Stage 3b writes after the closers and only for a still-open scene); `CloseRelocationTests.ACommittedCloseThatRelocates_…` red identical at HEAD |
| `SceneBoundary` | `PrivateRouteFrameTests` 4/4 (the successor stage; the closers' behavior unchanged — the failed-route and scene-close cases) |
| `LocationMap` | not affected — no map function changed; `LocationMapTests` green in the audit run |
| `AffairPlacement` | `OccupancyTests` 8/8 + `AffairPlacementTests` (unchanged greens) |
| `ActSituationDerivation` | not affected — the derivation's readings untouched; `OccupancyTests.AConcealedHusband_DoesNotChangeTheSituationKind_OrTheWatcherPov` pins the kind |
| `ConcealmentState` | not affected — read, never written; the occupancy consumes `IsConcealed` exactly as D-317 does (`OccupancyTests.PairCover_IsNotConfusedWithSelfConcealment`) |
| `WatcherPov` | not affected — no input changed; `OccupancyTests.AConcealedHusband_DoesNotChangeTheSituationKind_OrTheWatcherPov` pins the POV naming him |

**Still owed:** the operator's republish + reseed, and a fresh non-harness night as the S2 acceptance (§13.10's
seven observations).

---

### 13.12 D-382 — the open-act pass must not zero the promoted finish (2026-12-15)

Session `c4d1f1fe-8970-4e84-964c-b23b4d8c119e` reached a Brief frame with `actBudget=2`, `finishAllowed=1` and
spent the budget at step 10. `finish.him` was eligible (salience 87.915 at step 10), but the plans carried
`finishPromoted=false`; steps 10-18 then alternated `act.penetrative.lap` (`8f`) and `act.penetrative.legs-up`
(`8a`) with no terminal finish. `[journal: c4d1f1fe steps 8-18]`

**Root cause.** `StoryletSelector.ApplyLadderOwnsTheOpenAct` tested `IsLadderBeat` before its finish-preserve
branch. `IsLadderBeat` includes `FinishVariation.IsFinish`, so a budget-promoted finish was zeroed by the first
branch; the later `if (FinishVariation.IsFinish) continue` was unreachable. `ApplyFinishReservation` and
`ApplyFinishAtBudget` both require `Salience > 0`, so neither could reserve/promote the eligible finish.
`[code: StoryletSelector.cs; c4d1f1fe eligibility]`

**Fix.** Handle finishes first: preserve the finish when `FinishPending`; zero an unpromoted finish; only then
apply the general ladder/watcher suppression. This changes no routing, act selection, budget, or watcher behavior.
Regression: `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat`.
`[code; test]`

**Scope.** The lateral `8f`/`8a` alternation remains legal; it was the downstream of a missing finish, not a second
defect. No anti-repeat or turn-count script is added. Night acceptance remains owed for both the S2 route and the
completed finish → resolve → return chain.

---

### 13.13 S3 IMPLEMENTATION RECORD (2026-12-15, executed against the operator's S3 handoff)

**Scope.** D-379 S3 only — start-rung preference ranking and state-aware exposure. No S4 wrong-act policy, no D-378
watcher-return change, no publish/restart/reseed/harness/night. Source + targeted tests only; **a fresh non-harness
night is the acceptance gate and is still owed.**

**Part A — the start-rung preference is a ranking, not a gate.**

- **One interpreter.** `StartRungRanking` (Director) is the only place the four authored modes are read; it validates the
  mode by name (`DRAMA-CFG-002` on an undefined value) and returns a positive multiplier for an act code (1 for any
  non-act). The mode's contract (design §6) is implemented as: `Any` = no preference (factor 1); `State` = prefer the
  deepest band the current eligible pool opens (`1 + 1.5` on that band, 1 below); `Low` = `1 + 1.5 * (8 - band)` so the
  lower band is preferred for a slow build; `High` = `1 + 1.5 * (band - 1)` so the higher state-admitted band is
  preferred for urgency. Every factor is >= 1 — the preference can never exclude or force an act.
- **Where it is read.** `SceneSelectionContext.StartRung` carries the mode: `SceneBudget` sets it from the open
  encounter frame's frozen `StartRungMode` beside the budget (a world beat reads the same frame and never re-resolves
  the packet); for the beat that may OPEN an encounter (no frame fact yet), `DramaStepOrchestrator.ProspectiveStartRung`
  resolves the SAME per-kind packet cell at the current place and supplies its mode to selection only (the frame is
  still resolved once and written by the boundary when the beat actually opens the scene). `StoryletSelector`
  `ApplyStartRungPreference` scales the eligible act's interest/salience; `AgentPolicy.Propose` applies the same
  `StartRungRanking` factor to the agent's utility and `AgentDirector` passes the frame's mode and the state-opened
  band. The selector, director and tests cannot drift because the modes are interpreted once.
- **Preserved.** `LadderPolicy` is untouched (lateral bands, higher state-admitted bands, no monotonic script); the
  preference cannot make an ineligible act eligible (`StartRungMode_DoesNotBypassStateLegality`); the Brief budget and
  finish permission are untouched (`Brief_HighStart_PreservesBudgetAndFinish`); the D-382 finish-first ordering still
  lets a promoted finish own the spent Brief under High (`HighStart_StillReachesTerminalFinish_AndIncludesTheD382Regression`);
  a Private frame's Low start ranks the low band first (`Private_LowStart_BuildsGradually`).

**Part B — state-aware exposure (without a second router).**

- **The exposure window is the live state, never a bare slip fact.** The content migration replaced the exposed acts'
  `exists(fact('slipped-away', {a: wife}))` disjunct with `visible_alone(wife, other)` (all 76 window-gated exposed act
  rows + the 4 undress rows already carrying the place gate): the canonical arm is now
  `exists(fact('cover', {a: wife, b: other})) or location(wife).privacy >= 50 or visible_alone(wife, other)`. The new CEL
  predicate `visible_alone(a, b)` is D-317's visible occupancy (a concealed watcher is at the place but is not a third
  party the pair perceive); it is deliberately separate from the physical `alone` predicate.
- **One exposure gate (no second router).** `ExposurePolicy.RequiredCap` reads the act's own window arm and intimacy code
  (undress `2b` = full undress cap 3; the exposed ladder `2e` and the manual/oral/grinding/penetrative families = bare
  contact cap 2). `ExposurePolicy.EffectiveCap` reads the LIVE place's authored `undressLimit` (missing/invalid =
  named `DRAMA-CFG-002`, no default), lifted by the pair's live concealment exactly as the brief reads it (visible-alone
  = hidden; a dyad cover lifts by its own kind); a concealed watcher does not break visible-alone. `StoryletSelector.
  ApplyExposureRequirement` checks each eligible exposure act against that live cap and against the open encounter
  frame's own `privacyFloor` (`exposure:below-frame-privacy-floor`), with named failures
  `exposure:full-undress-not-allowed-here` / `exposure:bare-contact-not-allowed-here`. The candidate's own resolved
  (live) place is read — never the frame's stored location — so a world beat preserves the frame while exposure follows
  the live place and the committed wardrobe state. The S2 route reservation stays the only thing that can move the
  pair to a place that can host the act.
- **State-aware mechanics.** `GarmentClauses` now checks every mechanics field (hands/bodies/sound/response/pacing/
  stopHint, not only the bodies sentence) and understands the authored slot words (`top`, `shirt`, `trousers`, ...)
  plus a generic clothing step (`buttons`/`zip`/`clothes`/`undress her`/`takes anything off`) that is dropped when the
  committed wardrobe records no garment left on the relevant character. A documented absence (no wardrobe facts)
  changes nothing (D-135 rule 7). `ActStaging`'s undress branch now requires the FULL undress cap (a partial place gets
  no honest undress staging: full nudity is not allowed there) and declares the removal of every still-worn article on
  BOTH of them, since the act's exposure is "undressed". Post-undress bare-skin therefore carries no clause asking for a
  removed garment or a clothing step that is already done.
- **Content/pack.** `content/drama/Storylet/act.*.md` (80 rows: 76 exposed + 4 undress) migrated; the pack is
  `drama-core@1.9.131` (893 entries, hash
  `66d8931c0c1be02d17ceb79ba234b9b5a3357e90c5696d53bdc28e7b5df909c9`), rebuilt with the approved `pack-manifest`
  tool. Migration converters untouched.

**Targeted proof (rebuilt binaries; build 0 errors).**

- **New S3 classes: 15 tests passed / 0 failed.** `StartRungPreferenceTests` (6: the four modes' distinct behaviour,
  the director policy reading the shared preference, Brief high start preserving budget/finish, Private low gradual
  start, no state-legality bypass, High start reaching the terminal finish incl. the D-382 regression);
  `ExposureStateTests` (7: `Undress_PublicOpenPlace_IsIneligible_EvenWithSlippedAway`,
  `Undress_WithCompletedPrivateRoute_IsEligible`, `Undress_PrivatePlaceWithoutRoute_IsEligible`,
  `PostUndress_BareSkin_HasNoRemovedClothingClause`, `UndressMechanics_ReflectCurrentExposureState_NotStoryletDefaults`,
  `Public_RouteOrCoverTransitions_DoNotProduceANakedLadder`,
  `WorldBeats_PreserveFrame_WhileExposureFollowsLivePlaceAndWardrobeState`); `S3StartRungFrameTests` (2:
  `WorldBeat_DoesNotReResolveFrameOrStartRung`, `OpeningBeat_ResolvesTheProspectivePacketCellsStartRung`).
- **The operator's required union + S3 classes: 90 passed / 1 failed.** The one failure is the documented pre-existing
  `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct` (`facade:no-cover,
  theme:reserved:public-facade`, identical at the S2 baseline). The required classes themselves:
  `D142ActSituationTests`, `SceneActBudgetTests`, `EncounterFrameTests`, `PrivateRouteTests`, `PrivateRouteFrameTests`,
  `OccupancyTests`, `PrivateRouteContentTests`, `FinishReservationTests` — all green, including the D-382 regression.
  `PrivateRouteTests` and the D-378 watcher-return code were not modified.
- **Touched consumers (content/director): 77 passed / 5 pre-existing reds.** The five are stale pre-S3 expectations
  unrelated to this change: `AgentPolicyTests.TheManager_VetoesAPublicAct_ButAllowsTheSlipAway` and
  `TheManager_AllowsALowBandAct_InCompany` (they expect the retired hard-veto where `EncounterManager` now reports soft
  conditions as `Unmet`), `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable` (the old `om.pursue`
  utility ordering), `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` (the same retired hard-veto
  expectation), and `Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact` (the
  `awaken.directs-him` drift the S2 record already lists). The S3 touched classes that passed include
  `ActCycleTests`, `ActStagingTests`, `GarmentClausesTests`, `PreconditionWindowTests`, `ActRelocationTests` and the
  `EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` pack lint. Pack validity passed on `1.9.131`.

**Still owed.** The operator's republish + reseed and ONE fresh non-harness night as the S3 acceptance: a Brief quickie
in a long opportunity stays 2 and may start high if her state admits; a Private low start builds gradually; any private
route occurs once; no public naked ladder; post-undress prose/contracts carry no removed-clothing contradiction; and
budget -> terminal finish -> resolve -> return with the watcher return only at the end.

---

### 13.14 S4 IMPLEMENTATION RECORD (2026-12-15, failed-act consistency)

**Scope.** D-379 S4 only — an act-defining omission on a ladder/finish beat is rejected instead of published as an
ordinary Commitment deviation; a wrong-act render cannot commit a malformed current-act record; attempts are
diagnostics only. No routing, start-rung, exposure, watcher-return, or S5 documentation-only work. Source + targeted
tests only; **a fresh non-harness night with an actual wrong-act render is the acceptance and is still owed.**

**The classification (named, one class).**

- **`VerificationClass.ActDefining`** is the named act-defining violation class. `VerificationClasses.ActionFor` returns
  `VerifierAction.RejectStep` for it **before** the configured `perClass` lookup: an act-defining omission is RejectStep
  unconditionally, independent of the ordinary `Commitment = AcceptWithDeviation` policy. Non-defining violations keep
  the configured policy exactly as before. The editor descriptor now lists the class (fourteen fields), and the
  configured value for `ActDefining` cannot soften the rule (the description says so).
- **`ActDefiningClauses.Of(storylet, positions)`** derives the defining clauses from the selected storylet and its built
  position contracts: (a) the storylet's first authored must-include (the sentence that defines the act/finish — for a
  ladder act e.g. "Hands on bare skin, and the map he makes of it.", for a finish e.g. the "The finish, staged on the
  OPEN ACT ..." action), when that clause is in a position contract; and (b) the composed physical/mechanics clause
  (`ContractBuilder.ActClausePrefix` = `"The act: "`, containing the identity, mechanics, bodies and stop). A non-act
  beat returns an empty list; no defining clause is invented from a clause the writer was not given.
- **`ActDefiningClauses.IsActDefining(violation, clauses)`** matches only a `mustIncludeMissing` violation whose
  evidence names one of those defining clauses (40-character prefix, the established `RungEarned` convention; for the
  physical clause it also recognises `"The act: "` / `"Its mechanics:"`). `RepairLoop` promotes a `Commitment` violation
  to `ActDefining` immediately after the deterministic + model verdicts are merged and before repair candidates, the
  prose gate and the decision. The original evidence is preserved; the repair-loop diagnostics and rejection message
  show `[ActDefining]`; repair still runs under the normal attempt ceiling (a wrong act may be repaired into the selected
  act), and if it survives the budget the step is `Rejected` with `DRAMA-VER-001` (or the boundary/format code when that
  is what rejected it). `EffectiveAction` also returns RejectStep for `ActDefining` before the D-143 non-landing-clause
  exemption, so the exemption cannot turn a wrong-act render into an accepted deviation.
- **Where the list comes from.** Both RepairRequest call sites — the primary orchestrator path and the retry path —
  pass `ActDefiningClauses.Of(storylet.Payload, plan.Positions)`. For a non-act/social beat the list is empty and the
  ordinary Commitment `AcceptWithDeviation` behavior is unchanged. The classification matches only ladder/finish
  beats because only those storylets enter the list (and `Of` returns empty for every other storylet).

**Persistence boundary (no malformed record, no scene change).** A `RepairOutcome.Rejected` reaches the orchestrator's
existing return-before-commit branch: it journals the failed step with `JournalFailureAsync` (no renders, no facts,
`AppendStepAsync(step, [], ...)`), before extraction/reconciliation/commit. Therefore no `act-in-progress`,
`intimacy-step`, `finish`, scene-open or scene-close fact is written for a rejected wrong-act render, the previously
open act is not closed, and ladder history does not move. A rejected step is not a committed step; the session head
and replay state are unchanged. On a finish beat a missed defining clause is therefore rejected before `FinishEffectsFor`
or `ActContinuity.Effects` can write the terminal finish / act-closed / scene-close.

**Attempts are diagnostics only.** `intimacy-attempt` no longer enters the selector's recorded ladder history:
`StoryletSelector.LadderGate` records only LANDED `intimacy-step` codes. An attempt does not block the next rung, does
not raise the band floor, does not satisfy a ladder/finish requirement, and `ActContinuity.Open`/`ActsLandedInKind`
never read it (they already counted landed steps only). The attempt-fact writer is documented as a diagnostic record; a
wrong-act render is now rejected before it could write even that, and an ordinary accepted deviation's attempt remains
a diagnostic, never a rung.

**Tests (rebuilt binaries; build 0 errors).** New class `S4FailedActConsistencyTests` — **10 passed / 0 failed**:
`LadderWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation`,
`FinishWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation`,
`Rejection_WritesNoActInProgressOrIntimacyStepOrFinishFact`,
`Rejection_DoesNotCloseThePreviouslyOpenActOrAdvanceLadderHistory`,
`Attempts_AreDiagnosticsOnly_AndDoNotCountAsLandedActs`,
`OrdinaryNonActBeat_CommitmentAcceptWithDeviation_BehaviorUnchanged`,
`D367_CommitmentClauseMiss_StillRejectsTheRungCorrectly`,
`D161_InjectedOpenCommitmentClause_DoesNotVetoRung`,
`D382_PromotedFinish_StillOwnsSpentBrief_WhenActDefiningClausesArePresent`,
`GenuineBoundaryLimitConsent_RemainsARejection`. Tests 1/2/6/8/10 use real pack payloads
(`act.bare-skin`, `finish.him`, `wife.seek-attention`, `act.gaze`) and the real built defining clauses; tests 3/4 are
end-to-end `DramaStepHarness` steps with a permissive Commitment policy proving the rejection path writes no fact and
does not close the open act; test 5 drives the selector/resolver with an attempt-only state; test 9 preserves D-382.

**Affected targeted union: 166 passed / 2 pre-existing reds / 1 pre-existing skip.** The two reds are the documented
baseline unrelated to S4: `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget`
(the private-text Style red already recorded) and
`D142ActRecordIntegrationTests.AnActThatLands_WritesTheRecord_AndTheNextActClosesItAsEscalated` (the real-pack prologue
opens at 'hallway', which the content setup does not declare — the session/creation fixture issue, not S4). The S3
targeted union is unchanged: **90 passed / 1 pre-existing red**
(`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`). All of `RungEarnedTests`,
`StateCommitterTests`, `SceneBoundaryTests`, `SceneActBudgetTests`, `FinishReservationTests`, `RepairLoopTests`,
`VerifierOutputParserTests`, `DramaKindDescriptorsTests` and `D142ActSituationTests` passed.

**Still owed.** The operator's republish + reseed and ONE fresh non-harness session with an actual wrong-act render:
the wrong selected act is rejected (not published as AcceptedWithDeviation); no malformed
act-in-progress/intimacy-step/finish/scene-close is committed; attempts remain diagnostics only; a subsequent valid
act plays without inheriting corrupt ladder/open-act state; and when the selected act is correct the normal path
reaches terminal finish -> resolve -> return with watcher release only at the end.

### 13.15 D-379 CORRECTION PASS — session `1e56d413` failed acceptance (2026-12-15)

**Status: source + targeted tests only; the night is still owed.** This pass does **not** mark D-379 accepted and does
**not** start S5. No publish, restart, reseed, harness run, or new session was performed.

**The failed night.** Session `1e56d413-5ff9-46ff-9032-90eddc425299` head **15**, step 16 `Failed` after three attempts
(no facts, head unchanged). The first encounter was a Brief 2 frame in `hot-tub`: `act.gaze` (1a), `act.grind.through-cloth`
(1g), `finish.him`, `finishresolve.mouth.swallow`, `conceal.watcher.return`, `finishresolve.return`; the S1 frame,
D-382 promotion and watcher POV/return order were observed. The second encounter was a Facade 2 frame in `living-room`:
`act.bare-skin` (2a) and `act.breast` (2d) in a room whose brief said `undressLimit:"none"` with a visible husband and
three visible guests; step 15 removed the dress and bra, its raw `mustNotPresent "naked"` was absent from stored
verification, and the next world beat failed on `wardrobeStateRegression`. The finish beat at step 7 started a new oral
act on a `grinding` open act; its raw `mustNotPresent "a new act starting in this beat"` was also absent from stored
verification, the missed open-act clause stayed `Commitment`, and the step committed. The route was the pre-scene
`brief.slip-away`; no frame-owned successor route was exercised. `[journal]`

**Operator ruling (B).** The new-act guard remains universal on finish beats (grinding -> oral is still rejected at the
S4 classification), and the disputed `grinding + oral wrong finish` test is dropped. The finish-locations audit found
that `In Mouth Swallow` legitimately lists `grinding` under the existing D-220 outcome-space rule (mouth/face must be
reachable after every family); this pass did not remove that content. The universal S4 guard is the rejection path for a
finish render that starts another act. `[operator; code: finish-locations.md; tests: FinishOutcomeSpaceTests]`

**S4 correction.** `ActDefiningClauses.Of(storylet, positions)` adds the built open-act continuity clause
(`ContractBuilder.OpenActAroundPrefix`) and the `ContractBuilder.NewActProhibition` clause to the defining set for
ladder/finish beats. `IsActDefining` now accepts both `mustIncludeMissing` and `mustNotPresent`, while excluding Boundary
and Format. `RepairLoop` promotes the defining verdict **before** `EngineClauseCorroboration` and
`MustNotDeviations.Corroborated`; `OnlyMustNotRejecting` refuses to absorb an `ActDefining` must-not, so it cannot be
laundered into `AcceptedWithDeviation`. A rejected wrong-act render still commits no fact and does not close the open act.
[code: `ActDefiningClauses.cs`, `RepairLoop.cs`; tests: `S4FailedActConsistencyTests` 13/13]

**Verifier audit.** `VerificationRecord.DiscardedMustNots` (serialized as `discardedMustNots` on a non-empty attempt)
persists the raw model must-not verdicts that were discarded as uncorroborated. The ordinary must-not survival path and
the configured per-class policy are otherwise unchanged; an act-defining must-not is rejected, not journaled as an
ordinary deviation. [code: `VerificationRecord.cs`, `RepairLoop.cs`; test:
`UncorroboratedNonActMustNot_IsPersistedOnTheAttempt`]

**S3 correction.** The 2a/2d rows (base `act.bare-skin` / `act.breast` and their three register variants each = 8 rows)
now carry the canonical exposure-window arm (`cover` / place privacy >= 50 / `visible_alone`), never a bare
`slipped-away`. `ExposurePolicy.RequiredCap` maps 2a/2d to bare-contact cap 2; undress 2b remains full-undress cap 3.
The live place `undressLimit`, visible occupancy/cover, frame privacy floor and wardrobe remain authoritative. Tests:
`ExposureStateTests` 11/11 (public living room with visible people refuses 2a/2d; private garden and partial cover admit
2a/2d; full undress remains stricter; a concealed watcher does not break the window; all 2a/2d rows carry the arm).
[code/content: `content/drama/Storylet/act.bare-skin*.md`, `act.breast*.md`, `ExposurePolicy.cs`; tests]

**Policy pinning.** `GenesisCatalogBuilder.BuildPinned` now includes `ActBudgetPolicy` and `ActBudgetPolicyPacket`.
`DramaStepCatalog` requires those kind entries for a non-empty session pin; a missing policy/packet pin is
`DRAMA-CFG-001` (the empty-pin test fixture remains the harness's no-pin path). The selected cell remains frozen on the
frame. Test: `DramaGenesisServiceTests.AcceptedSessionPin_ContainsBudgetPoliciesAndPackets_WithOneSelectedCellPerKind`.
[code; test]

**EncounterPolicy pin correction (2026-12-22).** Genesis now also pins every active scope-resolved `EncounterPolicy`
version. The step catalog requires that kind and fails a non-empty session pin that omits it; it cannot silently read
the current active policy in place of a session pin. Regression:
`DramaGenesisServiceTests.AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed` proves the accepted seed and
session record carry the authored budget-policy, packet, and encounter-policy IDs and versions. The reported session
`ccb0dd46-2dcb-4707-b09d-6cafb1265fbd` remains unchanged and is not live-session acceptance. `[code; test; journal]`

**Pack.** Re-manifested with the approved `pack-manifest` tool to `drama-core@1.9.132`, 893 entries, hash
`ec02f8d8430d00c6acd8d5d54364e353271271e7abe0659b0df54d22a25377d8`; no migration converter was edited. `[content/test]`

**Verification.** Test project builds with **0 errors**. The requested targeted union is **223 tests: 221 passed, 1
pre-existing red, 1 pre-existing skip**. The red is the documented
`DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget`; the skip is
`StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. The additional finish/must-not
classes are **25/25**. Additional content checks: `EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` passes; the
known `Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact` remains a pre-existing red;
`PackValidityTests`/`PackCelSyntaxTests` pass; `PackCatalogValidationTests` retains its two pre-existing S1
`ActBudgetPolicyPacket` `source.type: operator` reds (not introduced by this pass). `[test]`

**Still owed.** Republish + reseed and ONE fresh non-harness session from the beginning proving: wrong-act finish
rejected; no malformed fact committed; public room cannot host 2a/2d exposure/undress; private/cover-valid exposure
works; the frame route/successor is exercised or explicitly marked unexercised; terminal finish -> resolve -> return ->
watcher return. `[operator]`

---

## 11. Independent verification register (2026-12-14)

This is the reproducibility appendix for the pasted plan review. It is an index, not evidence; the named journal rows,
content, code, and tests are the evidence.

### Journal evidence (`b1ed44a5-6651-4c90-b454-fc3cee359620`)

- Steps 8-14 plan `situation.actBudget=2` while effective `brief.actBudget=8` from step 9 onward. `[journal]`
- Step 6 `slipped-away {how: unnoticed}`; step 7 the husband moved to `garden` and wrote
  `concealed {cover: dark}`, so he is co-located and concealed through the encounter. `[journal]`
- Steps 10-14's eligibility report has manual/oral/penetrative/grind-bare candidates failing `presence:scene`.
  `[journal]`
- Step 13 `act.undress` in `garden`; the place is `Secluded Garden - Hot Tub Overlook` in
  `content/drama/location-risk/party.json`. The step fails on `locationDrift` and the undress mechanics clause.
  `[journal/content]`
- Step 14 `act.bare-skin` fails on `wardrobeStateRegression` (removed dress shown worn) and "her top pushed up" after
  removal. `[journal]`

### Code evidence

- `DramaStepOrchestrator.cs:3577`: `OpportunityActBudget(...) ?? situation.ActBudget`. `[code]`
- `FrameBands.cs:214`: Brief 2 / Some 4 / Long 8 / Open 8. `[code]`
- `FactArgs.cs:125`: strings/decimals accepted (ints/longs coerced), booleans rejected. `[code]`
- `EncounterFrame.cs:28-46`, `96-113` and `content/drama/FactType/encounter-frame.md`: draft writes `intent` with no
  `policyId` or `openSceneLocationId`; reader uses `budgetReason` for `PolicyId`, `currentLocation` twice, and raw
  booleans. These are not accepted behavior. `[code/content]`
- No `EncounterFrameResolver` exists. The draft catalog loads/pins policy rows, but there is no runtime consumer.
  `[code: DramaStepCatalog, repo search]`
- `AffairContext` has husband location/participant but no visible/concealed distinction; `presence:scene` is the
  null-resolution path in `StoryletSelector.TryResolve`. `[code: AffairPlacement.cs:41; StoryletSelector.cs:5077]`
- `ActSituationDerivation.Facts` already has the D-317 visible-cast distinction that route placement must reuse.
  `[code: ActSituationDerivation]`
- The draft `ActBudgetPolicyTable.Resolve` Ordinary fallback is unsafe; S1 deletes it. `[code]`

### Verified design strengths

- The situation/frame/act-and-finish split preserves the intent's "manager decides" and "gates are routes" rulings.
  `[spec/intent]`
- `startRungMode` is a preference, not a gate; D-226's quickie-high and slow-private-build-low intents can be
  expressed without a monotonic ladder. `[code: D-226, LadderPolicy, policy descriptions]`
- The no-second-router rule avoids rebuilding placement; `Accord`/watcher return remains a separate concern.
- Frame persistence must be canonical because the commit gate rejects booleans.
- No implementation should read the draft as complete. This review blocks S1 until §2B.1/§2B.2 are decided.

### Reproduction

The review's queries are in `artifacts/tmp/dbquery/queries/d379-*.sql` (the directory is git-ignored). They are
review artifacts only; re-run through `helpers/dbq.ps1` against the named session before treating them as evidence.
The temporary SQL was not added to the accepted tool set and the dev DB was not modified.

## D-463/D-464 - the trail yields to the act; the room cover counts; the residue watcher names what he sees (2026-12-18)

**D-463 (session 707bef99 step 6).** The concealed watcher's trail (`conceal.watcher.trail`) is the pre-act sibling: after it writes `concealed` + `vantage` and starts the `watch` thread, the pair's eligible act is the next beat, and the existing `WatcherPov` predicate appends the concealed husband's `watch` covert (D-316). The live `watch` thread must not continue the generic `husband.watchful` in the act's place: `StoryletSelector.ApplyThread` excludes the generic watch when a live watch, a concealed husband and an eligible pair escalation act coincide (`SceneThread.WatchYieldsToActFailure`). The generic watch remains available pre-trail/other; the watcher's own take/follow lane is untouched; `conceal.watcher.take` is the not-concealed alternative and is not made eligible after the trail. The pair act is never suppressed by the watch lane.

**The room cover (D-463).** The garden bench's wisteria pergola is a real pair cover, not only the page's prose. `RoomGraph.ReadPairCover` reads the pair's shared authored vantage (`garden.bench`, wife/other) and the cover blocking a sightline to it (`garden.pergola`); the band is the least-occluded line (`garden.path->bench` clear -> Partly; house door and bamboo gap partial). `ExposureContextReader` uses that room cover when the pair have not chosen a cover, carries `RoomCover`, `SceneBriefBuilder` uses the room band at least as strong as the dyad concealment reading, and `FrameBands`/`frame-covers` add `pergola` as a partial cover kind. The trail's old indoor vantage detail is neutral: the hiding place and its cover are the page's place, not a hard-coded doorway/furniture. The garden remains private and is not a facade.

**D-464 (session 707bef99 step 11).** A finish-residue beat's watcher clause follows the selected residue. The facial feed keeps its feed clause (`name his cum-wet cock at her mouth…`); the facial eat names his cum on her cheek, lip, under-eye and chin, her fingers/tongue gathering it, her taste and swallow; every other residue uses its own selected action. The clause carries "Name the cum, where it was, and how she takes it" and the no-euphemism rule for the watcher too. `ContractBuilder.WatcherResidueCoverClauseFor` selects it; `DeterministicVerifier.CheckWatcherResidueNaming` checks the appended WatcherPov's covert for cum and (where the selected clause has a taste/swallow action) a taste/swallow word. The step-11 committed `pass:false` state (the verifier flagged the scene but the step still committed) is a separate commit-path defect; this change fixes the watcher contract/check, not the commit policy.

## D-466 (2026-12-19) - post-encounter re-entry and next-stage choice

The post-encounter window does not force a next stage. Its exit (the generic `wife.realizes`/`got-away`) hands back to a fresh pre-scene; the next approach/encounter is chosen by the derived state/per-actor intents (`ActorIntent`) and the scenario's generic world/timetable content. The card table/cards/game-room is optional content, not a direction; the temporary a-card-table was removed. **D-478** supersedes the D-466 other-man rule: he is away through the return/compose and the World/regular-life beats and returns after the realization; the window needs two world/regular-life beats. **D-482:** the window is per encounter (each return opens its own compose -> world -> realization); D-467 retired the `ActorIntent` projection. Wife-reawakening is not armed (1.23 observation). The full next-stage/situation/configuration model is out of this slice; open questions in D-466.

**D-517 (2026-12-20).** The composure/read is the return handling, not the wife's probe. The post-encounter world window is the couple's regular life: the wife's probe is `world.movement.wife-husband-probe` (wife + husband, `move_to`, `scene-beat`, per-return gate, no `got-away`/`noticed`, no other man), and a solo wife `world.movement.*` air/escape beat is excluded in the post-encounter window only (`post-encounter:wife-alone`) while remaining an ordinary pre-encounter beat. The other man's absence is by binding and by destination: while `OtherManAway`, a world movement at his location is excluded too. Two world beats before the realization remain; the probe is one. The F2 compose prose/contract contradiction remains open.
