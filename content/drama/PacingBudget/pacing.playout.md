---
kind: PacingBudget
entryId: pacing.playout
scope: Global
title: PlayOut â€” up to 32 beats, one stage each
---

## Description
The encounter played out at its smallest steps: up to 32 beats with one stage each. Thirty-two beats is not eight hours â€” a 30-minute encounter is 30 minutes however many beats it is cut into.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.1(c) / C.2)

## Payload
```json
{"mode":"PlayOut","targetBeats":{"min":8,"max":32},"stagesPerBeat":{"min":1,"max":1},"density":"Scene","wordScale":0.75}
```
