# Review prompt for the B-170 research specs (paste into another model)

You are reviewing three design specs that gate a large RP-engine re-architecture. Your job is
consistency and risk review, NOT re-analysis and NOT implementation.

Entry point (read first, quickly):
- d:\src\DreamGenClone\specs\Planning\B-170-rp-engine-holistic-analysis\README.md
  (Parts 6-9b; the target architecture and all locked operator decisions)
- d:\src\DreamGenClone\specs\Planning\B-170-rp-engine-holistic-analysis\EXECUTION-PLAN.md
  (phases; your review is the Phase-B gate)

The three specs under review:
1. d:\src\DreamGenClone\specs\Planning\B-173-continuous-world-clock-research\DESIGN-SPEC.md
   (turn = duration step under a continuous clock)
2. d:\src\DreamGenClone\specs\Planning\B-174-character-actor-model-research\DESIGN-SPEC.md
   (actor model Option B: perception rows + per-actor RAG + interrogation)
3. d:\src\DreamGenClone\specs\Planning\B-175-milestone-achievement-evaluation\DESIGN-SPEC.md
   (milestone achievement evaluator + achievement conditions)

Review against these HARD RULES (non-negotiable):
- No-fallback contract: no hardcoded runtime defaults; missing config fails fast with named
  diagnostics; every new control DB-persisted + UI-backed.
- Determinism: simulation/perception/evaluator layers must be replayable (seeded RNG); LLM
  sampling is confined to generation.
- Scripted-vs-emergent boundary: the director may schedule world events/pressures/coincidences
  and outline checkpoints; discovery and per-character reactions must EMERGE from the
  perception model and are never scripted. The milestone evaluator is the sole authority for
  "achieved".
- Knowledge asymmetry: prompts render per-actor epistemic facts; the narrative close renders
  only common knowledge; pair-secrets may be held by any pair against the third.

Specifically check:
1. CROSS-SPEC CONSISTENCY. Each spec has a "cross-gate interface contracts" section. Do the
   exported/assumed interfaces agree across the three specs (e.g., B-174's SimTime assumption
   vs B-173's clock model; B-175's time windows vs B-173's duration step; perception rows vs
   B-175's PerceptionScope)? List every mismatch.
2. RULE VIOLATIONS. Any hardcoded default, silent fallback, hidden threshold, or
   director-declares-achieved path anywhere in the three specs? Quote the offending lines.
3. OPERATOR-DECISION FAITHFULNESS. Check against the locked decisions in the epic README
   (continuous clock, actor Option B, steer-always-wins + retroactive rationalization, reason
   seeding + escalating pressure, read-only interrogation + inject-as-steer, discovery is a
   branch not an end, anti-clone principle). Any spec silently changing one?
4. HIGH-RISK SPOTS per spec:
   - B-173: dual window (last N steps + last M hours); encounter detection stamped by clock;
     "0-moment pure skip" interactions with the milestone evaluator and with steering.
   - B-174: cost claim (1 retrieval + 1 LLM call per chat message) vs unlimited cast; knowledge-
     scoped rendering of slots 5/9/10 + the close; RAG greenfield scope is complete (embedding
     provider, vector store, indexing jobs, retrieval quality).
   - B-175: fusion algorithm false-positive/false-negative walkthroughs; retraction windows;
     reason-progress gating; the denial-path re-plan form (proposal + evidence + confirm) does
     not become a scripted-declaration loophole.
5. FAILURE-MODE COMPLETENESS. Are the spec's failure-mode walkthroughs sufficient? Name the
   failure modes each spec has NOT considered (at least one per spec, if any exist).

Method rules:
- DO spot-verify code citations only (grep the cited line numbers); do NOT re-analyze the
  codebase - the architecture analysis is already accepted.
- DO NOT edit any files. Return your review as text.
- Output format: for each spec - (a) verdict: ADOPT / AMEND / REWORK; (b) findings table:
  severity (CRITICAL/HIGH/MEDIUM/LOW), section, quote, issue, suggested fix; (c) the one most
  dangerous assumption in that spec and why. Then a short list of cross-spec mismatches and a
  final recommendation on whether Phase C (consolidated data model) may proceed.
