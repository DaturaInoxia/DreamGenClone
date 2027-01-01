---
kind: Storylet
entryId: publicfacade.display-unseen.composed
scope: Global
title: Public facade: a display he is looking past, given with nerve
---

## Description
Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he should not be shown â€” a held thing, aimed, with her eyes on him while she does it. The composed register: her confidence and her self-regard are the reason it is steady, and the conversation never wavers.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.display-unseen.composed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence >= 0","strength":"1 + agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment >= 20 or exists(fact('cover', {a: wife, b: other})) or (exists(fact('at-table', {a: wife, b: other, c: husband})) and location(wife).privacy <= 45)) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and not exists(fact('facade-display', {a: wife, b: other})) and not hidden(husband)","interest":"clamp(6 + 24 * (agent(wife).affect.confidence / 100) + 14 * (agent(wife).disposition.selfRegard / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact('facade-display', {a: wife, b: other, what: 'a display given with nerve, under his nose'}, channel: 'Private')","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 2)","add(agent(other).need.sexual, 2)","add(agent(other).drive.pursuit, 1)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["The register is composed: her husband is within conversational range and not looking, and she shows the other man something he should not be shown — a lifted hem, a slow bend, a hand where it should not be — with her eyes on the man who sees it and her voice still in the conversation with the man who does not. Show the steadiness: the held thing held, the sentence finished, no rush to put herself back together. The display depends on the man who cannot see it and is aimed at the man who can."],"mustNot":["the husband seeing the display","the display acknowledged out loud between them","public nudity","undressing fully","any sexual act","any flinch or glance that would give her away"],"stopCondition":"Stop when he has seen it and her husband has not turned round, and her face has not changed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
