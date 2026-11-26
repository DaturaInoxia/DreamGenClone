---
kind: Storylet
entryId: watch.pretend
scope: Global
title: He says nothing
---

## Description
The concealed watcher's `pretend` response: he knows and acts as if he does not (`hides-knows`, S4).

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 watch.pretend)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027watch-response\u0027, {a: husband, response: \u0027pretend\u0027})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(8 \u002B 14 * (agent(husband).affect.tension / 100) \u002B 8 * (1 - agent(husband).disposition.assertiveness / 100), 0, 30)","tags":["content:watch","agenda:watchful"],"checks":[],"effects":["fact(\u0027hides-knows\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 4)","add(agent(husband).disposition.selfRegard, -2)"],"contract":{"mustInclude":["He knows and shows nothing: he comes back into the room with his face arranged, asks her an ordinary question, and keeps what he saw behind his teeth. Show the ordinary surface and the thing held under it."],"mustNot":["a discovery of the affair the beat did not decide (the watch.confront beat\u0027s own discovery is the exception)","a confession of the affair","the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)","another character touching either of the pair"],"stopCondition":"Stop once the ordinary moment has passed and he has said nothing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
