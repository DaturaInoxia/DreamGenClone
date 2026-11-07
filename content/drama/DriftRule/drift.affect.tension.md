---
kind: DriftRule
entryId: drift.affect.tension
scope: Global
title: drift.affect.tension
---

## Description
Tension eases when nothing sustains it.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.affect.tension)

## Payload
```json
{"owner":"Agent","applies":"true","perHour":["add(agent(self).affect.tension, -2)"]}
```
