---
kind: Storylet
entryId: facilitate.look-away
scope: Global
title: Look away on purpose
---

## Description
The husband deliberately does not see (`facilitated what=look-away mode=no-watch`): the lightest active act, and the one that costs him tension.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.look-away)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'look-away'}))","interest":"clamp(8 + 20 * (agent(husband).disposition.encouragement / 100) + 8 * (agent(husband).affect.tension / 100), 0, 40)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["add(agent(husband).affect.tension, 3)","add(agent(wife).affect.thrill, 2)","fact('facilitated', {a: husband, b: 'wife', what: 'look-away', mode: 'no-watch'}, channel: 'Private')"],"contract":{"mustInclude":["He is in the room when it starts and he chooses not to see it: the phone he picks up, the window he turns to, the question he asks about tomorrow. Show the choice in his body, and let her notice only that he is not looking."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has turned away and the moment has been let pass.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
