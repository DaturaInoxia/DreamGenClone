# Awareness Profiles Fit - believed presence vs actual presence

**Read-only analysis. No product code, content or pack change accompanies this document.**

| Field | Value |
|---|---|
| Task | B-170 holistic analysis, module fit |
| Status | Analysis complete; findings for the S2-S4 planners |
| Scope | `RolePlayCharacterStateMutator` + `CharacterLocationState`/`CharacterLocationPerceptionState` (the module the operator means), the Drama engine's equivalent machinery, and - secondary - `HusbandAwarenessProfiles` |
| Method | Full read of the mutator and every caller, the two persistence paths, the presence helper and its tests, the Drama belief/perception/view pipeline, the awareness-ladder fact types and storylets, and a read-only query of `DreamGenClone.Web/data/dreamgenclone.dev.db` |
| Out of scope | Any implementation. `FINISH-SYSTEM-DESIGN.md`, `POSITION-MATRIX-FIT.md`, `ENCOUNTER-LESSONS.md`, `SCENE-FRAMING-DESIGN.md` were not touched |

---

## 0. Verdict

The module the operator remembers is **`RolePlayCharacterStateMutator`**, not the awareness profiles. It is a three-field-per-character truth table plus a derived **observer x target perception matrix** that is recomputed from truth after every background location-detection pass. It is the only place in the solution where "what A believes about where B is" exists at all.

It got four things right, and they are exactly the four things the Drama engine lacks:

1. knowledge is **per observer**, not global;
2. it has a **provenance** for each belief (`self`, `line-of-sight`, `assumed`, `last-known`, `unknown`);
3. it separates **presence from visibility** (`HasLineOfSight`, `IsInProximity`, `IsHidden`);
4. it lets a belief be **stale** (`last-known`) rather than re-deriving it from truth every beat.

It then loses three of them in implementation:

1. the `assumed` branch **writes the target's true location** into the observer's belief (`RolePlayCharacterStateMutator.cs:68`). The branch is not an assumption; it is clairvoyance at 35% confidence, and it re-fires whenever a stored belief is empty;
2. **`IsHidden` is never set to true anywhere in the solution**: the single writer of `CharacterLocationState.IsHidden` is `UpsertTrueLocation`, and its single caller passes `sourceIsHidden: false` hard-coded (`LocationDetectionJobHandler.cs:185-187`). The hidden-character path is unreachable in production; the dev database confirms zero hidden rows in 10 live sessions;
3. line of sight is a **boolean with no obstruction, no cover and no audibility**, so "hidden but audible", "sees the door but not the bed" and "touching in the dark" cannot be represented. `IsInProximity` is only ever written true together with `HasLineOfSight` (`:61`, `:64`), which is why the one test that needs proximity-without-sight has to hand-build a row the producer can never create (`RolePlayScenePresenceHelperTests.cs:94-119`).

And the believed view **never reaches a prompt**: `PerceivedLocation`/`KnowledgeSource` are rendered only to the debug page (`RolePlayDebug.razor:487-491`) and to a debug event (`RolePlayEngineService.cs:5158-5175`). The prompt's presence decision is a single global roster question (`ActorProfileResolver.cs:111-123`).

> **D-370 correction (2026-12-14):** the `knowledgeOutsideView` model check must read the LOCATION section's
> `Hidden vantage OF THIS ROOM` as part of the position's current view. Session `90ce0319` step 7 demonstrated the
> false positive: the den's utility-room access route was supplied in both the writer prompt and the verifier's
> `perceivedContext`, yet the verifier called it outside the view. The label now says it is reachable/visible from
> the current place during the beat, and `VerifierPromptTemplate` states the rule explicitly. The room's
> `VoyeurDescription` is the authored `den.utility` route (`position: the wall cavity`, `facing: the gap under the
> den's baseboard`). This is a framing correction, not a new movement or belief path.

The Drama engine is, in one sentence, **better at knowledge and worse at presence**: it has a first-class per-holder `Belief` record with confidence, level, `AboutAgentId`, `Pretence` and `SourceFactId` (`SocialModels.cs:55-63`), a fact-channel perception pipeline, a discovery-ladder vocabulary (`suspected`, `noticed`, `discovered`, `evidence-found`, `hides-knows`) and an `arc.discovery` with a `pretends` basin - but **presence is still truth-global**: `Present` is "whose `LocationId` equals the scene's", computed the same way for every view (`ViewBuilder.cs:230-246`), `CastPresence` reads `LocationId is null` (`CastPresence.cs:68`), and `sees(observer, subject)` was an alias for `together(...)` — **updated 2026-12-13 (D-340/D-351)**: `together` is a place predicate that now ALSO requires mutual perception, and `sees` is co-location plus ONE-WAY perception (`CelFunctions.Sees`), so a concealed watcher sees the pair while the pair cannot see him.

So the fit is: **keep the legacy module's shape (per-observer belief with provenance and staleness), discard its arithmetic (truth-into-belief, fixed decay, boolean LOS), and express it in Drama's own vocabulary (belief record + concealment state + location sightlines + a commit-time perception stage)**.

---

## A. What the legacy module actually does

### A.1 State shape

`AdaptiveScenarioState` carries three location fields (`AdaptiveScenarioState.cs:36-40`):

| Field | Type | Meaning |
|---|---|---|
| `CurrentSceneLocation` | `string?` | the one scene the engine is currently staging; global, not per observer |
| `CharacterLocations` | `List<CharacterLocationState>` | **truth**, one row per character: `CharacterId`, `TrueLocation`, `IsHidden`, `UpdatedUtc` (`:340-346`) |
| `CharacterLocationPerceptions` | `List<CharacterLocationPerceptionState>` | **belief**, one row per ordered pair: `ObserverCharacterId`, `TargetCharacterId`, `PerceivedLocation`, `Confidence` (0-100 int), `HasLineOfSight`, `IsInProximity`, `KnowledgeSource`, `UpdatedUtc` (`:348-358`) |

Both lists are persisted as JSON blobs on `RolePlayV2AdaptiveStates` (`SqlitePersistence.cs:885-887`; write `RolePlayStateRepository.cs:394-403`; load `:779-783`) and are written back by the location-only save (`SaveAdaptiveStateLocationFieldsAsync`, called at `LocationDetectionJobHandler.cs:203`).

Note the cardinality: beliefs are a full **n x n matrix including self-rows**, not a sparse set. Three characters = 9 rows; the dev database shows 90 rows over 10 sessions, exactly 3 x 3 x 10.

### A.2 Lifecycle (who writes what, when)

| Step | Code | What it writes |
|---|---|---|
| 1. Warm-up / disabled path | `RolePlayEngineService.cs:4166-4169` -> `ClearLocationState` (`RolePlayCharacterStateMutator.cs:7-12`) | clears all three fields when `RolePlayDecision:EnableLocationServices` is false. Both appsettings files ship it **true** (`appsettings.json:138`, `appsettings.Development.json:96`), so this is not the live path |
| 2. Seed truth rows | `LocationDetectionJobHandler.cs:169` -> `EnsureCharacterLocationRows` (`:14-30`) | one row per `CharacterSnapshots` entry, `TrueLocation = null` |
| 3. Write truth | `LocationDetectionJobHandler.cs:185-187` -> `UpsertTrueLocation` (`:32-39`) | `TrueLocation`, `IsHidden = sourceIsHidden`, `UpdatedUtc` |
| 4. Recompute beliefs | `LocationDetectionJobHandler.cs:189` -> `UpdatePerceivedLocationsFromTruth` (`:41-74`) | all n x n perception rows |
| 5. Move the scene | `LocationDetectionJobHandler.cs:193` | `CurrentSceneLocation = result.DetectedLocation ?? previous` |
| 6. Persist | `LocationDetectionJobHandler.cs:203` | location fields only |

The truth write is gated on the **optional** part of the detector's answer: steps 2-4 run inside `if (result.PerCharacterLocations is { Count: > 0 })` (`:167`), while step 5 runs unconditionally (`:193`). The detector prompt says `perCharacterLocations` is optional (`LocationDetectionService.cs:74`), so a detection that names a new scene but omits per-character placements moves `CurrentSceneLocation` and leaves both truth and beliefs as they were. Presence then compares stale truth to a new scene location.

### A.3 The branch table of `UpdatePerceivedLocationsFromTruth`

For every ordered pair (observer O, target T) over the **truth** table, in insertion order. `row` is the existing perception row (created empty if absent).

| # | Condition | `PerceivedLocation` written | `Confidence` | `HasLineOfSight` | `IsInProximity` | `KnowledgeSource` | Note |
|---|---|---|---|---|---|---|---|
| 1 | `O == T` | `O.TrueLocation` | 100 | true | true | `self` | even when `O.TrueLocation` is null (confidence 100 over a null) |
| 2 | `sameLocation(O,T)` (both non-empty, case-insensitive) **and** `!T.IsHidden` | `T.TrueLocation` | 100 | true | true | `line-of-sight` | the only branch that means "he is here and can see him" |
| 3 | fallthrough, `row.PerceivedLocation` empty, `T.TrueLocation` empty | unchanged (null) | 0 | false | false | `unknown` | the only branch that forgets |
| 4 | fallthrough, `row.PerceivedLocation` empty, `T.TrueLocation` non-empty | **`T.TrueLocation`** | 35 | false | false | `assumed` | **the truth leak** - see C.1 |
| 5 | fallthrough, `row.PerceivedLocation` non-empty | unchanged (the old value) | `clamp(c - 15, 20, 85)` | false | false | `last-known` | decays once per detection; floor 20, ceiling 85 |

Two structural consequences of the ordering:

- **A hidden character in the same room falls through branch 2 and lands in 4 or 5.** Branch 2 is the only consumer of `IsHidden`, so `IsHidden = true` does not mean "unseen"; it means "treated as somewhere else".
- **Line of sight and proximity are never independent.** Branch 2 writes both true; the fallthrough writes both false (`:64`). There is no state in which an observer is near a target without seeing them, which is precisely the under-the-table / dark-room / hidden-alcove case.

### A.4 The five knowledge sources, and the constants

`self`, `line-of-sight`, `assumed`, `last-known`, `unknown`. The whole arithmetic is: `100` (self, LOS), `35` (assumed), `-15` per detection clamped to `[20, 85]` (last-known), `0` (unknown). There is no clock term, no distance term, no `UpdatedUtc`-based expiry, and no evidence other than the two booleans. `Confidence` is an `int` 0-100, so it cannot express a probability that came from anywhere except these constants.

`KnowledgeSource` is a free-form `string` with default `"unknown"` (`AdaptiveScenarioState.cs:356`); nothing validates it, and one test writes `"scene"`, which no producer emits (`RolePlayThemeMachineCommandTests.cs:333`).

### A.5 What `IsHidden` means, and how it interacts with LOS

Intended: "this character is physically present but not visible". Actual: a single boolean on the truth row, consulted in exactly one place (`:59`), and **never set to true**:

```
grep -n "sourceIsHidden" -> RolePlayCharacterStateMutator.cs:32 (parameter), LocationDetectionJobHandler.cs:187 (the only call, false)
```

There is no other assignment to `CharacterLocationState.IsHidden` in the solution: the branch/session copies propagate it (`RolePlayEngineService.cs:8883`, `RolePlayBranchService.cs` copies interactions only), tests round-trip it, and the debug page prints it. The location detector's schema has no hidden field at all (`LocationDetectionService.cs:69-78`), so the model cannot even report concealment. `IsHidden` is a declared capability with no producer and no consumer that changes behaviour.

### A.6 What consumes the perception matrix

| Consumer | File:line | What it does with it |
|---|---|---|
| Scene presence (casting, prompt variant, image participants) | `RolePlayScenePresenceHelper.cs:40-94`; callers `RolePlayEngineService.cs:2510`, `:3478`, `ActorProfileResolver.cs:111`, `SceneImageParticipantResolver.cs:72`, `:140` | truth match first (`:53-59`), then "observes the scene" via `(IsInProximity || HasLineOfSight)` in **either direction** (`:71-81`) |
| Return-beat proximity gate | `RolePlayEngineService.cs:6921-6924` | `(IsInProximity || HasLineOfSight)` between a partner and a transgressor |
| Debug event | `RolePlayEngineService.cs:5158-5175` | dumps the matrix |
| Debug UI | `RolePlayDebug.razor:487-491` | prints `PerceivedLocation`/`KnowledgeSource` |
| Persistence | `RolePlayStateRepository.cs:394-403`, `:779-783` | JSON round-trip |

It is consumed by **no prompt slot**. The two location slots are inert: `SceneLocationLockSlot.WriteAsync` returns `string.Empty` with the whole block commented out (`SceneLocationLockSlot.cs:27-58`), and `CurrentLocationSlot` has its body commented out too (`CurrentLocationSlot.cs:29`). The `[covert]`/believed-location distinction is therefore engine-internal, and the model writes the scene from interaction history plus a global presence gate.

### A.7 What the dev database shows (read-only)

`DreamGenClone.Web/data/dreamgenclone.dev.db`, 10 rows in `RolePlayV2AdaptiveStates`:

- truth rows: 30, **`IsHidden = true` in 0**;
- perception rows: 90; sources at rest: `self` 30, `line-of-sight` 32, `last-known` 28, **`assumed` 0, `unknown` 0**;
- sample session `e12d27a6`: all three characters in one trailer, every pair at 100/LOS, `last-known` never exercised in that session.

The `assumed` count is 0 at rest because branch 4 can only fire on a pair whose stored belief is empty: it fires once, writes the truth, and every later detection relabels the same value `last-known`. So the leak is invisible in an audit of the resting rows - it looks like a stale belief, because the label says so.

---

## B. What it solved, and what the Drama engine has today

| Capability | Legacy module | Drama today | Verdict |
|---|---|---|---|
| Per-observer believed location | `CharacterLocationPerceptions`, n x n, persisted | **No.** One `AgentRuntime.LocationId` per agent, shared by every view (`DramaState.cs:31-46`, `SocialModels.cs:11-25`) | **missing** |
| Provenance of a belief | `KnowledgeSource` (5 values, unvalidated) | Partly: `Belief.SourceFactId` exists (`SocialModels.cs:63`) but the committer writes `null` always (`StateCommitter.cs:697,699`) | **needs wiring** |
| Staleness / decay | `last-known` with `-15` per detection, floor 20 | **No decay at all.** A belief is overwritten only by another `believe(...)`; it never ages | **missing** |
| Truth vs belief separation | Separate lists, separate lifecycle - the *shape* is right | `Belief` is separate from facts, but presence itself is read from truth (`LocationId`) | **shape exists, use does not** |
| Hidden character present but unseen | `IsHidden` (declared, unreachable) | **No concept at all.** No hidden flag on `AgentRuntime`, `CastMember` or `LocationDefinition`; concealment exists only as fact types (`secret-voyeur-watch`, `hides-knows`) and as the `VoyeurDescription` prose line | **missing** |
| LOS as a first-class fact | `HasLineOfSight` boolean | **Partly (2026-12-13, D-340/D-351).** `sees()` is co-location + one-way perception; `together()` is co-location + mutual perception; `colocated()` is the place alone | **the sightline itself is still prose-only (the watcher`s `vantage` fact is the first state)** |
| "Hidden but audible" / partial sight | none | none; `LocationDefinition` has `Privacy` + `Adjacent` + `VoyeurDescription` (`ScenarioSetup.cs:36-46`) but no sightline/audibility | **missing** |
| Scene presence from perception | partially: truth match plus observation (`RolePlayScenePresenceHelper.cs:53-86`) | **No.** `Present` = `LocationId == SceneLocationId` (`ViewBuilder.cs:238-245`); `AgentPresence.ForState` is the same (`DeterministicVerifier.cs:40-42`) | **missing** |
| Presence *for the cast*, not the reader | helper is tri-state (`:14`, `:40`) | `CastPresence` = "off stage" (null location), `IsolationWatch` = "alone among principals" (`IsolationWatch.cs:64-88, 159-170`); both truth | **missing the believed variant** |
| A knowledge ladder as content | none (the ladder was prose tiers) | **Yes, and good**: `suspected`, `noticed`, `discovered`, `evidence-found`, `hides-knows` fact types; `arc.discovery` with a `pretends` basin (`content/drama/ArcRecognizer/arc.discovery.md`); `theme.public-discovery.spark/.after` storylets commit `suspected`/`hides-knows` | **exists, fixed-point confidence** |
| A place for "knows but pretends" | `Awareness` tier 3 prose ("suspects or knows ... chooses not to confront") | `Belief.Pretence` string threaded end-to-end into the prompt (`DramaPromptBuilder.cs:783-786`) - but every content `believe(...)` passes `pretence: ''` (12 declarations, see D.8); every committed belief in the dev DB has `pretence: ""` | **scaffold exists, unused** |
| Knowledge-outside-view enforcement | none | `knowledgeOutsideView` is a model-only verifier kind (`VerificationRecord.cs:196`) checked against `ViewSummary` (`DramaPromptBuilder.cs:166-194`); the deterministic checks use **truth** presence (`DeterministicVerifier.cs:629-654`) | **half exists** |

Two hard measurements from the dev database, because they decide how much is missing:

- **The belief model runs, but its projection is dead.** 575 committed `DramaSteps`, **78** of which carry belief updates in `DeltasJson`; the head snapshot of session `554a8b5c` at step 48 holds **8** beliefs. `DramaBeliefs` holds **0 rows** across 85 sessions: `WriteBeliefsAsync` (`DramaJournalStore.cs:480-522`) is called by no application code - only by `DramaPersistenceTests`. `AppendCommittedStepAsync` (`:48-83`) writes the step, calls, snapshot and facts, and never the belief projection. Only the offline `drama-rebuild-projections` command fills the table (`DramaJournalCommands.cs:6, 157-260`).
- **Every committed belief is the same point.** All 8 are `confidence 0.7, level 2, aboutAgentId null, pretence "", sourceFactId null`; that is the hard-coded shape of the ladder fact types (`suspected.md`, `noticed.md`, `hides-knows.md`, `discovered.md`, `evidence-found.md` all use `0.7`/`2`). There is a ladder of *words* and a single confidence.

---

## C. Defects, confirmed and refuted

### C.1 The `assumed` branch leaks the truth - **CONFIRMED**, and stronger than reported

`RolePlayCharacterStateMutator.cs:65-69`:

```csharp
if (string.IsNullOrWhiteSpace(row.PerceivedLocation))
{
    if (string.IsNullOrWhiteSpace(target.TrueLocation)) { ...source = "unknown"; continue; }
    row.PerceivedLocation = target.TrueLocation;   // <-- truth
    row.Confidence = 35;
    row.KnowledgeSource = "assumed";
}
```

The branch has no relation to the observer's evidence: it reads the **target's** truth row and copies it. It is not "assume they are where they usually are" or "assume they are still at the last known place"; it is "the observer now knows exactly where the target is, at 35%".

For the hidden-observation case the effect is concrete. A watcher in the same room with `IsHidden = true`: branch 2 is skipped by `:59`; the pair's row for the watcher falls to `:65`; if empty, it is filled with the watcher's true location, which is the pair's own location. So the pair's believed state gains "he is in this room (35%)" from no evidence at all, and on later detections keeps that value under the label `last-known`. The model is told a low-confidence fact that is in fact exactly true, and nothing ever distinguishes it from a genuine stale belief.

The re-fire condition matters: because branch 3 leaves `PerceivedLocation` empty when the target's truth is empty, a target who goes off stage and comes back produces an empty row again, and the *new* true location is handed over at 35 on the next detection. The leak is therefore repeated, not one-shot.

### C.2 `IsHidden` is not just "only consulted in the same-location branch" - **CONFIRMED**, and it is never set

See A.5. `IsHidden` has one reader (`:59`) and one writer (`:37`) whose only caller passes `false`. Because the flag is never true, the branch that would treat a present character as unseen never executes: a concealed character is indistinguishable from anyone else in the same room. Recording this as "the hidden branch is unreachable" is more accurate than "mis-ordered", because even a corrected order would leave the feature unexercised: nothing in the pipeline can set the flag.

### C.3 LOS is a boolean with no obstruction, cover or audibility - **CONFIRMED**

`HasLineOfSight` is set true only when `sameLocation && !IsHidden` and false otherwise. There is no facing, no furniture, no distance, no door, no listening. `LocationDefinition` already carries `Privacy` (0-100) and `Adjacent` (a list) in the Drama schema, and the legacy `Scenario` has `Locations` with descriptions; neither is consulted. "Hidden but audible" and "sees the door but not the bed" are unrepresentable, and so is the plainest case in this genre: two people in the same room who cannot see each other's hands.

### C.4 Confidence decay is a fixed -15 with no evidence basis - **CONFIRMED**, and it has no expiry

`:70`: `Math.Clamp(row.Confidence - 15, 20, 85)`. One detection of "not currently visible" costs 15 points whether it is five seconds or five hours, whether the character is in the next room or another town, and whether there was a sound, a silhouette or nothing at all. The floor of 20 means a belief never dies: after an in-game day the observer still holds a 20% belief in a location, and the source still says `last-known`, so the prompt (if it read this) could never say "you have no idea where he is". The ceiling of 85 means the first decay step from a 100 LOS belief lands at 85, so a just-seen character instantly becomes 85%.

### C.5 `IsInProximity` is only ever true with LOS - **CONFIRMED**, and it makes a test-only branch

Producer: `:61` writes both true, `:64` writes both false. There is no path that writes proximity true and LOS false. The presence helper nonetheless tests `(p.IsInProximity || p.HasLineOfSight)` (`RolePlayScenePresenceHelper.cs:71-72`) and has a unit test that constructs `HasLineOfSight = false, IsInProximity = true` (`RolePlayScenePresenceHelperTests.cs:108-114`), a state the engine cannot produce. The `||` documents an intention the producer does not implement.

### C.6 (additional) Scene location moves without truth, so presence is computed against a half-updated world

`LocationDetectionJobHandler.cs:167` gates steps 2-4 on `PerCharacterLocations` being present; `:193` moves `CurrentSceneLocation` unconditionally. The detector declares that field optional (`LocationDetectionService.cs:74`). Result: after a detection with no per-character data, every `IsActorInScene` comparison uses last pass's truth against this pass's scene, and the entire cast can drop out of the scene for a turn. This is the same class of failure as B-080 (documented in `specs/Planning/B-080-otherman-solo-turns-bug.md`), reached by a second route.

### C.7 (additional) The same arithmetic exists twice, and three copies are dead

`RolePlayEngineService.cs:8417-8543` still contains private `ClearLocationState`, `EnsureCharacterLocationRows`, `UpsertTrueLocation` and `UpdatePerceivedLocationsFromTruth` - byte-for-byte the static mutator's logic, re-typed. The mutator was extracted (spec `001-context-aware-actor-selection` T028) but the originals were left in place: grepping the four names in that file finds the four definitions and exactly one call (`ClearLocationState`, `:4168`). `EnsureCharacterLocationRows`, `UpsertTrueLocation` and `UpdatePerceivedLocationsFromTruth` in the engine are unreachable. Two implementations of one belief rule, one of which is dead, is how the rule drifts the next time someone edits the wrong one.

### C.8 (additional) The matrix is O(n^2) rows, rebuilt with a linear scan inside a double loop

`:50` does `FirstOrDefault` over `CharacterLocationPerceptions` inside the `observer x target` double loop: O(n^2 x rows). For a three-person session this is irrelevant; for a party with background cast (`host`, `guest-1..3`, as in the Party setup) it is 7x7=49 rows and 2,401 comparisons per detection. Rows are never removed when an agent leaves the cast, and `ClearLocationState` is the only remover, so the matrix only grows.

### C.9 (additional) The engine has one global scene, so "two rooms at once" has no representation

`CurrentSceneLocation` is a single string. The Party setup starts seven agents across four locations (`content/drama/ScenarioSetup/a3f6e87d-....md`), and the Drama snapshot at step 48 of session `554a8b5c` has three agents in `garden`, three in `living-room` and one in `game-room`. Any module that needs "the pair in the bedroom and the husband in the hall" has to pick one of those as *the* scene. Legacy does; Drama does the same.

### C.10 (additional) The prompt's "present" is the whole roster

`ActorProfileResolver.cs:111-115`: if the actor is in the scene, `PresentCharacterIds = BuildPresentIds(roster)` - every character in the scenario, regardless of truth or belief. `BehavioralFramesSlot` then prints every other character's frame, merely labelling the non-present ones `— not present` (`BehavioralFramesSlot.cs:192-207`). So a hidden watcher's full behavioural frame is in the pair's prompt with a label, and a character who is asleep in another wing has his frame too.

---

## D. What the Drama engine must adopt

### D.1 The smallest state set

Four things, three of which have a home already:

| # | State | Shape | New? |
|---|---|---|---|
| 1 | Truth location | `AgentRuntime.LocationId` (`SocialModels.cs:18`) | **exists** |
| 2 | Concealment of an agent | `AgentRuntime.Concealed: bool` (default false), written by `hide(a)`/`reveal(a)` CEL effects carrying a `ConcealUpdate` delta next to `MoveUpdate` (`StateDelta.cs:27`) | **new field + delta** |
| 3 | Believed presence | one `Belief` row per (observer, target): proposition `present(T)`, `HolderId = O`, `AboutAgentId = T`, `BelievedValue`, `Confidence`, `Level`, `Pretence`, `SourceFactId` | **record exists; unused for presence** |
| 4 | Location sight/audibility | `LocationDefinition.Sight` and `.Sound`, 0-100, or a `Sightlines` map for the pair-specific case | **new payload fields** |

Deliberately **not** added: a per-observer `PerceivedLocation` column. Believed *location* should be a perceived fact, not a belief field - see D.2.

### D.2 Where it lives: fact, state field, or projection table - argued from how Drama already models knowledge

Drama already has three distinct storage shapes, and the module must use each for what it is:

- **Truth that changes is head state** (`AgentRuntime.LocationId`), journaled as a `MoveUpdate`. Concealment is the same kind of thing as location - a current physical property of an agent - so it belongs beside it as `AgentRuntime.Concealed`, not as an accumulating fact. A fact would make `hidden(a)` permanently true (facts are immutable and `exists()` cannot be un-asserted), and would need a second `revealed(a)` fact plus a derived predicate; that is more machinery for a boolean that is head state by nature.
- **Knowledge that a character holds is a `Belief` row.** This is the design's own division: facts are what happened, beliefs are what a holder made of it (`DATA-MODEL` 4.3; `StateCommitter.cs:334-393`). Believed presence must be a belief, so that `Confidence`, `Level`, `Pretence` and `AboutAgentId` are available to the prompt and to CEL for free.
- **Believed *location* should be the last perceived `saw-at`/`was-at` fact in the observer's view, not a belief.** Two reasons. (1) `Belief.BelievedValue` is `bool` (`SocialModels.cs:55-63`); a location-valued belief would need either a proposition key per location (many rows that can never be retracted, because the belief map has no delete path - `StateCommitter.cs:688-700`) or a schema change. (2) The perceived-fact history is already per-view, already clock-stamped, already windowed and already ordered (`ViewBuilder.cs:207-223`, `WindowFacts` `:309-352`), so "the last place you knew him to be, at minute 412" is a lookup, not a model. Decay then comes from the B-173 window and the clock, not from a constant.

The legacy projection table's job - a queryable believed-location matrix - becomes either (a) the `DramaBeliefs` projection, once it is actually written (D.6 item 1), or (b) a debug view. It must **not** become a second source of truth for the prompt.

### D.3 Predicates

Truth predicates (director, selection, verification of the plan):

| Predicate | Meaning | Today |
|---|---|---|
| `present(x)` | `LocationId != null` | exists (`CelFunctions.cs:160-161`, `StateCelView.cs:219`) |
| `together(a,b)` | same non-null `LocationId` | exists (`CelFunctions.cs:103-132`) |
| `alone(a,b)` | exactly those two present at the location | exists (`:134-155`) |
| `concealed(x)` | `AgentRuntime.Concealed` | new |
| `sees(o,t)` | `together(o,t) && !concealed(t) && sight(loc(o)) >= threshold` | **replace**: currently an alias for `together` (`:157-158`) |
| `near(o,t)` | `together(o,t)` (no sight requirement) | new (this is the under-the-table case) |
| `hears(o,t)` | same location, or adjacent with `Sound` above threshold | new |

Belief predicates (character-facing):

| Predicate | Meaning |
|---|---|
| `believes(o, present(t))` | belief row exists, `BelievedValue`, `Confidence >= floor` |
| `believes_not(o, present(t))` | a belief row with value false, or no row and no evidence since the last check - the "I think he is at work" case |
| `last_known(o, t)` | the newest `saw-at(t, loc)` fact in o's perceived window, plus its clock |

The important rule is the **direction split**: selection and contracts use truth (`present`, `together`, `concealed` only as staging constraints); the prompt and the verifier use belief (`believes(...)`).

### D.4 How the scene brief reads only the believed view

Three changes, all in the view build (the prompt builder then needs almost nothing):

1. `ViewBuilder.BuildView` computes `Present` from beliefs, not from `LocationId` (`ViewBuilder.cs:230-246`): for each other agent T, T is present to O iff `believes(O, present(T))` with `Confidence >= 0.5`. Agents with no belief row are **not** listed; the prompt already renders "no one else" for an empty list (`DramaPromptBuilder.cs:577-580`), which is exactly right.
2. `ActorView.LocationId` becomes the **viewer's own** location (`agent.LocationId ?? SceneLocationId`), not always the scene's (`ViewBuilder.cs:295`). Today every position is told "Location: `<scene>`", which is false for a watcher who is in the hallway watching through a door, and for anyone the plan renders off-scene.
3. `DramaPromptBuilder.LocationBody` gains the uncertainty vocabulary it already hints at: the "hidden vantage" line (`:566-575`, resolved from `Voyeurism > 45`) becomes "you can see X but X cannot see you"; a low-confidence belief renders as "you cannot see him, but you believe he is near"; and a character whose truth location is not the scene is never listed as present, however the scene location was detected.

The `BeliefsBody` needs no change (`:763-797`); it already prints `proposition = true (confidence, level, about, pretence, source)`. Once `AboutAgentId` and `Pretence` are populated, the brief reads correctly.

### D.5 What enforces it

`knowledgeOutsideView` already exists as the right check and already receives the right reference (`ViewSummary` = anchor + self + location + history + beliefs, `DramaPromptBuilder.cs:160-194`; wired at `DramaStepOrchestrator.cs:1395`, `RepairLoop.cs:1101`). It is model-checked, so it is the right *last* line of defence, and it needs two deterministic companions:

1. **Per-position presence.** `CheckAbsentAgents` (`DeterministicVerifier.cs:629-654`) currently takes one global `presence` list (`AgentPresence.ForState`, `:25-46`) and applies it to every position. It must take the position's **own** believed set, so that a character visible to one observer and hidden from another is judged per observer.
2. **Concealed-must-not-be-seen.** With `concealed(T)` true at the scene, a public-channel sentence that describes T being seen is a `Perception` violation (`absentAgentNamed` is the existing kind for the inverse; add `concealedAgentSeen`, or reuse `knowledgeOutsideView` as a deterministic kind once the view is known). This is the check that turns `Present` from a rendering nicety into an invariant.

Neither needs a new verification class: both are `Perception` (`VerificationRecord.cs:10-22`).

### D.6 Which of it already exists

| Piece | Status |
|---|---|
| A per-holder belief record with confidence/level/about/pretence/source | **exists** (`SocialModels.cs:55-63`) |
| Commit-time belief creation from a fact, scoped to a perceiver | **exists** (`StateCommitter.cs:334-393`, `CelEffects.cs:136-157`) |
| Perception that respects a channel (Public/Covert/Private/Backstory) | **exists** (`ViewBuilder.cs:433-452`, `StateCommitter.cs:764-816`) |
| A ladder of knowledge facts (suspect, notice, discover, evidence, hide-knowing) | **exists, fixed at 0.7/level 2** |
| A "discovers and pretends" arc basin | **exists** (`arc.discovery`, `pretends` basin, `closing.arc.discovery.pretends`) |
| `Pretence` plumbed into the prompt | **exists, always empty** |
| A place where a belief can age | **missing** (no decay, no clock term) |
| Per-observer presence | **missing** |
| Concealment | **missing** |
| Sight/audibility on a location | **missing** (`Privacy` and `Adjacent` are the only spatial data) |
| The belief projection actually written | **missing** (`DramaBeliefs` = 0 rows; `WriteBeliefsAsync` unused) |
| `AboutAgentId` / `SourceFactId` populated | **missing** (hard-coded `null`, `StateCommitter.cs:697,699`) |
| Genesis seeding of awareness | **missing** (`GenesisStateBuilder.Build` passes an empty beliefs dictionary, `:80`; `Fact.Truth` and `Fact.Channel` are carried but only into facts) |
| `sees()` that means seeing | **missing** (alias of `together`) |
| Deterministic knowledge check | **half** (`knowledgeOutsideView` model-only; `absentAgentNamed` uses truth) |

### D.7 The response gradient, expressed as parameters rather than a script

The legacy gradient - oblivious / suspects / knows-and-pretends / knows-and-accepts / watches / joins - decomposes into **six orthogonal axes**, and only two of them are knowledge:

| Axis | Drama home | Notes |
|---|---|---|
| **What he believes** (does he know) | `believes(h, present(w))`, `believes(h, suspected(h,w))`, `believes(h, discovered(h,w))` | today: ladder facts, fixed confidence, no decay |
| **Whether he shows it** (pretends) | `Belief.Pretence` + `hides-knows` + the `pretends` basin | today: scaffold, no content |
| **How much he tolerates it** | `agent.disposition.compersion`, inverse `agent.disposition.jealousy`, `dyad.trust` | today: dimensions exist but the ladder's effects are flat (`add(agent(husband).affect.jealousy, 4)` regardless of compersion) |
| **Whether he wants to watch** | `agent.disposition.voyeurism` | today: exists; consumed only for the voyeur vantage text (`Voyeurism > 45`, `LocationNodePromptComposer.cs:82-105`) |
| **Whether he wants to join** | not a dimension: an intention (`desires`, storylet `agenda:*`, `drive.pursuit`) | today: `Swinger - Full Participant` legacy profile had no Drama home; `sexself.swinger` preset exists |
| **How much exposure he will accept** | `agent.disposition.riskTolerance` (+ `discretion` for the concealment side) | today: exists |

That is the parameterisation: **2 (knows) x 2 (shows it) x 5 (tolerance) x 5 (voyeurism) x 3 (join intent) x 5 (risk) = 1,500 behaviour regions**, not 4 named scripts. The four legacy rows are four points in that space, not four switches - which is exactly what a character preset is.

### D.8 What moves a belief today (and what does not)

Worth stating plainly, because "suspicion facts, perceived evidence, confidence thresholds" is the part most easily assumed to exist:

- **What moves it:** one mechanism only - a `believe(...)` effect in a fact type's `influence`, run per perceiver at commit (`StateCommitter.cs:334-393`). The perceiver is resolved by **truth location** for `Public` facts, by the plan's covert actors/noticers for `Covert`, and by the named args for `Private` (`:764-816`). A `Private` fact naming two agents reaches **both of them** in the view (`ViewBuilder.cs:446-448`), even though only the influence's `perceiver` arg forms a belief (`:837-857`). So `hides-knows(a=wife,b=husband)` gives the wife the belief and gives the husband the *fact line* in his perceived history. That is a knowledge leak in the brief, from the same shape as C.1.
- **What does not move it:** prose. A prose-originated `Interpretive` fact (which is what `suspected`, `noticed`, `hides-knows`, `alibi-doubted`, `feigns-innocence` are) is accepted into the journal but its effects and influence are **withheld** (`FactReconciler.cs:280-300`; the key goes into the withheld set the committer skips at `StateCommitter.cs:240-244`). Only a storylet-decided outcome can move belief on those types. A scene in which the husband visibly forms a suspicion therefore changes no belief unless a storylet already decided it.
- **Thresholds:** none. There is no "confidence above 0.5 counts as knowing" anywhere; `Belief.Confidence` is rendered to the prompt and readable in CEL (`StateCelView.BeliefValue`) but no selection, arc or contract consults a threshold. The ladder's five types all sit at 0.7/level 2, so a threshold would separate nothing today.
- **Pretence:** the parameter exists and every content declaration passes the empty string - 12 fact types (`asked`, `told`, `lied`, `confessed`, `noticed`, `suspected`, `discovered`, `evidence-found`, `hides-knows`, `feigns-innocence`, `alibi-believed`, `alibi-doubted`) all spell `pretence: ''`. Two of them point in opposite directions: `hides-knows` gives the belief to the **hider** (`perceiver: a`), `feigns-innocence` gives it to the **observer** (`perceiver: b`). "He knows and pretends not to" is therefore expressible twice, in two incompatible shapes, with an empty pretence string in both.

### D.9 Relationship to the parallel scene-framing design

`SCENE-FRAMING-DESIGN.md` (written in parallel; read here at its current state) reaches the same conclusion from the frame side and adds the prompt contract. The two documents fit as follows, and the seam should be kept explicit so the pack does not grow two concealments:

| This document | `SCENE-FRAMING-DESIGN.md` | Relationship |
|---|---|---|
| Observers' *belief* of who is present (`believes(o, present(t))`) | §A.4 "belief header", the `PRESENT` leak rule | Same conclusion; this document supplies the state and the producer, that one supplies the prompt section and the contract clause |
| `AgentRuntime.Concealed` - **an observer hiding** | `dyad.concealment` - **the pair's cover** | **Different axes, both needed.** Their concealment is what the pair uses so a third party does not see *them*; mine is what a watcher uses so the pair does not see *him*. They compose: the pair's exposure is `1 - dyad.concealment` against the watcher's sightline; the watcher's visibility is `AgentRuntime.Concealed` against the same sightline |
| `LocationDefinition.Sight` / `.Sound` | `voyeurDescription` + adjacency + the place sound band (§A.1, §D.9) | Their design derives sight from the voyeur vantage text and adjacency in `SceneBriefBuilder`; this document proposes making it a number on the location so `sees()` can stop being `together()`. Either works; a number is what a CEL predicate can read |
| Truth predicates (`present`, `together`, `alone`) vs belief predicates (`believes`) | §D.8 vector 2: `alone()` is actual aloneness and is the wrong term for "they think they are alone" | Identical finding, identical fix (a belief-side predicate), named here and there |
| Same-room hidden observer is in scope; here is the smallest state | §G open question 2 asks whether it is in scope | The scope call is theirs; the state in D.1-D.3 is the answer if it is |

The one place the two documents could drift is concealment: if `dyad.concealment` is later asked to serve "the watcher is hidden" as well as "the pair is covered", the single number will be wrong for one of them (a pair under a blanket is concealed; a watcher behind a curtain is concealed *from* them). Keep two names.

---

## E. What NOT to do

### E.1 Do not let a belief be filled from truth - `RolePlayCharacterStateMutator.cs:65-69`

This is the module's central mistake and the one most likely to be copied, because the branch *looks* conservative (confidence 35). A belief must be a function of the observer's evidence, never of the target's state. If there is no evidence, the correct output is **no belief** (or a `last-known` value at its aged confidence), not the truth at a low number. The legacy branch also destroys the distinction the whole design depends on: a 35% true belief is indistinguishable from a 35% stale guess, so neither the prompt nor a verifier can tell "he half-suspects" from "he is right but unsure".

### E.2 Do not collapse sight, proximity and audibility into one boolean - `RolePlayCharacterStateMutator.cs:61,64`

`HasLineOfSight` and `IsInProximity` are written as a pair, so the type system offers four states and the producer only two. The one test that needs the third state builds it by hand (`RolePlayScenePresenceHelperTests.cs:108-114`). The genre's core scene - hidden, adjacent, audible, unseen - is exactly the state the model cannot write. Sight must be a property of the *place* (plus concealment of the target), proximity a property of co-location, audibility its own property; then "hidden but audible" is representable without a per-pair matrix.

### E.3 Do not use decay constants with no evidence model - `:70`

`-15` clamped to `[20,85]` is not a model of forgetting: it is per detection, so it depends on how often the LLM detector ran, not on elapsed story time. A scene that runs twenty turns in one minute decays twenty times; a time skip decays once. If confidence is to mean anything, it must be a function of the clock (`UpdatedUtc`, `Clock.Minute`) and of what was perceived (a sound is weaker evidence than a sighting), and it must be able to reach "unknown". The floor of 20 is the opposite of forgetting: it guarantees every character always has an opinion.

### E.4 Do not compute presence from a global list - `ViewBuilder.cs:238-245`, `DeterministicVerifier.cs:40-42`, `CastPresence.cs:68`

Three different modules answer "who is here?" from `LocationId == scene`, once, for everyone. That is the reader's view, not any character's. It produces the two failure shapes the design is trying to avoid: a concealed watcher appears in the pair's `Present:` list (leak), and a character who is in the room but believed absent (or believed present while absent) cannot be rendered at all. `CastPresence` and `IsolationWatch` are good *director diagnostics* over truth and should stay truth-based; the *prompt* must use belief.

Also do not recompute presence from truth at every read. The legacy module's one genuinely good property is that it recomputes belief **once, at a known point** (after detection) and lets it go stale. A belief that is re-derived on every read is not a belief.

### E.5 Do not turn an archetype into a behaviour switch - the awareness profiles (secondary)

The operator's earlier ruling stands: **the persona is a label only; dimensions must drive behaviour.** The legacy profiles are a useful example of both halves of that rule.

What they are: four rows in `HusbandAwarenessProfiles` (`DreamGenClone.Web/data/dreamgenclone.dev.db`), a table of seven 0-100 columns plus a free-text `Notes`:

| Name | Aware | Accept | Voyeur | Particip | Humil. | Encourag. | Risk | Description |
|---|---|---|---|---|---|---|---|---|
| Oblivious Husband | 10 | 20 | 5 | 0 | 0 | 5 | 10 | Unaware and non-participatory baseline |
| Curious Observer | 85 | 70 | 80 | 20 | 20 | 45 | 40 | Aware and interested but mostly observational |
| Proud Hotwife Partner | 95 | 90 | 85 | 70 | 10 | 80 | 65 | High acceptance with enthusiastic facilitation |
| Swinger Fantasy - Full Participant | 100 | 100 | 10 | 100 | 0 | 90 | 75 | Fully consenting, enthusiastically participating, no observer role |

What consumes them: the type is `[Obsolete]` (`HusbandAwarenessProfile.cs:3`); the service is `[Obsolete]` and its `EnsureDefaultsAsync` is private and uncalled (`HusbandAwarenessProfileService.cs:8, 69`); the guidance generator injects `IHusbandAwarenessProfileService?` and never uses the field (`ScenarioGuidanceGenerator.cs:21, 35`); startup migrates the rows into `CharacterProfiles` (`SqlitePersistence.cs:2492-2516`, dropping `HumiliationDesire`) - three of the four survive under their names in the dev DB (`Oblivious Husband`, `Proud Hotwife Partner`, `Swinger Fantasy - Full Participant`; `Curious Observer` is not among them) and **17** `CharacterProfiles` rows carry an `Awareness` encounter key that the frame generator still reads, alongside **13** carrying `HusbandAwareness`; the RP prompt renders them as **tier text** via `CharacterBehavioralFrameGenerator` -> `CharacterBehavioralFrames` -> `BehavioralFramesSlot` (`CharacterBehavioralFrameGenerator.cs:93-138`, `BehavioralDimensionCatalog.cs:39-73`, `BehavioralFramesSlot.cs:167-209`). The two live `AwarenessLevel` readers return constants: `ResolvePersonaAwarenessLevel` returns `2` (`CharacterDataSlot.cs:298-302`) and `ResolveAwarenessFromProfileId` returns `null` with a "future enhancement" comment (`RolePlayContinuationService.cs:2127-2134`).

Why it is not the belief mechanism: nothing in this table is per observer, per target, or time-varying. `AwarenessLevel` is a *prior* on what the husband knows at session start; `AcceptanceLevel` is a *stance*; neither is a belief about a proposition. The profiles are the husband's **response archetypes**, and the fact that the operator remembers them as the believed-vs-actual module is exactly the conflation this document exists to prevent.

Where the legacy code is already fragile here, and must not be copied:

1. **A profile that gates content by name.** `Voyeurism > 45` is `LocationNodePromptComposer.IsVoyeurPath` (`:82-105`), consumed by `DramaCastVoyeurResolver` (`:52`) and by the hidden-vantage line (`DramaPromptBuilder.cs:568-575`). A single threshold over one legacy encounter stat decides whether a character gets a hidden vantage - a number from a migrated profile, not a dramatic state, and a character above 45 sees the vantage whether or not the location has one (`voyeurDescription` is null for all seven locations in the Party setup).
2. **A consumer that reads `AwarenessLevel` directly as a probability.** None does today, and the two that try return constants. That is the shape to keep out: `AwarenessLevel = 85` is not "85% likely to know"; it is a bucket whose 4th tier text is "He is fully aware of the encounter and is present with that knowledge" (`BehavioralDimensionCatalog.cs:43`). If the number is ever wired to a probability, the same number means two things.
3. **Conflating awareness with acceptance.** The four rows are monotone in both (`10/20`, `85/70`, `95/90`, `100/100`), which makes the pair look like one axis. The interesting character - knows and does not care, or knows and cares but does not act - is a point the table cannot express, and the `Curious Observer` row has to say it in prose in `Notes` ("fully aware ... chosen to observe - not confront, not interrupt").

### E.6 Do not fork the rule into two implementations - `RolePlayEngineService.cs:8417-8543`

The private copies of the four helpers are unreachable except `ClearLocationState`. Delete them in the same change that touches the mutator, or the next fix lands in the wrong file.

---

## F. Staged plan (consistent with S1-S4)

S1 = evidence/harness. S2 = walking skeleton (Drama on "The Party"). S3 = social depth (character model + full genesis). S4 = director depth (arcs, consequences, verifier depth). Each stage below states its rendered-session verification.

### S1 - measure, do not build

| # | Work | Verification |
|---|---|---|
| S1.1 | Extend the `legacy` harness report with a belief-divergence table per session: for every (observer, target) pair, `source`, `confidence`, `perceived == truth`, `truth.IsHidden`. No product change. | The harness JSON shows the `assumed`-branch rate and the `last-known` floor rate; a session with a concealed character (if one can be produced) shows zero hidden rows, proving C.2 |
| S1.2 | Add the Drama-side counter to the same report: committed steps, belief deltas in `DeltasJson`, rows in `DramaBeliefs`, and the `(confidence, level, pretence, about)` distribution. | Reproduces the 575 / 78 / 0 / all-0.7-2-""-null measurement in section B on the operator's machine, so the projection gap is a number, not a claim |

### S2 - make the existing belief machine honest (no new semantics)

| # | Work | Verification |
|---|---|---|
| S2.1 | Call `WriteBeliefsAsync` from `AppendCommittedStepAsync` (or delete `DramaBeliefs` from the contract and document that the head state is the only truth). Prefer the write: an operator query surface is worth one call. | Run one Drama session to 5+ steps; `select count(*) from DramaBeliefs where SessionId=...` equals the head-state belief count; `drama-rebuild-projections` produces the same rows |
| S2.2 | Populate `AboutAgentId` and `SourceFactId` when a `believe(...)` is created from a fact (derive `about` from the pattern's agent-typed arg; set `source` to the fact id in `StateCommitter`'s perception stage). | A snapshot shows non-null `aboutAgentId`/`sourceFactId`; the prompt's belief line renders "about <name>, source <fact>" |
| S2.3 | Stop leaking a private fact's content to the party it is concealed from: a `Private` fact is perceived by its explicit holder argument when present (`holder`/`owner`), else by the args it names; the influence's `perceiver` continues to decide who forms a belief. | Offline test: `hides-knows(a=wife,b=husband)` produces a belief for the wife only and **no history line in the husband's view**; in a rendered session the husband's prompt has no concealment line |
| S2.4 | Delete the three dead private copies in `RolePlayEngineService.cs:8424-8543`; keep `ClearLocationState` where it is or route it to the mutator. | Build clean; grep finds one implementation |

No content changes in S2.

### S3 - concealment, sightlines, per-observer presence

| # | Work | Verification |
|---|---|---|
| S3.1 | `AgentRuntime.Concealed` + `ConcealUpdate` + `hide(a)`/`reveal(a)` CEL effects; `concealed(x)` predicate. Journaled like a move. | A session where the husband conceals in the hallway: the pair's prompt says "Present: no one else"; the husband's says "you can see them and they cannot see you" |
| S3.2 | `LocationDefinition.Sight`/`.Sound` (0-100) on the seven Party locations; predicates `sees`, `near`, `hears`; `sees` stops being `together`. | A rendered beat in `hallway` (low sight) and `guest-room` (open): the pair can be heard through the door but not seen; the position prompt reflects it |
| S3.3 | A commit-time perception stage (domain, pure): for each ordered pair, `sees` -> `believes(present(T))` at 1.0; `hears` only -> 0.6 level 1; neither -> age the existing belief by clock and let it reach "unknown"; no evidence and no belief -> **no row**. | Head snapshot shows the three confidence tiers; a 40-minute gap decays a belief but does not reset it; a never-co-located pair has no belief at all (the exact inverse of C.1) |
| S3.4 | Genesis seeds awareness: `CastMember.StatedFacts` / a genesis rule writes `present`/`suspected` beliefs for the husband from his preset (perceptiveness/attentiveness gate the draw; `husband.oblivious` starts with none, `husband.watchful` may start with one at low confidence). | Two seeds, same scenario, presets `husband.oblivious` vs `husband.watchful`: step-0 belief counts 0 and 1 (or 1 at <0.5), and the resulting five beats differ |
| S3.5 | `ViewBuilder`: `Present` from beliefs (D.4 item 1); view `LocationId` from the viewer (item 2); uncertainty lines in `LocationBody` (item 3). | A concealed watcher is absent from the pair's `Present:` and present in his own; the pair's `Location` is the room they are in; a low-confidence belief renders as uncertainty |

Pack additions at S3 (rough counts): **2-3 FactType** entries (`present`, `saw-at`, optionally `concealed` if concealment is fact-derived), **0 new LocationDefinition** entries (7 existing get 2 numbers each), **0-2 GenesisRule**, **0-2 Storylet** (convert `husband.watchful` from `move_to('husband','wife')` to `hide` + watch), **1 VerifierPolicy row** only if a new class were added (it is not: reuse `Perception`). Total ~**10-14 entries**.

### S4 - enforcement and the gradient

| # | Work | Verification |
|---|---|---|
| S4.1 | Per-position `AgentPresence` in the deterministic verifier, from that position's view; add `concealedAgentSeen` as a deterministic `Perception` kind. | A render that has the husband described watching from the doorway while he is concealed and unseen is rejected with that kind; the repaired render passes |
| S4.2 | Make the ladder's confidence and effect gradient derived, not fixed: `suspected`/`noticed` confidence from the perceiver's `perceptiveness` and the evidence type; the jealousy/tension response scaled by `compersion`/`jealousy` rather than flat `+4`. | Two husbands, same beat, compersion 10 vs 85: different `affect.jealousy` deltas and different belief confidence; the arc basin reached differs |
| S4.3 | `arc.discovery` predicates read beliefs (`believes(husband, discovered(...))`, `believes(husband, suspected(...))`) and `Pretence` is populated by the `hides-knows` beats (`pretence: 'conceal'`). | The `pretends` basin is reachable from a session in which the husband discovers and hides it; the prompt carries the pretence and the close does not reveal it |
| S4.4 | `IsolationWatch` gains a believed variant: a principal alone **and** believing he is unobserved, versus alone and aware he is watched. | A session with a concealed watcher and a principal alone produces the first shape, not a false "isolated" warning |

---

## G. Open questions (max five)

1. **Is concealment binary or graded?** `hide(a)` as a boolean is the minimum; "he is behind the curtain, visible if you cross the room" wants concealment against a sightline rather than a flag. If the answer is graded, concealment becomes a per-(agent, location) number and the perception stage compares it to `Sight`.
2. **Does a believed location need to be a belief, or is the perceived-fact history enough?** This document recommends the history (D.2). If the UI must show a "believed map" per character at a glance, the projection table becomes attractive again and its retraction semantics need deciding.
3. **Who may write concealment?** Prose extraction (`extracted` fact), a storylet effect, or only the director's plan? The legacy module's failure was that nothing wrote it; the Drama answer has to name the writer or the same hole reopens.
4. **Should `knows` and `pretends` be one belief or two?** `Belief.Pretence` is a string on the belief; an alternative is a separate `pretends(a,b)` belief that the concealer holds. The string is cheaper and already plumbed; two beliefs are queryable in CEL. The `pretends` basin currently keys on the fact, not the belief.
5. **What confidence does "no belief" render as?** The prompt currently says "Present: no one else" when the list is empty, which asserts absence. For a character the observer has never perceived, "no one else" is right; for one who is merely stale, "you do not know" is right. The two cases need different prose and the split is a design decision, not an implementation one.

---

## Appendix A - the awareness profiles, in one place (secondary)

The four rows and their seven values are in E.5. What follows is the inventory the original brief asked for, kept here so the module is not lost, and mapped onto Drama's dimensions so the four archetypes can become **preset ranges** rather than labels.

### Appendix A.1 - Selection: fixed, not sampled

The profile is chosen per character at session creation and stored as a character-id -> profile-id dictionary (`CharacterEncounterProfileIds`, `RolePlayStateRepository.cs:1236-1241`), snapshotted into the session. There is no sampling, no drift, and no per-turn re-resolution: whatever `AwarenessLevel` the profile had at creation is the number the prompt receives for the whole session. That is why the profiles are *archetypes* and not a knowledge model: the husband's awareness cannot change during play.

### Appendix A.2 - The seven dimensions in Drama's dimension space

Measured pack reality (at the time of reading; the finish-system work in flight adds entries): **76** `DimensionDefinition` entries (52 `Agent`, 14 `Dyad`, 4 `Couple`, 1 `Location`, 2 `Session`, 3 `World`; the brief's "62" does not match the pack - the Agent count alone is 52), **42** `CharacterPreset` entries (8 `husband.*`), **157** storylets, **78** fact types.

| Legacy dimension | Current behaviour (what the tier text does) | Drama home | Verdict |
|---|---|---|---|
| **AwarenessLevel** | 4 tiers from "completely unaware" to "fully aware and present with that knowledge" (`BehavioralDimensionCatalog.cs:39-43`). Static, chosen at creation | No dimension. It is a **belief** (`present`/`suspected`/`discovered` with confidence), plus `agent.disposition.perceptiveness` + `attentiveness` for the *ability* to form one | **needs belief state, not a dimension.** Do not add `disposition.awareness` |
| **AcceptanceLevel** | 4 tiers from "any discovery would result in angry confrontation" to "fully at ease" (`:45-49`) | Nearest: `agent.disposition.compersion`; pressure comes from `agent.disposition.jealousy`; `dyad.trust` sets the baseline | **reuse compersion + jealousy + trust as-is.** No new dimension. Note acceptance is a stance toward a fact, compersion a disposition - the pair covers it without a new number |
| **VoyeurismLevel** | 4 tiers from "no desire to observe" to "actively watching, will not interrupt" (`:51-55`) | `agent.disposition.voyeurism` (exact, 0-100) | **reuse as-is** - the one clean 1:1 |
| **ParticipationLevel** | 4 tiers from "will not participate" to "co-primary participant" (`:57-61`) | Not a disposition: `drive.pursuit` + `disposition.assertiveness` + `sex.libido` are proxies, but joining is an **intention** (desire/`agenda:*`) | **does not fit a dimension; do not add one.** Express it as an intention + storylet eligibility |
| **HumiliationDesire** | 4 tiers, already dropped by migration (`SqlitePersistence.cs:2503-2510` omits it) | No dimension; `disposition.selfRegard` is not the inverse | **does not fit a dimension; make it a desire/fantasy tag** (`fantasies: ["humiliation"]`), 0 new dimensions |
| **EncouragementLevel** | 4 tiers from "no sign of approval" to "openly encourages and facilitates" (`:63-67`) | A behaviour output, not a trait; driven by acceptance + participation intent + `disposition.warmth` | **does not fit; do not add a dimension.** It is what the render does, not what the character is |
| **RiskTolerance** | 4 tiers from "would shut it down at any exposure risk" to "comfortable with significant exposure" (`:69-73`) | `agent.disposition.riskTolerance` (exact) | **reuse as-is** |

Verdict summary: **3 reuse as-is** (Voyeurism, RiskTolerance, and Acceptance via compersion+jealousy+trust), **1 needs belief state instead of a dimension** (Awareness), **3 do not fit a dimension** (Participation as intention, HumiliationDesire as a desire tag, Encouragement as behaviour output). **Zero new dimensions are required** for the gradient; one new belief/proposition family is.

### Appendix A.3 - How the four archetypes become preset ranges

The pack already does this, and it already says the right thing. `husband.oblivious` and `husband.watchful` are `CharacterPreset` entries whose payload is a list of **ranges**, not numbers:

```json
{"layer":"Personality","roles":["role.husband"],
 "ranges":[{"path":"disposition.perceptiveness","min":0,"max":20},
           {"path":"disposition.voyeurism","min":0,"max":15},
           {"path":"disposition.riskTolerance","min":0,"max":20},
           {"path":"disposition.compersion","min":0,"max":20},
           {"path":"disposition.attentiveness","min":0,"max":20}, ...],
 "traitTags":["inattention","distance"]}
```

and `husband.watchful`'s description already states the rule this document is arguing: *"Perceptive and jealous; the suspicious belief is reachable, never a start state"* (`content/drama/CharacterPreset/husband.watchful.md:9`). That is the correct reading of the legacy archetypes: they are distributions over dimensions, and the *belief* that corresponds to "aware" is produced by play, not by the preset.

So the mapping of the four legacy rows is:

| Legacy row | Drama presets | Converted to |
|---|---|---|
| Oblivious Husband | `husband.oblivious`, `husband.distracted` | low `perceptiveness`/`attentiveness`, low `voyeurism`, low `compersion`; **no awareness belief** at genesis |
| Curious Observer | `husband.watchful`, `sexself.voyeur` | high `perceptiveness`, high `voyeurism`, mid `compersion`, mid `riskTolerance`; may start with a low-confidence `suspected` belief |
| Proud Hotwife Partner | `sexself.cuckold`, `sexself.sharing`, `husband.confident` | high `compersion`, low `jealousy`, high `voyeurism`; `discovered` belief may be a start state here, `pretence` empty |
| Swinger - Full Participant | `sexself.swinger` | high `compersion`, **low** `voyeurism`, high `drive.pursuit`; participation is an intention, not a dimension |

### Appendix A.4 - What the legacy pack still has that Drama does not

`BehavioralDimensionCatalog` turns a dimension value into one of four **sentences** and the legacy prompt carries those sentences verbatim (`BehavioralFramesSlot.cs:54`, `:167-209`). Drama's `SelfBody` renders the raw numbers (`State: disposition.voyeurism=62.4, ...`, `DramaPromptBuilder.cs:479-485`). Whether the Drama model should read numbers or tier prose is a content-authoring question (none of G's five covers it); what is worth recording is that the conversion from number to behaviour used to be explicit and authored, and is now implicit in the model's reading of a float.
