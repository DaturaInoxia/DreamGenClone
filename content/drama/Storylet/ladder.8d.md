---
kind: Storylet
entryId: ladder.8d
scope: Global
title: Penetrative: Position changes during penetration
---

## Description
Escalation beat 8d (Penetrative / Position changes during penetration).

## Source
- legacy: ClimaxBeatEntries#8d (Position changes during penetration)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278c\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278d\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Rolling to change who is on top; shifting legs \u2014 wrapped around, spread wide","Flipping from behind \u2014 withdrawing and re-entering at new angle","Her on top riding; from behind with hands on hips"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
