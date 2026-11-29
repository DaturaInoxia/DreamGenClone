---
kind: DriftRule
entryId: drift.affect.intoxication
scope: Global
title: drift.affect.intoxication
---

## Description
Drink wears off over the evening.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.affect.intoxication)

## Payload
```json
{"owner":"Agent","applies":"true","perHour":["add(agent(self).affect.intoxication, -5)"]}
```
