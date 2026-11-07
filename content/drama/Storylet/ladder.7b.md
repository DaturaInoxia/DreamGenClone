---
kind: Storylet
entryId: ladder.7b
scope: Global
title: Oral — Intense: Female performing on male — intense
---

## Description
Escalation beat 7b (Oral — Intense / Female performing on male — intense).

## Source
- legacy: ClimaxBeatEntries#7b (Female performing on male — intense)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277a\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Deeper, faster \u2014 mouth and hand in tandem, suction tight","Feeling him pulse; his hips lifting toward her mouth","Edging \u2014 pulling off before he peaks, then resuming; no male climax yet"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":4,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
