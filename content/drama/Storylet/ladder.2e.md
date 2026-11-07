---
kind: Storylet
entryId: ladder.2e
scope: Global
title: Undressing: Kissing bare skin (lower body)
---

## Description
Escalation beat 2e (Undressing / Kissing bare skin (lower body)).

## Source
- legacy: ClimaxBeatEntries#2e (Kissing bare skin (lower body))

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272d\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272e\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Kissing inner thighs from the knee upward","Kissing hip crease and the line below the navel","Mouth near but not yet touching genitals \u2014 intentional tease"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
