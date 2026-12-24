# D-527 Specialist Handoff 02 — Dynamic Binding, Cardinality Bounds & `other2` Identity

**Status:** Phase 4 existing-schema compatibility slice implemented (2026-12-21); the broader participant-spec redesign remains proposed.
**Addresses:** Findings A (`I-527-A` / `I-39`), C (`I-527-C` / `I-42`), Challenge #4 (bounded cardinality without
N!/Cartesian explosion), and `I-527-E` / `I-52` (pre-binding gates & 1-evaluation-per-storylet).

---

## 1. Executed Live Reproductions (`[code]` verified against compiled `DreamGenClone.Domain.dll`, 2026-12-21)

Real Party ScenarioSetup GUIDs (`content/drama/ScenarioSetup/a3f6e87d-a6b0-4161-9888-efec7db35039.md`):
- Becky (`wife`): `4a3e7417-119a-4a86-a1b0-2284f9032d0b`
- Dean (`other`, **cast order 1**): `a9e0782a-137e-4016-8e9c-d99fdc16a94e`
- Ken (`husband`): `e5043e83-e414-4ced-9f79-239623df0ab3`
- Sam (`other`, **cast order 2**): `28d673b0-88ce-4932-a99e-65c5b4957412` (`"28d6..." < "a9e0..."`!)

### Defect A — Binding order inversion (`I-527-A` / `I-39`)
- **Code path (mechanism corrected in the Review 2 delta):** `StoryletSelector.TrySelect` does sort its local `agents` by ordinal `AgentId` (`:1334`), but the binding path also feeds that or other ranked/ordered lists into `ChooseBinding` (`StoryletSelector.cs:6092-6131` and `RankPoolBindings`, `:6237`), and `RoleBinder.Enumerate` (`RoleBinder.cs:33-46`) builds `poolMen` from the supplied input order without asserting scenario cast order. The defect is not just "one sort in TrySelect"; the fix must give the dynamic binder explicit ordered scenario cast identity. See `00-IMPLEMENTATION-ENTRY-GATE.md` C2.
- **Executed runtime result (read-only probe against `DreamGenClone.Domain.dll`):**
  - **A1:** Cast `[Becky, Dean (1st, living-room w/ Becky), Ken, Sam (2nd, kitchen)]` + `test.one-other` (`present(wife) and present(other) and together(wife, other)`):
    - Returned **`NULL (INELIGIBLE!)`**, `failed: preconditions, presence:wife`, `report.Bindings: other=28d673b0-... (Sam!), wife=4a3e...`. Dean (slot 1, co-located!) was skipped because Sam's GUID sorted first!
  - **A2:** Same cast with both in `living-room` + `test.two-other` (`roles: wife, other, other2`):
    - Bound `other = 28d673b0-... (SAM — INVERTED!)`, `other2 = a9e0782a-... (DEAN — INVERTED!)`.
- **Why `MultiOtherMenCompleteTests.LevelProofB` missed it `[code: MultiOtherMenCompleteTests.cs:30-31]`:** it used synthetic string IDs `"dean"` and `"sam"` where `"dean" < "sam"` alphabetically!

### Defect C — `other2` goal & `AgentDirector` proposal attribution (`I-527-C` / `I-42`)
- **Code path:** `AgentGoals.ForRole` (`AgentPolicy.cs:21-27`) switches only on exact `DramaRoleNames.Other` (`"other"`), falling through to `HisAgenda` for `"other2"`. `AgentDirector.Decide` (`AgentDirector.cs:175`) resolves proposal owner via `agents.Values.FirstOrDefault(a => a.Role == initiatorRole)`, ignoring `candidate.Bindings[initiatorRole]`.
- **Executed runtime result (read-only probe against `DreamGenClone.Domain.dll`):**
  - **C0:** `AgentGoals.ForRole("other") = pursue-sex (target=wife)`; `AgentGoals.ForRole("other2") = his-agenda (target=null)`!
  - **C1:** Sam-bound `'other'` candidate (`Bindings["other"] = SamId`) with `agents = [Becky, Dean, Ken, Sam]` → `AgentDirector.Decide` filed proposal to **`AgentId = a9e0782a-... (DEAN — WRONG AGENT!)`**.
  - **C2:** `'other2'`-initiated candidate on Party cast (both men `role = "other"`) → **`Proposals.Count = 0` (DROPPED SILENTLY!)**.
  - **C3:** Sam with explicit `role = "other2"` vs Dean with `role = "other"` (identical dimensions & `agenda:pursue`) → Dean utility **`0.765`** (`pursue-sex`) vs Sam utility **`0.180`** (`his-agenda`) — a 4.25× distortion!

---

## 2. Bounded Dynamic `EncounterBinder` Architecture (Challenge #4)

### Storylet payload contract (`Storylet.ParticipantSpec`, required)

```json
{
  "otherMen": {
    "mode": "None | Exact | AtLeast | AllCurrent",
    "min": 1,
    "max": 1,
    "scope": "AnyEligiblePool | CurrentEncounterOnly | OutsideCurrentEncounter",
    "symmetricSlots": false,
    "requiresJoinConsent": false
  },
  "husband": "Optional | RequiredAbsent | RequiredOutsider | RequiredKnownWatcher | RequiredParticipant | RequiredPresent",
  "allowInSharedEncounter": true,
  "budgetCost": 1
}
```

### Cheap-filter-first binding pipeline (NO N! / Cartesian explosion)

For each `StoryletEntry`, `EncounterBinder.Enumerate` executes in strict ascending cost order:

1. **Cast & pool pre-filter (`O(N)`, where `N <= MaxOtherMen <= 9`):**
   - Collect pool agents (`DramaRoles.IsOtherMan(a.Role)`), sorted deterministically by ordinal `AgentId`.
   - Apply `scope` **immediately** before generating any tuple:
     - `CurrentEncounterOnly`: intersect with `activeEncounter.Participants.ActiveOtherManIds` (typically 1–3 agents).
     - `OutsideCurrentEncounter`: subtract all agents `Active` in any open encounter.
     - `AnyEligiblePool`: keep agents with `LocationId != null` (present on stage).
   - **Location / co-location pre-filter:** when the storylet requires `wife` + `other*` without declared movement/relocation, intersect pool candidates with agents co-located with `wife` (typically 0–3 agents!).
   - **Initiator intention pre-filter:** if `initiator.Role` is an other-man slot, require `intentions.TryGetStrength(agentId, storylet.Id, out _)` BEFORE tuple expansion!
   - **Per-slot eligibility CEL:** evaluate each single-role eligibility expression once per agent.
   - If surviving pool count `< spec.otherMen.min`: **short-circuit immediately** with `role:<firstMissingSlot>` (0 tuples generated!).

2. **Tuple generation with concrete upper bounds:**

| Mode | Tuple Rule | Worst-Case Count at `k` Surviving Men (`k <= 9`, typical room `k <= 3`) |
|---|---|---|
| `None` | 1 binding (non-pool roles only) | `1` |
| `Exact(1)` | Each surviving man fills `other` | `k` (max 9; typical 1–3) |
| `Exact(2)`, `symmetricSlots: true` | Canonical pairs `(A, B)` with `Ordinal(A) < Ordinal(B)` | `k*(k-1)/2` (typical `k=2 → 1`, `k=3 → 3`; max at `k=9 → 36`) |
| `Exact(2)`, `symmetricSlots: false` | Ordered distinct pairs `(A, B)` with `A != B` (e.g., `compete.chooses`: `other=winner, other2=loser`) | `k*(k-1)` (typical `k=2 → 2`, `k=3 → 6`; max at `k=9 → 72`) |
| `AtLeast(m)` / `AllCurrent` | **Exactly ONE** binding containing ALL surviving active encounter men (if count in `[min..max]`), ordered deterministically by ordinal `AgentId` into `other`, `other2`, ... + `BoundOtherManIds[]`! | `0` or `1`! |

- **Hard validator rule (`PayloadSchemaValidator`):** `Exact(k)` with `k > 2` is **rejected** by schema validation (`DRAMA-CFG-002`); 3+ man storylets MUST use `AllCurrent` or `AtLeast(m)` (which produce at most `1` binding!), **making N! permutation explosion structurally impossible by schema!**

3. **Post-binding evaluation order (fixing `I-52`):**
   - `StoryletSelector.Evaluate` emits **one `Evaluation` per `(StoryletEntry, BindingKey)`** (where `BindingKey` is canonical ordinal `role=agentId,...`).
   - `LadderGate`, `OpeningGate`, `AdvanceMatrix`, `ExposurePolicy`, `ApplyFacadeCover`, and `FinishMoveSelector`/`FinishSelectionPolicy` ALL run **AFTER** binding, receiving the candidate's concrete `BoundOtherManIds` and matched `ActiveEncounter`!
   - **No valid binding:** returns a single diagnostic `EligibilityCandidate` (`Eligible: false`, `Failed: ["role:<slot>"]`, `Bindings: {}`) so the `EligibilityReport` remains complete for the Director panel without fabricating a binding or falling back to cast index 0!

4. **Deterministic tie-breaking & `AgentDirector` attribution (`I-527-C` fix):**
   - `AgentDirector.Decide` resolves the owning agent strictly from `candidate.Bindings[initiatorRole]` (throwing `DRAMA-CFG-002` if a drawable agent-initiated candidate lacks its bound initiator — never `FirstOrDefault(a => a.Role == initiatorRole)`!).
   - `AgentGoals.ForRole(role)` checks `DramaRoles.IsOtherMan(role) => PursueSex` (covering `other`, `other2`, `other3`, ...).
   - `DramaStepOrchestrator.AgentDirectedSelectionCore` removes the legacy `bindings[initiator] = agents.FirstOrDefault(...)` overwrite (`DramaStepOrchestrator.cs:7855-7865`) and raw `approachCandidates` injection (`:7831-7845`).
   - `[code]` The shared `DramaStepPlanner.Direct` must also preserve the selector's bindings: its prior cast-role
     overwrite has been removed. The real-GUID planner regression and director/headless filter pass 21/21; dynamic
     binding and production-path acceptance remain open.

---

## 3. Minimal Reproduction Test Specs (Phase 0A RED proofs → Phase 0B & Phase 4 GREEN)

1. **`RoleBinderRealGuidTests` (Phase 0A RED → Phase 0B GREEN; all 6 mandatory C2 cases from `00-IMPLEMENTATION-ENTRY-GATE.md`):**
   Using real Party GUIDs (`Dean = "a9e0782a-..."` cast 1, `Sam = "28d673b0-..."` cast 2) through **`StoryletSelector.TrySelect`** (production path, including `ChooseBinding` + `RankPoolBindings` `:6237-6315`):
   1. Dean alone co-located with Becky (Sam elsewhere) binds `other = Dean` (eligible, not null).
   2. Dean and Sam both co-located bind `other = Dean`, `other2 = Sam` (never inverted by GUID sort).
   3. Sam-only room (Dean elsewhere) binds `other = Sam` (not cast index 0).
   4. `RankPoolBindings` never reorders a slot based on dyad strength into the wrong man when scenario/slot identity is specified.
   5. A no-dyad-state tie fixture preserves explicit ordered scenario cast identity (no accidental ordering flip).
   6. A two-other competition beat (`compete.chooses`) preserves slot semantics independently of dyad values.
   *(Code note `[code: StoryletSelector.cs:6237-6315]`: in current code `RoleBinder.Enumerate` returns 1 positional result so `RankPoolBindings` returns early; once multi-candidate enumeration is enabled, `RankPoolBindings` activates and must be owned/replaced by per-`(Storylet, Binding)` evaluation in `EncounterBinder` — deleting only the `:1334` sort is insufficient!)*
2. **`EncounterBinderTests.DynamicPool_BindsSamAlone_BothOrderedCompetitionPairs_AndSymmetricGroupDedupe`** (Phase 4): asserts with real Party GUIDs + a 3rd man GUID: (a) Sam-only room binds Sam on `display.kneel` / `act.touch.clothed` / `om.flirt`; (b) `compete.chooses` emits BOTH `(Dean, Sam)` and `(Sam, Dean)`; (c) symmetric 2-man group beat with 3 men emits exactly `3` canonical bindings (`C(3,2)`); (d) `AllCurrent` emits `1` binding; (e) `Exact(3)` fails `PayloadSchemaValidator` with `DRAMA-CFG-002`.
3. **`AgentDirectorMultiManTests.SamBoundProposal_IsFiledToSam_WithPursueSexGoal_EqualToDean`** (Phase 0A RED → Phase 0B GREEN for `I-527-C`): with identical dimensions for Dean & Sam, asserts Sam-bound `other` candidate files proposal to `SamId`, `other2`-initiated candidate is NOT dropped on Party `role:"other"` cast, Sam with `role:"other2"` gets `PursueSex` and identical utility (`0.765 == 0.765`) to Dean, and display debt stays per man (Phase 3)!

## 4. Phase 4 — compatibility on the current Storylet schema

The operator-approved Phase 4 slice uses the existing `roles`, `groupScene`, and `groupParticipants` fields; it does not
add `ParticipantSpec` or rewrite content. `[code]` `EncounterBinder.Project` maps no other-man role to `None`, one
other-man slot to `Exact1`, two slots to ordered `Exact2`, and a declared group with other-man slots to `AllCurrent`.
Exact1 candidates and both positions of each Exact2 tuple are traversed in scenario-cast order; Exact2 emits ordered
distinct pairs (`N * (N - 1)`, at most 72 with the authored 1–9 cast bound), not factorial permutations. Three or more
non-group other-man slots fail `DRAMA-CFG-002`. `AllCurrent` seeds only concrete
`EncounterParticipantSet.ActiveOtherManIds`; its set must exactly fit the declared other-man slots, so pre-join,
finished, departed, and otherwise inactive men cannot fill a gap. If no active set exists or cardinality differs, the
group binding is ineligible instead of substituting another cast member.

`StoryletSelector.ChooseBinding` supplies the open encounter's participant set to `EncounterBinder`. Couple/world
storylets with no other-man slots continue through `RoleBinder` unchanged. Evidence: `EncounterBinderTests`,
`RoleBinderRealGuidTests`, and `StoryletSelectorTests.Select_NoOtherManSlots_PreservesCoupleAndWorldStorylets` passed
**19/19**; `PackValidityTests` passed **9/9**, confirming the unchanged pack still validates. The requested combined
filter returned **46 passed / 5 failed**; the five failures are the existing
`Select_InterestExpressionIsEvaluatedPerCandidateUnderItsBindings` (four cases) and
`Select_InterestExpressionBelowZeroIsClampedToZero`, which currently fail in the strict `AdvanceResponse.BandOf` path
because their synthetic ladder entries have no `intimacy-step` code. No content, DB, application, or harness change was made.
