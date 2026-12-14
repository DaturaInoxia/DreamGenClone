---
kind: Storylet
entryId: affair.near-miss
scope: Global
title: The Affair: The excuse is tested
---

## Description
The near-miss where the excuse is tested: something does not fit â€” he presses her, a friend says the wrong thing, the timeline slips â€” and the cover story either holds or it does not. This is the act the alibi exists for.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act near-miss)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.discretion \u003E= 0","strength":"1 \u002B agent(wife).disposition.discretion"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027alibi\u0027, {a: wife, b: husband})) and not exists(fact(\u0027alibi-believed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027alibi-doubted\u0027, {a: husband, b: wife}))","interest":"clamp(8 \u002B 14 * (agent(wife).affect.tension / 100) \u002B 12 * (agent(wife).disposition.discretion / 100) \u002B 8 * (agent(husband).disposition.perceptiveness / 100), 0, 34)","tags":["agenda:conceal","theme:affair"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"clamp(0.50 * (agent(husband).disposition.perceptiveness / 100) \u002B 0.30 * (agent(husband).affect.jealousy / 100) \u002B 0.20 * ((100 - agent(wife).disposition.discretion) / 100), 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027alibi-doubted\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","fact(\u0027husband-stance\u0027, {a: husband, b: wife, stance: \u0027suspects\u0027, source: \u0027prose\u0027, knownToWife: \u0027true\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.jealousy, 3)"],"contract":{"mustInclude":["the story does not hold: he hears the gap in it and does not let it go","he does not accuse her \u2014 he doubts her, and the doubt stays"],"mustNot":["a new lie invented in this beat","a confession","a discovery in this beat"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027alibi-believed\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, -1)"],"contract":{"mustInclude":["the story holds: he takes it, and the moment passes","she is believed, and being believed is its own charge"],"mustNot":["a new lie invented in this beat","a confession","a discovery in this beat"]},"endsEncounter":false}]}],"effects":["add(agent(wife).affect.tension, 3)"],"contract":{"mustInclude":["The story is tested: he presses her on a detail, or someone says something that does not fit, and the beat must show the test \u2014 the question, the pause, the answer she has to reach for. Do not decide whether he believes her; the dice have."],"mustNot":["a new lie invented in this beat","a confession","a discovery in this beat"],"stopCondition":"Stop at the test.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
