# D-527 Specialist Handoff 07 — Content Migration, Operator-Edited DB Rows, Guided Editors & `HeadlessSimulator` Parity

**Status:** PROPOSED (second-pass red-team handoff). [code] A separately scoped schema/editor slice has been
implemented; [inference] content migration and new beats remain blocked pending the authored-value ruling below.
Operator-row migration and headless-simulator work remain outside that scope.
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

*(**D2 verified `[journal: evidence-d527/active-arc-recognizers.json]`:** the `3` active `ArcRecognizer` DB rows are
`arc.affair`, `arc.discovery`, and `arc.sanctioned`, all `Origin = ContentPack`, `PackVersion = 1.6.27`, `Version = 1`
— old pack rows, NOT operator edits! Do NOT delete them merely as "orphaned"; DQ-11 rules whether to restore
`content/drama/ArcRecognizer/` or retire them in a backed-up migration. For **D1** (pre-Phase 6 only), export operator
Party `ScenarioSetup` v25 structure using `evidence-d527/generator/operator-scenario-structure.sql`,
`active-scenario-cast.sql`, and `active-scenario-pairs.sql`!)*

---

## 3. Semantic Content Migration & Guided Editors (Zero N-Fold Duplication)

### Content changes (authoritative `content/drama/**` only; migration converters untouched per D-002!)
1. **All 503 existing storylets:** deterministic script adds required `participantSpec` (`None` for world/couple/solo, `Exact(1)` for single-man families, `Exact(2)` for `compete.*`/`rival.*`/`group.*`, `budgetCost: 1`).
2. **`compete.*` & `rival.*`:** `symmetricSlots: false`, dynamic `other` (active/winning suitor) & `other2` (rival/unchosen) — Sam can now court, rival, and win `compete.chooses`!
3. **`group.*` (8 files, fixing `I-51`):**
   - Replace `exposureTier: "None"`, `publicContact: "Open"` on sex acts (`group.takes-two.md` etc.) with real authored exposure tiers (`Bare`/`Undressed`, `Covered`/`Private`).
   - Replace stag-only `offer-answered` precondition with general shared-encounter / participant-consent gate (retaining stag `offer-answered` as a valid join path!).
   - Map `group-2a`/`group-2b` to standard act-family metadata so `AdvanceResponse`, `ExposurePolicy`, `RoomGraph`, and `FinishMoveSelector` work uniformly.
4. **Minimal new semantic acceptance beats (NO per-man copies):**
   - `group.invite-join` (`advance:join`, `scope: OutsideCurrentEncounter`, wife or active man invites co-located outside man)
   - `om.ask-to-join` (`advance:join`, `scope: OutsideCurrentEncounter`, outside man asks to join open encounter)
   - `group.leave-early` (one active man departs while encounter continues)
   - `display.multi-viewer` (wife displays with 2+ men visible, independent per-viewer `display-answered`)
   - `act.group.shared-touch` (`AllCurrent` `min: 2`, `publicContact: Covered`, lap-level — proves Public+Covered with 2 and 3+ men!)
   - `act.group.shared-intimacy` (`AllCurrent` `min: 2`, `exposureTier: Bare`/`Undressed`, Private shared act for 2..N men!)
5. **Route producer tagging:** tag all 6 route families with `content:route` (replacing `ExposureRoutePlanner.IsRouteProducer` prefix list).
6. **Clean up touched pack mojibake & pre-existing `PackMappingAuditTests` reds**, then regenerate `content/drama/pack.json` ONLY via `pack-manifest` as **`drama-core@2.0.0`** (P9).

### Guided editors (I-16, `CommittedTextInput` mandatory on every text box)
- `StoryletEditor.razor`: guided "Participants & Binding" card (`mode`, `min`, `max`, `scope`, `symmetricSlots`, `requiresJoinConsent`, `husband`, `allowInSharedEncounter`, `budgetCost`).
- `ScenarioDramaSetupCard.razor`: required `maxOtherMen` control + live `ScenarioCastValidator` error banner + pair helper for multi-man casts.
- New `EncounterPolicy` guided editor (`DramaKindDescriptors.cs`) with axis multi-select pickers, CEL `when` builder, priority, and **V-015 live 132-cell coverage matrix preview** highlighting any gap or priority tie!
- `DramaKindDescriptors.cs`: guided editors for all new `EngineSettings` subsections (`cast`, `encounter`, `director`, `advanceResponse` weights, `finish`, `postEncounter`, `commit`, `selector`).
- `DirectorPanelView.cs` / `DirectorPanel.razor`: render 5 axes, `EncounterParticipantSet`, matched `EncounterPolicy`, `AdvanceResponses[]`, `DisplayResponseMap`, and `ObserverContext` truth!

---

## 4. `HeadlessSimulator` Operator-Path Parity (Challenge #10)

### Current gap `[code: HeadlessSimulator.cs:350-550]`
`HeadlessSimulator.Run` calls `StoryletSelector.TrySelect` directly and **skips**: `AgentDirector`, `AgentPolicy`,
`TurnScheduler`, `EncounterFrameResolver`, `EncounterPolicyResolver`, `SceneBudget`, `ExposurePolicy`,
`ExposureRoutePlanner`, `AdvanceResponse.Resolve`, `DisplayWitness.Resolve`, `DialoguePlanner`, `FacadeCover`, and
`FinishSelectionPolicy`! Thus `NoScriptChecksTests` and `HeadlessWhatIfPreview` exercise a stripped-down toy loop.

### Target unified pure `DramaStepPlanner` (Domain layer)
Extract the pure, LLM-free planning pipeline into **`DreamGenClone.Domain/RolePlay/Drama/Director/DramaStepPlanner.cs`**:
```text
DramaStepPlanner.PlanStep(PlanStepInput) -> PlanStepOutput:
  1. WorldAdvancer + DriftApplier + IntentionCalculator
  2. ActiveEncounterRegistry.Build + EncounterAxesDerivation + ObserverContext
  3. StoryletSelector.TrySelect (using EncounterBinder + pre-pick EncounterLegalityEvaluator + reservations)
  4. If not reserved/arrival/picked -> AgentDirector.Decide (AgentPolicy + TurnScheduler + seeded agent-tiebreak)
  5. CheckResolver.Resolve + AdvanceResponseResolver.ResolveAll + DisplayWitness.Resolve
  6. EncounterFrameResolver (if opening) + DialoguePlanner.Baseline (if opening/joining) + FacadeCover.Effects
  7. FinishSelectionPolicy.PermittedMoves (live uses IFinishMoveChooser LLM; headless uses deterministic seeded chooser over the EXACT SAME permitted menu!)
  8. Build StepPlan + PlanCommitDirective + ContractSet
```
- **Live `DramaStepOrchestrator`** calls `DramaStepPlanner.PlanStep` → renders/verifies/extracts → calls `StateCommitter.Commit`!
- **`HeadlessSimulator`** calls the **EXACT SAME `DramaStepPlanner.PlanStep`** (with seeded finish-menu chooser) → treats plan as verified → calls the **EXACT SAME `StateCommitter.Commit`**!
- **Result:** headless tests (`NoScriptChecksTests`, `HeadlessWhatIfPreview`, `ProfileDrivenDivergenceTests`) test the **real** director, policy, binder, legality, consent, frame, budget, finish, and commit pipeline — zero silent divergence! (Still NOT a substitute for Phase 8 operator app-session acceptance per P5.)
