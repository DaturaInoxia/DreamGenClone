---
kind: Storylet
entryId: publicfacade.composed-return.practised
scope: Global
title: Public facade: she comes back talking, and it is practice
---

## Description
She walks back into the room where her husband is and picks the thread of the conversation up without a seam â€” because she is practised at this. The practised register of the composed return: her self-regard and her discretion are the reason it is effortless, and nothing on her face is new.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composed-return.practised)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.selfRegard >= 0","strength":"1 + agent(wife).disposition.selfRegard"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and together(wife, husband) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and exists(fact('facade-stepped-aside', {a: wife})) and not exists(fact('facade-held', {a: wife}))","interest":"clamp(6 + 24 * (agent(wife).disposition.selfRegard / 100) + 14 * (agent(wife).disposition.discretion / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-held', {a: wife, b: other, how: 'she came back talking, as if she had never left'}, channel: 'Private')","add(agent(wife).affect.confidence, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["The register is practised: she comes back into the room where her husband is and takes up the evening as if she had never left it — the same glass, a question about the game, a laugh at the right moment — and it is effortless because she has done this before. Show the seamlessness as the slightly frightening thing it is: nothing is rehearsed out loud, and nothing is out of place. He asks her nothing because there is nothing on her to ask about."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush","any hesitation, any moment of not knowing what to say"],"stopCondition":"Stop when she is back in the conversation and he has not asked, and she has not missed a beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
