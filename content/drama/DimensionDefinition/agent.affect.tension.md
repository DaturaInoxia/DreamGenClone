---
kind: DimensionDefinition
entryId: agent.affect.tension
scope: Global
title: Affect tension
---

## Description
The Agent dimension 'agent.affect.tension'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.tension)

## Payload
```json
{"path":"agent.affect.tension","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect tension","help":"How much affect tension is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
