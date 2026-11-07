---
kind: DimensionDefinition
entryId: session.crossingPropensityScale
scope: Global
title: CrossingPropensityScale
---

## Description
The Session dimension 'session.crossingPropensityScale'.

## Source
- generated: DATA-MODEL.md (section 5.1 session.crossingPropensityScale)

## Payload
```json
{"path":"session.crossingPropensityScale","owner":"Session","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"CrossingPropensityScale","help":"How much crossingpropensityscale is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
