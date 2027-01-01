---
kind: Storylet
entryId: publicfacade.under-cover.composed
scope: Global
title: Public facade: a hand under the table, and steady
---

## Description
The husband is at the table with them, mid-conversation, and her hand finds the other man under the cover of the cloth while she answers her husband normally â€” and it is her NERVE that carries it: her confidence and her self-regard make the hand steady, the voice level and the smile real. The composed register of the concealed touch: same act, same gate, same band as the base touch.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.under-cover.composed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence >= 0","strength":"1 + agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment >= 20 or exists(fact('cover', {a: wife, b: other})) or (exists(fact('at-table', {a: wife, b: other, c: husband})) and location(wife).privacy <= 45)) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and not exists(fact('facade-cover-touch', {a: wife, b: other})) and not hidden(husband)","interest":"clamp(6 + 24 * (agent(wife).affect.confidence / 100) + 14 * (agent(wife).disposition.selfRegard / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-cover-touch', {a: wife, b: other, how: 'her hand under the table, steady while she answers him'}, channel: 'Private')","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["The register is composed: her husband is at the table with them and her hand is under it, and it is her nerve that carries the moment — she answers him in a level voice, she does not stumble over the question, and the smile she gives the room is real. Show the steadiness as the erotic thing it is: the more ordinary her face, the more the hand is doing. The touch stays below the table line, and he does not see it."],"mustNot":["the husband seeing or noticing the touch","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table","any tremor, stumble or held breath that gives her away"],"stopCondition":"Stop while her husband is still talking and does not know, and her face has not changed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
