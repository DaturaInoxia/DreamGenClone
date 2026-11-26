---
kind: FactType
entryId: wife-desire-others
scope: Global
title: wife-desire-others
---

## Description
The wife admits or acts on desire for a man who is not her husband (including the other man) in the scene. Not a general observation that other men are attractive.

## Source
- legacy: RPThemeSemanticEventMappings#1F144FC33C743DD258D79EC352557F88 (wife-desire-others)
- legacy: RPThemeSemanticEventMappings#ex-sem-9 (wife-desire-others)
- legacy: RPThemeSemanticStatMappings#406EF7B06E4E8236017F6F9DBDA6EF49 (Desire increase)
- legacy: RPThemeSemanticStatMappings#CF34A08BCA919B5678E126A0EE410C43 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#DE2989F80616A51957CE71B7DD6DEB63 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-10 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-11 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-12 (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 2)","add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.selfRegard, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The wife admits or acts on desire for a man who is not her husband (including the other man) in the scene. Not a general observation that other men are attractive.","genesisProposable":true}
```
