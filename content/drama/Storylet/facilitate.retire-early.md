---
kind: Storylet
entryId: facilitate.retire-early
scope: Global
title: Take himself to bed
---

## Description
The husband removes himself (`facilitated what=retire-early mode=no-watch`): the window opens (`opportunity` and an `opportunity-change` with `why=husband-left`).

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.retire-early)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"(agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50)","strength":"max(agent(husband).disposition.compersion, agent(husband).disposition.encouragement)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact('intimacy-step', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other})) or count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other}))) and (agent(husband).disposition.compersion >= 50 or agent(husband).disposition.encouragement >= 50) and not exists(fact('facilitated', {a: husband, what: 'retire-early'}))","interest":"clamp(8 + 22 * (agent(husband).disposition.encouragement / 100) + 8 * (agent(husband).affect.tension / 100), 0, 42)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 50))","fact('opportunity-change', {a: wife, b: other, to: 'long', why: 'husband-left', scene: world.scene.number}, channel: 'Private')","add(agent(husband).affect.tension, 2)","fact('facilitated', {a: husband, b: 'wife', what: 'retire-early', mode: 'no-watch'}, channel: 'Private')","withdraw('husband', 'bedroom')"],"contract":{"mustInclude":["He goes up, or out, or to the far room, and does it early and without a fuss: a word about being tired, his glass in the sink, the door he does not quite close behind him. Show what leaving costs him and what he does not let either of them see."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has gone and the room is theirs.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
