---
kind: Storylet
entryId: facilitate.arrange-to-watch
scope: Global
title: Arrange to watch
---

## Description
The husband arranges a vantage point (`facilitated what=arrange-to-watch mode=watched`), gated on `disposition.voyeurism >= 55` or the accepted knowledge step (`accepted`).

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.arrange-to-watch)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 45","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 45 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027arrange-to-watch\u0027})) and (agent(husband).disposition.voyeurism \u003E= 55 or exists(fact(\u0027accepted\u0027, {a: husband, b: wife}))) and exists(fact(\u0027offer-answered\u0027, {a: other, b: wife, answer: \u0027accepted\u0027}))","interest":"clamp(10 \u002B 22 * (agent(husband).disposition.voyeurism / 100) \u002B 14 * (agent(husband).disposition.encouragement / 100), 0, 46)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027arrange-to-watch\u0027, mode: \u0027watched\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He arranges it so that he can see: the chair already turned, the door left a hand\u0027s width open, the light behind him off. Show him choosing the angle and settling into it, and show that neither of them is performing for him \u2014 he is watching what they do when they forget him."],"mustNot":["a discovery of the affair","a confession of the affair","the wife or the other man seeing or hearing about this act before the beat lets them","another character touching either of the pair"],"stopCondition":"Stop once he is in position and watching, still unseen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
