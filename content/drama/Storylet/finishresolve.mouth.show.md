---
kind: Storylet
entryId: finishresolve.mouth.show
scope: Global
title: Resolve: show it, swallow it, show it gone
---

## Description
After a finish in her mouth, she shows it to him — her mouth open, his cum on her tongue — then swallows it and shows him
the empty mouth. The display OF the swallow: the show, the swallow, the show again. Not a decision to spit it into her
hand and not a hold it back to be looked at later.

## Source
- generated: the finish-resolve residue work (2026-12-03, session b820505c step 19)
- ruled: D-287 operator ruling (2026-12-09: mouth.show swallows - show, swallow, show, never a spit into her hand)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"1 + agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"(beats_since(fact('finish', {place: 'In Mouth No Swallow'}), none: 9999) <= 1) and beats_since(fact('finish', {}), none: 99) <= 1","interest":"92","tags":["finish-resolve","content:finish-resolve","agenda:aftermath"],"checks":[],"effects":["fact('finish-resolved', {a: wife, b: other, how: 'show'}, channel: 'Private')","add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["He has finished in her mouth and she has not swallowed. She shows him first: her mouth opens, his cum on her tongue, and he sees it. Then she swallows it - the taste, the heat, the working of her throat - and she shows him again: the empty mouth, her tongue clean, the cum gone. Name the cum, the taste, and the swallow. She does not spit it into her hand or hold it back."],"mustNot":["a new act starting in this beat","a cut away or a fade before the residue is dealt with","spitting the cum into her hand or anywhere else","keeping the cum in her mouth to show instead of swallowing it","her mouth already clean with no swallow shown","only a euphemism where the cum should be named ('it', 'the wet', 'the mess')"],"stopCondition":"Stop once she has swallowed it and shown him the empty mouth.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":3,"max":8},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
