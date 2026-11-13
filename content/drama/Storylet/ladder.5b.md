---
kind: Storylet
entryId: ladder.5b
scope: Global
title: Oral — Initial: Female performing on male — first contact
---

## Description
Escalation beat 5b (Oral — Initial / Female performing on male — first contact).

## Source
- legacy: ClimaxBeatEntries#5b (Female performing on male — first contact)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275a\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275a\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275a\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275a\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275b\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275b\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275b\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 5)","add(agent(wife).need.intimacy, -3)"],"contract":{"mustInclude":["Kissing along the shaft; first broad-tongue lick from base to tip","Tongue circling the head; tasting pre-cum","Lips sealing around the head \u2014 first suction, tongue swirling"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":["fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275b\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":[],"mustNot":["Kissing along the shaft; first broad-tongue lick from base to tip","Tongue circling the head; tasting pre-cum","Lips sealing around the head \u2014 first suction, tongue swirling"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Kissing along the shaft; first broad-tongue lick from base to tip","Tongue circling the head; tasting pre-cum","Lips sealing around the head \u2014 first suction, tongue swirling"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
