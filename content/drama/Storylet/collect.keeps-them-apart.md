---
kind: Storylet
entryId: collect.keeps-them-apart
scope: Global
title: The Collection: She keeps them apart
---

## Description
The organising: different rooms, different nights, different stories about where she has been. The two men are on stage and she makes sure they are nowhere near each other.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.keeps-them-apart)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(other2, wife) and not together(other, other2) and (exists(fact(\u0027collection-step\u0027, {a: wife, b: other})) or exists(fact(\u0027collection-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027found-out\u0027, {a: other, b: wife})) and not exists(fact(\u0027found-out\u0027, {a: other2, b: wife})) and not exists(fact(\u0027kept-apart\u0027, {a: wife})) and not exists(fact(\u0027played\u0027, {a: wife}))","interest":"clamp(10 \u002B 20 * (agent(wife).disposition.manipulativeness / 100) \u002B 14 * (agent(wife).disposition.assertiveness / 100), 0, 42)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027kept-apart\u0027, {a: wife, b: other, c: other2, what: \u0027kept-apart\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)","add(agent(other2).affect.tension, 2)"],"contract":{"mustInclude":["She manages the two men\u0027s distance: a story about where she was, a room changed, a night moved. Show the organisation \u2014 the lie is practical, not romantic \u2014 and keep the second man out of the room.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men meeting in this beat","her telling either man the truth about the other"],"stopCondition":"Stop when the two men are safely apart and she has done something to keep them so.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":15,"betrayalWhat":"keeping two lovers apart"}
```
