---
kind: Storylet
entryId: finishresolve.ground.leave
scope: Global
title: Resolve: the cum on the ground
---

## Description
After a finish on the ground, his cum is on the flagstones or the dark earth; she looks at it, the mess he left, and leaves it where it landed — the page names the cum and her choice.

## Source
- generated: the finish-resolve residue work (D-465, 2026-12-18, session 707bef99 step 10)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Ground'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"90","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'leave'}, channel: 'Private')","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["His cum is on the ground — the flagstones, the edge of the path, the dark earth where he finished. She looks at it: the mess he left, what it means to see it there, and she leaves it where it landed (or decides what she does). Name the cum, where it is, and her choice."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","the residue already gone with no cleaning or leaving shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
