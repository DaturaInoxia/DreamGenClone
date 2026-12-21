---
kind: DimensionDefinition
entryId: dyad.friction
scope: Global
title: Friction
---

## Description
The Dyad dimension 'dyad.friction'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.friction)

## Payload
```json
{"path":"dyad.friction","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Friction","help":"How much friction is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
