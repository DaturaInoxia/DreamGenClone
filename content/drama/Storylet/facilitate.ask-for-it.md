---
kind: Storylet
entryId: facilitate.ask-for-it
scope: Global
title: Ask her for it
---

## Description
The husband says the motive out loud (`facilitated what=ask-for-it mode=asked` AND `encouragement-known`): this is the beat that turns her not-knowing into knowing.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitate.ask-for-it)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 60","strength":"agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003E count(fact(\u0027scene-close\u0027, {a: wife, b: other}))) and agent(husband).disposition.encouragement \u003E= 60 and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027ask-for-it\u0027})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(10 \u002B 26 * (agent(husband).disposition.encouragement / 100) \u002B 8 * (agent(husband).disposition.assertiveness / 100) \u002B 8 * (1 - agent(husband).disposition.discretion / 100), 0, 48)","tags":["content:facilitate","agenda:watchful","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027ask-for-it\u0027, mode: \u0027asked\u0027}, channel: \u0027Private\u0027)","fact(\u0027encouragement-known\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.arousal, 6)"],"contract":{"mustInclude":["He says it out loud, to her: that he wants this, that he wants her to have it, and what it does to him to know she does. Show him getting the words out \u2014 the pause, the glass he puts down \u2014 and show her hearing it. She does not have to agree with it or like it; she only has to understand it."],"mustNot":["a discovery of the affair","a confession of the affair the beat did not decide","her pretending she did not hear it"],"stopCondition":"Stop once he has said it and she has understood what he is telling her.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":12,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
