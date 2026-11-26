---
kind: DimensionDefinition
entryId: agent.need.attentionDeficit
scope: Global
title: Attention deficit
---

## Description
The Agent dimension 'agent.need.attentionDeficit'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.attentionDeficit)

## Payload
```json
{"path":"agent.need.attentionDeficit","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect"],"label":"Attention deficit","help":"How long she has been present while the man who should be attending to her was not: \u002B5 per unattended beat (watchful, socialize, drinking, the phone, away, or otherwise not with her), x0.8 when he attends (couple-time, a check-in, a conversation with her), floor 0. The crossing gate adds min(deficit / 100 x 0.2, \u002B0.20).","example":"50"}
```
