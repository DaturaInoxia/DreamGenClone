# PRESSURE, PACING AND CONSEQUENCE — analysis plan

**Status:** analysis plan, nothing implemented. Operator observations from session `0e20bdc6` (30 beats, clock 576/960).
**Companion:** `PLAYABILITY-PLAN.md`, `CONTEXT-AND-MEMORY.md`, `ARCHITECTURE-V2.md` §11.

## 1. Observations that started this

| observation | evidence |
|---|---|
| Many beats have no consequence | 11 of 30 beats committed no fact; `arrived` ×5 and `noticed` ×5 are the extraction re-describing prose |
| Progression is glacial | ladder moved 2 rungs in 30 beats (`1a` step 12, `1b` step 20), 32 rungs exist |
| Themes start and stall | 4 theme sparks/patterns, 0 second phases |
| Arc barely sees a state | `{"milestones":{"repeat":"f20:1"},"basin":null}` |
| **Arousal falls despite intimacy** | wife `affect.arousal` 24.53 → 18.47 → 13.87 → **7.82** across steps 1/10/20/30, with two `intimacy-step` commits |
| Pressure rises correctly | wife `need.attention` 50.47 → 73.18; `need.intimacy` 55.23 → 64.62 |

## 2. Provenance — what is spec, what is not

| mechanism | origin |
|---|---|
| Pressure is character state; needs grow when unmet (§11.6 / A-40) | **spec**, implemented, working |
| No "steps without progress" counter (§11.6) | **spec**, deliberate prohibition |
| Salience = intention × interest; "may read recent-beat rhythm" (§11.2) | **spec**, half used |
| Milestones are recorded facts (§11.14) | **spec**, implemented |
| Weighted draw on `director.select` (§11.3, line 459) | **spec**, restored after being removed in error |
| **Recency penalty (0.6 × for 2 steps on shared tags)** | **NOT spec.** Invented by the agent on the operator's instruction, as a fix for the ladder monopolising 31 consecutive beats. The spec only permits rhythm-sensitive salience; the specific mechanism, factor and window are ours. |
| Ladder interest lowered 10 → 8 | **not spec** — a balance nudge made in the same fix |
| Rung spacing via `since(prev fact) >= 10` story minutes | **not spec** — a content choice |

**Consequence:** the anti-monotony mechanism currently in the engine is an invention, not a designed rule. It works, but it is unvalidated and should be either ratified into the spec or replaced.

## 3. The beat-budget question (correction to my own earlier claim)

I previously wrote "960 minutes at ~16 min/beat ≈ 60 beats". **That is not in the spec and is not a design law.**

- `TimeframeProfile` sets the clock **span** and an intensity envelope expressed in fractions of that span.
- Per-beat duration comes from `TempoBounds` (minutes per tempo mode), not from the timeframe.
- The number of beats in a night is therefore `span ÷ mean duration` — a *consequence* of tempo settings, not a cap.
- A scenario over a day, a week or a month is about **time shifts and gaps**, not about how many beats a slot can hold. **A time slot can contain 100 beats** if durations shrink.

**Open question for the analysis:** should a session have a beat budget at all, and if so should it be derived (span ÷ duration) or configurable? Today the only bound is the clock, so a longer night with short tempos means many more beats.

## 4. Proposed analysis areas

### A. Pressure → escalation coupling (in-spec, unbuilt)
Pressure rises (needs), but nothing makes rising pressure raise the likelihood of the beats that would relieve it. §11.2 permits salience to read rhythm; the same section makes intention (need) the primary term, so coupling exists in principle. **Analyse why it does not bite:** is intention strength rising for the right beats, and is the ladder's weighted share rising with it?

### B. Rhythm momentum (in-spec hook, unbuilt)
A positive counterpart to the recency penalty: a chain whose previous phase landed gains weight for a few beats. **Blast radius:** selector + eligibility field only; no schema, no pack, replay-safe (pure function of journal). **Feasibility:** high. **Expected outcome:** chains continue; ladder advances every 3–5 beats rather than 10.

### C. Arousal decay vs intimacy effects (investigation)
Arousal falls monotonically through two intimacy steps. Hypotheses to test: (i) drift decay outpaces rung effects; (ii) rung effects target the wrong dimension or actor; (iii) `affect.arousal` is decaying toward a baseline that is set too low. **This is a defect question, not a design one** — measure drift rules against committed deltas before changing anything.

### D. Consequence requirement (amendment)
Every storylet either writes a fact that something reads (another beat's precondition, an arc milestone) or is retired/merged. **Blast radius:** content only — ~100 storylets audited; arc recognisers extended to consume the facts. **Feasibility:** medium, mechanical, large. **Expected outcome:** far fewer empty beats; arcs see states.

### E. Chain continuation (amendment)
Nothing in the spec says how a theme's second phase outcompetes another theme's fresh spark. Options: momentum (B), an explicit chain-priority rule, or per-family eligibility windows. Needs a decision.

### F. Beat budget and pacing (amendment, decision needed)
Whether a night should have a bounded number of beats, and whether the ladder's 32 rungs are meant to be climbable in one night. Options: (i) no budget, let tempo decide; (ii) scale rung count per timeframe; (iii) multi-session arcs (not built).

## 5. Order I would analyse them

1. **C** (arousal) — it is a defect, it is cheap to measure, and it distorts every salience calculation that depends on arousal.
2. **A** (pressure coupling) — decide whether the existing mechanism should already escalate, before adding anything.
3. **B** (momentum) — small, safe, in-spec, and improves pacing immediately.
4. **D** (consequence) — the real work behind "fluff".
5. **E/F** — decisions, not implementations.

## 6. What NOT to do

- Do not add a progress counter (§11.6 forbids it).
- Do not raise the recency penalty or lower ladder interest further to force escalation — that tunes a symptom and was already done once on a wrong premise.
- Do not scope themes per scenario; global state-gated theme situations are the point of the redesign.
- Do not assume the beat count from the timeframe; it is derived from tempo.

## 7. G. Numbers vs prose in the self frame (design gap, operator question 2026-11-08)

The render prompt's SELF section renders dimensions as raw pairs:
`State: affect.arousal=23.6, disposition.boundaryFirmness=85.06, need.attention=73.18, ...`

Evidence from the catalog: `DimensionDefinition` carries `label` ("Affect arousal"), `help` ("How much affect arousal is in play, from 0 (not at all) to 100 (as much as it gets).") and `example` — but **no qualitative bands**, and none of `label`/`help` is rendered into the prompt.

Split diagnosis:
- **Implementation gap (small):** the authored `label` and `help` exist and are unused; the prompt could at minimum say "Arousal (0-100): 23.6 — low" instead of `affect.arousal=23.6`.
- **Design gap (real):** there is no value -> meaning mapping. 23.6/100 means something different for a low-libido 51-year-old than for a high-libido 30-year-old, so an absolute number cannot carry the meaning even if labelled. Nothing in the design defines bands (low/moderate/high) or character-relative framing (value vs that character's preset-derived baseline).

Numbers must stay for mechanics — drift, effects, checks, gates and the intensity envelope all require them. The gap is a **rendering layer**, not the numbers:
1. per-dimension bands in `DimensionDefinition` (thresholds + a short phrase each);
2. character-relative framing using the preset-derived baseline so "high for her" is expressible;
3. rendered as phrases in the SELF frame, with the numeric detail available but secondary.
Blast radius: `DimensionDefinition` payload + converter + pack, prompt builder SELF rendering, tests. No state, journal or selector change. Feasibility: medium. Expected outcome: the writer stops reading a stat block and starts reading a state description — which also addresses the "fluff" perception, because a scene written from "she is tired and wanted, and does not want to want it" differs from one written from `arousal=23.6`.
## 8. Token cost of rendering state as prose — measured, and it inverts (2026-11-08)

Operator concern: rendering dimensions as prose will inflate prompts. Measured against real calls from session `0e20bdc6` (character render prompt = 231 chars total below; scene = 11.7k).

### Actual section sizes (character render prompt)

| section | chars | notes |
|---|---|---|
| SELF | 4,373 | `State:` **846** (32 dims) + `Intentions:` **3,331** (40+ storylet entries) |
| OUTPUT FORMAT | 4,256 | static block, identical every call |
| CONTRACT | 3,144 | beat clauses |
| STYLE | 1,560 | |
| LOCATION | 717 | |
| PERCEIVED HISTORY | 360 | |
| BELIEFS | 130 | |

### Scene render prompt

SCENE 4,403 (system) · CONTRACT 2,902 · **PRESENT 2,851** (per-character physical block, 48 keys) · STYLE 930 · PLACE 459 · FORMAT 212.

### What that means

- **Dimensions are the cheapest thing to change.** 846 chars for 32 dims; as phrases ("tired, tense, not receptive; attention high") ≈ 400–600 chars. **Net saving of 250–450 chars** while adding meaning.
- **The real cost is `Intentions:` — 3,331 chars, ~40% of the prompt.** Every eligible storylet id with agenda and strength. The writer needs two or three wants, not forty storylet ids.
- **`OUTPUT FORMAT` is 4,256 chars of static instruction**, repeated verbatim per call.
- **`PRESENT` is 2,851 chars** of physical-attribute dump in scene prompts — the case banding was made for.

### Strategy: select, don't dump

1. **Band dimensions** → 1–2 sentences; 32 numbers leave the prompt and stay in the inspector.
2. **Filter intentions** to top-N by strength/relevance to the beat (biggest single win, ~2,500 chars).
3. **Band physical attributes** — keep age, build, and one distinguishing detail; drop the other 45 (~1,500 chars in scene prompts).
4. **Trim the static OUTPUT FORMAT block once** — pays back on every call.
5. **Enforce per-section budgets** (`sectionBudgets.self`, `.history`, `.format`) so each item is measured against a limit rather than hoped for.

### Net effect

≈ **2,800 chars off a ~10,000-char character prompt (~28%)** while the writer receives meaning instead of numbers.

**Rule:** the numbers leave the prompt. If banding is implemented as "phrases *and* the numbers", prompts grow and the exercise fails. Numeric state stays in the state, the journal and the inspector; the prompt carries the description.