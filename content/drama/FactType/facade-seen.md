---
kind: FactType
entryId: facade-seen
scope: Global
title: A concealment he sees and does not acknowledge
---

## Description
The wife carries on the concealed act with her husband present and KNOWING â€” he sees it and gives no sign, or he knows and she does not know he knows â€” so the concealment is performed for an audience of one. `a` is the wife, `b` the other man, `how` what she did under the cover.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in plain sight, exhibitionist display, composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (the fact the facade-seen act writes)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":true}],"effects":["add(agent(a).affect.thrill, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The public-facade knowledge variants write it (channel Private: the wife and the other man perceive what she did; the husband\u0027s knowledge is the separate Covert \u0060watched\u0060 fact)."}
```
