# CONFORMANCE REVIEW — scope

**Purpose.** Compare the drama engine as built against `ARCHITECTURE-V2.md` and identify, with evidence, where it diverges — before any further behaviour changes. This is a review, not an implementation task. No code, pack or test changes are made under this scope.

**Why.** Since 2026-11-07 the engine has been changed by patching symptoms observed in single live sessions (ladder monopoly → recency penalty → chain momentum → pressure-scaled interest; party winding down → setting anchor; invisible outcome → outcome in contract; absent other man → ignition). Each was locally defensible and none was checked against the design. The result works better in parts and still does not resemble the intended engine. The next step must be measurement against the specification, not another patch.

## Method

For every normative statement in the in-scope sections (MUST / must / "is" / A-rules / I-rules), record exactly one verdict:

| verdict | meaning |
|---|---|
| **CONFORMANT** | the code does what the spec says — cite the code path |
| **IMPLEMENTATION GAP** | the spec says it; the code does something else or nothing — cite spec line + code line |
| **IMPLEMENTATION BUG** | the code contradicts itself, or contradicts a stated invariant |
| **DESIGN GAP** | the spec does not say, or two spec statements conflict — needs an operator decision |
| **UNDETERMINED** | cannot be established from code and journal — say what evidence is missing |

Rules:
- **No claim without both a spec citation and a code or journal citation.** A finding missing either is discarded, not softened.
- Prefer a session/journal artefact over a code reading where both are available (e.g. "the prompt at step N of session X contains no clock" beats "the builder does not add a clock").
- Do not record a finding that is a matter of taste. "The prose is flat" is not a finding; "the prompt gives the writer no clock, so it invents elapsed time" is.
- Every finding carries a **player-visible consequence** in one sentence, or it is S3 at most.

## Severity

| severity | test |
|---|---|
| **S1** | breaks the story loop, or violates an invariant/A-rule/I-rule, or makes the prose contradict the state |
| **S2** | degrades what a player reads or how the night paces, without breaking the loop |
| **S3** | internal hygiene, diagnostics, inspector surfaces |

## Areas (one review pass each, run in parallel)

| # | area | spec sections | question it answers |
|---|---|---|---|
| 1 | Step pipeline + journal | §7, §15 | Does a step run the specified stages in the specified order, and is everything needed to replay it recorded? |
| 2 | Social state + CEL | §9, §9.1, §10 | Does the state model on disk match the specified model (agents, dyads, couples, beliefs, facts), and do the CEL semantics match the specified ones? |
| 3 | Director | §11 (11.1–11.14) | Selection, salience, checks/propensities, pressure, arcs (observe-not-steer), completion, milestones, tempo, dwell |
| 4 | Channels and perception | §12.1 | Who can know what; private/covert/public rules; whether beliefs form as specified |
| 5 | Views and prompt sections | §12.2, §12.3 | **What the writer is told.** Setting, clock, cast, contract, outcome, history, style, budgets |
| 6 | Verification and extraction | §13, §14 | Contract checks, the outcome↔prose relationship, extraction grounding and adjudication |
| 7 | World and timing | §4, §16 | Locations, movement, adjacency, privacy, the clock, tempo bounds, intensity envelope |
| 8 | LLM roles and budget | §19 | Which roles exist, which are actually called, what each is given, and the budget comparison |

Out of scope for this pass: §17 boundaries content, §18 editors, §20 persistence/compat, §21 inspector UI, §22 legacy cutover, §23 deferred, §24 risk, §25 change control. They are recorded as NOT REVIEWED rather than assumed sound.

## Deliverables

1. **`CONFORMANCE-REVIEW.md`** — one findings table (id, area, spec §, verdict, evidence, player consequence, severity), then one chapter per area with the detail and the CONFORMANT statements listed explicitly so the next pass does not re-audit them.
2. **A ranked gap list** — S1 first, then by "how much of the design each gap breaks", not by fix cost.
3. **A short list of decisions only the operator can make** — every DESIGN GAP, phrased as a question with the options and the consequence of each.

## Anti-goals

- No fixes, no tuning, no pack regeneration, no test changes.
- No rewriting the design to match the code. If the code is wrong, the finding says so.
- No re-litigating the last two days' patches; they are reviewed like everything else and will be kept only where they conform.

## Effort and sequencing

Eight parallel passes, each reading its spec section and the corresponding code, with journal evidence from the two most recent sessions (`0e20bdc6`, `4b0f8da4`) plus any older session needed for a specific claim. Synthesis after all eight report.

The synthesis is the deliverable that matters: a single ranked list of where the engine is not the designed engine, with evidence, so the operator can decide what to fix and in what order.

## Exit criteria

The review is complete when every in-scope normative statement has a verdict, every S1 finding has a reproducible citation, and every DESIGN GAP is a question with options — not when the engine is fixed.
