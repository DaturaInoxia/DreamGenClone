# Krea 2 and multiple character LoRAs in one image — options, research and Dean evidence

**Status:** research + measured evidence, 2026-11-14. Not an implementation decision yet.
**Scope:** the DreamGenClone Krea 2 path (local ComfyUI, `krea2_turbo_fp8_scaled`), the Playground/suite,
the production studio, and the Dean/Becky case. It records what the app actually does, what failed,
what the community has built, how feasible each option is here, and what I recommend.
**Related catalogs:** [`dean-lora-validation`](dean-lora-validation/manifest.json) (24 cells, one male),
[`dean-sfw-baseline`](dean-sfw-baseline/manifest.json) (36 cells: 24 single male, 8 male+female, 4 three-person).

## Executive summary

1. **The app currently stacks character LoRAs globally.** Both Dean's and Becky's LoRAs are sent,
   in one `LoraLoaderModelOnly` chain, and both triggers are prepended to the front of one prompt
   (`ohwx-becky, ohwx-dean, …`). There is no per-subject binding. Krea 2 can run several LoRAs
   technically; it cannot infer which LoRA belongs to which person.
2. **Core rule — no regional/inpainting tooling means no multi-character identity control.**
   A separate character LoRA is a global modifier: with **one** person in frame it works; with
   **more than one**, a single LoRA colours every person, and **two character LoRAs blend/compete
   across every person** because both are applied to every token. “All the people take on the LoRA’s
   likeness” is the correct default expectation. Krea 2’s text encoder can *describe* several people
   from a prompt, and a **single multi-character LoRA** (one LoRA trained on duo images with
   positional captions) can separate two or three — but **separate per-character LoRAs without
   regions/inpainting cannot**. Regional application or a two-pass/inpaint workflow is the missing
   tooling.
3. **This is the observed multi-character failure**, not a missing LoRA. In image
   `50bda064-1a29-436e-a0de-cb83a80ce4c9` Becky reads well and Dean is either cropped out of frame
   or, when visible, blends toward a generic/other identity.
4. **The community answer is regional LoRA application**, not global stacking: each character LoRA
   is masked/boxed to its own region. There are three relevant Krea 2 projects plus the parent
   engine; see the comparison.
5. **The grey Playground images were a separate, prompt/model-envelope problem, not the LoRA.**
   At the app's qualified Krea 2 envelope (8 steps / CFG 1 / euler / simple) the old plain
   “photorealistic editorial photograph … plainly furnished room” prompts went monochrome even
   **without** a LoRA. Vivid colour wording, or 30/5/dpmpp, restores colour. The catalogs now carry
   vivid colour wording, and the updated `face-close-front` prompt tests at saturation 0.499 (no LoRA)
   and 0.464 (Dean 0.8 / 1.0) versus 0.020 before. No retrain is justified by the grey images.
6. **Recommendation:** first finish the Dean-only colour validation (Playground suite at 0.8 and 1.0);
   then pilot **cyberdelia’s Two Character Composer** for two-character Krea 2 scenes, or **RegioCraft**
   if you need unlimited regions / per-region prompts / reference locking. **CliffNodes V12** is the most
   capable but also the heaviest and least maintained; do not make it the first dependency. Keep a
   **two-pass composite/inpaint** path as the low-risk fallback.

## Quick reference — options at a glance

This is the condensed map; the detailed project research, popularity numbers and measured evidence are
in §4–§8. Reliability here means *practical reliability for a character identity*, not whether the
technique is theoretically possible. “Technical” and “production readiness” are separated for the
custom nodes because several are technically strong but young or lightly maintained.

### A. No additional tooling

1. **One character per image** — render each character separately and keep one character LoRA active.
   **Pros:** highest reliability; no blending; uses the current single-character Playground test.
   **Cons:** cannot show two people interacting in one frame.
   **Reliability: high.** This is what the current pipeline is actually good at.

2. **Global LoRA stacking (current app)** — one model-only chain; every character LoRA is applied to
   every token; all triggers are prepended to one prompt.
   **Pros:** already implemented; no custom nodes; works for one character.
   **Cons:** no per-subject ownership. One LoRA colours every person; two LoRAs blend/compete.
   Trigger order and strength only shift which identity wins; they never bind a LoRA to a face.
   **Reliability: high for one character, low for two or more.** This is the Dean/Becky failure.

3. **Prompt-only multiple people (no character LoRA)** — describe both people in the prompt: names,
   ages, hair, clothing, positions, actions.
   **Pros:** Krea 2 composes two people from text reasonably well; no tooling; good for generic or
   first-pass composition.
   **Cons:** does not give a specific trained identity; the faces are invented. Adding a character
   LoRA on top makes it global again.
   **Reliability: composition medium–high; specific likeness low.**

4. **Strength / trigger-order / prompt-adjacency tweaks** — lower one LoRA, put its trigger next to
   its subject, reorder triggers, add a negative for the other person.
   **Pros:** cheap; sometimes reduces the worst bleed.
   **Cons:** still global; seed-sensitive; not dependable.
   **Reliability: low — a tune, not a solution.**

### B. Add regional tooling

5. **Regional LoRA custom node** — each character LoRA is masked to its own box/region; the model’s
   attention or LoRA delta is restricted to that region. One pass, one coherent scene.
   - **cyberdelia Two Character Composer** — exactly two characters, left/right split, free boxes
     or masks, per-character prompt/trigger/LoRA/strength. MIT, no extra deps, Krea 2-only. 0 stars,
     one 8 GB performance issue. **Best first pilot for two characters.**
   - **RegioCraft** — unlimited regions, per-region prompts/triggers, reference lock, sparse-token
     engine, attention isolation. 15 stars, little validation, no extra deps. **Best general option.**
   - **CliffNodes V12** — unlimited boxes, hard cross-modal attention, detailer, scene/outfit
     transfer, reference lock. 104 stars but 19 open issues, last code Aug 1, model-dropdown side
     effect, detailer bugs, FlexAttention/compile. **Highest capability, highest maintenance risk.**
   - **januspluto Krea2-Regional** — the parent regional engine; 17 stars, active. A possible
     foundation.
   **Pros:** one pass; per-subject ownership; handles close/overlapping people better than anything
   else; unlimited nodes scale to several characters.
   **Cons:** custom-node install/pinning; per-character prompt split; layout/boxes; 1.3–1.5 strength
   range; 16 GB VRAM; project maturity varies.
   **Reliability: technically high; production readiness medium** — the maturity and issue lists are
   the weak point, not the concept.

### C. Add a second pass

6. **Two-pass inpaint / masked img2img** — Pass 1 composes the scene with both people and no character
   LoRAs (or one). Pass 2 masks/crops one character’s face and upper body, re-renders it with only that
   character’s LoRA at denoise 0.35–0.45, and pastes it back with a feathered mask. Repeat for the
   second character.
   **Pros:** one LoRA at a time; base composition and lighting preserved; no regional custom node;
   works with Krea 2 end-to-end if a Krea 2 img2img/inpaint graph is added.
   **Cons:** new Krea 2 inpaint workflow; slower (three or more calls); seams; denoise tuning; cannot
   recover a head that Pass 1 cropped; overlapping faces/hands are hard.
   **Reliability: medium–high when subjects are spatially separated and the base has both faces; low
   when they overlap.** The app does not have this Krea 2 path today — its edit workspace uses Qwen
   Image Edit 2511.

7. **Crop-and-refine / regional detailer** — same as two-pass, but crop a square around each subject,
   upscale it, run Krea 2 img2img with that subject’s LoRA, resize and paste back. This is the
   technique CliffNodes’ V12 detailer uses.
   **Pros:** more face pixels than a full-body Krea 2 render; better likeness for small/distant faces;
   no regional attention needed.
   **Cons:** seams/lighting; masks must avoid the other person; no simultaneous interaction control;
   detailer bugs in Cliff’s node.
   **Reliability: medium–high for separated subjects; medium for close ones.**

8. **Two independent renders + manual composite** — render Dean alone with his LoRA, Becky alone with
   her LoRA, then mask/composite them into one image.
   **Pros:** each render is clean and single-character; no LoRA blending.
   **Cons:** poses, lighting, scale and interaction do not align; compositing is manual; poor for
   touching/overlapping poses.
   **Reliability: low–medium — only for simple, separately staged figures.**

9. **Krea 2 base + Qwen edit / reference second pass** — compose on Krea 2, then use the app’s Qwen
   Image Edit 2511 with the character’s approved reference image to replace each face/body.
   **Pros:** the app already has the edit path; edited identity uses a reference, not a global LoRA;
   no new Krea 2 inpaint.
   **Cons:** a different model and look; reference-edit quality varies; not Krea 2 end-to-end.
   **Reliability: medium — pragmatic, but not a Krea 2-only answer.**

### D. Training-side option

10. **One multi-character LoRA** — train **one** LoRA on duo images with captions that name positions
    and triggers (“left: person A…, right: person B…”); load that one LoRA for the pair.
    **Pros:** one artifact; no regional node; Krea 2 separates two or three characters reasonably
    well; the community reports 1.5 strength, more steps and a lower LR, with rank 8 enough for two
    faces.
    **Cons:** fixed cast; needs a duo dataset/caption pipeline; 1.0 strength was insufficient in the
    community test; more than five characters is unreliable; retraining for every cast change.
    **Reliability: medium–high for a fixed pair/trio; low beyond three.** This is a different product
    from “two separate character LoRAs.”

### What I would choose

- **One character:** global LoRA — current pipeline.
- **Two separated characters:** pilot **cyberdelia** (smallest integration) or **two-pass inpaint**
  (no regional node, but a new Krea 2 graph).
- **Close/overlapping/contact:** regional node — **RegioCraft** for general, **Cliff V12** only if
  you can fork/maintain it.
- **Fixed Dean+Becky pair, repeated often:** a **single multi-character LoRA** is worth considering
  alongside the regional node.
- **Quick fallback:** one character per image, or Krea 2 base + Qwen edit.
- **Avoid:** global stacking for two identities, trigger-order tricks, and manual composites for
  interacting figures.

The app today has options 1–4 with no new work; options 5–10 are new tooling or training. The
Playground/Dean validation is a **single-character** test and the vivid catalog prompts now make it
render in colour (see §7).

## 1. What the app does today

- `ComfyUIImageClient.ApplyLoras` appends scene LoRAs first and character LoRAs last as a single
  model-only chain. Krea 2 uses `LoraLoaderModelOnly`; the last node feeds the sampler.
- `SceneImageRenderingJobHandler` resolves every selected character LoRA and calls
  `CharacterLoraPromptTokens.Prepend`, which puts **all** trigger tokens at the start of the positive
  prompt. The scene text itself names people (“Dean”, “Becky”) but the trigger/LoRA binding is global.
- The Playground suite (`ImageSuiteRenderDriver`) renders each cell with the selected model,
  **only the cell’s declared seed** from the catalog, and the model’s own qualified sampler envelope.
  Catalog `steps`/`cfg`/`sampler` values are recorded but are **not** applied by the suite.
- Krea 2 is **local-only** in this app (serverless Krea 2 is refused). The host is a 16 GB RTX 5080.
- The scene/blocking model carries `FramePosition` (horizontal/depth), not pixel boxes. A regional
  node that needs free boxes needs either a new box UI or a heuristic layout from those positions.
- The character-LoRA picker currently offers only **0.6–1.0** strength. The community regional work
  commonly uses **1.3–1.5** for masked character LoRAs; that is a picker limitation to address if
  regional is adopted.

## 2. The failure that started this

Image `50bda064…` (2026-11-14 18:28):

- Krea 2 Turbo, 1024×1024, 30/5/dpmpp in the stored settings.
- Prompt: `ohwx-becky, ohwx-dean, Inside a steamy communal shower…`
- Character LoRAs: Becky `44fe095d…` at 0.8, Dean `858071…` at 0.8.
- Scene LoRAs: `krea2_anatomy_dicktator_male` 0.8, `krea2_nsfw_v4_v43exp` 1.0.
- The image shows a good Becky and **Dean’s head is cropped above the top edge**; when the head
  appears in other renders it does not hold Dean’s likeness.

Two independent problems are mixed here:

- **Composition:** the plain “wide establishing shot” did not keep the standing man’s head in frame.
  A regional LoRA does not fix a head that the camera composition removed.
- **Global identity stacking:** both LoRAs influence the whole image; both triggers are at the front;
  there is no regional ownership. Becky is the clear foreground face and her trigger is first; Dean is
  second and often cropped. This is exactly the “first LoRA dominates, second blends” pattern the
  community describes.

Production images confirm the pattern with **the same Dean LoRA at the same 0.8 strength**:

| Production image | Prompt | LoRA | Saturation |
|---|---|---|---:|
| `a730c4f9…` 19:10 | plain “eye level … photorealistic **editorial photograph**” | Dean 0.8 | **0.041** grey |
| `d474f0e3…` 19:11 | same | Dean 0.8 | **0.048** grey |
| `67ef9760…` 18:22 | vivid “Inside a steamy communal shower…” | Dean + Becky 0.8 | **0.203** colour |
| `baf8a149…` 18:22 | same | Dean + Becky 0.8 | **0.213** colour |
| `50bda064…` 18:28 | same + scene LoRAs | Dean + Becky 0.8 | **0.234** colour |

The grey production images are **Dean alone with a plain editorial prompt**. The colour ones are
**the explicit scene prompt**. The LoRA is at 0.8 in both. That is the clue that led to the colour tests.

## 3. The grey-image investigation (important, but not multi-character)

The Playground suite was producing grey images for every cell. I ran the app’s actual Krea 2 graph
through ComfyUI, with the same seed/prompt and only the LoRA/sampler varied.

| Test | Sampler | Saturation |
|---|---|---:|
| No LoRA, suite prompt | 8 / 1 / euler+simple | **0.020** grey |
| Dean 0.8, suite prompt | 8 / 1 / euler+simple | **0.023** grey |
| Dean 1.0, suite prompt | 8 / 1 / euler+simple | **0.049** grey |
| No LoRA, suite prompt | 30 / 5 / dpmpp_2m_sde+karras | **0.376** colour |
| No LoRA, **vivid** prompt | 8 / 1 / euler+simple | **0.692** colour |
| No LoRA, vivid prompt | 30 / 5 / dpmpp_2m_sde+karras | **0.936** colour |
| No LoRA, vivid catalog prompt | 8 / 1 / euler+simple | **0.499** colour |
| Dean 0.8, vivid catalog prompt | 8 / 1 / euler+simple | **0.464** colour |
| Dean 1.0, vivid catalog prompt | 8 / 1 / euler+simple | **0.464** colour |

Conclusions:

- **The LoRA is not desaturating the image.** The no-LoRA baseline is grey at 8/1 with the plain prompt.
- The Krea 2 qualified envelope is **8 steps / CFG 1 / euler / simple**. The old catalog wording
  (“photorealistic editorial photograph”, “plainly furnished room”, “plain t-shirt”) collapses to
  monochrome at that envelope. At 30/5/dpmpp, or with explicit vivid colour, it does not.
- The app’s stored settings (30/5/dpmpp) are not the sampler the Krea 2 graph uses; the Krea 2 builder
  takes the model’s qualified envelope. The suite applies only the seed. The manual 30/5 test is a
  useful experiment, not the current suite path.
- **Fix applied:** both catalogs now use “Vivid color photograph…”, a bright red t-shirt/blue jeans,
  a warm wooden floor, green plant and blue sky, and vivid natural colours/saturated skin. The updated
  `face-close-front` prompt renders colour with and without Dean at 8/1. Re-importing updates the
  suite cells; the old grey runs keep their old cells.
- The training set itself is colour: mean saturation **0.343**, mean value 0.431, only 2 of 43 images
  below 0.15 saturation. It is, however, dark: 21 of 43 cells are the dim / hard-rim / night lights.
  That is a useful secondary observation for future LoRA datasets, not the cause of this grey run.
- The production plain-editorial Dean-only shots are expected to be grey at 8/1 too; the fix is vivid
  colour wording or the 30/5/dpmpp path, not a retrain.

## 4. The options for multiple characters in one Krea 2 image

### 4.1 Global LoRA stacking (current)

**Mechanism:** one model-only chain; all character LoRAs applied to every token; all triggers prepended.

**Pros:** already implemented; no custom nodes; simple; works for one character and for some
two-character images where one character is visually dominant/obscured.

**Cons:** no per-subject ownership. The community description is exact: “one face, two hairstyles”,
the first LoRA often dominates, the second blends. Triggers at the front amplify the first. Scene
LoRAs compete. Increasing strength or reordering triggers only shifts the bias; it does not bind a
LoRA to a subject.

**Verdict:** keep as the one-character path and as a fallback. Do not treat it as reliable for two
identities in one frame.

### 4.2 Regional LoRA custom nodes (the community solution)

These apply each character LoRA only inside a region (split, free boxes, or mask). The three
projects below were researched from their READMEs, GitHub issues and repository metadata.

#### A. cyberdeliaAI — Krea2 Two Character Composer

- **Source:** https://github.com/cyberdeliaAI/comfyui-krea2-two-character-composer (MIT)
- **What it is:** one ComfyUI node for exactly **two** Krea 2 characters, each with its own prompt,
  trigger, LoRA and strength. Layouts: Left/Right or Top/Bottom split, two free boxes, or masks.
  The regional engine is included; no extra Python dependencies. Optional negatives through
  NegPiP (AGPL-3.0) only if installed.
- **Popularity (2026-11-14):** 0 stars, 0 forks, 1 open issue, created 2026-10-13, releases
  0.4.5/0.4.6. The only issue reports severe slowdown/RAM+VRAM buildup when the composer re-executes
  on an 8 GB GPU, with a patch attached and no maintainer reply.
- **Strengths:** simplest regional integration; Krea 2-specific; split layout is a natural fit for
  the app’s left/right staging; tests in the repo; no deps; per-character prompts and triggers;
  no global trigger prepend required.
- **Limits:** exactly two characters; still images only; no reference-image lock; no detailer;
  new/zero community; one reported performance problem; no provider/serverless path.
- **App fit:** **best first pilot for two-character scenes.** Integration is a new Krea 2 graph
  builder plus per-character prompts/triggers; a left/right split can be derived from
  `SceneBlocking`/`FramePosition` without a box UI. Free boxes would need a UI.

#### B. CliffNodes — Krea2 Regional Multi-LoRA (V12)

- **Source:** https://github.com/CliffNodes/Krea2-Multi-Character-Lora-Node-with-bounding-box-Scene-and-Outfit-Edit (MIT)
- **What it is:** unlimited regional LoRAs with bounding boxes; V12 adds hard cross-modal attention
  ownership, an attraction field to place subjects in boxes, box-authoritative framing, scene/outfit
  transfer through the Krea 2 identity edit LoRA, and an optional regional body/face detailer.
  Also v3 reference lock and older v1/v9 nodes.
- **Popularity:** **104 stars, 13 forks, 19 open issues**, created 2026-07-06, last code
  **2026-08-01**, no releases. Most adopted of the three.
- **Community/issues:** #20 “enabling this pack changes every model dropdown in ComfyUI” with a
  workaround (delete `fedor_model_organizer.js`); #18 detailer/identity edit not working for at least
  one user (`no detail plan`, wrapper TypeError); #15 settings not saved; #17 missing node type;
  #19/#12 wrapper TypeError; #4 LoRA keys matching 0/264 (maintainer says fixed in the Aug 1
  Musubi/Kohya/PEFT support commit; a later comment confirms 264/264); #3 overlapping boxes bleed.
  The issue list is a real maintenance signal, not just popularity.
- **Requirements:** recent ComfyUI/Krea 2; `torch >= 2.5` with FlexAttention and a working
  `torch.compile` (Triton); optional `ultralytics` + `face_yolov8m.pt` for the detailer. No other
  custom-node deps.
- **App fit:** highest capability, **high integration cost**: needs a box UI/data source (the app
  currently has only `FramePosition`, not pixel boxes), per-region prompts, FlexAttention/compile on
  the 16 GB host, detailer wiring and time, and a maintained fork. Not the first dependency.

#### C. zeus-onl — RegioCraft

- **Source:** https://github.com/zeus-onl/RegioCraft (MIT)
- **What it is:** unlimited regional LoRA/LoKr with a visual box editor; per-region prompts and
  triggers with auto-activation from the base prompt; reference-image lock; cross-region attention
  isolation; sparse-token engine; grounded edit instructions via `krea2edit`; Krea2 and Flux.2-Klein.
  It is a merge of three parent nodes (Gorecheese’s masking engine, Shy’s sparse/attention work,
  Fedor’s unlimited regions/LoKr/reference lock).
- **Popularity:** **15 stars, 1 fork, 0 open issues**, created 2026-07-29, last code 2026-09-04;
  releases 1.0.1–1.0.3 (commits include 1.0.6). Less adopted, no issue activity.
- **Strengths:** unlimited regions; per-region text/trigger; reference lock for identity drift;
  attention isolation; sparse tokens are the most memory-conscious option; no extra Python deps.
- **Limits:** the visual editor is not useful to a server-side app, but the underlying
  `regions_json`/conditioning path is; no detailer; less community validation; Krea2+Flux.2.
- **App fit:** **best general-purpose option** if you need more than two characters, per-region
  prompts, or reference locking, and can spend the integration effort. Medium-high effort.

#### D. januspluto — ComfyUI-Krea2-Regional (parent engine)

- **Source:** https://github.com/januspluto/ComfyUI-Krea2-Regional (MIT)
- **Popularity:** 17 stars, 7 forks, 1 open issue, created 2026-07-08, pushed 2026-11-05.
- **What it is:** single-pass regional prompting + per-region LoRA for Krea 2, with a canvas editor.
  cyberdelia’s engine is derived from it. It is the most actively updated regional foundation and
  worth evaluating as an alternative to building on the two-character wrapper.

#### E. Other options seen in the ecosystem

- `FVM_K2_Compose` / other ComfyICU community nodes: not evaluated in depth; the three above cover
  the design space.
- `OzzyGT/krea2_lora_mask_blocks`: a **training-side** masked-LoRA approach, not a runtime regional
  node; relevant only if you want to train masked adapters.
- A single multi-character LoRA (below) is a training-side alternative, not a node.

### 4.3 One multi-character LoRA (training approach)

A Hugging Face discussion by the author of `ifmylove2011/girlslike-zimage`
(https://huggingface.co/ifmylove2011/girlslike-zimage/discussions/19, 2026-08-11, Chinese) reports:

- Krea 2 separates concepts relatively well; **two or three characters** are feasible, **more than
  five** is unreliable.
- They trained **one LoRA containing multiple characters**, using concatenated/duo images and
  captions that name positions (left/right, foreground/background) and use trigger words rather than
  pronouns.
- **LoRA strength 1.5** separated the two characters noticeably; **1.0 was not enough** and blended;
  under 1000 steps was insufficient; lower learning rate and more steps helped; rank 8 was enough for
  two faces (rank 2 is theoretically enough for one face).
- Position/trigger placement matters: a name as the first trigger can over-weight that character and
  blend the others; randomize positions and trigger placement.

**App fit:** a different training product, not an inference-node integration. It would require a
duo/multi-character dataset and caption pipeline (the current dataset planner is single-character).
Longer term, potentially strong for a fixed Dean+Becky pair; not a quick fix.

### 4.4 Two-pass composite / inpaint

Generate the scene with one character or the base, then render/inpaint the second character’s
face/body with their own LoRA (or generate each character separately and composite). Uses the app’s
existing edit/inpaint surfaces; no custom nodes; reliable identity separation; slower and seam-prone.
**App fit: best low-risk fallback** while a regional node is evaluated.

### 4.5 One character per image

For beats that do not need both, render each character separately. Trivial, reliable, but not a
solution for a two-person composition.

## 5. Popularity and community snapshot (2026-11-14)

| Project | Stars | Forks | Open issues | Created | Last code | Releases | License |
|---|---:|---:|---:|---|---|---|---|
| CliffNodes Krea2 Regional Multi-LoRA V12 | 104 | 13 | 19 | 2026-07-06 | 2026-08-01 | none | MIT |
| cyberdelia Two Character Composer | 0 | 0 | 1 | 2026-10-13 | 2026-11-12 | 0.4.5, 0.4.6 | MIT |
| RegioCraft | 15 | 1 | 0 | 2026-07-29 | 2026-09-04 | 1.0.1–1.0.3 | MIT |
| januspluto Krea2-Regional (parent) | 17 | 7 | 1 | 2026-07-08 | 2026-11-05 | none | MIT |

What the numbers mean and do not mean:

- **CliffNodes is the only one with meaningful adoption.** 104 stars and 19 open issues indicate
  real use and real bug reports; the code has not changed since 2026-08-01. The model-organizer
  side effect (#20) and the detailer/edit failures (#18) are concrete integration risks.
- **cyberdelia is new and unvalidated**, but the README is specific, the repo has tests, and it is
  Krea 2-only/two-character. One 8 GB performance issue with a patch is the only community feedback.
- **RegioCraft is niche** (15 stars) with no reported issues; less evidence either way. Its parent
  work is credited and the feature set is the broadest of the lightweight options.
- I found no substantive Reddit/YouTube discussion for these nodes in the searches I ran. The
  Civitai RegioCraft page was blocked by Cloudflare, so its download/like counts could not be
  collected. The Hugging Face discussion above is the most useful training-side community data.
- Stars are not a quality measure. The choice should be driven by feature fit, maintenance, and the
  app’s 16 GB host.

## 6. Feasibility in this app

| Option | Feature fit | Integration effort | Main risks | Recommendation |
|---|---|---|---|---|
| Global stacking (current) | one character; unreliable two | none | blends identities; no per-subject | keep for one character / fallback |
| cyberdelia composer | high for exactly two characters; left/right split | medium-low | 0 stars; 2-only; no reference/detailer; 8 GB perf issue | **pilot first for two-character** |
| RegioCraft | high/general: unlimited, per-region prompts, reference lock | medium-high | less validation; complex API; no detailer | **best general option** |
| CliffNodes V12 | highest: boxes, detailer, scene/outfit transfer | high | stale, 19 issues, model organizer side effect, detailer bugs, FlexAttention/compile, box UI | only with a maintained fork |
| januspluto parent | high regional foundation; active | medium | fewer end-user docs | evaluate as base |
| Two-pass composite | high reliability | medium | slower, seams, orchestration | fallback |
| One multi-character LoRA | high for a fixed duo if trained well | high (new dataset/training) | not a node; needs duo captions/data | longer-term |

### 6.1 What integration actually requires

1. **Install and pin** the chosen node pack on the local ComfyUI host (Krea 2 is local-only).
   Add an `/object_info` availability check and a fallback to the current global path.
2. **New Krea 2 regional graph builder**: loaders → global scene LoRAs → regional node → sampler.
   Character LoRAs go into the node; they must not also be in the global chain.
3. **Per-character prompt split.** The app currently generates one holistic scene prompt. A regional
   node needs a base scene prompt + one prompt per character. The `CompiledMediaBrief` /
   `PromptOverrides` per-character fields can supply this, but the prompt contract and LLM output
   need a regional variant. This is the largest product change.
4. **Remove global trigger prepending.** `CharacterLoraPromptTokens.Prepend` must be bypassed; each
   region gets its own trigger.
5. **Layout source.** `SceneBlocking`/`FramePosition` gives left/right and foreground/depth, not
   pixel boxes. The cyberdelia **Left/Right split** can be derived; free boxes need a new UI or a
   heuristic. Cliff/RegioCraft also support auto vertical/horizontal strips, but those are not a real
   composition.
6. **Strength range.** The regional community uses **1.3–1.5** for masked character LoRAs; the app
   picker currently caps at 1.0. Either extend the picker or accept weaker identity.
7. **16 GB host test.** cyberdelia’s only issue is an 8 GB regression; Cliff V12 adds
   FlexAttention/compile and a 40–60 s detailer; RegioCraft’s sparse tokens are the most
   memory-conscious. Test the exact 1024×1024 two-character graph and a batch.
8. **Licence/security.** All three are MIT, but they are third-party Python inside ComfyUI; review
   and vendor/pin the code. NegPiP (cyberdelia optional) is AGPL-3.0; avoid unless accepted.
9. **Scene LoRAs** stay global before the regional node. The anatomy/NSFW scene LoRAs in the
   Dean/Becky image are global and can also alter identity/colour; keep them out of identity
   validation.

## 7. Test evidence and reproduction

### 7.1 Direct Krea 2 tests

The app’s exact Krea 2 graph was submitted to the local ComfyUI at `http://192.168.0.10:8188`
with the same prompt/seed and only the LoRA/sampler varied. Saturation is the mean HSV S channel
(0 = grey, ~0.3+ = colour).

- Plain suite prompt, 8/1/euler: no LoRA **0.020**, Dean 0.8 **0.023**, Dean 1.0 **0.049**.
- Plain suite prompt, 30/5/dpmpp: no LoRA **0.376**, Dean 0.6 **0.375**, Dean 0.8 **0.369**,
  Dean 1.0 **0.384**.
- Vivid prompt, 8/1/euler: no LoRA **0.692**; 30/5/dpmpp **0.936**.
- Updated vivid catalog `face-close-front`, 8/1/euler: no LoRA **0.499**, Dean 0.8 **0.464**,
  Dean 1.0 **0.464**.

### 7.2 Production images

- `a730c4f9…` 19:10, Dean 0.8, no scene, plain editorial: **0.041** grey.
- `d474f0e3…` 19:11, same: **0.048** grey.
- `67ef9760…` 18:22, Dean+Becky 0.8, no scene, vivid scene: **0.203** colour.
- `baf8a149…` 18:22, same: **0.213** colour.
- `50bda064…` 18:28, same + scene LoRAs: **0.234** colour; Dean’s head cropped.

### 7.3 Training-set colour

The 43 Dean training members: mean saturation **0.343**, mean value 0.431, 2/43 below 0.15
saturation. The set is colour, but 21/43 are dim/hard-rim/night cells. Not a B&W dataset.

### 7.4 Playground catalog fix

Both catalogs now use “Vivid color photograph…”, a bright red t-shirt/blue jeans, a warm wooden
floor, green plant and blue sky, and vivid natural colours/saturated skin. Re-importing updates the
suite cells; existing runs keep their old cells. The catalog importer tests pass 13/13
(`dotnet test … --filter FullyQualifiedName~ImageSuiteImporterTests`).

## 8. Recommendation and decision

### Immediate (do now)

1. **Finish the Dean-only validation in colour**: `dean-lora-validation`, `close-front` and the
   other singles, Dean 0.8 and 1.0, no scene LoRAs, no character, seed declared. The vivid catalogs
   now colour at the app’s 8/1 envelope. This tells you whether the LoRA itself holds identity.
2. **Do not retrain based on the grey images.** They are a prompt/model-envelope issue. The LoRA is
   present and colour-safe at 0.6–1.0.
3. For production Dean-only shots, use the vivid scene wording (or 30/5/dpmpp) rather than the plain
   “photorealistic editorial photograph” wording.

### Multi-character (after the Dean-only test)

- **Pilot cyberdelia** for exactly two characters: lowest integration, Krea 2-specific, left/right
  split fits the app’s staging, no extra deps. Pin/vendor the version, test the 16 GB host, and
  vendor the 8 GB performance patch if needed.
- **Choose RegioCraft** if you need unlimited regions, per-region prompts/triggers, or reference
  locking; it is the better long-term general path, at higher integration cost.
- **Choose CliffNodes V12 only if** you need boxes/detailer/scene-and-outfit transfer and are prepared
  to fork and maintain it; its current issue list and Aug 1 code freeze make it a poor first dependency.
- **Keep two-pass composite/inpaint** as the fallback; it needs no custom nodes and is reliable.
- **One multi-character LoRA** is a longer-term training project, not a quick option; the HF evidence
  says 2–3 characters are feasible with positional captions, 1.5 strength, more steps/lower LR, and
  modest rank.

### Gate for the regional decision

Run the same two-character prompt/seed with the current global stack and with the pilot regional
node. Measure: identity of each character (vs approved references), face presence/framing, bleed
between the two, prompt adherence, and VRAM/time on the 16 GB host. Do not adopt a node on stars
alone; the community evidence is thin and the issue lists are the real signal.

## 9. Open questions

1. Is `krea2_turbo_fp8_scaled` correctly qualified at **8/1/euler**, or should the app use **30/5/dpmpp**
   for this checkpoint? The suite graph uses 8/1; the stored settings are 30/5; the vivid prompt at
   8/1 colours, so the prompt fix is sufficient for the Playground, but the envelope question remains.
2. Which regional node’s API can the C# graph builder emit without a fragile custom-node contract?
   cyberdelia is a single node; RegioCraft’s `regions_json`/conditioning is more flexible but larger.
3. How should the app derive pixel boxes from `SceneBlocking`/`FramePosition`? A left/right split is
   easy; free boxes and overlaps need a UI or a documented heuristic.
4. Does the 16 GB RTX 5080 hold the regional graph + two character LoRAs + scene LoRAs at 1024×1024,
   and at what time cost? Test before committing.
5. Should the regional path be a feature flag with fallback to the global chain, and how are its
   failures surfaced to the operator?
6. If a single multi-character LoRA is pursued, how are duo images/captions generated and validated?
   The current dataset planner is single-character.

## 10. Sources

- cyberdeliaAI, Krea2 Two Character Composer: https://github.com/cyberdeliaAI/comfyui-krea2-two-character-composer
  (README; issue #1 8 GB slowdown).
- CliffNodes, Krea2 Regional Multi-LoRA V12: https://github.com/CliffNodes/Krea2-Multi-Character-Lora-Node-with-bounding-box-Scene-and-Outfit-Edit
  (README; issues #20, #4, #18, #15, #17, #19, #3).
- zeus-onl, RegioCraft: https://github.com/zeus-onl/RegioCraft (README).
- januspluto, ComfyUI-Krea2-Regional: https://github.com/januspluto/ComfyUI-Krea2-Regional
- Hugging Face, Krea 2 multi-character LoRA training discussion:
  https://huggingface.co/ifmylove2011/girlslike-zimage/discussions/19
- Krea official training documentation: https://www.krea.ai/docs/user-guide/features/training
- Comfy.ICU node listing for cyberdelia:
  https://comfy.icu/node/Krea2TwoCharacterComposer
- App code: `DreamGenClone.Infrastructure/Models/ComfyUIImageClient.cs` (`ApplyLoras`, Krea 2 graph),
  `DreamGenClone.Web/Application/RolePlay/SceneImageRenderingJobHandler.cs`,
  `DreamGenClone.Web/Application/RolePlay/ImageSuiteRenderDriver.cs`,
  `CharacterLoraPromptTokens`/`ImageStep` prompt handling.
- Catalogs: [`dean-lora-validation`](dean-lora-validation/manifest.json),
  [`dean-sfw-baseline`](dean-sfw-baseline/manifest.json).

## 11. Appendix — the validation catalogs

- **`dean-lora-validation`** — 24 cells. Close front/3/4L/R/profile L/R; medium face/body front,
  3/4L/R, profile L/R, walking front/profile, sitting front/profile; full front/walking/sitting;
  medium back, full back; far front/walking; subject left/right third. One `krea2` prompt and seed per
  cell. Use with Dean’s LoRA, no scene LoRAs, Character `(no character)`.
- **`dean-sfw-baseline`** — 36 cells: 24 single male (two ordinary activities in each of 12 camp
  locations), 8 male+female, 4 three-person. Same settings; singles with Dean only; pairs/groups
  optionally add Becky’s LoRA for the real two-character stack.
- Both catalogs are character-agnostic: prompts do not name the character; the LoRA and trigger
  supply identity.
- Import via Playground → Suites & verdicts → Catalogs on disk → Import. Re-import updates the
  suite cells in place; existing runs keep their snapshots.
