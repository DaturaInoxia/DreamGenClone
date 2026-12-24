# Leg 4 — Video Production

**State:** designed/scoped **with a partial code presence** `[code]` verified 2026-12-22: `VideoStudio.razor`
(a Video Studio page exists) and `MiniMaxH3SceneVideoPromptCompiler.cs` + `Domain/RolePlay/SceneVideoCompilation.cs`
(the H3 compiler path landed). Whether these satisfy any epic's exit gate is unverified `[inference]` — no
doc found claiming a video epic done.

## Starting-point docs (scattered → gathered)

| Doc / folder | Role | State |
|---|---|---|
| `../B-113-scene-video-production/` (plan.md + poc-log.md) | Wan 2.2 uncensored I2V/FLF2V over rendered keyframes + local ComfyUI video | [doc] `designed` (2026-09-08), priority low |
| `../B-150-minimax-h3-local-investigation/` (README + RESEARCH + INTEGRATION-HANDOFF) | local MiniMax H3 video: 16GB research + integration handoff | [doc] local proof complete (2026-10-06); handoff is scoping input, NOT a plan |
| `../B-152-scene-video-composer/` (COMPILER-RESEARCH + SCOPING) | H3 Ref2VA prompt compiler research + component scoping | [doc] research + scoping complete 2026-10-06; decisions settled in the 2026-10-06 walkthrough |
| `../B-155-video-composition-drafts-and-library/` | drafts + composition library | [doc] `planned` — ready to implement, no code changed |
| `../B-156-clip-continuation/` | clip-to-clip continuation | [doc] `planned`; backlog row says `implemented` ⚠ contradiction (Planning ledger) |
| `specs/Archive/001-…` (B-113 video adjacency: `B-101-story-presentation-timeline` analysis covers audiovisual inputs) | presentation-side view | see leg 5 |

## Current state (evidence)

- All five items are design/scoping artifacts; the sweep found no implemented video-production surface.
- The research base is unusually good for this leg (three completed research packages), but **no epic owns
  execution** end-to-end.

## Gaps / next actions

1. Resolve the B-156 doc-vs-backlog contradiction (⚠ in `../DOC-BUCKET-CLASSIFICATION-2026-12-22.md`).
2. Consolidate B-113/B-150/B-152 into one execution epic once D-RM-1 (AVN scope) is ruled — the three docs
   target different mechanisms (Wan I2V vs H3 Ref2VA) and the operator picked neither publicly in the sweep.
3. Video consumes leg-2 keyframes ("over rendered keyframes" — B-113) and leg-1 beat semantics; per README
   sequencing it may run parallel to audio but not ahead of narrative stabilization.