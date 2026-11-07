---
kind: DimensionDefinition
entryId: agent.need.security
scope: Global
title: Need security
---

## Description
The Agent dimension 'agent.need.security'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.security)

## Payload
```json
{"path":"agent.need.security","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need security","help":"How much need security is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
