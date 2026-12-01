---
kind: Storylet
entryId: collect.plays-them
scope: Global
title: The Collection: She plays them against each other
---

## Description
She uses what she knows: the one who found out is told a little, the favourite is dangled, the other is made jealous on purpose. The juggling becomes an instrument.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.plays-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.manipulativeness \u003E= 0","strength":"1 \u002B agent(wife).disposition.manipulativeness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(other2, wife) and (exists(fact(\u0027found-out\u0027, {a: other, b: wife})) or exists(fact(\u0027found-out\u0027, {a: other2, b: wife}))) and (exists(fact(\u0027favourite\u0027, {a: wife})) or exists(fact(\u0027near-meet\u0027, {a: wife}))) and not exists(fact(\u0027played\u0027, {a: wife}))","interest":"clamp(12 \u002B 22 * (agent(wife).disposition.manipulativeness / 100) \u002B 16 * (agent(wife).disposition.assertiveness / 100), 0, 48)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027played\u0027, {a: wife, b: other, c: other2, what: \u0027played-them\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.jealousy, 3)","add(agent(other2).affect.tension, 3)","add(agent(wife).affect.confidence, 2)"],"contract":{"mustInclude":["She works one man against the other: what the favourite gets, what the jealous one is told, what a name does when she says it. Both men are on stage and only one is with her; show the play as hers and the two men as separate.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men in the room together","her losing control of the play"],"stopCondition":"Stop when she has made one man\u0027s knowledge of the other work for her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":25,"betrayalWhat":"playing the lovers against each other"}
```
