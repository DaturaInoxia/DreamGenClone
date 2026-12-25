# D-527 Specialist Handoff 07 — Content Migration, Operator-Edited DB Rows, Guided Editors & `HeadlessSimulator` Parity

**Status:** Phase 7 headless/preview parity is approved and in progress. The minimal Phase 6 participantSpec/content/editor
slice in §3 is separately operator-approved and implemented. Operator-row migration, the broader editor work, and
live-night acceptance remain unimplemented.
**Addresses:** Finding E (`I-527-E` — live multi-man proof absent!), Finding F (`I-527-G` — preserving the 2 active
operator-edited DB rows!), Challenge #10 (`HeadlessSimulator` operator-path parity), and `I-51`, `I-52`.

### Scoped schema/editor implementation record

[code] `Storylet.ParticipantSpec` now has a typed, validated payload shape and the existing Storylet editor exposes its
fields through the shared descriptor renderer. [code] The Scenario Setup descriptor exposes its existing required
`maxOtherMen` capacity field. [code] The current `EncounterBinder` still reads roles and group declarations, not
`ParticipantSpec`; these editor fields do not claim to enable dynamic binding. [code] No storylet/FactType content,
operator DB row, pack manifest, app, or harness was changed.

[inference] The remaining content portion is not safely authorable from this proposal alone: exact participant policies
per family and the group acts' standard intimacy-step/exposure mapping are not specified. Resolve those values against
an operator-approved content decision before migrating existing storylets or adding the proposed beats.

`[code; test]` `StoryletEditorTests` and `ScenarioSetupTests` pass 5/5. The requested combined filter ran 124 tests:
121 passed and 3 failed outside the new schema/editor tests:
`GroupCollectionCompleteTests.LevelProofE_CollectionActsWorkWithoutAnyGroupScene_TwoMenSeparateBeats`,
`MultiOtherMenCompleteTests.LevelProofB_AnOtherBoundBeatBindsBySlotIndex_AndNeverMixesTheTwo`, and
`GroupCollectionCompleteTests.TheGroupSceneBoundary_OpensOneEncounterForTheGroup_NotOnePerPair`. Those reds were not
changed or repaired in this scope; their baseline status was not rechecked.

---

## 1. Live Multi-Man Evidence Truth (`I-527-E`, `[journal: evidence-d527/]`)

Direct audit of all 8 sessions in `evidence-d527/cast-*.json` and `evidence-d527/group-facts.json` confirms:
- **7 of 8 sessions** (`020dc906`, `1077f996`, `342a2401`, `4eec4d96`, `703f6f21`, `882f9755`, `9d5555aa`) have **only ONE `other`** in their resolved state (`a9e0782a-...`, Dean). None of their `group-act` rows involves two other men (`882f9755` step 7 and `342a2401` step 3 are wife + Dean + husband; `020dc906` step 19 is a Prose bug duplicating Becky in `a` and `c`).
- **1 older session (`4f1b1890`, 2026-11-24)** had a legacy pre-E1 cast entry `AgentId: "other2", Role: "other2"` beside Dean, and its only `group-act` (step 17) was `Prose`/`Public` with `{a: Becky, b: Ken, c: "other2"}` — NOT an engine-managed two-other-man encounter!
- **Why recent Party sessions had only Dean `[journal: evidence-d527/operator-rows.json & pack-state.json]`:** the operator-edited active `ScenarioSetup a3f6e87d-a6b0-4161-9888-efec7db35039` **v25** (created `2026-12-03`) overrides the ContentPack's 2-man Party setup (`skippedOperatorEdited`), so live sessions ran with Dean only!
- **Binding posture:** multi-other-man shared encounters are **unit/fixture-proven only** until Phase 8 runs an approved real operator session casting 2+ real other men!

---

## 2. Exact Backed-Up Migration Plan for the Two Active Operator-Edited DB Rows (`I-527-G`)

From `evidence-d527/pack-state.json` and `evidence-d527/operator-rows.json` (`[journal]`):
- Total pack entries: `961` (`959` unchanged ContentPack + `2` `skippedOperatorEdited`).
- Earlier operator versions (`char.becky` v3–v8, Party `ScenarioSetup` v10–v24) are all `Status = Retired` (no duplicate active rows).
- **The ONLY two active operator-edited rows to migrate cleanly before seeding pack `2.0.0`:**

| Row | Active Version & Hash | What Changes Under D-527 | Exact Backed-Up Migration Procedure (Phase 6) |
|---|---|---|---|
| `CharacterDefinition` / `char.becky` | `Operator` v9 (`138f007f...`, 2026-12-21) | No new required field on `CharacterDefinition` in D-527. | Verify via `PayloadSchemaValidator.Validate` against v2 schema before seed; keep untouched as Operator v9! |
| `ScenarioSetup` / `a3f6e87d-a6b0-4161-9888-efec7db35039` (The Party) | `Operator` v25 (`658c16df...`, 2026-12-03) | Adds required `maxOtherMen` field (Phase 1/6) and optionally adds Sam (`28d673b0-...`) + pairs if operator wants their custom Party setup to run 2-man live acceptance. | 1. Back up `dreamgenclone.dev.db` to `artifacts/tmp/db-backup-d527-<ts>.db` + export raw v25 JSON + recovery SQL (matching D-525 `artifacts/d525-becky-operator-migration-20261221/` discipline!). 2. Inspect exact non-sensitive v25 fields (see Data-Needed Register). 3. Retire v25 and insert Operator v26 preserving every operator edit + setting explicit `maxOtherMen` (and Sam only if operator approves!). 4. Never overwrite Operator rows via `drama-seed` (R-5). |

**Operator-host gap (2026-12-24) `[journal; code; test]`:** the 2026-12-22 v25→v26 repair (Operator `ScenarioSetup` v26, `maxOtherMen=2`) is present in the git-tracked portable snapshot, but `git pull` does not touch a host's git-ignored `dreamgenclone.dev.db`, and startup seeding skips `Origin='Operator'` rows (R-5). The operator's live DB therefore still had v25 active and session start failed `DRAMA-CFG-002` on `maxOtherMen`. The operator-host DB was repaired on 2026-12-24 by retiring v25 and inserting the snapshot's canonical v26 payload; verification and backup are in `artifacts/tmp/db-backup-d527-20261224-081519/`. The seeder still validates only pack entries, not the skipped Operator rows, so this row migration remains a manual step (and the broader Phase 6 operator-row migration remains open). Existing sessions' pinned `ResolvedSetupJson` is unchanged; a new session is the acceptance.

*(**D2 verified `[journal: evidence-d527/active-arc-recognizers.json]`:** the `3` active `ArcRecognizer` DB rows are
`arc.affair`, `arc.discovery`, and `arc.sanctioned`, all `Origin = ContentPack`, `PackVersion = 1.6.27`, `Version = 1`
— old pack rows, NOT operator edits! Do NOT delete them merely as "orphaned"; DQ-11 rules whether to restore
`content/drama/ArcRecognizer/` or retire them in a backed-up migration. For **D1** (pre-Phase 6 only), export operator
Party `ScenarioSetup` v25 structure using `evidence-d527/generator/operator-scenario-structure.sql`,
`active-scenario-cast.sql`, and `active-scenario-pairs.sql`!)*

---

## 3. Semantic Content Migration & Guided Editors (Zero N-Fold Duplication)

### Phase 6 minimal participantSpec/content/editor slice (operator-approved)

Authoritative edits are limited to `content/drama/**` and the participantSpec schema/validator/editor plumbing; migration
converters and the dev DB are untouched.

1. **Existing multi-man families:** added `participantSpec` to the 14 existing `group.*`, 10 `compete.*`, and 9
   `rival.*` storylets. The remaining catalog storylets were not bulk-rewritten.
2. **I-51 content correction:** the three `group.takes-two*` variants now write standard `2a`/`2b` intimacy-step codes
   and carry the `ladder` tag; their stag-only `offer-answered` prerequisite is removed. The stag `offer-answered` route
   remains in `group.husband-joins` and the stag storylets. Ten affected group storylets now declare `Undressed`/`Private`
   exposure/contact metadata. This is a content correction, not proof of multi-participant response: `[code:
   AdvanceResponse.TargetRoleOf]` currently resolves a wife-initiated act's target as `other`, not every bound man.
3. **Minimal semantic acceptance beats (no per-man copies):**
   - `group.invite-join` (`advance:join`, `scope: OutsideCurrentEncounter`, wife invites a co-located outside man)
   - `om.ask-to-join` (`advance:join`, `scope: OutsideCurrentEncounter`, outside man asks to join open encounter)
   - `group.leave-early` (content records one active man departing; continuation after partial departure remains engine acceptance)
   - `display.multi-viewer` (wife displays with 2+ men visible and writes per-viewer `displayed` effects; response remains engine-authored)
   - `act.group.shared-touch` (`AllCurrent` `min: 2`, `publicContact: Covered`, lap-level; content declares the 2..N binding)
   - `act.group.shared-intimacy` (`AllCurrent` `min: 2`, `exposureTier: Undressed`, private shared-act content for 2..N men)
4. Added the engine-authored `encounter-joined` FactType contract. This does not claim that lifecycle production or
   partial-departure handling is implemented.
5. Added typed `participantSpec` payload records and validation, required-field/cardinality checks, guided descriptor
   fields, and the Storylet Editor's “Participants & Binding” card.
6. Regenerated the Phase 6 snapshot manifest only with the existing `pack-manifest` command as `drama-core@2.0.0`:
   968 entries, SHA-256 `293bd0191ceef41bd7a99469b7cdbea539bce0908602e0902bcc7c0dbfeb8634`.
7. Focused validation: the approved content/schema/editor filter passed **113/113**; the purpose-built editor contract
   and layout filter passed **6/6**.

### Current integrated pack verification (2026-12-22)

The Phase 6 manifest above is a historical snapshot from before the ten authored `EncounterPolicy` entries were
included in the integrated pack. The current `drama-core@2.0.0` manifest has **978 entries** and SHA-256
`6ec7d7d9a067d00b7df7be537907dd9f1b9c4558fc03639b31d4efb8068b1c64`. The integration also supplies the authored
`joinPath` values for `group.invite-join` and `om.ask-to-join`, and sets `symmetricSlots: false` for
`act.group.shared-intimacy`, `act.group.shared-touch`, and `display.multi-viewer`, whose participant cardinalities are
not `Exact(2)`. The focused merged regression filter passed **231/231**. This remains unit/pack evidence only; it does
not establish operator-row migration, app-session, or live-night acceptance.

**I-58 agenda correction (2026-12-22) `[journal; code; test]`:** session `ff03136f-f533-4bc2-946f-85e7bd8a8577`
pinned the original v1 of three character-initiated Phase 6 storylets without the `agenda:*` tags required by
`IntentionCalculator.AgendaTags`. The operator selected `agenda:intimacy` for `group.invite-join`,
`agenda:pursue` for `om.ask-to-join`, and `agenda:back-off` for `group.leave-early`. The actual pack agenda and
manifest regressions passed 6/6. The live catalog and pinned session remain unchanged; seeding and operator-session
acceptance are separate steps.

**Not part of this approved slice:** migrating all 503 storylets, tagging route producers, cleaning unrelated pack
mojibake or pre-existing `PackMappingAuditTests` failures, migrating operator-edited DB rows, changing other editors,
running a SessionHarness session/night, or publishing/restarting the app. A passing schema/content test is not a live-night acceptance.

### Guided editors (I-16, `CommittedTextInput` mandatory on every text box)
- **Implemented in this slice:** `StoryletEditor.razor` guided "Participants & Binding" card (`mode`, `min`, `max`, `scope`, `symmetricSlots`, `requiresJoinConsent`, `husband`, `allowInSharedEncounter`, `budgetCost`).
- The guided editor requires integer `min` and `max` (0–9) and integer `budgetCost` (1–2,147,483,647) when a participant specification exists; invalid inputs block saving with `DRAMA-CFG-002`. The underlying payload schema still allows an omitted `max` for unbounded AtLeast/AllCurrent entries.
- **Still proposed:** `ScenarioDramaSetupCard.razor` `maxOtherMen` control, `EncounterPolicy` editor/coverage preview, the other `EngineSettings` editor subsections, and the `DirectorPanel` rendering work below.
- `ScenarioDramaSetupCard.razor`: required `maxOtherMen` control + live `ScenarioCastValidator` error banner + pair helper for multi-man casts.
- New `EncounterPolicy` guided editor (`DramaKindDescriptors.cs`) with axis multi-select pickers, CEL `when` builder, priority, and **V-015 live 132-cell coverage matrix preview** highlighting any gap or priority tie!
- `DramaKindDescriptors.cs`: guided editors for all new `EngineSettings` subsections (`cast`, `encounter`, `director`, `advanceResponse` weights, `finish`, `postEncounter`, `commit`, `selector`).
- `DirectorPanelView.cs` / `DirectorPanel.razor`: render 5 axes, `EncounterParticipantSet`, matched `EncounterPolicy`, `AdvanceResponses[]`, `DisplayResponseMap`, and `ObserverContext` truth!
- **2026-12-23 Expansion ([Handoff 09](./09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md) §§3–4, `I-67`/`I-68`, pending `DQ-14..DQ-16, DQ-18`):** extend `DramaSessionOptions.razor` (`/roleplay/create`) with per-session other-man add/remove + live per-man preset/speech selectors (updating only `ResolvedSetupJson`), and add the guided "Introduce Other Man" panel to `DramaWorkspace.razor` for journaled mid-session admission of a new cast member.

---

## 4. `HeadlessSimulator` Operator-Path Parity (Challenge #10)

### Phase 7 shared-planner status `[code]`
`DramaStepPlanner` now routes live selection, headless selection, and the selection-based editor previews through the
same scenario-aware entry point. `OrderParticipants` validates state against `ScenarioSetup.cast` and preserves that
order; `PlanStep` applies `StoryletSelector.TrySelect` and, when enabled, `AgentDirector` with the seeded `AgentPolicy`
tiebreak stream. The current active encounter frame is read through `ActiveEncounterRegistry`; opening-frame resolution
and finish-menu filtering/choice validation are exposed as shared planner operations. The headless loop commits through
the same planner-owned `PrepareCommit` boundary as live orchestration. Preview snapshots now carry scenario setup and
participants, and preview selection uses the cast order. These changes do not alter prompt, memory, speech, catalog,
database, app, harness, or live-night behavior.

This is **not yet complete parity**. The live exposure-route resolution remains in the web orchestrator; the shared
planner does not yet own the full encounter-policy/legality and finish-choice pipeline; headless does not yet make the
same deterministic finish-menu choice as live; and the rest of the step (checks, response/witness/dialogue/facade passes,
complete `StepPlan` construction, and commit inputs) is still assembled separately by each caller. The existing
`RoleBinder` preserves scenario ordering for selector bindings, but the planned bounded `EncounterBinder` is not yet
implemented. No claim of complete operator-path parity is made until those seams share one configuration-backed,
replay-stable path and the required tests pass.

**Focused verification `[code]`.** The approved test filter covering `HeadlessSimulatorTests`,
`NoScriptChecksTests`, the four preview test families, and `ProfileDrivenDivergenceTests` passed **25/25** after the
planner commit-preparation integration. This verifies the current targeted behavior only; it does not close the
outstanding parity items above or replace Phase 8's operator-session acceptance.

### Target unified pure `DramaStepPlanner` (Domain layer)
The approved completion target remains the pure, LLM-free planning pipeline in
**`DreamGenClone.Domain/RolePlay/Drama/Director/DramaStepPlanner.cs`**:
```text
DramaStepPlanner.PlanStep(PlanStepInput) -> PlanStepOutput:
  1. WorldAdvancer + DriftApplier + IntentionCalculator
  2. ActiveEncounterRegistry.Build + EncounterAxesDerivation + ObserverContext
  3. StoryletSelector.TrySelect (using EncounterBinder + pre-pick EncounterLegalityEvaluator + reservations)
  4. If not reserved/arrival/picked -> AgentDirector.Decide (AgentPolicy + TurnScheduler + seeded agent-tiebreak)
  5. CheckResolver.Resolve + AdvanceResponseResolver.ResolveAll + DisplayWitness.Resolve
  6. EncounterFrameResolver (if opening) + DialoguePlanner.Baseline (if opening/joining) + FacadeCover.Effects
  7. FinishSelectionPolicy.PermittedMoves (live uses IFinishMoveChooser LLM; headless uses deterministic seeded chooser over the EXACT SAME permitted menu!)
  8. Build StepPlan + PlanCommitDirective + ContractSet, then prepare the deterministic state commit
```
- **Live `DramaStepOrchestrator`** calls `DramaStepPlanner.PlanStep` → renders/verifies/extracts → uses the shared commit-preparation boundary.
- **`HeadlessSimulator`** calls the same planning and commit-preparation entry points, with the still-required deterministic finish-menu chooser.
- **Result:** headless tests (`NoScriptChecksTests`, `HeadlessWhatIfPreview`, `ProfileDrivenDivergenceTests`) test the **real** director, policy, binder, legality, consent, frame, budget, finish, and commit pipeline — zero silent divergence! (Still NOT a substitute for Phase 8 operator app-session acceptance per P5.)

The result paragraph above is the acceptance target, not the current state. Phase 7 remains in progress until the
remaining parity items above are implemented and the exact approved test filter is green. The separate Phase 8 live
operator-session acceptance remains required.

**2026-12-23 Harness Expansion ([Handoff 09 §5](./09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md), `I-66`, pending `DQ-17`):**
Phase 7 also owns upgrading the app-visible live harness so it generates and validates its own fresh genesis through the
normal creation/genesis flow by default (retaining `PinGenesisAsync` copying as a dedicated regression mode), replacing
`DramaCreateRunner.cs:1098`'s `Role == "other"` preset broadcast with concrete per-`AgentId`/slot overrides + cast
add/remove + mid-session `CastAdmission` hooks, and providing the non-scripted situation-coverage and paired A-vs-B
preset-sensitivity comparison runner.

