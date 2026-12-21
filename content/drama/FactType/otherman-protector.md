---
kind: FactType
entryId: otherman-protector
scope: Global
title: otherman-protector
---

## Description
The OtherMan positions himself as the Wife's protector or safe harbor.

## Source
- legacy: RPThemeSemanticEventMappings#bcea65d3a53b3c1aa9855bba71806817 (otherman-protector)
- legacy: RPThemeSemanticEventMappings#d4020ec502921d40ca1701f29a095b27 (otherman-protector)
- legacy: RPThemeSemanticStatMappings#4a48fac9286bd1b21f67b9be1785ccd8 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#5814661dcf5e51f23c4d971bc99d314a (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#cc90ffe258d13fc33724cd194fb758d1 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#e1e8824f706b865238051886ec4f9935 (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan positions himself as the Wife\u0027s protector or safe harbor.","genesisProposable":true}
```
