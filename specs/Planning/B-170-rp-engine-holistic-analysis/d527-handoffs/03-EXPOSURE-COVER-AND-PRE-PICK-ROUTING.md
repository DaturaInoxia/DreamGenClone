# D-527 Specialist Handoff 03 — Exposure, Shared-Zone Cover & Pre-Pick Legality/Routing

**Status:** PARTIALLY IMPLEMENTED (Phase 3 participant-aware pre-pick routing landed; broader consumer and operator-night acceptance remain open).
**Addresses:** Finding B (`I-527-B` / `I-40`), `I-43`, `I-44`, `I-46` (deleting post-pick `ResolveExposureSelection`), and
the operator's Public+Covered with 2 other men scenario.

**Implementation record (2026-12-21):** `[code; test]` `StoryletSelector` now performs exposure eligibility and route
promotion before the manager pick; `ResolveExposureSelection`, `EvaluateExposureGate`, `PlanExposureRoute`, and
`SelectionRequest.RouteExposureBlockedActs` have been removed. `StoryletSelector.ApplyExposureRequirement` selects
exposure-route producers by the authored `content:route` tag; the separate frame-route producer matcher remains
configured by producer id. The expanded focused suite, including `AgentDirectorTests`,
passed **184/184** (the original approved 168-test filter is included). **At that 2026-12-21 snapshot,** the handoff
remained open because `ContactAudienceRoles` did not yet consume the complete `EncounterParticipantSet`, and the active
inner-circle projection into candidate route destinations had not landed. `EncounterManager.Check` remains live in
`AgentDirector` for encounter-intent evaluation; its exposure-specific use is not in the current selection path.
The next action recorded at that snapshot was to wire and test the full visible-outsider/inner-circle sets; the
2026-12-22 implementation update below supersedes that action.

**Phase 3 implementation update (2026-12-22; supersedes the routing-gap statement above):** `[code; test]`
`StoryletSelector.EncounterInnerCircleAgentIds` projects the committed active encounter participants together with the
candidate act's bound participants. `ApplyExposureRequirement` supplies that set to `ExposureContextReader`, the
whole-audience cover check, and every candidate route destination. `ContactAudienceRoles` excludes the inner circle
and includes visible principal outsiders through the room's authored `other`/`guests` vantage mapping.
`ExposureStateTests`, `ExposureRouteWiringTests`, and `FacadeCoverCapacityTests` pass in the combined **279/279**
Phase 3 filter. Per-viewer display debt and `DisplayWitness` knowledge behavior remain pinned by
`DisplayResponseSelectionTests` and `DisplayPerceptionDecisionTests` in the same filter. The broader I-43 consumer list
and real operator-session acceptance remain open; do not treat these unit/orchestrator proofs as a night.

---

## 1. Executed Live Reproduction of Finding B (`[code]`, 2026-12-21)

- **Code path:** `RoomGraph.ReadFacadeForAudience` (`RoomGraph.cs:212-238`) loops `foreach (var role in roles)` and invokes `ReadFacade(place, role, actFamily)` independently per role, returning the worst reading across **different zones**!
- **Executed runtime result (read-only probe against `DreamGenClone.Domain.dll`):**
  - **B1 (split-zone room):** `zone-a` hides `lap` from `v-husband` (`blocked`) but is `clear` to `v-guests`; `zone-b` hides `lap` from `v-guests` (`partial`) but is `clear` to `v-husband`.
    - `RoomGraph.ReadFacadeForAudience(splitRoom, ["husband", "guests"], WarmUpFamily)` returned **`NON-NULL: Zone=zone-b, Vantage=v-guests, State=partial`** — falsely passing facade cover on a zone where the husband has a **`clear`** sightline!
  - **B2 (shared zone added alongside split zones — worse than expected!):** Added `zone-c` (`blocked` to husband AND `partial` to guests) after `zone-a`/`zone-b`.
    - `ReadFacadeForAudience` **STILL returned `zone-b`** (`clear` to husband!) because `ReadFacade(guests)` tied `zone-b` (score 1) and `zone-c` (score 1) and kept first-authored `zone-b` (`score <= bestScore`)!

---

## 2. Single-Shared-`CoverZone` Algorithm & Real `party.json` Verification

### Target `RoomGraph.ReadFacadeForAudience` contract

```text
ReadFacadeForAudience(place, visibleAudienceRoles, actFamily, coveredParticipantCount):
  1. Require IsComplete(place), non-empty visibleAudienceRoles, non-null wanted = HidingPartsOf(actFamily).
  2. Candidate zones = place.CoverZones where:
     a. zone.Covers intersects wanted; AND
     b. zone.MaxCoveredParticipants >= coveredParticipantCount (per DQ-9, e.g. 2 for tight counter, 3+ for long sofa/booth).
  3. For each candidate zone Z:
     - For EVERY role R in visibleAudienceRoles:
         * Evaluate **EVERY authored vantage** of R. A role's effective reading for Z is its **least-occluded** vantage
           (clear > partial > blocked), never a chosen best vantage. One clear/non-occluding vantage disqualifies Z.
         * Missing role vantage, or missing sightline entry for an authored (vantage,Z) pair -> Z is not proven cover
           and is disqualified (never infer clear/blocked).
       * If any visible role R has sightline == "clear" (or no occluding sightline to Z) -> Z is DISQUALIFIED!
     - If Z occludes EVERY role R, Z's score = min occlusion score across all R (blocked=2, partial=1), tracking the worst RoomSightline on Z.
  4. Pick the qualifying zone Z with the HIGHEST minimum occlusion score (deterministic authored order on ties).
  5. Return that shared zone's worst RoomSightline, or null if NO single zone hides the act from all visible outsiders!
```

### Real `content/drama/room-graph/party.json` audit `[code: content/drama/room-graph/party.json]`

Verified directly against the live Party room graph:
1. **`living-room`:** `living-room.couch-back-hearth` (`sofa`, `covers: [lap, lower-body, seated-act]`) has `hearth-couch (husband) -> blocked`, `dining-end (guests) -> partial`, `entry (guests) -> partial`. **Single shared zone already exists for lap contact with BOTH husband & guests present!** Meanwhile `living-room.chimney-alcove` (`whole-body`) is `blocked` to husband and `clear` to `dining-end (guests)` — correctly blocks face-level kiss when guests are present and allows it when only husband is present!
2. **`kitchen`:** `kitchen.counter` has `dining-door (guests, husband) -> partial`, `back-hall (husband) -> partial` — **single shared zone exists!**
3. **`game-room`:** `game-room.bar` has `pool-side (husband, other, guests) -> partial`, `bar-stool (guests) -> partial`, `door (guests) -> partial` — **single shared zone exists!**
4. **Two critical `party.json` findings discovered during audit:**
   - **Uninvolved-principal vantage mapping:** `"other"` appears ONLY on `game-room.pool-side`, NOT in `living-room` or `kitchen`! Therefore, in `ContactAudienceRoles`, any visible outsider who is NOT the husband (including an uninvolved principal 2nd other man like Sam sitting across the living room!) maps to `"guests"` if the room declares no specific vantage for their role!
   - **Resolved worst-vantage semantics:** `living-room.couch-window` (`occupiedBy: ["guests"]`) has NO sightline entry to `couch-back-hearth`, and `game-room.card-chair` (`occupiedBy: ["husband"]`) has `clear -> couch` while `game-room.pool-side` (`occupiedBy: ["husband"]`) has `partial -> couch`. **Operator-ruled ALL-VANTAGE/CONSERVATIVE semantics (2026-12-21):** the room must use the least-occluded authored vantage for each visible role; `card-chair` blocks dependent cover even when `pool-side` is partial. `couch-window -> couch-back-hearth` is unproven, so it does not qualify as guest-cover (no invented sightline). These semantics must be pinned in `PartyRoomGraphContentTests` using the real `party.json`!

---

## 3. Participant-Set `ConcealmentState` & Inner-Circle Exposure (`I-43` / `I-44`)

1. **`ConcealmentState.InForce` (`Concealment.cs:111-165`):**
   - Extend `cover` fact reading: if `fact.Args` contains `"participants"` (canonical `";"`-joined sorted agent IDs), add ALL named agents into one `ConcealmentRecord` group; else preserve legacy `(a, b)` dyad reading for v1 replay compatibility.
   - `FacadeCover.Effects` (`FacadeCover.cs:54-169`) writes `participants` covering the entire active `EncounterParticipantSet` (wife + all active other men) and updates `dyad(wife, m).concealment` for each active man `m`!
2. **`ExposureContextReader.Read` (`ExposureContext.cs:88-103`):**
   - Takes `innerCircleAgentIds: IReadOnlySet<string>` (derived from `EncounterParticipantSet`: wife + active/finished other men + husband if `Participant` or `KnownWatcher` + third participants).
   - `visibleBystander = true` iff any agent at `locationId` is **NOT** in `innerCircleAgentIds` AND **NOT** `concealment.IsConcealed(agent)`.
   - Result: in a Private room with Becky + Dean + Sam (or Becky + Dean + Ken-participant / Ken-known-watcher), `visibleBystander` is `false` (no false `exposure:hard-ceiling`!), while an uninvolved outsider (guest OR uninvolved 3rd man!) sets `visibleBystander = true`!
3. **`StoryletSelector.ContactAudienceRoles` (`StoryletSelector.cs:3355-3395`):**
   - Excludes ALL agents in `innerCircleAgentIds` (so a participating/known-watcher husband is NOT treated as an outsider to hide from!).
   - Includes ALL non-concealed agents outside `innerCircleAgentIds` — mapping husband → `"husband"` and every other outsider (guests **and** uninvolved principal other men!) → `"guests"` (or `"other"` if the room graph authors `"other"` vantages for that room).

---

## 4. Single Pre-Pick `EncounterLegalityEvaluator` & Deleting `ResolveExposureSelection` (`I-46`)

Replaces the split between `StoryletSelector.ApplyExposureRequirement` (`RouteExposureBlockedActs = true`) and post-pick
`DramaStepOrchestrator.ResolveExposureSelection` (`DramaStepOrchestrator.cs:7498-7577`):

1. **Before `AgentDirector.Decide` runs**, `EncounterLegalityEvaluator` evaluates EVERY bound candidate `(Storylet, Binding)`:
   - Hard boundaries (I-08 filter) → Cooldowns & Presence → CEL Preconditions → Phase & PostEncounter → `AdvanceMatrix` & `DisplayResponseMap` → `ExposurePolicy` & `RoomGraph.ReadFacadeForAudience` (shared zone!) → `FinishMoveSelector` & `FinishSelectionPolicy`.
2. **Pre-pick route promotion (ONCE, inside selection):**
   - Replace `ExposureRoutePlanner.IsRouteProducer`'s 6 hardcoded ID prefixes (`ExposureRoutePlanner.cs:36-42`) with authored tag `content:route`.
   - If an act candidate fails **only** `ExposurePolicy` / `ReadFacadeForAudience` / `FrameFloorFailure` AND `frame?.RouteCompletedAtStep is null`:
     - Project the **entire active inner-circle participant set** (`StateCelView.WithAgentsAt(allActiveParticipants, dest)`) to each eligible `content:route` producer's destination and run `ExposurePolicy.Evaluate` there!
     - If `>= 1` route producer satisfies the act's exposure requirement for ALL participants: mark the act ineligible with `exposure:needs-route(<producerId>)` and annotate the route producer `ServesRouteForBlockedAct = true` so `AgentDirector` can propose it directly (or `ApplyPrivateRouteReservation` / `ApplyPlanNeededReservation` can reserve it when no legal act remains).
     - If `0` route producers satisfy it: mark the act ineligible with its exact exposure/cover failure.
3. **Delete `DramaStepOrchestrator.ResolveExposureSelection`, `EvaluateExposureGate`, `PlanExposureRoute`, `ProjectPairTo`, `SelectionRequest.RouteExposureBlockedActs`, and dead `EncounterManager.Check` (`EncounterManager.cs:71-85`).**
4. **Result:** `AgentDirector` only ever sees legal beats and legal routes; the manager's pick is committed directly with ZERO post-pick substitution and ZERO bypass of `TurnScheduler`!

---

## 5. Minimal Reproduction Test Spec (Phase 1)

- **`RoomGraphTests.ReadFacadeForAudience_SplitZonesReturnNull_AndSharedZoneReturnsSharedZone`**:
  1. `splitRoom` (`zone-a` hides husband only, `zone-b` hides guests only) → `Assert.Null(ReadFacadeForAudience(splitRoom, ["husband", "guests"], WarmUpFamily))` (fails today: returns `zone-b`!).
  2. `sharedRoom` (`zone-a`, `zone-b`, PLUS `zone-c` hiding both) → `Assert.Equal("zone-c", ReadFacadeForAudience(sharedRoom, ["husband", "guests"], WarmUpFamily)?.ZoneId)` (fails today: returns `zone-b`!).
  3. `sharedRoom` with `MaxCoveredParticipants = 2` and `coveredParticipantCount = 3` (wife + 2 men) → `Assert.Null(...)`; with `MaxCoveredParticipants = 3` → returns `zone-c`!
