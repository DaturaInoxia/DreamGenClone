---
kind: Storylet
entryId: ladder.7a
scope: Global
title: Oral — Intense: Male performing on female — intense
---

## Description
Escalation beat 7a (Oral — Intense / Male performing on female — intense).

## Source
- legacy: ClimaxBeatEntries#7a (Male performing on female — intense)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276b\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00276b\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276b\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00276b\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277a\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00277a\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277a\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 7)","add(agent(wife).need.intimacy, -4)"],"contract":{"mustInclude":["Relentless tongue on clitoris \u2014 not stopping through her squirming","Fingers thrusting hard; sustained suction with mouth sealed","Her body tensing, sounds escalating; pressing harder through her climax"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":4,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
