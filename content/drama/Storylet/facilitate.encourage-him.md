---
kind: Storylet
entryId: facilitate.encourage-him
scope: Global
title: Tell him it's all right
---

## Description
The husband gives the other man permission (`facilitated what=encourage-him mode=suggested`); it raises the other man's pursuit and never tells her.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.encourage-him)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 55","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(other) and together(husband, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 55 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027encourage-him\u0027}))","interest":"clamp(10 \u002B 24 * (agent(husband).disposition.encouragement / 100) \u002B 8 * (agent(husband).disposition.compersion / 100), 0, 46)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027encourage-him\u0027, mode: \u0027suggested\u0027}, channel: \u0027Private\u0027)","add(agent(other).drive.pursuit, 4)","add(agent(husband).affect.arousal, 3)"],"contract":{"mustInclude":["He says it to the other man, not to her: a hand on the shoulder, a joke that gives permission, an ordinary sentence with the door left open in it \u2014 \u0027she\u0027s had a long week\u0027, \u0027don\u0027t let me keep you both\u0027. Show the permission land, and show her not being told about it."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once the permission has been given and nothing has been said to her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
