---
kind: Storylet
entryId: humiliate.admit-it
scope: Global
title: Cuckold: He tells her he wants it
---

## Description
He says it to her, with no other man there: that he wants to be left out of it — to wait, to listen, to be sent away — and that it is what he wants rather than something he is putting up with. This is the family's own disclosure: it is the beat that tells her, so the deliberate register becomes playable.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act admit-it)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.humiliation \u003E= 0","strength":"1 \u002B agent(husband).disposition.humiliation"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and together(husband, wife) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and not exists(fact(\u0027facilitated\u0027, {a: husband, what: \u0027admit-it\u0027}))","interest":"clamp(10 \u002B 26 * (agent(husband).disposition.humiliation / 100) \u002B 10 * (1 - agent(husband).disposition.compersion / 100) \u002B 8 * (1 - agent(husband).disposition.encouragement / 100), 0, 48)","tags":["agenda:couple-time","content:facilitate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027facilitated\u0027, {a: husband, b: \u0027wife\u0027, what: \u0027admit-it\u0027, mode: \u0027asked\u0027}, channel: \u0027Private\u0027)","fact(\u0027encouragement-known\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 8)","add(agent(husband).affect.arousal, 6)","add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.guilt, -4)"],"contract":{"mustInclude":["He says it to her plainly, in the room: that he wants to be left out of it, that he wants her to have this and to keep him outside it. Show the cost of saying it \u2014 the pause, the thing he does not dress up \u2014 and show that he cannot take it back once she has heard it. She does not have to want it, like it or agree; she only has to know it."],"mustNot":["a discovery of an affair","a confession of an affair he is not admitting","the other man in this beat","any humiliation yet (this is the admission, not the act)","her agreeing on his behalf"],"stopCondition":"Stop once he has said it and she has understood what he is telling her.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
