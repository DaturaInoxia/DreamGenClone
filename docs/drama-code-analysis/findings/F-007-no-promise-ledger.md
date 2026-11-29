# F-007 - Open intentions/promises have no narrative ledger (dangling appointments, broken-unmarked promises)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 5, 6, 7, 9, 10 | Status: stub — investigating

## Prose evidence (quotes, step numbers)

**The 2 a.m. appointment dangles.** Step 6 notes, issue 4: "the story now has a kiss at ~8 pm *and* a standing
tryst at 2 am and no character has noticed the redundancy. One clause would fix it." Step 7 notes, issue 6: "The
2 a.m. appointment is never reconciled — second step running. The engine loaded that gun in s5 and has now walked
past it twice."

**The broken promise (operator-caught, L055).** Step 10 addendum: s9: **"I'll be right behind you and I'll be
watching your feet on the gravel."** s10: he is not behind her — he stands in the living room making small talk
while she is out at the fire. "The prose never marks the break — no interior acknowledgment of the promise, no
beat of self-derision, nothing… **broken-unmarked**, hitting Continuity (7→5) and Character (9→7)."

**Counter-example (done right):** Becky's s3 yes-vow ("I want to say yes once more than usual tonight") was
tracked and paid with interest (s4's reinterpretation, s5's bare want) — the engine CAN carry a promise when the
beats happen to.

The prose analyzer's v2.0 protocol now runs an **Intention tracker** every step ("stated promises are ledger
rows; every step checks all open ones; broken-unmarked is always a finding") — the engine has no equivalent that
reaches the prose.

## Mechanism trace (code + spec citations, probes run)

To trace:

- The Drama engine's intention system is selection-side (§11.1: the initiator's intention as a CEL predicate
  drives eligibility) — not a narrative-promise ledger. What exists for "stated intentions" as facts: the fact
  types seen in this session include `intention` (4), `desire-spoken` (2), `asked` — do they record the 2 a.m.
  appointment and Ken's promise? Probe `DramaFacts` for s5–s9 intentions/asked rows.
- Whether any storylet contract/BeatContract can carry "acknowledge or advance the standing appointment" (the
  coherence half — §11 contracts describe "only the current moment", I-18 — so a promise-ledger is NOT obviously
  spec-legal; this smells like a DESIGN GAP / operator conversation).
- The close's role: the reader close could carry open threads (does it? the s5 close didn't mention the 2 a.m.
  appointment when the pair walked in together).

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub. (Suspicion: DESIGN GAP — the spec's "contracts describe only the current moment"
(I-18) and "no script" rule make a promise-ledger an architecture question, not a bug.)

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: §11 (Director), I-18 (no script), facts catalog (DATA-MODEL §3.2/§6.3),
contracts; possibly B-188/W1 (world objects/schedules — "the 2 a.m. appointment" as a scheduled world item?).

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
