# F-011 - Principals untracked on the page (Dean invisible, Ken off-page, location ambiguities)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 4–7, 9, 10 | Status: stub — investigating

## Prose evidence (quotes, step numbers)

- Step 10, issue 3: **"Dean has now been invisible for two steps** (since buckling his belt in s8) — the
  triangle's third corner untracked while the story positions the fire pit. Presumably he's out there; the prose
  owes the reader his location soon."
- Step 6, issue 3: "Ken is now fully off-page and off-interior — three steps without interiority (s4–s6) and no
  on-page presence since the couch. The story's premise belongs to his watching; the kiss happens in a
  watching-shaped hole. Where is he? Does he know? The prose doesn't even keep him warm."
- Step 10, issue 2: **"Becky's somewhere in this house"** — she went to the fire pit (s9); "If Ken knows she went
  out, the interior is avoidant euphemism (defensible); if the engine means she's indoors, it contradicts s9's
  send-off. One word marks the difference… and the prose doesn't mark it."

Note the split: the INTERIORITY half of Ken's absence belongs to F-003 (preset blending / interiority channel);
this finding owns the BLOCKING/AWARENESS half — a committed principal the ongoing prose simply loses.

## Mechanism trace (code + spec citations, probes run)

To trace:

- The engine's own presence state for the invisible spans: Dean after s8 (no `moved` fact — where does the state
  say he is?), Ken s4–s7 (state said living-room/couch — probe P10 showed s8 `arrived` Ken→guest-room). The state
  likely KNEW where everyone was; the prose just never said.
- Whether the engine has any "principal visibility/awareness" mechanism that would REQUIRE a beat to account for
  an off-stage principal (compare §16.1 rule 6's cast-off-stage warning — `DramaCastOffStage` — which fires only
  when EVERY principal is off stage, not when ONE is lost by the prose), and the isolated-principals guard
  (`FindIsolatedPrincipalsAsync`) — what it measures and what it emits.
- The rendered-cast cap / staged cast rules (`PresentAgents` visible-only logic) — whether beats that exclude a
  principal are required to acknowledge them.

## Root cause (one paragraph, exact link in the chain)

Not yet established — stub.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Not yet classified — stub. (Suspicion: DESIGN GAP adjacent to §16.1 rule 6 — the engine warns when the WHOLE cast
is off stage but nothing makes a lost principal visible to the reader.)

## Blast radius (components, callers, spec sections, migrations, tests)

Not yet established — stub. Suspected: §16.1 rules 5–6, SceneBrief/PRESENT construction, the close, B-188.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Not yet routed — stub.

## Decision request (what the operator must approve or decide)

None yet — investigation pending.

## Outcome

(filled after the operator decides; forward-only — never delete history)
