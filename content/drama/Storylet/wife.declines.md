---
kind: Storylet
entryId: wife.declines
scope: Global
title: Not again — the guilt says no
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §5): the guilt "not again". It is not a timer and not a cooldown: she has crossed, she feels it, and this time she says no to the next time — the decision recorded as an `aftermath {kind: 'declined'}`, not as a refusal of a staged act, because there is no act to refuse. It is a real choice of hers that her state makes likely, and the direct and invitation beats can still be offered later; the night goes on.

## Source
- generated: POST-CROSSING-PLAN.md (section 5, additive content; section 2, willingness is the live dims)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt >= 0","strength":"clamp(agent(wife).affect.guilt, 1, 100)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and exists(fact('crossed', {a: wife, b: other})) and agent(wife).affect.guilt >= 40 and not exists(fact('aftermath', {a: wife, kind: 'declined'}))","interest":"clamp(6 + 18 * (agent(wife).affect.guilt / 100) + 8 * ((100 - agent(wife).disposition.conscience) / 100), 0, 30)","duration":{"min":3,"max":10},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:aftermath","agenda:couple-time"],"checks":[],"effects":["fact('aftermath', {a: wife, b: other, kind: 'declined'}, channel: 'Private')","add(agent(wife).affect.guilt, -2)","add(agent(wife).affect.tension, 2)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["She says not again - to him, or to herself, or to the room - and the page shows the reason as hers: what she has done, what it costs, who she is supposed to be. It is a decision, not a mood, and it is made now.","The no is about the NEXT time, not the last one: she is not denying that she wanted it, and she is not pretending it did not happen."],"mustNot":["a refusal of an act staged in this beat","a confession to the husband","a new sexual act","a threat or a bargain"],"stopCondition":"Stop when the beat has done its one thing.","covertActions":[]}}
```
