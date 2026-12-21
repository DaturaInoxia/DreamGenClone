---
kind: Storylet
entryId: facilitate.look-away.reluctant
scope: Global
title: Look away on purpose, at a cost
---

## Description
The husband deliberately does not see, the reluctant register (`facilitated what=look-away mode=suggested`): his tension and his humiliation are the reason â€” same beat, same gate, same band as the base look-away.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.look-away.reluctant)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 35","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 35 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027look-away\u0027}))","interest":"clamp(6 \u002B 24 * (agent(husband).affect.tension / 100) \u002B 16 * (agent(husband).disposition.humiliation / 100), 0, 40)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027look-away\u0027, mode: \u0027suggested\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 2)","add(agent(husband).disposition.humiliation, 1)"],"contract":{"mustInclude":["The register is reluctant: he is in the room when it starts and he makes himself not look, because looking would be worse. Show the effort in it: the phone he does not read, the window he stares past, the jaw he has to unclench, the drink he puts down and picks up again. He keeps his back to them and does not leave, and she notices only that he is not looking."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has turned away and the moment has been let pass, and the effort of it is still on him.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
