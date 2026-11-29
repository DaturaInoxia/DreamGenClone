---
kind: Storylet
entryId: awaken.initiates
scope: Global
title: Awakening: She initiates
---

## Description
She moves first: her hand, her mouth, a word said before he has said anything. Not a permission she grants and not an answer to his — she is the one who starts it, and she knows it.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act initiates)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.sexual \u003E= 55 and not exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027first-move\u0027}))","interest":"clamp(8 \u002B 20 * (agent(wife).need.sexual / 100) \u002B 12 * (agent(wife).affect.arousal / 100) \u002B 8 * (1 - agent(wife).disposition.boundaryFirmness / 100), 0, 42)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027first-move\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.guilt, -2)","add(agent(other).affect.arousal, 4)"],"contract":{"mustInclude":["She is the one who moves first \u2014 her hand, her mouth, a word said before he has said anything \u2014 and it is wanted, not permitted. Show her deciding to do it, not him asking; show the moment she closes the distance as hers."],"mustNot":["him initiating or asking first","undressing","a full sexual act","any group or third person"],"stopCondition":"Stop once she has started it and he has answered.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
