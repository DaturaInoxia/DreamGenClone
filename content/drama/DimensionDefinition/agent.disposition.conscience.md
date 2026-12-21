---
kind: DimensionDefinition
entryId: agent.disposition.conscience
scope: Global
title: Disposition conscience
---

## Description
The Agent dimension 'agent.disposition.conscience'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.conscience)

## Payload
```json
{"path":"agent.disposition.conscience","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition conscience","help":"How much disposition conscience is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
