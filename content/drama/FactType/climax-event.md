---
kind: FactType
entryId: climax-event
scope: Global
title: One finishing occasion
---

## Description
The occasion wrapper for a group finish: the engine writes one per step that committed one or more finish facts, so an arc counts the occasion once instead of summing per-finisher facts (FINISH-SYSTEM-DESIGN B.2, decision 6).

## Source
- generated: FINISH-SYSTEM-DESIGN.md (B.2 climax-event)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"c","type":"Agent","required":false},{"name":"finishes","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":true,"extractionHint":"Never extracted. The engine writes one climax-event for an occasion in which one or more finish facts commit; a is the wife when she is a participant."}
```
