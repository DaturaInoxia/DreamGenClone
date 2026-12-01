---
kind: Storylet
entryId: affair.meets-again
scope: Global
title: The Affair: Meeting again
---

## Description
The routine: they meet again, and this is not a beginning. The beat is the ease of people who have done this before — where, how, the thing they do every time — and it is the act that makes the dyad's history visible in the night's furniture.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act meets-again)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, scene: world.scene.number}))","interest":"clamp(8 \u002B 16 * (agent(wife).need.sexual / 100) \u002B 12 * (agent(wife).disposition.manipulativeness / 100) \u002B 10 * (agent(other).need.intimacy / 100), 0, 44)","tags":["agenda:intimacy","theme:affair"],"checks":[],"effects":["fact(\u0027stepped-out\u0027, {a: wife, b: other, how: \u0027unnoticed\u0027}, channel: \u0027Public\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272b\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 3)","add(agent(other).affect.arousal, 2)"],"contract":{"mustInclude":["They meet again and it is a ROUTINE: no first time, no negotiation, no getting to know each other. Show the ease of people who have done this before \u2014 the place they go, the way they start, the thing that needs no saying."],"mustNot":["a first time","she is new to him or he to her","they have to negotiate it","the husband in this scene"],"stopCondition":"Stop once the routine has played: the meeting is the beat, not its outcome.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
