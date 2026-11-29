# F-006 - Interiority contradicts the scene it sits under

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 2 (primary), 8–9 (adjacent, see F-003) | Status: stub — investigating

## Prose evidence (quotes, step numbers)

Step 2 notes, issue 1: **"Becky's internal thought mischaracterizes the exchange it references."** On the page,
*she* proposes the garden ("Come on. Show me this garden of yours."), Ken echoes in surprise ("Now?"), she
confirms ("Now."). But her interior says, **"He said now before I did"** — Ken said no such thing. "An engine seam
showing: the thought generator appears to summarize intent rather than the actual exchange."

Adjacent instance (the s8/s9 straddle, owned by F-003): s8's interior "Nothing in that room looked wrong to me"
vs s9's "I know what a window left open looks like" — "Both cannot be flatly true."

## Mechanism trace (code + spec citations, probes run)

To trace (per ARCHITECTURE-V2 §12.1a: a position render writes Covert and Private only, rendered AFTER the scene,
taking the scene's public text as what that character perceived — so the private channel has the scene in front
of it and still mischaracterized it):

- Whether the position prompt actually includes the scene text (§12.1a says it does) and what the private
  channel's contract says about referring to dialogue ("He said now before I did" is a claim about the
  conversation the render just read).
- Whether the position render runs before/after the scene parse in the orchestrator (stage 6b ordering) and
  whether the scene text reaches the position prompt in full or bounded.
- Model behavior candidate: the private channel summarizing intent rather than quoting the exchange — test with
  Prompt Tester before blaming the prompt (kickoff rule).

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub. (The s8/s9 half routes to F-003's preset-blending trace.)

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: position prompt construction (§12.1a), position-render contracts,
possibly verifier knowledge checks (§13 — nothing verifies private text against the scene it references).

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
