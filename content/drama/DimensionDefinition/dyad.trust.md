---
kind: DimensionDefinition
entryId: dyad.trust
scope: Global
title: Trust
---

## Description
The Dyad dimension 'dyad.trust'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.trust)

## Payload
```json
{"path":"dyad.trust","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Trust","help":"How much trust is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
