---
kind: DimensionDefinition
entryId: agent.disposition.riskTolerance
scope: Global
title: Disposition riskTolerance
---

## Description
The Agent dimension 'agent.disposition.riskTolerance'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.riskTolerance)

## Payload
```json
{"path":"agent.disposition.riskTolerance","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition riskTolerance","help":"How much disposition risktolerance is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
