---
kind: DimensionDefinition
entryId: agent.disposition.encouragement
scope: Global
title: Encouragement
---

## Description
The Agent dimension 'agent.disposition.encouragement'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.encouragement)

## Payload
```json
{"path":"agent.disposition.encouragement","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Encouragement","help":"How actively he wants it to happen, rather than merely not minding: 0-25 he does not, 26-55 he leaves a door open, 56-100 he makes it happen. Genesis samples it from the husband preset. It is the drive/blessing strength, not the motive: the no-watch facilitate.* forms may also open on compersion (R4: compersion OR encouragement >= 50).","example":"50"}
```
