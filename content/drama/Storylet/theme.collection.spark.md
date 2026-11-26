---
kind: Storylet
entryId: theme.collection.spark
scope: Global
title: The Collection: she has more than one lover and juggles them
---

## Description
She has more than one lover and keeps them: one man in the room, the other in her life, and the two never meet. The theme's wife half is appetite, nerve and organisational coldness; its husband half is his unawareness or his helpless knowledge. It is not a threesome — the men are separate, and no beat puts her with both at once — and it is not Competition, where she has chosen neither.

## Source
- generated: GROUP SCENES / THE COLLECTION (2026-11-23) (the group/collection family's spark)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2},{"name":"husband","eligibility":"true","renders":true,"order":3}],"preconditions":"exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) or exists(fact(\u0027lovers-before\u0027, {a: wife, b: other2})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other2}))","interest":"7","tags":["agenda:pursue","content:theme","theme:collection"],"checks":[],"effects":[],"contract":{"mustInclude":["One of her lovers is in the room with her and the other exists in her life; the night is the juggling, not a group scene.","The two men are kept separate: neither knows the other is in the house unless the beat says so."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time"],"stopCondition":"Stop when both men\u0027s places in her night are established and neither has met the other.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"spark","themeCondition":"She has more than one lover and is keeping the two apart."}
```
