# DreamGenClone — Master Program Roadmap

**State:** active coordination spine. **Created:** 2026-12-22.
**Supersedes as spine:** `specs/Planning/multimodal-production-program-roadmap.md` (2026-09-05) — that document's
authority over the visual layer was already handed to B-111; this roadmap now also owns cross-leg sequencing.
The old document remains in place as history (it still describes the B-100 ↔ B-101 relationship).

## The end goal

**An AVN-style production pipeline: a roleplay session becomes a publishable audiovisual narrative** —
narrative engine → consistent images → speech/audio → video → presentation/playback (Visual Novel player or
exported AVN). AVN scope (in-app playback per B-101 vs. exported video) is an **open operator decision** (D-RM-1
below); nothing in this roadmap assumes either.

## Governance rules

1. **This folder is the spine, not the source.** Each leg's authority documents stay where they are; the leg
   digests here point at them. Where a digest and an authority doc disagree, **the authority doc wins** until
   reconciled forward.
2. **The old multimodal roadmap's handover stands:** B-111 controls the visual/image layer; this roadmap
   controls sequencing and ownership across legs.
3. **RP narrative work is governed by B-170** (`B-170-rp-engine-holistic-analysis/`) — its own doc-state ledger
   (`DOC-STATE-LEDGER-2026-12-22.md`) and the Drama Engine rules (AGENTS.md) apply; this roadmap does not
   restate them.
4. **No guessing, no fallbacks** (repo-wide rules) — every status line below carries its evidence pointer.

## The legs

| # | Leg | Digest | Authority today | State (2026-12-22) |
|---|---|---|---|---|
| 1 | Narrative engine | [01-NARRATIVE/DIGEST.md](01-NARRATIVE/DIGEST.md) | B-170 Drama Engine + B-173/B-174/B-175 research | **Active build** — Drama Engine V2 under construction; legacy pipeline frozen |
| 2 | Image | [02-IMAGE/DIGEST.md](02-IMAGE/DIGEST.md) | B-111 (visual layer) + B-032 + image-program folders | **Active, needs ruling sweep** — many mixed/D folders (see Planning bucket ledger) |
| 3 | Audio & speech | [03-AUDIO/DIGEST.md](03-AUDIO/DIGEST.md) | B-100 audio-video path plans; no epic yet | **Thinnest leg** — design-only; needs its own epic |
| 4 | Video | [04-VIDEO/DIGEST.md](04-VIDEO/DIGEST.md) | B-113 / B-150 / B-152 / B-155 / B-156 | **Designed/scoped, none implemented** |
| 5 | AVN presentation | [05-AVN-PRESENTATION/DIGEST.md](05-AVN-PRESENTATION/DIGEST.md) | B-101 story-presentation-timeline | **Designed** — no implementation exists |

## Epics (added 2027-01-02, D-632)

| Epic | Delivers | Status |
|---|---|---|
| [E01 Production data foundation](EPICS/E01-production-data-foundation/EPIC.md) | The data every media leg needs, proven on images | draft, awaiting rulings |
| E02–E05 | Image, audio, video, AVN (listed in E01) | not started |

Where new documents go and how work is tracked: [CONVENTIONS.md](CONVENTIONS.md). Work items live in `EPICS/`,
`FEATURES/`, `BUGS/` and `RESEARCH/`; templates in `TEMPLATES/`.

## Folder structure (reorganized 2026-12-23)

Each leg owns a folder; within it, documents or subfolders appear **depending on the depth of material** —
a leg only grows the folders it needs:

```
ROADMAP/
  README.md                      ← this spine
  REQUIREMENTS-PLATFORM.md       ← cross-cutting (REQ-X1), stays at root
  01-NARRATIVE/
    DIGEST.md                    ← leg digest (what exists, state, gaps)
    REQUIREMENTS.md              ← operator goals (the authority for the leg)
    RESEARCH/                    ← research docs (cheating-reasons.md lives here)
    PLANS/                       ← (create when a leg has a plan)
    SPECS/  DESIGN/              ← (create when a leg has specs/design docs)
  02-IMAGE/  DIGEST.md, REQUIREMENTS.md
  03-AUDIO/  DIGEST.md, REQUIREMENTS.md
  04-VIDEO/  DIGEST.md, REQUIREMENTS.md
  05-AVN-PRESENTATION/  DIGEST.md, REQUIREMENTS.md
```

Conventions: `DIGEST.md` = leg state digest; `REQUIREMENTS.md` = operator goals (immutable authority,
reference links only); `RESEARCH/` = research findings feeding requirements/design; `PLANS/`, `SPECS/`,
`DESIGN/` = created on demand as a leg deepens. Cross-leg material stays at the roadmap root.

## Cross-leg sequencing (proposed — operator confirms)

1. **Narrative first (leg 1).** Every other leg consumes narrative output: images key off beats/moments,
   AVN keying needs encounter/story semantics. The Drama Engine (B-170 slices S0→S1→G1→S2) is the gate.
2. **Image consolidation (leg 2).** Finish the D-folder ruling sweep so one visual-production owner is real;
   then B-111's remaining P0/P1 work continues as the image production authority.
3. **Audio epic (leg 3).** Nothing exists beyond a path-plans doc — needs a Design phase (new backlog item).
4. **Video (leg 4)** proceeds on its own scoping (B-152 decisions settled 2026-10-06); it can run parallel to
   leg 3 but not before leg 1 produces stable beat semantics for a second time (the B-111 handover happened
   because packages were sequenced before outcomes were known).
5. **AVN presentation (leg 5)** starts only when legs 1–4 have versioned, reviewable assets to select from —
   B-101's manifest/playback model presumes production records exist.

## Operator requirements (goals — the authority for each leg)

Requirements are recorded per leg as `<leg>/REQUIREMENTS.md`: the operator's goal statements, with existing
docs linked as reference material only.

- Leg 1 narrative: [01-NARRATIVE/REQUIREMENTS.md](01-NARRATIVE/REQUIREMENTS.md) (REQ-N1…N18, stated 2026-12-22/23;
  N16 carries its research: [01-NARRATIVE/RESEARCH/cheating-reasons.md](01-NARRATIVE/RESEARCH/cheating-reasons.md))
- Leg 2 image: [02-IMAGE/REQUIREMENTS.md](02-IMAGE/REQUIREMENTS.md) (REQ-I1…I2, stated 2026-12-22)
- Leg 3 audio: [03-AUDIO/REQUIREMENTS.md](03-AUDIO/REQUIREMENTS.md) (REQ-A1, stated 2026-12-22)
- Leg 4 video: [04-VIDEO/REQUIREMENTS.md](04-VIDEO/REQUIREMENTS.md) (REQ-V1, stated 2026-12-22)
- Leg 5 AVN: [05-AVN-PRESENTATION/REQUIREMENTS.md](05-AVN-PRESENTATION/REQUIREMENTS.md) (REQ-P1, stated 2026-12-22)

Cross-cutting requirements (apply to all legs):
- Platform & tooling: [REQUIREMENTS-PLATFORM.md](REQUIREMENTS-PLATFORM.md) (REQ-X1 — pluggable/swappable
  components; tools WILL change; Qwen Image 2.1 / MiniMax H3 are current targets, not fixed slots)

All five legs plus cross-cutting have operator requirements recorded (2026-12-22/23): **REQ-N1…N18,
REQ-I1…I2, REQ-A1, REQ-V1, REQ-P1, REQ-X1** — 24 requirements total.

## Open decisions (operator)

| ID | Decision | Blocks |
|---|---|---|
| D-RM-1 | AVN scope: in-app Visual Novel player (B-101) vs. exported AVN video vs. both | leg 5 design lock |
| D-RM-2 | Bucket-D ruling sweep for image folders (Planning ledger §2 ⚠ rows) | leg 2 sequencing |
| D-RM-3 | Audio leg: create a new backlog epic (next free B-number) or fold into B-100 | leg 3 start |
| D-RM-4 | Confirm the proposed cross-leg ordering above | this roadmap's status line |

## Evidence index

- B-170 doc states: `../B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md`
- Planning folder buckets + move record: `../DOC-BUCKET-CLASSIFICATION-2026-12-22.md`
- specs/ tree buckets + move record: `../../DOC-SPECS-BUCKETS-2026-12-22.md`
- Old spine (history): `../multimodal-production-program-roadmap.md`