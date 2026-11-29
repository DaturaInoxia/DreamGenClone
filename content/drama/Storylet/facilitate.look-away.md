---
kind: Storylet
entryId: facilitate.look-away
scope: Global
title: Look away on purpose
---

## Description
The husband deliberately does not see (`facilitated what=look-away mode=suggested`): the lightest active act, and the one that costs him tension.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.look-away)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 35","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 35 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027look-away\u0027}))","interest":"clamp(8 \u002B 20 * (agent(husband).disposition.encouragement / 100) \u002B 8 * (agent(husband).affect.tension / 100), 0, 40)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027look-away\u0027, mode: \u0027suggested\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(wife).affect.thrill, 4)"],"contract":{"mustInclude":["He is in the room when it starts and he chooses not to see it: the phone he picks up, the window he turns to, the question he asks about tomorrow. Show the choice in his body, and let her notice only that he is not looking."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has turned away and the moment has been let pass.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
