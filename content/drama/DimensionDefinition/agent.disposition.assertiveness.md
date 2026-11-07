---
kind: DimensionDefinition
entryId: agent.disposition.assertiveness
scope: Global
title: Disposition assertiveness
---

## Description
The Agent dimension 'agent.disposition.assertiveness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.assertiveness)

## Payload
```json
{"path":"agent.disposition.assertiveness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition assertiveness","help":"How much disposition assertiveness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
