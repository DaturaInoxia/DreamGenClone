---
kind: Storylet
entryId: finishresolve.facial.feed
scope: Global
title: Resolve: he feeds it to her
---

## Description
After a facial, he takes his cock â€” still wet with his cum â€” and uses it to collect the cum on her face and wipe it into her mouth, puts it to her mouth, and she sucks the rest of it off him and swallows; she also uses her hands and fingers to put the cum into her mouth. The beat that turns the aftermath into one more thing he takes, in her own speech register.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'On Face'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Eyes Closed'}), none: 9999) <= 1 or beats_since(fact('finish', {place: 'Facial Open Mouth'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"90","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'feed'}, channel: 'Private')","add(agent(wife).affect.arousal, 8)","add(agent(other).affect.thrill, 4)"],"contract":{"mustInclude":["Her face is still wet with his cum. He takes his cock in his hand \u2014 still wet from it \u2014 uses it to collect the cum on her face and wipe it into her mouth, and puts it to her mouth: she sucks the rest of his cum off him, licks him clean, and swallows, and he watches her do it. She also uses her hands and fingers to put the cum from her face into her mouth. Name the cum, the cock, and what she does with her tongue. Her speech profile sets how vocal and how dirty she is about it: if she says anything, write the words fresh in her own voice and register - the exact words are the character's, never a stock line or a reused quote."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","her face already clean with no cleaning shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once the residue has been dealt with and she has made her choice about it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
