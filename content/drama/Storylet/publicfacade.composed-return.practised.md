---
kind: Storylet
entryId: publicfacade.composed-return.practised
scope: Global
title: Public facade: she comes back talking, and it is practice
---

## Description
She walks back into the room where her husband is and picks the thread of the conversation up without a seam — because she is practised at this. The practised register of the composed return: her self-regard and her discretion are the reason it is effortless, and nothing on her face is new.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composed-return.practised)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.selfRegard \u003E= 0","strength":"1 \u002B agent(wife).disposition.selfRegard"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and exists(fact(\u0027facade-stepped-aside\u0027, {a: wife})) and not exists(fact(\u0027facade-held\u0027, {a: wife}))","interest":"clamp(6 \u002B 24 * (agent(wife).disposition.selfRegard / 100) \u002B 14 * (agent(wife).disposition.discretion / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-held\u0027, {a: wife, b: other, how: \u0027she came back talking, as if she had never left\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["The register is practised: she comes back into the room where her husband is and takes up the evening as if she had never left it \u2014 the same glass, a question about the game, a laugh at the right moment \u2014 and it is effortless because she has done this before. Show the seamlessness as the slightly frightening thing it is: nothing is rehearsed out loud, and nothing is out of place. He asks her nothing because there is nothing on her to ask about."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush","any hesitation, any moment of not knowing what to say"],"stopCondition":"Stop when she is back in the conversation and he has not asked, and she has not missed a beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
