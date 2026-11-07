---
kind: DimensionDefinition
entryId: dyad.commitment
scope: Global
title: Commitment
---

## Description
The Dyad dimension 'dyad.commitment'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.commitment)

## Payload
```json
{"path":"dyad.commitment","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Commitment","help":"How much commitment is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
