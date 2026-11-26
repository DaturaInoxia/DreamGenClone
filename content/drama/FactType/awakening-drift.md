---
kind: FactType
entryId: awakening-drift
scope: Global
title: The awakening moved her
---

## Description
A good encounter permanently rewrote her numbers. `a` is the wife, `b` the man who was not her husband, `trigger` is `her-finish` (a landed finish of hers at or above the strong tier) or `shared-pleasure`, `intensity` is her finish's intensity (0 for a shared pleasure), `day` is the elapsed clock day, `scene` the scene it happened in and `ordinal` how many good encounters that day this was (1-3; the fourth moves nothing). Engine bookkeeping: no character perceives it.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (the fact the awakening family writes (awakening-drift))

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"trigger","type":"Text","required":true},{"name":"intensity","type":"Number","required":true},{"name":"day","type":"Number","required":true},{"name":"scene","type":"Number","required":true},{"name":"ordinal","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it at commit (channel Backstory) after a good encounter; the wife-reawakening acts and the report read it, no character perceives it."}
```
