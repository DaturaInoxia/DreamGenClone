---
kind: DimensionDefinition
entryId: agent.disposition.attachment
scope: Global
title: Disposition attachment
---

## Description
The Agent dimension 'agent.disposition.attachment'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.attachment)

## Payload
```json
{"path":"agent.disposition.attachment","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition attachment","help":"How much disposition attachment is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
