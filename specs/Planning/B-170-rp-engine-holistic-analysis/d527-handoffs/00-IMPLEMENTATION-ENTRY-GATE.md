# D-527 Implementation Entry Gate & Review 2 Delta

**Status:** REVIEW DELTA. This is not an implementation authorization and does not replace the master plan or the
eight specialist handoffs. It records the corrections required before any runtime phase can be called ready.

**Reviewed:** `development` at `70aa9358` (`Review 2 Plan ready`). This file contains no runtime authorization.

**Phase 0A executed 2026-12-21.** The operator authorized the RED-only proof pass after DQ-1..DQ-13 + D-209 were
ruled. Combined result: **15 failed / 6 passed / 21 total** across binding, cover, proposal identity, axes and
identity-gap proofs; retry-step **timed out** (gate deadlock). Real `party.json` baseline: 13 rooms / 43 cover / 50
vantages / 70 sightlines; strict all-vantage audit leaves only `kitchen.counter` currently cover-legal for
husband+guests. Those results and the unresolved proof surfaces are recorded in
[00-PHASE-0A-RESULTS.md](00-PHASE-0A-RESULTS.md). **No runtime/content/DB/app changes were made; Phase 0B still
requires a separate explicit go.**

## 1. Verdict

Review 2 is a strong architecture draft and is **accepted as the working design baseline**, subject to the corrections
and proof gates below. It is **not** implementation-ready. The next work is not more architecture prose: it is proving
the remaining runtime claims, resolving the decision queue, and then approving a narrow first implementation slice.

## 2. Corrections to Review 2 / cross-reference corrections

### C1. `ActBudgetPolicyPacket` has no `ActBudget` cap

- `[code]` `PayloadSchemaValidator.ValidateActBudgetPolicyPacket` (`PayloadSchemaValidator.cs:2169-2185`) does NOT
  read `ActBudget`. The conflicting caps are:
  - `ValidateActBudgetPolicy` (`PayloadSchemaValidator.cs:2148-2149`): `0..8`;
  - `ValidateActSituation` (`PayloadSchemaValidator.cs:2228-2229`): `0..6`.
- **Required plan correction:** every reference to a packet-level `0..6` cap is wrong. The target single owner is
  `ValidateEncounterPolicy` with one configured ceiling; until then, do not change either validator.

### C2. Real-GUID binding defect: preserve the proof, correct the mechanism

- `[code]` `StoryletSelector.TrySelect` does sort its local `agents` by `AgentId` at
  `StoryletSelector.cs:1334`, but the pool binding path in `RoleBinder.Enumerate` builds `poolMen` from the **input
  list's order** (`RoleBinder.cs:33-46`), and `StoryletSelector` also sorts initiator candidates by strength/id
  (`StoryletSelector.cs:5900`) and ranks pool bindings by presence/dyad (`RankPoolBindings`, `:6237`). The old
  handoff's "TrySelect sorts then RoleBinder asserts cast order" explanation is incomplete, even if the observed
  Sam/Dean inversion is valid.
- **Required before fixing:** a production-path test with real Party GUIDs through `StoryletSelector`, asserting:
  1. Dean alone co-located binds `other` to Dean;
  2. Dean and Sam co-located bind `other = Dean`, `other2 = Sam`;
  3. a Sam-only scene binds Sam (not cast index 1);
  4. pool ranking never reorders a slot based on dyad strength into a different man;
  5. a no-dyad-state fixture binding still follows scenario cast order (so `RankPoolBindings` cannot turn a tie into
     different men by accidental ordering;
  6. a two-other competition binding preserves slot semantics independently of dyad values.

  **Observed current code at `StoryletSelector.cs:6237`:** `RankPoolBindings` builds `results` from `RoleBinder`
  then sorts by the lex tuple `(present in anchor room, dyad strength)` per pool slot. This is a separate ordering stage
  from `RoleBinder`, which is why the C2 fix must reassert `(other, other2)` identity after both candidate enumeration
  and ranking, not just after the `TrySelect` sort.
- **Single-owner target:** `EncounterBinder` must receive explicit, ordered scenario cast identity and must not depend
  on caller list order. Deleting one sort is not sufficient.

### C3. Policy coverage arithmetic and no-content distinction

The latest handoff 01 now correctly partitions 156 structural impossibilities. Keep the arithmetic explicit:

- `Public + None`: 48 tuples;
- `Private + Covered`: 48;
- `Private + Exposed`: 48;
- `Private + None + Husband=Outsider`: 12;
- `288 - 156 = 132` structurally reachable cells (`36 Private + 48 Public/Covered + 48 Public/Exposed`).

**Do not describe `Private + Covered` and `Private + Exposed` as independently double-counting one generic
`Exposure != None` rule in another place.** The two sets are disjoint, but the engine invariant is simply
`Private => Exposure None`.

The C3 requirement remains:

- Separate **policy coverage** from **content/all-act reachability**. `Public + Exposed` has one authored policy
  but ZERO eligible exhibitionist sex acts today (per handoff 01 §3), so it is a policy-covered, no-content state,
  not proof of working exhibitionism.
- Validate the exact count with an executable domain-level enumeration test over the `EncounterAxes` constructor,
  not just arithmetic in markdown.

### C4. Encounter identity needs one more proof

The chosen durable key `enc:<openedAtStep>:<sceneNumber>` is only a candidate. The following must be tested before
Phase 2 approval:

1. Two concurrent encounters with disjoint participants resolve independently.
2. A world/husband beat while an encounter is open does not mutate or close it.
3. A join appends to the same encounter; a partial leave appends a successor only if policy permits.
4. A second encounter opening on the SAME step is either impossible explicitly or receives a distinct
   deterministic id (`DRAMA-CFG-003`).
5. `scene-open`/frame/facts readers cannot collide on scene number alone.

### C5. Phase 0 must be split

Phase 0 has become too broad to be a single approval unit. Split it:

- **Phase 0A — Governance/proof only (no runtime):** record DQ-1..DQ-13; commit the reproduction tests for C1/C2
  bindings, shared-zone cover, and `other2` proposal/goal identity; classify the preliminary scanner hits with
  precise rules; require them to be RED before any fix;
- **Phase 0B — Independently safe defect fixes:** retry deadlock, strict journal JSON diagnostics, explicit
  cast-order authority in the existing binder, shared-zone cover, `AgentGoals`/`AgentDirector` identity. Each ships
  separately with its target test and docs;
- **Phase 0C — Fallback guard signal cleanup:** Bucket 1/2 fixes and scanner false-positive refinement. Do NOT
  merge this with the architecture migration unless it is the same small root cause.

Phase 1 then begins the validated participant/identity foundation after the current safe fixes have landed.

### C6. The no-fallback guard is not a design scoring rubric

- `[code]` The 190-hit scan includes real behavior defaults and syntactic false positives. Fix the scanner only where
  the rule is demonstrably wrong; do not convert a large architecture rewrite into an attempt to make 190 warnings
  disappear without behavior evidence.
- `EncounterFrame` bool→decimal (`FactArgs`) and dictionary counters are not substitutions of configured values.
  `DirectorPanelView` historical-row reads need an explicit documented compatibility owner, not a blanket
  "UI is exempt" rule. See `d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md`.

## 3. Proofs that block implementation approval

These run before Phase 0B or Phase 1 as shown; all are targeted tests, never the full suite.

| Proof | Names | Required result |
|---|---|---|
| Real-GUID binding through the production selector, not only `RoleBinder` | `RoleBinderRealGuidTests` / `EncounterBinderTests` | Failing on the old code as documented; passing after the one binding-order fix, including RankPoolBindings and Sam-only. |
| Shared-cover zone B1/B2 and participant capacity | `RoomGraphTests` / `FacadeCoverCapacityTests` | Split zones return null; shared zone wins even if authored after split zones; capacity rejects a third person when authored as 2. |
| Policy structural invariants and content/reachability split | `EncounterAxesDerivationTests` | Executable enumeration yields exactly 156 impossible and 132 reachable tuples independently of the prose count; `Public + Exposed` reports zero eligible Open-contact acts as a no-content state. |
| Two other-man proposal identity and display debt | `AgentDirectorMultiManTests` | Sam-bound candidate files to Sam, `other2` gets the same goal, display debt is per man, no silent drop. |
| Engine-bound extraction identity | `ExtractionClaimGateTests` (once implemented) | Role placeholders and self-duplicate agent ids are rejected with named codes; step survives. |
| Retry deadlock | `DramaRetryTests` | Fails/hangs before fix; completes within timeout and exactly one gate entry after. |
| Replay identity for D-514 and schema gate | `ReplayRegressionTests` / `DramaReplayerTests` / `DramaPersistenceTests` | Old v1 snapshots/deltas serialize byte-identically; v1 play fails `DRAMA-MIG-001`; replay/inspection stays available. |

## 4. Evidence still required (all tiny, no full DB)

Use `evidence-d527/generator/`:

- `operator-scenario-structure.sql` / `active-scenario-cast.sql` / `active-scenario-pairs.sql` for the exact operator
  `ScenarioSetup` v25 structure before the v26 migration plan.
- `active-arc-recognizers.sql` for DQ-11.
- Only the specific thresholds/dimensions used by the selected behavior/config migration, not all state snapshots.

D-2 is now recorded: `[journal: evidence-d527/active-arc-recognizers.json]` the three active ArcRecognizer entries
(`arc.affair`, `arc.discovery`, `arc.sanctioned`) are `ContentPack` v1.6.27, not operator edits. **DQ-11 is RULED
Restore (DECISIONS.md D-527):** those active rows are restored as the authority for descriptive history/endings; they
are not deleted as orphans, and recognition never becomes selection input. D-209 cooldowns remain a separate open
sub-decision.

If an operator key is not needed before a phase that does not mutate the operator row, it may remain deferred;
identify the phase it blocks.

## 5. Entry criteria for Phase 1 runtime work

1. **Satisfied for product decisions (2026-12-21):** DQ-1..DQ-13 and D-209 are ruled and recorded in
   `DECISIONS.md`; the single answer key is the top of `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` §6. This does not
   authorize code by itself. The remaining gate is the operator's explicit **Phase 0A go**, followed by the proofs
   below. Key non-default rulings: DQ-4 join = wife + joining man only (no existing-man vote); DQ-9a global
   male–male sexual-touch boundary with necessary non-sexual positional contact allowed; DQ-10a Private = no visible
   outsider; DQ-11 ArcRecognizer Restore; DQ-12 D-514 in / D-442 separate.
2. Phase 0A tests exist and fail on the current behavior where appropriate.
3. Phase 0B safe defects are either complete and green, or explicitly re-scoped with operator approval.
4. The target `EncounterPolicy` coverage matrix is corrected per C3, with static coverage and no-content behavior
   separated, and the `EncounterAxesDerivationTests` executable enumeration proves `156` impossible / `132`
   reachable tuples plus zero eligible Open-contact exhibition acts today.
5. `EncounterId` has passed the four proof cases in C4.
6. The initial `EngineSchemaVersion = 2` gate and old-session policy are implemented or ready to ship before any
   multi-participant mutation.
7. The migration/cutover order does not seed `drama-core@2.0.0`, mutate operator rows, or make v2 sessions before the
   runtime and editors are ready.

Until these are done, the answer to "what needs to be done?" is: **finish the evidence/decision gate, not implement
D-527.**