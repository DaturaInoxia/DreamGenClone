---
kind: Storylet
entryId: group.between-them
scope: Global
title: Group: She is between them
---

## Description
The group's physical centre: one man at her back, one in front, and she is the place the two of them meet. Each pair is its own; the men are joined through her and not to each other.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's act group.between-them)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 0","strength":"1 \u002B agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":false,"order":3}],"preconditions":"(exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) or exists(fact(\u0027theme-ignited\u0027, {theme: \u0027competition\u0027}))) and present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and not together(husband, wife) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other2}))) and not exists(fact(\u0027group-act\u0027, {a: wife, what: \u0027between-them\u0027}))","interest":"clamp(16 \u002B 24 * (agent(wife).need.sexual / 100) \u002B 12 * (agent(wife).affect.arousal / 100) \u002B 8 * ((agent(other).affect.arousal \u002B agent(other2).affect.arousal) / 200), 0, 54)","tags":["agenda:intimacy","content:group"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u0027group-between-a\u0027}, channel: \u0027Private\u0027)","fact(\u0027intimacy-step\u0027, {a: wife, b: other2, code: \u0027group-between-b\u0027}, channel: \u0027Private\u0027)","fact(\u0027group-act\u0027, {a: wife, b: other, c: other2, what: \u0027between-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["She is between the two men: one at her back, one in front, her body the place they meet. The contact is between her and each of them \u2014 the two men are not touching each other \u2014 and the page must keep both bodies distinct and her in the middle of them."],"mustNot":["a fourth person in the room taking part","the husband stepping into the room","two of the three treated as one body","one man\u0027s act with her given to the other man","the two men touching each other","her written as a gap between two men rather than a participant"],"stopCondition":"Stop when she is physically between them and both of them are with her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"groupScene":true,"groupParticipants":["wife","other","other2"],"betrayalGravity":92,"betrayalWhat":"a group act"}
```
