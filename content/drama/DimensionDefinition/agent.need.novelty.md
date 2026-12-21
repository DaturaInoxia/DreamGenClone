---
kind: DimensionDefinition
entryId: agent.need.novelty
scope: Global
title: Need novelty
---

## Description
The Agent dimension 'agent.need.novelty'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.novelty)

## Payload
```json
{"path":"agent.need.novelty","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need novelty","help":"How much need novelty is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
