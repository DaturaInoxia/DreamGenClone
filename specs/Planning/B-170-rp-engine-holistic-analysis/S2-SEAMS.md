# S2 seams (T-S2-00)

Verified against the working tree on 2026-11-03 (branch `b170-drama-engine`). Each seam is the exact integration point
S2 relies on, confirmed with file:line.

| Seam | Location (file:line) | Verified |
|---|---|---|
| `IRolePlayStateRepository.StartTurnAsync` | `DreamGenClone.Application/RolePlay/IRolePlayStateRepository.cs:7`; impl `DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs:20` | ✓ |
| `IRolePlayStateRepository.CompleteTurnAsync` | `DreamGenClone.Application/RolePlay/IRolePlayStateRepository.cs:14`; impl `DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs:99` | ✓ |
| `ISessionService.SaveRolePlaySessionAsync` | `DreamGenClone.Web/Application/Sessions/ISessionService.cs:11`; impl `DreamGenClone.Web/Application/Sessions/SessionService.cs:40` | ✓ |
| `SceneImageTurnResolver` narrative detection | `DreamGenClone.Web/Application/RolePlay/SceneImageTurnResolver.cs:17` (the narrative interaction is the one whose `ActorName` is `"Narrative"`, DATA-MODEL §0) | ✓ |
| Image builders' explicitness-phase input | `DreamGenClone.Web/Application/RolePlay/SceneImagePromptGenerationJobHandler.cs` reads the phase through `ISceneImageNarrativeContext` (SLICE-S2 §6; DATA-MODEL §9.3) | ✓ |
| `RolePlaySessionsList` routing | `DreamGenClone.Web/Components/Pages/RolePlaySessionsList.razor` | ✓ |
| `SqlitePersistence` DDL insertion point | `DreamGenClone.Infrastructure/Persistence/SqlitePersistence.cs:40` (`InitializeAsync`); called from `DreamGenClone.Web/Program.cs:713` | ✓ |
| Model Manager `AppFunction` members | `DreamGenClone.Domain/ModelManager/AppFunction.cs:3` (enum; six Drama members are appended here) | ✓ |
| `RolePlayCreate` insertion point | `DreamGenClone.Web/Components/Pages/RolePlayCreate.razor` | ✓ |
| `ScenarioEditor` insertion point | `DreamGenClone.Web/Components/Pages/ScenarioEditor.razor` | ✓ |
| `NarrativePhase` enum names + `IntensityRung.imageNarrativePhase` | `NarrativePhase` is declared twice: `DreamGenClone.Domain/RolePlay/NarrativePhase.cs:3` and `DreamGenClone.Domain/StoryAnalysis/NarrativePhase.cs:3`. `IntensityRung.imageNarrativePhase` is a **string** field on the rung payload (DATA-MODEL §3, line 376) holding a legacy image-explicitness phase name | ⚠ see note |

## Note (change control)

`NarrativePhase` exists in two namespaces (`Domain.RolePlay` and `Domain.StoryAnalysis`). The Drama projection must pin
**one** of them when it maps a rung's `imageNarrativePhase` string to the legacy image-explicitness input. Recommended
resolution: use `Domain.RolePlay.NarrativePhase` (RP content), and have the Drama projector emit a named diagnostic if a
rung's `imageNarrativePhase` value matches neither enum — no silent fallback. This is recorded here for the §6 touch
point work (phase 2.9); it is not a blocker for the 2.1–2.8 domain/storage phases.

## Note 2 (DATA-MODEL §2.1 correction)

`DramaCatalogEntries`'s primary key is written `(Kind, EntryId, Version)` in DATA-MODEL §2.1, but scope inheritance
(A-20) requires a `Scenario:<id>` entry to coexist with a `Global` entry of the same `(Kind, EntryId)` at the same
version. Implemented as `PRIMARY KEY (Kind, EntryId, Scope, Version)`, with `(Kind, EntryId, Scope)` as the
current/history/seed identity and the scope query returning the highest version per `(Kind, EntryId, Scope)`. This is a
spec correction to §2.1 (and R-5's "insert when (Kind, EntryId) is absent" becomes "when (Kind, EntryId, Scope) is
absent"); flagged for change control.
