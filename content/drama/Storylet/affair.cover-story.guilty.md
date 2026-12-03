---
kind: Storylet
entryId: affair.cover-story.guilty
scope: Global
title: The Affair: The cover story, and it costs her
---

## Description
The alibi, in the guilty register: he asks where she was and she gives him a story, and she hears herself doing it. Her guilt and her conscience are the reason the lie is nearly not told at all.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act cover-story.guilty)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027intimacy-step\u0027, {a: wife})) and not exists(fact(\u0027alibi\u0027, {a: wife, b: husband}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.guilt / 100) \u002B 14 * (agent(wife).disposition.conscience / 100), 0, 40)","tags":["agenda:conceal","theme:affair"],"checks":[],"effects":["fact(\u0027alibi\u0027, {a: wife, b: husband, what: \u0027the drive home took longer than she thought\u0027}, channel: \u0027Private\u0027)","milestone(\u0027arc.affair\u0027, \u0027lie\u0027)","add(agent(wife).affect.tension, 2)","add(agent(husband).affect.tension, 1)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["He asks where she was, and she gives him a story \u2014 and the register is guilty: she hears herself doing it and the words cost her, and there is a half-beat where she nearly says the true thing instead. Say the story to his face, with the pause in it and the place where she does not meet his eyes. The beat is the alibi, not its collapse."],"mustNot":["the truth","a confession","he disbelieves her in this beat","the other man in this scene"],"stopCondition":"Stop once the story has been told.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
