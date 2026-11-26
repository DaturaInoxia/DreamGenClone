---
kind: Storylet
entryId: fling.aftermath
scope: Global
title: The Affair: The morning after that means nothing, or everything
---

## Description
The aftermath: the two of them afterwards, the encounter over. It means nothing — she puts it away and takes the guilt out of it — or it means everything, and she is more moved than the night allowed for. The check reads her own guilt-proneness; either branch records the arc's morning-after.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (fling focus act aftermath)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and not exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027fling\u0027})) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and beats_since(fact(\u0027intimacy-step\u0027, {a: wife, b: other}), none: 999) \u003E= 1 and not exists(fact(\u0027emotional-transference\u0027, {a: wife, b: other})) and not exists(fact(\u0027guilt-suppressed\u0027, {a: wife}))","interest":"clamp(8 \u002B 16 * (agent(wife).affect.thrill / 100) \u002B 12 * (agent(wife).need.novelty / 100), 0, 34)","tags":["agenda:conceal","theme:fling"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"clamp(agent(wife).disposition.guiltProneness / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027guilt-suppressed\u0027, {a: wife}, channel: \u0027Private\u0027)","milestone(\u0027arc.affair\u0027, \u0027morning-after\u0027)","add(agent(wife).affect.guilt, -2)","add(agent(wife).affect.thrill, 1)"],"contract":{"mustInclude":["it means nothing more than what it was: she puts it away, and the putting away is the beat","the encounter is over and the day goes on"],"mustNot":["a second encounter in the same beat","a confession to the husband","a promise about the future"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027emotional-transference\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","milestone(\u0027arc.affair\u0027, \u0027morning-after\u0027)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["it means more than she expected, and she cannot put it away","the encounter is over and she is still in it"],"mustNot":["a second encounter in the same beat","a confession to the husband","a promise about the future"]},"endsEncounter":false}]}],"effects":["add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The two of them afterwards, the encounter over: the room, the light, the ordinary world coming back. The beat must land on what the night meant \u2014 and on the fact that nobody has been told."],"mustNot":["a second encounter in the same beat","a confession to the husband","a promise about the future"],"stopCondition":"Stop once the aftermath has landed on one meaning.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
