---
kind: Storylet
entryId: facilitate.retire-early
scope: Global
title: Take himself to bed
---

## Description
The husband removes himself (`facilitated what=retire-early mode=arranged`): the window opens (`opportunity` and an `opportunity-change` with `why=husband-left`).

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.retire-early)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 45","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 45 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027retire-early\u0027}))","interest":"clamp(8 \u002B 22 * (agent(husband).disposition.encouragement / 100) \u002B 8 * (agent(husband).affect.tension / 100), 0, 42)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027retire-early\u0027, mode: \u0027arranged\u0027}, channel: \u0027Private\u0027)","set(dyad(wife, other).opportunity, max(dyad(wife, other).opportunity, 50))","fact(\u0027opportunity-change\u0027, {a: wife, b: other, to: \u0027long\u0027, why: \u0027husband-left\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He goes up, or out, or to the far room, and does it early and without a fuss: a word about being tired, his glass in the sink, the door he does not quite close behind him. Show what leaving costs him and what he does not let either of them see."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he has gone and the room is theirs.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
