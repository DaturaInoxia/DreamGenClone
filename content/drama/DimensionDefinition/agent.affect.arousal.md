---
kind: DimensionDefinition
entryId: agent.affect.arousal
scope: Global
title: Affect arousal
---

## Description
The Agent dimension 'agent.affect.arousal'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.arousal)

## Payload
```json
{"path":"agent.affect.arousal","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect arousal","help":"How much affect arousal is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
