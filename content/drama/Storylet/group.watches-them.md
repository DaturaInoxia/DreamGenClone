---
kind: Storylet
entryId: group.watches-them
scope: Global
title: Group: She watches the two men together
---

## Description
She steps back and makes them the act: the two men with each other while she watches, directs or enjoys it. This is the group's one same-sex beat, so the boundary rules' tags are on it: when a rule forbids it, the beat is ineligible.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.watches-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027watches-them\u0027}))","interest":"clamp(8 \u002B 24 * (agent(wife).disposition.exhibitionism / 100) \u002B 16 * (agent(wife).disposition.manipulativeness / 100) \u002B 12 * (dyad(other, other2).attraction / 100) \u002B 6 * ((agent(other).disposition.assertiveness \u002B agent(other2).disposition.assertiveness) / 200), 0, 48)","tags":["agenda:intimacy","content:group","gay","same-sex"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: other, b: other2, code: \u0027group-watch\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027watches-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(dyad(other, other2).attraction, 4)"],"contract":{"mustInclude":["She is not in the act: she watches the two men with each other, and the page must stage that contact between them while she is the one it is for. Her part is the watching \u2014 what she says, where she sits, what she makes them do next."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","her joining the two men\u0027s contact","the two men\u0027s contact staged as if she were not there"],"stopCondition":"Stop when the two men\u0027s contact has been on the page and she has answered it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":85,"betrayalWhat":"watching two men together"}
```
