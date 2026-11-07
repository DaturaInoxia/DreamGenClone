---
kind: Storylet
entryId: ladder.1b
scope: Global
title: Clothed Contact: First contact (clothed)
---

## Description
Escalation beat 1b (Clothed Contact / First contact (clothed)).

## Source
- legacy: ClimaxBeatEntries#1b (First contact (clothed))

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271a\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00271b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Deliberate hand brush \u2014 fingertips on forearm or shoulder","Cupping the side of the face, thumb tracing the jawline","Tension of the first intentional touch through fabric"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
