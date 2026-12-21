---
kind: FactType
entryId: facade-held
scope: Global
title: The front is intact
---

## Description
The wife is composed and ordinary in front of her husband â€” serving, laughing, talking about something else â€” and the secret is still hers. `a` is the wife, `b` the other man who shares it, `how` the composure she put back on.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in plain sight, exhibitionist display, composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (the fact the facade-held act writes)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":true}],"effects":["add(agent(a).affect.confidence, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The public-facade focus act writes it (channel Private: the wife and the other man know the front is held; the husband perceives only the ordinary evening)."}
```
