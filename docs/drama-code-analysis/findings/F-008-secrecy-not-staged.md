# F-008 - Secrecy/stealth posture not carried into the beat plan (the brazen crossing)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 5, 7 | Status: stub — investigating

## Prose evidence (quotes, step numbers)

Step 7 notes, issue 2 (MAJOR): **"The secrecy premise evaporates."** s5 built the tryst on stealth ("Just you…
nobody else will"); s7 has them cross the bright kitchen **hand-in-hand**, wave at the party, and climb the stairs
"and she did not stop." "No beat registers the brazenness — not a glance at Ken's couch, not a held breath. The
engine wrote a secret affair in s5 and a public elopement in s7 and never noticed the difference."

## Mechanism trace (code + spec citations, probes run)

To trace — this is the suspicious one, because the engine HAS concealment machinery:

- `ConcealmentState.InForce(state)`, `dyad.concealment` (DATA-MODEL §3.2/§6), the SceneBrief's cover fields
  (`coverKind`, `concealed` — DramaStepOrchestrator.BuildSceneBrief), and the frame's enforceable clauses
  (SCENE-FRAMING-DESIGN §176: `mustNot` gains frame clauses). Did the s7 beat's brief/frame carry any secrecy
  posture? Probe the s7 plan's contract must-include/must-not and the brief JSON.
- Where would the "secret vs public" posture come from? The s5 storylet (`om.claim` — "the other man pressing his
  claim") carried the stealth clauses; s7's storylet (`act.undress`) — does any act storylet carry cover/secrecy
  requirements, or is secrecy only ever an om.* flavor?
- The relocation path: §16.1 rule 2's `relocation: "private"` stages "the leaving and the walk by name" — s7's
  walk was prose-originated (`led` + `moved`, probe P10) with the recorded place staying `garden` (F-001's trace).
  Did the contract stage the walk at all (the tempo violations suggest the writer improvised it), and with what
  secrecy instructions?

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub. (Suspicion: CONTENT-CONFIG at the storylet level — the act storylet's contract carries
no secrecy clause — or a DESIGN GAP if the spec never says a tryst's stealth posture must survive relocation.)

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: storylet catalog entries (act.* family), ContractBuilder, the frame's
cover machinery, SCENE-FRAMING-DESIGN.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
