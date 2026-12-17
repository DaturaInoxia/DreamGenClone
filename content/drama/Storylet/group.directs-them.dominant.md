---
kind: Storylet
entryId: group.directs-them.dominant
scope: Global
title: Group: Direct them, and take the obedience as her due
---

## Description
The dominant register: the same room, the same instructions, the same three in it as the base directing â€” she runs them from her own assurance rather than from the act, and the obedience is what she expects.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.directs-them.dominant)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(true or true or true or true) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027directs-them\u0027}))","interest":"clamp(6 \u002B 24 * (agent(wife).disposition.selfRegard / 100) \u002B 16 * (agent(wife).disposition.assertiveness / 100), 0, 54)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-direct-a\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other2, code: \u0027group-direct-b\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027directs-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).need.climax, 4)","add(agent(other).affect.arousal, 2)","add(agent(other2).affect.arousal, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["She tells each man what to do, and the instructions are different and specific: one is told to wait, one is told to move, one is told where to put his hands. Both men obey her in their own way, and what she asks of one is not what she asks of the other. The register is dominant: she runs the room from her own assurance rather than from the act \u2014 the instructions are hers because she expects to be obeyed, and she takes the obedience as her due."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","one man giving the orders","both men doing the same thing"],"stopCondition":"Stop when both men are doing what she told them and she is still the one deciding.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exposureTier":"None","publicContact":"Open","groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":92,"betrayalWhat":"a group act"}
```
