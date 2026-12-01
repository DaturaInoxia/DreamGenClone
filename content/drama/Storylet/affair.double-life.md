---
kind: Storylet
entryId: affair.double-life
scope: Global
title: The Affair: The double life at home
---

## Description
The double life: the ordinary evening at home that is now a performance. Nothing happens in this beat except the life she is living next to him — and the small cover it takes to keep living it.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act double-life)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027alibi\u0027, {a: wife, b: husband})) and not exists(fact(\u0027excuse-cover\u0027, {a: wife, b: husband}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.manipulativeness / 100) \u002B 10 * (agent(wife).affect.guilt / 100) \u002B 8 * (agent(wife).disposition.discretion / 100), 0, 34)","tags":["agenda:conceal","theme:affair"],"checks":[],"effects":["fact(\u0027excuse-cover\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.guilt, 2)","add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["The ordinary evening at home, and everything about it is now managed: the phone face-down, the answer that is a little too ready, the part of her evening she does not describe. Show the double life as a performance, not as a scene on the phone."],"mustNot":["a confession","he finds out","the other man in this scene","a second encounter"],"stopCondition":"Stop once the ordinary evening has been shown for what it now is.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
