---
kind: Storylet
entryId: affair.cover-story
scope: Global
title: The Affair: The cover story
---

## Description
The alibi: he asks where she was, and she gives him a story. It is the fact the affair spends the night testing — the near-miss, a receipt, his question all contradict it or leave it standing.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act cover-story)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027intimacy-step\u0027, {a: wife})) and not exists(fact(\u0027alibi\u0027, {a: wife, b: husband}))","interest":"clamp(8 \u002B 16 * (agent(wife).disposition.manipulativeness / 100) \u002B 12 * (agent(wife).disposition.discretion / 100) \u002B 8 * ((100 - agent(wife).disposition.guiltProneness) / 100), 0, 40)","tags":["agenda:conceal","theme:affair"],"checks":[],"effects":["fact(\u0027alibi\u0027, {a: wife, b: husband, what: \u0027the drive home took longer than she thought\u0027}, channel: \u0027Private\u0027)","milestone(\u0027arc.affair\u0027, \u0027lie\u0027)","add(agent(wife).affect.tension, 2)","add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["He asks where she was, and she gives him a story. Say the story plainly, to his face, and let him take it or let it sit between them \u2014 the beat is the alibi, not its collapse."],"mustNot":["the truth","a confession","he disbelieves her in this beat","the other man in this scene"],"stopCondition":"Stop once the story has been told.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
