---
kind: Storylet
entryId: discovery.the-question
scope: Global
title: The question asked
---

## Description
Her husband asks it directly: where she was, who she was with, what the message meant. It is not a conversation any more.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/the-question)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.jealousy \u003E= 0","strength":"1 \u002B agent(husband).affect.jealousy"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife}))) and not exists(fact(\u0027asked\u0027, {a: husband, b: wife})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(6 \u002B 14 * (agent(husband).affect.tension / 100) \u002B 10 * (agent(husband).affect.jealousy / 100) \u002B 8 * (agent(husband).disposition.assertiveness / 100), 0, 34)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027asked\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["He asks it directly - where she was, who she was with, what the message meant - and he waits for the answer in a way that makes the room stop. She has to answer with words."],"mustNot":["physical contact between anyone","undressing","any sexual act","the other man speaking in this beat"],"stopCondition":"Stop when the question is asked and the room is waiting.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
