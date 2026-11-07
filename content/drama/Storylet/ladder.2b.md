---
kind: Storylet
entryId: ladder.2b
scope: Global
title: Undressing: Tops fully removed
---

## Description
Escalation beat 2b (Undressing / Tops fully removed).

## Source
- legacy: ClimaxBeatEntries#2b (Tops fully removed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272a\u0027}))","interest":"10","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":[],"contract":{"mustInclude":["Shirt removed \u2014 the look that comes after","Bra unhooked \u2014 moment of pause before it falls","First full view of each other\u0027s bare upper bodies"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":[],"contract":{"mustInclude":[],"mustNot":["Shirt removed \u2014 the look that comes after","Bra unhooked \u2014 moment of pause before it falls","First full view of each other\u0027s bare upper bodies"]},"endsEncounter":false}]}],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["Shirt removed \u2014 the look that comes after","Bra unhooked \u2014 moment of pause before it falls","First full view of each other\u0027s bare upper bodies"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
