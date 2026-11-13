---
kind: Storylet
entryId: ladder.2d
scope: Global
title: Undressing: Lower body undressing
---

## Description
Escalation beat 2d (Undressing / Lower body undressing).

## Source
- legacy: ClimaxBeatEntries#2d (Lower body undressing)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272c\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00272c\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272c\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00272c\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272d\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00272d\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272d\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 2)","add(agent(wife).need.intimacy, -1)"],"contract":{"mustInclude":["Pants unbuttoned slowly; zipper lowered","Underwear visible \u2014 brief touch through it before removal","Last piece removed \u2014 both fully bare, first look"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":["fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00272d\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":[],"mustNot":["Pants unbuttoned slowly; zipper lowered","Underwear visible \u2014 brief touch through it before removal","Last piece removed \u2014 both fully bare, first look"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Pants unbuttoned slowly; zipper lowered","Underwear visible \u2014 brief touch through it before removal","Last piece removed \u2014 both fully bare, first look"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
