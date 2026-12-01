---
kind: Storylet
entryId: humiliate.serve-them
scope: Global
title: Cuckold: He serves them
---

## Description
Extreme humiliation: she makes him serve the two of them while they are at it — the drinks, the towel, the door held, his place at the side of the bed rather than on it. The degradation is the service, not the watching.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act serve-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 56 and (agent(husband).disposition.humiliation - agent(husband).disposition.compersion) \u003E= 30 and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027extreme\u0027, what: \u0027serve-them\u0027})) and exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027}))","interest":"clamp(10 \u002B 16 * (agent(wife).disposition.assertiveness / 100) \u002B 22 * (agent(husband).disposition.humiliation / 100) \u002B 8 * (agent(wife).disposition.selfRegard / 100), 0, 48)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027extreme\u0027, what: \u0027serve-them\u0027}, channel: \u0027Private\u0027)","add(agent(husband).disposition.humiliation, 3)","add(agent(husband).disposition.selfRegard, -2)","add(agent(wife).affect.thrill, 2)","add(agent(other).affect.arousal, 2)"],"contract":{"mustInclude":["She gives him things to do for the two of them and he does them: fetch, hold, kneel, hand it over \u2014 a servant in the room where she is with the other man. Show the task and the doing of it, and show that nobody thanks him for any of it."],"mustNot":["the husband touching her sexually","the husband being invited onto the bed","the other man touching the husband","the husband refusing","a discovery"],"stopCondition":"Stop once he has served them and been given nothing back.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
