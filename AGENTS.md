# AGENTS.md — read this before working in this repository

These are the entry rules for any agent (or harness, or human) working on the **Drama RP engine**. They are
mandatory, and they are deliberately short. Domain rules (no git restore, no fallbacks for gate values, etc.) live in
`.github/copilot-instructions.md` and still apply.

## The mandatory first read

Before **any** Drama-engine work — analysis, diagnosis, implementation, a night, a report — read:

```
specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md
```

It is the single entry point: where the system stands, what is in flight (and therefore unproven), the organised
backlog, the document map, the per-session validation checklist, and the plan. If a newer `HOLISTIC-STATE-*.md`
exists, read the newest.

## Then follow the rule for the job

| job | read | authority |
|---|---|---|
| Orientation | the holistic page, §1–§3 | — |
| Diagnosing an issue | the page to find the id, then the item's section in `DRAMA-BACKLOG.md` | the item's evidence (session id, test, file) |
| Analysing prose | the page for what is already known, then the session | the **session journal/render** — a night can contradict the page, and the night wins |
| Implementing a work item | the item's handoff (`D122-ACT-CHAIN-HANDOFF.md`, `D123-ACTS-HANDOFF.md`, or the item section) and the code sites | the spec, not the page |
| Cast-parity or variety work (D-136*, F-003, D-137, OM wiring, the second other man, funnel audit, divergence tests) | the item's section, then `specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` — read its RULING LOG before anything, the tail of its SESSION LOG (§7) to resume where the last session stopped, and append your log entry in the same pass (not logged = not done) | the plan + the operator's ruling (agents propose options; the operator decides) |
| Reporting | — | cite the session id / test name / file line — **never the page** |

## What the page is not

- It is **not evidence**. It is an index. Never cite it as proof.
- It is **not a specification**. It carries no implementation detail.
- It is a **snapshot**. When anything lands or a night contradicts it, update the item **and** the page's §2/§4 in the
  same pass. An index that is not re-stamped becomes the next stale document — which is the problem it exists to solve.

## Working agreements for this area

- **No git restore / checkout -- / reset --hard / stash.** Forward-only edits.
- **No fallbacks or default values for gate/state inputs.** If a value is missing, fail loudly.
- **No guessing.** If a task leaves a decision undecided, stop and ask; never pick a value and call it done.
- **A defect closes only where observed.** Unit < orchestrator < a real night. "Tests pass" is not "fixed".
- **One night per claim.** When a night is the evidence, report the session id, the beats that mattered, and the
  observation verbatim.
- **Do not renumber backlog items.** New items take the next free number; the implementer and the verifier share the
  same file.
- **Not logged = not done.** When you stop work — finished, blocked, or interrupted mid-step — leave the trail the
  next session needs in the same pass: the item's status, the evidence (test / night id / file line), and the exact
  next action. For cast-parity/variety work that trail is the plan's §7 SESSION LOG; for any other Drama work it is
  the backlog item + the HOLISTIC-STATE re-stamp.

## Where the rest lives

| document | role |
|---|---|
| `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-BACKLOG.md` | the item ledger — evidence, sections, statuses |
| `specs/Planning/B-170-rp-engine-holistic-analysis/NEEDS-A-NIGHT-MATRIX.md` | the 16 items provable only by a night |
| `specs/Planning/B-170-rp-engine-holistic-analysis/D122-ACT-CHAIN-HANDOFF.md` | the act-chain brief |
| `specs/Planning/B-170-rp-engine-holistic-analysis/D123-ACTS-HANDOFF.md` | the act-detail/bodies brief |
| `docs/drama-code-analysis/findings/F-003-preset-rendering.md`, `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` | the two current analyses (husband preset/noticing; wife-only state) |
| `specs/Planning/B-170-rp-engine-holistic-analysis/VERIFICATION-LOG.md` | every verification, searchable by item |
| `specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` | the all-cast parity/variety program: goal, binding decision protocol, phases A–G, DECISION QUEUE, RULING LOG |
| `.github/copilot-instructions.md` | the repository's non-negotiable rules |
