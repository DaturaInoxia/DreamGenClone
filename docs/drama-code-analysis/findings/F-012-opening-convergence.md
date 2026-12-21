# F-012 - Cross-session opening convergence (the same prologue rails every replay) and the absent third principal in the prologue

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 1 (generator observations) | Status: classified — BY DESIGN (closed per operator, 2026-11-29 00:51)

## Prose evidence (quotes, step numbers)

Step 1 notes, "Generator observations (not graded — engine-level, cross-session)":

- "This opening shares its furniture with other sessions of this scenario (newel-post coat heap, low lamp at the
  far end, carpeted hall, the 'sixteen minutes' gag, 'We're here'). As a reader of one session it's invisible;
  across sessions the same scenario converges on near-identical opening imagery and jokes. Also seen verbatim
  across sessions: **'Becky laughed at that, a real one,'** and **'He said it plainly, without X.'** Worth a look
  at the opening rails if freshness across replays matters."
- Step 1, issue 3: "Dean is completely absent from the page. The cast promises a principal third character; the
  prologue spends ~1,550 words on two people in a hallway and never plants even a glimpse, a name, or a laugh
  that belongs to him… A single planted detail would have cost nothing and started pulling the reader forward."

## Mechanism trace (code + spec citations, probes run)

To trace:

- The prologue is a scheduled, non-drawn beat derived from the scenario setup (ARCHITECTURE-V2 §7 stage 2 note;
  orchestrator: "The prologue is not selected: it is the scenario's own establishing beat"). Its PRESENT list for
  s1 was Becky + Ken only — whether the prologue template structurally excludes background/principal guests, or
  the render just ignored them.
- The convergence: same setup prose (premise, setting anchor, location descriptions, prologue cast text) + the
  openingSituation must-include (B7, 2026-11-28) → near-identical openings across sessions and seeds. Question:
  is per-session variety wanted (the operator's call), and where could it come from without violating
  determinism (seeded streams)?
- The verbatim cross-session lines ("Becky laughed at that, a real one") — template text in the prologue/voice
  blocks, or sampling convergence (temperature/topP per role)?

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

**BY DESIGN** (operator ruling 2026-11-29 00:51: "by design, not an issue"). Citations:

- **The prologue is a scheduled, setup-derived beat, not a drawn one** — ARCHITECTURE-V2 §7 stage 2 and the
  orchestrator's own gate: "The prologue is not selected: it is the scenario's own establishing beat, derived
  from its setup, and the selector is never asked to choose it" (an operator pick for a prologue beat is
  rejected with `DRAMA-SEL-001`). A shared setup + a scheduled prologue necessarily produces shared opening
  furniture, gags and template lines — that is the design, and it is what makes replay and the pinned-catalog
  contract (§15) work.
- **Determinism/replay (§15):** "journaled LLM outputs + pinned catalog versions + seed -> recompute the
  deterministic layers -> compare state hashes". Per-session variety in the prologue would have to come from the
  seeded streams or the genesis seed (B-193); until the operator asks for replay-freshness as a goal, the
  convergence is intended behaviour.
- **The prologue's cast is the couple by construction** — the prologue's PRESENT list (Becky + Ken) is the
  scenario's own establishing cast ("PrologueBuilder validates that they are there"); Dean's absence from the
  prologue is the scheduled beat's shape, not a casting failure. (D-057 separately proved the other-man binding
  is correct in every beat that binds it.)

## Blast radius (components, callers, spec sections, migrations, tests)

None — no change. If the operator ever wants per-session opening freshness, that is a DESIGN question for the
B-173/B-193 line (seeded streams in the prologue rails), recorded here only as a future option.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

**None — BY DESIGN, closed.** The prose analyzer's "worth a look at the opening rails if freshness across
replays matters" remains a standing operator option, not a defect.

## Decision request (what the operator must approve or decide)

None — decided (by design, not an issue). Kept on file for the cross-session evidence.

## Outcome

**Operator ruling, 2026-11-29 00:51: BY DESIGN — not an issue; closed.** The cross-session opening convergence
and the prologue's two-person cast are intended behaviour of a scheduled, setup-derived prologue (§7 stage 2,
§15). Re-openable only as an explicit replay-freshness design request.
