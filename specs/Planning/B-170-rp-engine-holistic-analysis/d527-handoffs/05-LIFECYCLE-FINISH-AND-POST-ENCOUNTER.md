# D-527 Specialist Handoff 05 — Shared Encounter Lifecycle, Finish, Resolve, Return & Post-Encounter

**Status:** PROPOSED (second-pass red-team handoff; no implementation authorised).

**2026-12-21 policy/lifecycle slice override:** `[code]` `EncounterPolicyContext` and `SceneBoundary` now resolve
opening and material successor policies from handoff 01's authored table. Canonical participant reads and committed
join/leave folding prevent a later joined-man finish from opening a second scene. Shared terminal finishes wait for
every non-departed man; partial departure re-resolves the remaining company without resetting landed-act history.
`EncounterPolicyResolverTests` proves these cases. This is not completion of split release, post-encounter transport
or real-night acceptance; the historical defect table below is superseded only for these tested boundary cases.

`[code]` The policy-aware boundary still honors discovery, explicit boundaries and `RoomInterruption`; the latter
receives only moves by agents outside the encounter's inner circle, so a joining participant is not a room intruder.
**Addresses:** `I-48` (`SceneBoundary.GroupCloseReason` bugs), `I-52` (first-other reads in finish/post-encounter),
multi-man release semantics, and removing all `FirstOtherAgentId` production call sites.

---

## 1. Verified Defects in Current Lifecycle Code `[code]`

| Defect | Code Location | Why It Breaks Multi-Man Encounters |
|---|---|---|
| Premature group close on 1 departure | `SceneBoundary.cs:632` (`GroupCloseReason`) | `if (!AllTogether(request.Locations, participants)) return SeparationReason;` — one man leaving a 3-man scene closes the entire encounter even when wife + remaining man stay together! |
| Missing terminal-finish close for groups | `SceneBoundary.cs:625-668` | Unlike `CloseReason` (`:774`), `GroupCloseReason` NEVER calls `PairNamesTerminalFinish`; it checks only `IsSatiated` (which in Party names only `manual`/`oral` for `OtherBinding`, i.e., first man only!). Penetrative/grinding group finishes never close by satiety! |
| Orphaned 2nd-man `act-in-progress` | `SceneBoundary.cs:524` | On group close, `SceneClosedActClose` runs ONLY for `(group.A, group.B)`, leaving `(wife, other2)`'s `act-in-progress` open! |
| Stage 3b route reads `OtherBinding` | `SceneBoundary.cs:589` | Looks up only first bound pool man when appending a routed successor frame. |
| Finish heat & moves read first cast man | `FinishMoveSelector.cs:157-177`; `FinishSelectionPolicy.cs:46-68` | `other is null && DramaRoles.IsOtherMan(agent.Role)` reads **Dean's** assertiveness/ejaculation and `(Becky, Dean)` heat even when **Sam** is finishing! |
| Single-pair finish release | `PostCrossing.cs`; `StateCommitter.cs:1190-1240` | Full wife arousal drop (`-30`) fires on the first terminal finish — if Man A finishes while Man B is still active under `AllActiveMenMustFinish`, wife arousal plunges prematurely! |
| Single-man post-encounter & 7 `FirstOtherAgentId` sites | `PostEncounterState.cs:87-105`; `DramaStepOrchestrator.cs:1086, 1371, 1690, 2469, 4287, 5051, 5102` | `other ??= agent` and `FirstOtherAgentId(state)` assume one other man for witness checks, contracts, `FinishMemory`, `SceneBudget`, and `OtherManAway`! |

**Operator-ruled FinishPolicy:** a shared encounter uses `AllActiveMenMustFinish`; every non-departed active other
man must have a terminal finish (each with his own finish move/landing) before the shared scene closes. A
one-other-man encounter keeps its behavior because the same rule has one finisher.

---

## 2. Target Shared-Encounter State Transitions (Single Owner: `SceneLifecyclePass`)

### Opening (`scene-open` + `encounter-frame` v2 + `speech-mode[]`)
- Triggered when a verified landed intimate act (or terminal finish) has no matching `ActiveEncounter` in `ActiveEncounterRegistry`.
- Assigns `SceneNumber = totalOpens + 1`, `EncounterId = $"enc:{stepIndex}:{sceneNumber}"`.
- Writes `scene-open {a: wife, b: primaryOther, scene, loc, participants}` (canonical `";"`-joined inner-circle IDs), `encounter-frame` v2 (`schemaVersion: 2`, `seq: 0`), and one `speech-mode` per bound rendering participant.
- Invariant: no opening participant may already be `Active` in another open encounter (`DRAMA-CFG-003`).

### Mid-Encounter Join (`encounter-joined` + successor `encounter-frame` + joiner `speech-mode`)
- **Operator-ruled DQ-4 B:** triggered ONLY by a committed `advance:join` beat accepted by the **wife and the joining
  man**; there is no existing-man join vote/`requireExistingMenConsent` and no unanimity requirement across the whole
  participant set. Existing men retain independent per-act/finish/boundary refusals. A join never makes an existing
  man participate in an act he refused.
- Writes `encounter-joined {encounter, scene, agent: joinerId, by: initiatorId, path}`.
- Re-resolves `EncounterPolicy` over the expanded `EncounterParticipantSet` and appends successor `encounter-frame` (`seq + 1`), preserving `EncounterId`, `SceneNumber`, and `ActsLanded`.
- Draws and writes a seeded `speech-mode` baseline (`DialoguePlanner.Baseline`, stream `"speech"`) for `joinerId` on the join step!

### Partial Departure & Refusal (`encounter-left` + successor `encounter-frame` or `scene-close`)
- When one active other man `M` leaves `Frame.CurrentLocationId` (via declared move/prose move) or commits a pair-scoped `advance-refused`/`boundary-asserted` with the wife:
  1. Write `encounter-left {encounter, scene, agent: M, reason: 'departed' | 'refused'}`.
  2. Close `act-in-progress` for `(wife, M)` only (`how: 'separated' | 'refused'`).
  3. Count remaining `Active` other men co-located with `wife`.
  4. If `remainingActive >= 1` AND `frame.AllowPartialDepartureContinuation`: re-resolve policy and append successor `encounter-frame` (`seq + 1`) — encounter continues!
  5. Else: close encounter (`scene-close {reason: 'separation' | 'declared'}`) and close `act-in-progress` for EVERY participant!

### Finish & Split Release (`FinishPolicy` + `PostCrossing`)
- `FinishMoveSelector.ForState(agents, wifeId, finishingManId, openActCode, moves)` and `FinishSelectionPolicy.WifeHeat(state, wifeId, finishingManId, scenePrivacy)` take the **explicit bound `finishingManId`** — zero first-other lookup!
- Thresholds (`IntenseWifeHeatThreshold`, `DominanceMargin`, `OverrideArousal`, `OverrideThrill`, `OverrideSelfRegard`, `FacialIntensity`) come from UI-backed `EngineSettings.finish` (zero C# constants!).
- When terminal HIS `finish {a: finishingManId, b: wifeId, scene}` commits:
  1. **Per-finisher release (`PostCrossing.ReleaseFinisher`):** apply his arousal/tension release deltas (`EngineSettings.commit.release`) to `finishingManId`; transition `finishingManId` from `Active` → `Finished` (ineligible to finish a second time in this `SceneNumber`; may remain in room, watch, or depart).
  2. **Evaluate `frame.FinishPolicy` — operator-ruled `AllActiveMenMustFinish` for a shared encounter:** satisfied iff every non-departed other man in the encounter's participant set is `Finished` (`activeUnfinishedCount == 0`). The encounter does NOT end on the first man's finish. A departure before finishing removes that man from the active requirement, but the remaining unfinished active men must still finish; no wife/husband finish requirement is implied by this rule.
  3. **If satisfied (and `!openedThisStep`):** write `scene-close {reason: 'satiety'}`, close `act-in-progress` for **EVERY** participant in `EncounterParticipantSet`, and run **Encounter-End Release (`PostCrossing.ReleaseEncounterEnd`)** on wife & husband!
  4. **If NOT yet satisfied:** encounter stays open, `FinishPending` stays true for the remaining unfinished active man(s), and wife's arousal does NOT receive the full encounter-end drop yet!

### Resolve, Watcher Return, Wife Return & Post-Encounter
- **Resolve (`FinishUnresolved`):** true while `SceneNumber` closed with `>= 1` terminal HIS `finish` lacking a later `finish-resolved` for that `SceneNumber`. Supports either per-finish resolve or combined encounter resolve; `FinishMemory.Build(facts, sceneNumber)` collects **ALL** terminal finishes and resolves of `SceneNumber` (each man's name, act, landing, and residue)!
- **Watcher Return (D-378 preserved):** `WatcherPov` already checks all bound participants via `SeesAParticipant` `[code: WatcherPov.cs:197]`; `WatcherReturn.AwaitingReturn` holds `FinishReturnPending` until `conceal.watcher.return` commits `watcher-returned`, and his return `PrivateDirectives` carry the full multi-finish `FinishMemory`.
- **Wife Return (`finishresolve.return`):** carries the full multi-finish `FinishMemory` in her private directives (no `FirstOtherAgentId`!).
- **Post-Encounter (`PostEncounterState`):**
  - Replaces singular `OtherManAway: bool` with `OtherMenAway: IReadOnlySet<string>` populated from the closed encounter's **participating other-man IDs only** (operator-ruled DQ-7b); uninvolved cast men stay in world/party beats. A participating man's later physical presence is still tracked by his actual location/departure state.
  - Replaces `PostEncounterState.MaxBeats = 10` and `WorldBeatsBeforeRealization = 2` with UI-backed `EngineSettings.postEncounter`.
  - Retires hardcoded `SituationTerms` inside `PostEncounterState.Build` (`PostEncounterState.cs:225-241`).
  - Deletes `DramaStepOrchestrator.FirstOtherAgentId` (`:5051`) and all 6 call sites!
