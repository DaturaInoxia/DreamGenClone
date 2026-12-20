---
kind: Storylet
entryId: finishresolve.facial.wipe
scope: Global
title: Resolve: she wipes it away
---

## Description
After a facial, she wipes his cum off her face with her hands â€” and the beat decides what she does with what is on her palm. The refusal made physical: she cleans it without tasting it, and the page says so.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Face'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Eyes Closed'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Open Mouth'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"90","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'wipe'}, channel: 'Private')","add(agent(wife).affect.guilt, 3)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Her face is still wet with his cum \u2014 on her cheek, her lips, under her eye. She wipes it away with her hands: the back of her wrist, her fingers, the mess gathering on her palm, and she looks at what is on her hand and decides what to do with it \u2014 flick it away, wipe it on the sheet, or hold it. Name the cum and the mess, not 'it'."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","her face already clean with no cleaning shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
