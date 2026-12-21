---
kind: DimensionDefinition
entryId: agent.disposition.acceptance
scope: Global
title: Acceptance
---

## Description
The Agent dimension 'agent.disposition.acceptance'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.acceptance)

## Payload
```json
{"path":"agent.disposition.acceptance","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect"],"label":"Acceptance","help":"How far he has travelled from not knowing to arranging it: 0-14 unaware, 15-24 suspects, 25-44 knows (shocked), 45-64 tolerates, 65-79 accepts, 80-94 encourages, 95-100 arranges. Evidence moves him (\u002B15 a near miss, \u002B30 a discovery, \u002B5 a beat once he knows); his jealousy caps how far (\u003E=70 stops at suspects, 40-69 at knows, 20-39 at tolerates) and compersion (\u003E=40) lets him reach arranges. Effect-only: the commit-stage acceptance pass writes it.","example":"50"}
```
