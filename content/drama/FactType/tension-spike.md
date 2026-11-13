---
kind: FactType
entryId: tension-spike
scope: Global
title: tension-spike
---

## Description
A sudden spike of romantic or sexual tension.

## Source
- legacy: RPThemeSemanticEventMappings#2CA86ED18D5A363C1296B0FDD3D3A62A (tension-spike)
- legacy: RPThemeSemanticEventMappings#35606DDF0639FCE808E1CF7FD19E7AB1 (tension-spike)
- legacy: RPThemeSemanticEventMappings#46CA52CE5EADC40A49F776653D5D3466 (tension-spike)
- legacy: RPThemeSemanticEventMappings#4b4eabb7424c411bb2707820180c7992 (tension-spike)
- legacy: RPThemeSemanticEventMappings#685999EAE3EECFB010CAFB161A667D55 (tension-spike)
- legacy: RPThemeSemanticEventMappings#73DB362EE9608AA8878BDC1FDA8A89CF (tension-spike)
- legacy: RPThemeSemanticEventMappings#7D1C9887A661E619B9BEA86D9AC071ED (tension-spike)
- legacy: RPThemeSemanticEventMappings#F79B871D8C6099534B53BC084C39A99B (tension-spike)
- legacy: RPThemeSemanticEventMappings#b69612e05cf94863867e7d9a26528098 (tension-spike)
- legacy: RPThemeSemanticEventMappings#ex-sem-10 (tension-spike)
- legacy: RPThemeSemanticEventMappings#exv2-sem-5 (tension-spike)
- legacy: RPThemeSemanticEventMappings#f802cfe6144d472f8d66844b1bbb5c45 (tension-spike)
- legacy: RPThemeSemanticStatMappings#338F49797AF62492C1AC6562F460F3AB (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#5D5D0723556B3ECBEFCE5416978E0900 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#7812e5158fc747809c157365fa1ef4f9 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#E8C7A35A221211320189AD29C9905933 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#F0D5D4A2746C6A7E9B013B1D965733E0 (Tension increase)
- legacy: RPThemeSemanticStatMappings#FBF98A83ED3CF73AF164718230AFD30D (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-13 (Tension increase)
- legacy: RPThemeSemanticStatMappings#exv2-stm-10 (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -1)","add(agent(a).disposition.selfRegard, -1)","add(agent(a).affect.tension, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A sudden spike of romantic or sexual tension."}
```
