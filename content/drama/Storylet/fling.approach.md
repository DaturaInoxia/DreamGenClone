---
kind: Storylet
entryId: fling.approach
scope: Global
title: The Affair: She makes the first move
---

## Description
The approach: she goes to a man she has never had and makes the first move. Nothing between them is established, so the whole beat is the beginning — the decision, the crossing of the room, the words.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (fling focus act approach)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"1 \u002B agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and not exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027fling\u0027})) and not exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 18 * (agent(wife).need.novelty / 100) \u002B 14 * ((100 - agent(wife).disposition.conscience) / 100) \u002B 10 * (agent(wife).disposition.riskTolerance / 100), 0, 40)","tags":["agenda:pursue","theme:fling"],"checks":[],"effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(other).affect.arousal, 2)"],"contract":{"mustInclude":["She goes to a man she has never had and makes the first move \u2014 the decision first, then the crossing of the room, then the words that commit her. Show that this is the beginning: nothing between them has been established yet, and she is the one who starts it."],"mustNot":["any established intimacy between them","the husband noticing","a first kiss already behind them"],"stopCondition":"Stop once she has made the move and he has answered it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
