# D-527 Specialist Handoff 01 — Encounter Identity, Participant Set, Frame v2 & Complete Policy Coverage

**Status:** D-527 policy-resolution slice implemented and targeted-tested (2026-12-21); the remaining handoff is
PROPOSED (second-pass red-team handoff; no implementation authorised without operator rulings in
[DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md §6](../DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md#6-consolidated-decision-queue-dq-1dq-13)).
**Addresses:** Second-pass Challenges #2 (durable encounter identity), #3 (exhaustive policy coverage), Finding F /
`I-527-G` (single `ActBudget` range owner), and `I-45`, `I-47`, `I-49`.

---

## 1. Durable Shared-Encounter Keying Model (Challenge #2)

### Why `enc:<sceneNumber>` alone is insufficient

In current code `[code: StoryletSelector.cs:203-236; EncounterIdentity.cs:26; DramaStepOrchestrator.cs:4764]`,
`SceneSelectionContext.For` collapses the entire night to ONE selected `(wife, other)` pair, `EncounterIdentity.Epoch`
is a single night-wide count of `scene-open` facts, and `EncounterFrame.LatestFor(facts, sceneNumber)` keys only on an
integer `sceneNumber`. That breaks when:
- two separate encounters exist concurrently (e.g., wife with Man A in one scene while another pair or paused/interrupted encounter exists, or a future multi-female cast);
- a world beat, husband beat, or concealed-watcher beat executes while an encounter is open (must resolve the open encounter WITHOUT creating a new one or resetting its location/budget);
- a 2nd/3rd man joins or leaves mid-encounter (must mutate membership on the SAME encounter without opening a second scene or resetting `ActsLanded`).

### Target 3-level identity model & single owners

| Concept | Shape | Single Owner | Mutability / Lifecycle |
|---|---|---|---|
| **`EncounterId` — candidate format remains Gate-C4 proof** | `"enc:<openedAtStep>:<sceneNumber>"` is the proposed deterministic format, **not a ruled implementation shortcut**. Phase 0A must prove the five C4 cases (concurrent disjoint, world beat, join/partial leave, same-step second open legitimately impossible or deterministically distinct, no scene-number-collision readers). If it fails, replace the format before Phase 2; do not patch around it downstream. | `SceneLifecyclePass` (after C4 proof) | Immutable for the lifetime; avoids a second source of identity and never falls back to `Guid.NewGuid()` |
| **Global `SceneNumber`** | 1-based monotonic count of committed `scene-open` facts (`1, 2, ...`) | `SceneLifecyclePass` | Stamped on every scene-scoped fact (`intimacy-step`, `finish`, `act-in-progress`, `encounter-frame`, `encounter-joined`, `encounter-left`, `speech-mode`, `cover`). Keeps CEL `world.scene.number` and existing journal readers compatible. |
| **Night `RoundEpoch`** | Monotonic counter incremented on `scene-open` (unchanged across `scene-close`, D-223) | `ActiveEncounterRegistry` (pure read over committed facts) | Consumed ONLY by `DramaStepOrchestrator.RoundActedAgents` for the one-reaction round. Never used as encounter identity. |
| **Frame revision (`MaterialChangeSeq`)** | 0-based integer per `EncounterId` (`0` on open, `+1` per append-only successor `encounter-frame`) | `SceneLifecyclePass` | Latest `MaterialChangeSeq` (highest `StepIndex`, then highest `seq`, then append order) is the active policy/location snapshot. |

### `ActiveEncounterRegistry` — pure resolver for every beat type

`ActiveEncounterRegistry.Build(facts, agents, headStepIndex)` folds committed `scene-open`, `scene-close`,
`encounter-frame` (v2), `encounter-joined`, `encounter-left`, `finish`, `act-in-progress`, and `act-closed` into
`IReadOnlyList<ActiveEncounter>` (zero, one, or multiple simultaneously open encounters):

```text
ActiveEncounter
  EncounterId: string                  // "enc:<openedAtStep>:<sceneNumber>"
  SceneNumber: int
  OpenedAtStep: int
  Frame: EncounterFrame                // latest v2 frame (highest MaterialChangeSeq)
  Participants: EncounterParticipantSet
  ActsLanded: int                      // EncounterBudgetAccountant result across all frames of this EncounterId
  FinishedOtherManIds: IReadOnlySet<string>
  OpenActByMan: IReadOnlyDictionary<string, OpenActRecord>  // (code, what, register) per active man
```

**Deterministic beat-to-encounter resolution rules (zero first-pair / first-other fallback):**

| Beat Type | Resolution Rule | When Ambiguous / Missing |
|---|---|---|
| **In-encounter act / finish / group act** | Candidate's bound participants `(wife, boundOtherMen[])` must be a **subset of `Active`** members of **one** `ActiveEncounter` co-located at `Frame.CurrentLocationId`. | 0 matching open encounters → treated as potential **opener** (pre-scene gates apply); `>= 2` matching open encounters (overlapping participant sets!) → **forbidden invariant** (`DRAMA-CFG-003`: an agent may be `Active` in at most ONE open encounter at any step!). |
| **Mid-encounter join (`requiresJoinConsent`)** | Must target the unique `ActiveEncounter` where `wife` (or initiating active member) is `Active`, and the joiner is currently NOT `Active` in ANY open encounter. | Joiner already `Active` in another open encounter → candidate ineligible (`join:already-in-encounter`). |
| **Mid-encounter departure (`encounter-left` / move out)** | Targets the unique `ActiveEncounter` where the leaving agent is `Active`. | Remaining `Active` other men `>= 1` AND `policy.AllowPartialDepartureContinuation` → append successor frame; else close encounter (`separation`/`declared`). |
| **World beat / ambient / husband solo beat** | Does NOT own or mutate any `ActiveEncounter`. `SceneBrief` for a world beat reads ONLY the beat's own place and bound cast; open encounters remain untouched in `ActiveEncounterRegistry` (generalizing D-366/D-368 without `EncounterPrincipalsForBrief`!). | Never invents an encounter or resets an open encounter's budget/location. |
| **Hidden observer (`ObserverContext`)** | Computed separately as `[ENGINE-ONLY]`: concealed agents at `enc.Frame.CurrentLocationId` who perceive `>= 1` participant of `enc`. Never stored inside `EncounterParticipantSet`, `Company`, or `Setting`. | Unperceived by the pair (D-317/D-526); feeds `WatcherPov` and `WatcherPass` only. |
| **Concurrent separate encounters** | Disjoint `Active` participant sets (e.g., future cast with two couples or separated active scenes) hold completely independent `ActiveEncounter` entries, `EncounterFrame` chains, budgets, and finish lifecycles. | One agent cannot be `Active` in two open encounters simultaneously (enforced at open & join). |

### Mandatory `EncounterId` Proof Cases Before Phase 2 Approval (`00-IMPLEMENTATION-ENTRY-GATE.md` C4)

1. Two concurrent encounters with disjoint participant sets resolve, budget, and close independently.
2. A world or solo-husband beat executed while an encounter is open does not mutate, relocate, or close it.
3. A consented join appends a successor frame to the **same** `EncounterId`; a partial leave appends a successor frame ONLY if `policy.AllowPartialDepartureContinuation` permits and `>= 1` active other man remains (otherwise closes).
4. Opening a second encounter on the **same step** is explicitly rejected as impossible (`DRAMA-CFG-003` — a single step opens at most one encounter; no silent key collision!).
5. Every `scene-open`, `encounter-frame`, `encounter-joined`, `encounter-left`, `intimacy-step`, and `finish` reader keys by `EncounterId` (with `SceneNumber` kept for CEL/compat) and cannot collide on `SceneNumber` alone.

---

## 2. Five-Axis Derivation & Engine-Only `ObserverContext`

- **Setting (`Private | Public`):** `Private` iff `VisibleOutsiders(location, innerCircle, concealment).Count == 0` (plus optional `privacyFloor` per DQ-10); else `Public`. **Never** reads `HiddenObservers` or `HusbandPresent`.
- **Exposure (`None | Covered | Exposed`):** `None` iff `Setting == Private`; `Covered` iff `Setting == Public` and either a participant-set `cover` fact is in force OR a single shared `CoverZone` covers the contact from ALL `VisibleOutsiders`; else `Exposed`.
- **Company (`OtherManCountBand`, `HusbandRole`):** `OtherManCountBand` = `One` (`1`) or `Multiple` (`2..MaxOtherMen`); `HusbandRole` = `Absent | Outsider | KnownWatcher | Participant`. **Hidden observers are NEVER in `Company`.**
- **Time (`Brief | Some | Long`):** the existing authored place/environment `OpportunityBand`, narrowed through
  `FrameBands.Narrower`; `Brief` and `Some` retain their identities, and `Long`/`Open` map to D-527 `Long`.
  There is no new time matrix, threshold or alternative time source. Missing/invalid opportunity fails `DRAMA-CFG-002`.
- **Origin (`Spontaneous | Planned`):** `Planned` iff since the last scene close an engine planning/arrangement/route fact exists for the opening participant(s) (`secret-meeting`, `world.commit.a-private-room`, `brief.slip-away`, `offer-answered {answer: 'accepted'}`, or `advance-answered {kind: 'formal', verdict: 'accept'}` + route); else `Spontaneous`.

---

## 3. Complete Exhaustive Policy Coverage Matrix vs Content Reachability (Challenge #3 & Entry Gate C3)

### Explicit structural invariant table (re-proved arithmetic)

Full Cartesian product of axes:
`Setting(2) × Exposure(3) × HusbandRole(4) × Time(3) × Origin(2) × OtherManBand(2) = 288` raw tuples.

| # | Structural Invariant (enforced by `EncounterAxes` constructor — NEVER policy keys) | Excluded Tuples | Count |
|---:|---|---|---:|
| I1 | `Setting == Private` implies `Exposure == None` (`Private + Covered` impossible) | `1 × 1 × 4 × 3 × 2 × 2` | `48` |
| I2 | `Setting == Private` implies `Exposure == None` (`Private + Exposed` impossible) | `1 × 1 × 4 × 3 × 2 × 2` | `48` |
| I3 | `Setting == Public` implies `Exposure ∈ {Covered, Exposed}` (`Public + None` impossible) | `1 × 1 × 4 × 3 × 2 × 2` | `48` |
| I4 | `Setting == Private` implies `VisibleOutsiders == 0` (`Private + None + Husband=Outsider` impossible) | `1 × 1 × 1 × 3 × 2 × 2` | `12` |
| | **Total Structurally Impossible (disjoint partition)** | `48 + 48 + 48 + 12` | **`156`** |

**Structurally Reachable Cells (`288 - 156 = 132`, disjoint sum `36 + 48 + 48`):**
- `Private + None` (`HusbandRole ∈ {Absent, KnownWatcher, Participant}`): `3 × 3 × 2 × 2 = 36` cells
- `Public + Covered` (`HusbandRole ∈ {Absent, Outsider, KnownWatcher, Participant}`): `4 × 3 × 2 × 2 = 48` cells
- `Public + Exposed` (`HusbandRole ∈ {Absent, Outsider, KnownWatcher, Participant}`): `4 × 3 × 2 × 2 = 48` cells

### Static Policy Coverage (`132/132`) vs Current Content / Act Reachability (`[code]` verified)

**Policy resolution and act availability are reported separately (Entry Gate C3):** *"policy resolves, zero eligible
acts"* is a legitimate **no-content state**, NEVER proof of active act-playing coverage!

| Slice | Cells | Static Policy Coverage (V-015) | Current Content / Act Reachability `[code: grep content/drama/Storylet]` |
|---|---:|---|---|
| `Private + None` (`1 OM`) | `18` | `18 / 18` (`policies #1–#3`) | **Act-reachable today** (`act.*`, `finish.*`). |
| `Private + None` (`2..Max OM`) | `18` | `18 / 18` (`policies #4–#6`) | **Act-reachable after Phase 6** (`group.*` migrated + `act.group.shared-intimacy`). |
| `Public + Covered` (`Husband != Participant`) | `36` | `36 / 36` (`policies #7–#8`) | **1-man reachable today** (`publicfacade.*`, covered lower-body `act.*`); **2-man requires Phase 6 `act.group.shared-touch`**. |
| `Public + Covered` (`Husband == Participant`) | `12` | `12 / 12` (`policy #9`, DQ-13) | **Operator-ruled ACTIVE policy #9 (budget 2), not a forced Private route.** Cover is evaluated only against actual non-participant outsiders; the husband is a participant, not a watcher to hide from. Current legitimate shared-act content reachability is a separate, honest no-content report if zero rows qualify; it never turns #9 into an omitted row or a no-op. |
| `Public + Exposed` (all) | `48` | `48 / 48` (`policy #10`) | **`PolicyCovered_NoContentYet` (0 legitimate exhibitionist sex acts today!).** Direct grep of `content/drama/Storylet/*.md` finds 18 `"publicContact": "Open"` rows: `4` `act.show.him*`, `4` relationship/collect beats (`affair.meets-again`, `fling.first-time`, `collect.*`), and `10` `group.*` files carrying the **`I-51` exposure bug** (`group.takes-two*`, `group.between-them`, `group.directs-them*`, `group.husband-joins/waits`, `group.watches-them`). Once `I-51` fixes `group.*` in Phase 6, `Public + Exposed` resolves cleanly to policy `#10` with **0 eligible exhibitionist sex acts** until future exhibition acts are authored and validated. |

### Exhaustive 132-Cell Authored Policy Table

Every reachable cell MUST match **at least one** active `EncounterPolicy` entry with a **unique** highest `priority`.
Where a combination is **intentionally blocked/routed**, it is an **explicit authored `EncounterPolicy` row** carrying
`disposition: "RouteOrBlock"` (`actBudget: 0, finishAllowed: false`) — **NOT** an omitted row!

| # | Setting | Exposure | HusbandRole | Time | Origin | OM Count | Reachable Cells | Matched Policy ID (Priority) | Disposition / Budget / FinishPolicy / Route |
|---:|---|---|---|---|---|---|---:|---|---|
| 1 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Brief` | `Spontaneous, Planned` | `1` | 6 | `policy.private.brief.one` (100) | Active · Budget `2` · `SingleFinishEnds` (equivalent to the operator-ruled all-active rule with one finisher) · `RouteIfNeeded` · Floor `50` |
| 2 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Some` | `Spontaneous, Planned` | `1` | 6 | `policy.private.some.one` (100) | Active · Budget `3` · `SingleFinishEnds` (equivalent to the operator-ruled all-active rule with one finisher) · `RouteIfNeeded` · Floor `67` |
| 3 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Long` | `Spontaneous, Planned` | `1` | 6 | `policy.private.long.one` (100) | Active · Budget `5` · `SingleFinishEnds` (equivalent to the operator-ruled all-active rule with one finisher) · `RouteRequired` · Floor `67` |
| 4 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Brief` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.brief.shared` (110) | Active · Budget `3` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteIfNeeded` · Floor `50` |
| 5 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Some` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.some.shared` (110) | Active · Budget `4` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteIfNeeded` · Floor `67` |
| 6 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Long` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.long.shared` (110) | Active · Budget `6` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteRequired` · Floor `67` |
| 7 | `Public` | `Covered` | `Absent, Outsider, KnownWatcher` | `Brief` | `Spontaneous, Planned` | `1..Max` | 12 | `policy.public.covered.brief` (100) | Active · Budget `2` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteIfNeeded` · Floor `0` |
| 8 | `Public` | `Covered` | `Absent, Outsider, KnownWatcher` | `Some, Long` | `Spontaneous, Planned` | `1..Max` | 24 | `policy.public.covered.extended` (100) | Active · Budget `3` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteIfNeeded` · Floor `0` |
| 9 | `Public` | `Covered` | `Participant` | `Brief, Some, Long` | `Spontaneous, Planned` | `1..Max` | 12 | `policy.public.covered.husband-joins` (105) | **ACTIVE (operator-ruled DQ-13; no forced Private route)** · Budget `2` · **`AllActiveMenMustFinish` (operator-ruled)** · `RouteIfNeeded` · Floor `0` · cover checked against non-participant outsiders only; husband is a participant, never a hidden watcher |
| 10 | `Public` | `Exposed` | `Absent, Outsider, KnownWatcher, Participant` | `Brief, Some, Long` | `Spontaneous, Planned` | `1..Max` | 48 | `policy.public.exposed.exhibition` (100) | Active (gated by act `publicContact == Open` & actor willingness; yields 0 legal acts today until exhibition acts are authored, promoting route if `RouteIfNeeded` or staying non-contact!) · Budget `2` · **`AllActiveMenMustFinish` (operator-ruled)** · `CurrentOnly` · Floor `0` |
| **Total** | | | | | | | **132 / 132** | **10 base policies (zero gaps, zero ties!)** | **100% static coverage verified by `CatalogValidator` V-015!** |

*(Scenario-scoped or CEL-guarded overrides — e.g. `match.when: "agent(wife).disposition.exhibitionism >= 75"` or
`Origin == Planned` bonus budget — carry higher `priority` such as `200`, keeping the base priority-`100/105/110` table
complete without ever introducing a hidden C# default!)*

### Invalid Configuration vs Legitimately Not Applicable (Challenge #3)

| Case | Classification | Runtime / Validator Behavior |
|---|---|---|
| `Private + Covered` or `Private + Husband=Outsider` | **Structurally Impossible (N/A)** | Unconstructible in `EncounterAxes` (invariant check throws `DRAMA-CFG-002` if authored in a policy `match`!). |
| `Public + Exposed` when no `publicContact == Open` acts exist in pack | **Legitimately Policy-Supported, Zero Eligible Acts Today** | Policy resolves cleanly (`policy.public.exposed.exhibition`); `EncounterLegalityEvaluator` finds no `Open` contact act and offers display/flirt/route cleanly instead of crashing. |
| Reachable cell matches `0` active policies OR `>= 2` active policies at identical highest `priority` | **Invalid Configuration** | Fails statically at pack/editor validation (`CatalogValidator` V-015) AND fails fast at runtime (missing: `DRAMA-CFG-002`; tied highest priority: `DRAMA-CFG-003`, naming the exact tuple & matched policy IDs). **Never** a silent no-op or default cell! |

---

## 4. Mixed 1↔2↔3-Man Transitions & Material-Change Policy Replacement

**Rulings applied here:** DQ-5 one shared frame/participant set/budget; DQ-10a `Private == no visible outsider`
(privacy magnitude stays in `ExposurePolicy`); DQ-10b freeze at open + deterministic successor frame on material change
(preserve `EncounterId` and `ActsLanded`, never halve the budget on a join, never silently keep the old policy); DQ-2
budget = landed intimate-act step × authored `budgetCost`, not all beats.

When an open encounter undergoes a material change (committed `RouteApplied`, `encounter-joined`, `encounter-left`, or
a live `Setting`/`Exposure`/`Time` shift):
1. `EncounterPolicyResolver.Resolve` re-evaluates over the NEW `(axes, participants)` (e.g., `1 OM` Private Some budget `3` → Man B joins → `2 OM` Private Some budget `4`, `AllActiveMenMustFinish`).
2. `SceneLifecyclePass` appends a successor `encounter-frame` (`MaterialChangeSeq + 1`) with the same `EncounterId` and `SceneNumber`.
3. `EncounterBudgetAccountant` preserves committed `ActsLanded` across ALL revisions of `EncounterId` (distinct committed `StepIndex` values with Engine `intimacy-step` stamped `scene: SceneNumber`, summed by authored `storylet.budgetCost`).
   - Remaining budget = `Math.Max(0, newFrame.ActBudget - actsLanded)`.
   - If a material change **expands** budget (1→2 men: `3 → 4`), the encounter gains remaining room cleanly.
   - If a material change **shrinks** budget (`actsLanded >= newFrame.ActBudget`), `FinishPending` becomes true immediately (if `newFrame.FinishAllowed`) or the encounter routes out / closes by interruption.
4. **Eliminates `I-45` completely:** `ActsLandedInKind` (`DramaStepOrchestrator.cs:3648`) and `OpenSceneLocation` stale-room reads (`:4279`) are retired; every reader uses `ActiveEncounter.Frame.CurrentLocationId` and `EncounterBudgetAccountant`.

---

## 5. Single `ActBudget` Validation Range Owner (`I-527-G` / Finding F)

**Verified `[code]` correction to second-pass handoff:**
- `PayloadSchemaValidator.ValidateActBudgetPolicy` (`PayloadSchemaValidator.cs:2148`) validates `0 <= ActBudget <= 8`.
- `PayloadSchemaValidator.ValidateActBudgetPolicyPacket` (`:2169`) has **no** `ActBudget` check.
- `PayloadSchemaValidator.ValidateActSituation` (`:2228`) validates `0 <= ActBudget <= 6`.

**Target single owner:** retire both `ActBudgetPolicy` and `ActSituation` runtime validation ceilings and enforce ONE
range in `PayloadSchemaValidator.ValidateEncounterPolicy`: `0 <= ActBudget <= EngineSettings.Encounter.MaxActBudget`
(seeded `8`, single persisted bound, editable in UI; `FinishAllowed == true` still requires `ActBudget >= 1`).

## 6. Implemented policy-resolution slice (2026-12-21)

- `[code]` `EncounterAxesDerivation` owns live opportunity narrowing and visible-outside-audience derivation;
  `EncounterPolicyResolver` owns selection and V-015. The ten `content/drama/EncounterPolicy` rows above are the
  runtime budget, finish and route source. `EngineSettings.encounter.maxActBudget` is persisted and exposed by
  `DramaKindDescriptors`; missing/invalid configuration has explicit diagnostics.
- `[code]` Genesis pins every active scope-resolved `EncounterPolicy` version with the session. A non-empty session
  missing the policy kind fails `DRAMA-CFG-001`; the active catalog cannot replace a missing session pin.
- `[code]` `EncounterPolicyContext` resolves openings and material successors. `SceneBoundary` writes append-only
  successors after committed presence/membership changes, preserving the durable ID, opening location and landed
  intimacy-step history. An unchanged material signature returns the existing frame without selecting another policy.
- `[code]` Each base row explicitly permits partial-departure continuation; shared rows wait for all non-departed
  other men to finish. A finished man remains in the encounter's company count until departure.
- `[code]` V2 opens persist canonical semicolon-separated participants; `ActiveEncounterRegistry.ParticipantIds`
  is the shared reader, retaining the explicit named-field schema for historical facts. Boundary folding applies
  committed joins/leaves before later acts or finishes, rather than treating a newly joined man as a new opener.
- `[code]` Weighted `storylet.budgetCost` accounting is NOT implemented by this slice: `Storylet` currently has no
  such authored field. Existing distinct landed `intimacy-step` counting is preserved; world beats do not consume
  it. DQ-2's weighted accountant remains a separate implementation requirement, not a claimed result here.
- `[code]` Evidence: `EncounterAxesDerivationTests` executes production construction for 288 tuples (132 valid,
  156 rejected); `EncounterPolicyResolverTests` checks exact row distribution, missing/tied policies, V-015,
  shared finishes, joined-member finishes, partial departure, audience and committed-route successors.
  No DB mutation, app restart, harness or real-night acceptance is included.
