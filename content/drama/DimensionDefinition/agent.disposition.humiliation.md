---
kind: DimensionDefinition
entryId: agent.disposition.humiliation
scope: Global
title: Humiliation
---

## Description
The Agent dimension 'agent.disposition.humiliation'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.humiliation)

## Payload
```json
{"path":"agent.disposition.humiliation","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Humiliation","help":"How much being degraded arouses him: 0-25 none, 26-55 mild (compared, teased, told), 56-100 extreme (degradation, denial, being made to serve). Genesis samples it from the husband preset; a humiliation beat reads the band and can raise it, so a mild night can become an extreme one.","example":"50"}
```
