---
kind: DimensionDefinition
entryId: dyad.stakes
scope: Global
title: Stakes
---

## Description
The Dyad dimension 'dyad.stakes'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.stakes)

## Payload
```json
{"path":"dyad.stakes","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Stakes","help":"How much stakes is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
