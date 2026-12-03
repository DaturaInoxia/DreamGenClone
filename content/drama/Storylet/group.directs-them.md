---
kind: Storylet
entryId: group.directs-them
scope: Global
title: Group: She directs them
---

## Description
She runs the room: who goes where, who waits, who touches her and how. The positions are hers to give, and each man gets his own instruction.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.directs-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027directs-them\u0027}))","interest":"clamp(14 \u002B 26 * (agent(wife).disposition.assertiveness / 100) \u002B 14 * (agent(wife).need.climax / 100) \u002B 8 * ((agent(other).affect.arousal \u002B agent(other2).affect.arousal) / 200), 0, 54)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-direct-a\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other2, code: \u0027group-direct-b\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027directs-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).need.climax, 4)","add(agent(other).affect.arousal, 2)","add(agent(other2).affect.arousal, 2)"],"contract":{"mustInclude":["She tells each man what to do, and the instructions are different and specific: one is told to wait, one is told to move, one is told where to put his hands. Both men obey her in their own way, and what she asks of one is not what she asks of the other."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","one man giving the orders","both men doing the same thing"],"stopCondition":"Stop when both men are doing what she told them and she is still the one deciding.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":92,"betrayalWhat":"a group act"}
```
