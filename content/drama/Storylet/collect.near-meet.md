---
kind: Storylet
entryId: collect.near-meet
scope: Global
title: The Collection: The night one nearly meets the other
---

## Description
It nearly comes apart: the same party, the same corridor, one arriving as the other leaves. She sees it coming and stops it, and both men go on not knowing.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act collect.near-meet)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"1 \u002B agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027collection\u0027})) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(other2, wife) and not together(other, other2) and exists(fact(\u0027kept-apart\u0027, {a: wife})) and not exists(fact(\u0027near-meet\u0027, {a: wife}))","interest":"clamp(10 \u002B 22 * (agent(wife).affect.thrill / 100) \u002B 14 * (agent(wife).affect.tension / 100), 0, 44)","tags":["agenda:pursue","content:collection","theme:collection"],"checks":[],"effects":["fact(\u0027near-meet\u0027, {a: wife, b: other, c: other2, what: \u0027nearly-met\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 8)","add(agent(wife).affect.tension, 8)"],"contract":{"mustInclude":["The two men nearly meet \u2014 the same room, the same corridor, one arriving as the other leaves \u2014 and she stops it with a word, a door, a lie. Both men are on stage and only ONE is with her; the other comes close and does not arrive.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men actually meeting","her leaving with both of them"],"stopCondition":"Stop when the near-meeting has been turned and the two men still do not know about each other.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"betrayalGravity":20,"betrayalWhat":"the two lovers nearly meeting"}
```
