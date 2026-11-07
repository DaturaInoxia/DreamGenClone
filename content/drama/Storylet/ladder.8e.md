---
kind: Storylet
entryId: ladder.8e
scope: Global
title: Penetrative: Building intensity
---

## Description
Escalation beat 8e (Penetrative / Building intensity).

## Source
- legacy: ClimaxBeatEntries#8e (Building intensity)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278d\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278e\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Faster, harder \u2014 urgency increasing, deeper thrusts","Adding manual stimulation \u2014 finger on clitoris during penetration","Audible skin and wet sounds; furniture shifting"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
