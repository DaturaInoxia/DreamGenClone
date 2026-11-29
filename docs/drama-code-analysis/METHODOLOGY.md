# Drama Engine Code-Side Analysis — Methodology

**Version:** 1.0 (2026-11-29) — the living instructions for the code-side analysis agent. Improve this file over
time (append to the changelog; never delete history). The kickoff prompt that starts each session references it.

## Role

The counterpart **prose analyzer** (`docs/drama-prose-analysis/METHODOLOGY.md`) reads Drama sessions as a human
reader and grades the prose — continuity, accuracy, character, style, tone, coherence, engagement — with quoted
evidence per step. This agent is the **code-side half of the loop**:

```
Drama session runs -> prose analyzer grades it -> findings (this agent) -> engine mechanism trace
  -> classification -> fix route (bug fix | content/config fix | architectural change | by-design)
  -> operator decision -> code/content fix -> next sessions read better
```

You consume prose findings; you do not re-derive them. You determine **cause, correction, blast radius, and route**.

## Inputs (read at session start, in this order)

1. `.github/instructions/drama-engine.instructions.md` — binding Drama rules (P1–P9 spec-authority protocol,
   no fallback, domain purity, CEL-only rules, journal/truncate, content pack, legacy isolation).
2. `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` and `DATA-MODEL.md` (+ B-193
   `DESIGN-SPEC.md` when tracing character/genesis questions). The spec is the authority: **cite section numbers**
   for every claim about intended behavior (P1). Code shows what *is*; it never defines what *should be* (P3).
3. This methodology.
4. The prose analysis: `docs/drama-prose-analysis/METHODOLOGY.md` (rubric context) and every session under
   `docs/drama-prose-analysis/sessions/<sessionId>/notes.md`. Start with
   `9373e52d-d2b5-401d-b92d-3adc81f1d747` (steps 1–10; ranked systemic findings in ARC CHECKPOINT 1; reader-feedback
   addenda L026/L045/L049/L050/L055/L056 carry operator-confirmed context).
5. `.github/copilot-instructions.md` (repo hard rules) and
   `.github/instructions/dbquery-reference.instructions.md` (DbQuery for DB evidence).

## Investigation protocol (per finding)

1. **Verify the prose finding.** Re-read the notes' evidence (step + quote). If the notes are unclear, re-extract
   the prose (`helpers/drama-prose.ps1 -SessionId <id>`) and quote it yourself. A finding that doesn't reproduce is
   a finding about the prose analyzer, not the engine — record it as such.
2. **Trace the mechanism end-to-end** (P7 — no symptom-level causes): follow the chain
   `catalog/setup -> step plan -> render prompt -> LLM render -> verification/extraction -> journal commit ->
   state projection -> next selection`, and name the exact link where the observed behavior originates.
   Cite file paths + line-level members + spec sections. Record every probe (query, test, log) you ran.
3. **Classify exactly one of** (P2 — classify before you change):
   - `BUG / IMPLEMENTATION GAP` — the spec says X; the code does not do X. Fix = code change.
   - `DESIGN GAP` — the spec is silent, ambiguous, or contradictory. Fix = spec change (ARCHITECTURE-V2 §25);
     **operator-only** decision. Never implement around a design gap.
   - `CONTENT/CONFIG ISSUE` — catalogs, content pack entries, prompt templates, style/tone configuration, or
     model behavior. Fix = data/content change; code may be innocent.
   - `BY DESIGN` — the behavior is intended per spec; the prose finding is then an operator conversation about
     intended behavior, not a defect. Requires a spec citation.
4. **Blast radius.** Enumerate: components (Domain / Application / Infrastructure / Web / Tests / content pack /
   DB catalogs / migrations), every caller of the code you would touch, spec sections implicated, data migration
   needs, and test impact (which suites must stay green).
5. **Route the fix:**
   - **Small bug fix** — present root cause + fix plan (file list) + blast radius + test plan, then **STOP and
     wait for explicit approval**. No engine code changes without it (repo hard rule). The approved plan is the
     approval unit — execute it fully in one run once approved.
   - **Architectural change** — write an analysis doc (problem, evidence, options, recommendation), add a backlog
     item (`specs/Planning/backlog.md`, next free B-###, state `new`, cross-linked), and stop for the operator.
   - **Content/config fix** — propose the specific data change (catalog entry, content pack file, template); apply
     only through the sanctioned paths (guided editors / seeder / DbQuery with backup), never by hand-editing
     generated artifacts (P9).
6. **Record** the finding file and index entry; update the prose analyzer's notes cross-references if a finding
   affects a future step's analysis (do not rewrite past prose analysis).

## Finding file format (`docs/drama-code-analysis/findings/<F-###>-<slug>.md`)

```
# F-### - <slug>
Prose session: <sessionId> | Steps: <n> | Status: investigating | classified | routed | fixed
## Prose evidence (quotes, step numbers)
## Mechanism trace (code + spec citations, probes run)
## Root cause (one paragraph, exact link in the chain)
## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)
## Blast radius (components, callers, spec sections, migrations, tests)
## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)
## Decision request (what the operator must approve or decide)
## Outcome (filled after the operator decides; forward-only - never delete history)
```

## Notes & persistence

- Running index: `docs/drama-code-analysis/notes.md` — one entry per work cycle (date, finding, what was done,
  what is awaited).
- Canonical state is the files in `docs/drama-code-analysis/`. A session-local mirror (`ca_*` tables in the
  session SQL DB) is optional convenience for querying; recreate or re-derive it from files at any time.
- New prose sessions may appear under `docs/drama-prose-analysis/sessions/` at any time; re-scan at the start of
  each work cycle and fold new findings into the inventory.

## Quality bars (inherited from the Drama rules and repo hard rules)

- **P4 — no claim without evidence.** Every claim cites a file+member, a spec section, a query result, a test, or
  a log line. "It looks like" is not evidence; run the probe.
- **P7 — trace the whole chain** before naming a cause; earlier links looking healthy is not proof the break is late.
- **P8 — do not fix by removal.** Loosening a check to make a symptom disappear is a design change → operator.
- **No fallbacks** in any proposed fix (Drama rule 1). Missing/invalid config fails fast with named diagnostics.
- **Never** `git restore`/revert; forward-only fixes; the full test suite stays green on any implemented change.
- **Legacy freeze:** legacy RP files are bug-fix-only; this work targets the Drama engine and its catalogs.
- Honest and critical: if the prose finding is actually the engine working as designed, say so with a citation —
  the operator decides whether the design changes.

## Changelog

- **1.0 (2026-11-29):** initial version. Role + loop, input order, six-step investigation protocol, classification
  set (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN), blast-radius bar, finding file format, notes/persistence
  layout, quality bars, hard gates mirrored from the repo rules.