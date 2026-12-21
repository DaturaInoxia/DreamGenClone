---
kind: FactType
entryId: secret-voyeur-watch
scope: Global
title: secret-voyeur-watch
---

## Description
A character secretly watches a sexual or intimate act they are not part of, without being seen. Not overhearing, and not watching openly.

## Source
- legacy: RPThemeSemanticStatMappings#054C25C5BC44364303ECDB5695DFC77A (Desire increase)
- legacy: RPThemeSemanticStatMappings#27d5e0ab03494b768482f1b9aa3c30b6 (Desire increase)
- legacy: RPThemeSemanticStatMappings#B7A1D35140CD88C118493B978B8D796E (Desire increase)
- legacy: RPThemeSemanticStatMappings#C4369E6C0DD8C42B9375251B5FF87911 (Desire increase)
- legacy: RPThemeSemanticStatMappings#EC25C1121485DCD471F0DF3CDC37DC42 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character secretly watches a sexual or intimate act they are not part of, without being seen. Not overhearing, and not watching openly."}
```
