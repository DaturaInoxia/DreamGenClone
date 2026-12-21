# 089 — The confined region can still be seen: `VAEEncodeForInpaint`'s grey fill is the seam, so the graph moves to `VAEEncode` + `SetLatentNoiseMask`

**Session:** 2026-11-03 · **State:** implemented, build green, targeted suite 150 passed
**Scope:** the Qwen-Image-2.1 region workflow (`ComfyUIImageEditingClient.BuildQwenImage21EditWorkflow`), the render composite's size alignment, and the mask/composite comments that asserted the old mechanism.
**Related:** 083 (the rectangle outline), 085 (the 8 px boundary band), CASE-21 (the containment measurement), CASE-24 (outpaint), CASE-25.

---

## Report

Operator, on a confined region edit:

> "the region that was edited can be clearly seen where the region was"

The edit is contained (085's composite keeps the source byte-for-byte outside the fade), but the boundary is still
legible. Asked for external research on how Qwen-Image-2.1 region editing is meant to be wired.

## Analysis

### 1. The host's encode node throws the feather away and adds a grey fill

`VAEEncodeForInpaint.encode` (ComfyUI `nodes.py`, verified from source — not memory):

```python
m = (1.0 - mask.round()).squeeze(1)
for i in range(3):
    pixels[:,:,:,i] -= 0.5
    pixels[:,:,:,i] *= m
    pixels[:,:,:,i] += 0.5
t = vae.encode(pixels)
return ({"samples":t, "noise_mask": (mask_erosion[:,:,:x,:y].round())}, )
```

The masked area is flattened to **0.5 grey in pixel space** before encoding. A VAE convolution is not local, so that
grey leaks into the latent cells just outside the mask, and the decode turns the leak into the bright, ~8-10 px band
083/085 measured. Every composite ramp since has been fighting a boundary the graph itself painted.

### 2. The documented Qwen-Image-2.1 region recipe does not grey-fill

The external recipes converge on the same wiring:

- **VAE Encode → Set Latent Noise** is what Qwen-Image-Edit urbanism v1.3 switched to, explicitly "to avoid global
  degradation": *"Adds noise only inside the mask, preserving everything else. Masked areas remain pixel-identical."*
  (<https://urbangeoanalytics.com/qwen-image-edit-for-urbanism-v1-3-editing-with-a-mask/>)
- **LanPaint 2.2.0** adds Qwen-Image-2.1 masked inpainting "following the same `SetLatentNoiseMask` layout most
  ComfyUI inpainting workflows already use" (<https://cm.q258.de5.net/en/news/2026-09-28-lanpaint-2-2-qwen-image-2-1>).
- The general ComfyUI inpaint skill likewise starts from the **source's** `VAEEncode` latent, not the inpaint encoder.

### 3. Why CASE-21 did not contradict this

CASE-21's `p0RegionMasked` cell put `SetLatentNoiseMask` on **`TextEncodeQwenImage21`'s `output[2]`** — the encoder's
reference latent, which is not a VAE encoding of the source. Masking it froze garbage (the measured beige wash). The
experiment never tested `VAEEncode(source)` + `SetLatentNoiseMask`, which is the recipe above. The load-bearing
finding of CASE-21 still holds: the sampler's starting latent must **genuinely encode the source**. `VAEEncode`
supplies exactly that; `VAEEncodeForInpaint` supplied it *plus* a grey fill for no reason.

## Resolution

`BuildQwenImage21EditWorkflow` now emits, for a region/outpaint run:

```
LoadImageMask(40) ─► SetLatentNoiseMask(44).mask
VAEEncode(42) ─────► SetLatentNoiseMask(44).samples ─► KSampler(7).latent_image
```

instead of `VAEEncodeForInpaint(42) → KSampler`. The outpaint pad path is unchanged (`ImagePadForOutpaint(43)` feeds
`VAEEncode`'s pixels). `grow_mask_by` is gone with the encoder; the mask is still grown and feathered when it is built.

`MediaEditImageEditingJobHandler.AlignRender` now accepts the render being **up to one VAE block larger** as well as
smaller: `VAEEncode` pads a frame whose size is not a block multiple rather than cropping it, so the render can come
back larger. The composite clamps the source coordinate to the frame, so a padded edge reads the nearest source pixel.
`MaxEncodeCropPixels` was renamed `MaxEncodeRoundingPixels`.

The mask stays hard and the composite keeps its ramp: the sampler's `noise_mask` is applied on the latent grid, so the
softening still belongs after the render — it now fades a **clean** latent boundary instead of a grey smear.

## Evidence

- **Host source:** `VAEEncodeForInpaint.encode` grey-fills the mask; `SetLatentNoiseMask` attaches the source latent's
  `noise_mask` without touching the pixels.
- **External:** UGA v1.3 "VAE Encode → Set Latent Noise"; LanPaint 2.2.0 Qwen-Image-2.1 masked sampler.
- **Tests** (`DreamGenClone.Tests/RolePlay`, filter `ComfyUIImageEditingClientTests|MediaEditImageEditingJobHandlerTests|
  ImageRegionMaskEngineTests|MediaEditRegionOperationTests|MediaEditOutpaintOperationTests|MediaEditCompilationServiceTests|
  QwenSceneImageEditPromptCompilerTests` → **150 passed / 0 failed**):
  - `BuildResolvedWorkflow_Qwen21WithARegion_StartsTheSamplerFromAMaskedLatent` — `VAEEncode` + `SetLatentNoiseMask`,
    sampler reads node 44, no `VAEEncodeForInpaint`, no `grow_mask_by`.
  - `BuildResolvedWorkflow_Qwen21WithoutARegion_KeepsTheEncoderLatent` — the whole-frame graph is unchanged.
  - `BuildResolvedWorkflow_Qwen21WithSceneLoras_DoesNotOverwriteReferenceOrMaskNodes` — the LoRA chain starts at 45.
  - `BuildResolvedWorkflow_Qwen21WithOutpaint_PadsTheSourceAndUsesTheMask` — the padded source is still encoded and
    masked.
  - `MediaEditImageEditingJobHandlerTests.ConfinedRun_*` / `OutpaintRun_*` — pixel-exact composite still holds.

## Left open

**A live containment proof has not been run for this wiring.** The external recipes and the reasoning above say it
contains (the latent outside the mask is the source's own encoding), but the app's authority for containment is a
measured run: `helpers/local-comfyui-host/run-qwen-2-1-proof.ps1` plus
`tools/qwen-region-proof/measure_region.py` (or the in-app `RegionContainmentGate`). Run one confined edit and one
unmasked control on the operator's host before treating the seam as closed; if containment regresses, the repair is to
revert node 42 to `VAEEncodeForInpaint` (the composite is unchanged either way).

The soft-mask refinement (paint the feather into the mask so `SetLatentNoiseMask` blends on the latent grid) is
deliberately NOT in this change: with a hard mask the sampler's cut is one latent cell, and the composite already
softens it. A soft mask would double-blend with the composite and needs its own pixel proof.

## Files

- `DreamGenClone.Infrastructure/Models/ComfyUIImageEditingClient.cs` — node 42 `VAEEncode`, new node 44
  `SetLatentNoiseMask`, sampler reads 44; refusal/doc messages updated.
- `DreamGenClone.Web/Application/RolePlay/Editing/MediaEditImageEditingJobHandler.cs` — `AlignRender` accepts a
  larger render, composite clamps the frame coordinate, `MaxEncodeRoundingPixels`.
- `DreamGenClone.Web/Application/RolePlay/Editing/ImageRegionMaskEngine.cs` — the mask is hard because `noise_mask`
  is applied on the latent grid, not because the host rounds it.
- `DreamGenClone.Web/Application/RolePlay/Editing/MediaEditOperations.cs`,
  `DreamGenClone.Application/Abstractions/IImageEditingClient.cs`, `RunPodServerlessEditingClient.cs` — mechanism
  wording.
- `DreamGenClone.Tests/RolePlay/ComfyUIImageEditingClientTests.cs`, `ImageRegionMaskEngineTests.cs` — wiring pinned.
