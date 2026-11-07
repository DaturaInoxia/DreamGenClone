---
kind: DimensionDefinition
entryId: agent.affect.guilt
scope: Global
title: Affect guilt
---

## Description
The Agent dimension 'agent.affect.guilt'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.guilt)

## Payload
```json
{"path":"agent.affect.guilt","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect guilt","help":"How much affect guilt is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
