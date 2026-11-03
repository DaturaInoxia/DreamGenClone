# Full architecture analysis prompt (paste into a separate model)

You are doing a FULL, independent architecture analysis of a planned RP-engine re-architecture.
Do not assume the existing analysis is correct - your job is to challenge it. You are allowed
(and encouraged) to re-analyze the codebase directly; do not rely on the existing documents'
line citations as gospel.

READ FIRST (the subject under review):
- d:\src\DreamGenClone\specs\Planning\B-170-rp-engine-holistic-analysis\README.md
  (as-built architecture, diagnosis of 9 operator dislikes, target 3-layer architecture,
   keep/replace/build, workstreams W1-W11, Appendix A punch-list)
- d:\src\DreamGenClone\specs\Planning\B-170-rp-engine-holistic-analysis\DESIGN-QUESTIONS-2026-11-02.md
  (sections B-F: timelines, actor model, intensity laddering, open-question options F.1-F.12)
- d:\src\DreamGenClone\specs\Planning\B-170-rp-engine-holistic-analysis\THEME-DATA-INVENTORY-2026-11-02.md
- The three cross-model review records in the same folder (rounds 1-3).
- Optional evidence: the three research specs (B-173/B-174/B-175 folders under
  d:\src\DreamGenClone\specs\Planning\).

PRODUCT CONTEXT (operator's goals, locked): An interactive fiction engine about a marriage
under strain - temptation, infidelity, secrecy, and intimacy. Scenarios are worlds with
timelines (one day, a weekend, a summer). Characters are unique living individuals with daily
life, desires and boundaries, a marital intimate life (or its absence), private stances,
secrets, and pretense. Thematic tendencies bend the story rather than scripting it. The
central dramatic question - whether and why one spouse crosses a line - must be plausible and
motivated (a reason catalog with a plausibility gate). Discovery is a branch point, not an
ending. Husband/wife/third-party stance dynamics (F.8-F.10) are core. Session start is an
LLM-driven genesis wizard (W11). Outcomes must be computed from dimensions, never authored as
templates.

THE QUESTIONS TO ANSWER:
1. Is the DIAGNOSIS right? (theme-scripted arc generator; 9 dislikes mapped to structural
   causes). Challenge it against the code - does the code support the diagnosis, or does it
   contradict any part?
2. Is the TARGET ARCHITECTURE (3 layers: world simulation / story director / prose renderer)
   the right shape for the product goals? What would YOU propose instead, if anything?
3. Are W1-W11 the right decomposition? Missing workstreams? Mergeable ones? Over-engineered?
4. Are the core models coherent as a system: perception + epistemic levels + pretence (F.7),
   five-axis stances (F.8), wife stance axes + co-evolution (F.9), gap analysis (F.10),
   anti-clone + genesis (F.11), marital intimacy + scenario-relative mundane life (F.12)?
   Find internal contradictions and dynamics the system cannot express.
5. Feasibility and risk: is this an epic that can actually land? What is the single biggest
   risk, and what is the cheapest insurance against it?
6. What did the epic MISS entirely - a product behavior, a failure mode, or a constraint?

RULES:
- No fallback defaults, config-only + UI-backed, deterministic replayable sim/perception
  layers, RP-engine change gate - treat these as fixed constraints, but flag places where the
  proposed design violates them.
- DO NOT edit any files. Return the analysis as text.
- OUTPUT FORMAT: (a) verdict on the epic: SOUND / AMEND / REWORK; (b) findings table: severity
  (CRITICAL/HIGH/MEDIUM/LOW), epic section, issue, evidence (code path), suggested change;
  (c) the three changes you would make if you owned this design; (d) one paragraph: would you
  green-light Phase C (consolidated data model) after your findings are addressed?
