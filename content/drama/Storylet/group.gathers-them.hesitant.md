---
kind: Storylet
entryId: group.gathers-them.hesitant
scope: Global
title: Group: Bring the second man in, and hate the bringing
---

## Description
The hesitant register: the same gathering, the same walk or message that fetches him, the same committed record as the base gather — she goes to the door anyway, and the going costs her.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.gathers-them.hesitant)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and not together(wife, other2) and not together(husband, wife)","interest":"clamp(6 \u002B 24 * (agent(wife).disposition.conscience / 100) \u002B 16 * (agent(wife).affect.guilt / 100), 0, 52)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["move_to(\u0027other2\u0027, \u0027wife\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027brought-them-together\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(other2).affect.arousal, 2)","add(agent(wife).affect.guilt, 2)"],"contract":{"mustInclude":["She brings the second man to the one she already has: show her deciding to, the walk or the message that fetches him, and the moment the three of them are in the same room. The beat ends with all three there. The register is hesitant: she fetches him and hates the fetching \u2014 she goes to the door anyway, but the page shows the pause on the stairs and the thing she tells herself before she opens it.","She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to that. Show the thought forming in her own words - the comparison she makes, the line she says they did not cross - not as a narration of her excuse but as her actually thinking it."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","her taking one man into another room instead of bringing him in","a fourth person"],"stopCondition":"Stop when the three are in one room and the door is shut.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":55,"betrayalWhat":"bringing a second man in"}
```
