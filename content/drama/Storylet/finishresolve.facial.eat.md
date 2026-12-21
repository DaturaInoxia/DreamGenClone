---
kind: Storylet
entryId: finishresolve.facial.eat
scope: Global
title: Resolve: she cleans her face herself
---

## Description
After a facial, she deals with his cum herself: her tongue and her fingers, the taste, and the choice not to hide it. The beat that makes the aftermath part of the act instead of something the story walks away from.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Face'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Eyes Closed'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Open Mouth'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"90","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'eat'}, channel: 'Private')","add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.thrill, 4)"],"contract":{"mustInclude":["Her face is still wet with his cum \u2014 on her cheek, her lips, under her eye, her chin, the corner of her mouth. She cleans it herself: her tongue at the corner of her mouth, her fingers gathering his cum from her cheek, her lip, under her eye and her chin and into her mouth, and she tastes it and swallows, and she does not hide what she is doing. Name the cum, where it was, and how she takes it."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","her face already clean with no cleaning shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
