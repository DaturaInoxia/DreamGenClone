---
kind: Storylet
entryId: finishresolve.body.clean
scope: Global
title: Resolve: she wipes it off her body
---

## Description
After a finish on her body, she wipes it off â€” fingers, a tissue, the sheet â€” and the page names the mess and what she does with it.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Tits'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Stomach'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Back'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Ass'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Thighs'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Feet'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Pearl Necklace'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'On Pussy'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Pull-out'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"92","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'clean'}, channel: 'Private')","add(agent(wife).affect.guilt, 2)"],"contract":{"mustInclude":["His cum is on her body \u2014 her tits, her stomach, her thigh, her back, her arse, her feet, the pearl necklace at her throat. She wipes it off: her fingers, a tissue, the sheet, the mess gathering where she can see it, and she decides what to do with it. Name the cum, where it was, and what she does with the mess."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","the residue already gone with no cleaning or leaving shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
