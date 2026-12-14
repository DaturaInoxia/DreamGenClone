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
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence >= 0","strength":"1 + agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and agent(husband).disposition.attentiveness <= 45 and exists(fact('facade-stepped-aside', {a: wife})) and not exists(fact('facade-held', {a: wife})) and not hidden(husband)","interest":"clamp(8 + 8 * (agent(wife).affect.thrill / 100) + 12 * (agent(wife).affect.confidence / 100) + 10 * (agent(wife).affect.guilt / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-held', {a: wife, b: other, how: 'she came back talking'}, channel: 'Private')","add(agent(wife).affect.confidence, 2)","add(agent(wife).affect.guilt, 1)","move_to('wife', 'husband')"],"contract":{"mustInclude":["She comes back into the room where her husband is and takes up the evening again as if she never left it: the same glass, a question about the game, a laugh at the right moment. Nothing on her face is new, and he asks her nothing.","If she was undressed for the encounter, she dresses again before she goes back: the dress and the underwear go back on her body, on the page."],"mustNot":["the husband asking where she was","the husband noticing anything","a confession","the other man following her back into the conversation","any visible guilt or flush"],"stopCondition":"Stop when she is back in the conversation and he has not asked.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
