---
kind: DimensionDefinition
entryId: agent.betrayalGravity
scope: Global
title: Betrayal gravity
---

## Description
The Agent dimension 'agent.betrayalGravity'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.betrayalGravity)

## Payload
```json
{"path":"agent.betrayalGravity","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect"],"label":"Betrayal gravity","help":"How much of a betrayal her night has reached, 0-100: a touch through clothes 10, undressing 15, her hand on him or his on her 25, fingering 35, a handjob 40, oral 45-50, intercourse 80, any group act 85-95. Below 80 her self-justification is available (\u0027it is not like we had sex\u0027) and damps the guilt to a quarter; at 80\u002B it is unavailable and the guilt lands in full. Her confession and his discovery read it instead of the binary \u0027cheated\u0027. Effect-only: the commit-stage BetrayalPass writes it.","example":"50"}
```
