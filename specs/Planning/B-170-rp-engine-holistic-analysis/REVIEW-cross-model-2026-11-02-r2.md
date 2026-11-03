# B-170 - Cross-Model Review Record, Round 2 (2026-11-02)

| Field | Value |
|---|---|
| Reviewer | Independent coding model (second review of the epic + design doc) |
| Verifier | Primary agent (this repo) - re-checked every new factual claim |
| Outcome | Accepted; Options 1/2/4 folded as a single consistency + ownership edit pass; Option 3 executed as the B-173 research brief; Option 5 micro-decisions pending operator |

## 0. Verification performed

- Backlog entries B-171..B-174 exist - CONFIRMED.
- `NarrativePhase` / `ScenarioLifecycleService` referenced in 15+ test files - CONFIRMED
  (retirement blast radius is code + schema + tests).
- No embedding/vector/RAG infrastructure in the repo - CONFIRMED (grep finds only incidental
  matches: `ProviderModelsProbe.cs`, an image evaluator, unrelated docs). W7's RAG layer is
  greenfield.

## 1. Findings accepted and folded (where)

- A1 Part 6 drifted against round-2 decisions -> Verdict paragraph, Layer 2, pain-to-fix table,
  Layer 1, Part 7 rewritten for consistency (scaffold + machine RETIRED, continuous clock).
- A2 scripted-vs-emergent contradiction -> boundary rule added to Layer 2 and Part 9b.
- A3 D.2 Reset claim + phase-keyed encounter bookkeeping -> D.2 re-keyed to arc resolution;
  Layer 2 encounter bullet now carries the re-keying requirement.
- A4 completion-machinery sequencing hazard -> sequencing note added to Part 7 Replace/retire
  and design doc B.4.
- A5 E17 contradictions -> discovery-rate metric added; chat criterion split into
  perception-mode vs omniscient-mode.
- B1 PerceptionModel had no owner -> new workstream W8; W3/W7 dependencies re-wired.
- B2 RAG is greenfield -> W7 scope line now includes embedding provider selection, vector
  storage, indexing jobs, retrieval tuning.
- B3 retirement blast radius -> Part 7 Replace/retire list requires a full code+schema+tests
  inventory as a W6 spec deliverable.
- B4 B-173 single point of failure -> research brief created at
  `specs/Planning/B-173-continuous-world-clock-research/README.md` (decision criteria, documented
  Option-C-hybrid fallback, turn-denominated machinery inventory).
- B5 timelines requirement orphaned -> folded into W1 scope (timeframe profiles + timeline
  cursor).
- B6 observability -> constraint checklist now requires debug events for director/sim/perception
  decisions.
- B7 CorpusRunner capability unverified -> Stage 1 verification task added (confirm multi-turn
  live-LLM capability or scope a run-replay harness).
- B8 Stage 1 unbounded -> scoping queue order (B-173 -> B-174 -> W1 -> W2 -> W3/W4/W5 -> W6 ->
  W7), "spec complete" definition, and timeboxing added to Part 7 Stage 1.
- B9 cheap path half-committed -> E18's go/no-go sentence marked as candidate ordering only.
- C1 live-session interrogation isolation -> rule recorded (snapshot of last completed turn).
- C4 Part 8 header vs table -> Depends-on column now lists B-173/B-174 explicitly.

## 2. Open micro-decisions (Option 5) - DECIDED 2026-11-02

1. System-help assistant: KEEP - it survives alongside the character interrogation surface
   (the chat offers both modes).
2. Auto-steer: MERGE - one director analysis call produces the beat choice and the steer text;
   no separate per-turn steer LLM call.

## 3. Reviewer's options (recorded for the Stage 2 ordering decision)

- Option 1 - consistency pass: DONE (folded above).
- Option 2 - ownership gaps: DONE (W8, W1 timelines, W6 retirement scope, observability, W7 RAG
  scope).
- Option 3 - de-risk B-173 first: EXECUTED (research brief created; next action is the actual
  B-173 research).
- Option 4 - bound Stage 1: DONE (queue order, spec-complete definition, CorpusRunner check).
- Option 5 - micro-decisions: PENDING OPERATOR (see section 2).
