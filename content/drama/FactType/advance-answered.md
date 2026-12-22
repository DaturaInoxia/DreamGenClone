---
kind: FactType
entryId: advance-answered
scope: Global
title: The target's answer to an advance
---

## Description
The target's answer to an advance offer (a formal proposition, a display, an immediate touch/kiss offer, or a join request): `a` is the initiator, `b` the target, `kind` the advance kind (`formal`, `display`, `immediate` or `join`), `beat` the offer storylet, and `verdict` one of `accept`, `refuse`, `compromise` or `defer`; `score` is the target's willingness the verdict was read from. `encounter` is present for a join request and names the open durable encounter being joined. The verdict is resolved by the engine from the target's own state, never extracted from prose. D-508: `kind: display` is only the other man's answer to the display and is NEVER an accepted pair advance; a taken display leaves him owing his own non-contact overture (`advance-started`) before contact can open. For a non-display advance an accept or compromise is an accepted advance; a refuse is a real answer (not a failed page); a defer writes the appointment (`secret-meeting` with `atMinute`). A plan or a yes is not blanket consent: the act's own current willingness gate still applies. A join writes `encounter-joined` only after the wife and joining man accept; existing encounter members do not vote on the join.

## Source
- generated: D-446 (2026-12-18, operator-ruled engine-side advance response)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"kind","type":"Text","required":true},{"name":"beat","type":"Text","required":true},{"name":"verdict","type":"Text","required":true},{"name":"score","type":"Number","required":true},{"name":"encounter","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine-side advance response resolver writes it on the Private channel from the target's own state."}
```
