---
kind: FactType
entryId: cock-reveal
scope: Global
title: cock-reveal
---

## Description
A character's erect penis is exposed to another character in the scene. Not a description of arousal that stays covered.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-10 (cock-reveal)
- legacy: RPThemeSemanticStatMappings#sv-stm-8 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character\u0027s erect penis is exposed to another character in the scene. Not a description of arousal that stays covered."}
```
