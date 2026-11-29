---
kind: Storylet
entryId: watch.confront
scope: Global
title: Caught at the finish
---

## Description
The concealed watcher's `confront` response, and path (vi): a `finish` and a `discovered` on the same beat, closed on interruption.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 watch.confront)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027watch-response\u0027, {a: husband, response: \u0027confront\u0027})) and present(husband) and together(husband, wife) and present(other) and together(wife, other) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, scene: world.scene.number})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(10 \u002B 18 * (agent(husband).affect.jealousy / 100) \u002B 10 * (agent(husband).affect.tension / 100), 0, 44)","tags":["content:watch","agenda:watchful"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027none\u0027}, channel: \u0027Private\u0027)","fact(\u0027finish\u0027, {a: wife, b: other, place: \u0027On Thighs\u0027, act: \u0027grinding\u0027, willingness: \u0027will\u0027}, channel: \u0027Public\u0027)","fact(\u0027discovered\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(wife).affect.tension, 20)","add(agent(other).affect.tension, 12)","add(agent(husband).affect.jealousy, 12)","add(agent(husband).affect.tension, 16)"],"contract":{"mustInclude":["The finish and the discovery are the same moment: she is a second from coming apart when he is there, out of the dark, watching her finish. Show the release and show that he saw it. Nobody explains, nobody runs, and the encounter is over the instant it lands."],"mustNot":["a discovery of the affair the beat did not decide (the watch.confront beat\u0027s own discovery is the exception)","a confession of the affair","the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)","another character touching either of the pair"],"stopCondition":"Stop at the moment he is seen and she is finished; the encounter does not continue.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
