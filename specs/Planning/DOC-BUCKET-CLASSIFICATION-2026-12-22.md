# Planning Bucket Classification — specs/Planning (2026-12-22)

Classifies every folder and root-level `.md` under `specs/Planning` into four buckets, for a future move pass.
**No files were moved** — this ledger is the plan for the move.

**Evidence convention:** `[doc]` = the folder's own status/state header line (quoted); `[backlog]` = the
`specs/Planning/backlog.md` state column; `[code]` = verified against implementation code (this day or the
B-170 ledger verification passes). Contradictions between `[backlog]` and `[doc]` are flagged ⚠ — the backlog
table has known gaps (B-090…B-111 rows missing; B-032/B-100 rows stale).

## Buckets

| Bucket | Meaning | Disposition |
|---|---|---|
| **A — DONE / HISTORY** | implemented/shipped and closed; nothing open owed | archive candidate (`specs/Planning/Archive/<folder>`) |
| **B — DESIGNED / PLANNED** | designed, planned, proposed, debugging, or awaiting go-ahead | KEEP active |
| **C — ARCHITECTURE / CURRENT-STATE REF** | describes how the system works *now*, not a work order | KEEP as reference (do not archive — it is the code's documentation) |
| **D — MIXED / REVIEW** | partly done + partly open, or contradictory state | KEEP but needs a ruling per item |

---

## 1. B-170 — rp-engine-holistic-analysis (162 md)

**Defer entirely to the existing verified ledger:** `B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md`
(code-verified 2026-12-22, incl. the §1a code-existence audit and the d527 verification). Its §1a IMPLEMENTED/LANDED
rows are the per-doc archive candidates inside B-170; §1b/§2/§3/§4 rows are keep (open/planned/reference).
**Do not re-classify B-170 per file — the ledger already did it.**

## 2. Image-generation planning folders

| Folder | Bucket | Evidence |
|---|---|---|
| B-032-scene-image-generator | **D** | [doc] "Architecture and implementation plan complete; Phase 1B is next" (handoff, 2026-08-24) but phases shipped Sep–Oct 2026; [backlog] says `new` ⚠ — stale row. `production-architecture.md` + `provider-evidence-matrix.md` are **C** (current-state); the `phase-*` trees are mostly historical work records. Needs a ruling sweep before archiving phase dirs. |
| B-100-progressive-scene-beat-pipeline | **D** | [doc] mixed: "T003 remains open", "Design approved 2026-08-31; implementation not started" on one file; T153-legacy-removal-audit implies shipped work. Not in backlog table ⚠. |
| B-101-serverless-migration | **B** | [doc] `debugging` (active implementation and qualification). ⚠ header says "B-102" — folder/name mismatch. |
| B-103-production-studio-composition-transparency | **B** | [doc] "design notes (backlog `new`)". |
| B-106-production-studio-staged-workflow | **B** | [doc] "designed — ready for implementation"; note "Group A implementation is complete" — verify before moving. |
| B-108-reference-bootstrap-studio | **B** | [doc] "Ready for implementation". Not in backlog table ⚠. |
| B-109-identity-conditioning-strategy-expansion | **B** | [doc] "Ready for implementation". |
| B-110-unified-image-edit-workbench | **B** | [doc] "Draft — awaiting go-ahead". |
| B-111-consistent-visual-production | **D** | [doc] mixed: "implemented — production-surface scope completed 2026-09-06" on one file, "awaiting go-ahead to implement P0" on another; `superseded-map.md` names superseded docs. |
| B-112-flux-local-5080-host | **A** | [doc] "infra done + app integration implemented"; [backlog] `implemented`. |
| B-116-local-img2img-reskin | **B** | [doc] `designed` (pending implementation). |
| B-117-pose-controlnet-render | **B** | [doc] `planned` (no code written). |
| B-118-pose-studio | **A** | **Superseded** — [doc] B-128 "Supersedes and absorbs B-118". Archive with a pointer to B-128. |
| B-119-multi-character-layout-workflow | **B** | [doc] `designed`. |
| B-120-asset-layout-extraction | **B** | [doc] `designed`. |
| B-121-character-identity-studio | **D** | [doc] "Implemented — Phases A–H complete; Phase I open"; README still says `planned` ⚠ internal contradiction. |
| B-122-body-complete-identity-and-lora-image-studio | **B** | [backlog] `debugging` — active. |
| B-124-reference-model-and-asset-manager-shell | **B** | [doc] `planned` (no code written) — stage 1 of the program map. |
| B-126-multi-character-scene-composition | **B** | [doc] "proposed design artifact — no code written". |
| B-127-character-identity-template-ownership | **D** | [doc] `planned`; "P0a part 1 DELIVERED 2026-09-22" — partial. |
| B-128-dwpose-studio | **B** | [doc] `planned`, high priority; absorbs B-118. |
| B-130-unified-image-step-composer | **A** | [backlog] `implemented`; the component is live (hard rule in copilot-instructions enforces it). Keep the spec as design record inside Archive. |
| B-133-edit-pass-presets | **D** | [doc] "Phase 1 (preset data) implemented; Phases 2–5 open"; [backlog] `implemented` ⚠. |
| B-135-image-playground | **B** | [backlog] `debugging`; [doc] "P3 native gates B135-017..020 remain" — active. `research/*-prompting.md` files are **C** (model prompting reference, mirrored in `.github/instructions/`). |
| B-137-krea2-local-generation | **D** | [doc] `designed` vs [backlog] `implemented` ⚠ contradiction. |
| B-139-360-location-reference | **B** | [doc] `designed`; "Half A approved … awaiting the go". |
| B-140-image-provenance-tags-search | **D** | [backlog] `implemented`; [doc] "Phases 1/4 partially implemented". |
| B-145-location-references | **A** | [doc] `implemented` — shipped 2026-10-03; [backlog] `implemented`. |
| B-147-edit-reference-parity | **A** | [backlog] `implemented`; doc is the operator-request record. |
| B-148-location-creation-from-moment | **B** | [backlog] `planned`; research/findings docs are inputs. |
| B-150-minimax-h3-local-investigation | **B** | [doc] `new` — investigation item; local proof complete, handoff awaiting scoping. |
| B-151-fun-camera-16gb-proof | **D** | [doc] "plan written 2026-10-04, awaiting a dedicated proof session" vs [backlog] `done` ⚠. |
| B-152-scene-video-composer | **B** | [doc] "scoping complete; decisions settled in the 2026-10-06 walkthrough" — research **C**, scoping **B**. |
| B-155-video-composition-drafts-and-library | **B** | [doc] `planned` — ready to implement, no code changed. |
| B-156-clip-continuation | **D** | [doc] `planned` (no code changed) vs [backlog] `implemented` ⚠. |
| B-157-image-composition-blocking | **A** | [doc] `implemented` (implemented 2026-10-11); [backlog] `implemented`. |
| B-162-subject-placement-and-scale-control | **B** | [doc] findings + integration plan; [backlog] `new`. |
| B-166-prompt-element-ownership-and-required-output | **B** | [doc] `designed`; decisions D5–D9 open. |
| B-167-scene-data-facts-and-prompt-compiler | **B** | [doc] plan.md partially implemented; `holistic-prompt-pipeline.md` "proposed 2026-10-25, supersedes plan.md" — active decision pending. |
| B-168-location-entity | **A** | [doc] `implemented` (code shipped, header synced 2026-10-31). Keep `data-model.md`/`spec.md` as design record. |
| B-169-spatial-view-resolver | **D**→**A+C** | [doc] `implemented` (2026-10-31) — archive the plan/tasks; **keep `implementation-notes.md` as C** (seams/evidence/deviations = current-state doc). |

## 3. RP-engine planning folders

| Folder | Bucket | Evidence |
|---|---|---|
| B-101-story-presentation-timeline | **B** | [doc] "State: Designed" — analysis only. |
| B-173-continuous-world-clock-research | **B** | [doc] `designed` (research complete; deliverable = DESIGN-SPEC.md); gate: no code until plan + confirmation. The DESIGN-SPEC is also **C** (it inventories the *current* turn machinery that must be remapped). |
| B-174-character-actor-model-research | **B** | [doc] `designed` (research item; deliverable = DESIGN-SPEC.md). |
| B-175-milestone-achievement-evaluation | **B** | [doc] `designed` (research spec; no code). |
| B-193-character-relationship-genesis-model | **C** | [doc] DESIGN-SPEC **ACCEPTED 2026-11-03** (O-19); "Binding for DATA-MODEL.md … and the S2 and S3 plans" — this is the architecture authority the Drama engine is measured against. KEEP, never archive. |
| B-197-character-poses-tab | **B** | [doc] `planned` (not yet authorized). |
| B-198-voyeur-watch-arc | **B** | [doc] "planned, not started". |
| wardrobe-character-links | **B** | [doc] "approved for S1 + S2 + P3 (operator, 2026-11-12). R2/R3 remain planned, NOT authorized." |

## 4. Misc folders

| Folder | Bucket | Evidence |
|---|---|---|
| B-113-scene-video-production | **B** | [doc] `designed` (2026-09-08), low priority. |
| Done/ (15 md) | **A** | Already the archive folder. ⚠ one stale row inside: `B-055-marker-validation-improvements.md` still says State `new` while `B-065` says `implemented (v1)` — fix states in a pass, don't move. |

## 5. Root-level files in specs/Planning

| File | Bucket | Evidence |
|---|---|---|
| backlog.md | **C** | the living backlog — never archive. |
| identity-lora-program-map.md | **C** | "Active coordination plan" (2026-09-11) — referenced by B-117/B-118/B-120/B-124 plans. |
| identity-and-reference-model.md | **C** | "Foundation analysis — read this before changing any identity/reference/LoRA plan." |
| studio-navigation-and-layout.md | **C** | "Active — governs every plan that targets a studio surface." |
| multimodal-production-program-roadmap.md | **D** | "Active coordination plan — **partially superseded**, see banner" — needs a ruling on what replaced it. |
| B-058 / B-059 / B-062 / B-071 / B-073 / B-075 / B-082 / B-087 | **B** | [doc] `planned`/`designed` rows. |
| B-034-wife-willingness-to-cheat.md | **A** | re-stamped 2026-12-23 after code review: Option A implemented (`WifeWillingnessCalculator.cs`), backlog `implemented`; spec folder already in Archive. Move candidate for the next move pass. |
| B-076-staged-directions-slot.md | **A** | [doc] `implemented`. |
| B-080 / B-081 / B-088 | **A** | [doc] `done` (bug fixes). |
| B-074 / B-077 / B-079 | **D** | [doc] "designed … pending confirmation/implementation" — confirm-then-file. |
| B-089-tempo-span-design.md | **D** | created 2026-08-18, no state line seen; the tempo/span design landed in the Drama engine ([journal] PacingBudget/TempoBounds payloads exist) — verify then archive. |
| B-128-qwen-image-2-1-app-integration.md | **D** | [doc] "implemented (engine/plumbing) — UI rework planned" — partial. |
| B-129-qwen-2-1-default-composer-editor.md | **B** | [doc] `designed` (strategy written) ⚠ number collision: two different "B-128"/"B-129" docs exist (folder B-128 = dwpose; this B-128 = Qwen). Flag for the backlog owner. |
| BUG-time-skip-state-race-condition.md, character-memory-pipeline-audit.md, continuation-prompt-updates-plan.md, handoff-architecture-review.md, handoff-identity-lora-coding.md, narrativefocus.md, Notes.md, rp-prompt-improvement-plan.md, scenario-phase-signal-explained.md, suggested-themes.md, WifeResistance.md, character-identity-ownership-and-linking.md | **D** | loose notes/handoffs from Jul–Sep 2026 with no state vocabulary; `scenario-phase-signal-explained.md` and `suggested-themes.md` read as **C** (current-state reference). Triage needed — several reference the deprecated legacy RP pipeline and may be archivable as history. |

## 6. Move-pass procedure (next step — NOT executed)

1. Create `specs/Planning/Archive/` (git-tracked).
2. Move **A** folders and files verbatim into `Archive/` (no renames — links stay resolvable via the folder name).
3. For **A**-with-**C**-exception folders (B-032, B-169), move only the historical phase/task docs; keep the named
   current-state files in place.
4. Superseded folders (B-118) move with a one-line `SUPERSEDED-BY.md` pointer at the old location only if links
   break; prefer leaving the folder as-is inside Archive.
5. **D** items stay put until each contradiction is ruled (each ⚠ above names the exact conflict to resolve).
6. Update `backlog.md` rows where ⚠ shows the table is stale (B-032 `new`, missing B-090…B-111 rows, B-128/129
   collision) — backlog edits are operator-visible, so confirm before doing them.

**Counts:** A (archive-ready): 9 folders + 4 root files. B (keep active): 27 folders + 9 root files.
C (keep as reference): 5 named files/folders + exceptions inside A/D folders. D (review): 14 folders + 14 root
files. B-170 delegated to its own verified ledger.

---

## 7. Move pass 1 — EXECUTED 2026-12-22

Moved into `specs/Planning/Archive/` (filesystem moves; git shows the renames; no commit made):

- Folders: B-112-flux-local-5080-host, B-118-pose-studio (superseded by B-128), B-130-unified-image-step-composer,
  B-145-location-references, B-147-edit-reference-parity, B-157-image-composition-blocking, B-168-location-entity.
- Root files: B-076-staged-directions-slot.md, B-080-otherman-solo-turns-bug.md,
  B-081-otherman-seduction-semantic-stats.md, B-088-interaction-retry-variant-fidelity.md.

**Deferred (bucket D with named C exceptions — not moved):** B-032 (keep `production-architecture.md`,
`provider-evidence-matrix.md`), B-169 (keep `implementation-notes.md`), B-135 (keep `research/*-prompting.md`).
The `Done/` folder was already an archive — left in place. All bucket-D items stay put until each ⚠ contradiction
is ruled.