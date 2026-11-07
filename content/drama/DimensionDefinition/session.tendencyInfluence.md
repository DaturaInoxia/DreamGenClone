---
kind: DimensionDefinition
entryId: session.tendencyInfluence
scope: Global
title: TendencyInfluence
---

## Description
The Session dimension 'session.tendencyInfluence'.

## Source
- generated: DATA-MODEL.md (section 5.1 session.tendencyInfluence)

## Payload
```json
{"path":"session.tendencyInfluence","owner":"Session","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"TendencyInfluence","help":"How much tendencyinfluence is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
