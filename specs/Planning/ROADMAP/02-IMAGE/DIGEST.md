# Leg 2 — Image Production

**State:** active, needs a ruling sweep. **Authority:** B-111 (visual layer, per the 2026-09-05 handover
recorded in `../multimodal-production-program-roadmap.md`) + the live image-program folders.

## Starting-point docs (scattered → gathered)

| Doc / folder | Role | State |
|---|---|---|
| `../B-111-consistent-visual-production/` | owns image generation / editing / consistency / provider execution | mixed — one file "implemented — production-surface scope completed 2026-09-06", another "awaiting go-ahead to implement P0" |
| `../B-032-scene-image-generator/` | the scene-image pipeline (phases 0–4, shipped Sep–Oct 2026) | `production-architecture.md` = current-state reference; phase trees = historical; backlog row stale (`new`) ⚠ |
| Image-program folders (bucket B): B-116, B-117, B-119, B-120, B-124, B-126, B-128 (dwpose), B-139, B-148, B-162, B-166, B-167 | designed/planned capability additions (pose, layout, location, ownership) | `planned`/`designed` per `../DOC-BUCKET-CLASSIFICATION-2026-12-22.md` |
| Mixed/D: B-100, B-106, B-108, B-109, B-110, B-121, B-122, B-127, B-133, B-135, B-137, B-140 | partial implementation or doc/backlog contradictions ⚠ | see ledger §2 |
| `../../image-generator-tests/` | proof/evidence corpus (KEEP — referenced by `.github/instructions`) | reference |
| `../B-032-scene-image-generator/phase-0-architecture-and-evidence/…research.md` family | provider research (Pony, SDXL, Qwen, Flux…) | historical evidence |

## Current state (evidence)

- The image surface is consolidated in code: one composer (`ImageStepComposer`), one metadata rail, one
  generation-details record — hard rules in `.github/copilot-instructions.md`.
- Shipped-and-archived suites: B-130 (unified step composer), B-145, B-147, B-157, B-168 (Planning ledger,
  moved 2026-12-22), plus `specs/Archive/004-model-manager` era work.

## Gaps / next actions

1. **D-RM-2:** rule the ⚠ contradictions (B-032 backlog row, B-111 P0 vs implemented, B-121 self-contradiction,
   B-137/B-156 doc-vs-backlog) — each names the exact conflict in `../DOC-BUCKET-CLASSIFICATION-2026-12-22.md`.
2. Reconcile B-032's stale phase trees: promote `production-architecture.md` as the current authority, archive
   phase docs after the ruling.
3. Decide the program-map stages (identity→body→LoRA) that are still open: B-122 (`debugging`), B-124 (stage 1,
   `planned`), B-128 (absorbs B-118).