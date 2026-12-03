---
kind: Storylet
entryId: publicfacade.composed-return.shaken
scope: Global
title: Public facade: she comes back talking, and nearly does not manage it
---

## Description
She walks back into the room where her husband is and picks the conversation up late — a beat behind, a flush she blames on the heat — and carries it off by will. The shaken register of the composed return: her tension and her guilt are what she is holding down, and the front costs her.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composed-return.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"1 \u002B agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and exists(fact(\u0027facade-stepped-aside\u0027, {a: wife})) and not exists(fact(\u0027facade-held\u0027, {a: wife}))","interest":"clamp(6 \u002B 24 * (agent(wife).affect.tension / 100) \u002B 16 * (agent(wife).affect.guilt / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-held\u0027, {a: wife, b: other, how: \u0027she came back talking, a beat late\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, 1)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: she comes back into the room where her husband is and the first sentence comes out a beat late \u2014 she has to reach for the thread, and the flush she blames on the heat is still there. She carries it off by will: the glass, the question about the game, the laugh a half-second behind his. Show the effort and show him not asking, because a wife who is a little flushed from the heat is not a question."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush"],"stopCondition":"Stop when she is back in the conversation and he has not asked, and she has got her breath back.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
