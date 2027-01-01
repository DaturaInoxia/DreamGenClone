---
kind: Storylet
entryId: facilitate.look-away.eager
scope: Global
title: Look away on purpose, and be glad to
---

## Description
The husband deliberately does not see, the eager register (`facilitated what=look-away mode=no-watch`): his compersion and the marriage's love are the reason â€” same beat, same gate, same band as the base look-away.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.look-away.eager)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'look-away'}))","interest":"clamp(6 + 24 * (agent(husband).disposition.compersion / 100) + 16 * (dyad(husband, wife).love / 100), 0, 40)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["add(agent(husband).affect.tension, 3)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.arousal, 2)","fact('facilitated', {a: husband, b: 'wife', what: 'look-away', mode: 'no-watch'}, channel: 'Private')"],"contract":{"mustInclude":["The register is eager: he is in the room when it starts and he turns away on purpose, and the turning away is a relief rather than a shield — he is glad she is having this, and glad not to be the one she has to manage while she does. Show him finding something to do with himself and doing it easily: the phone, the window, a question about tomorrow that he actually wants answered. She notices only that he is not looking."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has turned away and the moment has been let pass, and nobody has been embarrassed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
