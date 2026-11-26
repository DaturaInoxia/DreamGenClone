---
kind: FactType
entryId: otherman-charmer
scope: Global
title: otherman-charmer
---

## Description
The OtherMan seduces with calibrated compliments, witty banter, and verbal charm.

## Source
- legacy: RPThemeSemanticEventMappings#9bb6ce2319e3f38e594440d5d215bbb9 (otherman-charmer)
- legacy: RPThemeSemanticEventMappings#fea6d5579d6ef69e554dd205e609c822 (otherman-charmer)
- legacy: RPThemeSemanticStatMappings#8f583ad0c87dd488117469cf03983220 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#99454b342d66b9c2a9162c3f1b663dac (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#dae4d8b74a517565ba5ec9584862cd57 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#f914b4915201d0e3880bed6d6d211ffb (Loyalty decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan seduces with calibrated compliments, witty banter, and verbal charm.","genesisProposable":true}
```
