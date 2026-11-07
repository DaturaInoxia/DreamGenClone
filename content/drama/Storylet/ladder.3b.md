---
kind: Storylet
entryId: ladder.3b
scope: Global
title: Intimate Touch: Male touching female — initial
---

## Description
Escalation beat 3b (Intimate Touch / Male touching female — initial).

## Source
- legacy: ClimaxBeatEntries#3b (Male touching female — initial)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273a\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":[],"contract":{"mustInclude":["First contact \u2014 palm flat, then fingertips tracing outer labia","Parting the labia \u2014 first feel of her wetness","Clitoris found \u2014 first slow circling touch, very light"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":[],"contract":{"mustInclude":[],"mustNot":["First contact \u2014 palm flat, then fingertips tracing outer labia","Parting the labia \u2014 first feel of her wetness","Clitoris found \u2014 first slow circling touch, very light"]},"endsEncounter":false}]}],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00273b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["First contact \u2014 palm flat, then fingertips tracing outer labia","Parting the labia \u2014 first feel of her wetness","Clitoris found \u2014 first slow circling touch, very light"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
