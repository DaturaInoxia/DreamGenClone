# F-013 - In-dialogue time claims contradict the anchor (the s3 clock break)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 3 (primary), 2 (minor) | Status: linked-to-time-spec — investigating

**ROUTE (operator, 2026-11-29 00:51): LINK TO THE TIME SPEC.** This finding belongs to the time-system
workstream, not to standalone fixing. Binding references:

- `specs/Planning/B-170-rp-engine-holistic-analysis/TIME-SYSTEM-DESIGN.md` — §4.1 (the beat's time record;
  Phase A landed 2026-11-26, Phases B–E open — Phase B is "the close's own time cue", the mechanism that makes
  elapsed time legible at the seam); the anchor/time-line rendering contract this finding's spoken claims
  contradict lives in the same family.
- `specs/Planning/B-173-continuous-world-clock-research/DESIGN-SPEC.md` (B-173, `designed` — implemented by
  B-188): the continuous world clock the anchor derives from.
- DRAMA-BACKLOG **D-006** ("Beat duration is a storylet-duration draw, not read from the prose… Phase A
  (record) landed; B–E open", P0, track `time`) — the Drama backlog's owning item for this family.

Any fix for spoken-time claims (a verifier class for verifiable in-dialogue time quantities, or an anchor
phrasing change) must be planned and executed as part of that workstream, with B-173/D-006 carried along.

## Prose evidence (quotes, step numbers)

Step 3 notes, issue 1: **"The clock breaks."** Becky: **"I've been in that room for an hour."** On this session's
own timeline it's impossible — they arrived sixteen minutes late (step 1), step 2 was continuous, step 3 follows
immediately, so elapsed time in the party room is 10–20 minutes at most. "The engine counted minutes exactly twice
(the runner exists *because* Ken counts) and then lost its own clock. Either track elapsed time or keep hyperbole
off verifiable quantities — this engine has taught the reader to trust its numbers."

Step 2 notes, issue 4 (minor): Dean's "twenty minutes" hall claim — "he wasn't on stage for the hall scene, and
the elapsed time doesn't support it; it survives only as banter-exaggeration (Ken's 'Sixteen.' correction keeps it
graceful). Half-a-mark nitpick, not an error."

Engine data (from F-001's probes): s3 spans clock 35→55 (19:35→19:55 — "about an hour in" per the anchor's
elapsed phrase — see the correction below), s8's "quarter past nine" matched the engine clock exactly — so the
writers CAN read the anchor; s3's "an hour" is a spoken claim contradicting it.

**Correction note (F-001 investigation, P1):** the engine's own elapsed phrase at s3's END would read "about an
hour in" (clock 55) — Becky's "an hour" may even rhyme with the anchor's rounded phrase while remaining false for
the ROOM time she names. The exact anchor text for s3's scene render is a probe to run.

## Mechanism trace (code + spec citations, probes run)

To trace:

- What the s3 scene prompt's SETTING AND TIME section actually said (probe `DramaLlmCalls` step 3) — the anchor's
  "about an hour in" rounded phrase vs the true wall-clock (19:55).
- Whether any verifier class checks time claims in dialogue (§13's tempo check is about the PROSE's pacing, not
  a character's spoken hyperbole about elapsed time).
- Whether the "counting" framing (a character whose trait is counting) makes spoken time verifiable in-fiction —
  a content/model question (Prompt Tester) vs a contract question.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub.

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: SettingAndTime anchor phrasing, §13 verifier classes, B-173's time
cross-link (F-001e), the pace-accuracy bar in the prose analyzer's rubric.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
