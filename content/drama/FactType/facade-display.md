---
kind: FactType
entryId: facade-display
scope: Global
title: A display he is looking past
---

## Description
The wife shows the other man something â€” a flash, a bend held too long, a hand between her legs â€” with her husband within conversational range and not looking. `a` is the wife, `b` the other man, `what` the display.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in plain sight, exhibitionist display, composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (the fact the facade-display act writes)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"what","type":"Text","required":true}],"effects":["add(agent(a).affect.thrill, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The public-facade focus act writes it (channel Private: the husband is in range, and blind)."}
```
