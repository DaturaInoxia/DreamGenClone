---
kind: Storylet
entryId: ladder.4d
scope: Global
title: Sustained Manual: Double stimulation
---

## Description
Escalation beat 4d (Sustained Manual / Double stimulation).

## Source
- legacy: ClimaxBeatEntries#4d (Double stimulation)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274c\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274d\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Fingers inside and mouth on nipples","Hand on clitoris and mouth on her neck simultaneously","Hand on penis and mouth on his chest at the same time"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
