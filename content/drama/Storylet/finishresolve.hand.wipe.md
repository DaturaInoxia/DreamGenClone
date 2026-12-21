---
kind: Storylet
entryId: finishresolve.hand.wipe
scope: Global
title: Resolve: she wipes it off her hand
---

## Description
After the handjob brings him off, she wipes his cum off her hand — fingers, a tissue, the edge of the bench — and the page names the cum and what she does with it.

## Source
- generated: the finish-resolve residue work (D-465, 2026-12-18, session 707bef99 step 10)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Hand'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"90","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'wipe'}, channel: 'Private')","add(agent(wife).affect.guilt, 2)"],"contract":{"mustInclude":["His cum is on her hand — palm, fingers, the back of her knuckles. She wipes it off: her fingers, a tissue, the edge of the bench, the mess gathering on her skin, and she decides what to do with it. Name the cum, where it was, and what she does with the mess."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","the residue already gone with no cleaning or leaving shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
