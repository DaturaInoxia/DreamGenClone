---
kind: FactType
entryId: self-reclamation
scope: Global
title: self-reclamation
---

## Description
A character reclaims agency or self-respect in the scene: names what they want, refuses to be used, chooses themself, and acts on it. Not a private resolution with no act.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-self-reclamation (self-reclamation)
- legacy: RPThemeSemanticStatMappings#ow-st-self-reclamation (SelfRespect increase)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character reclaims agency or self-respect in the scene: names what they want, refuses to be used, chooses themself, and acts on it. Not a private resolution with no act."}
```
