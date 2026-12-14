---
kind: Storylet
entryId: wife.guilty
scope: Global
title: The guilt that will not settle
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §5): the shade of the guilt "not again". Where `wife.declines` decides, this is the private weight of what she has already done — the wife alone with it, the pleasure still in her body and the shame arriving behind it. It is the beat the release's guilt feeds and the confession/aftermath family can read; it is not a timer and it never forces the next beat.

## Source
- generated: POST-CROSSING-PLAN.md (section 4, the release's guilt; section 5, additive content)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt >= 0","strength":"clamp(agent(wife).affect.guilt + agent(wife).disposition.conscience, 1, 200)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1}],"preconditions":"present(wife) and exists(fact('crossed', {a: wife, b: other})) and agent(wife).affect.guilt >= 40 and not exists(fact('aftermath', {a: wife, kind: 'guilty'}))","interest":"clamp(8 + 22 * (agent(wife).affect.guilt / 100), 0, 34)","duration":{"min":2,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:aftermath","agenda:couple-time"],"checks":[],"effects":["fact('aftermath', {a: wife, kind: 'guilty'}, channel: 'Private')","add(agent(wife).affect.guilt, 2)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["She is alone with what she has done: the pleasure still in her body and the shame arriving behind it, in her own voice and her own words. The page shows the weight of it, not a decision about it - the decision is a different beat."],"mustNot":["the other man in this beat","a confession to the husband","a new sexual act","a resolution that lets her off"],"stopCondition":"Stop when the beat has done its one thing.","covertActions":[]}}
```
