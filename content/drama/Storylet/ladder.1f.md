---
kind: Storylet
entryId: ladder.1f
scope: Global
title: Clothed Contact: Groping through clothing
---

## Description
Escalation beat 1f (Clothed Contact / Groping through clothing).

## Source
- legacy: ClimaxBeatEntries#1f (Groping through clothing)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271e\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271f\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Cupping breast or groin through fabric \u2014 feeling the shape","Grabbing buttocks; grinding palm against the hardness","Thigh pressing between legs \u2014 friction and pressure through clothing"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
