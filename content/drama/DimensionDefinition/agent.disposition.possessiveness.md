---
kind: DimensionDefinition
entryId: agent.disposition.possessiveness
scope: Global
title: Disposition possessiveness
---

## Description
The Agent dimension 'agent.disposition.possessiveness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.possessiveness)

## Payload
```json
{"path":"agent.disposition.possessiveness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition possessiveness","help":"How much disposition possessiveness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
