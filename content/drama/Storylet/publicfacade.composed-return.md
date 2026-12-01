---
kind: Storylet
entryId: publicfacade.composed-return
scope: Global
title: Public facade: she comes back talking
---

## Description
She walks back into the room where her husband is, picks up the thread of the conversation, and gives him nothing to ask about: the secret comes back in with her and sits down at the table. The return the adjacent-space mode is built around; it writes <c>facade-held</c>.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.composed-return)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence \u003E= 0","strength":"1 \u002B agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and exists(fact(\u0027facade-stepped-aside\u0027, {a: wife})) and not exists(fact(\u0027facade-held\u0027, {a: wife}))","interest":"clamp(8 \u002B 8 * (agent(wife).affect.thrill / 100) \u002B 12 * (agent(wife).affect.confidence / 100) \u002B 10 * (agent(wife).affect.guilt / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-held\u0027, {a: wife, b: other, how: \u0027she came back talking\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, 2)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["She comes back into the room where her husband is and takes up the evening again as if she never left it: the same glass, a question about the game, a laugh at the right moment. Nothing on her face is new, and he asks her nothing."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush"],"stopCondition":"Stop when she is back in the conversation and he has not asked.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
