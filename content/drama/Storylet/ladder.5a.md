---
kind: Storylet
entryId: ladder.5a
scope: Global
title: Oral — Initial: Male performing on female — first contact
---

## Description
Escalation beat 5a (Oral — Initial / Male performing on female — first contact).

## Source
- legacy: ClimaxBeatEntries#5a (Male performing on female — first contact)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E 0","strength":"agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"agent(other).disposition.receptivity \u003E= 0","renders":true,"order":1}],"preconditions":"together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274d\u0027})) or exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00274d\u0027}))) and (since(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00274d\u0027}), none: 9999) \u003E= 10 or since(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00274d\u0027}), none: 9999) \u003E= 10) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275a\u0027})) and not exists(fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275a\u0027}))","interest":"8 \u002B (agent(wife).need.intimacy - 50) / 2","tags":["ladder","agenda:intimacy"],"checks":[{"id":"crossing","class":"Crossing","subjectRole":"wife","propensity":"0.5","outcomes":[{"id":"cross","effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00275a\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 5)","add(agent(wife).need.intimacy, -3)"],"contract":{"mustInclude":["Kissing from inner thigh upward; first warm breath on her vulva","Broad flat tongue \u2014 first long slow lick, bottom to top, tasting her","Finding the clitoris with the tongue \u2014 first light direct contact"],"mustNot":[]},"endsEncounter":false},{"id":"resist","effects":["fact(\u0027intimacy-attempt\u0027, {a: wife, b: other, code: \u00275a\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":[],"mustNot":["Kissing from inner thigh upward; first warm breath on her vulva","Broad flat tongue \u2014 first long slow lick, bottom to top, tasting her","Finding the clitoris with the tongue \u2014 first light direct contact"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Kissing from inner thigh upward; first warm breath on her vulva","Broad flat tongue \u2014 first long slow lick, bottom to top, tasting her","Finding the clitoris with the tongue \u2014 first light direct contact"],"mustNot":[],"stopCondition":"Stop when the beat is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":40},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
