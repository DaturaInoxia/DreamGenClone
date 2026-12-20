---
kind: Storylet
entryId: finishresolve.pussy.clean
scope: Global
title: Resolve: she cleans it up
---

## Description
After a creampie, she cleans it up â€” fingers, tissue, the bathroom â€” and the page names what she is cleaning and how.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'Creampie'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'In Ass'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"92","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'clean'}, channel: 'Private')","add(agent(wife).affect.guilt, 3)"],"contract":{"mustInclude":["He has finished inside her. She cleans it up: her fingers, a tissue, the bathroom, the mess on her hand, and she decides what to do with it. Name the cum, what she is cleaning, and how."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","the residue already gone with no cleaning or leaving shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
