---
kind: DimensionDefinition
entryId: dyad.attraction
scope: Global
title: Attraction
---

## Description
The Dyad dimension 'dyad.attraction'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.attraction)

## Payload
```json
{"path":"dyad.attraction","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Attraction","help":"How much attraction is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
