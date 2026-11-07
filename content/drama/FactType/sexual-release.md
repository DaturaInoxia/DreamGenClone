---
kind: FactType
entryId: sexual-release
scope: Global
title: sexual-release
---

## Description
Legacy semantic event 'sexual-release'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-sexual-release (sexual-release)
- legacy: RPThemeSemanticStatMappings#1BAE2767CFC6BD9ACC577D6C8936A67F (Desire decrease)
- legacy: RPThemeSemanticStatMappings#2d6a10321d6c483399fddcf57c1da298 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#50FECE7F762EDC462F0956729D4AF760 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#F2EAAAED55CC29937927690EFAC0C276 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#FCF5D52B69E28B058A9353F947EB59C1 (Desire decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, -10)","add(agent(a).sex.libido, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027sexual-release\u0027."}
```
