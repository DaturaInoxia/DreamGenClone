# Leg 5 — AVN Presentation & Playback (the end goal)

**State:** designed; no implementation exists. **This leg IS the end goal of the program.**

## Starting-point docs (scattered → gathered)

| Doc / folder | Role | State |
|---|---|---|
| `../B-101-story-presentation-timeline/` (README, analysis, spec, plan, tasks, data-model, contracts, ui-contract) | the full designed leg: select production records + approved assets, add presentation timing/transitions, publish an immutable manifest, play it **without model calls** | [doc] "State: Designed" [2026-08-27]; all 7 docs reference Visual-Novel/audio concepts |
| `../multimodal-production-program-roadmap.md` | two-product framing: multimodal production + story presentation; "Visual Novel Player" named; row: "No presentation domain, persistence, Storyboard Studio, publication compiler, playback manifest, or Visual Novel Player implementation exists" [doc 2026-09-05] | still true [inference: re-checked only by absence in the 2026-12-22 sweeps] |
| `../B-173-continuous-world-clock-research/DESIGN-SPEC.md` | turn/duration semantics the presentation timeline must key onto; §5 Q6 explicitly asks how the interrogation surface snapshots "the last completed turn" when a turn is a duration step | `designed` |

## Current state (evidence)

- B-101 is complete as a design (analysis → spec → plan → tasks → data-model → contracts) but was written in
  August 2026 against the **legacy** RP model; the continuous-clock research (B-173) and the Drama Engine
  (B-170 V2) post-date it and change the semantics it assumes [inference — B-101's docs name the legacy turn
  machinery].
- No presentation/playback code exists anywhere in the app projects (nothing named in the sweeps).

## Gaps / next actions

1. **D-RM-1 (blocks everything here):** AVN scope ruling — in-app Visual Novel player (B-101's model),
   exported AVN video (leg 4's output), or both.
2. Re-baseline B-101 against leg 1: after B-173's clock semantics are ruled and the Drama Engine's encounter/
   summary records stabilize, B-101's data-model and manifest design must be reconciled forward (its
  "immutable manifest" concept likely survives; its input keying likely does not).
3. Playback rule to preserve verbatim from the old roadmap: presentation "plays it without model calls" —
   generation and presentation stay separate products.