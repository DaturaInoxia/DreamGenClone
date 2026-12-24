# Leg 1 — Narrative Engine

**State:** active build. **Authority:** the B-170 folder, not this digest.

## What this leg is

The RP/Drama engine that produces the authoritative narrative text every other leg consumes (beats, moments,
encounters, dialogue, state).

## Starting-point docs (scattered → gathered)

| Doc | Role | State |
|---|---|---|
| `../B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md` | mandatory entry point for all Drama work | living index |
| `../B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md` | the north star (genre, encounter-as-goal, manager's pick as law) | binding |
| `../B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` | accepted 2026-11-03 — Drama Engine next to legacy, cutover, purge | binding |
| `../B-170-rp-engine-holistic-analysis/EXECUTION-PLAN.md` + `SLICE-S0/S1/S2.md` + `TASKS-S0/S1/S2.md` | slice plan (S0 → S1 → G1 → S2) | living |
| `../B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md` | canonical safe-change reference for the encounter subsystem | reference |
| `../B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` | all-cast parity/variety program (phases A–G) | living |
| `../B-193-character-relationship-genesis-model/DESIGN-SPEC.md` | genesis model — ACCEPTED 2026-11-03 (O-19) | binding |
| `../B-173-continuous-world-clock-research/` (README + DESIGN-SPEC) | turn redefinition under a continuous clock | `designed`; gate: no code until plan + confirmation |
| `../B-174-character-actor-model-research/` | character actor model | `designed` |
| `../B-175-milestone-achievement-evaluation/` | milestone evaluation model | `designed` |
| `../B-198-voyeur-watch-arc/` | the secret-voyeur watch arc | `planned, not started` |
| `../B-170-rp-engine-holistic-analysis/DOC-STATE-LEDGER-2026-12-22.md` | **code-verified per-doc state of all 162 B-170 docs** | verdict source |

## Current state (evidence)

- The Drama Engine is implemented far enough to run nights; the doc-state ledger (code-verified 2026-12-22)
  shows the bulk of design docs landed, with a defined open set (§1b) and acceptance-owed items (§6).
- Legacy RP pipeline is **frozen** (operator decision O-6): bug fixes only; new work goes to `.../RolePlay/Drama/`.

## Gaps / next actions

1. D-527 decisions DQ-1..DQ-13 must be ruled in `DECISIONS.md` before Phase 0B/0C runtime code
   (re-stamp lines 1857–1901 of HOLISTIC-STATE; verified no runtime code exists today).
2. Acceptance debt: ~40 items D-382→D-525 are "source + targeted tests landed; night/app acceptance owed";
   D-379 needs one fresh non-harness night.
3. B-173 (continuous clock) is the gate for W1/W2 — its spec must be ruled before image/AVN legs lock
   turn/moments semantics.