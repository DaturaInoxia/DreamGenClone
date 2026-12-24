# Specs Bucket Classification — specs/ tree (2026-12-22)

Companion to `Planning/DOC-BUCKET-CLASSIFICATION-2026-12-22.md` (which governs `specs/Planning/`).
This ledger governs the rest of the `specs/` tree. **Same buckets: A = done/history (archived), B = designed/planned,
C = architecture/current-state reference (never archive), D = mixed/needs a ruling.**

Evidence: `[doc]` = the folder's state header; `[code]` = a signature symbol grepped in the app projects today;
`[instructions]` = the path is referenced by `.github/instructions/*.instructions.md` (moving it breaks a live
reference — do not move).

---

## 1. Moved to `specs/Archive/` — 2026-12-22 (25 folders)

**Pass 1 — history/done by document state or backlog correlation:**

| Folder | Evidence |
|---|---|
| debug/ | dated per-session debug results (2026 artifacts) |
| Compare/ | DreamGen-vs-DreamGenClone comparative analysis (historical) |
| Implemtation/ | single stray prompt-order note (folder name is a typo) |
| 065-prompt-tester | [doc] `implemented (v1)`; duplicate of `Planning/Done/B-065-prompt-tester.md` |
| 001-session-memory-context | [doc] plan.md "Status: COMPLETE" |
| 001-context-aware-actor-selection | [doc] bugs "Fixed"; feature lives in `Planning/Done/rp-context-aware-actor-selection.md` |
| 001-split-time-skip | [doc] research Complete; time-split shipped (`Planning/Done/time-skip-split-instructions.md`, B-057 `done`) |
| 001-prompt-injection-refactor | shipped; historical doc at `Planning/Done/B-052-prompt-injection-refactor.md` |
| 001-husband-aftermath | shipped; B-056 `done` |
| 004-model-manager | shipped — Model Manager is a live surface (`ModelManager.razor`, [instructions]) |
| 007-finishing-move-catalog | shipped — `FinishCodes.cs` / `FinishMoveSelector.cs` in the Drama engine |
| 003-story-summarize-analyze | shipped — `StoryAnalysisFacade.cs` ([instructions]) |
| 001-roleplay-v2-unification + v2/ | the RP v2 pipeline shipped and is now **legacy-frozen/deprecated** (B-170 ARCHITECTURE-V2 cutover) |

**Pass 2 — shipped-feature suites verified by code signature ([code] grep, 2026-12-22):**

| Folder | Signature found |
|---|---|
| 001-semantic-dedicated-model | `SemanticEventInferenceService.cs`, `ISemanticEventInferenceService.cs` |
| 001-semantic-telemetry-tests | same service family |
| 001-physical-attributes | `PhysicalAttributes.cs`, `PhysicalAttributesFormatter.cs`, `PhysicalAttributesEditor.razor` |
| 002-adaptive-scenario-redesign2 | `AdaptiveScenarioState.cs`, `ScenarioEngineSettings.cs` |
| 002-wife-willingness-to-cheat | `WifeWillingnessCalculator.cs`, `RolePlayDerivedFormulaEvaluator.cs` |
| 001-roleplay-interaction-commands | `InteractionCommand.cs`, `InteractionCommandService.cs` |
| 001-roleplay-command-actions | `IInteractionCommandService.cs` |
| 001-roleplay-session-screens | `RolePlayWorkspace.razor` |
| 001-roleplay-continue-workspace | `RolePlayWorkspace.razor` |
| 066-otherman-seduction | `SeductionArchetypeCatalog.cs` |
| 079-attractiveness-tier-catalog | `AttractivenessTierCatalog.cs` (P1 shipped; P2 was planned — the *plan* is history now) |

## 2. KEEP — C (architecture / current-state reference, live references)

| Folder | Why it stays |
|---|---|
| `001-final-writing-instruction/` | referenced by `.github/instructions/001-final-writing-instruction-debug.instructions.md` ([instructions]) — moving breaks the instruction glob |
| `001-rp-prompt-redesign/` | referenced by `.github/instructions/pacing-directive-findings.instructions.md` ([instructions]); documents the 17-slot `RolePlayPromptBuilder` that is the current architecture |
| `model-evaluation/` | [doc] "Status: Current"; referenced by `.github/instructions/model-evaluation.instructions.md` |
| `image-generator-tests/` | evidence referenced by `.github/instructions/qwen-image-edit-2511.instructions.md` (`specs/image-generator-tests/qwen/**`) |
| `001-project-architecture-layered-structure/` | documents the current layered architecture (Domain/Application/Infrastructure/Web) |
| `Planning/` | governed by its own ledger (`Planning/DOC-BUCKET-CLASSIFICATION-2026-12-22.md`) |

## 3. KEEP for now — D (needs a ruling before moving)

| Folder | Why unresolved |
|---|---|
| 001-fix-climax-timeskip | doc says Draft (template default); time-skip behavior shipped but under other names — feature-name mapping unverified |
| 001-opening-period | no code signature found for "OpeningPeriod" |
| 001-prompt-viewer-tab | no signature found ("PromptViewer") — surface may exist under another name |
| 001-replace-interactions-turns | research "Complete", spec Draft; unclear if the rename shipped |
| 001-stat-char-text-drift | no signature found |
| 001-storyparser-fetch-catalog | no signature found; note the separate non-md `StoryParser/` folder (143 files) |
| 001-wife-resistance-motivation | no signature found; B-034 (unified willingness algorithm) is `planned` in the backlog — may be superseded by Drama engine instead |
| 005-adaptive-engine-redesign | adaptive behavior exists (`RolePlayAdaptiveStateService.cs`) but whether THIS redesign shipped is unverified |
| 006-explicit-scene-writing | no clear signature |
| 007-theme-state-machine | theme system exists but the state-machine design may have been superseded by the Drama engine |
| 024-narrative-prompt-fix | research Complete / spec Designed — outcome unclear |
| 027-prompt-queue-continue | no signature found ("PromptQueue") |
| 028-encounter-start-detection | [doc] fix-plan "Won't fix — by design", debug-findings Open — needs a closure ruling |
| B-082-continuation-settings | [doc] "designed → implementation in progress → debug"; B-082 `implemented` in backlog; test-matrix warns NEVER TESTED |
| development/ | generic Draft spec, no state vocabulary |
| FlowControl/, RolePlayInterationCommands/, StoryParser/, UITemplate/ | **not empty** — each holds non-md artifacts (6/10/143/7 files); these may be referenced tooling/templates. Move only after checking what references them |
| 001-scene-image-generator | 1 stray tasks.md; superseded by Planning/B-032 — archive candidate pending confirm |

## 4. Remaining-state counts

- Archived today: 25 folders (14 pass-1 + 11 pass-2), all under `specs/Archive/`.
- Kept C: 6 items (+ `Planning/` under its own ledger).
- Kept D for ruling: 21 folders.

Method note: pass-1 moves relied on document state + Planning/Done correlation; pass-2 moves required a code
signature hit. D items are exactly the ones with neither — do not move them without a ruling or a verified
feature-name mapping.