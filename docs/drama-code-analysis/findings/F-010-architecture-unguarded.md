# F-010 - Fixed house architecture and light cues unguarded (stairs count, window orientation, stairwell light)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 4, 7, 8, 9, 10 | Status: stub — investigating

## Prose evidence (quotes, step numbers)

- Step 9, issue 2: **"All four of them," Ken said** — the stairs joke contradicts the established house: s7's
  stairway had the noise falling away "a step at a time" and a party muffled "through the floor" — "a real
  second-floor flight, not four steps. Locally funny, globally false."
- Step 10, issue 1: **Geometry error** — "the garden and fire pit are seen 'through the wide window' — but the
  established wide window faces the *drive* (s2: 'the wide front window black now with the drive beyond it'), and
  the garden is out the back (s2: kitchen, back door). The front window cannot see the back garden." (Note: the
  s10 scene prompt's PLACE section said "a wide front window with the drive beyond" — the writer contradicted its
  own prompt.)
- Step 8, issue 5: "opened it onto the bright stairwell" — "the stairwell that 'fell away' into dimness in s7."
- Step 4, issue 4: "The front window showed the drive going dark" — "the drive has been dark since s2… A leftover
  dusk image in a night scene; tiny, but this engine's numbers and light cues have been its strength."

The authored location descriptions carry the fixed architecture (hallway: "the stairs to the guest room are at
the front"; living-room: "a wide front window with the drive beyond") — and the writers contradict or ignore
them in small ways that accumulate.

## Mechanism trace (code + spec citations, probes run)

To trace:

- The adjacency graph is authored (`LocationMap`, `adjacent` — §16.1 rule 4's reachability), but is any of it
  (orientation, which window faces what, stair length, light state) delivered to the render prompt or checked by
  the verifier? The verifier's location check is character-placement only (§16.1 rule 5).
- Light-state tracking: nothing in the fact-type list (F-001 probe P11) tracks a lamp/window/dusk state; the
  s4/s8 light contradictions are unverifiable claims.
- The s10 case is the cleanest: prompt said drive-window, prose said garden-window — a direct prompt violation
  with no verifier class.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub. (Suspicion: DESIGN GAP — the spec's location model carries ids, labels, privacy,
affordances, adjacency — not rendered-architecture invariants; §16.1 rule 5 covers presence only.)

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: §16/§16.1 (world model), verifier classes (§13), location payload schema
(DATA-MODEL §3.2), B-188 (W1 world model owns §16's S5 depth).

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
