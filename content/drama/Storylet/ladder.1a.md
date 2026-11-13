---
kind: Storylet
entryId: ladder.1a
scope: Global
title: Clothed Contact: Pre-touch tension
---

## Description
Escalation beat 1a (Clothed Contact / Pre-touch tension).

## Source
- legacy: ClimaxBeatEntries#1a (Pre-touch tension)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00271a\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 1)","add(agent(wife).need.intimacy, -1)"],"contract":{"mustInclude":["Eye contact that lingers past comfort","Noticing each other\u0027s breathing, proximity, warmth","Bodies close without touching \u2014 the charged air between them"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
