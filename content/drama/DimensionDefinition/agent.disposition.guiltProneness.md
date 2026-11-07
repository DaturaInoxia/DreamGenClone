---
kind: DimensionDefinition
entryId: agent.disposition.guiltProneness
scope: Global
title: Disposition guiltProneness
---

## Description
The Agent dimension 'agent.disposition.guiltProneness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.guiltProneness)

## Payload
```json
{"path":"agent.disposition.guiltProneness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition guiltProneness","help":"How much disposition guiltproneness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
