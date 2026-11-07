---
kind: Storylet
entryId: ladder.1c
scope: Global
title: Clothed Contact: First kiss
---

## Description
Escalation beat 1c (Clothed Contact / First kiss).

## Source
- legacy: ClimaxBeatEntries#1c (First kiss)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271b\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":[],"contract":{"mustInclude":["Hesitant \u2014 barely touching lips, questioning","Pressing firmer \u2014 learning each other\u0027s mouths","Parting lips, first taste; deepening into open-mouthed kissing"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":[],"contract":{"mustInclude":[],"mustNot":["Hesitant \u2014 barely touching lips, questioning","Pressing firmer \u2014 learning each other\u0027s mouths","Parting lips, first taste; deepening into open-mouthed kissing"]},"endsEncounter":false}]}],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271c\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Hesitant \u2014 barely touching lips, questioning","Pressing firmer \u2014 learning each other\u0027s mouths","Parting lips, first taste; deepening into open-mouthed kissing"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
