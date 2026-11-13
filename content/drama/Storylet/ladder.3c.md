---
kind: Storylet
entryId: ladder.3c
scope: Global
title: Intimate Touch: Reciprocal simultaneous touching
---

## Description
Escalation beat 3c (Intimate Touch / Reciprocal simultaneous touching).

## Source
- legacy: ClimaxBeatEntries#3c (Reciprocal simultaneous touching)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273b\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00273b\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273b\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00273b\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273c\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00273c\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273c\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 3)","add(agent(wife).need.intimacy, -2)"],"contract":{"mustInclude":["Both reaching for each other at the same time","Adjusting bodies so both can reach comfortably","Her hand on him while his fingers work on her \u2014 independent rhythms"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
