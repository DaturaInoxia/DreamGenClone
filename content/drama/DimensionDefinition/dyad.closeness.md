---
kind: DimensionDefinition
entryId: dyad.closeness
scope: Global
title: Closeness
---

## Description
The Dyad dimension 'dyad.closeness'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.closeness)

## Payload
```json
{"path":"dyad.closeness","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Closeness","help":"How much closeness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
