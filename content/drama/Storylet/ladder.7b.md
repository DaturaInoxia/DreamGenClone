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
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277a\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00277a\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277a\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00277a\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277b\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00277b\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00277b\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 7)","add(agent(wife).need.intimacy, -4)"],"contract":{"mustInclude":["Deeper, faster \u2014 mouth and hand in tandem, suction tight","Feeling him pulse; his hips lifting toward her mouth","Edging \u2014 pulling off before he peaks, then resuming; no male climax yet"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":4,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
