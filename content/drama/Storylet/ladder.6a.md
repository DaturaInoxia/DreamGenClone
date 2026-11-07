---
kind: Storylet
entryId: ladder.6a
scope: Global
title: Oral — Building: Male performing on female — building
---

## Description
Escalation beat 6a (Oral — Building / Male performing on female — building).

## Source
- legacy: ClimaxBeatEntries#6a (Male performing on female — building)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275b\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00276a\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Rhythm established \u2014 flat tongue alternating with pointed tip on the clitoris","Suction: pulling clitoris into mouth, rhythmic in-and-out with lips","Fingers joining \u2014 curling inside while tongue works the clitoris"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":4,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
