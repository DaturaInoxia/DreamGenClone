---
kind: FactType
entryId: otherman-tease
scope: Global
title: otherman-tease
---

## Description
The OtherMan creates playful tension, teasing, or accidental contact.

## Source
- legacy: RPThemeSemanticEventMappings#cec894853dba9230e9c3e714dfa065cc (otherman-tease)
- legacy: RPThemeSemanticEventMappings#ddcdb891cf91336354df6c33ab71584a (otherman-tease)
- legacy: RPThemeSemanticStatMappings#a2f82e66138bdb73186c545b7d398a5f (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#ad212d2652ff787922d916ac5efbe8c5 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#d657a84f95bd718460c96d8a841b63a8 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#fce1ae4560a36562a09670367187eac0 (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -2)","add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan creates playful tension, teasing, or accidental contact.","genesisProposable":true}
```
