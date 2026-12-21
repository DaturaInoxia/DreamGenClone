---
kind: DimensionDefinition
entryId: dyad.familiarity
scope: Global
title: Familiarity
---

## Description
The Dyad dimension 'dyad.familiarity'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.familiarity)

## Payload
```json
{"path":"dyad.familiarity","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Familiarity","help":"How much familiarity is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
