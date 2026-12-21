---
kind: Storylet
entryId: wife.waiting
scope: Global
title: She is there first, ready
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§5): the arrangement kept. She is in the place before him, already decided, already warm — the shape the plan calls a brief or fling encounter that opens at any rung she is willing for, with no warm-up required. It is the old `secret-meeting` fact read as an event: the whisper has been answered and this is her keeping her side of it. The beat writes no gate, only the state of a woman who got there first.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, what the crossing changes; section 5, additive content)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"clamp(agent(wife).affect.arousal + agent(wife).disposition.impulseControl, 1, 150)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact('crossed', {a: wife, b: other})) and exists(fact('secret-meeting', {a: wife, b: other})) and not exists(fact('initiative-taken', {a: wife, b: other, what: 'she was already there when he came in'}))","interest":"clamp(10 + 10 * (agent(wife).affect.arousal / 100) + 8 * (agent(wife).affect.thrill / 100) + 8 * ((100 - agent(wife).affect.guilt) / 100) + 5 * (dyad(wife, other).attraction / 100), 0, 34)","duration":{"min":3,"max":10},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","content:om"],"checks":[],"effects":["fact('initiative-taken', {a: wife, b: other, what: 'she was already there when he came in'}, channel: 'Private')","add(agent(wife).affect.arousal, 5)","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 5)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She is there first and she is ready: the door already closed, the light already low, something already off her shoulders, and she does not pretend she came in for anything else. He comes in and finds her decided.","She may be nervous and she may be flushed; she is not undecided. The beat is the moment before the act, and the act may start at any rung she is willing for."],"mustNot":["the husband in this room","a new sexual act performed in this beat","a question about whether she wants it","public nudity"],"stopCondition":"Stop when the beat has done its one thing.","covertActions":[]}}
```
