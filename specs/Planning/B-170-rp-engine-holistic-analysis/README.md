# B-170 Drama engine — planning folder

**Entry point: [`HOLISTIC-STATE-2026-11-29.md`](HOLISTIC-STATE-2026-11-29.md).** Read it first. If a newer
`HOLISTIC-STATE-*.md` exists, read the newest — the dated page is a snapshot and is superseded, not appended to.

## The rule

| job | read first | authority |
|---|---|---|
| Orientation | the holistic page §1–§3 | — |
| Diagnose an issue | the page (find the id) → the item's section in `DRAMA-BACKLOG.md` | the item's evidence (session id, test, file) |
| Analyse prose | the page (what is known) → the session | the **session journal/render** |
| Implement an item | the item's handoff / section → the code | the spec |
| Report | — | cite the session id / test / file — **never the page** |

The page is an index: not evidence, not a specification. When anything lands, update the item **and** the page in the
same pass.

## The documents

| document | what it is |
|---|---|
| `HOLISTIC-STATE-2026-11-29.md` | **entry point** — state, in-flight work, organised backlog, document map, per-session validation checklist, plan |
| `ENCOUNTER-ENGINE-REFERENCE.md` | **the safe-change reference for the encounter engine** — start/identity, scene kinds, effective act budget, ladder, finish, resolve, return, watcher return, channels, commit order, extension seams, recovery map |
| `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` | **the gathered selection spec (2026-12-29)** — how an encounter act is chosen: the full `TrySelect` pass order with every exclusion reason, the salience and agent-utility formulas with every multiplier, the eligibility gate family, the cooldown data model and authored values, the `EngineSettings.director` knobs, the manager's pick vs. the report, and the document/code contradictions found while gathering |
| `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` | **proposed D-527 (second-pass red-teamed 2026-12-21) — concise architecture core (NOT implementation-ready)** — claim-to-evidence audit, live repros A–G (`ISSUES.md` `I-527-A..H` + `I-39..I-54`), single-owner map, re-ordered Phases 0–8, Data-Needed Register, and **operator-ruled DQ-1..DQ-13 + D-209 answer key**; links the 8 specialist handoffs |
| `d527-handoffs/` | **8 focused D-527 specialist handoffs** (`01` Identity/Frame/132-Cell Policy, `02` Dynamic Binding & Repros A/C, `03` Exposure/Shared-Zone Cover & Repro B, `04` Separated Advance/Join/Consent, `05` Shared Lifecycle/Finish/Post-Encounter, `06` 9-Pass Commit/Replay/190-Hit No-Fallback Audit, `07` Content/Editors/Operator-Row Migration/Headless Parity, `08` Prompts/Memory/Speech/9-Primitive Proof Matrix) |
| `D527-NEON-SECOND-PASS-HANDOFF.md` | **remote architect's next assignment (summary)** — points to the complete review brief and evidence package |
| `D527-NEON-COMPLETE-HANDOFF.md` | **complete second-pass instructions** — red-team claims, reproductions, coverage, encounter keying, consent, config/evidence discipline, and implementation constraints; read with `evidence-d527/README.md` |
| `d527-handoffs/00-IMPLEMENTATION-ENTRY-GATE.md` | **review-2 delta and entry gate** — the corrections and proof tasks required before D-527 is implementation-ready; does not authorize runtime code |
| `evidence-d527/` | **24 KB Git-transport evidence package** — pack/operator/catalog inventory, group facts, cast-only session projections, checksum manifest, and allowlisted generator SQL; no DB/prompts/model payloads |
| `ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md` | **draft 2026-12-21** — the Setting/Exposure/Company/Time/Origin proposal feeding D-527; no runtime implementation; supersedes the pair-only assumptions when read with the D-527 plan |
| `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` | **proposed D-379** — the encounter frame and authored budget policy: situation/intent/privacy/opportunity/state/continuity/start-rung; corrects D-227's Brief 2 → 8 override; its pair-only frame assumption is superseded by D-527 when approved |
| `NIGHT-INVARIANTS.md` | the six ordered invariants of the wanted night, with the production owner, targeted tests, and proof state |
| `DRAMA-BACKLOG.md` | the item ledger (D-001 … D-139): every item has a section, evidence and a status |
| `NEEDS-A-NIGHT-MATRIX.md` | the 16 items that can only be proven by a night (setup / observe / pass) |
| `D122-ACT-CHAIN-HANDOFF.md` | the act-chain implementation brief (ceiling, register, rung, ladder) |
| `D123-ACTS-HANDOFF.md` | the act-detail / bodies brief (mechanics, `BODIES IN THIS SCENE`, stop point) |
| `docs/drama-code-analysis/findings/F-003-preset-rendering.md` | the husband preset / noticing / stance analysis |
| `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` | the wife-only state asymmetry |
| `VERIFICATION-LOG.md` | every verification, searchable by item |
| `SESSION-45bbdd2b-PASS6.md`, `SESSION-a0be8977-PASS4.md` | beat-by-beat prose analyses of two nights |
| `THEME-MODEL.md`, `OM-FAMILY-DESIGN.md`, `TIME-SYSTEM-DESIGN.md`, `D064-AFFECT-EROSION-HANDOFF.md`, `D063-*` | design references |
| `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` | **drift direction + act precedence landed (D-293/D-294); Q3 frustration landed (D-297); deferred appointment + skip landed (D-298); refused approach holds (D-299); approach-over is a selection law (D-300); the skip's anticipation landed (D-301); the `time-jump` fact landed (D-309, pack 1.9.104)** — session `6dfc7865` drift/circulation: the direction bug, the one-selection miss, the deferred appointment that never ends the scene, the refused approach that used to roll on, the options and the open questions |
| `CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md` | **discussion only** — session `6dfc7865` steps 10-13: the prose continuity break, the missing render continuity check, the near-catch after the find, and the discovery chain that narrates an affair the state does not contain; the design options (the `Continuity` class, the act-grounded discovery tiers) and the open questions |
| `ISSUES.md`, `REMEDIATION-PLAN.md`, `CHECKPOINT-REPORT-*`, `SESSION-HANDOFF.md` | **superseded** — history and evidence only |

## Harnesses and agents

- `AGENTS.md` at the repository root carries the same rule and is read by coding agents automatically.
- The repository's non-negotiable rules are in `.github/copilot-instructions.md`.
- When launching a subagent or harness that does not load `AGENTS.md`, **put the entry point path in its prompt**.
