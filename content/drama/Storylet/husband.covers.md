---
kind: Storylet
entryId: husband.covers
scope: Global
title: He covers for them
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§6): the watcher family's COVER. He knows what his wife is doing and he gives the room a reason for it: a false explanation for the closed door, the empty room, the two of them missing at once. The `excuse-cover` fact is the lie he tells for them, and the conscience has a price (its own effect); it is his choice, state-driven by the knowledge, and it protects the encounter he has already decided not to end.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, the crossings's actors; section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.discretion >= 0","strength":"clamp(agent(husband).disposition.discretion + agent(husband).disposition.voyeurism, 1, 200)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and exists(fact('crossed', {a: wife, b: other})) and (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'})) and not exists(fact('excuse-cover', {a: husband, b: wife}))","interest":"clamp(7 + 14 * (agent(husband).disposition.discretion / 100) + 10 * (agent(husband).disposition.voyeurism / 100) + 6 * (agent(husband).affect.tension / 100), 0, 32)","duration":{"min":3,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:conceal","content:concealment"],"checks":[],"effects":["fact('excuse-cover', {a: husband, b: wife}, channel: 'Public')","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He gives the room a reason for them: a sentence that explains the closed door, the two of them gone at once, the thing a guest was about to ask about. The lie is easy and it is his, and it keeps the night going for the pair he is covering.","The page shows him choosing it - the look that stops the question, the ordinary answer that is not true - and what it costs him behind the face."],"mustNot":["a confrontation","telling her he knows","a new sexual act","the other man speaking in this beat"],"stopCondition":"Stop when the decision is made and the page has shown it.","covertActions":[]}}
```
