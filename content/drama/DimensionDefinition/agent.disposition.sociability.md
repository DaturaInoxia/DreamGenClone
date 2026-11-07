---
kind: DimensionDefinition
entryId: agent.disposition.sociability
scope: Global
title: Disposition sociability
---

## Description
The Agent dimension 'agent.disposition.sociability'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.sociability)

## Payload
```json
{"path":"agent.disposition.sociability","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition sociability","help":"How much disposition sociability is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
