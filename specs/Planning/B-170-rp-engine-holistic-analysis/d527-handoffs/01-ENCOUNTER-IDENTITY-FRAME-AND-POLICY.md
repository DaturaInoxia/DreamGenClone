# D-527 Specialist Handoff 01 — Encounter Identity, Participant Set, Frame v2 & Complete Policy Coverage

**Status:** PROPOSED (second-pass red-team handoff; no implementation authorised without operator rulings in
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
| **Durable `EncounterId`** | Deterministic string `"enc:<openedAtStep>:<sceneNumber>"` (e.g., `"enc:5:1"`), generated purely at open without `Guid.NewGuid()` (I-03 determinism) | `SceneLifecyclePass` (opened on first landed intimate act or terminal finish with no matching active encounter) | Immutable for the lifetime of the encounter; survives routes, joins, partial departures, and material-change successor frames. |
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

---

## 2. Five-Axis Derivation & Engine-Only `ObserverContext`

- **Setting (`Private | Public`):** `Private` iff `VisibleOutsiders(location, innerCircle, concealment).Count == 0` (plus optional `privacyFloor` per DQ-10); else `Public`. **Never** reads `HiddenObservers` or `HusbandPresent`.
- **Exposure (`None | Covered | Exposed`):** `None` iff `Setting == Private`; `Covered` iff `Setting == Public` and either a participant-set `cover` fact is in force OR a single shared `CoverZone` covers the contact from ALL `VisibleOutsiders`; else `Exposed`.
- **Company (`OtherManCountBand`, `HusbandRole`):** `OtherManCountBand` = `One` (`1`) or `Multiple` (`2..MaxOtherMen`); `HusbandRole` = `Absent | Outsider | KnownWatcher | Participant`. **Hidden observers are NEVER in `Company`.**
- **Time (`Brief | Some | Long`):** derived from authored `EngineSettings.Encounter.TimeBandMatrix(environment.Opportunity, place.Opportunity)` (no hardcoded precedence!).
- **Origin (`Spontaneous | Planned`):** `Planned` iff since the last scene close an engine planning/arrangement/route fact exists for the opening participant(s) (`secret-meeting`, `world.commit.a-private-room`, `brief.slip-away`, `offer-answered {answer: 'accepted'}`, or `advance-answered {kind: 'formal', verdict: 'accept'}` + route); else `Spontaneous`.

---

## 3. Complete Exhaustive Policy Coverage Matrix (Required Output #3 & Challenge #3)

### Exact domain partitioning

Full Cartesian product of axes:
`Setting(2) × Exposure(3) × HusbandRole(4) × Time(3) × Origin(2) × OtherManBand(2) = 288` raw tuples.

**Review 2 delta correction (C3):** this section must also exclude `Private + Exposed` as impossible. The authoritative
invariant set, counts, and policy/content reachability split are gated by
`00-IMPLEMENTATION-ENTRY-GATE.md`; the table below is a preliminary coverage model, not yet a proved final total.

1. **Structurally Impossible (156 tuples — rejected by `EncounterAxes` constructor invariant, NEVER policy keys):**
   - `Setting == Private` with `Exposure != None` (`4 × 3 × 2 × 2 × 2 = 96` tuples).
   - `Setting == Public` with `Exposure == None` (`4 × 3 × 2 × 2 = 48` tuples).
   - `Setting == Private` with `Exposure == None` and `HusbandRole == Outsider` (`1 × 1 × 3 × 2 × 2 = 12` tuples — by definition, a visible outsider makes `Setting == Public`!).
   - *Invariant check:* `96 + 48 + 12 = 156` impossible tuples; **`288 - 156 = 132` structurally reachable cells!**

2. **All 132 Structurally Reachable Cells — Exhaustive Authored Coverage Table:**

Every reachable cell MUST match **at least one** active `EncounterPolicy` entry with a **unique** highest `priority`.
Where a combination is **intentionally unsupported** (e.g., before future exhibitionism acts are authored, or a
contradictory company/exposure posture), it is represented by an **explicit authored `EncounterPolicy` row** carrying
`disposition: "RouteOrBlock"` (`actBudget: 0, finishAllowed: false`) — **NOT** by omitting the row!

| # | Setting | Exposure | HusbandRole | Time | Origin | OM Count | Reachable Cells | Matched Policy ID (Priority) | Disposition / Budget / FinishPolicy / Route |
|---:|---|---|---|---|---|---|---:|---|---|
| 1 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Brief` | `Spontaneous, Planned` | `1` | 6 | `policy.private.brief.one` (100) | Active · Budget `2` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `50` |
| 2 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Some` | `Spontaneous, Planned` | `1` | 6 | `policy.private.some.one` (100) | Active · Budget `3` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `67` |
| 3 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Long` | `Spontaneous, Planned` | `1` | 6 | `policy.private.long.one` (100) | Active · Budget `5` · `SingleFinishEnds` · `RouteRequired` · Floor `67` |
| 4 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Brief` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.brief.shared` (110) | Active · Budget `3` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `50` |
| 5 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Some` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.some.shared` (110) | Active · Budget `4` · `AllActiveMenMustFinish` · `RouteIfNeeded` · Floor `67` |
| 6 | `Private` | `None` | `Absent, KnownWatcher, Participant` | `Long` | `Spontaneous, Planned` | `2..Max` | 6 | `policy.private.long.shared` (110) | Active · Budget `6` · `AllActiveMenMustFinish` · `RouteRequired` · Floor `67` |
| 7 | `Public` | `Covered` | `Absent, Outsider, KnownWatcher` | `Brief` | `Spontaneous, Planned` | `1..Max` | 12 | `policy.public.covered.brief` (100) | Active · Budget `2` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `0` |
| 8 | `Public` | `Covered` | `Absent, Outsider, KnownWatcher` | `Some, Long` | `Spontaneous, Planned` | `1..Max` | 24 | `policy.public.covered.extended` (100) | Active · Budget `3` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `0` |
| 9 | `Public` | `Covered` | `Participant` | `Brief, Some, Long` | `Spontaneous, Planned` | `1..Max` | 12 | `policy.public.covered.husband-joins` (105) | Active (or `RouteOrBlock` if operator prefers Private-only husband participation — DQ-13!) · Budget `2` · `SingleFinishEnds` · `RouteIfNeeded` · Floor `0` |
| 10 | `Public` | `Exposed` | `Absent, Outsider, KnownWatcher, Participant` | `Brief, Some, Long` | `Spontaneous, Planned` | `1..Max` | 48 | `policy.public.exposed.exhibition` (100) | Active (gated by act `publicContact == Open` & actor willingness; yields 0 legal acts today until exhibition acts are authored, promoting route if `RouteIfNeeded` or staying non-contact!) · Budget `2` · `SingleFinishEnds` · `CurrentOnly` · Floor `0` |
| **Total** | | | | | | | **132 / 132** | **10 base policies (zero gaps, zero ties!)** | **100% static coverage verified by `CatalogValidator` V-015!** |

*(Scenario-scoped or CEL-guarded overrides — e.g. `match.when: "agent(wife).disposition.exhibitionism >= 75"` or
`Origin == Planned` bonus budget — carry higher `priority` such as `200`, keeping the base priority-`100/105/110` table
complete without ever introducing a hidden C# default!)*

### Invalid Configuration vs Legitimately Not Applicable (Challenge #3)

| Case | Classification | Runtime / Validator Behavior |
|---|---|---|
| `Private + Covered` or `Private + Husband=Outsider` | **Structurally Impossible (N/A)** | Unconstructible in `EncounterAxes` (invariant check throws `DRAMA-CFG-002` if authored in a policy `match`!). |
| `Public + Exposed` when no `publicContact == Open` acts exist in pack | **Legitimately Policy-Supported, Zero Eligible Acts Today** | Policy resolves cleanly (`policy.public.exposed.exhibition`); `EncounterLegalityEvaluator` finds no `Open` contact act and offers display/flirt/route cleanly instead of crashing. |
| Reachable cell matches `0` active policies OR `>= 2` active policies at identical highest `priority` | **Invalid Configuration** | Fails statically at pack/editor validation (`CatalogValidator` V-015) AND fails fast at runtime (`DRAMA-CFG-002` naming exact 5-axis tuple & matched policy IDs). **Never** a silent no-op or default cell! |

---

## 4. Mixed 1↔2↔3-Man Transitions & Material-Change Policy Replacement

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
