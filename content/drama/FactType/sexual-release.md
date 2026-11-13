---
kind: FactType
entryId: sexual-release
scope: Global
title: sexual-release
---

## Description
A character has an orgasm or sexual release in the scene. Not arousal that does not reach release.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-sexual-release (sexual-release)
- legacy: RPThemeSemanticStatMappings#1BAE2767CFC6BD9ACC577D6C8936A67F (Desire decrease)
- legacy: RPThemeSemanticStatMappings#2d6a10321d6c483399fddcf57c1da298 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#50FECE7F762EDC462F0956729D4AF760 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#F2EAAAED55CC29937927690EFAC0C276 (Desire decrease)
- legacy: RPThemeSemanticStatMappings#FCF5D52B69E28B058A9353F947EB59C1 (Desire decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, -10)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character has an orgasm or sexual release in the scene. Not arousal that does not reach release."}
```
