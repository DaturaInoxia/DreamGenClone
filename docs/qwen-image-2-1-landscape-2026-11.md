# Qwen-Image-2.1 landscape — refresh 2026-11-15

What exists in the Qwen-Image-2.1 world beyond what this repo already had (last acquisition sweep:
**2026-10-18**), what was wired in this pass, and what was deliberately left out with the exact blocker
named.

Everything below was read off a page that was actually fetched (Hugging Face model card / `raw/README.md`,
HF API `tree` listing, Civitai model page, or a shipped workflow JSON). Anything an author did not state is
marked `UNVERIFIED` — nothing here is inferred silently, and no filename was guessed.

---

## 0. Two structural findings that change the decisions

**0.1 — There is no separate "Qwen-Image-Edit-2.1", and there is no Qwen 2.0 in this line.**
2.1 is a *unified* 7B DiT: the same `diffusion_models` file serves text-to-image and instruction editing, and
editing is done by passing reference images to `TextEncodeQwenImage21` (which also emits the latent), with
`QwenImage21Cache` for prefix-KV reuse. The official template wires `image_1` … `image_10` (node exposes more
slots; the card says 16, the template note says 10 — treat **10** as the supported figure).
A `Qwen-Image-Edit-2511` or `Qwen-Image-2512` LoRA is a **different architecture** and will not load here.
Sources: [docs.comfy.org Qwen-Image-2.1 tutorial](https://docs.comfy.org/tutorials/image/qwen/qwen-image-2-1),
[QFw-Org checkpoint repack](https://huggingface.co/Comfy-Org/Qwen-Image-2.1).

**0.2 — There is no "unlock" LoRA for 2.1, and there cannot be one.**
The open weights ship no content filter and the denoiser has no refusal path. AtomicChat measured it on 45
adult-rated prompts: the **stock** text encoder rendered 40/45 as asked, and an abliterated encoder flipped
**0 of 45**. So explicitness comes from **capability adapters** (anatomy, acts, framing) and prompt density,
not from a gate-opening download. Sources: [AtomicChat card](https://huggingface.co/AtomicChat/Qwen-Image-2.1-Turbo-Uncensored-GGUF),
[pot tok ao heretic TE](https://huggingface.co/pottokao/Qwen-Image-2.1-Text-Encoder-Heretic-GGUF).

This is why the LoRA rows added in this pass are capability adapters, and why nothing here is called an
"uncensored LoRA" unless its author's card actually demonstrates adult behaviour.

---

## 1. Checkpoints — what is new and what this repo now carries

| Checkpoint | DiT filename (exact) | Envelope (author) | NSFW | Status here |
|---|---|---|---|---|
| **Noct Q Uncensored Realism V4.0** *(existing baseline)* | `noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors` (= `NoctQ_V4_int8_convrot.safetensors`) | 25 / cfg 3 / euler / simple | yes | already registered + profiled |
| **Noct Q Anime V1** | `NoctQA_V1_int8_convrot.safetensors` | 25 / cfg 3 / euler / simple | yes (anime) | **new:** compiler profile seeded; model row via `qwen21-uncensored-configure` |
| **ChatR Labs Uncensored Omni (step 90 000)** | `qwen-image-2.1-step90000-INT8-ConvRot-comfy.safetensors` | 35 / true CFG 5.0 / `er_sde` / simple | yes | **new:** compiler profile seeded; model row via `qwen21-uncensored-configure` |
| Noct Q Uncensored Realism V3.0 | `NoctQ_V3_base_int8_convrot.safetensors` | 25–50 / cfg 3 | yes | not registered — superseded by V4 (the card measures V4 rendering requested explicit scenes 3× as often) |
| Pipi | `pipi-Qwen Image 2.1-int801.safetensors` | 40 / cfg 1.0 / Euler | **unverified** | not registered — requires the literal trigger `photorealistic` in the prompt, which this app has no per-checkpoint trigger for, and its card makes no adult claim |
| Aisha NSFW v5.1 | `aisha_nsfw_beta_v5_1_qwen21_turbo_bf16.safetensors` | `UNVERIFIED` (Turbo-derived, bf16-only) | yes | not registered — no published steps/cfg, so there is nothing honest to qualify it with |
| Qwen-Image-2.1 **Turbo** (official) | `qwen_image_2.1_turbo_int8_convrot.safetensors` | 8 / cfg 1 / euler / **`ManualSigmas`** | no | not registered — see §4.1 |

### 1.1 Why the two new rows are seeded as compiler profiles *and* as model rows

A compiler profile is keyed on the **checkpoint filename** (never the family): without a row naming the exact
filename, every compile and render of that model is refused by name. Both new checkpoints are DiT-only swaps
behind the existing Qwen-Image-2.1 graph, so they need no new graph code — only their own data:

```powershell
# registers both model rows (UNQUALIFIED — see below), additive, idempotent
dotnet run --project DreamGenClone.DbQuery -- qwen21-uncensored-configure
```

The rows are written with `"Qualified": false` **on purpose**. In this app "qualified" means *a render on this
host produced the image*, and that is what every existing row's `ProofId` names. These two checkpoints only
have their authors' published settings, so the artifacts and envelope are pre-filled (the expensive part) and
the operator completes one render, then flips `Qualified` to true and records the `ProofId` in Model Manager
(`/model-manager`). Until then the render refuses the row by name with a message naming the missing
qualification — the 2026-09-24 class of failure (a plausible-looking config producing blown-out renders that
nothing flagged) is exactly what this prevents.

### 1.2 The two new profiles, and the caveats recorded on them

- **Noct Q Anime V1** — `profile-qwen-image-2-1-noct-q-anime`. Same 120/3400/700 budget as the base row
  (same architecture, same dialect). Its card carries a *measured* prompt requirement: *"Start with 'An anime
  illustration of…' … Without the word 'anime' you get a photo. No trigger word."* That requirement is
  declared on the row as the required component `anime-illustration-opening`, but the scene compiler is
  family-level and does **not** enforce a per-checkpoint opening, so this is recorded `PROVISIONAL`.
  Its negative is empty: the card points at "the negative prompt from the workflow", which ships inside
  `NoctQ_Anime_V1_workflow.json` and is never published as text — inventing that string would be a fabricated
  citation.
- **ChatR Labs Uncensored Omni** — `profile-qwen-image-2-1-uncensored-omni`. 35 / cfg **5.0** / `er_sde` /
  simple. The `cfg > 1` is correct here and is *not* the SDXL-cfg trap that wounded the cfg-1 base row: the
  card states *"This is a regular LoRA merge; it does not provide few-step distillation."*
  Recorded honestly, because it changes what the row is *for*: the author's own benchmark moves adult prompt
  adherence **85.1 → 89.7**, ordinary SFW prompts 79.8 → 79.6, and anatomy **70.3 → 69.4** — it buys
  adherence, **not** anatomy. Do not expect it to fix the anatomy axis the explicit-anatomy programme is
  chasing.
  Open item on the row: the card asks for a **single space** as the negative prompt and warns that *"an
  omitted or empty negative prompt disables true CFG even when `true_cfg_scale` is greater than 1"*. That
  statement is about their Diffusers pipeline (where true CFG is skipped outright); the ComfyUI node keeps a
  real, empty conditioning tensor, so cfg 5.0 still runs — but with a different baseline than the author
  tuned. No researched negative *text* exists for this build, so the value stays empty (B-135 D10) and the
  discrepancy is recorded rather than papered over.

---

## 2. LoRAs — added to the scene-LoRA catalogue

```powershell
dotnet run --project DreamGenClone.DbQuery -- qwen21-lora-catalog-configure
```

Additive (`ON CONFLICT DO NOTHING`): only rows that do not exist yet are inserted, and an operator-edited row
is never overwritten.

| Row | File | Category | Strength | Why it is here |
|---|---|---|---|---|
| ChatR Labs Uncensored Omni v0.1 | `chatrlabs-omni-lora-v0.1-bf16.safetensors` | Unlock | 1.0 | The one adapter whose **model-only** nature is proven at tensor level (224 modules across 32 blocks, 448 tensors, `to_q/k/v/out` + MLP). Card: strength 1.0, 35 steps, true CFG 5.0, KV cache on. It is the 32 000-step adapter; the quantized repo is a later 90 000-step *merge*, not a conversion of this file. |
| Natural skin detail V1 | `NaturalSkinDetail-V1（Qwen image 2.1）.safetensors` | Style | 0.6 | Author's own numbers: *"Recommended strength: 0.6"*, range 0.5–0.75. Targets the plastic "AI skin" look. The filename really does carry **fullwidth** parentheses — it is the ComfyUI `lora_name`, do not "fix" it. |
| Restore (anti-overdetail) | `qwen-image-2.1-restore.safetensors` | Style | 1.0 | The *opposite* tool: Qwen 2.1's photographic failure is over-detailing ("skin turns gritty, pores … faces look older"). Author: start at 1.0, 0.5 on blurry inputs, CFG 1 / euler / simple. Measured by its author: plain 2.1 is better at 25 steps than 8, and this LoRA "helps most at 8 steps". **Never stack it with NaturalSkinDetail.** |
| AnyAngle camera move | `QI2.1_AnyAngle.safetensors` | Style | 1.0 | Edit-only re-shoot from a new camera position (reconstructs the scene, re-renders the view). Author: strength **1**, *"use CFG 3.0 and 20 steps or more"*. Carries its trigger token verbatim — the reference pair **is** the instruction. |
| Angles sheet / turnaround | `angles_qwen_edit.safetensors` | Style | 1.0 | Turns one portrait into a 2×2 **clothed** turnaround sheet — a character-sheet step for the asset catalogue, not an act adapter, despite its page's `nsfwLevel 60` (a classifier score on a gallery image, not a capability claim). Author: 1.0, 25 steps, CFG 1, euler/simple, 1344×768. |
| NSFW de-censor edit v1 | `qwen21_nsfw_edit_v1.safetensors` | Unlock | 1.0 | **Inserted DISABLED.** The only 2.1 adapter that targets censorship artefacts (mosaic, bars, gaussian blur), and its author's own verdict is *"this lora is definitely not an overall improvement and in many cases loses against the base model, including identity preservation … I can't really recommend it"*. Civitai grants **no commercial rights** (`allowCommercialUse: []`). Kept for provenance and a possible one-shot repair pass; the picker never offers it. |

The catalogue's 15 existing rows were left untouched. Two of them are worth knowing about when testing the
above: **TheseAlpacas V2** declares *no* trigger words (its dataset word list is explicitly "not triggers")
and prefers `er_sde`/`beta` at cfg 3–6; **FemaledVaginus v1.3b** states strength 0.7–1.0 and its author's
envelope is `er_sde` / `beta` / cfg 3.0 / 20 steps.

---

## 3. Accelerators — measured, and deliberately **not** catalogued

The single biggest thing that changed since October is that three real few-step accelerators exist. None of
them can be a catalogue row in this app, and the reason is architectural, not preference.

| Accelerator | File | Steps | CFG | Schedule requirement | Blocker here |
|---|---|---|---|---|---|
| LightX2V Lightning | `pytorch_lora_weights.safetensors` | 4 (`sigmas [1, .75, .5, .25]`) | 1.0 ("CFG is disabled") | `FlowMatchEuler` + dynamic exponential shift (`base_shift 0.5`, `max_shift 0.9`) | Diffusers-only path; no ComfyUI nodes or workflow in the repo; F32 factors; strength **unstated**; no licence on the card. |
| Viggle Turbo v0.3 | `Qwen-Image-2.1-viggle-turbo-v0.3-6step-lora-r128.safetensors` | 6 (`sigmas [1, .9375, .875, .75, .5, .25]`) | 1.0 | ships a **"Viggle Turbo Sigmas"** custom node, used *instead of* a KSampler scheduler; stock loaders drop ~30 % of the update on bf16 | Needs `custom_nodes/` + an unmerged LoRA node; explicit "no negative prompt"; non-commercial licence. |
| Official Turbo LoRA (Kijai) | `qwen_image_2.1_turbo_lora_avg_rank_178_bf16.safetensors` | 8 | 1 | schedule is **baked into the adapter** — setting `num_inference_steps` alone does not override it | Loader advice is index-level (`MEDIUM`); needs the fixed sigma grid, not a KSampler scheduler name. |

**The blocker, stated once:** in this app an **envelope is a property of the model row**, not of a selected
LoRA. Cataloguing an accelerator would apply it under the model's 25–35 step, cfg 3–5 envelope — which
renders *badly*, not fast. All three also require cfg 1.0 with no negative prompt, which is precisely the
opposite guidance regime from the NSFW checkpoints above (cfg 3, negative live).

**The supported speed path is a Turbo checkpoint row, not a Turbo LoRA.** That is why §1 lists the official
Turbo checkpoint, and §4.1 explains why even that is blocked today.

---

## 4. Other helpful things — found, verified, not wired (with the exact blocker)

### 4.1 Official Turbo checkpoint — blocked on the sigma schedule
The two Turbo ComfyUI templates sample **8 steps, cfg 1, euler, with the fixed `ManualSigmas` schedule that
ships with the distilled checkpoint** ("raise the step count only together with a different schedule"). The
app's Qwen-Image-2.1 graph builds a `KSampler` with a *named* scheduler (`simple`), so a Turbo checkpoint
would run on the wrong schedule. Wiring it needs either a `ManualSigmas` node (a new graph kind) or a
verified claim that `simple` at 8 steps is equivalent — nobody has checked the latter on this host.

### 4.2 ControlNet Union — the biggest missing capability
`qwen_image_2.1_fun_controlnet_union_int8_convrot.safetensors` (3.78 GB, goes in `models/model_patches/`) is
the Alibaba PAI Union ControlNet repacked. For this app it is the difference between *describing* a pose and
*imposing* one — directly relevant to the pose library and the two-person composition proofs that currently
need masks and composites. It needs a new graph path (`ControlNetApplyAdvanced` between the conditioning node
and the sampler, plus a control image), so it is a feature, not data.

### 4.3 Prompt rewriters (PE-T2I / PE-I2I)
The official pair are **Qwen3.5-VL 9B** fine-tunes that take a short request in any language and return a
detailed English prompt plus a recommended aspect ratio; ComfyUI loads them through `TextGenerate` +
a second `CLIPLoader` (`qwen3.5_9b_qwen_image_2.1_pe_t2i.int8_convrot.safetensors`, 9.47 GB). Pocket builds
(2B / 0.8B GGUF) exist for cheap local use. This app compiles prompts with its own LLM compiler and
deliberately does **no** runtime prompt enhancement, so this is a *candidate replacement for the compiler
model*, not an addition — worth an A/B before any code changes.

### 4.4 Text-encoder variants (a 16 GB lever)
The app pairs Noct Q with a heretic TE (`qwen3vl_8b_fp8_heretic.safetensors`). The same family now also
ships **int8 ConvRot** (`qwen3vl_8b_int8_convrot_heretic.safetensors`, 9.35 GB), **NVFP4** (6.31 GB),
**W4A8** (6.31 GB) and the **DHQ** quant family tuned against what this DiT actually reads. All load with
stock `CLIPLoader` type `qwen_image`. Note the Noct cards specify the *stock* encoder — the heretic swap is
this repo's deliberate deviation, and the ablation data explains why it is worth keeping: stock TE refused
100/100 adult prompts vs **5/100** for the heretic family (KL divergence 0.0220).

### 4.5 VAE and alpha
The stock `qwen_image_2.1_vae_bf16.safetensors` decodes **four** channels, so any 3-channel node downstream
needs `SplitImageWithAlpha`. The app's `texture_fix_vae_for_qwen_image_2.1_bf16.safetensors` exists because
the stock VAE has a checkerboard artefact and fp16 NaNs (rFID 3.38 → 2.07). Neither is new; both are recorded
here because the two new checkpoints were registered card-faithfully with the **stock** VAE and switching
them to the texture-fix VAE is a one-field edit worth A/B-ing.

### 4.6 Not usable from this graph at all
- **VNCCS PoseStudio** (`VNCCS_QI2_PoseStudioV3.safetensors`) — the only exact-pose mechanism on 2.1 (a
  136-pose library of textureless 3D mannequins feeding a dual-image edit). Needs `ComfyUI_VNCCS_Utils` +
  a pose library, and the repo ships four weight versions with **no README**; the validated recipe used
  V1.1, not V3.
- **Cupra AI All-in-One** (`qw21_omni_v1.safetensors`) — a **LoKr**, not a LoRA: needs a LoKr-capable loader.
  Also a multi-base page (Qwen 2.1 *and* MOSS Image) — always pick the version, never the page.
- **GGUF DiT / TE** — a GGUF *text encoder* needs `ComfyUI-GGUF` **plus** the Qwen3-VL TE node and the
  `mmproj` file beside it, and the vision tower is matched **by name** (do not rename `mmproj-*`).

---

## 5. Traps worth carrying into any future work

1. **Tensor layouts differ between builds of the same model.** ChatR Omni ships 265-tensor ComfyUI
   safetensors (fused `img_mlp.gate_up`) and 297-tensor GGUF/BF16 (separate `gate_layer`/`proj`); a loader
   that does not support the chosen layout fails or loads wrong.
2. **ComfyUI floor is per-family, not global.** Noct states 0.37+; the heretic TE states 0.36+ for
   `QwenImage21`; ChatR verified the BF16 path on 0.39.0. Serialized workflows carry frontend 1.53.6.
3. **`nsfwLevel` on a model page is a classifier score on a gallery image**, not a statement about the
   adapter — it makes clothed turnaround tools look like act LoRAs and hides genuine body-shape tools.
4. **Civitai multi-base pages** (`-qwen21-krea2-klein-9b` style slugs) carry several architectures: the page
   is not the model, the *version* is.
5. **Do not stack two "detail" LoRAs.** NaturalSkinDetail (adds skin truth) and Restore (removes overcooked
   detail) are opposed; several authors also warn against stacking a detailer with a consistency/identity
   LoRA.
6. **Licences are non-commercial almost everywhere.** Every Qwen-derived checkpoint carries the Qwen Research
   License (non-commercial). Several LoRAs grant *no* image rights at all
   (`qwen21_nsfw_edit_v1`, `angles_qwen_edit`). Aisha v5.1 is the lone row found with Civitai commercial
   permissions.

---

## 6. What to actually do next, in order

1. Download the two new checkpoints (7.26 GB each) + their stock TE/VAE, then
   `dotnet run --project DreamGenClone.DbQuery -- qwen21-uncensored-configure`.
2. Render one cell per model on the existing **qwen-21 explicit-anatomy** suite, then flip `Qualified` and
   record `ProofId` for each. That render is the qualification; nothing else is.
3. A/B **Omni vs Noct Q V4** on the anatomy axis at the same seed. The cards predict the opposite outcomes
   (Omni: adherence ++, anatomy −−; Noct Q V4: explicit-scene adherence 12 % → 38 % over V3), and the app's
   existing measurements live in `specs/image-generator-tests/qwen-21-explicit-anatomy/`.
4. Run the **strength sweep that has never been run** (0.4 / 0.5 / 0.7 / 1.0) on TheseAlpacas V2 and
   FemaledVaginus v1.3 — every recorded LoRA defect so far is consistent with over-driving at 1.0.
5. Only then consider ControlNet Union (§4.2), which is the one item here that would change *what the app can
   ask for* rather than how well it finishes.

---

## Sources

- [Comfy-Org/Qwen-Image-2.1](https://huggingface.co/Comfy-Org/Qwen-Image-2.1) · [docs.comfy.org 2.1 tutorial](https://docs.comfy.org/tutorials/image/qwen/qwen-image-2-1)
- [Noctaluna/Noct-Q-Anime-Uncensored-Qwen-Image-2.1](https://huggingface.co/Noctaluna/Noct-Q-Anime-Uncensored-Qwen-Image-2.1) · Civitai model 2967534 · [Noct Q Uncensored](https://huggingface.co/Noctaluna/Noct-Q-Uncensored-Qwen-Image-2.1) / Civitai 2958896
- [chatrlabs/Qwen-Image-2.1-Uncensored-Omni-Quantized](https://huggingface.co/chatrlabs/Qwen-Image-2.1-Uncensored-Omni-Quantized) · [v0.1 LoRA](https://huggingface.co/chatrlabs/Qwen-Image-2.1-Uncensored-Omni-LoRA-v0.1) · [release note, 2026-11-06](https://investor.wedbush.com/wedbush/article/marketersmedia-2026-11-6-chatr-labs-releases-its-most-capable-unrestricted-qwen-image-21-model-trained-on-one-million-images)
- [lightx2v/Qwen-Image-2.1-Lightning](https://huggingface.co/lightx2v/Qwen-Image-2.1-Lightning) · [Viggle/Qwen-Image-2.1-viggle-turbo](https://huggingface.co/Viggle/Qwen-Image-2.1-viggle-turbo)
- [AtomicChat abliteration measurement](https://huggingface.co/AtomicChat/Qwen-Image-2.1-Turbo-Uncensored-GGUF) · [pottokao heretic TE](https://huggingface.co/pottokao/Qwen-Image-2.1-Text-Encoder-Heretic-GGUF) · [madebyollin texture-fix VAE](https://huggingface.co/madebyollin/texture-fix-vae-for-qwen-image-2.1)
- [ausboss restore LoRA](https://huggingface.co/ausboss/Qwen-Image-2.1-Restore-LoRA) · [MIUProject VNCCS PoseStudio](https://huggingface.co/MIUProject/VNCCS_PoseStudio_QI2.1) · [awesome-qwen-image index](https://github.com/wildminder/awesome-qwen-image)
- Civitai rows: 3041676 (NaturalSkinDetail) · 2970214 (AnyAngle) · 3000994 (Angles Sheet) · 3040903 (NSFW edit) · 3045092 (Cupra LoKr) · 2958918 (TheseAlpacas) · 2986844 (FemaledVaginus)
