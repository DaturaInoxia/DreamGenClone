---
kind: DimensionDefinition
entryId: dyad.noise
scope: Global
title: Noise
---

## Description
The Dyad dimension 'dyad.noise'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.noise)

## Payload
```json
{"path":"dyad.noise","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect","Drift"],"label":"Noise","help":"How far the pair\u0027s own noise carries: \u003C=33 quiet, 34-66 muffled, \u003E=67 carries. Floored by the place\u0027s authored sound; decays on its own so waiting and listening is a real beat.","example":"50"}
```
