---
kind: Storylet
entryId: fling.not-telling
scope: Global
title: The Affair: The decision not to tell
---

## Description
The decision not to tell: she is with her husband and the moment to say it passes. This is the fling's turn to concealment — not a lie he catches, but the choice not to speak — and it is the act that makes her available to the discovery branch.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (fling focus act not-telling)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and not exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027fling\u0027})) and (exists(fact(\u0027guilt-suppressed\u0027, {a: wife})) or exists(fact(\u0027emotional-transference\u0027, {a: wife}))) and not exists(fact(\u0027lying-to-husband\u0027, {a: wife, b: husband}))","interest":"clamp(8 \u002B 14 * (agent(wife).disposition.manipulativeness / 100) \u002B 12 * ((100 - agent(wife).disposition.conscience) / 100) \u002B 8 * (agent(wife).affect.guilt / 100), 0, 34)","tags":["agenda:conceal","theme:fling"],"checks":[],"effects":["fact(\u0027lying-to-husband\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.guilt, 4)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["She is with her husband, and the moment to tell him comes and goes: she decides not to. Show the moment \u2014 the opening, the breath, the thing she could say \u2014 and show her not saying it."],"mustNot":["she tells him","he already suspects","a confession","the other man in this scene"],"stopCondition":"Stop once she has decided, and the decision holds.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
