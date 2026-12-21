---
kind: DimensionDefinition
entryId: agent.circ.financialDependence
scope: Global
title: Circ financialDependence
---

## Description
The Agent dimension 'agent.circ.financialDependence'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.circ.financialDependence)

## Payload
```json
{"path":"agent.circ.financialDependence","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Circ financialDependence","help":"How much circ financialdependence is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
