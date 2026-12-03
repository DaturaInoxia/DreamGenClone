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
| `DRAMA-BACKLOG.md` | the item ledger (D-001 … D-139): every item has a section, evidence and a status |
| `NEEDS-A-NIGHT-MATRIX.md` | the 16 items that can only be proven by a night (setup / observe / pass) |
| `D122-ACT-CHAIN-HANDOFF.md` | the act-chain implementation brief (ceiling, register, rung, ladder) |
| `D123-ACTS-HANDOFF.md` | the act-detail / bodies brief (mechanics, `BODIES IN THIS SCENE`, stop point) |
| `docs/drama-code-analysis/findings/F-003-preset-rendering.md` | the husband preset / noticing / stance analysis |
| `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` | the wife-only state asymmetry |
| `VERIFICATION-LOG.md` | every verification, searchable by item |
| `SESSION-45bbdd2b-PASS6.md`, `SESSION-a0be8977-PASS4.md` | beat-by-beat prose analyses of two nights |
| `THEME-MODEL.md`, `OM-FAMILY-DESIGN.md`, `TIME-SYSTEM-DESIGN.md`, `D064-AFFECT-EROSION-HANDOFF.md`, `D063-*` | design references |
| `ISSUES.md`, `REMEDIATION-PLAN.md`, `CHECKPOINT-REPORT-*`, `SESSION-HANDOFF.md` | **superseded** — history and evidence only |

## Harnesses and agents

- `AGENTS.md` at the repository root carries the same rule and is read by coding agents automatically.
- The repository's non-negotiable rules are in `.github/copilot-instructions.md`.
- When launching a subagent or harness that does not load `AGENTS.md`, **put the entry point path in its prompt**.
