# Requirements — Leg 2: Image Production

**Source:** operator requirements, stated 2026-12-22. These are **goals the product must meet**, not
implementation tasks. The requirement text is the authority; linked files are **reference material only**.

---

## REQ-I1 — Hands-off beat image generation

The user should **not have to spend time generating images for beats**. The Production Studio will be fully
able to generate the images with **minimal user involvement** (the narrative engine's per-beat emission,
REQ-N15 in `../01-NARRATIVE/REQUIREMENTS.md`, feeds this leg; generation proceeds without the operator standing
over it).

Reference material:
- REQ-N15 (`../01-NARRATIVE/REQUIREMENTS.md`) — the emission side: engine produces the production data per beat;
  "fully automatic beat images" is stated there as part of the same goal.
- `../B-100-progressive-scene-beat-pipeline/` — designed compiled-request pipeline (analysis direction; the
  emission-direction change is flagged in REQ-N15).
- `[code]` the execution surface that exists: `ImageStepComposer` + `ImageStepBlueprintFactory` (the single
  image surface, hard rule in `.github/copilot-instructions.md`), Production Studio pages, and the
  scene-image job handlers.

Gap: no design found for **unattended batch image generation** (queue policy, failure handling, quota/cost
guards, where unaccepted renders land) — the job infrastructure exists but the unattended policy does not.

## REQ-I2 — Unlimited operator regeneration and editing

The user **may choose to generate as many images as they want and change the images as much as they want** —
no caps on regeneration or editing; every image remains operator-editable after generation.

Reference material:
- `[code]` the edit surface that exists: the edit workspace / `ImageStepComposer` pipeline, versioned attempt
  records in the Production Studio (the review deck and `ImageGenerationInputDetails` provenance record).
- `../B-111-consistent-visual-production/` — consistency/qualification designs that any regeneration must
  respect (identity/consistency gates are engine rules, per REQ-N13's alignment principle).
- `../DOC-BUCKET-CLASSIFICATION-2026-12-22.md` §2 — the scattered image-edit designs (B-110 edit workbench
  draft, B-133 edit-pass presets, B-147 edit parity — archived as shipped, B-157 composition blocking).

Gap: none structural — the surfaces exist; the requirement mainly forbids future designs that would impose
generation caps or lock images. Recorded so the no-caps rule is visible to every future design in this leg.

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| I1 | partial | job infra + emission requirement (N15) exist; unattended batch policy undesigned |
| I2 | strong | surfaces exist (composer, edit workspace, provenance); requirement is a constraint on future designs |