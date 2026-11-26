---
kind: FactType
entryId: scene-close
scope: Global
title: A scene closed
---

## Description
The engine's derived scene boundary: written when the pair part, she is satiated, an interruption fact commits, or a beat declares the encounter over. It carries the reason, and there is deliberately no time-based reason: the clock never decides a boundary (FINISH-SYSTEM-DESIGN A.1, decision 10).

## Source
- generated: FINISH-SYSTEM-DESIGN.md (B.2 scene-close)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"scene","type":"Number","required":true},{"name":"reason","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one scene-close with reason separation, satiety, interruption or declared."}
```
