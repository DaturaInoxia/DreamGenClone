---
kind: Storylet
entryId: ladder.4b
scope: Global
title: Sustained Manual: Sustained fingering
---

## Description
Escalation beat 4b (Sustained Manual / Sustained fingering).

## Source
- legacy: ClimaxBeatEntries#4b (Sustained fingering)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274a\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Consistent rhythm \u2014 fingers curling to hit the spot every stroke","Thumb circling clitoris in matching rhythm","Feeling her tighten and tremble; edging before orgasm"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
