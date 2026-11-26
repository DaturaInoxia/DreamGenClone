---
kind: FactType
entryId: facade-cover-touch
scope: Global
title: A touch kept under cover
---

## Description
The wife's hand, or a touch, finds the other man below the table or the counter while her husband is in the conversation: hidden from the waist down, unseen by the man sitting with them. `a` is the wife, `b` the other man, `how` what was done under the cover.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in plain sight, exhibitionist display, composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (the fact the facade-cover-touch act writes)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":true}],"effects":["add(agent(a).affect.thrill, 2)","add(agent(a).affect.arousal, 2)","add(agent(b).affect.arousal, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The public-facade focus act writes it (channel Private: the wife and the other man perceive it; the husband in the conversation does not)."}
```
