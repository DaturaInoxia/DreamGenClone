---
kind: Storylet
entryId: affair.familiarity
scope: Global
title: The Affair: The familiarity that gives them away
---

## Description
The familiarity: the three of them in one room, and the ease between her and the other man is visible — a joke that lands too well, a hand that does not need asking, a look with history in it. This is where the history starts to show, and it is what the discovery branch reads.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act familiarity)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.intimacy \u003E= 0","strength":"1 \u002B agent(other).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife}))","interest":"clamp(8 \u002B 14 * (agent(other).need.intimacy / 100) \u002B 10 * ((100 - agent(wife).disposition.discretion) / 100) \u002B 8 * (agent(husband).disposition.perceptiveness / 100), 0, 32)","tags":["agenda:watchful","theme:affair"],"checks":[],"effects":["fact(\u0027noticed\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(husband).affect.tension, 4)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["The three of them in one room, and the ease between her and the other man is visible: something in how they talk, or a thing one of them hands the other without asking. The husband sees it \u2014 show him seeing it and saying nothing."],"mustNot":["a discovery","he confronts her","a confession","the other man leaving the room"],"stopCondition":"Stop at the moment it shows.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
