---
kind: FactType
entryId: scene-open
scope: Global
title: A scene opened
---

## Description
The engine's derived scene boundary: written once, at the commit stage, when the first intimacy-step for a pair commits with no scene open for that pair. It is bookkeeping, not an event a character perceives (FINISH-SYSTEM-DESIGN A.1, B.2, decision 10). Since 2026-11-21 it also carries `loc`, the authored id of the place the encounter happened in: a confession must name where it actually happened, and the committed scene is the only record of it.

## Source
- generated: FINISH-SYSTEM-DESIGN.md (B.2 scene-open)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"scene","type":"Number","required":true},{"name":"loc","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one scene-open per pair per scene."}
```
