---
kind: Storylet
entryId: group.gathers-them
scope: Global
title: Group: She brings the second man in
---

## Description
The move before the group: one man is with her and the second is somewhere else in the house. She goes to him, or sends for him, and brings him back — the beat is the gathering, and the three are in one room when it ends.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.gathers-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(wife, other2) and not together(husband, wife)","interest":"clamp(14 \u002B 22 * (agent(wife).disposition.assertiveness / 100) \u002B 16 * (agent(wife).need.sexual / 100) \u002B 10 * (agent(other2).drive.pursuit / 100), 0, 52)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["move_to(\u0027other2\u0027, \u0027wife\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027brought-them-together\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(other2).affect.arousal, 2)"],"contract":{"mustInclude":["She brings the second man to the one she already has: show her deciding to, the walk or the message that fetches him, and the moment the three of them are in the same room. The beat ends with all three there.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","her taking one man into another room instead of bringing him in","a fourth person"],"stopCondition":"Stop when the three are in one room and the door is shut.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":55,"betrayalWhat":"bringing a second man in"}
```
