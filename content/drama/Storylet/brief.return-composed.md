---
kind: Storylet
entryId: brief.return-composed
scope: Global
title: She comes back as if nothing happened
---

## Description
She walks back into the room where her husband is and picks her evening up where she left it: the same glass, the same ease, no explanation offered.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/return-composed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.validation >= 0","strength":"1 + agent(wife).need.validation"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and exists(fact('slipped-away', {a: wife})) and not exists(fact('returned-composed', {a: wife})) and not exists(fact('aftermath', {a: wife, kind: 'return'}))","interest":"clamp(6 + 10 * (agent(wife).need.validation / 100) + 8 * (agent(wife).affect.confidence / 100) + 6 * (agent(wife).affect.thrill / 100), 0, 30)","tags":["agenda:conceal","theme:brief-disappearance"],"checks":[],"effects":["fact('returned-composed', {a: wife, b: husband, what: 'composed'}, channel: 'Public')","add(agent(wife).affect.confidence, 2)","move_to('wife', 'husband')"],"contract":{"mustInclude":["She comes back into the room where her husband is and takes up her evening again: a word to whoever she left, her glass, her place. Her face gives nothing away and nobody asks her where she was.","The duality is the beat: her private thought names what just happened \u2014 the act, where he finished, what she did with it, how few minutes ago \u2014 while the ordinary surface with Ken holds. The contrast is the point: the party talking about the weather over what she is carrying.","If she was undressed for the encounter, she dresses again before she goes back: the dress and the underwear go back on her body, on the page."],"mustNot":["physical contact with anyone","the husband noticing anything wrong","undressing","any sexual act"],"stopCondition":"Stop when she is back in the room and her husband has not noticed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
