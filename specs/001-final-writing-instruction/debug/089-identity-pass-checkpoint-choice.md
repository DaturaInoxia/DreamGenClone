# 089 — Identity passes could not choose their checkpoint, and did not start on the one that rendered the image

## Report

Operator, 2026-11-18, after a face correction that produced a near-copy of its own source:

> *"Add the 2 other checkpoints as options to choose from when doing a identity edit, default the edit selection to the
> checkpoint that created the image. but allow to be changed."*

Three Qwen-Image-2.1 checkpoints exist for identity work (stock, Noct Q Uncensored Realism, Uncensored Omni step90000),
and the Identity stage offered none of them: `EnqueueIdentityAsync` called
`ResolveEditorModelForDispatchAsync`, which returns whatever `RolePlaySceneImageEditor` points at — the **stock** editor.

**Second report, same day**, after the Studio stage shipped:

> *"i do not see anywher in the edit identity tab that shows the list of models to choose from"*

The deployed assembly was checked, not assumed: it contained `IdentityEditModelCatalog` and
`LoadProductionIdentityEditorModelsAsync` (the Studio stage) but not the editor's picker — which identified the surface
being read as the **Scene Image Editor's Identity tab** (`/roleplay/image-editor/…`), a separate page from the Studio
with its own tab and its own run (`EnqueueEditorIdentityAsync`). That tab had no model control at all: it ran with
whatever the Edit tab's picker held, so it inherited the editor function default and could not be pointed at another
checkpoint.

## Analysis

**A checkpoint is two rows.** The generation row and the editor row are separate registrations on purpose (the notes on
the Noct Q editor row say so: *"so the generation row stays in the composition pickers (the two model lists are disjoint
by design)"*). `bff03f78` was rendered by the Noct Q generation row; its identity pass therefore ran on the stock editor
— a different DiT, a different text encoder, and a different VAE (`texture_fix` vs stock bf16). An edit at
`denoise 1.0` re-encodes and re-decodes the whole frame, so a VAE mismatch re-textures every pixel the instruction
promises to preserve. That is not a cosmetic difference, and nothing in the surface said it had happened.

**The list is not "every editor".** Identity travels as a REFERENCE IMAGE, and `EnqueueIdentityAsync` already proves the
reference set against the chosen model before the row exists. Rows that cannot carry one are not options:

| Editor row | Identity? |
|---|---|
| Qwen-Image-2.1 Editor (stock) | yes — qualified `qwen-image-2-1-local-2026-09-23`; cfg 1 / 25 steps |
| Qwen-Image-2.1 Noct Q Editor | yes — `configured-not-proven-2026-10-23`; cfg 3 / 30 steps, Heretic encoder, `texture_fix` VAE |
| Qwen-Image-2.1 Omni step90000 Editor | yes — `omni-smoke-direct-graph-2026-11-15`; cfg 3 / 30 steps, `er_sde`/`beta` |
| Qwen-Image-2.1 + QMA Camera LoRA | no — a camera-angle adapter re-orbits the frame a face pass must preserve |
| Qwen Image Edit Rapid-AIO / Remix AIO (5 rows) | no — `SupportedIdentityStrategiesJson: []`, no reference graph |

**Pairing needs a key, and the rows do not share an identifier.** The one honest join is the diffusion artifact both rows
name: the generation row in its `NativeMultiReference` qualification (`UnetName`), the editor row in its configured
`ImageEditorDiffusionModel`. Pairs cleanly for all three: `qwen_image_2.1_int8_convrot.safetensors`,
`noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors`, `qwen-image-2.1-step90000-INT8-ConvRot-comfy.safetensors`.
The QMA editor names the stock artifact too, which is why the camera row is excluded by capability rather than by name.

## Plan

1. A catalogue that lists the identity-capable editor rows and ranks the source's own checkpoint first.
2. The request carries the checkpoint; the service resolves through the catalogue and records the chosen row on the row.
3. The Identity stage gains a picker, defaulted from the source attempt and changeable; the default is recomputed only
   when the source changes, so a group reload cannot overwrite a deliberate choice.
4. Tests: pairing, filtering, refusal, fallback, and the UI contract.

## Resolution

- `QwenImage21ModelSettings.TryResolveQualifiedUnetName` — the pairing key, non-throwing (a model with no passing
  qualification simply has no artifact to pair on).
- **New** `IIdentityEditModelCatalog` / `IdentityEditModelCatalog` (`Web/Application/ModelManager`):
  - `DescribeAsync(sourceModelId)` → `Choices` (source's checkpoint first) + `DefaultModelId` + the display names the
    surface needs to SAY why that is the default.
  - `ResolveAsync(requestedModelId, sourceModelId)` → requested, else the source's checkpoint, else the configured
    editor default. A requested row that is not an identity-capable editor is refused **by name, before any row is
    written**: `"...cannot run a face-only identity pass... Identity-capable checkpoints: ..."`.
  - Filter: `QualifiedStrategies` contains `NativeMultiReference` and `SupportsMultiAngleCamera` is false. A source that
    is itself an editor row (a second identity pass, a finish) pairs through `ImageEditorDiffusionModel`, so a corrected
    image defaults to the checkpoint that corrected it.
- `SceneImageIdentityRequest.EditorModelId` added.
- `SceneImageService.EnqueueIdentityAsync` resolves through the catalogue (an unwired catalogue keeps the previous
  behaviour exactly, which is what the focused job tests depend on) and now records
  `RequestedModelId = resolvedEditorModel.RegisteredModelId` — every other edit pass already did, and it is the key the
  NEXT pass on that image reads.
- `SceneImageStudio.razor` Identity stage: **Identity editor checkpoint** picker (`ModelPicker`, so provider grouping is
  the shared one), a note naming the checkpoint that rendered the attempt, and `Apply Identity` disabled while no
  checkpoint is selected. Loading is gated on the source attempt id, and `OpenIdentityEdit` / the source selector both
  refresh it.
- `Program.cs` registers the catalogue.
- **Scene Image Editor** (`ImageEditWorkspace.razor`, its Identity tab): an **Identity editor checkpoint** card above the
  analysis, listing the same catalogue and defaulting to the source image's checkpoint. The tab now carries its OWN
  selection (`_selectedIdentityEditorModelId`) instead of borrowing the Edit tab's model, and `Run identity edit` is
  gated on it. The Edit tab's model is untouched: the two are different passes, and the panel already says so.
- `IImageIdentityEditService.GetSourceModelIdAsync(subject)` — "which model produced this image" is a per-store fact:
  - scene images read `SceneImageRecord.RequestedModelId` (a composition records the generation row; a previous identity
    or finish pass records the editor row — both pair through the catalogue);
  - asset images answer **null** on purpose: `SceneAssetImages` records only a `modelSnapshotJson` (identifier + provider
    name) and most are uploaded photos, so pairing on an identifier string would be a guess dressed as a fact. The
    picker then keeps the form's model, and the note SAYS the store could not name a producer.

## Validated

- [x] `dotnet build DreamGenClone.Web/DreamGenClone.csproj` — 0 errors.
- [x] Focused suite (`IdentityEditModelCatalogTests`, `SceneImageStudioUiContractTests`,
  `ImageEditWorkspaceContractTests`, `RolePlayNoFallbackGuardTests`): **74 passed, 0 failed**.
- [x] `ImageEditWorkspaceContractTests.TheFormDecidesTheModel_ForIdentityToo` retargeted: the identity run must carry
  the Identity tab's checkpoint, and must NOT carry the Edit tab's model (`Assert.DoesNotContain`), which is the silent
  substitution this change exists to end.
- [x] The 8 catalogue tests cover: default = the source's checkpoint; exactly the three identity-capable rows (2511 and
  QMA absent); no pairable source → no default, list intact; editor-row source pairs; the operator's choice wins; an
  uncarryable choice is refused naming the alternatives; no capable row → configured default, no refusal.
- [x] A first draft of one catalogue test asserted that the *default* never reached `ResolveByIdAsync`. It does — the
  default is resolved by ID like any other choice. The real run caught it; the test was corrected, not the code.
- [x] `RolePlayNoFallbackGuardTests` still matches the debt list: the new files live outside the five scanned RP roots,
  and `SceneImageIdentityRequest.cs` is already an excluded path.
- [x] Deployed via `helpers/publish-and-run.ps1 -Background` (the documented agent workflow) → release
  `20261118-215324-identity-checkpoint`, app answering **HTTP 200** on `http://localhost:5177`; the deployed assembly
  contains both pickers (`LoadProductionIdentityEditorModelsAsync`, `IdentityCheckpointSelectId`). Restart was safe: no
  in-flight durable jobs (the only non-terminal row is a Staged job from 2026-09-08).
- [ ] Pending operator acceptance: open the Scene Image Editor on `bff03f78` / `e7b836bd` → **Identity** tab → the
  picker should start on **Noct Q Uncensored Editor**; switch it and run both to compare the face.
