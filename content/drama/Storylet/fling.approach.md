---
kind: Storylet
entryId: fling.approach
scope: Global
title: The Affair: She makes the first move
---

## Description
The approach: she goes to a man she has never had sex with and makes her move. Nothing between them is established, so the whole beat is the proposition â€” the decision, the crossing of the room, and the words that name what she wants.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (fling focus act approach)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty >= 0","strength":"1 + agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and not exists(fact('lovers-before', {a: wife, b: other})) and not exists(fact('desire-spoken', {a: wife, b: other}))","interest":"clamp(6 + 18 * (agent(wife).need.novelty / 100) + 14 * ((100 - agent(wife).disposition.conscience) / 100) + 10 * (agent(wife).disposition.riskTolerance / 100), 0, 40)","tags":["agenda:pursue","theme:fling"],"checks":[],"effects":["fact('desire-spoken', {a: wife, b: other}, channel: 'Public')","add(agent(wife).affect.thrill, 2)","add(agent(other).affect.arousal, 2)"],"contract":{"mustInclude":["She has never had sex with him. She wants him and she says so, in plain words. This is a SEXUAL proposition, not a conversation and not a dance: she crosses to Dean and tells him what she wants \u2014 him, tonight, and what she wants him to do to her. Name her appetite out loud (her own: kissing, his mouth, his hands, being taken; she is drawn to his confidence and the power in him). The reader must know she is asking to be fucked, by him, tonight, and that she chose him for it. The words are the move; the crossing of the room is the body of the beat."],"mustNot":["any established intimacy between them","the husband noticing","a first kiss already behind them","a vague 'starting it' or 'something' with no object named \u2014 what she is asking for must be on the page","a hint, a flirt, or a challenge instead of the proposition"],"stopCondition":"Stop once she has named what she wants and he has answered it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
