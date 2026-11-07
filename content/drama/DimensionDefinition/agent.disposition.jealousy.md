---
kind: DimensionDefinition
entryId: agent.disposition.jealousy
scope: Global
title: Disposition jealousy
---

## Description
The Agent dimension 'agent.disposition.jealousy'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.jealousy)

## Payload
```json
{"path":"agent.disposition.jealousy","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition jealousy","help":"How much disposition jealousy is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
