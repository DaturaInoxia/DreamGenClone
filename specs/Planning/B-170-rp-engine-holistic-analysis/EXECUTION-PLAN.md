# B-170 - Execution Plan (2026-11-03)

| Field | Value |
|---|---|
| Parent | B-170 epic (`README.md`) |
| Purpose | Turn the epic into a gated, reviewable path from analysis to implementation |
| Rule | Every phase ends with an artifact; nothing proceeds past a phase without its artifact + operator sign-off where the gate requires it |

## Phase A - Stabilize (now)

- A1. Commit the epic state (README, design doc, reviews, inventories, research briefs, backlog
  rows B-170..B-175) once the operator approves.
- A2. Stage 0 code items: B-171 (remove the `?? 0.70m` no-fallback violation) and B-172 (green
  or formally excuse the 28-test baseline). Independent of the redesign; each needs the
  RP-engine change gate (plan + operator go-ahead). Small, isolated, and they clear the runway.

## Phase B - Research trio (parallel, ~2 sessions each)

B-173 (continuous clock / turn redefinition), B-174 (Actor Model A vs B), B-175 (milestone
achievement evaluation). Each produces a design spec in its own folder with explicit decision
criteria (the briefs already define "done"). Their outputs BOUND everything downstream -
nothing in Phase C/D depends on code, only on these specs.

## Phase C - Consolidated data model (one artifact + one design review)

`DATA-MODEL.md` in this epic folder. Answers "what data is still needed and how is it modeled":

- World/scenario + timeframe profiles + scenario-relative rhythms.
- Character: dispositions, desires/fantasies/limits, runtime stats, relationship-origin,
  role, strategy axis; profile re-split (priors vs stats vs prose).
- Epistemic propositions + belief levels + pretence stances + pair-secrets.
- Stance vectors (shared axes + wife-specific + other-man) + influence events.
- Reasons + progress + plausibility gate + seeding.
- Escalation curves + milestones + achievement conditions (from B-175).
- Event taxonomy v2 (existing ~48 + reason events + facade events).
- Compatibility pairwise (N^2) + rendered-cast cap.
- Marital intimacy state (sex-life type + per-partner satisfaction).
- Memory re-keying (arc/encounter summaries); session seed (genesis output); debug/observability
  record shapes; config/UI surface per entity; persistence tables + purge rules.
- Every entity states its source of truth and its no-fallback failure behavior.

## Phase D - Seed-data + authoring plan

- Fate map per seed dataset (THEME-DATA-INVENTORY is the starting point):
  13 themes -> tendency bundles + escalation curves (new authoring template);
  46 profiles -> disposition vectors (re-split template, keep as priors);
  ~48 events -> taxonomy v2 (keep + extend with reason/facade events);
  awareness/willingness/resistance profiles -> stance/reason authoring seeds;
  scenarios -> timeframe profiles + origin/backstory fields;
  NEW catalogs to author: reasons, background/supporting-cast profiles, origins, strategies.
- Migration: purge-approved (operator). New-format-only authoring tooling (markdown import +
  UI, per the no-fallback/UI-backed rules). LLM-assisted conversion is an OPTIONAL generator,
  never a compatibility shim.

## Phase E - W-specs in queue order (~1 session each)

Queue: W1 -> W8 -> W2 -> W3 -> W9/W10 -> W4/W5 -> W6 -> W7 -> W11.
Every spec uses one template: scope; inputs (research specs + data-model sections); outputs;
assigned Part 9b questions answered (ownership map in Part 8); data-model deltas; config/UI
inventory; acceptance criteria; effort estimate; cheap-path costing; risks. "Complete" per the
Part 7 definition.

## Phase F - Stage 2 ordering decision (operator)

Effort rollup + risk register from Phase E presented to the operator; implementation order
chosen (research items are already spent at this point).

## Phase G - Implementation stages (each gated)

Per stage: plan + root cause + blast radius + operator go-ahead; shadow mode where applicable;
statistical parity via CorpusRunner (E13); Stage 0 fixes land first; all tests green per stage.

## Review strategy (answering "should other models do more reviews?")

- Epic-level holistic reviews: STOP here - three rounds have converged; more would re-derive.
- ONE targeted cross-model DESIGN review after Phase B specs + Phase C data model land
  (checking internal consistency, not re-verifying the codebase).
- CODE-level reviews (code-review agent) at implementation time on the high-risk diffs only:
  W6 retirement inventory, W8 knowledge-scoped rendering slot changes, persistence/schema
  migration tooling, director insertion call sites.

## Code-analysis strategy (answering "full in-depth code analysis?")

Not one monolithic pass. Four targeted inventories, each scheduled as an INPUT to its spec:
(1) NarrativePhase/retirement blast radius -> before W6 spec; (2) prompt-slot change surface
(slots 5/9/10 + close) -> before W8 spec; (3) persistence/schema/migration tooling -> before
Phase C data model finalization; (4) engine call sites for director insertion -> before W2
spec. The broad architecture analysis is complete; only these scoped passes remain.

## Exit criteria for the whole epic (measurable)

- All three research specs + data model + W-specs exist and pass design review.
- Stage 0 green; every implementation stage lands with tests green.
- E17 acceptance metrics measurable in dev (ending diversity, discovery rate,
  plausibility-gate pass rate, curve adherence, stance-trajectory diversity, chat canon).
- The interrogation surface, session genesis, and one end-to-end scenario run work in dev.
