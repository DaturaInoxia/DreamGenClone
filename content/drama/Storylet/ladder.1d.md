---
kind: Storylet
entryId: ladder.1d
scope: Global
title: Clothed Contact: Kissing elsewhere (clothed)
---

## Description
Escalation beat 1d (Clothed Contact / Kissing elsewhere (clothed)).

## Source
- legacy: ClimaxBeatEntries#1d (Kissing elsewhere (clothed))

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271c\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271d\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Jawline, neck, below the ear \u2014 light then sucking","Trail of kisses along the throat","Nipping the earlobe; breath moving over skin"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
