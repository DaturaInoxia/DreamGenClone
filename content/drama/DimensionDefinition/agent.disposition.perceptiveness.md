---
kind: DimensionDefinition
entryId: agent.disposition.perceptiveness
scope: Global
title: Disposition perceptiveness
---

## Description
The Agent dimension 'agent.disposition.perceptiveness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.perceptiveness)

## Payload
```json
{"path":"agent.disposition.perceptiveness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition perceptiveness","help":"How much disposition perceptiveness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
