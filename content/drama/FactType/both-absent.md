---
kind: FactType
entryId: both-absent
scope: Global
title: The couple are both away from the party
---

## Description
The wife and her husband are BOTH out of the party's social rooms while the party is still going on: a is the wife, b the husband. Written by the engine's room pass on the transition into absence - never while they are both still among the guests, and never when no social arena is live. It is what a room that notices the two empty places reads, and it is the state discovery can act on.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (the room's absence fact)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it when neither the wife nor her husband is in any place a live social activity names, while the party is still going on. It says the couple have both left the party\u0027s rooms, not that anything has happened between them."}
```
