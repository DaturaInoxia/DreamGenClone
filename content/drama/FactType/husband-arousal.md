---
kind: FactType
entryId: husband-arousal
scope: Global
title: husband-arousal
---

## Description
The husband's arousal is shown in the scene: an erection, a visible physical reaction, or him acting on it (a is the husband, b is who or what aroused him). Not him noticing the wife's body without a physical response.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-4 (husband-arousal)
- legacy: RPThemeSemanticStatMappings#sv-stm-4 (Dominance increase)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.assertiveness, 1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The husband\u0027s arousal is shown in the scene: an erection, a visible physical reaction, or him acting on it (a is the husband, b is who or what aroused him). Not him noticing the wife\u0027s body without a physical response."}
```
