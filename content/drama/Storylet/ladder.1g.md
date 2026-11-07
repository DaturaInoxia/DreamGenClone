---
kind: Storylet
entryId: ladder.1g
scope: Global
title: Clothed Contact: Pressing / pinning
---

## Description
Escalation beat 1g (Clothed Contact / Pressing / pinning).

## Source
- legacy: ClimaxBeatEntries#1g (Pressing / pinning)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271f\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271g\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Pressed against wall or pinned on a bed \u2014 weight and hold","Pulled into lap; grinding while still clothed","One person above, one below \u2014 bodies fully in contact"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
