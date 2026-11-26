---
kind: DimensionDefinition
entryId: agent.affect.oversensitivity
scope: Global
title: Affect oversensitivity
---

## Description
The Agent dimension 'agent.affect.oversensitivity'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.oversensitivity)

## Payload
```json
{"path":"agent.affect.oversensitivity","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect oversensitivity","help":"How much affect oversensitivity is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
