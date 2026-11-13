---
kind: Storylet
entryId: ladder.8g
scope: Global
title: Penetrative: Sustained
---

## Description
Escalation beat 8g (Penetrative / Sustained).

## Source
- legacy: ClimaxBeatEntries#8g (Sustained)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278f\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00278f\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278f\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00278f\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278g\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00278g\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00278g\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 8)","add(agent(wife).need.intimacy, -4)"],"contract":{"mustInclude":["Continuing through her orgasm \u2014 not stopping, keeping rhythm","Changing pace \u2014 slow momentarily then rebuild","Sustaining until /endclimax is submitted"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
