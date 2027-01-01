---
kind: Storylet
entryId: publicfacade.composed-return.shaken
scope: Global
title: Public facade: she comes back talking, and nearly does not manage it
---

## Description
She walks back into the room where her husband is and picks the conversation up late â€” a beat behind, a flush she blames on the heat â€” and carries it off by will. The shaken register of the composed return: her tension and her guilt are what she is holding down, and the front costs her.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composed-return.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension >= 0","strength":"1 + agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and together(wife, husband) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and exists(fact('facade-stepped-aside', {a: wife})) and not exists(fact('facade-held', {a: wife}))","interest":"clamp(6 + 24 * (agent(wife).affect.tension / 100) + 16 * (agent(wife).affect.guilt / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-held', {a: wife, b: other, how: 'she came back talking, a beat late'}, channel: 'Private')","add(agent(wife).affect.confidence, 1)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: she comes back into the room where her husband is and the first sentence comes out a beat late — she has to reach for the thread, and the flush she blames on the heat is still there. She carries it off by will: the glass, the question about the game, the laugh a half-second behind his. Show the effort and show him not asking, because a wife who is a little flushed from the heat is not a question."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush"],"stopCondition":"Stop when she is back in the conversation and he has not asked, and she has got her breath back.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
