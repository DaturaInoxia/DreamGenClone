---
kind: Storylet
entryId: watch.join
scope: Global
title: He steps out of the dark
---

## Description
The concealed watcher's `join` response: the pair take him in (`consensual-contact`, concealment released).

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 watch.join)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027watch-response\u0027, {a: husband, response: \u0027join\u0027})) and not exists(fact(\u0027consensual-contact\u0027, {a: husband})) and exists(fact(\u0027concealed\u0027, {agent: husband, cover: \u0027dark\u0027}))","interest":"clamp(6 \u002B 16 * (agent(husband).disposition.compersion / 100) \u002B 8 * (agent(husband).affect.arousal / 100), 0, 34)","tags":["content:watch","agenda:watchful"],"checks":[],"effects":["fact(\u0027concealed\u0027, {agent: husband, cover: \u0027none\u0027}, channel: \u0027Private\u0027)","fact(\u0027noticed\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","fact(\u0027consensual-contact\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.arousal, 12)","add(agent(husband).affect.tension, -6)"],"contract":{"mustInclude":["He steps out of the dark and lets them see him, and they do not stop: show the moment they see him and what they do next, and let the invitation be theirs. No one is surprised into a discovery; no one is refused."],"mustNot":["a discovery of the affair the beat did not decide (the watch.confront beat\u0027s own discovery is the exception)","a confession of the affair","the pair seeing or hearing the concealed watcher before the beat lets them (until then he is not on the page)","another character touching either of the pair"],"stopCondition":"Stop once he is out of the dark and has been taken in.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
