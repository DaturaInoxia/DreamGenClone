---
kind: FactType
entryId: wife-desire-other
scope: Global
title: wife-desire-other
---

## Description
The wife admits or acts on desire for the other man in the scene: says it, seeks him out, responds to him. Not a passing appraisal of an attractive man.

## Source
- legacy: RPThemeSemanticEventMappings#exv2-sem-3 (wife-desire-other)
- legacy: RPThemeSemanticEventMappings#sv-sem-3 (wife-desire-other)
- legacy: RPThemeSemanticStatMappings#exv2-stm-5 (Desire increase)
- legacy: RPThemeSemanticStatMappings#sv-stm-3 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The wife admits or acts on desire for the other man in the scene: says it, seeks him out, responds to him. Not a passing appraisal of an attractive man.","genesisProposable":true}
```
