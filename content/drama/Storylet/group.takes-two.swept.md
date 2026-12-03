---
kind: Storylet
entryId: group.takes-two.swept
scope: Global
title: Group: Take two, because the room sweeps her
---

## Description
The swept register: the same group act, the same room of three, the same committed record as the base takes-two — she is taken by it rather than taking it.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.takes-two.swept)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027takes-two\u0027}))","interest":"clamp(6 \u002B 26 * (agent(wife).affect.arousal / 100) \u002B 16 * (agent(wife).need.sexual / 100), 0, 56)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-2a\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other2, code: \u0027group-2b\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027takes-two\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 4)","add(dyad(wife, other).attraction, 1)","add(dyad(wife, other2).attraction, 1)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["She has both men at once, and the page must keep them TWO: each man\u0027s hands, his place, his part, and what she does with one she does not do with the other in the same movement. Show her at the centre of it, choosing between them from moment to moment. The register is swept: she is taken by it rather than taking it \u2014 the room and the two men arrive on her and she stops deciding, her body answering before she has chosen anything."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","both men touching each other","the beat written as one man with two bodies"],"stopCondition":"Stop when both men have been with her in the same room and neither has been merged into the other.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":95,"betrayalWhat":"a group act"}
```
