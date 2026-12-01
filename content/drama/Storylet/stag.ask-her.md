---
kind: Storylet
entryId: stag.ask-her
scope: Global
title: Stag: He asks her for it
---

## Description
He says it out loud: he wants her to have the other man, with his blessing, tonight. It is a proposal, not a permission — she can say no, and he has to hear the answer.

## Source
- generated: STAG-COMPLETE (2026-11-23) (stag focus act ask-her)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.encouragement \u003E= 0","strength":"1 \u002B agent(husband).disposition.encouragement"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.encouragement \u003E= 60 and agent(husband).disposition.compersion \u003E= 40 and agent(husband).disposition.humiliation \u003C agent(husband).disposition.compersion and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027ask-her\u0027}))","interest":"clamp(10 \u002B 24 * (agent(husband).disposition.encouragement / 100) \u002B 10 * (agent(husband).disposition.compersion / 100) \u002B 6 * (1 - agent(husband).disposition.jealousy / 100), 0, 46)","tags":["agenda:encourage","content:facilitate","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027accepted\u0027, {a: husband, b: wife}, channel: \u0027Backstory\u0027)","add(agent(husband).affect.arousal, 3)","add(agent(husband).affect.tension, 2)","add(agent(wife).affect.arousal, 2)","add(agent(wife).affect.guilt, -1)"],"contract":{"mustInclude":["He says it to her plainly: that he wants this, that he wants her to have it, and that it is the two of them deciding rather than something she does to him. Show him getting the words out, and show her answer \u2014 she may want it, she may hesitate, she may say no. The arrangement is only real once both of them have spoken."],"mustNot":["a discovery of an affair","a confession of an affair","male-on-male contact","any humiliation of the husband","a secret or hidden arrangement (this is the open one)","them already in an intimate act (this is the proposal, before it)"],"stopCondition":"Stop once he has asked and she has answered.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
