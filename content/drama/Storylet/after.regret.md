---
kind: Storylet
entryId: after.regret
scope: Global
title: Aftermath: He regrets it
---

## Description
The husband's side of the aftermath, the other way: his humiliation is above his compersion, and what he thought he wanted has left him with something he cannot unsee. It raises his tension and lowers the couple's trust â€” the marriage is worse off for the night â€” and it is the exact complement of glad: the two can never both be eligible on one state.

## Source
- generated: EROTIC-ARC PHASE 2 (2026-12-02) (the aftermath family's regret beat)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"1 \u002B agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and present(wife) and present(husband) and together(husband, wife) and not together(other, wife) and (agent(husband).disposition.humiliation \u003E agent(husband).disposition.compersion) and not exists(fact(\u0027aftermath\u0027, {a: wife, kind: \u0027regret\u0027}))","interest":"clamp(10 \u002B 24 * (agent(husband).disposition.humiliation / 100) \u002B 10 * (agent(husband).affect.tension / 100), 0, 44)","tags":["aftermath","agenda:couple-time"],"checks":[],"effects":["fact(\u0027aftermath\u0027, {a: wife, b: husband, kind: \u0027regret\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(dyad(husband, wife).trust, -2)"],"contract":{"mustInclude":["He regrets it, and the page shows him knowing it: the night is over, the husband and wife are together again, and what he thought he wanted has left him with something he cannot unsee. The regret arrives in his body before he says a word about it to her."],"mustNot":["a new sexual act beginning (this is the aftermath)","the other man in this room (the beat is the couple\u0027s)","an accusation she has to answer (this is his regret, not a scene)","a discovery or a confession of an affair","male-on-male contact"],"stopCondition":"Stop once the regret has landed and she has seen it in him.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
