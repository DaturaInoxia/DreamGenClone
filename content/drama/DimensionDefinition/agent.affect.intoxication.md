---
kind: DimensionDefinition
entryId: agent.affect.intoxication
scope: Global
title: Affect intoxication
---

## Description
The Agent dimension 'agent.affect.intoxication'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.intoxication)

## Payload
```json
{"path":"agent.affect.intoxication","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect intoxication","help":"How much affect intoxication is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
