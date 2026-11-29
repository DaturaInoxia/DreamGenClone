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
{"owner":"Agent","applies":"true","perHour":["add(agent(self).affect.tension, -0.15 * (agent(self).affect.tension - (10 + 0.30 * agent(self).disposition.conscience + 0.30 * agent(self).disposition.attachment + 0.20 * agent(self).disposition.boundaryFirmness)))"]}
```
