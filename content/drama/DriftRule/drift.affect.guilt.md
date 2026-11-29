---
kind: DriftRule
entryId: drift.affect.guilt
scope: Global
title: drift.affect.guilt
---

## Description
Guilt fades slowly unless something reinforces it.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.affect.guilt)

## Payload
```json
{"owner":"Agent","applies":"true","perHour":["add(agent(self).affect.guilt, -0.1)"]}
```
