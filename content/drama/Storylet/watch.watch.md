---
kind: Storylet
entryId: watch.watch
scope: Global
title: He keeps watching
---

## Description
The concealed watcher's `watch` response: he stays hidden and keeps looking (S4).

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 watch.watch)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027watch-response\u0027, {a: husband, response: \u0027watch\u0027})) and exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(6 \u002B 12 * (agent(husband).disposition.voyeurism / 100) \u002B 8 * (agent(husband).affect.arousal / 100), 0, 30)","tags":["content:watch","agenda:watchful"],"checks":[],"effects":["add(agent(husband).affect.arousal, 2)","add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["He stays in the dark and keeps looking: show what he sees from where he is, and the effort of not moving. He is not seen, and neither of them turns toward him."],"mustNot":["a discovery of the affair the beat did not decide (the watch.confront beat\u0027s own discovery is the exception)","a confession of the affair","the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)","another character touching either of the pair"],"stopCondition":"Stop while he is still hidden and still watching.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
