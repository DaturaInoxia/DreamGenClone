# D-527 Phase 0A — RED proof results (2026-12-21)

**Scope:** tests only. No runtime/content/DB/app changes. Authorized by the operator for Phase 0A.

**Combined proof filter:** `RoleBinderRealGuidTests | RoomGraphMultiVantageTests | AgentDirectorMultiManTests |
EncounterAxesDerivationTests | EncounterIdentityGapTests` → **15 failed / 6 passed / 21 total**. Those failures are the
targeted Phase 0A RED evidence; they are not claimed as a green suite and Phase 0B fixes require separate approval.

## Conclusion

The proof suite is **RED against the current tree**, which is the intended Phase 0A result: the documented binding,
shared-cover, multi-man proposal-identity, and architecture-surface defects are reproducible. Phase 0B fixes are not
authorized by this document.

## Tests added

- `RoleBinderRealGuidTests.cs` — six real Party GUID cases (Dean alone, Sam alone, two-man order, dyad pressure, no-dyad
  pressure, distinct slots).
- `RoomGraphMultiVantageTests.cs` — split zones, shared zone authored after split zones, one clear second vantage,
  missing second-vantage sightline, required cover capacity.
- `AgentDirectorMultiManTests.cs` — `other2` goal, Sam-bound initiator attribution, `other2` initiation survives.
- `EncounterAxesDerivationTests.cs` — executable arithmetic enumeration of 288 raw axis cells: 156 structurally
  impossible, 132 reachable. It passes but does **not** prove the production `EncounterAxes` type (not yet built);
  that replacement test is a Phase 1/2 responsibility.
- `EncounterIdentityGapTests.cs` — C4 durable-id/reader/successor-frame contract against the old scene model
  (4 RED / 1 control pass; the initial invalid draft inferred a nonexistent `step` field and was replaced).

## Observed RED results

### Binding / identity

`dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~RoleBinderRealGuidTests"`

- **3 passed, 3 failed**. The two-man permutations fail with `other = Sam (28d673b0...)` where the concrete scenario
  cast order requires `other = Dean (a9e0782a...)`. Sam's GUID sorts before Dean's.
- Sam-only binds Sam (the ordinary no-competition case is already correct); the failure is competition binding/slot
  identity.
- The no-dyad case also fails, which confirms the fix must not rely on dyad data being present.

**Interpretation:** the existing `TrySelect` agent sort + `RoleBinder` supplied-order + ranking path remains unsafe for
multiple concrete men. Removing a sort without passing explicit scenario cast identity is not a proven fix.

### Shared cover / all-vantage semantics

`dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~RoomGraphMultiVantageTests"`

- **0 passed, 5 failed**.
  - Split zones incorrectly pass cover (`husband-only` returned).
  - A shared zone authored after split zones still returns `husband-only`.
  - A second clear husband vantage is ignored rather than disqualifying the zone.
  - A missing second-vantage sightline is silently treated as usable cover.
  - `CoverZone` has no `MaxCoveredParticipants` member.

**Interpretation:** implement one shared zone over all visible roles and all their authored vantages, with explicit
required capacity. This is not a valid-by-prose case; it is a pre-pick legality failure.

### Multi-man proposal identity

`dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~AgentDirectorMultiManTests"`

- **2 passed, 3 failed** for `AgentDirectorMultiManTests` alone (plus `EncounterAxesDerivationTests` passes in the
  combined filter).
  - `AgentGoals.ForRole("other2")` returns `his-agenda`, not `pursue-sex`.
  - An `other=Sam` candidate is filed to Dean because `AgentDirector.Decide` resolves by role, not the bound agent.
  - **New per-viewer debt proof:** a single `DisplayResponse` for the turn suppresses both Sam and Dean. The target
    contract is per-viewer: Sam's owed overture must not block Dean's proposal.
  - The `other2` initiation case currently passes in this minimal fixture; it stays as a regression guard because the
    separate live probe of a Party-cast `other2`-initiated candidate was dropped. The `AgentDirector` fix must
    preserve both paths.

### Retry deadlock (existing test, not modified)

`dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaRetryTests.RetryStep_DrawsNewValues_AndKeepsBothAttempts"`

- **Timed out after 45 seconds without completing**. `[code]` `RetryStepCoreAsync` re-enters public `PlayStepAsync`
  while holding the non-reentrant per-session gate (I-41). The orphaned testhost was stopped; no runtime fix was made.

### Encounter identity (Gate C4 anti-proof of the old model)

`dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~EncounterIdentityGapTests"`

- **4 failed, 1 passed**. (`Control_A_WorldBeat_DoesNotMutateAnOpenScene` is the pass.)
  - `scene-open` has no durable string `encounter` id, so disjoint opens cannot carry distinct `EncounterId`s.
  - The join path has no `EncounterFrame` successor fact carrying the same durable id.
  - Two opens at one step cannot be proved distinct by durable id.
  - Frame facts can share scene `1` while the reader is keyed only by scene/legacy numeric encounter.
- This is **not a test that the new registry exists**; it is the executable evidence of the old model's missing
  contract. The future `ActiveEncounterRegistry`/`encounter-frame` v2 must replace these with positive production-path
  C4 tests; do not infer `enc:<step>:<scene>` from absent fields.

### Awareness / re-baseline findings

- `PartyRoomGraphContentTests.EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes` was **already stale before this
  phase**: the source now has 13 rooms, not 12. Its expected totals were updated to the measured references
  **13 rooms / 43 cover / 50 vantages / 70 sightlines**, and the test was renamed to
  `EveryPartyRoom_Validates`. This was a test-data correction, not an engine change.
- `ReplayRegressionTests.Replay_LegacyStep15_ReproducesTheRecordedStateHash` is **pre-existing red** on this tree
  (expected `5560b9ed...`, actual `b1577e...` at `ReplayRegressionTests.cs:32`). `ReplayTests.ThreeStepJournal_ReplaysToTheRecordedHeadHash`
  (the same file's ordinary forward replay) passes. This legacy failure is not D-527 fix evidence; it must be
  classified separately before/within Phase 0B.
- `EncounterAxesDerivationTests` passes. Its purpose is to lock the C3 arithmetic independently of implementation
  prose, including the explicit public/private/exposure/husband-position exclusions.

## Not yet proven (do not silently treat as done)

1. **Encounter identity C4:** `EncounterIdentityGapTests` now proves the old model fails 4 of 5 required contract
   assertions (plus a world-beat control). The future `ActiveEncounterRegistry` must add positive production-path
   tests for concurrent disjoint encounters, world beats, join/partial leave, same-step opens, and scene-number reader
   isolation; the format `enc:<step>:<scene>` remains a candidate until those prove deterministically distinct.
2. **`ExtractionClaimGate` / role placeholders (`DRAMA-EXT-002/003`):** the target write gate does not exist yet; a
   distinct-agent/placeholder contract test belongs with its Phase 5 implementation.
3. **Production all-vantage semantics against real `party.json` (MEASURED, consequence for Phase 6):** a
   read-only audit of roles→every cover zone found that **only `kitchen.counter` currently clears the ruled
   all-vantage semantics** for husband+guests across all authored vantages. `living-room.couch-back-hearth` has
   husband `blocked` and guest `partial` from two vantages, but guest vantage `living-room.couch-window` has **no
   sightline** to it, so it is unproven and cannot legalize cover. `game-room.couch` has husband `card-chair clear`
   (even though `pool-side` is partial); `game-room.bar` has husband `card-chair` missing a sightline. Under the
   operator's **unproven = no cover** rule, these zones cannot be used by facade acts until the room graph is
   authored; they must not be repaired by treating missing entries as `blocked`. This is a content-ownership
   consequence for Phase 6, not a silent runtime routing default. The old plan text saying all three rooms already
   have equivalent shared coverage is superseded.
4. **DQ-7v1 schema gate:** `DramaSessions` currently has no `EngineSchemaVersion` column (DDL inspection).
   `DramaSessionRecord` has no schema-version property and `PlayStepAsync` has no `DRAMA-MIG-001` gate. This is a
   missing implementation surface. The RED test must be added with the Phase 0B schema change, otherwise a
   compile-failure-as-test would leave the suite red (forbidden by the repo rule that the final tree must be green).
5. **Policy content reachability:** the 132 property is mathematical; actual policy rows and exhibit content still
   have to be authored/validated in Phase 2. `Public+Exposed` with zero legitimate exhibitionist sex acts must be
   reported as no-content, never as proof of active exhibitionism.
6. **Husband-participant policy:** DQ-13b is ruled as active `Public+Covered+Husband=Participant` (budget 2), but
   the policy row does not exist yet. Do not silently revert to a forced-Private route.
7. **Real Party facade rooms after the strict all-vantage ruling:** this is an **authorization consequence**, not a
   coding detail. The currently authored living-room/game-room facade zones may no longer be cover-legal until their
   missing sightline rows are explicitly authored. The system must not substitute another room or silent cover.

## Decision discrepancies corrected in planning (not engine code)

- The old handoff/master text briefly retained "D-209 open" and "existing-man join consent" after the operator's
  rulings; the authoritative answer key is now DQ-1..DQ-13 + D-209 and join = wife + joining man only.
- D-442 is **not** part of this phase; its own separate discovery decisions remain open.

## Next gate

Phase 0B requires a separate explicit **go**. Safe, independently shippable candidates are: retry gate re-entry,
journal JSON diagnostics, explicit cast-order authority, shared all-vantage cover, `AgentGoals`/`AgentDirector`
identity, and the schema-version migration. Replay/fallback baseline findings must be reported separately; they may
not be hidden inside the architecture rewrite.
