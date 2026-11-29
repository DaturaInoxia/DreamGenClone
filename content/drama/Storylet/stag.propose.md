---
kind: Storylet
entryId: stag.propose
scope: Global
title: Stag: He proposes the arrangement
---

## Description
Before anything has happened, he says it plainly: he wants her to have another man, with his blessing, and he wants to be part of what it is for her. This is the START of the stag night, not a reaction to it.

## Source
- generated: STAG-COMPLETE (2026-11-23) (stag focus act propose)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.compersion \u003E= 0","strength":"1 \u002B agent(husband).disposition.compersion"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and agent(husband).disposition.compersion \u003E= 45 and agent(husband).disposition.encouragement \u003E= 55 and agent(husband).disposition.humiliation \u003C agent(husband).disposition.compersion and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and not exists(fact(\u0027accepted\u0027, {a: husband, b: wife}))","interest":"clamp(12 \u002B 26 * (agent(husband).disposition.compersion / 100) \u002B 18 * (agent(husband).disposition.encouragement / 100), 0, 48)","tags":["agenda:encourage","content:facilitate","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027encouragement-known\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","fact(\u0027accepted\u0027, {a: husband, b: wife}, channel: \u0027Backstory\u0027)","add(agent(husband).affect.tension, 4)","add(agent(husband).affect.arousal, 4)","add(agent(wife).affect.arousal, 4)"],"contract":{"mustInclude":["He says it plainly to her, before anything has happened: that he wants her to have another man, that it is his blessing and not a betrayal, and that he wants to know what it is for her. Show him getting the words out and show her hearing them. She does not have to answer yet; the proposal is the beat."],"mustNot":["a discovery of an affair","a confession of an affair","male-on-male contact","any humiliation of the husband","a secret or hidden arrangement (this is the open one)","them already in an intimate act (this is before it)"],"stopCondition":"Stop once he has said it plainly and she has heard it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
